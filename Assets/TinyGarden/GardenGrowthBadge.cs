using UnityEngine;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed class GardenGrowthBadge
    {
        const float TrackWidth = 390;
        readonly RectTransform root;
        readonly RectTransform fill;
        readonly Text timer;
        readonly RectTransform track;
        readonly RectTransform drop;
        int previousSeconds = -1;

        internal GardenGrowthBadge(GardenUi ui, Transform planter, Camera view)
        {
            root = GardenUi.Rect("Plant growth", planter);
            root.sizeDelta = new Vector2(450, 144);
            SetHeight(.35f);
            root.localScale = Vector3.one * .00052f;
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;

            ui.Panel("Badge depth", 0, 8, 450, 144, GardenArt.Hex(0x80552B), root);
            ui.Panel("Countdown card", 0, 0, 450, 144, GardenArt.Hex(0xFFF1CD), root);
            timer = ui.Label("", 10, 10, 430, 78, 56, GardenUi.Forest, true,
                TextAnchor.MiddleCenter, root);
            track = ui.Panel("Growth track", 30, 99, TrackWidth, 25, GardenArt.Hex(0xDFCFAB), root);
            fill = ui.Panel("Growth fill", 30, 99, 0, 25, GardenArt.Hex(0x6F9A3D), root);
            drop = ui.WaterIcon(37, 49, 42, root);
            Face(view);
        }

        internal void Face(Camera view)
        {
            if (root != null)
                root.rotation = view.transform.rotation;
        }

        internal bool Contains(Vector2 point, Camera view) =>
            root.gameObject.activeInHierarchy && view.WorldToScreenPoint(root.position).z > 0 &&
            RectTransformUtility.RectangleContainsScreenPoint(root, point, view);

        internal void SetHeight(float height) => root.localPosition = Vector3.up * height;

        internal void Draw(float amount, float remainingSeconds)
        {
            track.gameObject.SetActive(true);
            fill.gameObject.SetActive(true);
            drop.gameObject.SetActive(false);
            timer.fontSize = 56;
            timer.rectTransform.anchoredPosition = new Vector2(10, -10);
            fill.sizeDelta = new Vector2(TrackWidth * Mathf.Clamp01(amount), 25);
            int seconds = Mathf.CeilToInt(remainingSeconds);
            if (seconds == previousSeconds)
                return;
            previousSeconds = seconds;
            timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        internal void ShowPrompt(string message, float height, bool water = false)
        {
            SetHeight(height);
            track.gameObject.SetActive(false);
            fill.gameObject.SetActive(false);
            drop.gameObject.SetActive(water);
            timer.fontSize = 42;
            timer.rectTransform.anchoredPosition = new Vector2(water ? 28 : 10, -33);
            timer.text = message;
            previousSeconds = -1;
        }
    }
}
