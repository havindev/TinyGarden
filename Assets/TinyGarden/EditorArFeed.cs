#if UNITY_EDITOR_OSX
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyGarden
{
    internal sealed class EditorArFeed : IDisposable
    {
        [Serializable]
        internal sealed class Surface
        {
            public float[] points;
        }

        [Serializable]
        internal sealed class Frame
        {
            public string token, epoch;
            public bool tracked;
            public float[] position, up, forward, lens;
            public Surface[] planes;
            [NonSerialized] public byte[] image;
        }

        readonly Camera view;
        readonly Mesh mesh;
        readonly Material material;
        readonly Texture2D texture;
        readonly GameObject background;
        readonly Vector3[] corners = new Vector3[4];
        readonly Vector2[] uv = new Vector2[4];
        readonly TcpListener listener;
        readonly string token = Guid.NewGuid().ToString("N");
        readonly string pairingPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/TinyGarden/EditorARPairing.txt"));
        readonly Vector3 originalPosition;
        readonly Quaternion originalRotation;
        readonly bool originalOrthographic;
        volatile bool disposed;
        Frame pending, current;
        string epoch;
        bool requiresRestart;
        double lastFrame = -10;

        internal string Status { get; private set; } = "Waiting for the iPhone AR stream.";
        internal bool Live => Time.realtimeSinceStartupAsDouble - lastFrame < 1.5;
        internal bool Ready => Live && current.tracked;

        internal EditorArFeed(Camera view)
        {
            this.view = view;
            originalPosition = view.transform.position;
            originalRotation = view.transform.rotation;
            originalOrthographic = view.orthographic;
            view.orthographic = false;
            texture = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { mainTexture = texture };
            background = new GameObject("iPhone AR video");
            mesh = new Mesh { name = "iPhone AR viewport" };
            mesh.MarkDynamic();
            mesh.vertices = corners;
            mesh.uv = uv;
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            background.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = background.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            background.SetActive(false);

            try
            {
                listener = new TcpListener(IPAddress.Any, 42171);
                listener.Start();
                Directory.CreateDirectory(Path.GetDirectoryName(pairingPath));
                File.WriteAllText(pairingPath, token);
                new Thread(ReceiveFrames) { IsBackground = true, Name = "Tiny Garden iPhone AR" }.Start();
            }
            catch (Exception error) when (error is IOException || error is SocketException || error is UnauthorizedAccessException)
            {
                listener?.Stop();
                Status = "Could not start the iPhone AR receiver.";
                Debug.LogWarning($"Tiny Garden Editor AR: {error.Message}");
            }
        }

        void ReceiveFrames()
        {
            while (!disposed)
            {
                try
                {
                    using var connection = listener.AcceptTcpClient();
                    connection.ReceiveTimeout = 2000;
                    using var reader = new BinaryReader(connection.GetStream());
                    while (!disposed)
                    {
                        int jsonSize = IPAddress.NetworkToHostOrder(reader.ReadInt32());
                        int imageSize = IPAddress.NetworkToHostOrder(reader.ReadInt32());
                        if (jsonSize < 2 || jsonSize > 524288 || imageSize < 2 || imageSize > 1048576)
                            break;
                        byte[] json = reader.ReadBytes(jsonSize);
                        if (json.Length != jsonSize)
                            break;
                        var frame = JsonUtility.FromJson<Frame>(Encoding.UTF8.GetString(json));
                        if (frame == null || frame.token != token || string.IsNullOrEmpty(frame.epoch))
                            break;
                        frame.image = reader.ReadBytes(imageSize);
                        if (frame.image.Length != imageSize)
                            break;
                        Interlocked.Exchange(ref pending, frame);
                    }
                }
                catch (IOException) { }
                catch (ArgumentException) { }
                catch (SocketException) { if (disposed) return; }
                catch (ObjectDisposedException) { return; }
            }
        }

        internal void Tick()
        {
            var frame = Interlocked.Exchange(ref pending, null);
            if (frame != null && frame.position?.Length == 3 && frame.forward?.Length == 3 &&
                frame.up?.Length == 3 && frame.lens?.Length == 4)
            {
                if (epoch != null && frame.epoch != epoch)
                {
                    requiresRestart = true;
                    lastFrame = -10;
                    Status = "The iPhone restarted tracking. Reopen Play AR to start a new session.";
                }
                else if (!requiresRestart && texture.LoadImage(frame.image))
                {
                    epoch = frame.epoch;
                    current = frame;
                    lastFrame = Time.realtimeSinceStartupAsDouble;
                    Status = Ready ? "Move slowly to scan a table or floor." : "Tracking limited. Move slowly in good light.";
                }
            }

            background.SetActive(Live);
            if (!Live)
            {
                if (current != null && !requiresRestart)
                    Status = "AR stream disconnected. Keep the iPhone app open.";
                return;
            }

            view.transform.SetPositionAndRotation(Vector(current.position),
                Quaternion.LookRotation(Vector(current.forward), Vector(current.up)));
            float imageAspect = (float)texture.width / texture.height;
            float fillX = Mathf.Max(1, imageAspect / view.aspect);
            float fillY = Mathf.Max(1, view.aspect / imageAspect);
            view.ResetProjectionMatrix();
            var projection = view.projectionMatrix;
            projection.m00 = current.lens[0] * fillX;
            projection.m11 = current.lens[1] * fillY;
            projection.m02 = current.lens[2] * fillX;
            projection.m12 = current.lens[3] * fillY;
            view.projectionMatrix = projection;

            float depth = Mathf.Min(15, view.farClipPlane * .9f);
            float u = .5f / fillX;
            float v = .5f / fillY;
            corners[0] = view.ViewportToWorldPoint(new Vector3(0, 0, depth));
            corners[1] = view.ViewportToWorldPoint(new Vector3(1, 0, depth));
            corners[2] = view.ViewportToWorldPoint(new Vector3(0, 1, depth));
            corners[3] = view.ViewportToWorldPoint(new Vector3(1, 1, depth));
            uv[0] = new Vector2(.5f - u, .5f - v);
            uv[1] = new Vector2(.5f + u, .5f - v);
            uv[2] = new Vector2(.5f - u, .5f + v);
            uv[3] = new Vector2(.5f + u, .5f + v);
            mesh.vertices = corners;
            mesh.uv = uv;
            mesh.RecalculateBounds();
        }

        internal bool TrySurface(Vector2 screen, out Vector3 position)
        {
            position = default;
            if (!Ready || current.planes == null || !view.pixelRect.Contains(screen))
                return false;

            var ray = view.ScreenPointToRay(screen);
            float closest = 4;
            bool hit = false;
            foreach (var plane in current.planes)
            {
                var points = plane.points;
                if (points == null || points.Length < 9 || points.Length % 3 != 0)
                    continue;
                if (!new Plane(Vector3.up, new Vector3(points[0], points[1], points[2])).Raycast(ray, out float distance) ||
                    distance >= closest)
                    continue;
                var point = ray.GetPoint(distance);
                if (!Contains(points, point))
                    continue;
                closest = distance;
                position = point;
                hit = true;
            }
            return hit;
        }

        internal static bool Contains(float[] polygon, Vector3 point)
        {
            bool inside = false;
            for (int i = 0, previous = polygon.Length - 3; i < polygon.Length; previous = i, i += 3)
            {
                float a = polygon[i + 2], b = polygon[previous + 2];
                if ((a > point.z) != (b > point.z) &&
                    point.x < polygon[i] + (polygon[previous] - polygon[i]) * (point.z - a) / (b - a))
                    inside = !inside;
            }
            return inside;
        }

        static Vector3 Vector(float[] values) => new(values[0], values[1], values[2]);

        public void Dispose()
        {
            disposed = true;
            listener?.Stop();
            try
            {
                if (File.Exists(pairingPath) && File.ReadAllText(pairingPath) == token)
                    File.Delete(pairingPath);
            }
            catch (IOException) { }
            if (view != null)
            {
                view.orthographic = originalOrthographic;
                view.transform.SetPositionAndRotation(originalPosition, originalRotation);
                view.ResetProjectionMatrix();
            }
            UnityEngine.Object.Destroy(background);
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
#endif
