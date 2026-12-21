using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed partial class GardenUi
    {
        internal static readonly Color Cream = new Color32(245, 243, 232, 255);
        internal static readonly Color Paper = new Color32(255, 254, 247, 255);
        internal static readonly Color Forest = new Color32(37, 75, 56, 255);
        internal static readonly Color Sage = new Color32(210, 224, 198, 255);
        internal static readonly Color Honey = new Color32(242, 191, 84, 255);
        internal static readonly Color Ink = new Color32(37, 56, 44, 255);
        internal static readonly Color Muted = new Color32(88, 102, 82, 255);

        internal RectTransform Frame { get; }
        readonly RectTransform safeArea;
        readonly Font font;
        readonly Sprite rounded;
        readonly Sprite droplet;
        readonly Sprite fertilizer;
        readonly Sprite boost;
        readonly Sprite coin;
        readonly Sprite lockIcon;
        readonly Sprite[] decorIcons = new Sprite[GardenProgress.DecorNames.Length];
        readonly bool ownsDropletTexture;
        readonly Sprite bagIcon;
        readonly Sprite shopIcon;
        readonly RectTransform touchLayer;
        readonly Image backdrop;
        readonly Action playButtonSound;
        readonly GardenCanvasLayout authored;
        readonly Sprite[] shopIcons = new Sprite[GardenProgress.Pots.Length + GardenProgress.Seeds.Length];
        Rect lastSafeArea;
        Vector2Int lastSize;

        internal GardenUi(Transform parent, Action playButtonSound, GardenCanvasLayout authored = null)
        {
            this.playButtonSound = playButtonSound;
            this.authored = authored;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = authored != null && authored.roundedSurface != null ? authored.roundedSurface : CreateRoundedSprite();
            droplet = LoadModelIcon("WaterIcon");
            ownsDropletTexture = droplet == null;
            if (ownsDropletTexture)
                droplet = CreateDroplet();
            fertilizer = LoadModelIcon("FertilizerIcon");
            boost = LoadModelIcon("BoostIcon");
            coin = LoadModelIcon("CoinIcon");
            lockIcon = CreateLockIcon();
            for (int i = 0; i < decorIcons.Length; i++)
                decorIcons[i] = LoadModelIcon("DecorIcon" + i);
            bagIcon = CreateHudIcon(false);
            shopIcon = CreateHudIcon(true);
            LoadProductSheet("TinyGarden/ShopIcons", 0, 5);
            LoadProductSheet("TinyGarden/ShopCollection", 5, 5);

            if (authored != null)
            {
                touchLayer = authored.touchLayer;
                backdrop = authored.backdrop;
                safeArea = authored.safeArea;
                Frame = authored.frame;
            }
            else
            {
                var root = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                root.transform.SetParent(parent, false);
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                touchLayer = Rect("World touch area", root.transform);
                touchLayer.anchorMin = Vector2.zero;
                touchLayer.anchorMax = Vector2.one;
                touchLayer.offsetMin = touchLayer.offsetMax = Vector2.zero;
                touchLayer.gameObject.SetActive(false);
                var overlay = Rect("Overlay backdrop", root.transform);
                overlay.anchorMin = Vector2.zero;
                overlay.anchorMax = Vector2.one;
                overlay.offsetMin = overlay.offsetMax = Vector2.zero;
                backdrop = overlay.gameObject.AddComponent<Image>();
                backdrop.enabled = false;
                safeArea = Rect("Safe Area", root.transform);
                Frame = Rect("Portrait layout", safeArea);
                Frame.anchorMin = Frame.anchorMax = new Vector2(.5f, .5f);
                Frame.sizeDelta = new Vector2(600, 1066);
            }

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(parent, false);
            }
            UpdateSafeArea();
        }

        internal bool HasHomeCover => authored != null && authored.cover != null;

        internal bool ShowHome(bool showCover, string play, string missions, Action begin, Action shop, Action journal,
            Action openMissions, Action help)
        {
            if (authored == null)
                return false;
            authored.home.SetActive(true);
            if (authored.homeBackground != null)
                authored.homeBackground.gameObject.SetActive(showCover);
            if (HasHomeCover)
                authored.cover.SetActive(showCover);
            if (authored.homeHeroFrame != null)
                authored.homeHeroFrame.gameObject.SetActive(showCover);
            Bind(authored.play, play, begin);
            Bind(authored.shop, "Shop", shop);
            Bind(authored.journal, "Journal", journal);
            Bind(authored.missions, missions, openMissions);
            Bind(authored.help, authored.homeHeroFrame != null ? "Help" : "How to Play", help);
            return true;
        }

        void Bind(Button button, string title, Action action)
        {
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
                label.text = title;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                playButtonSound();
                action();
            });
        }

        internal bool ShowShop(bool popup, int category, Action close, Action<int> select)
        {
            if (authored == null || authored.shopPage == null)
                return false;

            authored.shopPage.SetActive(true);
            if (authored.shopCatalog != null)
            {
                foreach (Transform item in authored.shopCatalog.content)
                {
                    item.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(item.gameObject);
                }
                authored.shopCatalog.gameObject.SetActive(category != 2);
            }
            authored.shopPopup.SetActive(popup);
            Bind(authored.shopExit, "Close", close);
            BindCategories(authored.shopCategories, category, select);
            return true;
        }

        void BindCategories(Button[] buttons, int category, Action<int> select)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int tab = i;
                var button = buttons[i];
                button.targetGraphic.color = i == category ? Forest : Paper;
                var label = button.GetComponentInChildren<Text>();
                label.color = i == category ? Cream : Forest;
                Bind(button, button.gameObject.name, () => select(tab));
            }
        }

        internal bool ShowArHud(bool showShop, bool showBag, bool bagOpen, Action back, Action shop, Action bag,
            out RectTransform bagButton)
        {
            bagButton = null;
            if (authored == null || authored.arHud == null)
                return false;

            authored.arHud.SetActive(true);
            if (authored.arFlipCamera != null)
                authored.arFlipCamera.gameObject.SetActive(false);
            if (authored.arGardens != null)
                authored.arGardens.gameObject.SetActive(false);
            authored.arShop.gameObject.SetActive(showShop);
            authored.arBag.gameObject.SetActive(showBag);
            authored.bagDrawer.gameObject.SetActive(showBag && bagOpen);
            Bind(authored.arBack, "Back", back);
            Bind(authored.arShop, "Shop", shop);
            Bind(authored.arBag, "Bag", bag);
            authored.arBag.targetGraphic.color = bagOpen ? Sage : Color.white;
            if (showBag)
                bagButton = (RectTransform)authored.arBag.transform;
            return true;
        }

        internal void ShowCameraFlip(Action flip, bool enabled = true)
        {
            if (authored?.arFlipCamera == null)
            {
                Button("Flip", 492, 104, 72, 58, flip, enabled: enabled);
                return;
            }

            authored.arFlipCamera.gameObject.SetActive(true);
            authored.arFlipCamera.interactable = enabled;
            Bind(authored.arFlipCamera, "Flip Camera", flip);
        }

        internal void ShowGardenPickerButton(Action open)
        {
            if (authored?.arGardens == null)
                return;
            authored.arGardens.gameObject.SetActive(true);
            Bind(authored.arGardens, "Nearby Gardens", open);
        }

        internal bool ShowGardenPicker(int count, Action close, Action scan,
            Func<int, (string Name, string Details, bool Active)> describe, Action<int> select)
        {
            var panel = authored?.gardenPicker;
            if (panel?.root == null)
                return false;
            panel.root.SetActive(true);
            panel.root.transform.SetAsLastSibling();
            panel.summary.text = count == 0 ? "No saved gardens detected nearby." :
                count == 1 ? "1 garden nearby" : $"{count} gardens nearby";
            Bind(panel.close, "×", close);
            Bind(panel.action, "Scan Again", scan);
            var list = panel.list;
            list.StopMovement();
            for (int index = list.content.childCount - 1; index >= 0; index--)
            {
                var child = list.content.GetChild(index).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
            float stride = panel.row.sizeDelta.y + 9;
            list.content.sizeDelta = new Vector2(list.content.sizeDelta.x, Mathf.Max(list.viewport.rect.height, count * stride));
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var entry = describe(index);
                var row = UnityEngine.Object.Instantiate(panel.row, list.content, false);
                row.anchoredPosition = new Vector2(0, -i * stride);
                row.Find("Garden title").GetComponent<Text>().text = entry.Name;
                row.Find("Garden details").GetComponent<Text>().text = entry.Details;
                var button = row.GetComponent<Button>();
                if (entry.Active)
                    button.targetGraphic.color = Sage;
                Bind(button, entry.Name, () => select(index));
                row.gameObject.SetActive(true);
            }
            list.verticalNormalizedPosition = 1;
            return true;
        }

        internal bool ShowBag(int category, string hint, Action<int> select, out RectTransform drawer, out Text hintLabel)
        {
            drawer = authored != null ? authored.bagDrawer : null;
            hintLabel = authored != null ? authored.bagHint : null;
            if (drawer == null)
                return false;
            hintLabel.text = hint;
            BindCategories(authored.bagCategories, category, select);
            return true;
        }

        static Sprite LoadModelIcon(string name)
        {
            var texture = Resources.Load<Texture2D>("TinyGarden/" + name);
            return texture != null ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect) : null;
        }

        void LoadProductSheet(string resource, int start, int columns)
        {
            var atlas = Resources.Load<Texture2D>(resource);
            if (atlas == null)
                return;

            float width = atlas.width / (float)columns;
            float height = atlas.height / 2f;
            for (int row = 0; row < 2; row++)
            for (int column = 0; column < columns; column++)
            {
                var rect = new UnityEngine.Rect(column * width, (1 - row) * height, width, height);
                int index = start + column + (row == 1 ? GardenProgress.Pots.Length : 0);
                shopIcons[index] = Sprite.Create(atlas, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
        }

        internal void UpdateSafeArea()
        {
            var area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size.x <= 0 || size.y <= 0 || area.width <= 0 || area.height <= 0 ||
                (size == lastSize && area == lastSafeArea))
                return;

            lastSize = size;
            lastSafeArea = area;
            safeArea.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
            safeArea.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            float scale = Mathf.Min(safeArea.rect.width / 600, safeArea.rect.height / 1066);
            Frame.localScale = Vector3.one * scale;
            if (HasHomeCover && scale > 0)
            {
                var home = (RectTransform)authored.home.transform;
                float extraHeight = Mathf.Max(0, safeArea.rect.height / scale - 1066);
                home.offsetMin = new Vector2(0, -extraHeight * .5f);
                if (authored.homeHeroFrame != null)
                {
                    float room = Mathf.Min(160, extraHeight * .5f);
                    authored.homeHeroFrame.sizeDelta = new Vector2(460, 623 + room);
                }
            }
        }

        internal void SetOverlay(bool open, bool dim = false)
        {
            backdrop.color = dim ? new Color(.12f, .19f, .14f, .52f) : Cream;
            backdrop.enabled = open;
        }

        internal void Clear()
        {
            if (authored?.secondaryBackground != null)
                authored.secondaryBackground.gameObject.SetActive(false);
            if (authored?.homeBackground != null)
                authored.homeBackground.gameObject.SetActive(false);
            if (authored?.featurePanels != null)
                foreach (var panel in authored.featurePanels)
                    if (panel.root != null)
                        panel.root.SetActive(false);

            for (int i = Frame.childCount - 1; i >= 0; i--)
            {
                GameObject child = Frame.GetChild(i).gameObject;
                child.SetActive(false);
                if (authored == null || (child != authored.home && child != authored.shopPage && child != authored.arHud && child != authored.gardenPicker?.root &&
                    (authored.featurePanels == null || !Array.Exists(authored.featurePanels, panel => panel.root == child)) &&
                    (authored.guidePanels == null || !Array.Exists(authored.guidePanels, panel => panel.root == child))))
                    UnityEngine.Object.Destroy(child);
            }
        }

        internal RectTransform Panel(string name, float x, float y, float w, float h, Color color, Transform parent = null)
        {
            var node = Place(name, parent ?? Frame, x, y, w, h);
            var image = node.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return node;
        }

        internal RectTransform ProductIcon(int index, float x, float y, float size, Color tile, Transform parent = null)
        {
            var panel = Panel("Product thumbnail", x, y, size, size, tile, parent);
            var sprite = shopIcons[index];
            if (sprite == null)
                return panel;

            var image = Place("Product illustration", panel, 0, 0, size, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return panel;
        }

        internal RectTransform FertilizerIcon(float x, float y, float size, Color tile, Transform parent = null, bool premium = false)
        {
            var icon = Panel("Fertilizer thumbnail", x, y, size, size, tile, parent);
            var sprite = premium ? boost : fertilizer;
            if (sprite != null)
            {
                AddModelIcon("Vinyl fertilizer", sprite, 0, 0, size, icon);
                return icon;
            }
            Panel("Packet seam", size * .23f, size * .13f, size * .54f, size * .14f,
                GardenArt.Hex(0xA45F42), icon);
            Panel("Fertilizer packet", size * .20f, size * .22f, size * .60f, size * .64f,
                GardenArt.Hex(0xCB8660), icon);
            Panel("Packet label", size * .24f, size * .41f, size * .52f, size * .24f, Cream, icon);
            Label("NPK", size * .24f, size * .41f, size * .52f, size * .24f,
                Mathf.RoundToInt(size * .18f), Forest, true, TextAnchor.MiddleCenter, icon);
            return icon;
        }

        internal RectTransform DecorIcon(int index, float x, float y, float size, Color tile, Transform parent = null)
        {
            var panel = Panel("Decor thumbnail", x, y, size, size, tile, parent);
            if (decorIcons[index] != null)
                AddModelIcon("Vinyl decor", decorIcons[index], 0, 0, size, panel);
            return panel;
        }

        internal void CoinIcon(float x, float y, float size, Transform parent = null)
        {
            if (coin != null)
                AddModelIcon("Vinyl coin", coin, x, y, size, parent ?? Frame);
            else
                Panel("Coin face", x, y, size, size, Honey, parent);
        }

        internal void CoinValue(int value, float x, float y, float width, float height, int fontSize,
            Color color, Transform parent = null)
        {
            float size = Mathf.Min(height, fontSize * 1.65f);
            CoinIcon(x, y + (height - size) * .5f, size, parent);
            Label(value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture),
                x + size + 4, y, width - size - 4, height, fontSize, color, true, parent: parent);
        }

        internal Button PriceButton(string action, int price, float x, float y, float width, float height,
            Action click, bool primary, bool enabled, bool locked = false, Transform parent = null)
        {
            var button = Button(action, x, y, width, height, click, primary, enabled, parent);
            FormatPrice(button, price, locked);
            return button;
        }

        void FormatPrice(Button button, int price, bool locked)
        {
            var rect = (RectTransform)button.transform;
            float height = rect.rect.height;
            float width = rect.rect.width;
            var label = button.GetComponentInChildren<Text>(true);
            const float gap = 6;
            int font = Mathf.Min(label.fontSize, 21);
            float coinSize = Mathf.Min(height, font * 1.65f);
            string amount = price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            var settings = label.GetGenerationSettings(Vector2.zero);
            settings.fontSize = font;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            float amountWidth = label.cachedTextGeneratorForLayout.GetPreferredWidth(amount, settings) / label.pixelsPerUnit;
            float leadingWidth = locked ? 26 : Mathf.Ceil(label.preferredWidth);
            float x = (width - leadingWidth - gap - coinSize - 4 - amountWidth) * .5f;
            label.alignment = TextAnchor.MiddleCenter;
            label.enabled = !locked;
            label.rectTransform.anchoredPosition = new Vector2(x, 0);
            label.rectTransform.sizeDelta = new Vector2(leadingWidth + 1, height);
            if (locked)
                AddModelIcon("Red level lock", lockIcon, x, (height - 26) * .5f, 26, rect);
            CoinValue(price, x + leadingWidth + gap, 0, coinSize + 6 + amountWidth, height, font, label.color, rect);
        }

        static void AddModelIcon(string name, Sprite sprite, float x, float y, float size, Transform parent)
        {
            var image = Place(name, parent, x, y, size, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
        }

        internal void EnableWorldTouch(Action<Vector2> tap, Action<Vector2> hold, Action<Vector2> move, Action<Vector2> release)
        {
            var background = touchLayer.gameObject.AddComponent<Image>();
            background.color = Color.clear;
            var input = touchLayer.gameObject.AddComponent<GardenWorldTouch>();
            input.Tap = tap;
            input.Hold = hold;
            input.Move = move;
            input.Release = release;
            touchLayer.gameObject.SetActive(true);
        }

        internal RectTransform WaterIcon(float x, float y, float size, Transform parent)
        {
            var node = Place("Water drop", parent, x, y, size, size);
            var graphic = node.gameObject.AddComponent<Image>();
            graphic.sprite = droplet;
            graphic.raycastTarget = false;
            return node;
        }

        internal RectTransform HudIconButton(string title, bool shop, float x, float y, float size, Action action, bool selected = false)
        {
            var button = Button(title, x, y, size, size, action, selected);
            button.GetComponentInChildren<Text>().enabled = false;
            float iconSize = size * .58f;
            var icon = Place("HUD icon", button.transform, (size - iconSize) / 2, (size - iconSize) / 2,
                iconSize, iconSize).gameObject.AddComponent<Image>();
            icon.sprite = shop ? shopIcon : bagIcon;
            icon.color = selected ? Cream : Forest;
            icon.raycastTarget = false;
            return (RectTransform)button.transform;
        }

        internal ScrollRect HorizontalList(float x, float y, float width, float height, float contentWidth)
            => ScrollList("Bag carousel", x, y, width, height, contentWidth, height, true);

        internal bool ShowGuide(int index, string summary, Action close, string actionTitle = null, Action action = null)
        {
            if (authored?.guidePanels == null || index >= authored.guidePanels.Length)
                return false;
            var panel = authored.guidePanels[index];
            panel.root.SetActive(true);
            panel.summary.text = summary;
            Bind(panel.close, "‹", close);
            if (panel.action != null)
                Bind(panel.action, actionTitle, action);
            return true;
        }

        internal ScrollRect GuideList(int index, float x, float y, float width, float height, float contentHeight)
        {
            if (authored?.guidePanels == null || index >= authored.guidePanels.Length)
                return ScrollList("Guide list", x, y, width, height, width, contentHeight, false);

            var list = authored.guidePanels[index].list;
            list.onValueChanged.RemoveAllListeners();
            list.StopMovement();
            for (int i = list.content.childCount - 1; i >= 0; i--)
            {
                var child = list.content.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            list.content.sizeDelta = new Vector2(list.content.sizeDelta.x, contentHeight);
            list.verticalNormalizedPosition = 1;
            return list;
        }

        internal ScrollRect ShopList(float x, float y, float width, float height, int itemCount)
        {
            if (authored == null || authored.shopCatalog == null)
                return ScrollList("Shop catalog", x, y, width, height, width, itemCount * 190, false);
            var content = authored.shopCatalog.content;
            var grid = content.GetComponent<GridLayoutGroup>();
            float contentHeight = itemCount * 190;
            if (grid != null)
            {
                int rows = Mathf.CeilToInt(itemCount / (float)grid.constraintCount);
                contentHeight = grid.padding.vertical + rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y;
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, contentHeight);
            return authored.shopCatalog;
        }

        internal readonly struct ShopAction
        {
            internal readonly string Label;
            internal readonly bool Enabled;
            internal readonly Action Click;
            internal readonly int? Price;
            internal readonly bool Locked;

            internal ShopAction(string label, bool enabled, Action click, int? price = null, bool locked = false)
            {
                Label = label;
                Enabled = enabled;
                Click = click;
                Price = price;
                Locked = locked;
            }
        }

        internal bool ShowShopItem(int index, float y, Transform parent, string title, string status, bool selected,
            ShopAction primary, ShopAction secondary = default, int decor = -1)
        {
            if (authored == null || authored.shopRowTemplate == null)
                return false;
            var row = UnityEngine.Object.Instantiate(authored.shopRowTemplate, parent, false);
            row.name = title;
            row.anchoredPosition = new Vector2(0, -y);
            row.GetComponent<Image>().color = selected ? new Color32(222, 237, 201, 255) : Paper;
            var thumbnail = row.Find("Thumbnail").GetComponent<Image>();
            thumbnail.sprite = decor >= 0 ? decorIcons[decor] : shopIcons[index];
            if (parent.GetComponent<GridLayoutGroup>() != null)
            {
                var tile = row.Find("Thumbnail tile").GetComponent<Image>();
                tile.color = decor >= 0 ? new Color32(233, 223, 248, 255) :
                    index >= GardenProgress.Pots.Length ? new Color32(226, 239, 205, 255) : new Color32(249, 232, 194, 255);
            }
            row.Find("Item name").GetComponent<Text>().text = title;
            var details = row.Find("Item status").GetComponent<Text>();
            details.text = status;
            details.color = Muted;
            BindShopAction(row.Find("Primary action").GetComponent<Button>(), primary, true);
            BindShopAction(row.Find("Secondary action").GetComponent<Button>(), secondary, false);
            row.gameObject.SetActive(true);
            return true;
        }

        void BindShopAction(Button button, ShopAction action, bool primary)
        {
            button.gameObject.SetActive(action.Click != null);
            if (action.Click == null)
                return;
            button.interactable = action.Enabled;
            button.targetGraphic.color = action.Enabled && primary ? Forest : Sage;
            button.GetComponentInChildren<Text>(true).color = action.Enabled && primary ? Cream : Ink;
            Bind(button, action.Label, action.Click);
            if (action.Price is int price)
                FormatPrice(button, price, action.Locked);
        }

        ScrollRect ScrollList(string name, float x, float y, float width, float height,
            float contentWidth, float contentHeight, bool horizontal)
        {
            var list = Place(name, Frame, x, y, width, height);
            var raycast = list.gameObject.AddComponent<Image>();
            raycast.color = Color.clear;
            list.gameObject.AddComponent<RectMask2D>();
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = list;
            scroll.content = Place("Items", list, 0, 0, contentWidth, contentHeight);
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            return scroll;
        }

        static Sprite CreateHudIcon(bool shop)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + .5f) / size, (y + .5f) / size);
                float d;
                if (shop)
                {
                    float wall = RoundedDistance(p, new Vector2(.50f, .38f), new Vector2(.30f, .27f), .045f);
                    float door = RoundedDistance(p, new Vector2(.52f, .23f), new Vector2(.083f, .16f), .025f);
                    wall = Mathf.Max(wall, -door);
                    float awning = RoundedDistance(p, new Vector2(.50f, .70f),
                        new Vector2(.32f + (.7f - p.y) * .34f, .14f), .05f);
                    float stripes = Mathf.Min(Mathf.Abs(p.x - .35f), Mathf.Abs(p.x - .65f)) - .018f;
                    d = Mathf.Min(wall, Mathf.Max(awning, -stripes));
                }
                else
                {
                    float body = RoundedDistance(p, new Vector2(.50f, .42f), new Vector2(.32f, .28f), .12f);
                    float handle = Mathf.Abs(RoundedDistance(p, new Vector2(.50f, .72f),
                        new Vector2(.16f, .14f), .10f)) - .034f;
                    float clasp = RoundedDistance(p, new Vector2(.50f, .47f), new Vector2(.077f, .045f), .025f);
                    d = Mathf.Min(Mathf.Max(body, -clasp), handle);
                }
                byte alpha = (byte)(255 * Mathf.Clamp01(.5f - d * size));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), Vector2.one * .5f);
        }

        static float RoundedDistance(Vector2 point, Vector2 center, Vector2 half, float radius)
        {
            Vector2 offset = point - center;
            Vector2 q = new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) - half + Vector2.one * radius;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude +
                Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
        }

        static Sprite CreateLockIcon()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            var red = new Color32(171, 53, 42, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new((x + .5f) / size, (y + .5f) / size);
                float body = RoundedDistance(point, new Vector2(.5f, .34f), new Vector2(.32f, .23f), .09f);
                float shackle = Mathf.Abs(RoundedDistance(point, new Vector2(.5f, .63f),
                    new Vector2(.205f, .245f), .20f)) - .045f;
                float keyhole = Mathf.Min(Vector2.Distance(point, new Vector2(.5f, .37f)) - .052f,
                    RoundedDistance(point, new Vector2(.5f, .315f), new Vector2(.027f, .067f), .025f));
                float shape = Mathf.Max(Mathf.Min(body, shackle), -keyhole);
                red.a = (byte)(255 * Mathf.Clamp01(.5f - shape * size));
                pixels[y * size + x] = red;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
        }

        static Sprite CreateDroplet()
        {
            const int size = 48;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2 - 1;
                float v = (y + .5f) / size;
                float width = v < .39f ? .73f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((v - .39f) / .35f, 2))) :
                    .73f * (1 - Mathf.Pow((v - .39f) / .59f, 1.25f));
                float alpha = width > 0 ? Mathf.Clamp01((width - Mathf.Abs(u)) * 24) : 0;
                var color = (Color32)Color.Lerp(new Color32(45, 128, 184, 255), new Color32(139, 209, 236, 255), v);
                color.a = (byte)(alpha * 255);
                pixels[y * size + x] = color;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), Vector2.one * .5f);
        }

        internal RectTransform Card(string name, float x, float y, float w, float h, Color color)
        {
            var card = Panel(name, x, y, w, h, color);
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.10f, .18f, .11f, .07f);
            shadow.effectDistance = new Vector2(0, -2);
            return card;
        }

        internal Text Label(string value, float x, float y, float w, float h, int size, Color color,
            bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft, Transform parent = null)
        {
            var node = Place(value, parent ?? Frame, x, y, w, h);
            var text = node.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            return text;
        }

        internal Button Button(string title, float x, float y, float w, float h, Action click,
            bool primary = false, bool enabled = true, Transform parent = null)
        {
            bool highlighted = primary && enabled;
            Color surface = !enabled ? new Color32(224, 226, 215, 255) : highlighted ? Forest : Paper;
            var panel = Panel(title, x, y, w, h, surface, parent);
            var image = panel.GetComponent<Image>();
            image.raycastTarget = true;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.92f, .96f, .85f);
            colors.pressedColor = new Color(.78f, .86f, .69f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = enabled;
            button.onClick.AddListener(() =>
            {
                if (!button.interactable)
                    return;
                playButtonSound();
                click();
            });
            Label(title, 5, 0, w - 10, h, h >= 64 ? 26 : 21, !enabled ? Muted : highlighted ? Cream : Ink,
                true, TextAnchor.MiddleCenter, panel);
            return button;
        }

        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        static RectTransform Place(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        static Sprite CreateRoundedSprite()
        {
            const int size = 64;
            const float radius = 15;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius));
                float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));
                byte alpha = (byte)(255 * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, new Vector4(23, 23, 23, 23));
        }

        internal void Dispose()
        {
            foreach (var icon in shopIcons)
                if (icon != null)
                    UnityEngine.Object.Destroy(icon);
            UnityEngine.Object.Destroy(bagIcon.texture);
            UnityEngine.Object.Destroy(bagIcon);
            UnityEngine.Object.Destroy(shopIcon.texture);
            UnityEngine.Object.Destroy(shopIcon);
            if (ownsDropletTexture)
                UnityEngine.Object.Destroy(droplet.texture);
            UnityEngine.Object.Destroy(droplet);
            UnityEngine.Object.Destroy(fertilizer);
            UnityEngine.Object.Destroy(boost);
            UnityEngine.Object.Destroy(coin);
            UnityEngine.Object.Destroy(lockIcon.texture);
            UnityEngine.Object.Destroy(lockIcon);
            foreach (var icon in decorIcons)
                UnityEngine.Object.Destroy(icon);
            if (authored == null || rounded != authored.roundedSurface)
            {
                UnityEngine.Object.Destroy(rounded.texture);
                UnityEngine.Object.Destroy(rounded);
            }
        }
    }
}
