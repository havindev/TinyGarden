using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace TinyGarden
{
    public sealed class GardenStreetMap : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        const int TileSize = 256;
        const int MaxZoom = 18;
        const int MinZoom = 3;
        [SerializeField] RectTransform canvas;
        [SerializeField] Text status;
        [SerializeField] Button zoomIn;
        [SerializeField] Button zoomOut;
        [SerializeField] Button markerTemplate;

        readonly List<RawImage> tiles = new();
        readonly List<Texture2D> textures = new();
        readonly List<Button> markers = new();
        readonly List<(double latitude, double longitude, int count)> areas = new();
        RectTransform viewport;
        Vector2 center;
        Vector2 drag;
        int zoom;
        int unlocated;
        bool demo;
        Coroutine loading;
        bool pinching;
        bool waitForRelease;
        float pinchDistance;
        float pinchScale = 1;
        Vector2 pinchOrigin;
        Vector2 pinchAnchor;
        Vector2 lastViewportSize;

        internal void Show(List<SavedGarden> gardens, int localCount)
        {
            viewport = (RectTransform)transform;
            areas.Clear();
            unlocated = localCount;
            foreach (var garden in gardens)
            {
                if (!garden.hasLocation || Math.Abs(garden.latitude) > 90 || Math.Abs(garden.longitude) > 180 ||
                    double.IsNaN(garden.latitude) || double.IsNaN(garden.longitude))
                {
                    unlocated++;
                    continue;
                }
                int index = areas.FindIndex(area => (Project(area.latitude, area.longitude, 17) -
                    Project(garden.latitude, garden.longitude, 17)).sqrMagnitude < 24 * 24);
                if (index < 0)
                    areas.Add((garden.latitude, garden.longitude, 1));
                else
                {
                    var area = areas[index];
                    areas[index] = (area.latitude, area.longitude, area.count + 1);
                }
            }
            demo = false;
#if UNITY_EDITOR
            if (areas.Count == 0 && localCount > 0)
            {
                areas.Add((10.7769, 106.7009, localCount));
                unlocated -= localCount;
                demo = true;
            }
#endif
            zoom = areas.Count == 0 ? 12 : 16;
            center = areas.Count == 0 ? Project(10.7769, 106.7009, zoom) :
                Project(areas[0].latitude, areas[0].longitude, zoom);
            zoomIn.onClick.RemoveAllListeners();
            zoomOut.onClick.RemoveAllListeners();
            zoomIn.onClick.AddListener(() => Zoom(1));
            zoomOut.onClick.AddListener(() => Zoom(-1));
            Draw();
        }

        internal static Vector2 Project(double latitude, double longitude, int zoomLevel)
        {
            double radians = Math.Max(-85.05112878, Math.Min(85.05112878, latitude)) * Math.PI / 180;
            double size = TileSize * (1 << zoomLevel);
            return new Vector2((float)((longitude + 180) / 360 * size),
                (float)((.5 - Math.Log(Math.Tan(Math.PI / 4 + radians / 2)) / (2 * Math.PI)) * size));
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!pinching && !waitForRelease)
                drag = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pinching || waitForRelease ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position,
                eventData.pressEventCamera, out var next) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position - eventData.delta,
                eventData.pressEventCamera, out var previous))
                return;
            drag += next - previous;
            canvas.anchoredPosition = drag;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (pinching || waitForRelease)
                return;
            CommitGesture(zoom, drag, 1);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (eventData.scrollDelta.y == 0 || pinching)
                return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, null, out var point))
                Zoom(eventData.scrollDelta.y > 0 ? 1 : -1, point - viewport.rect.center);
        }

        void Zoom(int delta, Vector2 pivot = default)
        {
            int next = Mathf.Clamp(zoom + delta, MinZoom, MaxZoom);
            if (next == zoom)
                return;
            float scale = Mathf.Pow(2, next - zoom);
            CommitGesture(next, pivot * (1 - scale), scale);
        }

        void LateUpdate()
        {
            if (viewport == null)
                return;
            var touchscreen = Touchscreen.current;
            int activeTouches = 0;
            int mapTouches = 0;
            Vector2 first = default;
            Vector2 second = default;
            if (touchscreen != null)
            {
                foreach (var contact in touchscreen.touches)
                {
                    if (!contact.press.isPressed)
                        continue;
                    activeTouches++;
                    if (mapTouches >= 2 || !RectTransformUtility.RectangleContainsScreenPoint(viewport,
                        contact.startPosition.ReadValue()))
                        continue;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, contact.position.ReadValue(),
                        null, out var point);
                    if (mapTouches++ == 0)
                        first = point - viewport.rect.center;
                    else
                        second = point - viewport.rect.center;
                }
            }
            if (mapTouches == 2)
            {
                var midpoint = (first + second) * .5f;
                float distance = Vector2.Distance(first, second);
                if (!pinching)
                {
                    pinchDistance = Mathf.Max(1, distance);
                    pinchAnchor = midpoint - drag;
                    pinching = true;
                }
                pinchOrigin = midpoint;
                pinchScale = Mathf.Clamp(distance / pinchDistance,
                    Mathf.Pow(2, Mathf.Max(MinZoom - zoom, -2)), Mathf.Pow(2, Mathf.Min(MaxZoom - zoom, 2)));
                canvas.localScale = Vector3.one * pinchScale;
                canvas.anchoredPosition = midpoint - pinchAnchor * pinchScale;
                return;
            }
            if (pinching)
            {
                int next = Mathf.Clamp(zoom + Mathf.RoundToInt(Mathf.Log(pinchScale, 2)), MinZoom, MaxZoom);
                float scale = Mathf.Pow(2, next - zoom);
                pinching = false;
                waitForRelease = activeTouches != 0;
                CommitGesture(next, pinchOrigin - pinchAnchor * scale, scale);
                return;
            }
            if (activeTouches == 0)
                waitForRelease = false;
            if (lastViewportSize != viewport.rect.size)
                Draw();
        }

        void CommitGesture(int next, Vector2 offset, float scale)
        {
            center = center * scale - new Vector2(offset.x, -offset.y);
            zoom = next;
            canvas.localScale = Vector3.one;
            canvas.anchoredPosition = drag = Vector2.zero;
            Draw();
        }

        void Draw()
        {
            ClearMap();
            Canvas.ForceUpdateCanvases();
            lastViewportSize = viewport.rect.size;
            int world = TileSize * (1 << zoom);
            center.x = Mathf.Repeat(center.x, world);
            center.y = Mathf.Clamp(center.y, 0, world - 1);
            status.text = demo ? "Editor preview · simulated garden location" :
                areas.Count == 0 ? $"{unlocated} saved without GPS" :
                unlocated > 0 ? $"Tap a marker · {unlocated} gardens without GPS" : "Tap a marker to see the garden count";
            loading = StartCoroutine(LoadVisibleTiles());
            foreach (var area in areas)
            {
                var point = Project(area.latitude, area.longitude, zoom) - center;
                if (point.x > world / 2f) point.x -= world;
                if (point.x < -world / 2f) point.x += world;
                if (Mathf.Abs(point.x) > viewport.rect.width * .5f || Mathf.Abs(point.y) > viewport.rect.height * .5f)
                    continue;
                var marker = Instantiate(markerTemplate, canvas, false);
                ((RectTransform)marker.transform).anchoredPosition = new Vector2(point.x, -point.y);
                marker.GetComponentInChildren<Text>(true).text = area.count.ToString();
                string count = area.count == 1 ? "1 garden" : $"{area.count} gardens";
                marker.onClick.AddListener(() => status.text = demo ? $"{count} · simulated location" :
                    FormattableString.Invariant($"{count} · {area.latitude:F4}, {area.longitude:F4}"));
                marker.gameObject.SetActive(true);
                markers.Add(marker);
            }
        }

        IEnumerator LoadVisibleTiles()
        {
            Vector2 half = viewport.rect.size * .5f;
            int width = 1 << zoom;
            int xMin = Mathf.FloorToInt((center.x - half.x) / TileSize);
            int xMax = Mathf.FloorToInt((center.x + half.x) / TileSize);
            int yMin = Mathf.Max(0, Mathf.FloorToInt((center.y - half.y) / TileSize));
            int yMax = Mathf.Min(width - 1, Mathf.FloorToInt((center.y + half.y) / TileSize));
            int loaded = 0;
            for (int y = yMin; y <= yMax; y++)
            for (int x = xMin; x <= xMax; x++)
            {
                int wrapped = (x % width + width) % width;
                string relative = $"{zoom}/{wrapped}/{y}.png";
                string path = Path.Combine(Application.temporaryCachePath, "TinyGardenMap", relative);
                byte[] png = CachedTile(path);
                if (png == null)
                {
                    using var request = UnityWebRequest.Get("https://tile.openstreetmap.org/" + relative);
                    request.SetRequestHeader("User-Agent", "TinyGardenUnity/1.0 (student AR gardening project)");
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                        continue;
                    png = request.downloadHandler.data;
                    SaveTile(path, png);
                }
                var texture = new Texture2D(2, 2);
                if (!texture.LoadImage(png, true))
                {
                    Destroy(texture);
                    continue;
                }
                textures.Add(texture);
                var image = new GameObject("Street tile", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(canvas, false);
                image.transform.SetAsFirstSibling();
                image.texture = texture;
                image.raycastTarget = false;
                image.rectTransform.sizeDelta = Vector2.one * TileSize;
                image.rectTransform.anchoredPosition = new Vector2((x + .5f) * TileSize - center.x,
                    center.y - (y + .5f) * TileSize);
                tiles.Add(image);
                loaded++;
            }
            if (loaded == 0)
                status.text = "Street tiles unavailable. Try again when online.";
            loading = null;
        }

        static byte[] CachedTile(string path)
        {
            try
            {
                return File.Exists(path) && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < TimeSpan.FromDays(7)
                    ? File.ReadAllBytes(path) : null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        static void SaveTile(string path, byte[] data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, data);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void OnDisable()
        {
            ClearMap();
            viewport = null;
            pinching = waitForRelease = false;
            drag = Vector2.zero;
            if (canvas != null)
            {
                canvas.localScale = Vector3.one;
                canvas.anchoredPosition = Vector2.zero;
            }
        }

        void ClearMap()
        {
            if (loading != null)
                StopCoroutine(loading);
            loading = null;
            foreach (var tile in tiles) { tile.gameObject.SetActive(false); Destroy(tile.gameObject); }
            foreach (var marker in markers) { marker.gameObject.SetActive(false); Destroy(marker.gameObject); }
            foreach (var texture in textures) Destroy(texture);
            tiles.Clear();
            markers.Clear();
            textures.Clear();
        }
    }
}
