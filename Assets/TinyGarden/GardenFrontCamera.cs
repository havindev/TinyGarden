#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed class GardenFrontCamera : IDisposable
    {
        readonly RectTransform root;
        readonly RawImage image;
        readonly Camera view;
        readonly float[] pose = new float[13];
        readonly float[] rearPose = new float[9];
        Pose tagInWorld;
        int tagId;
        Rect imageBounds;
        const int FrameCapacity = 640 * 480 * 4;
        readonly IntPtr capture;
        IntPtr pixels;
        int capacity = FrameCapacity;
        Texture2D texture;
        WebCamTexture fallback;
        bool preferFallback;
        bool startingFallback;
        float startTime;

        [DllImport("__Internal")] static extern IntPtr TGFrontPrepare();
        [DllImport("__Internal")] static extern void TGFrontStart(IntPtr camera);
        [DllImport("__Internal")] static extern void TGFrontStop(IntPtr camera);
        [DllImport("__Internal")] static extern int TGFrontStatus(IntPtr camera);
        [DllImport("__Internal")] static extern int TGFrontCopyFrame(IntPtr camera, IntPtr target, int capacity,
            out int width, out int height, [Out] float[] pose, out int hasPose);
        [DllImport("__Internal")] static extern void TGFrontScanRearTag(IntPtr camera, IntPtr session);
        [DllImport("__Internal")] static extern int TGFrontTakeRearTag(IntPtr camera, [Out] float[] pose);
        [DllImport("__Internal")] static extern void TGFrontSetTag(IntPtr camera, int tag);
        [DllImport("__Internal")] static extern void TGFrontDispose(IntPtr camera);

        internal bool Releasing => TGFrontStatus(capture) == 2;
        internal bool Failed { get; private set; }
        bool hasFrame;
        float poseExpiresAt;

        internal GardenFrontCamera(Transform parent, Camera view)
        {
            this.view = view;
            root = GardenUi.Rect("Front camera preview", parent);
            root.gameObject.SetActive(false);
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = view;
            canvas.planeDistance = Mathf.Min(16f, view.farClipPlane * .9f);
            canvas.sortingOrder = -1;
            image = GardenUi.Rect("Front camera image", root).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            image.uvRect = new Rect(0, 1, 1, -1);
            pixels = Marshal.AllocHGlobal(FrameCapacity);
            capture = TGFrontPrepare();
        }

        internal void ScanRearTag(IntPtr session) => TGFrontScanRearTag(capture, session);

        internal int TakeRearTag(out Pose marker)
        {
            int id = TGFrontTakeRearTag(capture, rearPose);
            marker = id == 0 ? default : new Pose(
                new Vector3(rearPose[0], rearPose[1], rearPose[2]),
                Quaternion.LookRotation(new Vector3(rearPose[3], rearPose[4], rearPose[5]),
                    new Vector3(rearPose[6], rearPose[7], rearPose[8])));
            return id;
        }

        internal void SetTag(int id, Pose marker)
        {
            tagId = id;
            tagInWorld = marker;
            TGFrontSetTag(capture, id);
        }

        internal bool ApplyGardenPose()
        {
            if (tagId == 0 || preferFallback || texture == null || Time.unscaledTime >= poseExpiresAt)
                return false;

            var position = tagInWorld.position + tagInWorld.rotation * new Vector3(pose[0], pose[1], pose[2]);
            var forward = tagInWorld.rotation * new Vector3(pose[3], pose[4], pose[5]);
            var up = tagInWorld.rotation * new Vector3(pose[6], pose[7], pose[8]);
            view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
            float aspect = (float)texture.width / texture.height;
            float scaleX = Mathf.Min(1, aspect / view.aspect);
            float scaleY = Mathf.Min(1, view.aspect / aspect);
            imageBounds = new Rect((1 - scaleX) * .5f, (1 - scaleY) * .5f, scaleX, scaleY);
            view.ResetProjectionMatrix();
            var projection = view.projectionMatrix;
            projection.m00 = 2 * pose[9] * scaleX;
            projection.m11 = 2 * pose[10] * scaleY;
            projection.m02 = (1 - 2 * pose[11]) * scaleX;
            projection.m12 = (2 * pose[12] - 1) * scaleY;
            view.projectionMatrix = projection;
            return true;
        }

        internal bool Contains(Vector3 worldPosition)
        {
            Vector3 viewport = view.WorldToViewportPoint(worldPosition);
            return viewport.z > view.nearClipPlane && imageBounds.Contains(viewport);
        }

        internal void Start()
        {
            root.gameObject.SetActive(true);
            Failed = false;
            startTime = Time.unscaledTime;
            if (preferFallback)
                StartFallback();
            else
                TGFrontStart(capture);
        }

        internal void Stop()
        {
            if (!preferFallback || startingFallback)
                TGFrontStop(capture);
            if (fallback != null && fallback.isPlaying)
                fallback.Stop();
            startingFallback = false;
            hasFrame = false;
            poseExpiresAt = 0;
            image.enabled = false;
            root.gameObject.SetActive(false);
        }

        internal bool Tick()
        {
            if (startingFallback && !Releasing)
            {
                startingFallback = false;
                StartFallback();
            }
            if (preferFallback)
                return TickFallback();

            int length = TGFrontCopyFrame(capture, pixels, capacity, out int width, out int height, pose, out int hasPose);
            if (length < 0 && -length <= 16 * 1024 * 1024)
            {
                capacity = -length;
                pixels = Marshal.ReAllocHGlobal(pixels, (IntPtr)capacity);
            }
            if (!hasFrame && length <= 0 &&
                (TGFrontStatus(capture) < 0 || Time.unscaledTime - startTime >= 1.5f))
            {
                Debug.LogWarning("Tiny Garden native selfie produced no frame. Trying Unity front capture.");
                TGFrontStop(capture);
                preferFallback = true;
                startingFallback = true;
                return false;
            }
            if (length > 0)
            {
                if (texture == null)
                    texture = new Texture2D(width, height, TextureFormat.BGRA32, false);
                else if (texture.width != width || texture.height != height)
                    texture.Reinitialize(width, height);
                texture.LoadRawTextureData(pixels, length);
                texture.Apply(false);
                image.texture = texture;
                hasFrame = true;
                poseExpiresAt = hasPose != 0 ? Time.unscaledTime + .25f : 0;
            }
            if (!hasFrame)
                return false;

            DrawFrame(texture, texture.width > texture.height ? 90 : 0, true);
            return true;
        }

        void StartFallback()
        {
            if (fallback == null)
            {
                foreach (var device in WebCamTexture.devices)
                {
                    if (!device.isFrontFacing)
                        continue;
                    fallback = new WebCamTexture(device.name, 640, 480, 30);
                    break;
                }
            }
            if (fallback == null)
            {
                Failed = true;
                return;
            }
            fallback.Play();
        }

        bool TickFallback()
        {
            if (fallback == null || !fallback.isPlaying || fallback.width <= 16 || fallback.height <= 16)
                return false;
            hasFrame |= fallback.didUpdateThisFrame;
            if (!hasFrame)
                return false;
            DrawFrame(fallback, fallback.videoRotationAngle, fallback.videoVerticallyMirrored);
            return true;
        }

        void DrawFrame(Texture frame, int angle, bool flip)
        {
            var size = new Vector2(frame.width, frame.height);
            var visibleSize = angle % 180 == 0 ? size : new Vector2(size.y, size.x);
            float scale = Mathf.Min(root.rect.width / visibleSize.x, root.rect.height / visibleSize.y);
            image.texture = frame;
            image.rectTransform.sizeDelta = size * scale;
            image.rectTransform.localEulerAngles = new Vector3(0, 0, -angle);
            image.uvRect = flip ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
            image.enabled = true;
        }

        public void Dispose()
        {
            if (fallback != null)
            {
                fallback.Stop();
                UnityEngine.Object.Destroy(fallback);
            }
            TGFrontDispose(capture);
            Marshal.FreeHGlobal(pixels);
            if (texture != null)
                UnityEngine.Object.Destroy(texture);
            UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
#endif
