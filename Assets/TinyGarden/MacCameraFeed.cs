#if UNITY_EDITOR_OSX
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed class MacCameraFeed : IDisposable
    {
        const int Width = 480;
        const int Height = 270;
        const int FrameBytes = Width * Height * 4;

        readonly object gate = new();
        readonly RectTransform viewport;
        readonly RawImage image;
        readonly Texture2D texture;
        readonly Process capture;
        byte[] latest;
        byte[] spare;
        float lastFrame;
        internal string Error { get; private set; }
        internal bool Live { get; private set; }
        internal bool Failed => capture == null || capture.HasExited || (!Live && Time.realtimeSinceStartup - lastFrame > 10);

        internal MacCameraFeed(Transform parent, bool useIPhone, Camera view)
        {
            string executable = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/TinyGarden/MacCameraCapture"));
            if (!File.Exists(executable))
                return;

            try
            {
                capture = Process.Start(new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = useIPhone ? "--iphone" : "",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return;
            }

            viewport = GardenUi.Rect("Mac camera", parent);
            var canvas = viewport.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = view;
            canvas.planeDistance = 16f;
            canvas.sortingOrder = -1;
            image = GardenUi.Rect("Mac camera image", viewport).gameObject.AddComponent<RawImage>();
            texture = new Texture2D(Width, Height, TextureFormat.BGRA32, false);
            image.texture = texture;
            image.uvRect = new Rect(0, 1, 1, -1);
            image.enabled = false;
            image.raycastTarget = false;
            lastFrame = Time.realtimeSinceStartup;

            capture.ErrorDataReceived += (_, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.Data) && !args.Data.Contains("WARNING:"))
                    Error = args.Data;
            };
            capture.BeginErrorReadLine();
            new Thread(ReadFrames) { IsBackground = true, Name = "Tiny Garden webcam" }.Start();
        }

        void ReadFrames()
        {
            try
            {
                var output = capture.StandardOutput.BaseStream;
                var buffer = new byte[FrameBytes];
                while (true)
                {
                    int offset = 0;
                    while (offset < FrameBytes)
                    {
                        int size = output.Read(buffer, offset, FrameBytes - offset);
                        if (size == 0)
                            return;
                        offset += size;
                    }

                    lock (gate)
                    {
                        var previous = latest;
                        latest = buffer;
                        buffer = previous ?? spare ?? new byte[FrameBytes];
                        if (buffer == spare)
                            spare = null;
                    }
                }
            }
            catch (IOException) { }
            catch (InvalidOperationException) { }
        }

        internal void Tick()
        {
            if (image == null)
                return;

            lock (gate)
            {
                if (latest != null)
                {
                    texture.LoadRawTextureData(latest);
                    texture.Apply(false);
                    spare = latest;
                    latest = null;
                    lastFrame = Time.realtimeSinceStartup;
                    Live = true;
                }
            }

            Live &= Time.realtimeSinceStartup - lastFrame < 2;
            image.enabled = Live;
            if (!Live)
                return;

            const float aspect = (float)Width / Height;
            Vector2 resolution = viewport.rect.size;
            float height = Mathf.Max(resolution.y, resolution.x / aspect);
            image.rectTransform.sizeDelta = new Vector2(height * aspect, height);
        }

        public void Dispose()
        {
            if (capture == null)
                return;
            try
            {
                if (!capture.HasExited)
                    capture.Kill();
            }
            catch (InvalidOperationException) { }
            capture.Dispose();
            UnityEngine.Object.Destroy(texture);
            if (viewport != null)
                UnityEngine.Object.Destroy(viewport.gameObject);
        }
    }
}
#endif
