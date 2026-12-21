using TinyGarden;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class TinyGardenCanvasAuthoring
{
    const string PrefabPath = "Assets/Prefabs/UI/Tiny Garden Canvas.prefab";
    static readonly Color Paper = new Color32(255, 254, 247, 255);
    static readonly Color Forest = new Color32(37, 75, 56, 255);
    static readonly Color Border = new Color32(219, 225, 210, 255);

    [MenuItem("Tiny Garden/Install Editable UI Canvas")]
    public static void Install()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "UI");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? CreatePrefab();
        foreach (var name in new[] { "MainMenu", "ARGame", "Complete" })
        {
            string path = $"Assets/Scenes/{name}.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.IsValid() && scene.isLoaded;
            if (!alreadyOpen)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<GardenScreen>(out var screen))
                    continue;
                var settings = new SerializedObject(screen);
                var canvas = settings.FindProperty("canvasLayout");
                if (canvas.objectReferenceValue != null)
                    break;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var layout = instance.GetComponent<GardenCanvasLayout>();
                layout.home.SetActive(name == "MainMenu");
                PrefabUtility.RecordPrefabInstancePropertyModifications(layout.home);
                canvas.objectReferenceValue = layout;
                settings.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                break;
            }
            if (!alreadyOpen)
                EditorSceneManager.CloseScene(scene, true);
        }
        AssetDatabase.SaveAssets();
    }

    static GameObject CreatePrefab()
    {
        var root = new GameObject("Tiny Garden Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(GardenCanvasLayout));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(600, 1066);
        scaler.matchWidthOrHeight = .5f;

        var layout = root.GetComponent<GardenCanvasLayout>();
        layout.touchLayer = Stretch("World Touch", root.transform);
        layout.touchLayer.gameObject.SetActive(false);
        layout.backdrop = Stretch("Backdrop", root.transform).gameObject.AddComponent<Image>();
        layout.backdrop.enabled = false;
        layout.safeArea = Stretch("Safe Area", root.transform);
        layout.frame = Rect("Portrait Frame", layout.safeArea);
        layout.frame.anchorMin = layout.frame.anchorMax = Vector2.one * .5f;
        layout.frame.sizeDelta = new Vector2(600, 1066);

        var home = Stretch("Home Menu", layout.frame);
        layout.home = home.gameObject;
        Label("Title", "Tiny Garden", home, 42, 128, 516, 112, 69, Forest, TextAnchor.MiddleCenter);
        var rule = Place("Title rule", home, 254, 242, 92, 4).gameObject.AddComponent<Image>();
        rule.color = Forest;
        rule.raycastTarget = false;
        layout.play = MakeButton("Play", home, 42, 785, 516, 82, true);
        layout.shop = MakeButton("Shop", home, 42, 885, 250, 61, false);
        layout.journal = MakeButton("Journal", home, 308, 885, 250, 61, false);
        layout.missions = MakeButton("Missions", home, 42, 954, 250, 61, false);
        layout.help = MakeButton("How to Play", home, 308, 954, 250, 61, false);
        AddHomeArt(layout);
        AuthorGardenPicker(layout);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    [MenuItem("Tiny Garden/Apply Home Artwork")]
    public static void ApplyHomeArtwork()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            if (AddHomeArt(root.GetComponent<GardenCanvasLayout>()))
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static bool AddHomeArt(GardenCanvasLayout layout)
    {
        const string artPath = "Assets/TinyGarden/UI/";
        var coverTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(artPath + "GardenCover.png");
        var navigation = AssetDatabase.LoadAssetAtPath<Texture2D>(artPath + "GardenNavigation.png");
        if (coverTexture == null || navigation == null)
            return false;

        Color[] tileColors = { new Color32(249, 231, 189, 255), new Color32(228, 239, 210, 255),
            new Color32(252, 222, 198, 255), new Color32(229, 235, 222, 255) };
        var tiles = new[] { layout.shop, layout.journal, layout.missions, layout.help };
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i].targetGraphic.color = tileColors[i];
            tiles[i].transform.Find("Fill").gameObject.SetActive(false);
        }

        if (layout.cover == null)
        {
            var cover = Place("Gardener illustration", layout.home.transform, 60, 270, 480, 480);
            var image = cover.gameObject.AddComponent<RawImage>();
            image.texture = coverTexture;
            image.raycastTarget = false;
            layout.cover = cover.gameObject;
        }

        var buttons = new[] { layout.shop, layout.journal, layout.missions, layout.help };
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = new Vector2(42 + i * 132, 178);
            rect.sizeDelta = new Vector2(120, 118);
            ((RectTransform)button.transform.Find("Fill")).sizeDelta = new Vector2(118, 116);

            var iconNode = button.transform.Find("Illustrated icon");
            var icon = iconNode != null ? iconNode.GetComponent<RawImage>()
                : Place("Illustrated icon", rect, 27, 9, 66, 66).gameObject.AddComponent<RawImage>();
            icon.rectTransform.anchoredPosition = new Vector2(27, -9);
            icon.rectTransform.sizeDelta = new Vector2(66, 66);
            icon.texture = navigation;
            icon.uvRect = new Rect(i % 2 * .5f, (1 - i / 2) * .5f, .5f, .5f);
            icon.raycastTarget = false;
            var label = button.GetComponentInChildren<Text>();
            label.rectTransform.anchoredPosition = new Vector2(3, -77);
            label.rectTransform.sizeDelta = new Vector2(114, 32);
            label.fontSize = 18;
        }
        AnchorToBottom(layout.play);
        if (layout.shopPage == null)
            AuthorShopAndHud(layout, artPath);
        if (layout.shopPage != null && layout.shopRowTemplate == null)
            AuthorShopCatalog(layout);
        if (layout.featurePanels == null || layout.featurePanels.Length != 3)
            AuthorFeaturePanels(layout, artPath);
        if (layout.streetMap == null && layout.featurePanels?.Length == 3)
            AuthorStreetMap(layout);
        if (layout.streetMap != null && layout.featurePanels[2].root.transform.parent != layout.safeArea)
            ExpandStreetMap(layout);
        if (layout.guidePanels?.Length != 3)
            AuthorGuidePages(layout, artPath);
        ApplyRoundedSurfaces(layout, artPath + "RoundedSurface.png");
        ApplyGameArt(layout, artPath);
        AuthorCameraSwitchButton(layout);
        return true;
    }

    static void AuthorFeaturePanels(GardenCanvasLayout layout, string artPath)
    {
        var icons = AssetDatabase.LoadAssetAtPath<Texture2D>(artPath + "GardenBookIcons.png");
        if (icons == null)
            return;

        var cover = (RectTransform)layout.cover.transform;
        cover.anchoredPosition = new Vector2(80, -264);
        cover.sizeDelta = new Vector2(440, 440);
        DeleteChild(layout.home.transform, "Garden Book");
        DeleteChild(layout.arHud.transform, "Decor");
        DeleteChild(layout.frame, "Garden Book Page");
        DeleteChild(layout.shopPage.transform, "Garden Decor");
        layout.shopCategories = AddDecorTab(layout.shopCategories, layout.shopPage.transform, 36, 242, 59, 528, icons);
        layout.bagCategories = AddDecorTab(layout.bagCategories, layout.bagDrawer, 23, 50, 45, 502, icons);

        layout.featureButtons = new Button[3];
        layout.featurePanels = new GardenFeaturePanel[3];
        string[] titles = { "Cat Orders", "Flower Collection", "Garden Map" };
        string[] tabs = { "Orders", "Collection", "Map" };
        Color[] accents = { new Color32(252, 226, 192, 255), new Color32(235, 227, 248, 255),
            new Color32(228, 239, 210, 255) };
        for (int i = 0; i < titles.Length; i++)
        {
            var uv = new Rect(i % 2 * .5f, (1 - i / 2) * .5f, .5f, .5f);
            var button = MakeButton(tabs[i], layout.home.transform, 42 + i * 176, 716, 164, 57, true);
            button.targetGraphic.color = accents[i];
            var caption = button.GetComponentInChildren<Text>();
            caption.color = Forest;
            caption.fontSize = 18;
            caption.rectTransform.anchoredPosition = new Vector2(49, 0);
            caption.rectTransform.sizeDelta = new Vector2(110, 57);
            Artwork("Feature icon", button.transform, icons, uv, 8, 7, 43);
            layout.featureButtons[i] = button;

            bool popup = i == 2;
            var page = Stretch(titles[i] + (popup ? " Popup" : " Page"), layout.frame);
            if (popup)
            {
                var shade = Stretch("Map scrim", page).gameObject.AddComponent<Image>();
                shade.color = new Color(.12f, .19f, .14f, .50f);
                shade.raycastTarget = true;
                Surface("Popup panel", page, 23, 235, 554, 572, Paper);
            }
            float top = popup ? 254 : 118;
            Surface("Feature header", page, 36, top, 528, 121, accents[i]);
            Label("Page title", titles[i], page, 54, top + 4, 396, 62, 36, Forest, TextAnchor.MiddleLeft);
            var summary = Label("Summary", "", page, 55, top + 65, 415, 44, 19, Forest, TextAnchor.MiddleLeft);
            Artwork("Header illustration", page, icons, uv, 466, top + 18, 83);
            var close = MakeButton("Close", page, popup ? 481 : 34, popup ? 746 : 34, 65, 51, true);

            float listY = popup ? 389 : 255;
            float height = popup ? 340 : 748;
            var viewport = Surface("Feature list", page, 36, listY, 528, height, Color.clear);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = viewport.gameObject.AddComponent<ScrollRect>();
            list.viewport = viewport.rectTransform;
            list.content = Place("Entries", viewport.transform, 0, 0, 528, height);
            list.horizontal = false;
            list.movementType = ScrollRect.MovementType.Clamped;

            float rowHeight = popup ? 98 : i == 1 ? 129 : 165;
            var row = Surface("Entry Template", page, 36, listY, 528, rowHeight - 8, Paper).rectTransform;
            Artwork("Tab illustration", row, icons, uv, 13, 10, popup ? 61 : 75);
            Surface("Item illustration", row, 13, 10, 75, 75, Color.clear).preserveAspect = true;
            Label("Entry title", "", row, 100, 7, 408, 34, 25, Forest, TextAnchor.MiddleLeft);
            Label("Entry details", "", row, 100, 42, 414, 39, 18, Forest, TextAnchor.MiddleLeft);
            if (!popup)
                MakeButton("Primary", row, 257, rowHeight - 53, 254, 38, true).GetComponentInChildren<Text>().fontSize = 17;
            row.gameObject.SetActive(false);
            layout.featurePanels[i] = new GardenFeaturePanel
            { root = page.gameObject, close = close, summary = summary, list = list, row = row };
            page.gameObject.SetActive(false);
        }
    }

    static void DeleteChild(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
    }

    static Button[] AddDecorTab(Button[] previous, Transform parent, int left, int y, int height, int width, Texture2D icons)
    {
        int size = (width - 24) / 4;
        var tabs = new Button[4];
        for (int i = 0; i < tabs.Length; i++)
        {
            var button = i < previous.Length ? previous[i] : MakeButton("Decor", parent, left, y, size, height, true);
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(left + i * (size + 8), -y);
            rect.sizeDelta = new Vector2(size, height);
            var art = button.transform.Find("Category illustration");
            if (i == 3 && art == null)
                art = Artwork("Category illustration", button.transform, icons, new Rect(.5f, 0, .5f, .5f),
                    4, 8, 28).transform;
            if (art is RectTransform graphic)
            {
                graphic.anchoredPosition = new Vector2(4, -(height - 28) / 2f);
                graphic.sizeDelta = new Vector2(28, 28);
            }
            var label = button.GetComponentInChildren<Text>();
            int offset = art == null ? 4 : 34;
            label.rectTransform.anchoredPosition = new Vector2(offset, 0);
            label.rectTransform.sizeDelta = new Vector2(size - offset - 4, height);
            label.fontSize = 17;
            tabs[i] = button;
        }
        return tabs;
    }

    static void AuthorStreetMap(GardenCanvasLayout layout)
    {
        var panel = layout.featurePanels[2];
        var parent = panel.root.transform;
        panel.list.gameObject.SetActive(false);
        var close = (RectTransform)panel.close.transform;
        close.anchoredPosition = new Vector2(438, -746);
        close.sizeDelta = new Vector2(108, 51);
        var closeLabel = panel.close.GetComponentInChildren<Text>();
        closeLabel.rectTransform.sizeDelta = new Vector2(98, 51);
        closeLabel.fontSize = 20;

        var map = Surface("Street map viewport", parent, 37, 386, 526, 312, new Color32(217, 231, 213, 255));
        map.raycastTarget = true;
        map.gameObject.AddComponent<RectMask2D>();
        var layer = Rect("Tiles and markers", map.transform);
        layer.anchorMin = layer.anchorMax = layer.pivot = Vector2.one * .5f;
        var marker = MakeButton("Marker template", layer, 0, 0, 42, 42, true);
        var markerRect = (RectTransform)marker.transform;
        markerRect.anchorMin = markerRect.anchorMax = markerRect.pivot = Vector2.one * .5f;
        marker.GetComponentInChildren<Text>().fontSize = 18;
        marker.gameObject.SetActive(false);
        var plus = MakeButton("+", parent, 500, 395, 50, 47, true);
        var minus = MakeButton("−", parent, 500, 450, 50, 47, true);
        var credit = MakeButton("© OpenStreetMap contributors", parent, 48, 663, 253, 28, false);
        credit.GetComponentInChildren<Text>().fontSize = 14;
        UnityEditor.Events.UnityEventTools.AddStringPersistentListener(credit.onClick, Application.OpenURL,
            "https://www.openstreetmap.org/copyright");
        var status = Label("Map status", "", parent, 45, 704, 506, 37, 18, Forest, TextAnchor.MiddleLeft);

        layout.streetMap = map.gameObject.AddComponent<GardenStreetMap>();
        var settings = new SerializedObject(layout.streetMap);
        settings.FindProperty("canvas").objectReferenceValue = layer;
        settings.FindProperty("status").objectReferenceValue = status;
        settings.FindProperty("zoomIn").objectReferenceValue = plus;
        settings.FindProperty("zoomOut").objectReferenceValue = minus;
        settings.FindProperty("markerTemplate").objectReferenceValue = marker;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    static void ExpandStreetMap(GardenCanvasLayout layout)
    {
        var panel = layout.featurePanels[2];
        var page = (RectTransform)panel.root.transform;
        page.name = "Garden Map Screen";
        page.SetParent(layout.safeArea, false);
        page.SetAsLastSibling();
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;

        DeleteChild(page, "Map scrim");
        DeleteChild(page, "Popup panel");
        DeleteChild(page, "Feature header");
        DeleteChild(page, "Header illustration");
        var viewport = (RectTransform)layout.streetMap.transform;
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        viewport.SetAsFirstSibling();

        var header = Surface("Map header", page, 0, 0, 1, 88, Paper).rectTransform;
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.sizeDelta = new Vector2(0, 88);
        header.SetSiblingIndex(1);
        Pin((RectTransform)panel.close.transform, new Vector2(0, 1), new Vector2(16, -17), new Vector2(53, 53));
        var buttonLabel = panel.close.GetComponentInChildren<Text>();
        buttonLabel.rectTransform.sizeDelta = new Vector2(43, 53);
        buttonLabel.fontSize = 31;
        var title = page.Find("Page title").GetComponent<Text>();
        title.fontSize = 33;
        Pin(title.rectTransform, new Vector2(0, 1), new Vector2(83, -11), new Vector2(500, 37));
        Pin(panel.summary.rectTransform, new Vector2(0, 1), new Vector2(83, -49), new Vector2(500, 26));

        Pin((RectTransform)page.Find("+"), Vector2.one, new Vector2(-16, -108), new Vector2(50, 47));
        Pin((RectTransform)page.Find("−"), Vector2.one, new Vector2(-16, -162), new Vector2(50, 47));
        Pin((RectTransform)page.Find("© OpenStreetMap contributors"), Vector2.zero,
            new Vector2(14, 12), new Vector2(253, 28));
        var footer = Surface("Map status background", page, 0, 0, 1, 42, Paper).rectTransform;
        footer.anchorMax = Vector2.right;
        footer.anchorMin = footer.pivot = Vector2.zero;
        footer.anchoredPosition = Vector2.up * 49;
        footer.sizeDelta = new Vector2(0, 42);
        var status = (RectTransform)page.Find("Map status");
        footer.SetSiblingIndex(status.GetSiblingIndex());
        Pin(status, Vector2.zero, new Vector2(17, 49), new Vector2(480, 42));
    }

    static void Pin(RectTransform item, Vector2 anchor, Vector2 position, Vector2 size)
    {
        item.anchorMin = item.anchorMax = item.pivot = anchor;
        item.anchoredPosition = position;
        item.sizeDelta = size;
    }

    static void ApplyGameArt(GardenCanvasLayout layout, string path)
    {
        var hero = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "GardenHeroVinyl.png");
        var logo = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "GardenWordmarkVinyl.png");
        if (hero == null || logo == null)
            return;

        var home = layout.home.transform;
        var background = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "GardenBackdropVinyl.png");
        if (background != null)
            AuthorHomeBackground(layout, background);
        if (layout.homeWordmark == null)
        {
            home.Find("Title").gameObject.SetActive(false);
            home.Find("Title rule").gameObject.SetActive(false);
            layout.homeWordmark = Artwork("Tiny Garden logo", home, logo, new Rect(0, .15f, 1, .7f), 127, 98, 346);
            layout.homeWordmark.rectTransform.sizeDelta = new Vector2(346, 238);
        }

        var cover = layout.cover.GetComponent<RawImage>();
        if (layout.homeHeroFrame == null)
        {
            var image = Surface("Garden diorama", home, 31, 188, 538, 515, Paper);
            image.sprite = layout.roundedSurface;
            image.type = Image.Type.Sliced;
            image.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            layout.homeHeroFrame = image.rectTransform;
            layout.homeHeroFrame.SetAsFirstSibling();
            cover.transform.SetParent(image.transform, false);
        }
        cover.texture = background != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(path + "GardenCover.png") : hero;
        cover.uvRect = background != null ? new Rect(0, 0, 1, 1) : new Rect(0, .04f, 1, .88f);
        cover.rectTransform.anchorMin = Vector2.zero;
        cover.rectTransform.anchorMax = Vector2.one;
        cover.rectTransform.offsetMin = cover.rectTransform.offsetMax = Vector2.zero;
        Pin(layout.homeHeroFrame, new Vector2(0, 1), new Vector2(70, -301), new Vector2(460, 623));
        if (background != null)
        {
            var mask = layout.homeHeroFrame.GetComponent<Mask>();
            if (mask != null)
                Object.DestroyImmediate(mask);
            var image = layout.homeHeroFrame.GetComponent<Image>();
            if (image != null)
                Object.DestroyImmediate(image);
            var fit = cover.GetComponent<AspectRatioFitter>() ?? cover.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = cover.texture.width / (float)cover.texture.height;
        }
        var play = (RectTransform)layout.play.transform;
        Pin(play, new Vector2(0, 1), new Vector2(84, -800), new Vector2(432, 89));
        var playLabel = layout.play.GetComponentInChildren<Text>();
        playLabel.fontSize = 35;
        playLabel.color = Forest;
        playLabel.rectTransform.sizeDelta = new Vector2(422, 82);
        layout.play.targetGraphic.color = new Color32(247, 198, 96, 255);
        if (layout.homePlayPlate == null)
        {
            layout.homePlayPlate = Surface("Play button depth", home, 42, 0, 516, 89, new Color32(166, 105, 44, 255));
            var plate = layout.homePlayPlate.rectTransform;
            plate.anchorMin = plate.anchorMax = Vector2.zero;
            plate.SetSiblingIndex(play.GetSiblingIndex());
        }
        Pin(layout.homePlayPlate.rectTransform, new Vector2(0, 1), new Vector2(84, -807), new Vector2(432, 89));
        layout.homePlayPlate.sprite = layout.roundedSurface;
        layout.homePlayPlate.type = Image.Type.Sliced;
        var market = layout.shopPage.transform;
        var marketArt = market.Find("Market illustration").GetComponent<RawImage>();
        var guideArt = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "GardenGuideVinyl.png");
        marketArt.texture = guideArt;
        marketArt.uvRect = new Rect(.5f, 0, .5f, .5f);
        marketArt.rectTransform.anchoredPosition = new Vector2(409, -113);
        marketArt.rectTransform.sizeDelta = new Vector2(138, 138);
        var marketHeader = market.Find("Market header").GetComponent<Image>();
        marketHeader.color = new Color32(243, 217, 159, 255);
        ((RectTransform)layout.shopPopup.transform).sizeDelta = new Vector2(556, 904);
        var viewport = layout.shopCatalog.viewport;
        viewport.sizeDelta = new Vector2(528, 678);
        var shopTitle = market.Find("Shop title").GetComponent<Text>();
        shopTitle.text = "Garden Market";
        shopTitle.fontSize = 39;
        shopTitle.rectTransform.anchoredPosition = new Vector2(52, -128);
        shopTitle.rectTransform.sizeDelta = new Vector2(350, 61);
        if (market.Find("Market subtitle") == null)
            Label("Market subtitle", "Pots, seeds and garden supplies", market, 54, 179, 345, 40, 19, Forest, TextAnchor.MiddleLeft);

        var orders = layout.featurePanels[0].root.transform;
        var collection = layout.featurePanels[1].root.transform;
        orders.Find("Feature header").GetComponent<Image>().color = new Color32(244, 198, 126, 255);
        collection.Find("Feature header").GetComponent<Image>().color = new Color32(224, 209, 244, 255);
        foreach (var page in new[] {orders, collection})
        {
            var illustration = (RectTransform)page.Find("Header illustration");
            illustration.anchoredPosition = new Vector2(428, -111);
            illustration.sizeDelta = new Vector2(128, 128);
        }
        LayoutHomeNavigation(layout);
    }

    static void AuthorHomeBackground(GardenCanvasLayout layout, Texture2D texture)
    {
        if (layout.homeBackground == null)
        {
            var rect = Stretch("Full-screen Garden Background", layout.transform);
            rect.SetAsFirstSibling();
            layout.homeBackground = rect.gameObject.AddComponent<RawImage>();
            layout.homeBackground.raycastTarget = false;
            rect.gameObject.SetActive(false);
        }
        var image = layout.homeBackground;
        image.texture = texture;
        var fit = image.GetComponent<AspectRatioFitter>() ?? image.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = texture.width / (float)texture.height;
    }

    static void LayoutHomeNavigation(GardenCanvasLayout layout)
    {
        if (layout.featureButtons?.Length != 3)
            return;
        var home = layout.home.transform;
        var left = new[] { layout.shop, layout.featureButtons[0], layout.missions };
        var right = new[] { layout.featureButtons[1], layout.journal, layout.featureButtons[2], layout.help };
        var leftColors = new[] { new Color32(250, 232, 190, 255), new Color32(252, 226, 192, 255), new Color32(250, 222, 202, 255) };
        var rightColors = new[] { new Color32(238, 228, 248, 255), new Color32(228, 239, 210, 255),
            new Color32(225, 237, 207, 255), new Color32(241, 234, 209, 255) };
        LayoutHomeRail(left, leftColors, home, "Left shortcuts", 12, 383);
        LayoutHomeRail(right, rightColors, home, "Right shortcuts", 506, 330);
        DeleteChild(home, "Navigation tray");
    }

    static void LayoutHomeRail(Button[] buttons, Color32[] colors, Transform home, string name, int x, int top)
    {
        const int width = 82;
        const int height = 87;
        const int pitch = 105;
        var rail = home.Find(name) as RectTransform ?? Place(name, home, x, top, width, buttons.Length * pitch);
        Pin(rail, new Vector2(0, 1), new Vector2(x, -top), new Vector2(width, buttons.Length * pitch));
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            var rect = (RectTransform)button.transform;
            rect.SetParent(rail, false);
            Pin(rect, new Vector2(0, 1), new Vector2(0, -i * pitch), new Vector2(width, height));
            button.targetGraphic.color = colors[i];
            var icon = (RectTransform)(rect.Find("Feature icon") ?? rect.Find("Illustrated icon"));
            icon.anchoredPosition = new Vector2(16, -5);
            icon.sizeDelta = new Vector2(50, 50);
            var label = button.GetComponentInChildren<Text>(true);
            label.color = Forest;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 15;
            label.rectTransform.anchoredPosition = new Vector2(2, -53);
            label.rectTransform.sizeDelta = new Vector2(78, 29);
        }
        if (name == "Right shortcuts")
            buttons[3].GetComponentInChildren<Text>(true).text = "Help";
    }

    static void AuthorGuidePages(GardenCanvasLayout layout, string artPath)
    {
        var icons = AssetDatabase.LoadAssetAtPath<Texture2D>(artPath + "GardenGuideVinyl.png");
        if (icons == null)
            return;
        layout.guidePanels = new GardenFeaturePanel[3];
        string[] names = { "Missions", "Garden Journal", "How to Play" };
        Color[] colors = { new Color32(248, 222, 172, 255), new Color32(217, 235, 217, 255),
            new Color32(234, 222, 248, 255) };
        for (int i = 0; i < 3; i++)
        {
            var page = Stretch(names[i] + " Page", layout.frame);
            Surface("Illustrated header", page, 36, 116, 528, 144, colors[i]);
            Artwork("Guide illustration", page, icons, new Rect(i % 2 * .5f, (1 - i / 2) * .5f, .5f, .5f), 412, 119, 135);
            Label("Page title", names[i], page, 54, 124, 352, 61, 36, Forest, TextAnchor.MiddleLeft);
            var summary = Label("Summary", "", page, 55, 191, 346, 50, 22, Forest, TextAnchor.MiddleLeft);
            var back = MakeButton("Back", page, 34, 34, 61, 58, true);
            var panel = new GardenFeaturePanel { root = page.gameObject, close = back, summary = summary };
            if (i < 2)
            {
                var viewport = Surface("Guide list", page, 36, 279, 528, i == 0 ? 728 : 579, Color.clear);
                viewport.raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                var list = viewport.gameObject.AddComponent<ScrollRect>();
                list.viewport = viewport.rectTransform;
                list.content = Place("Entries", viewport.transform, 0, 0, 528, viewport.rectTransform.rect.height);
                list.horizontal = false;
                list.movementType = ScrollRect.MovementType.Clamped;
                panel.list = list;
            }
            else
            {
                string[] titles = { "Find a spot", "Grow your plant", "Harvest the bloom" };
                string[] steps = { "Drag a pot onto a flat surface. Release when you see the green ring.",
                    "Drag a seed into the pot. Tap to water, then drag fertilizer from your bag.",
                    "Tap a blooming flower. Use your harvest for cat orders or grow another seed." };
                for (int step = 0; step < 3; step++)
                {
                    var card = Surface(titles[step], page, 36, 280 + step * 188, 528, 164, Paper).rectTransform;
                    Artwork("Step illustration", card, icons, new Rect(step % 2 * .5f, (1 - step / 2) * .5f, .5f, .5f), 12, 22, 117);
                    Label("Step title", titles[step], card, 142, 10, 371, 48, 26, Forest, TextAnchor.MiddleLeft);
                    Label("Step directions", steps[step], card, 142, 57, 367, 84, 21, Forest, TextAnchor.UpperLeft);
                }
            }
            if (i != 0)
                panel.action = MakeButton(i == 1 ? "Play AR" : "Main Menu", page, 36, 883, 528, 69, true);
            layout.guidePanels[i] = panel;
            page.gameObject.SetActive(false);
        }
    }

    [MenuItem("Tiny Garden/Polish Secondary Screens")]
    public static void PolishSecondaryScreens()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var layout = root.GetComponent<GardenCanvasLayout>();
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TinyGarden/UI/GardenSecondaryVinyl.png");
            if (atlas == null)
                return;
            AuthorMarketGrid(layout);
            var shop = layout.shopPage.transform;
            StyleBanner(shop, "Market header", "Market illustration", atlas, new Rect(.5f, 0, .5f, .5f),
                new Color32(242, 209, 133, 255), 119, 111);
            StyleBanner(layout.featurePanels[0].root.transform, "Feature header", "Header illustration", atlas,
                new Rect(0, .5f, .5f, .5f), new Color32(248, 212, 153, 255), 118, 121);
            StyleBanner(layout.featurePanels[1].root.transform, "Feature header", "Header illustration", atlas,
                new Rect(.5f, .5f, .5f, .5f), new Color32(229, 212, 246, 255), 118, 121);

            var bag = layout.arBag.GetComponent<RawImage>();
            bag.texture = atlas;
            bag.uvRect = new Rect(0, 0, .5f, .5f);
            var drawer = layout.bagDrawer.GetComponent<Image>();
            drawer.color = new Color32(255, 242, 210, 255);
            var status = layout.bagHint;
            status.fontSize = 20;
            Color32[] guideColors = { new Color32(248, 222, 172, 255), new Color32(217, 235, 217, 255),
                new Color32(234, 222, 248, 255) };
            for (int i = 0; i < layout.guidePanels.Length; i++)
            {
                var page = layout.guidePanels[i].root.transform;
                var image = page.Find("Guide illustration").GetComponent<RawImage>();
                StyleBanner(page, "Illustrated header", "Guide illustration", image.texture, image.uvRect,
                    guideColors[i], 116, 144);
            }
            var map = layout.featurePanels[2].root.transform;
            map.Find("Map header").GetComponent<Image>().color = new Color32(243, 239, 213, 255);
            map.Find("Map status background").GetComponent<Image>().color = new Color32(255, 242, 210, 255);
            StyleSecondarySurfaces(layout);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void StyleSecondarySurfaces(GardenCanvasLayout layout)
    {
        if (layout.secondaryBackground == null && layout.homeBackground != null)
        {
            var background = Stretch("Secondary Garden Background", layout.transform);
            background.SetAsFirstSibling();
            var art = background.gameObject.AddComponent<RawImage>();
            art.texture = layout.homeBackground.texture;
            art.color = new Color32(247, 243, 215, 255);
            art.raycastTarget = false;
            var fit = background.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = art.texture.width / (float)art.texture.height;
            background.gameObject.SetActive(false);
            layout.secondaryBackground = art;
        }

        var shell = new Color32(255, 248, 224, 255);
        var honey = new Color32(236, 194, 111, 255);
        var leaf = new Color32(174, 196, 142, 255);
        var lilac = new Color32(194, 176, 216, 255);
        var clay = new Color32(230, 171, 128, 255);
        var shop = layout.shopPage.transform;
        StyleInset(shop, "Market frame", 22, 104, 556, 913, honey, shell);
        // The dedicated inset also serves as the overlay backdrop in the AR shop.
        layout.shopPopup.GetComponent<Image>().color = Color.clear;
        layout.shopRowTemplate.GetComponent<Image>().color = new Color32(255, 253, 241, 255);
        layout.shopRowTemplate.Find("Thumbnail tile").GetComponent<Image>().color = new Color32(248, 231, 182, 255);

        var orders = layout.featurePanels[0];
        var collection = layout.featurePanels[1];
        StyleInset(orders.root.transform, "Orders frame", 22, 102, 556, 915, clay, shell);
        StyleInset(collection.root.transform, "Collection frame", 22, 102, 556, 915, lilac, shell);
        orders.row.GetComponent<Image>().color = new Color32(255, 253, 242, 255);
        collection.row.GetComponent<Image>().color = new Color32(254, 250, 255, 255);

        Color[] guideTrim = { honey, leaf, lilac };
        for (int i = 0; i < layout.guidePanels.Length; i++)
        {
            var guide = layout.guidePanels[i];
            StyleInset(guide.root.transform, "Guide frame", 22, 102, 556, 915, guideTrim[i], shell);
            if (guide.action != null)
            {
                guide.action.targetGraphic.color = new Color32(247, 198, 96, 255);
                guide.action.GetComponentInChildren<Text>(true).color = Forest;
            }
        }

        var help = layout.guidePanels[2].root.transform;
        var helpCards = new[] { help.Find("Find a spot"), help.Find("Grow your plant"), help.Find("Harvest the bloom") };
        Color[] helpColors = { new Color32(251, 236, 193, 255), new Color32(234, 244, 211, 255),
            new Color32(246, 229, 251, 255) };
        Rect[] stepArtwork = { new Rect(0, 0, .5f, .5f), new Rect(.5f, .5f, .5f, .5f), new Rect(.5f, 0, .5f, .5f) };
        for (int i = 0; i < helpCards.Length; i++)
        {
            var card = helpCards[i];
            card.GetComponent<Image>().color = helpColors[i];
            var icon = card.Find("Step illustration").GetComponent<RawImage>();
            icon.uvRect = stepArtwork[i];
            Pin(icon.rectTransform, Vector2.up, new Vector2(18, -27), new Vector2(110, 110));
        }

        var hud = layout.arHud.transform;
        var drawer = layout.bagDrawer.GetComponent<Image>();
        drawer.color = honey;
        var trim = layout.bagDrawer.Find("Bag drawer trim")?.GetComponent<Image>();
        if (trim == null)
            trim = Surface("Bag drawer trim", hud, 0, 0, 1, 1, honey);
        var trimRect = trim.rectTransform;
        trimRect.SetParent(layout.bagDrawer, false);
        trimRect.anchorMin = Vector2.zero;
        trimRect.anchorMax = Vector2.one;
        trimRect.offsetMin = new Vector2(5, 5);
        trimRect.offsetMax = new Vector2(-5, -5);
        trimRect.SetAsFirstSibling();
        trim.color = new Color32(255, 252, 237, 255);

        var map = layout.featurePanels[2].root.transform;
        var status = (RectTransform)map.Find("Map status background");
        status.offsetMin = new Vector2(12, status.offsetMin.y);
        status.offsetMax = new Vector2(-12, status.offsetMax.y);
        var heading = (RectTransform)map.Find("Map header");
        heading.offsetMin = new Vector2(10, -90);
        heading.offsetMax = new Vector2(-10, -6);

        foreach (var tab in System.Linq.Enumerable.Concat(layout.shopCategories, layout.bagCategories))
        {
            var icon = tab.transform.Find("Category illustration") as RectTransform;
            var label = tab.GetComponentInChildren<Text>(true);
            var rect = (RectTransform)tab.transform;
            if (icon == null)
                continue;

            float gap = 4;
            float iconSize = icon.sizeDelta.x;
            float textWidth = Mathf.Min(Mathf.Ceil(label.preferredWidth) + 3, rect.rect.width - iconSize - gap - 8);
            float left = (rect.rect.width - textWidth - iconSize - gap) * .5f;
            icon.anchoredPosition = new Vector2(left, -(rect.rect.height - iconSize) * .5f);
            label.rectTransform.anchoredPosition = new Vector2(left + iconSize + gap, 0);
            label.rectTransform.sizeDelta = new Vector2(textWidth, rect.rect.height);
            label.alignment = TextAnchor.MiddleCenter;
        }

        foreach (var page in new[] { shop, orders.root.transform, collection.root.transform, hud, map,
                     layout.guidePanels[0].root.transform, layout.guidePanels[1].root.transform,
                     layout.guidePanels[2].root.transform })
        {
            foreach (var image in page.GetComponentsInChildren<Image>(true))
            {
                if (image.color.a == 0 || image.GetComponent<RectMask2D>() != null ||
                    (image.sprite != null && image.sprite != layout.roundedSurface) ||
                    image.name == "Thumbnail" || image.name == "Item illustration")
                    continue;
                image.sprite = layout.roundedSurface;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = .75f;
            }
        }
    }

    static void StyleInset(Transform page, string name, int x, int y, int width, int height, Color edge, Color face)
    {
        var border = page.Find(name)?.GetComponent<Image>() ?? Surface(name, page, x, y, width, height, edge);
        var panel = page.Find(name + " face")?.GetComponent<Image>() ??
            Surface(name + " face", page, x + 4, y + 4, width - 8, height - 11, face);
        panel.transform.SetAsFirstSibling();
        border.transform.SetAsFirstSibling();
    }

    static void StyleBanner(Transform page, string surfaceName, string artName, Texture atlas, Rect uv,
        Color color, int top, int height)
    {
        var surface = page.Find(surfaceName).GetComponent<Image>();
        surface.color = color;
        var face = page.Find(surfaceName + " trim")?.GetComponent<Image>();
        if (face == null)
        {
            face = Surface(surfaceName + " trim", page, 38, top + 3, 524, height - 8, color);
            face.transform.SetSiblingIndex(surface.transform.GetSiblingIndex() + 1);
        }
        surface.color = Color.Lerp(color, new Color(.52f, .32f, .20f), .24f);
        face.color = Color.Lerp(color, Color.white, .12f);
        var art = page.Find(artName).GetComponent<RawImage>();
        art.texture = atlas;
        art.uvRect = uv;
        float size = Mathf.Min(147, height + 22);
        art.rectTransform.anchoredPosition = new Vector2(556 - size, -(top - 11));
        art.rectTransform.sizeDelta = Vector2.one * size;
    }

    static void AuthorMarketGrid(GardenCanvasLayout layout)
    {
        var content = layout.shopCatalog.content;
        var grid = content.GetComponent<GridLayoutGroup>() ?? content.gameObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.cellSize = new Vector2(252, 302);
        grid.spacing = new Vector2(12, 14);
        grid.padding = new RectOffset(5, 5, 5, 12);
        var tile = layout.shopRowTemplate;
        tile.sizeDelta = grid.cellSize;
        PlaceInside(tile, "Thumbnail tile", 11, 10, 230, 111);
        PlaceInside(tile, "Thumbnail", 74, 12, 104, 104);
        var name = tile.Find("Item name").GetComponent<Text>();
        name.alignment = TextAnchor.MiddleCenter;
        name.fontSize = 22;
        PlaceInside(tile, "Item name", 10, 126, 232, 39);
        var details = tile.Find("Item status").GetComponent<Text>();
        details.fontSize = 17;
        details.alignment = TextAnchor.MiddleCenter;
        PlaceInside(tile, "Item status", 13, 163, 226, 39);
        LayoutMarketAction(tile.Find("Primary action").GetComponent<Button>(), 250);
        LayoutMarketAction(tile.Find("Secondary action").GetComponent<Button>(), 203);
    }

    static void LayoutMarketAction(Button button, int y)
    {
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(10, -y);
        rect.sizeDelta = new Vector2(232, 44);
        var label = button.GetComponentInChildren<Text>(true);
        label.fontSize = 17;
        label.rectTransform.sizeDelta = new Vector2(222, 44);
    }

    static void PlaceInside(Transform parent, string name, int x, int y, int width, int height)
    {
        var item = (RectTransform)parent.Find(name);
        item.anchoredPosition = new Vector2(x, -y);
        item.sizeDelta = new Vector2(width, height);
    }

    static void ApplyRoundedSurfaces(GardenCanvasLayout layout, string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;

        var border = new Vector4(25, 25, 25, 25);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var surface = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        layout.roundedSurface = surface;
        foreach (var image in layout.frame.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite != null || image.name == "Title rule" || image.name == "Thumbnail" ||
                image.name == "Catalog list" || image.name == "Guide list" || image.name == "Feature list" || image.name == "Item illustration")
                continue;
            image.sprite = surface;
            image.type = Image.Type.Sliced;
        }
    }

    [MenuItem("Tiny Garden/Install Camera Switch Button")]
    public static void InstallCameraSwitchButton()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            AuthorCameraSwitchButton(root.GetComponent<GardenCanvasLayout>());
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tiny Garden/Install AR Garden Picker")]
    public static void InstallGardenPicker()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            AuthorGardenPicker(root.GetComponent<GardenCanvasLayout>());
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void AuthorGardenPicker(GardenCanvasLayout layout)
    {
        DeleteChild(layout.arHud.transform, "Nearby gardens");
        DeleteChild(layout.frame, "Nearby Gardens Popup");
        var icons = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TinyGarden/UI/GardenBookIcons.png");
        var mapIcon = new Rect(0, 0, .5f, .5f);
        var icon = MakeButton("Nearby gardens", layout.arHud.transform, 36, 104, 58, 58, true);
        icon.targetGraphic.color = Paper;
        icon.GetComponentInChildren<Text>(true).enabled = false;
        Artwork("Map icon", icon.transform, icons, mapIcon, 7, 7, 44);
        layout.arGardens = icon;
        icon.gameObject.SetActive(false);

        var page = Stretch("Nearby Gardens Popup", layout.frame);
        var shade = Stretch("Input blocker", page).gameObject.AddComponent<Image>();
        shade.color = new Color(.12f, .19f, .14f, .52f);
        Surface("Popup panel", page, 40, 251, 520, 588, Paper);
        Surface("Header", page, 55, 266, 490, 105, new Color32(228, 239, 210, 255));
        Artwork("Map illustration", page, icons, mapIcon, 69, 284, 56);
        Label("Title", "Nearby Gardens", page, 138, 273, 321, 48, 32, Forest, TextAnchor.MiddleLeft);
        var summary = Label("Summary", "", page, 138, 320, 385, 38, 18, Forest, TextAnchor.MiddleLeft);
        var close = MakeButton("×", page, 479, 276, 52, 49, true);
        var scan = MakeButton("Scan Again", page, 151, 754, 298, 58, true);
        var viewport = Surface("Garden list", page, 58, 386, 484, 348, Color.clear);
        viewport.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var list = viewport.gameObject.AddComponent<ScrollRect>();
        list.viewport = viewport.rectTransform;
        list.content = Place("Gardens", viewport.transform, 0, 0, 484, 348);
        list.horizontal = false;
        list.movementType = ScrollRect.MovementType.Clamped;
        var row = MakeButton("Garden row", page, 58, 386, 484, 86, true);
        row.GetComponentInChildren<Text>().enabled = false;
        row.targetGraphic.color = new Color32(239, 234, 209, 255);
        Artwork("Map icon", row.transform, icons, mapIcon, 16, 15, 54);
        Label("Garden title", "", row.transform, 84, 8, 365, 36, 24, Forest, TextAnchor.MiddleLeft);
        Label("Garden details", "", row.transform, 84, 45, 365, 30, 17, Forest, TextAnchor.MiddleLeft);
        row.gameObject.SetActive(false);
        layout.gardenPicker = new GardenFeaturePanel
        { root = page.gameObject, close = close, action = scan, summary = summary, list = list, row = (RectTransform)row.transform };
        foreach (var surface in page.GetComponentsInChildren<Image>(true))
        {
            if (surface == shade || surface == viewport)
                continue;
            surface.sprite = layout.roundedSurface;
            surface.type = Image.Type.Sliced;
        }
        var iconSurface = (Image)icon.targetGraphic;
        iconSurface.sprite = layout.roundedSurface;
        iconSurface.type = Image.Type.Sliced;
        page.gameObject.SetActive(false);
    }

    static void AuthorCameraSwitchButton(GardenCanvasLayout layout)
    {
        var button = layout.arFlipCamera ?? MakeButton("Switch camera", layout.arHud.transform, 506, 104, 58, 58, true);
        button.targetGraphic.color = new Color32(255, 246, 220, 255);
        var image = button.GetComponent<Image>();
        image.sprite = layout.roundedSurface;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = .75f;
        button.GetComponentInChildren<Text>(true).enabled = false;

        var icon = button.transform.Find("Camera switch icon")?.GetComponent<RawImage>() ??
            Artwork("Camera switch icon", button.transform, null, new Rect(0, 0, 1, 1), 4, 4, 50);
        icon.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TinyGarden/UI/CameraSwitch.png");

        button.gameObject.SetActive(false);
        layout.arFlipCamera = button;
    }

    static void AuthorShopAndHud(GardenCanvasLayout layout, string artPath)
    {
        var hudArt = AssetDatabase.LoadAssetAtPath<Texture2D>(artPath + "GardenHud.png");
        var shopArt = AssetDatabase.LoadAssetAtPath<Texture2D>(artPath + "GardenShop.png");
        if (hudArt == null || shopArt == null)
            return;

        var shop = Stretch("Shop Page", layout.frame);
        layout.shopPage = shop.gameObject;
        layout.shopPopup = Surface("Popup surface", shop, 22, 105, 556, 812, Paper).gameObject;
        Surface("Market header", shop, 36, 119, 528, 111, new Color32(210, 224, 198, 255));
        Label("Shop title", "Garden Shop", shop, 55, 131, 368, 84, 46, Forest, TextAnchor.MiddleLeft);
        Artwork("Market illustration", shop, shopArt, new Rect(0, 0, 1, 1), 423, 114, 112);
        layout.shopExit = IconButton("Close Shop", shop, hudArt, 3, 34, 34, 60);
        var products = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TinyGarden/Resources/TinyGarden/ShopIcons.png");
        layout.shopCategories = CategoryTabs(shop, products, 242, 59, new[] { 36, 211, 387 }, new[] { 164, 165, 177 });
        shop.gameObject.SetActive(false);

        var hud = Stretch("AR HUD", layout.frame);
        layout.arHud = hud.gameObject;
        layout.arBack = IconButton("Back", hud, hudArt, 0, 32, 34, 62);
        layout.arShop = IconButton("Shop", hud, hudArt, 1, 292, 34, 60);
        layout.arBag = IconButton("Bag", hud, hudArt, 2, 258, 974, 84);
        var bagDrawer = Surface("Bag Drawer", hud, 26, 723, 548, 239, Paper);
        bagDrawer.raycastTarget = true;
        layout.bagDrawer = bagDrawer.rectTransform;
        layout.bagHint = Label("Bag hint", "", bagDrawer.transform, 23, 4, 501, 40, 21, Forest, TextAnchor.MiddleLeft);
        layout.bagCategories = CategoryTabs(bagDrawer.transform, products, 50, 45,
            new[] { 23, 184, 345 }, new[] { 151, 151, 180 });
        bagDrawer.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);
    }

    static Button[] CategoryTabs(Transform parent, Texture2D products, int y, int height, int[] x, int[] width)
    {
        string[] categories = { "Pots", "Seeds", "Fertilizer" };
        var buttons = new Button[categories.Length];
        for (int i = 0; i < categories.Length; i++)
        {
            var button = MakeButton(categories[i], parent, x[i], y, width[i], height, true);
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = 21;
            if (i < 2 && products != null)
            {
                int iconSize = height - 12;
                Artwork("Category illustration", button.transform, products, new Rect(0, .5f - i * .5f, .2f, .5f),
                    8, 6, iconSize);
                label.rectTransform.anchoredPosition = new Vector2(iconSize + 14, 0);
                label.rectTransform.sizeDelta = new Vector2(width[i] - iconSize - 20, height);
                label.alignment = TextAnchor.MiddleLeft;
            }
            buttons[i] = button;
        }
        return buttons;
    }

    static void AuthorShopCatalog(GardenCanvasLayout layout)
    {
        var parent = layout.shopPage.transform;
        var viewport = Surface("Catalog list", parent, 36, 315, 528, 576, Color.clear);
        viewport.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var catalog = viewport.gameObject.AddComponent<ScrollRect>();
        catalog.viewport = viewport.rectTransform;
        catalog.content = Place("Items", viewport.transform, 0, 0, 528, 576);
        catalog.horizontal = false;
        catalog.movementType = ScrollRect.MovementType.Clamped;
        catalog.scrollSensitivity = 32;
        layout.shopCatalog = catalog;

        var row = Surface("Shop Item Template", parent, 36, 315, 528, 179, Paper).rectTransform;
        Surface("Thumbnail tile", row, 14, 9, 96, 96, new Color32(243, 232, 205, 255));
        Surface("Thumbnail", row, 14, 9, 96, 96, Color.white).preserveAspect = true;
        Label("Item name", "", row, 123, 10, 387, 48, 29, Forest, TextAnchor.MiddleLeft);
        Label("Item status", "", row, 123, 54, 387, 46, 18, Forest, TextAnchor.MiddleLeft);
        var primary = MakeButton("Primary action", row, 280, 113, 230, 52, true);
        var secondary = MakeButton("Secondary action", row, 18, 113, 250, 52, true);
        primary.GetComponentInChildren<Text>().fontSize = 20;
        secondary.GetComponentInChildren<Text>().fontSize = 20;
        layout.shopRowTemplate = row;
        row.gameObject.SetActive(false);
    }

    static Button IconButton(string name, Transform parent, Texture2D texture, int index, float x, float y, float size)
    {
        var artwork = Artwork(name, parent, texture, new Rect(index % 2 * .5f, (1 - index / 2) * .5f, .5f, .5f),
            x, y, size);
        artwork.raycastTarget = true;
        var button = artwork.gameObject.AddComponent<Button>();
        button.targetGraphic = artwork;
        return button;
    }

    static RawImage Artwork(string name, Transform parent, Texture2D texture, Rect uv, float x, float y, float size)
    {
        var artwork = Place(name, parent, x, y, size, size).gameObject.AddComponent<RawImage>();
        artwork.texture = texture;
        artwork.uvRect = uv;
        artwork.raycastTarget = false;
        return artwork;
    }

    static Image Surface(string name, Transform parent, float x, float y, float width, float height, Color color)
    {
        var image = Place(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void AnchorToBottom(Button button)
    {
        var rect = (RectTransform)button.transform;
        if (rect.anchorMin.y == 1)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition += Vector2.up * 1066;
        }
    }

    static Button MakeButton(string title, Transform parent, float x, float y, float width, float height, bool primary)
    {
        var rect = Place(title, parent, x, y, width, height);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = primary ? Forest : Border;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        if (!primary)
        {
            var inner = Place("Fill", rect, 1, 1, width - 2, height - 2).gameObject.AddComponent<Image>();
            inner.color = Paper;
            inner.raycastTarget = false;
        }
        Label("Label", title, rect, 5, 0, width - 10, height, primary ? 29 : 22,
            primary ? Paper : Forest, TextAnchor.MiddleCenter);
        return button;
    }

    static Text Label(string name, string copy, Transform parent, float x, float y, float w, float h,
        int size, Color color, TextAnchor alignment)
    {
        var label = Place(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = copy;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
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
}
