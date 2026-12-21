#if !UNITY_IOS || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;

namespace TinyGarden
{
    internal sealed class GardenTracking : IDisposable
    {
        readonly VuforiaBehaviour arCamera;
        readonly VuforiaApplication application;
        readonly Transform reticle;
        readonly List<AnchorBehaviour> anchors = new();
        int nextAnchorId;
#if UNITY_EDITOR_OSX
        readonly Camera previewCamera;
        readonly Func<bool> previewLive;
        readonly EditorArFeed editorAr;
        readonly List<Transform> previewAnchors = new();

        internal GardenTracking(Camera camera, Transform reticle, Func<bool> previewLive, EditorArFeed editorAr = null)
        {
            previewCamera = camera;
            this.reticle = reticle;
            this.previewLive = previewLive;
            this.editorAr = editorAr;
            HidePlacement();
        }
#endif
        internal Predicate<Vector3> IsOccupied { get; set; }

        internal bool Ready =>
#if UNITY_EDITOR_OSX
            previewLive != null ? previewLive() :
#endif
            application.IsRunning && string.IsNullOrEmpty(Error);
        internal string Error { get; private set; }
        internal bool HasDetectedPlaneTracking => Ready &&
#if UNITY_EDITOR_OSX
            (previewLive != null ||
#endif
            VuforiaRuntimeUtilities.GetActiveFusionProvider() == FusionProviderType.PLATFORM_SENSOR_FUSION
#if UNITY_EDITOR_OSX
            )
#endif
            ;

        internal GardenTracking(GameObject camera, Transform reticle)
        {
            arCamera = camera.GetComponent<VuforiaBehaviour>();
            this.reticle = reticle;
            reticle.gameObject.SetActive(false);
            application = VuforiaApplication.Instance;
            application.OnVuforiaInitialized += OnInitialized;
            application.OnVuforiaError += OnError;
        }

        internal void Start()
        {
            arCamera.enabled = true;
            if (VuforiaConfiguration.Instance.Vuforia.DelayedInitialization && !application.IsInitialized)
                application.Initialize();
        }

        internal static bool IsTracked(Transform anchor) => anchor != null &&
#if UNITY_EDITOR_OSX
            (anchor.name == "Editor preview anchor" ||
#endif
            IsVuforiaAnchorTracked(anchor.GetComponent<AnchorBehaviour>())
#if UNITY_EDITOR_OSX
            )
#endif
            ;

        static bool IsVuforiaAnchorTracked(AnchorBehaviour anchor) => anchor != null &&
            (anchor.TargetStatus.Status == Status.TRACKED || anchor.TargetStatus.Status == Status.EXTENDED_TRACKED);

        internal bool ShowPlacement(Vector2 screenPoint)
        {
#if UNITY_EDITOR_OSX
            if (previewLive != null)
            {
                bool found = TryPreviewSurface(screenPoint, out Vector3 position);
                reticle.gameObject.SetActive(found);
                if (found)
                    reticle.SetPositionAndRotation(position, Quaternion.identity);
                return found;
            }
#endif
            if (!TrySurface(screenPoint, out var result))
            {
                HidePlacement();
                return false;
            }

            reticle.SetPositionAndRotation(result.Position, result.Rotation);
            reticle.gameObject.SetActive(true);
            return true;
        }

        internal void HidePlacement() => reticle.gameObject.SetActive(false);

        internal Transform Place(Vector2 screenPoint)
        {
            HidePlacement();
#if UNITY_EDITOR_OSX
            if (previewLive != null)
            {
                if (!TryPreviewSurface(screenPoint, out Vector3 position))
                    return null;
                var previewAnchor = new GameObject("Editor preview anchor").transform;
                previewAnchor.position = position;
                previewAnchors.Add(previewAnchor);
                return previewAnchor;
            }
#endif
            if (!TrySurface(screenPoint, out var result))
                return null;

            var anchor = arCamera.ObserverFactory.CreateAnchorBehaviour($"Tiny Garden Pot {++nextAnchorId}", result);
            if (anchor != null)
                anchors.Add(anchor);
            return anchor != null ? anchor.transform : null;
        }

#if UNITY_EDITOR_OSX
        bool TryPreviewSurface(Vector2 screenPoint, out Vector3 position)
        {
            position = default;
            if (editorAr != null)
                return editorAr.TrySurface(screenPoint, out position) && IsOccupied?.Invoke(position) != true;
            var ray = previewCamera.ScreenPointToRay(screenPoint);
            if (!Ready || !new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance) || distance > 4)
                return false;
            position = ray.GetPoint(distance);
            return IsOccupied?.Invoke(position) != true;
        }
#endif

        internal void Release(Transform anchor)
        {
            if (anchor != null &&
#if UNITY_EDITOR_OSX
                (previewAnchors.Remove(anchor) ||
#endif
                anchors.Remove(anchor.GetComponent<AnchorBehaviour>())
#if UNITY_EDITOR_OSX
                )
#endif
            )
                UnityEngine.Object.Destroy(anchor.gameObject);
        }

        bool TrySurface(Vector2 screenPoint, out HitTestResult result)
        {
            result = null;
            if (!HasDetectedPlaneTracking || arCamera.World == null || !arCamera.World.AnchorsSupported ||
                screenPoint.x < 0 || screenPoint.x >= Screen.width || screenPoint.y < 0 || screenPoint.y >= Screen.height)
                return false;

            var pose = arCamera.DevicePoseBehaviour;
            if (pose == null || pose.TargetStatus.Status != Status.TRACKED)
                return false;

            Vector2 imagePoint = VuforiaRuntimeUtilities.ConvertScreenToImageSpace(screenPoint);
            if (!arCamera.World.HitTest(imagePoint, 1.4f, out result) || result == null ||
                Vector3.Dot(result.Rotation * Vector3.up, Vector3.up) < .94f)
                return false;

            return IsOccupied?.Invoke(result.Position) != true;
        }

        void OnInitialized(VuforiaInitError error)
        {
            if (error == VuforiaInitError.NONE)
                return;

            Debug.LogError($"Tiny Garden Vuforia initialization failed: {error}");
            Error = error switch
            {
                VuforiaInitError.PERMISSION_ERROR => "Allow camera access to place your pot.",
                VuforiaInitError.DEVICE_NOT_SUPPORTED => "Ground Plane is unavailable on this device.",
                VuforiaInitError.LICENSE_ERROR => "Vuforia rejected the AR license.",
                _ => $"AR could not start ({error})."
            };
        }

        void OnError(VuforiaEngineError error)
        {
            Debug.LogError($"Tiny Garden Vuforia engine error: {error}");
            Error = "AR was interrupted. Return to the menu to start a new garden.";
        }

        public void Dispose()
        {
#if UNITY_EDITOR_OSX
            if (previewLive != null)
            {
                foreach (var anchor in previewAnchors)
                    if (anchor != null)
                        UnityEngine.Object.Destroy(anchor.gameObject);
                return;
            }
#endif
            application.OnVuforiaInitialized -= OnInitialized;
            application.OnVuforiaError -= OnError;
            foreach (var anchor in anchors)
                if (anchor != null)
                    UnityEngine.Object.Destroy(anchor.gameObject);
            if (arCamera != null)
                arCamera.enabled = false;
        }
    }
}
#endif
