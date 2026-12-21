#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Unity.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARKit;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace TinyGarden
{
    internal sealed class GardenTracking : IDisposable
    {
        const float PotClearance = .1f;
        const float MappingRadius = 5f;
        const float MapRefreshSeconds = 15f;
        readonly GameObject sessionRoot;
        readonly GameObject originRoot;
        readonly GameObject camera;
        readonly Transform reticle;
        readonly ARSession session;
        readonly ARCameraManager cameraManager;
        readonly ARCameraBackground cameraBackground;
        AROcclusionManager occlusion;
        readonly TrackedPoseDriver poseDriver;
        readonly ARRaycastManager raycasts;
        readonly ARPlaneManager planes;
        readonly ARAnchorManager anchors;
        readonly List<ARRaycastHit> hits = new();
        string savedAnchorId;
        bool readingBackup;
        byte[] pendingMap;
        ARWorldMapRequest mapRequest;
        bool saving;
        string savingAnchorId;
        float nextMapRequest;
        readonly Dictionary<string, float> updateAfter = new();
        readonly Dictionary<string, Pose> mappedViewpoints = new();
        Pose savingViewpoint;
        int savingRevision;
        bool wideSearch;
        internal bool CanRetrySearch { get; private set; }
        bool receivedFrame;
        LocationInfo lastPreciseLocation;
        bool preciseLocationConfirmed;
        string startupError;

        static string MapPath(string id) => Path.Combine(Application.persistentDataPath,
            id == "legacy" ? "Garden.worldmap" : $"Garden-{id}.worldmap");
        internal static bool HasMap(SavedGarden garden) => garden.plots.Count > 0 && !string.IsNullOrEmpty(garden.anchorId) &&
            IsMapId(garden.id) && (File.Exists(MapPath(garden.id)) || File.Exists(MapPath(garden.id) + ".bak"));

        static bool IsMapId(string id) => id == "legacy" || Guid.TryParseExact(id, "N", out _);

        internal static bool RecoverMapReference(SavedGarden garden)
        {
            if (!string.IsNullOrEmpty(garden.anchorId) || !IsMapId(garden.id))
                return false;
            try
            {
                using var stream = File.OpenRead(MapPath(garden.id));
                using var reader = new BinaryReader(stream);
                string anchor = reader.ReadString();
                if (string.IsNullOrEmpty(anchor) || stream.Position == stream.Length)
                    return false;
                garden.anchorId = anchor;
                return true;
            }
            catch (Exception error) when (error is IOException || error is FormatException)
            {
                return false;
            }
        }
        internal static bool TryLocation(out LocationInfo location)
        {
            location = default;
            if (Input.location.status != LocationServiceStatus.Running)
                return false;

            location = Input.location.lastData;
            return location.horizontalAccuracy > 0 && location.horizontalAccuracy <= 100 &&
                Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - location.timestamp) <= 30;
        }

        internal bool TryPreciseGardenLocation(out LocationInfo location)
        {
            if (!TryLocation(out location) || location.horizontalAccuracy > 25 ||
                Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - location.timestamp) > 8)
                return false;

            if (location.timestamp != lastPreciseLocation.timestamp)
            {
                double elapsed = location.timestamp - lastPreciseLocation.timestamp;
                double north = (location.latitude - lastPreciseLocation.latitude) * 111320;
                double east = (location.longitude - lastPreciseLocation.longitude) * 111320 *
                    Math.Cos(location.latitude * Math.PI / 180);
                double tolerance = Math.Max(location.horizontalAccuracy, lastPreciseLocation.horizontalAccuracy);
                preciseLocationConfirmed = elapsed > 0 && elapsed <= 10 &&
                    north * north + east * east <= tolerance * tolerance;
                lastPreciseLocation = location;
            }
            return preciseLocationConfirmed;
        }

        readonly Queue<SavedGarden> candidates = new();
        SavedGarden candidate;
        List<SavedGarden> gardensToSearch;
        float searchStarted;
        float attemptStarted;
        float cameraPausedAt;
        int mapsAttempted;
        float mapAppliedAt;
        string savingGardenId;
        internal bool Searching => gardensToSearch != null || candidate != null;
        internal string PlacementHint => ScanHint ?? "Aim away from edges and other pots.";
        internal string ScanHint => !HasDetectedPlaneTracking || planes.trackables.count == 0
            ? "Move slowly to scan nearby surfaces." : null;
        internal Predicate<Vector3> IsOccupied { get; set; }
        internal Pose ToWorld(Pose sessionPose) => new Pose(
            originRoot.transform.TransformPoint(sessionPose.position),
            originRoot.transform.rotation * sessionPose.rotation);

        internal IntPtr NativeSession => session.subsystem?.nativePtr ?? IntPtr.Zero;
        internal bool IsRelocalizing => !string.IsNullOrEmpty(savedAnchorId);
        internal bool Ready => session.enabled && receivedFrame && cameraBackground.backgroundRenderingEnabled;
        internal bool HasDetectedPlaneTracking => ARSession.state == ARSessionState.SessionTracking;
        internal string Error => startupError ?? (ARSession.state == ARSessionState.Unsupported
            ? "ARKit is unavailable on this iPhone." : null);

        internal GardenTracking(GameObject camera, Transform reticle)
        {
            this.camera = camera;
            this.reticle = reticle;
            HidePlacement();
            sessionRoot = new GameObject("ARKit session");
            sessionRoot.SetActive(false);
            session = sessionRoot.AddComponent<ARSession>();
            sessionRoot.AddComponent<ARInputManager>();
            originRoot = new GameObject("Garden XR Origin");
            originRoot.SetActive(false);
            var origin = originRoot.AddComponent<XROrigin>();
            origin.Camera = camera.GetComponent<Camera>();
            camera.transform.SetParent(originRoot.transform, false);
            cameraManager = camera.AddComponent<ARCameraManager>();
            cameraBackground = camera.AddComponent<ARCameraBackground>();
            poseDriver = camera.AddComponent<TrackedPoseDriver>();
            poseDriver.positionInput = new InputActionProperty(new InputAction("AR position",
                binding: "<HandheldARInputDevice>/devicePosition", expectedControlType: "Vector3"));
            poseDriver.rotationInput = new InputActionProperty(new InputAction("AR rotation",
                binding: "<HandheldARInputDevice>/deviceRotation", expectedControlType: "Quaternion"));
            planes = originRoot.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            raycasts = originRoot.AddComponent<ARRaycastManager>();
            anchors = originRoot.AddComponent<ARAnchorManager>();
        }

        internal void PauseForCameraPreview()
        {
            HidePlacement();
            poseDriver.enabled = false;
            cameraPausedAt = Time.unscaledTime;
            if (saving)
            {
                mapRequest.Dispose();
                saving = false;
            }
            if (occlusion != null)
                occlusion.enabled = false;
            cameraBackground.enabled = false;
            cameraManager.enabled = false;
            session.enabled = false;
            receivedFrame = false;
        }

        internal void ResumeAfterCameraPreview()
        {
            float pausedFor = Time.unscaledTime - cameraPausedAt;
            searchStarted += pausedFor;
            attemptStarted += pausedFor;
            if (mapAppliedAt > 0)
                mapAppliedAt += pausedFor;
            camera.GetComponent<Camera>().ResetProjectionMatrix();
            session.enabled = true;
            poseDriver.enabled = true;
            cameraManager.enabled = true;
            cameraBackground.enabled = true;
            if (occlusion != null)
                occlusion.enabled = true;
        }

        internal void Start()
        {
            var manager = XRGeneralSettings.Instance?.Manager;
            try
            {
                if (manager == null)
                    throw new InvalidOperationException("XR settings are missing.");
                if (manager.activeLoader == null)
                {
                    EnsureDescriptor<XRSessionSubsystemDescriptor, ARKitSessionSubsystem>("ARKit-Session");
                    EnsureDescriptor<XRCameraSubsystemDescriptor, ARKitCameraSubsystem>("ARKit-Camera", "Register");
                    EnsureDescriptor<XRPlaneSubsystemDescriptor, ARKitPlaneSubsystem>("ARKit-Plane");
                    EnsureDescriptor<XRRaycastSubsystemDescriptor, ARKitRaycastSubsystem>("ARKit-Raycast");
                    EnsureDescriptor<XRAnchorSubsystemDescriptor, ARKitAnchorSubsystem>("ARKit-Anchor");
                    try
                    {
                        EnsureDescriptor<XROcclusionSubsystemDescriptor, ARKitOcclusionSubsystem>("ARKit-Occlusion", "Register");
                    }
                    catch (Exception error) when (error is MissingMethodException || error is TargetInvocationException)
                    {
                        Debug.LogWarning($"Tiny Garden could not register environment depth: {error.Message}");
                    }
                    manager.InitializeLoaderSync();
                    if (manager.activeLoader == null)
                        throw new InvalidOperationException("The ARKit loader did not start.");
                    manager.StartSubsystems();
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                startupError = "ARKit could not start. Tap Try Again to restart the camera.";
                return;
            }

            cameraManager.frameReceived += OnCameraFrame;
            EnableEnvironmentDepth(manager);
            sessionRoot.SetActive(true);
            originRoot.SetActive(true);
        }

        void EnableEnvironmentDepth(XRManagerSettings manager)
        {
            var subsystem = manager.activeLoader.GetLoadedSubsystem<XROcclusionSubsystem>();
            if (subsystem?.subsystemDescriptor.environmentDepthImageSupported != Supported.Supported)
                return;

            occlusion = camera.AddComponent<AROcclusionManager>();
            occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Fastest;
            occlusion.requestedOcclusionPreferenceMode = OcclusionPreferenceMode.PreferEnvironmentOcclusion;
        }

        // Some Unity 6.6 iOS exports omit the ARKit package's registration callbacks.
        static void EnsureDescriptor<TDescriptor, TSubsystem>(string id, string methodName = "RegisterDescriptor")
            where TDescriptor : ISubsystemDescriptor
        {
            var descriptors = new List<TDescriptor>();
            SubsystemManager.GetSubsystemDescriptors(descriptors);
            if (descriptors.Exists(descriptor => descriptor.id == id))
                return;

            var register = typeof(TSubsystem).GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new MissingMethodException(typeof(TSubsystem).FullName, methodName);
            register.Invoke(null, null);
        }

        void OnCameraFrame(ARCameraFrameEventArgs args)
        {
            if (receivedFrame)
                return;
            receivedFrame = true;
            Debug.Log("Tiny Garden received its first ARKit camera frame.");
        }

        internal static bool IsTracked(Transform anchor) => anchor != null &&
            anchor.TryGetComponent<ARAnchor>(out var arAnchor) && arAnchor.trackingState == TrackingState.Tracking;

        internal bool ShowPlacement(Vector2 point)
        {
            if (!TrySurface(point, out Pose pose))
            {
                HidePlacement();
                return false;
            }
            reticle.SetPositionAndRotation(pose.position, pose.rotation);
            reticle.gameObject.SetActive(true);
            return true;
        }

        internal void HidePlacement() => reticle.gameObject.SetActive(false);

        internal Transform Place(Vector2 point)
        {
            HidePlacement();
            if (!TrySurface(point, out Pose pose))
                return null;

            return CreateAnchor(pose);
        }

        internal Transform CreateAnchor(Pose pose)
        {
            var potAnchor = new GameObject("Garden anchor");
            potAnchor.transform.SetPositionAndRotation(pose.position, pose.rotation);
            var anchor = potAnchor.AddComponent<ARAnchor>();
            if (!anchor.enabled)
            {
                UnityEngine.Object.Destroy(potAnchor);
                return null;
            }

            return potAnchor.transform;
        }

        internal void Release(Transform anchor)
        {
            if (anchor != null)
                UnityEngine.Object.Destroy(anchor.gameObject);
        }

        bool TrySurface(Vector2 point, out Pose pose)
        {
            pose = default;
            if (!HasDetectedPlaneTracking || Searching ||
                point.x < 0 || point.x >= Screen.width || point.y < 0 || point.y >= Screen.height ||
                !raycasts.Raycast(point, hits, TrackableType.PlaneWithinPolygon))
                return false;

            var hit = hits[0];
            var plane = planes.GetPlane(hit.trackableId);
            if (plane == null || plane.trackingState != TrackingState.Tracking || plane.subsumedBy != null ||
                Vector3.Dot(hit.pose.up, Vector3.up) <= .94f ||
                IsOccupied?.Invoke(hit.pose.position) == true || !FitsOnPlane(plane, hit.pose.position))
                return false;

            pose = hit.pose;
            return true;
        }

        static bool FitsOnPlane(ARPlane plane, Vector3 worldPosition)
        {
            var boundary = plane.boundary;
            if (boundary.Length < 3)
                return false;

            Vector3 local = plane.transform.InverseTransformPoint(worldPosition);
            var center = new Vector2(local.x, local.z);
            var start = boundary[boundary.Length - 1];
            for (int i = 0; i < boundary.Length; i++)
            {
                var end = boundary[i];
                var edge = end - start;
                float lengthSquared = edge.sqrMagnitude;
                float along = lengthSquared > 0 ? Mathf.Clamp01(Vector2.Dot(center - start, edge) / lengthSquared) : 0;
                if ((center - (start + edge * along)).sqrMagnitude < PotClearance * PotClearance)
                    return false;
                start = end;
            }
            // PlaneWithinPolygon already established that the center lies inside the boundary.
            return true;
        }

        SavedGarden fallbackGarden;

        internal void StartSearch(List<SavedGarden> gardens, bool retry = false,
            SavedGarden fallbackGarden = null)
        {
            if (Input.location.status == LocationServiceStatus.Stopped)
                Input.location.Start(5, 1);
            if (Searching || gardens.Count == 0)
                return;
            wideSearch = retry;
            this.fallbackGarden = fallbackGarden;
            CanRetrySearch = false;
            gardensToSearch = gardens;
            mapsAttempted = 0;
            searchStarted = Time.unscaledTime;
        }

        internal bool FindGarden(out SavedGarden garden, out Transform origin)
        {
            garden = null;
            origin = null;
            if (!Ready)
                return false;

            if (gardensToSearch != null)
            {
                bool located = TryLocation(out var location);
                if (!located && !wideSearch && gardensToSearch.Count > 1 &&
                    Time.unscaledTime - searchStarted < .5f &&
                    Input.location.status == LocationServiceStatus.Initializing)
                    return false;

                // An indoor GPS fix can drift outside the garden radius. Rank candidates
                // with location and let visual relocalization verify their identity.
                var nearby = gardensToSearch.FindAll(HasMap);
                nearby.Sort((a, b) => SavedGarden.CompareForSearch(a, b, located, location));
                CanRetrySearch = nearby.Count > 0;
                foreach (var site in nearby)
                    if (site != fallbackGarden)
                        candidates.Enqueue(site);
                if (fallbackGarden != null && nearby.Contains(fallbackGarden))
                    candidates.Enqueue(fallbackGarden);
                fallbackGarden = null;
                gardensToSearch = null;
                searchStarted = Time.unscaledTime;
                OpenNextMap();
            }

            if (candidate == null)
                return false;
            if (TryFindSavedOrigin(out origin))
            {
                Debug.Log("Tiny Garden matched a saved garden.");
                garden = candidate;
                candidate = null;
                candidates.Clear();
                CanRetrySearch = false;
                return true;
            }

            float now = Time.unscaledTime;
            float totalLimit = wideSearch ? 30f : 8f;
            if (now - searchStarted >= totalLimit)
            {
                StopSearch();
                return false;
            }

            float attemptLimit = wideSearch ? (readingBackup ? 5f : 8f) : mapsAttempted == 1 ? 5f : 3f;
            if (!IsRelocalizing || now - (mapAppliedAt > 0 ? mapAppliedAt : attemptStarted) >= attemptLimit)
            {
                if (wideSearch && !readingBackup && ReadMap(MapPath(candidate.id) + ".bak", candidate.anchorId))
                {
                    readingBackup = true;
                    mapAppliedAt = 0;
                    attemptStarted = now;
                    return false;
                }

                ResetActiveCandidate();
                OpenNextMap();
                if (candidate == null)
                    Debug.Log("Tiny Garden did not match a saved garden. Scanning a new area.");
            }
            return false;
        }

        internal void StopSearch()
        {
            gardensToSearch = null;
            candidates.Clear();
            if (candidate != null)
                ResetActiveCandidate();
        }

        void ResetActiveCandidate()
        {
            savedAnchorId = null;
            pendingMap = null;
            candidate = null;
            ResetMap();
        }

        void ResetMap()
        {
            if (saving)
            {
                mapRequest.Dispose();
                saving = false;
            }
            // Reset alone keeps ARKit's initialWorldMap and repeats relocalization.
            if (session.subsystem is ARKitSessionSubsystem arkit)
                arkit.ApplyWorldMap(default);
            session.Reset();
        }

        void OpenNextMap()
        {
            while (candidates.Count > 0)
            {
                var site = candidates.Dequeue();
                if (!OpenSavedMap(site))
                    continue;
                candidate = site;
                mapAppliedAt = 0;
                attemptStarted = Time.unscaledTime;
                mapsAttempted++;
                break;
            }
        }

        bool OpenSavedMap(SavedGarden garden)
        {
            string path = MapPath(garden.id);
            readingBackup = false;
            if (ReadMap(path, garden.anchorId))
                return true;
            readingBackup = true;
            return ReadMap(path + ".bak", garden.anchorId);
        }

        bool ReadMap(string path, string anchorId)
        {
            if (!File.Exists(path))
                return false;
            try
            {
                using var stream = File.OpenRead(path);
                using var reader = new BinaryReader(stream);
                if (reader.ReadString() != anchorId || stream.Position == stream.Length)
                    return false;
                pendingMap = reader.ReadBytes((int)(stream.Length - stream.Position));
                savedAnchorId = anchorId;
                return true;
            }
            catch (Exception error) when (error is IOException || error is FormatException)
            {
                Debug.LogWarning($"Tiny Garden could not read its world map: {error.Message}");
                return false;
            }
        }

        internal bool TryFindSavedOrigin(out Transform origin)
        {
            origin = null;
            if (!IsRelocalizing)
                return false;

            if (pendingMap != null && session.subsystem is ARKitSessionSubsystem subsystem && subsystem.running)
            {
                using var bytes = new NativeArray<byte>(pendingMap, Allocator.Temp);
                pendingMap = null;
                if (!ARWorldMap.TryDeserialize(bytes, out var map))
                {
                    if (!readingBackup && candidate != null &&
                        ReadMap(MapPath(candidate.id) + ".bak", savedAnchorId))
                    {
                        readingBackup = true;
                        return false;
                    }
                    savedAnchorId = null;
                    return false;
                }
                using (map)
                    subsystem.ApplyWorldMap(map);
                mapAppliedAt = Time.unscaledTime;
                return false;
            }

            if (pendingMap != null || !HasDetectedPlaneTracking)
                return false;
            origin = FindTrackedOrigin(savedAnchorId);
            if (origin == null)
                return false;
            savedAnchorId = null;
            return true;
        }

        internal Transform FindTrackedOrigin(string id)
        {
            if (string.IsNullOrEmpty(id) || !HasDetectedPlaneTracking)
                return null;
            foreach (var anchor in anchors.trackables)
                if (anchor.trackingState == TrackingState.Tracking && anchor.trackableId.ToString() == id)
                    return anchor.transform;
            return null;
        }

        internal bool SaveMap(SavedGarden garden, Transform origin, out string anchorId)
        {
            anchorId = null;
            if (saving)
            {
                if (savingGardenId != garden.id || mapRequest.status == ARWorldMapRequestStatus.Pending)
                    return false;
                try
                {
                    if (mapRequest.status != ARWorldMapRequestStatus.Success ||
                        !IsTracked(origin) || origin.GetComponent<ARAnchor>().trackableId.ToString() != savingAnchorId)
                        return false;

                    using var map = mapRequest.GetWorldMap();
                    using var bytes = map.Serialize(Allocator.Temp);
                    string path = MapPath(garden.id);
                    string temp = path + ".tmp";
                    using (var stream = File.Create(temp))
                    using (var writer = new BinaryWriter(stream))
                    {
                        writer.Write(savingAnchorId);
                        writer.Write(bytes.ToArray());
                    }
                    if (File.Exists(path))
                        File.Replace(temp, path, path + ".bak");
                    else
                        File.Move(temp, path);
                    garden.mappedRevision = savingRevision;
                    updateAfter[garden.id] = Time.unscaledTime + MapRefreshSeconds;
                    mappedViewpoints[garden.id] = savingViewpoint;
                    anchorId = savingAnchorId;
                    return true;
                }
                catch (Exception error) when (error is IOException || error is InvalidOperationException ||
                    error is NotSupportedException)
                {
                    Debug.LogWarning($"Tiny Garden could not save its world map: {error.Message}");
                    return false;
                }
                finally
                {
                    mapRequest.Dispose();
                    saving = false;
                }
            }

            if (Time.unscaledTime < nextMapRequest || !HasDetectedPlaneTracking || !IsTracked(origin) ||
                session.subsystem is not ARKitSessionSubsystem arkit || !ARKitSessionSubsystem.worldMapSupported)
                return false;

            bool existingMap = HasMap(garden);
            bool layoutChanged = !existingMap || garden.layoutRevision != garden.mappedRevision;
            var viewpoint = new Pose(camera.transform.position, camera.transform.rotation);
            bool nearGarden = (origin.position - viewpoint.position).sqrMagnitude < MappingRadius * MappingRadius;
            if (!nearGarden || arkit.worldMappingStatus < (existingMap ? ARWorldMappingStatus.Mapped : ARWorldMappingStatus.Extending) ||
                (!layoutChanged && !HasNewViewpoint(garden.id, viewpoint)))
                return false;

            savingGardenId = garden.id;
            savingRevision = garden.layoutRevision;
            savingAnchorId = origin.GetComponent<ARAnchor>().trackableId.ToString();
            savingViewpoint = viewpoint;
            nextMapRequest = Time.unscaledTime + 2;
            mapRequest = arkit.GetARWorldMapAsync();
            saving = true;
            return false;
        }

        bool HasNewViewpoint(string gardenId, Pose viewpoint)
        {
            if (updateAfter.TryGetValue(gardenId, out float next) && Time.unscaledTime < next)
                return false;
            return !mappedViewpoints.TryGetValue(gardenId, out var previous) ||
                (viewpoint.position - previous.position).sqrMagnitude >= .6f * .6f ||
                Quaternion.Angle(viewpoint.rotation, previous.rotation) >= 35f;
        }

        internal void ForgetMap(SavedGarden garden)
        {
            if (saving && savingGardenId == garden.id)
            {
                mapRequest.Dispose();
                saving = false;
            }
            updateAfter.Remove(garden.id);
            mappedViewpoints.Remove(garden.id);
            DeleteMapFiles(garden.id);
        }

        internal static void DeleteMapFiles(string gardenId)
        {
            if (!IsMapId(gardenId))
                return;
            try
            {
                File.Delete(MapPath(gardenId));
                File.Delete(MapPath(gardenId) + ".bak");
            }
            catch (IOException error) { Debug.LogWarning($"Tiny Garden could not remove its world map: {error.Message}"); }
        }

        public void Dispose()
        {
            Input.location.Stop();
            cameraManager.frameReceived -= OnCameraFrame;
            if (saving)
                mapRequest.Dispose();
            if (camera != null)
            {
                camera.transform.SetParent(null, true);
                if (occlusion != null)
                {
                    occlusion.enabled = false;
                    UnityEngine.Object.Destroy(occlusion);
                }
                UnityEngine.Object.Destroy(cameraBackground);
                UnityEngine.Object.Destroy(cameraManager);
                UnityEngine.Object.Destroy(poseDriver);
            }
            UnityEngine.Object.Destroy(originRoot);
            UnityEngine.Object.Destroy(sessionRoot);
        }
    }
}
#endif
