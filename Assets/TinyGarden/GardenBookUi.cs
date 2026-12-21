using System;
using UnityEngine;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed partial class GardenUi
    {
        GardenFeaturePanel activeFeature;

        internal void BindFeatureButtons(Action<int> open)
        {
            if (authored?.featureButtons == null)
                return;
            for (int i = 0; i < authored.featureButtons.Length; i++)
            {
                int index = i;
                var button = authored.featureButtons[i];
                Bind(button, button.name, () => open(index));
            }
        }

        internal bool ShowBook(int section, string summary, Action close)
        {
            if (authored?.featurePanels == null || section >= authored.featurePanels.Length)
                return false;

            activeFeature = authored.featurePanels[section];
            activeFeature.root.SetActive(true);
            activeFeature.summary.text = summary;
            Bind(activeFeature.close, "‹", close);
            var list = activeFeature.list;
            for (int i = list.content.childCount - 1; i >= 0; i--)
            {
                var item = list.content.GetChild(i);
                item.SetParent(null, false);
                UnityEngine.Object.Destroy(item.gameObject);
            }
            list.StopMovement();
            list.content.sizeDelta = new Vector2(list.content.sizeDelta.x, list.viewport.rect.height);
            return true;
        }

        internal void BookEntry(string title, string details, int icon, int seed = -1,
            ShopAction primary = default, int? coinReward = null)
        {
            var list = activeFeature.list;
            var row = UnityEngine.Object.Instantiate(activeFeature.row, list.content, false);
            int index = list.content.childCount - 1;
            row.name = title;
            if (icon != 2)
                row.GetComponent<Image>().color = primary.Enabled ? Sage :
                    icon == 0 ? GardenArt.Hex(0xFFF0D8) : GardenArt.Hex(0xF4EDF9);
            float spacing = row.rect.height + 10;
            row.anchoredPosition = new Vector2(0, -index * spacing);
            list.content.sizeDelta = new Vector2(list.content.sizeDelta.x,
                Mathf.Max(list.viewport.rect.height, (index + 1) * spacing));
            row.Find("Entry title").GetComponent<Text>().text = title;
            row.Find("Entry details").GetComponent<Text>().text = details;
            if (coinReward is int reward)
                CoinValue(reward, 100, 91, 128, 43, 20, Forest, row);
            var illustration = row.Find("Tab illustration").GetComponent<RawImage>();
            illustration.uvRect = new Rect(icon % 2 * .5f, (1 - icon / 2) * .5f, .5f, .5f);
            var product = row.Find("Item illustration").GetComponent<Image>();
            if (seed >= 0)
                product.sprite = shopIcons[GardenProgress.Pots.Length + seed];
            product.color = Color.white;
            product.gameObject.SetActive(product.sprite != null);
            illustration.enabled = product.sprite == null;
            var button = row.Find("Primary");
            if (button != null)
                BindShopAction(button.GetComponent<Button>(), primary, true);
            row.gameObject.SetActive(true);
        }

        internal void FinishBook()
        {
            Canvas.ForceUpdateCanvases();
            activeFeature.list.verticalNormalizedPosition = 1;
        }
    }
}
