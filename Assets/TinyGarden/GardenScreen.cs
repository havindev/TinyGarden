using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TinyGarden
{
    public sealed partial class GardenScreen : MonoBehaviour
    {
        public enum ScreenKind { Menu, Play, Complete }


        [SerializeField] ScreenKind screen;
        [SerializeField] Shader surfaceShader;
        [SerializeField] GardenCanvasLayout canvasLayout;

        enum Page { Home, Shop, Help, Journal, Missions, Book }
        enum GardenOverlay { None, Menu, Shop, Gardens }
        enum ArState { Unavailable, Starting, Ready, Failed }

        readonly List<(Text label, SavedGardenPlot plot)> journalStatuses = new();
        float nextJournalUpdate;

        GardenUi ui;
        GardenArt art;
        GardenFarmer farmer;
        readonly Queue<IEnumerator> farmerActions = new();
        readonly HashSet<GardenPlot> busyPlots = new();
        bool farmerRunning;
        GardenProgress progress;
        GardenTracking tracker;
#if UNITY_EDITOR_OSX
        internal const string EditorArPreference = "TinyGarden.EditorArTracking";
        EditorArFeed editorAr;
        Text editorArStatus;
        MacCameraFeed macCamera;
        bool useIPhoneCamera;
        int macCameraStatus = -1;
#endif
        Camera view;
        AudioSource sound;
        static AudioSource music;
        static AudioSource uiSound;
        Transform stage;
        Transform display;
        Transform reticle;
        Transform gardenFrame;
        Button restoreButton;
        RectTransform bagButton;
        RectTransform returnGhost;
        GardenPlot returningPot;
        Transform gardenOrigin;
#if UNITY_IOS && !UNITY_EDITOR
        GardenFrontCamera frontCamera;
        Text frontCameraStatus;
        bool frontPreview;
        // Physical tags are a development experiment and are excluded from player builds.
        static readonly bool EnableGardenTagExperiment = false;
        readonly HashSet<SavedGarden> locatedGardens = new();
        SavedGarden selectedGardenForSearch;
        float nextFrontReference;
        int pendingMarkerId;
        Pose pendingMarker;
        int markerSamples;
        float lastMarkerSample;
        SavedGarden gardenBeforeCameraSwitch;
        Coroutine cameraReopen;
        float previewStartedAt;
        float rearSwitchStartedAt = -1;
        bool previewFrameReported;
        readonly Dictionary<SavedGarden, Transform> localGardens = new();
        SavedGarden primaryGarden;
        bool NeedsRestore => tracker?.Searching == true;
#else
        bool NeedsRestore => progress.garden.Count > 0 && gardenFrame == null;
#endif
        static Vector2 RestorePoint => new Vector2(Screen.width * .5f, Screen.height * .48f);
        readonly List<GardenPlot> plots = new();
        readonly int[] placedPots = new int[GardenProgress.Pots.Length];
        RectTransform tray;
        RectTransform dragGhost;
        Text gardenHint;
        enum InventoryTab { Pots, Seeds, Fertilizer, Decor }
        InventoryTab bagTab;
        bool bagOpen;
        readonly float[] bagScroll = new float[4];
        GardenOverlay overlay;
        bool dragging;
        InventoryTab dragTab;
        int dragIndex;
        int dragPointer;
        Vector2 dragPoint;
        float hintUntil;
        string gardenMessage;
        InventoryTab shopTab;
        readonly float[] shopScroll = { 1, 1, 1, 1 };
        bool loading;
        float cameraStartedAt;
        ArState renderedTrackingState;
        string arNotice;
        bool waitingForPermission;
        bool canRetry;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.I1)]
        static extern bool TinyGardenStartEditorAR();
#endif

        void Start()
        {
            Application.targetFrameRate = 60;
            ui = new GardenUi(transform, PlayButtonSound, canvasLayout);
            art = new GardenArt(surfaceShader != null ? surfaceShader : Shader.Find("Universal Render Pipeline/Lit"));
#if UNITY_IOS && !UNITY_EDITOR
            if (screen == ScreenKind.Menu && TinyGardenStartEditorAR())
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                ui.Clear();
                ui.Label("Editor AR Link", 45, 335, 510, 72, 38, GardenUi.Forest, true, TextAnchor.MiddleCenter);
                ui.Label("Keep this app open and point the rear camera at a table or floor.", 45, 420,
                    510, 110, 24, GardenUi.Forest, false, TextAnchor.MiddleCenter);
                return;
            }
#endif
#if UNITY_EDITOR_OSX
            progress = GardenProgress.Load(UnityEditor.EditorPrefs.GetBool(EditorArPreference));
#else
            progress = GardenProgress.Load();
#endif
#if UNITY_IOS && !UNITY_EDITOR
            if (screen == ScreenKind.Play)
                PrepareSavedGardens();
#endif
            foreach (var saved in progress.garden)
                placedPots[saved.pot]++;
            foreach (var site in progress.gardens)
                foreach (var saved in site.plots)
                    placedPots[saved.pot]++;
            sound = gameObject.AddComponent<AudioSource>();
            StartGardenMusic();
            view = Camera.main;
            stage = art.Set("Garden stage", transform);

            switch (screen)
            {
                case ScreenKind.Menu:
                    RenderMenu(Page.Home);
                    break;
                case ScreenKind.Play:
                    StartRun();
                    break;
                case ScreenKind.Complete:
                    RenderComplete();
                    break;
            }
        }

        void Update()
        {
            if (ui == null)
                return;

            ui.UpdateSafeArea();
#if UNITY_IOS && !UNITY_EDITOR
            if (frontPreview)
            {
                bool hasImage = frontCamera.Tick();
                bool registered = hasImage && frontCamera.ApplyGardenPose();
                if (hasImage && !previewFrameReported)
                {
                    previewFrameReported = true;
                    Debug.Log($"Tiny Garden front camera ready in {Time.unscaledTime - previewStartedAt:F2}s.");
                }
                else if (!previewFrameReported && (frontCamera.Failed || Time.unscaledTime - previewStartedAt > 5))
                    frontCameraStatus.text = "Front camera unavailable. Tap the camera icon to return to AR.";
                if (hasImage)
                    frontCameraStatus.text = registered ? "Front Camera · Garden Found" :
                        !EnableGardenTagExperiment ?
                            (gardenBeforeCameraSwitch == null ? "Front Camera" : "Front Camera · Garden Kept") :
                        gardenBeforeCameraSwitch?.markerId > 0 ? "Point at your Garden Tag." :
                        "Scan a Garden Tag with the rear camera first.";
                double previewTime = Time.realtimeSinceStartupAsDouble;
                foreach (var plot in plots)
                {
                    if (plot.Model != null)
                        plot.Tick(registered && gardenBeforeCameraSwitch != null &&
                            gardenBeforeCameraSwitch.plots.Contains(plot.Record) &&
                            frontCamera.Contains(plot.Model.position), previewTime);
                }
                return;
            }
            if (cameraReopen != null)
                return;
            if (EnableGardenTagExperiment && frontCamera != null && tracker?.Ready == true &&
                tracker.HasDetectedPlaneTracking && !tracker.Searching && overlay == GardenOverlay.None)
            {
                UpdateGardenTag();
                if (Time.unscaledTime >= nextFrontReference)
                {
                    nextFrontReference = Time.unscaledTime + .25f;
                    frontCamera.ScanRearTag(tracker.NativeSession);
                }
            }
            if (rearSwitchStartedAt >= 0 && tracker?.Ready == true)
            {
                Debug.Log($"Tiny Garden rear camera ready in {Time.unscaledTime - rearSwitchStartedAt:F2}s.");
                rearSwitchStartedAt = -1;
            }
#endif
            if (journalStatuses.Count != 0 && Time.unscaledTime >= nextJournalUpdate)
                UpdateJournal();
            if (display != null)
            {
                float angle = Mathf.Sin(Time.unscaledTime * .75f) * 15f;
                display.localRotation = Quaternion.Euler(0, angle, 0);
            }

#if UNITY_EDITOR_OSX
            if (editorAr != null)
            {
                editorAr.Tick();
                if (editorArStatus != null)
                    editorArStatus.text = editorAr.Status;
            }
            if (macCamera != null)
            {
                macCamera.Tick();
                int status = macCamera.Live ? 1 : macCamera.Failed ? 2 : 0;
                if (status != macCameraStatus)
                {
                    macCameraStatus = status;
                    RenderMacCamera();
                }
                if (!macCamera.Live)
                    return;
            }
#endif

            if (tracker != null)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                UpdateDecorations();
                bool plantsChanged = false;
                foreach (var plot in plots)
                {
                    var previousState = plot.State;
                    bool tracked = tracker.Ready && GardenTracking.IsTracked(plot.Anchor);
#if UNITY_IOS && !UNITY_EDITOR
                    tracked &= !tracker.Searching && IsInActiveGarden(plot.Model);
#endif
                    plot.Tick(tracked, now);
                    plantsChanged |= previousState != plot.State;
                }
                if (plantsChanged)
                    progress.Save();
#if UNITY_IOS && !UNITY_EDITOR
                bool wasSearching = tracker.Searching;
                if (tracker.FindGarden(out var site, out var origin))
                {
                    primaryGarden = site;
                    LoadSpatialGarden(site, origin);
                }
                if (!tracker.Searching)
                {
                    foreach (var savedGarden in progress.gardens)
                    {
                        if (localGardens.TryGetValue(savedGarden, out var frame) &&
                            frame != null && GardenTracking.IsTracked(frame.parent))
                            continue;
                        var otherOrigin = tracker.FindTrackedOrigin(savedGarden.anchorId);
                        if (otherOrigin != null)
                            LoadSpatialGarden(savedGarden, otherOrigin);
                    }
                    SaveSpatialMaps();
                }
                if (wasSearching && !tracker.Searching && overlay == GardenOverlay.None)
                {
                    RenderRun();
                    if (site == null && tracker.CanRetrySearch)
                        Announce("Saved gardens are still on the map. Aim at the original spot and scan again.");
                    else if (selectedGardenForSearch != null && site != selectedGardenForSearch)
                        Announce("Could not recognize that garden. Your previous garden is open.");
                }
                if (wasSearching && !tracker.Searching)
                    selectedGardenForSearch = null;
                if (tracker.Searching)
                    tracker.HidePlacement();
#else
                if (NeedsRestore && overlay == GardenOverlay.None)
                {
                    bool canRestore = tracker.ShowPlacement(RestorePoint);
                    if (restoreButton != null)
                        restoreButton.interactable = canRestore;
                }
#endif
                else if (dragging && (dragTab == InventoryTab.Pots || dragTab == InventoryTab.Decor) && !OverTray(dragPoint))
                    tracker.ShowPlacement(dragPoint);
                else
                    tracker.HidePlacement();

                if (gardenHint != null && gardenMessage != null && Time.unscaledTime >= hintUntil)
                {
                    gardenMessage = null;
                    gardenHint.text = GardenHint();
                    if (!bagOpen)
                        gardenHint.transform.parent.gameObject.SetActive(false);
                }
#if UNITY_IOS && !UNITY_EDITOR
                if (gardenHint != null && gardenMessage == null && overlay == GardenOverlay.None && !tracker.Searching)
                {
                    string scanHint = tracker.ScanHint;
                    gardenHint.text = scanHint ?? (bagOpen ? GardenHint() : "");
                    if (!bagOpen)
                    {
                        var notice = gardenHint.transform.parent.gameObject;
                        if (notice.activeSelf != (scanHint != null))
                            notice.SetActive(scanHint != null);
                    }
                }
#endif
                ArState state = GetTrackingState();
                if (renderedTrackingState != state)
                {
                    renderedTrackingState = state;
                    if (overlay == GardenOverlay.None)
                        RenderRun();
                }
            }
        }

        void Go(string scene)
        {
            if (loading)
                return;

            loading = true;
            SceneManager.LoadScene(scene);
        }

        void Begin()
        {
            if (overlay != GardenOverlay.None)
                ResumeGarden();
            else
                Go("ARGame");
        }

        void OpenGardenMenu()
        {
            if (tracker == null)
            {
                Go("MainMenu");
                return;
            }

            progress.Save();
            overlay = GardenOverlay.Menu;
            RenderMenu(Page.Home);
        }

        void OpenGardenShop()
        {
            overlay = GardenOverlay.Shop;
            RenderMenu(Page.Shop);
        }

        void ResumeGarden()
        {
            overlay = GardenOverlay.None;
            journalStatuses.Clear();
            renderedTrackingState = GetTrackingState();
            RenderRun();
        }

        void CloseMenuPage()
        {
            if (overlay == GardenOverlay.Shop)
                ResumeGarden();
            else
                RenderMenu(Page.Home);
        }

        void ShowGardenModel(int pot, int seed, bool plinth, bool garden)
        {
            ClearStage();
            view.backgroundColor = garden ? GardenArt.Hex(0xDCE8C4) : GardenUi.Cream;
            SetDisplayCamera();
            display = art.Set("Featured planter", stage);
            var featured = art.Pot(display, pot);
            art.Plant(featured, seed, true);
            if (plinth)
            {
                art.Shape(PrimitiveType.Cylinder, stage, "Cream stone plinth", new Vector3(0, -.034f, 0),
                    new Vector3(.34f, .034f, .34f), GardenArt.Hex(0xF0D49E));
            }
            if (garden)
            {
                for (int i = 0; i < 12; i++)
                {
                    float x = (i % 2 == 0 ? 1 : -1) * (.24f + i % 5 * .09f);
                    float z = .14f + i / 4 * .14f;
                    art.Shape(PrimitiveType.Sphere, stage, "Garden foliage", new Vector3(x, -.14f + i % 4 * .055f, z),
                        new Vector3(.28f, .3f, .35f), GardenArt.Hex(i % 2 == 0 ? 0xA2BC87 : 0xBDCE91));
                }
            }
        }

        void SetDisplayCamera()
        {
            view.clearFlags = CameraClearFlags.SolidColor;
            view.orthographic = true;
            view.orthographicSize = .57f;
            view.nearClipPlane = .02f;
            view.farClipPlane = 30;
            view.transform.position = new Vector3(0, .68f, -1.8f);
            float center = screen == ScreenKind.Complete ? .17f : .27f;
            view.transform.LookAt(new Vector3(0, center, 0));
        }

        void ClearStage()
        {
            display = null;
            foreach (Transform child in stage)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        void RenderMenu(Page page)
        {
            journalStatuses.Clear();
            bool inGarden = overlay != GardenOverlay.None;
            if (inGarden)
            {
                EndDragging();
                gardenHint = null;
                tray = null;
            }
            ui.SetOverlay(inGarden, overlay == GardenOverlay.Shop);
            ui.Clear();
            if (page == Page.Home)
            {
                if (!inGarden && ui.HasHomeCover)
                {
                    ClearStage();
                    view.backgroundColor = GardenUi.Cream;
                }
                else if (!inGarden)
                    ShowGardenModel(progress.pot, progress.seed, true, true);
                Currency();
                if (inGarden)
                {
                    ui.Card("Active garden", 102, 389, 396, 178, GardenUi.Paper);
                    ui.Label("Garden active", 111, 410, 378, 71, 36, GardenUi.Forest, true, TextAnchor.MiddleCenter);
                    ui.Label($"{plots.Count} placed · Growth continues", 111, 480, 378, 56, 24,
                        GardenUi.Muted, false, TextAnchor.MiddleCenter);
                }
                if (ui.ShowHome(!inGarden, inGarden ? "Resume Garden" : "Play", MissionButtonLabel(true), Begin,
                    () => RenderMenu(Page.Shop), () => RenderMenu(Page.Journal), RenderMissionsFromStart,
                    () => RenderMenu(Page.Help)))
                {
                    ui.BindFeatureButtons(section => OpenBook((BookTab)section));
                    return;
                }

                ui.Label("Tiny Garden", 38, 133, 524, 123, 76, GardenUi.Forest, true, TextAnchor.MiddleCenter);
                ui.Button(inGarden ? "Resume Garden" : "Play", 42, 791, 516, 84, Begin, true);
                ui.Button("Shop", 42, 886, 250, 61, () => RenderMenu(Page.Shop));
                ui.Button("Journal", 308, 886, 250, 61, () => RenderMenu(Page.Journal));
                ui.Button(MissionButtonLabel(), 42, 954, 250, 61, () => RenderMissionsFromStart());
                ui.Button("How to Play", 308, 954, 250, 61, () => RenderMenu(Page.Help));
                return;
            }

            if (!inGarden)
            {
                view.backgroundColor = GardenUi.Cream;
                ClearStage();
            }
            if (canvasLayout?.secondaryBackground != null)
                canvasLayout.secondaryBackground.gameObject.SetActive(!inGarden &&
                    (page != Page.Book || bookTab != BookTab.Map));
            bool authoredShop = page == Page.Shop && ui.ShowShop(overlay == GardenOverlay.Shop,
                (int)shopTab, CloseMenuPage, tab => SelectShop((InventoryTab)tab));
            if (!authoredShop && page != Page.Book &&
                (canvasLayout?.guidePanels == null || page == Page.Shop))
            {
                if (overlay == GardenOverlay.Shop)
                    ui.Card("Shop popup", 22, 105, 556, 812, GardenUi.Cream);
                ui.Button("‹", 34, 34, 62, 60, CloseMenuPage);
            }
            Currency(109);
            switch (page)
            {
                case Page.Shop: RenderShop(authoredShop); break;
                case Page.Help: RenderHelp(); break;
                case Page.Journal: RenderJournal(); break;
                case Page.Missions: RenderMissions(); break;
                case Page.Book: RenderBook(); break;
            }
        }

        void Currency(int levelX = 34)
        {
            ui.Card("Level badge", levelX, 34, 160, 60, GardenUi.Paper);
            ui.Label($"Level {progress.Level}", levelX + 18, 38, 124, 31, 23, GardenUi.Forest, true);
            ui.Panel("XP track", levelX + 18, 74, 124, 8, GardenUi.Sage);
            int xp = progress.xp % 30;
            if (xp > 0)
                ui.Panel("XP fill", levelX + 18, 74, 124 * xp / 30f, 8, GardenUi.Forest);
            ui.Card("Coin badge", 376, 34, 190, 60, GardenUi.Paper);
            ui.CoinValue(progress.coins, 391, 34, 165, 60, 24, GardenUi.Ink);
        }

        void RenderShop(bool authoredShop)
        {
            if (!authoredShop)
            {
                ui.Label("Garden Shop", 55, 131, 490, 84, 46, GardenUi.Forest, true);
                ui.Button("Pots", 36, 242, 164, 59, () => SelectShop(InventoryTab.Pots), shopTab == InventoryTab.Pots);
                ui.Button("Seeds", 211, 242, 165, 59, () => SelectShop(InventoryTab.Seeds), shopTab == InventoryTab.Seeds);
                ui.Button("Fertilizer", 387, 242, 177, 59, () => SelectShop(InventoryTab.Fertilizer),
                    shopTab == InventoryTab.Fertilizer);
            }
            int tab = (int)shopTab;
            if (shopTab == InventoryTab.Fertilizer)
            {
                FertilizerCard(false, 317);
                FertilizerCard(true, 538);
                return;
            }

            bool seeds = shopTab == InventoryTab.Seeds;
            bool decor = shopTab == InventoryTab.Decor;
            int count = decor ? GardenProgress.DecorNames.Length : seeds ? GardenProgress.Seeds.Length : GardenProgress.Pots.Length;
            const int spacing = 190;
            var list = ui.ShopList(36, 315, 528, 576, count);
            for (int i = 0; i < count; i++)
            {
                if (decor)
                    DecorCard(i, i * spacing + 4, list.content);
                else if (seeds)
                    SeedCard(i, i * spacing + 4, list.content);
                else
                    PotCard(i, i * spacing + 4, list.content);
            }
            Canvas.ForceUpdateCanvases();
            list.onValueChanged.RemoveAllListeners();
            list.verticalNormalizedPosition = shopScroll[tab];
            list.onValueChanged.AddListener(value => shopScroll[tab] = Mathf.Clamp01(value.y));
        }

        void FertilizerCard(bool premium, int y)
        {
            int price = premium ? GardenProgress.BloomBoostPrice : GardenProgress.FertilizerPrice;
            int stock = premium ? progress.bloomBoostStock : progress.fertilizerStock;
            bool unlocked = !premium || progress.Level >= GardenProgress.BloomBoostLevel;
            ui.Card("Fertilizer stock", 36, y, 528, 201, premium ? GardenArt.Hex(0xFCEDD0) : GardenUi.Paper);
            ui.FertilizerIcon(49, y + 20, 92, GardenArt.Hex(0xF3E8CD), premium: premium);
            ui.Label(premium ? "Bloom Boost" : "Garden Fertilizer", 151, y + 10, 380, 50, 28, GardenUi.Ink, true);
            string detail = !unlocked ? $"Unlocks at level {GardenProgress.BloomBoostLevel} · 35% less growing time" :
                $"In bag: {stock} · " + (premium ? "35% less growing time" : "Standard growth");
            ui.Label(detail, 151, y + 65, 390, 42, 19, GardenUi.Muted);
            ui.PriceButton(unlocked ? "Buy" : "Locked", price,
                151, y + 121, 380, 55, () => CompleteShopAction(
                    premium ? progress.BuyBloomBoost() : progress.BuyFertilizer(), "Purchase", 9),
                true, unlocked && progress.coins >= price, !unlocked);
        }

        void SelectShop(InventoryTab tab)
        {
            shopTab = tab;
            RenderMenu(Page.Shop);
        }

        void PotCard(int index, int y, Transform parent)
        {
            int level = progress.potLevels[index];
            bool owned = level > 0;
            bool locked = !progress.PotUnlocked(index);
            bool equipped = progress.pot == index;
            int price = owned ? progress.UpgradeCost(index) : GardenProgress.PotPrices[index];
            bool max = owned && level >= GardenProgress.MaxPotLevel;
            bool canUpgrade = owned && level < progress.UpgradeLimit;
            string title = $"{GardenProgress.Pots[index]} Pot";
            string status = !owned ? locked ? $"Unlocks at level {GardenProgress.PotUnlock[index]}" : "Available · Pot Level 1" :
                max ? "Max pot level" : canUpgrade ? $"Pot Level {level}  ·  Upgrade all to {level + 1}" :
                $"Pot Level {level}  ·  Requires level {level + 1}";
            string details = owned ? $"{progress.potStock[index]} owned · {status}" : status;
            var buy = new GardenUi.ShopAction(locked ? "Locked" : "Buy",
                progress.CanBuyPot(index), () => CompleteShopAction(progress.BuyPot(index), "Purchase", 9),
                GardenProgress.PotPrices[index], locked);
            var upgrade = new GardenUi.ShopAction("Upgrade", progress.CanUpgradePot(index),
                () => CompleteShopAction(progress.Upgrade(index), "Upgrade", 12), price, !canUpgrade);
            bool showUpgrade = owned && !max;
            if (ui.ShowShopItem(index, y, parent, title, details, equipped, showUpgrade ? upgrade : buy,
                showUpgrade ? buy : default))
                return;

            ui.Panel("Pot card", 0, y, 528, 179, equipped ? GardenArt.Hex(0xE8EFD7) : GardenUi.Paper, parent);
            ui.ProductIcon(index, 14, y + 9, 92, GardenArt.Hex(0xF3E8CD), parent);
            ui.Label(title, 119, y + 11, 390, 50, 29, GardenUi.Ink, true, parent: parent);
            ui.Label(details, 119, y + 57, 390, 41, 18, GardenUi.Muted, parent: parent);

            if (!owned)
            {
                ui.PriceButton(locked ? "Locked" : "Buy", price,
                    119, y + 107, 383, 54, () => CompleteShopAction(progress.BuyPot(index), "Purchase", 9),
                    !locked, progress.CanBuyPot(index), locked, parent);
                return;
            }

            ui.PriceButton("Buy", GardenProgress.PotPrices[index], 17, y + 106, 251, 55,
                () => CompleteShopAction(progress.BuyPot(index), "Purchase", 9), false,
                progress.CanBuyPot(index), locked, parent);
            if (!max)
                ui.PriceButton("Upgrade", price, 278, y + 106, 224, 55,
                    () => CompleteShopAction(progress.Upgrade(index), "Upgrade", 12), true, progress.CanUpgradePot(index), !canUpgrade, parent);
        }

        void SeedCard(int index, int y, Transform parent)
        {
            bool locked = progress.Level < GardenProgress.SeedUnlock[index];
            int price = GardenProgress.SeedPrices[index];
            string status = index == 0 ? "Always available" :
                locked ? $"Unlocks at level {GardenProgress.SeedUnlock[index]}" : $"In bag: {progress.seedStock[index]}";
            var select = new GardenUi.ShopAction(progress.seed == index ? "Selected" : "Select",
                progress.seed != index && progress.HasSeed(index),
                () => { progress.seed = index; progress.Save(); RenderMenu(Page.Shop); });
            var buy = new GardenUi.ShopAction(locked ? "Locked" : "Buy",
                !locked && progress.coins >= price, () => CompleteShopAction(progress.BuySeed(index), "Purchase", 9), price, locked);
            if (ui.ShowShopItem(index + GardenProgress.Pots.Length, y, parent, GardenProgress.Seeds[index],
                status, progress.seed == index, index == 0 ? select : buy, index == 0 ? default : select))
                return;

            ui.Panel("Seed card", 0, y, 528, 179, progress.seed == index ? GardenArt.Hex(0xE8EFD7) : GardenUi.Paper, parent);
            ui.ProductIcon(index + GardenProgress.Pots.Length, 14, y + 9, 92, GardenArt.Hex(0xF3E8CD), parent);
            ui.Label(GardenProgress.Seeds[index], 119, y + 11, 390, 50, 29, GardenUi.Ink, true, parent: parent);
            ui.Label(status, 119, y + 57, 390, 37, 20, GardenUi.Muted, parent: parent);

            ui.Button(progress.seed == index ? "Selected" : "Select", 17, y + 106, 202, 55,
                () => { progress.seed = index; progress.Save(); RenderMenu(Page.Shop); },
                false, progress.seed != index && progress.HasSeed(index), parent);
            if (index > 0)
                ui.PriceButton(locked ? "Locked" : "Buy", price, 230, y + 106, 272, 55,
                    () => CompleteShopAction(progress.BuySeed(index), "Purchase", 9), true, !locked && progress.coins >= price, locked, parent);
        }

        void CompleteShopAction(bool success, string clip, int note)
        {
            if (success)
                PlayGardenSound(clip, note);
            RenderMenu(Page.Shop);
        }

        float missionScroll = 1;

        string MissionButtonLabel(bool compact = false)
        {
            progress.AdvanceDaily();
            int count = 0;
            for (int i = 0; i < GardenProgress.DailyTargets.Length; i++)
                if (!progress.dailyClaimed[i] && progress.dailyCounts[i] >= GardenProgress.DailyTargets[i])
                    count++;
            for (int i = 0; i < GardenMission.Catalog.Length; i++)
                if (!progress.missionClaimed[i] && progress.missionProgress[i] >= GardenMission.Catalog[i].Target)
                    count++;
            if (count == 0)
                return "Missions";
            return compact ? $"Missions ({count})" : $"Missions · {count} ready";
        }

        void RenderMissionsFromStart()
        {
            missionScroll = 1;
            RenderMenu(Page.Missions);
        }

        void RenderMissions()
        {
            progress.AdvanceDaily();
            int claimed = System.Array.FindAll(progress.missionClaimed, received => received).Length;
            string summary = $"{claimed} of {GardenMission.Catalog.Length} milestones claimed";
            if (!ui.ShowGuide(0, summary, CloseMenuPage))
            {
                ui.Label("Missions", 36, 118, 528, 85, 50, GardenUi.Forest, true);
                ui.Label(summary, 36, 202, 528, 45, 22, GardenUi.Muted);
            }
            const int spacing = 157;
            int offset = 104 + GardenProgress.DailyTargets.Length * 112;
            var list = ui.GuideList(0, 36, 263, 528, 612, offset + GardenMission.Catalog.Length * spacing);
            ui.Label("Daily quests", 4, 0, 520, 45, 29, GardenUi.Forest, true, parent: list.content);
            for (int i = 0; i < GardenProgress.DailyTargets.Length; i++)
            {
                int index = i;
                bool received = progress.dailyClaimed[i];
                bool ready = progress.dailyCounts[i] >= GardenProgress.DailyTargets[i];
                var card = ui.Panel("Daily quest", 0, 45 + 112 * i, 528, 104, GardenArt.Hex(0xFFF0CE), list.content);
                ui.Label(GardenProgress.DailyNames[i], 14, 5, 318, 33, 24, GardenUi.Ink, true, parent: card);
                ui.Label(GardenProgress.DailyDetails[i], 14, 37, 322, 27, 18, GardenUi.Muted, parent: card);
                ui.Label($"{progress.dailyCounts[i]}/{GardenProgress.DailyTargets[i]}",
                    14, 65, 71, 32, 19, GardenUi.Forest, true, parent: card);
                ui.CoinValue(GardenProgress.DailyCoins[i], 96, 65, 132, 32, 18, GardenUi.Forest, card);
                ui.Button(received ? "Claimed" : "Claim", 374, 50, 140, 45, () =>
                {
                    if (progress.ClaimDaily(index))
                        PlayGardenSound("Purchase", 9);
                    RenderMenu(Page.Missions);
                }, true, ready && !received, card);
            }
            ui.Label("Milestones", 4, offset - 55, 520, 50, 29, GardenUi.Forest, true, parent: list.content);
            for (int i = 0; i < GardenMission.Catalog.Length; i++)
            {
                int index = i;
                var mission = GardenMission.Catalog[i];
                int value = progress.missionProgress[i];
                bool received = progress.missionClaimed[i];
                bool ready = value >= mission.Target;
                var card = ui.Panel("Mission", 0, offset + i * spacing + 1, 528, 146, ready && !received ? GardenUi.Sage : GardenUi.Paper, list.content);
                ui.Label(mission.Name, 15, 5, 356, 41, 25, GardenUi.Ink, true, parent: card);
                ui.Label($"{value}/{mission.Target}", 417, 6, 92, 41, 22,
                    GardenUi.Forest, true, TextAnchor.MiddleRight, card);
                ui.Label(mission.Instruction, 15, 48, 496, 35, 18, GardenUi.Muted, parent: card);
                ui.Panel("Mission progress", 15, 89, 300, 5, GardenUi.Cream, card);
                if (value > 0)
                    ui.Panel("Progress achieved", 15, 89, 300f * value / mission.Target, 5, GardenUi.Forest, card);
                ui.CoinValue(mission.Coins, 15, 99, 109, 36, 19, GardenUi.Forest, card);
                ui.Label($"+{mission.Xp} XP", 122, 99, 143, 36, 19, GardenUi.Forest, parent: card);
                if (ready)
                    ui.Button(received ? "Claimed" : "Claim", 375, 91, 136, 45, () =>
                    {
                        if (progress.ClaimMission(index))
                            PlayGardenSound("Purchase", 9);
                        RenderMenu(Page.Missions);
                    }, true, !received, card);
            }
            Canvas.ForceUpdateCanvases();
            list.verticalNormalizedPosition = missionScroll;
            list.onValueChanged.AddListener(value => missionScroll = Mathf.Clamp01(value.y));
        }

        void RenderJournal()
        {
            int count = progress.garden.Count;
            foreach (var site in progress.gardens)
                count += site.plots.Count;
            string playTitle = overlay != GardenOverlay.None ? "Resume Garden" : "Play AR";
            bool authored = ui.ShowGuide(1, $"Placed pots · {count}", CloseMenuPage, playTitle, Begin);
            if (!authored)
                ui.Label("Garden Journal", 36, 120, 528, 90, 47, GardenUi.Forest, true);
            if (count == 0 && progress.storedPlants.Count == 0)
            {
                ui.GuideList(1, 36, 264, 528, 555, 579);
                ui.Card("Empty journal", 36, 282, 528, 170, GardenUi.Paper);
                ui.Label("Your garden starts here", 58, 298, 484, 53, 27, GardenUi.Forest, true);
                ui.Label("Place your first pot in AR to see it here.", 58, 355, 484, 58, 23, GardenUi.Muted);
            }
            else
            {
                int height = count * 114 + progress.gardens.Count * 52;
                if (progress.garden.Count > 0)
                    height += 52;
                if (progress.storedPlants.Count > 0)
                    height += 52 + progress.storedPlants.Count * 114;
                var list = ui.GuideList(1, 36, 264, 528, 555, Mathf.Max(579, height));
                int cursor = 0;
                if (progress.garden.Count > 0)
                    RenderJournalGroup("Saved garden", progress.garden, list.content, ref cursor);
                for (int i = 0; i < progress.gardens.Count; i++)
                    RenderJournalGroup($"Garden {i + 1}", progress.gardens[i].plots, list.content, ref cursor);
                if (progress.storedPlants.Count > 0)
                    RenderJournalGroup("In your bag", progress.storedPlants, list.content, ref cursor);
            }
            if (!authored)
                ui.Button(playTitle, 36, 876, 528, 73, Begin, true);
        }

        void RenderJournalGroup(string title, List<SavedGardenPlot> records, Transform parent, ref int cursor)
        {
            ui.Label(title, 4, cursor, 520, 43, 25, GardenUi.Forest, true, parent: parent);
            cursor += 52;
            foreach (var record in records)
            {
                var panel = ui.Panel("Journal plot", 0, cursor, 528, 102, GardenUi.Paper, parent);
                int seed = Mathf.Clamp(record.seed, 0, GardenProgress.Seeds.Length - 1);
                int icon = record.stage == GardenPlot.Stage.Empty ? record.pot : GardenProgress.Pots.Length + seed;
                ui.ProductIcon(icon, 10, 9, 84, GardenUi.Cream, panel);
                string name = record.stage == GardenPlot.Stage.Empty ? GardenProgress.Pots[record.pot] :
                    GardenProgress.Seeds[seed];
                ui.Label(name, 110, 9, 400, 44, 25, GardenUi.Ink, true, parent: panel);
                ui.Panel("Plant status inset", 110, 55, 397, 34, GardenArt.Hex(0xF0EDDB), panel);
                var status = ui.Label(JournalStatus(record, System.DateTime.UtcNow.Ticks),
                    122, 54, 379, 36, 19, JournalStatusColor(record), true, parent: panel);
                journalStatuses.Add((status, record));
                cursor += 114;
            }
        }

        internal static string JournalStatus(SavedGardenPlot plot, long now)
        {
            if (plot.stage == GardenPlot.Stage.Growing)
            {
                int remaining = Mathf.CeilToInt((float)((plot.growUntilUtcTicks - now) /
                    (double)System.TimeSpan.TicksPerSecond));
                return remaining <= 0 ? "Ready to harvest" : $"Growing · {remaining / 60:00}:{remaining % 60:00}";
            }

            return plot.stage switch
            {
                GardenPlot.Stage.Water => $"Needs water · {plot.waters}/3",
                GardenPlot.Stage.Fertilizer => "Needs fertilizer",
                GardenPlot.Stage.Blooming or GardenPlot.Stage.Ready => "Ready to harvest",
                _ => "Empty pot"
            };
        }

        static Color JournalStatusColor(SavedGardenPlot plot) => plot.stage switch
        {
            GardenPlot.Stage.Water => GardenArt.Hex(0x265F7D),
            GardenPlot.Stage.Fertilizer => GardenArt.Hex(0x805522),
            GardenPlot.Stage.Empty => GardenUi.Muted,
            _ => GardenUi.Forest
        };

        void UpdateJournal()
        {
            long now = System.DateTime.UtcNow.Ticks;
            foreach (var (label, plot) in journalStatuses)
            {
                label.text = JournalStatus(plot, now);
                label.color = JournalStatusColor(plot);
            }
            nextJournalUpdate = Time.unscaledTime + .25f;
        }

        void RenderHelp()
        {
            if (ui.ShowGuide(2, "From seed to bloom", CloseMenuPage, "Main Menu", () => RenderMenu(Page.Home)))
                return;
            ui.Label("How to Play", 36, 116, 520, 97, 54, GardenUi.Forest, true);
            string[] titles = { "Place Your Pot", "Care for Your Plant", "Enjoy and Harvest" };
            string[] copy =
            {
                "Drag a pot from your bag to a flat spot. Release when the green ring appears.",
                "Drag a seed into an empty pot. Tap to water, then use fertilizer from your bag.",
                "Tap a blooming flower to harvest. Plant again whenever you like."
            };
            for (int i = 0; i < titles.Length; i++)
            {
                int y = 238 + 190 * i;
                ui.Card("Instruction", 36, y, 528, 163, GardenUi.Paper);
                ui.Label($"{i + 1}. {titles[i]}", 58, y + 13, 477, 50, 28, GardenUi.Forest, true);
                ui.Label(copy[i], 58, y + 66, 475, 77, 24, GardenUi.Muted, false, TextAnchor.UpperLeft);
            }
            ui.Button("Main Menu", 36, 867, 528, 76, () => RenderMenu(Page.Home), true);
        }

        void StartRun()
        {
            canRetry = false;
#if UNITY_EDITOR_OSX
            if (Application.isEditor)
            {
                if (UnityEditor.EditorPrefs.GetBool(EditorArPreference))
                    StartEditorAr();
                else
                    StartMacCamera(true);
                return;
            }
#endif
            if (Application.isEditor || (Application.platform != RuntimePlatform.Android &&
                Application.platform != RuntimePlatform.IPhonePlayer))
            {
                arNotice = "Live AR camera is available on a supported phone.";
                RenderRun();
                return;
            }

#if !UNITY_IOS || UNITY_EDITOR
            var config = Vuforia.VuforiaConfiguration.Instance;
            if (config == null || string.IsNullOrWhiteSpace(config.Vuforia.LicenseKey))
            {
                arNotice = "An AR license must be configured for this build.";
                RenderRun();
                return;
            }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted += _ => StartCamera();
                callbacks.PermissionDenied += _ =>
                {
                    if (this == null || loading)
                        return;
                    CameraPermissionDenied("Allow camera access in Android Settings.");
                };
                waitingForPermission = true;
                arNotice = "Waiting for camera permission.";
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, callbacks);
                RenderRun();
                return;
            }
#elif UNITY_IOS && !UNITY_EDITOR
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                waitingForPermission = true;
                arNotice = "Waiting for camera permission.";
                RenderRun();
                StartCoroutine(RequestIosCamera());
                return;
            }
#endif
            StartCamera();
        }

#if UNITY_IOS && !UNITY_EDITOR
        IEnumerator RequestIosCamera()
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            if (loading)
                yield break;

            if (Application.HasUserAuthorization(UserAuthorization.WebCam))
                StartCamera();
            else
                CameraPermissionDenied("Allow camera access in iPhone Settings.");
        }
#endif

        void CameraPermissionDenied(string message)
        {
            waitingForPermission = false;
            canRetry = true;
            arNotice = message;
            RenderRun();
        }

        void StartCamera()
        {
            if (this == null || loading || tracker != null)
                return;
            if (view == null)
            {
                CameraPermissionDenied("AR Camera is missing from the scene.");
                return;
            }
            arNotice = null;
            waitingForPermission = false;
            cameraStartedAt = Time.unscaledTime;
            view.orthographic = false;
            view.nearClipPlane = .02f;
            view.farClipPlane = 40;
            view.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            waitingForPermission = true;
            arNotice = "Starting the AR camera…";
            RenderRun();

            try
            {
                reticle = art.Reticle(stage);
                tracker = new GardenTracking(view.gameObject, reticle) { IsOccupied = HasPotAt };
                ui.EnableWorldTouch(TouchPlot, HoldPot, MoveReturningPot, DropReturningPot);
#if UNITY_IOS && !UNITY_EDITOR
                tracker.StartSearch(progress.gardens);
#endif
                tracker.Start();
                arNotice = null;
                waitingForPermission = false;
                RenderRun();
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                tracker?.Dispose();
                tracker = null;
                if (reticle != null)
                    Destroy(reticle.gameObject);
                CameraPermissionDenied("The AR camera could not start. Try again.");
            }
        }

        ArState GetTrackingState()
        {
#if UNITY_EDITOR_OSX
            if (editorAr != null)
                return editorAr.Live ? ArState.Ready : ArState.Starting;
#endif
            if (tracker == null)
                return waitingForPermission ? ArState.Starting : ArState.Unavailable;
            if (!string.IsNullOrEmpty(tracker.Error) || (!tracker.Ready && Time.unscaledTime - cameraStartedAt > 12))
                return ArState.Failed;
            return tracker.Ready ? ArState.Ready : ArState.Starting;
        }

        void RenderRun()
        {
            EndDragging();
            ui.SetOverlay(false);
            ui.Clear();
            gardenHint = null;
            tray = null;
#if UNITY_EDITOR_OSX
            if (editorAr != null && !editorAr.Live)
            {
                RenderEditorArWaiting();
                return;
            }
#endif
            ArState state = GetTrackingState();
            bool ready = state == ArState.Ready;
            bool authoredHud = ui.ShowArHud(ready, ready && !NeedsRestore, bagOpen,
                OpenGardenMenu, OpenGardenShop, ToggleBag, out bagButton);
            if (!authoredHud)
                ui.Button("‹", 32, 34, 66, 62, OpenGardenMenu);
            if (state == ArState.Ready)
            {
                Currency(109);
#if UNITY_IOS && !UNITY_EDITOR
                frontCamera ??= new GardenFrontCamera(transform, view);
                ui.ShowCameraFlip(OpenFrontCamera);
#endif
#if UNITY_EDITOR_OSX
                if (editorAr != null)
                {
                    ui.Panel("iPhone AR badge", 157, 109, 286, 46, GardenUi.Cream);
                    ui.Label("iPhone · AR Tracking", 157, 109, 286, 46, 21, GardenUi.Forest, true, TextAnchor.MiddleCenter);
                    ui.Panel("iPhone AR status", 102, 164, 396, 49, GardenUi.Cream);
                    editorArStatus = ui.Label(editorAr.Status, 110, 165, 380, 47, 17, GardenUi.Forest,
                        false, TextAnchor.MiddleCenter);
                }
                if (macCamera?.Live == true)
                    ui.Button(useIPhoneCamera ? "iPhone · Preview" : "Mac · Preview",
                        187, 110, 226, 49, () => StartMacCamera(!useIPhoneCamera));
#endif
                if (!authoredHud)
                    ui.HudIconButton("Shop", true, 292, 34, 60, OpenGardenShop);
                if (NeedsRestore)
                {
                    RenderRestorePrompt();
                    return;
                }
#if UNITY_IOS && !UNITY_EDITOR
                if (!tracker.Searching && progress.gardens.Exists(GardenTracking.HasMap))
                    ui.ShowGardenPickerButton(OpenGardenPicker);
#endif
                if (!authoredHud)
                    bagButton = ui.HudIconButton("Bag", false, 258, 974, 84, ToggleBag, bagOpen);
                if (bagOpen)
                    RenderBag();
                else
                {
                    var notice = ui.Card("Garden notice", 43, 906, 514, 52, GardenUi.Cream);
                    gardenHint = ui.Label(gardenMessage ?? "", 9, 0, 496, 52, 20, GardenUi.Forest,
                        true, TextAnchor.MiddleCenter, notice);
                    notice.gameObject.SetActive(gardenMessage != null);
                }
                return;
            }

#if UNITY_IOS && !UNITY_EDITOR
            if (tracker != null)
                ui.ShowCameraFlip(OpenFrontCamera, enabled: false);
#endif
            ui.Panel("Run badge", 115, 35, 370, 62, GardenUi.Cream);
            ui.Label("AR Garden", 120, 36, 360, 60, 27, GardenUi.Forest, true, TextAnchor.MiddleCenter);
            ui.Card("AR status", 26, 763, 548, 259, GardenUi.Cream);
            ui.Label("AR Camera", 51, 780, 498, 51, 33, GardenUi.Forest, true);
            string hint = tracker?.Error ?? arNotice ?? (state == ArState.Failed
                ? "The camera took too long to start." : "Starting the camera…");
            ui.Label(hint, 51, 830, 498, 70, 22, GardenUi.Muted);
            if (state == ArState.Starting)
                ui.Button("Starting…", 51, 930, 498, 70, RestartRun, true, false);
            else if (plots.Count == 0 && (canRetry || state == ArState.Failed))
                ui.Button("Try Again", 51, 930, 498, 70, RestartRun, true);
            else if (plots.Count > 0)
                ui.Button("Main Menu", 51, 930, 498, 70, OpenGardenMenu, true);
            else
                ui.Button("Main Menu", 51, 930, 498, 70, () => Go("MainMenu"), true);
        }

#if UNITY_IOS && !UNITY_EDITOR
        void OpenFrontCamera()
        {
            if (tracker?.Ready != true || tracker.Searching || cameraReopen != null || frontPreview)
                return;

            if (farmerRunning)
            {
                Announce("Wait for the farmer to finish.");
                return;
            }
            foreach (var site in localGardens.Keys)
            {
                if (GardenTracking.HasMap(site))
                    continue;
                Announce("Keep the rear camera open until the garden is saved.");
                return;
            }

            EndDragging();
            gardenBeforeCameraSwitch = primaryGarden ?? GardenInView();
            int tag = 0;
            Pose marker = default;
            if (EnableGardenTagExperiment && gardenBeforeCameraSwitch != null && gardenBeforeCameraSwitch.markerId != 0 &&
                localGardens.TryGetValue(gardenBeforeCameraSwitch, out var frame))
            {
                tag = gardenBeforeCameraSwitch.markerId;
                marker = new Pose(frame.TransformPoint(gardenBeforeCameraSwitch.markerPosition),
                    frame.rotation * gardenBeforeCameraSwitch.markerRotation);
            }
            frontCamera.SetTag(tag, marker);
            pendingMarkerId = 0;
            markerSamples = 0;
            previewStartedAt = Time.unscaledTime;
            tracker.PauseForCameraPreview();
            foreach (var plot in plots)
                if (plot.Model != null)
                    plot.Model.gameObject.SetActive(false);
            UpdateDecorations();
            frontCamera.Start();
            frontPreview = true;
            previewFrameReported = false;
            ui.Clear();
            ui.Card("Front camera status", 32, 104, 452, 58, GardenUi.Cream);
            frontCameraStatus = ui.Label("Starting front camera…", 43, 104, 430, 58, 19,
                GardenUi.Forest, true, TextAnchor.MiddleCenter);
            if (!ui.ShowArHud(false, false, false, CloseFrontCamera, null, null, out _))
                ui.Button("‹", 32, 34, 66, 62, CloseFrontCamera);
            ui.ShowCameraFlip(CloseFrontCamera);
        }

        SavedGarden GardenInView()
        {
            GardenPlot reference = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var plot in plots)
            {
                if (plot.Model == null || !GardenTracking.IsTracked(plot.Anchor))
                    continue;
                Vector3 viewport = view.WorldToViewportPoint(plot.Model.position);
                if (viewport.z < .3f || viewport.z > 3 || viewport.x < .15f || viewport.x > .85f ||
                    viewport.y < .15f || viewport.y > .85f)
                    continue;
                float distance = (new Vector2(viewport.x, viewport.y) - Vector2.one * .5f).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    reference = plot;
                }
            }
            var visible = reference == null ? null : progress.gardens.Find(site => site.plots.Contains(reference.Record));
            return visible ?? primaryGarden;
        }

        void UpdateGardenTag()
        {
            int id = frontCamera.TakeRearTag(out var sessionMarker);
            if (id == 0)
                return;
            Pose marker = tracker.ToWorld(sessionMarker);
            if (Vector3.Dot(marker.up, Vector3.up) < .94f)
                return;

            float now = Time.unscaledTime;
            if (id != pendingMarkerId || now - lastMarkerSample > 1f ||
                Vector3.Distance(marker.position, pendingMarker.position) > .025f ||
                Quaternion.Angle(marker.rotation, pendingMarker.rotation) > 8)
                markerSamples = 0;
            pendingMarker = marker;
            pendingMarkerId = id;
            lastMarkerSample = now;
            if (++markerSamples < 3)
                return;

            var garden = progress.gardens.Find(site => site.markerId == id);
            if (garden == null)
            {
                var closest = .6f * .6f;
                foreach (var plot in plots)
                {
                    if (plot.Model == null || !GardenTracking.IsTracked(plot.Anchor))
                        continue;
                    Vector3 delta = plot.Model.position - marker.position;
                    if (Mathf.Abs(delta.y) > .075f || delta.sqrMagnitude >= closest)
                        continue;
                    var site = progress.gardens.Find(saved => saved.plots.Contains(plot.Record));
                    if (site == null || site.markerId != 0)
                        continue;
                    garden = site;
                    closest = delta.sqrMagnitude;
                }
                if (garden == null || !localGardens.TryGetValue(garden, out var frame))
                    return;

                garden.markerId = id;
                garden.markerPosition = frame.InverseTransformPoint(marker.position);
                garden.markerRotation = Quaternion.Inverse(frame.rotation) * marker.rotation;
                progress.Save();
                Announce($"Garden Tag {id:000} linked.");
                return;
            }

            if (localGardens.TryGetValue(garden, out var existing) && GardenTracking.IsTracked(existing.parent))
                return;
            if (farmerRunning || busyPlots.Count != 0 || dragging)
                return;

            Quaternion rotation = marker.rotation * Quaternion.Inverse(garden.markerRotation);
            Vector3 position = marker.position - rotation * garden.markerPosition;
            // Keep the saved frame offset valid for both the old map and a future map.
            Quaternion originRotation = rotation * Quaternion.Inverse(garden.rotation);
            var anchor = tracker.CreateAnchor(new Pose(position - originRotation * garden.offset, originRotation));
            if (anchor == null)
                return;
            if (existing != null)
                UnloadSpatialGarden(garden, existing);
            primaryGarden = garden;
            garden.layoutRevision++;
            markerSamples = 0;
            LoadSpatialGarden(garden, anchor);
            gardenBeforeCameraSwitch = null;
            Debug.Log($"Tiny Garden recovered garden from Tag {id:000}.");
        }

        void CloseFrontCamera()
        {
            if (!frontPreview)
                return;

            rearSwitchStartedAt = Time.unscaledTime;
            foreach (var plot in plots)
                if (plot.Model != null)
                    plot.Model.gameObject.SetActive(false);
            frontCamera.Stop();
            frontPreview = false;
            frontCameraStatus.text = "Returning to rear camera…";
            cameraReopen = StartCoroutine(ResumeRearCamera());
        }

        void UnloadSpatialGarden(SavedGarden garden, Transform frame)
        {
            plots.RemoveAll(plot =>
            {
                if (!garden.plots.Contains(plot.Record))
                    return false;
                if (plot.Model != null)
                {
                    plot.Model.gameObject.SetActive(false);
                    Destroy(plot.Model.gameObject);
                }
                return true;
            });
            placedDecorations.RemoveAll(item => item.Records == garden.decorations);
            if (frame != null)
                Destroy(frame.gameObject);
            localGardens.Remove(garden);
        }

        IEnumerator ResumeRearCamera()
        {
            yield return null;
            while (frontCamera.Releasing)
                yield return null;
            cameraStartedAt = Time.unscaledTime;
            tracker.ResumeAfterCameraPreview();
            renderedTrackingState = GetTrackingState();
            cameraReopen = null;
            gardenBeforeCameraSwitch = null;
            RenderRun();
        }
#endif

        void RenderRestorePrompt()
        {
            ui.Card("Saved garden", 26, 782, 548, 197, GardenUi.Cream);
#if UNITY_IOS && !UNITY_EDITOR
            ui.Label("Looking for nearby gardens…", 51, 792, 498, 52, 28, GardenUi.Forest, true);
            ui.Label("Look around slowly to find your saved pots.",
                51, 843, 498, 42, 21, GardenUi.Muted);
            ui.Button("Skip Scan", 51, 906, 498, 51, () =>
            {
                tracker.StopSearch();
                selectedGardenForSearch = null;
                RenderRun();
            });
#else
            ui.Label($"Saved garden · {progress.garden.Count} pots", 51, 787, 498, 47, 30, GardenUi.Forest, true);
            ui.Label("Aim at the oldest pot's original spot and match its direction.",
                51, 833, 498, 61, 20, GardenUi.Muted);
            restoreButton = ui.Button("Restore Garden", 51, 900, 498, 58, RestoreGarden, true);
            restoreButton.interactable = false;
#endif
        }

        Transform CreateGardenFrame(Transform anchor)
        {
            gardenOrigin = anchor;
            var frame = art.Set("Garden reference", anchor);
            frame.rotation = GardenPlot.FacingFrom(view, frame.position);
            return frame;
        }

        void RestoreGarden()
        {
            if (!NeedsRestore)
                return;

            var anchor = tracker.Place(RestorePoint);
            if (anchor == null)
                return;

            gardenFrame = CreateGardenFrame(anchor);
            var first = progress.garden[0];
            gardenFrame.rotation *= Quaternion.Inverse(first.rotation);
            gardenFrame.position -= gardenFrame.rotation * first.position;
            LoadSavedPlots(anchor);
        }

        void LoadSavedPlots(Transform anchor)
        {
            foreach (var saved in progress.garden)
                plots.Add(new GardenPlot(anchor, saved.pot, art, ui, view, gardenFrame, saved));
            RestoreDecorations(progress.previewDecorations, gardenFrame);
            if (overlay == GardenOverlay.None)
            {
                RenderRun();
                Announce("Garden found.");
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
        void PrepareSavedGardens()
        {
            bool repairedReference = false;
            foreach (var site in progress.gardens)
                repairedReference |= GardenTracking.RecoverMapReference(site);
            if (!repairedReference && progress.garden.Count == 0 && progress.gardens.TrueForAll(GardenTracking.HasMap))
                return;

            if (progress.garden.Count > 0)
            {
                var legacy = new SavedGarden
                {
                    id = "legacy",
                    anchorId = progress.gardenMapAnchor,
                    offset = progress.gardenMapPosition,
                    rotation = progress.gardenMapRotation,
                    plots = progress.garden
                };
                progress.gardens.Add(legacy);
                progress.garden = new List<SavedGardenPlot>();
                progress.gardenMapAnchor = null;
            }

            bool returnedToBag = false;
            progress.gardens.RemoveAll(site =>
            {
                if (GardenTracking.HasMap(site))
                    return false;
                progress.storedPlants.AddRange(site.plots.FindAll(plot => plot.stage != GardenPlot.Stage.Empty));
                foreach (var decoration in site.decorations)
                    progress.decorStock[decoration.kind]++;
                returnedToBag = true;
                return true;
            });
            progress.Save();
            if (returnedToBag)
            {
                gardenMessage = "Pots without a saved location are back in your bag.";
                hintUntil = Time.unscaledTime + 9f;
            }
        }

        void OpenGardenPicker()
        {
            if (overlay != GardenOverlay.None || tracker?.Ready != true || tracker.Searching)
                return;
            if (farmerRunning || busyPlots.Count != 0)
            {
                Announce("Wait for the farmer to finish.");
                return;
            }

            EndDragging();
            CancelReturningPot();
            bool hasLocation = GardenTracking.TryLocation(out var location);
            var gardens = progress.gardens.FindAll(site => GardenTracking.HasMap(site) &&
                (site == primaryGarden || (hasLocation && site.hasLocation
                    ? site.SearchDistance(location) <= 35
                    : locatedGardens.Contains(site) || IsNearActiveGarden(site))));
            gardens.Sort((a, b) => SavedGarden.CompareForSearch(a, b, hasLocation, location));
            if (primaryGarden != null && gardens.Remove(primaryGarden))
                gardens.Insert(0, primaryGarden);
            overlay = GardenOverlay.Gardens;
            if (!ui.ShowGardenPicker(gardens.Count, ResumeGarden, () => ScanGardens(null), index =>
                {
                    var site = gardens[index];
                    int number = progress.gardens.IndexOf(site) + 1;
                    string name = string.IsNullOrWhiteSpace(site.displayName) ? $"Garden {number}" : site.displayName;
                    int pots = site.plots.Count;
                    bool active = site == primaryGarden && localGardens.TryGetValue(site, out var frame) &&
                        frame != null && GardenTracking.IsTracked(frame.parent);
                    string status = active ? "Current garden" : locatedGardens.Contains(site) ? "Recognized here" : "Nearby";
                    return (name, $"{pots} {(pots == 1 ? "pot" : "pots")} · {status}", active);
                }, index => ScanGardens(gardens[index])))
                ResumeGarden();
        }

        bool IsNearActiveGarden(SavedGarden site) =>
            primaryGarden?.hasLocation == true && site.hasLocation &&
            site.DistanceTo(primaryGarden.latitude, primaryGarden.longitude) <= 35 + primaryGarden.LocationAccuracy + site.LocationAccuracy;

        void ScanGardens(SavedGarden selected)
        {
            ResumeGarden();
            if (!tracker.Ready || tracker.Searching)
                return;

            if (selected != null && !GardenTracking.HasMap(selected))
            {
                Announce("This garden is no longer saved.");
                return;
            }

            if (selected != null && localGardens.TryGetValue(selected, out var targetFrame) &&
                targetFrame != null && GardenTracking.IsTracked(targetFrame.parent))
            {
                primaryGarden = selected;
                Announce("Garden selected.");
                return;
            }

            if (selected == null)
            {
                foreach (var pair in localGardens)
                {
                    if (pair.Value == null || !GardenTracking.IsTracked(pair.Value.parent) ||
                        !SavedGarden.Contains(pair.Value.position, view.transform.position))
                        continue;
                    primaryGarden = pair.Key;
                    Announce("Your garden is already tracked here.");
                    return;
                }
            }

            foreach (var site in localGardens.Keys)
            {
                if (GardenTracking.HasMap(site))
                    continue;
                Announce("Keep the camera on this area until the garden location is saved.");
                return;
            }

            var candidates = selected == null ? progress.gardens : new List<SavedGarden> { selected };
            SavedGarden fallback = selected != null && primaryGarden != selected ? primaryGarden : null;
            if (selected != null && fallback != null && GardenTracking.HasMap(fallback))
                candidates.Add(fallback);
            progress.Save();
            selectedGardenForSearch = selected;
            tracker.StartSearch(candidates, retry: true, fallbackGarden: fallback);
            RenderRun();
        }

        void LoadSpatialGarden(SavedGarden garden, Transform origin)
        {
            if (localGardens.TryGetValue(garden, out var existing))
            {
                if (existing != null && existing.parent == origin)
                    return;
                UnloadSpatialGarden(garden, existing);
            }
            var frame = art.Set("Garden reference", origin);
            frame.SetLocalPositionAndRotation(garden.offset, garden.rotation);
            localGardens.Add(garden, frame);
            locatedGardens.Add(garden);
            garden.lastSeenUtcTicks = System.DateTime.UtcNow.Ticks;
            foreach (var saved in garden.plots)
                plots.Add(new GardenPlot(origin, saved.pot, art, ui, view, frame, saved));
            RestoreDecorations(garden.decorations, frame);
            progress.Save();
            if (overlay == GardenOverlay.None)
                Announce("Garden found.");
        }

        bool IsInActiveGarden(Transform model) => primaryGarden == null ||
            (model != null && localGardens.TryGetValue(primaryGarden, out var frame) && model.parent == frame);

        SavedGarden GardenForPlacement(Transform anchor)
        {
            SavedGarden nearest = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var pair in localGardens)
            {
                if (pair.Value == null || !GardenTracking.IsTracked(pair.Value.parent) ||
                    !SavedGarden.Contains(pair.Value.position, anchor.position))
                    continue;
                if (pair.Key == primaryGarden)
                    return pair.Key;
                float distance = (pair.Value.position - anchor.position).sqrMagnitude;
                if (distance >= bestDistance)
                    continue;
                nearest = pair.Key;
                bestDistance = distance;
            }
            if (nearest != null)
                return nearest;

            var garden = new SavedGarden
            {
                id = System.Guid.NewGuid().ToString("N"),
                lastSeenUtcTicks = System.DateTime.UtcNow.Ticks
            };
            var frame = CreateGardenFrame(anchor);
            garden.offset = frame.localPosition;
            garden.rotation = frame.localRotation;
            localGardens.Add(garden, frame);
            progress.gardens.Add(garden);
            locatedGardens.Add(garden);
            return garden;
        }

        void SaveSpatialMaps()
        {
            foreach (var pair in localGardens)
            {
                var garden = pair.Key;
                if (pair.Value == null)
                    continue;
                bool dirty = false;
                if ((pair.Value.position - view.transform.position).sqrMagnitude <= 9f &&
                    GardenTracking.IsTracked(pair.Value.parent) && tracker.TryPreciseGardenLocation(out var location) &&
                    (!garden.hasLocation || location.horizontalAccuracy < garden.LocationAccuracy * .80f))
                {
                    garden.hasLocation = true;
                    garden.latitude = location.latitude;
                    garden.longitude = location.longitude;
                    garden.locationAccuracy = location.horizontalAccuracy;
                    dirty = true;
                }
                if (tracker.SaveMap(garden, pair.Value.parent, out string anchorId))
                {
                    bool firstMap = string.IsNullOrEmpty(garden.anchorId);
                    garden.anchorId = anchorId;
                    garden.offset = pair.Value.localPosition;
                    garden.rotation = pair.Value.localRotation;
                    dirty = true;
                    if (firstMap && overlay == GardenOverlay.None)
                        Announce("Garden location saved.");
                }
                if (dirty)
                    progress.Save();
            }
        }

        bool RemoveSpatialPot(GardenPlot plot)
        {
            var garden = progress.gardens.Find(site => site.plots.Contains(plot.Record));
            if (garden == null || !localGardens.TryGetValue(garden, out var frame))
                return false;
            MarkGardenActivity(plot);
            garden.plots.Remove(plot.Record);
            garden.layoutRevision++;
            Transform origin = frame != null ? frame.parent : null;
            if (plot.Anchor != origin)
                tracker.Release(plot.Anchor);
            if (garden.plots.Count != 0)
                return false;

            ReturnGardenDecorations(garden.decorations);
            localGardens.Remove(garden);
            progress.gardens.Remove(garden);
            locatedGardens.Remove(garden);
            if (primaryGarden == garden)
            {
                primaryGarden = null;
                foreach (var pair in localGardens)
                {
                    if (pair.Value == null || !GardenTracking.IsTracked(pair.Value.parent))
                        continue;
                    primaryGarden = pair.Key;
                    break;
                }
            }

            // Persist removal before deleting the spatial files for this garden.
            progress.Save();
            tracker.ForgetMap(garden);
            if (frame != null)
                Destroy(frame.gameObject);
            tracker.Release(origin);
            return true;
        }
#endif

        bool HasPotAt(Vector3 position)
        {
            if (DecorationOccupies(position))
                return true;
            foreach (var plot in plots)
            {
                if (plot.Model == null)
                    continue;
#if UNITY_IOS && !UNITY_EDITOR
                if (!IsInActiveGarden(plot.Model))
                    continue;
#endif
                Vector3 delta = plot.Model.position - position;
                if (Mathf.Abs(delta.y) < .12f && delta.x * delta.x + delta.z * delta.z < .22f * .22f)
                    return true;
            }
            return false;
        }

        void ToggleBag()
        {
            bagOpen = !bagOpen;
            RenderRun();
        }

        void RenderBag()
        {
            string hint = gardenMessage ?? GardenHint();
            int tab = (int)bagTab;
            if (!ui.ShowBag(tab, hint, selected => SelectBag((InventoryTab)selected), out tray, out gardenHint))
            {
                tray = ui.Card("Garden bag", 26, 723, 548, 239, GardenUi.Cream);
                tray.GetComponent<Image>().raycastTarget = true;
                gardenHint = ui.Label(hint, 49, 727, 501, 40, 21, GardenUi.Forest, true);
                ui.Button("Pots", 49, 773, 151, 45, () => SelectBag(InventoryTab.Pots), bagTab == InventoryTab.Pots);
                ui.Button("Seeds", 210, 773, 151, 45, () => SelectBag(InventoryTab.Seeds), bagTab == InventoryTab.Seeds);
                ui.Button("Fertilizer", 371, 773, 180, 45, () => SelectBag(InventoryTab.Fertilizer),
                    bagTab == InventoryTab.Fertilizer);
            }
            int count = bagTab switch
            {
                InventoryTab.Pots => GardenProgress.Pots.Length,
                InventoryTab.Seeds => GardenProgress.Seeds.Length,
                InventoryTab.Decor => GardenProgress.DecorNames.Length,
                _ => 2
            };
            const int spacing = 194;
            var list = ui.HorizontalList(49, 828, 502, 124, Mathf.Max(502, count * spacing));
            for (int i = 0; i < count; i++)
                RenderBagItem(i, i * spacing, list);

            Canvas.ForceUpdateCanvases();
            list.horizontalNormalizedPosition = bagScroll[tab];
            list.onValueChanged.AddListener(value => bagScroll[tab] = Mathf.Clamp01(value.x));
        }

        void RenderBagItem(int index, float x, ScrollRect list)
        {
            int quantity = bagTab switch
            {
                InventoryTab.Pots => progress.potStock[index] - placedPots[index],
                InventoryTab.Seeds => progress.seedStock[index],
                InventoryTab.Decor => progress.decorStock[index],
                _ => index == 0 ? progress.fertilizerStock : progress.bloomBoostStock
            };
            bool unlimited = bagTab == InventoryTab.Seeds && index == 0;
            bool available = unlimited || quantity > 0;
            string name = bagTab switch
            {
                InventoryTab.Pots => GardenProgress.Pots[index],
                InventoryTab.Seeds => GardenProgress.Seeds[index],
                InventoryTab.Decor => GardenProgress.DecorNames[index],
                _ => index == 0 ? "Garden Fertilizer" : "Bloom Boost"
            };
            var cell = ui.Panel("Inventory item", x + 4, 1, 176, 117,
                available ? GardenUi.Paper : GardenArt.Hex(0xE6DFCC), list.content);
            cell.GetComponent<Image>().raycastTarget = true;
            InventoryIcon(bagTab, index, 47, 1, 78, Color.clear, cell);
            ui.Label(unlimited ? "∞" : $"×{quantity}", 126, 7, 40, 33, 20,
                available ? GardenUi.Forest : GardenUi.Muted, true, TextAnchor.MiddleCenter, cell);
            int planted = bagTab == InventoryTab.Pots ? progress.storedPlants.FindAll(plot => plot.pot == index).Count : 0;
            ui.Label(name, 4, planted > 0 ? 75 : 81, 168, 28, 18, available ? GardenUi.Ink : GardenUi.Muted,
                true, TextAnchor.MiddleCenter, cell);
            if (planted > 0)
                ui.Label($"{planted} planted", 4, 101, 168, 15, 13, GardenUi.Muted, false, TextAnchor.MiddleCenter, cell);
            var input = cell.gameObject.AddComponent<GardenDrag>();
            input.List = list;
            if (!available)
                return;
            input.Begin = ev => StartDragging(index, ev);
            input.Move = UpdateDrag;
            input.End = DropFromBag;
        }

        RectTransform InventoryIcon(InventoryTab tab, int index, float x, float y, float size, Color tile,
            Transform parent = null) => tab switch
        {
            InventoryTab.Fertilizer => ui.FertilizerIcon(x, y, size, tile, parent, index == 1),
            InventoryTab.Decor => ui.DecorIcon(index, x, y, size, tile, parent),
            _ => ui.ProductIcon(index + (tab == InventoryTab.Seeds ? GardenProgress.Pots.Length : 0),
                x, y, size, tile, parent)
        };

        string GardenHint() => bagTab switch
        {
            InventoryTab.Seeds => "Drag a seed into an empty pot.",
            InventoryTab.Fertilizer => "Drag fertilizer onto a watered plant.",
            InventoryTab.Decor => "Drag decor onto a flat surface near your pots.",
            _ => "Drag a pot onto a flat surface."
        };

        void SelectBag(InventoryTab tab)
        {
            bagTab = tab;
            bagOpen = true;
            gardenMessage = null;
            RenderRun();
        }

        bool OverTray(Vector2 point) => tray != null && RectTransformUtility.RectangleContainsScreenPoint(tray, point);

        void StartDragging(int index, PointerEventData ev)
        {
            if (dragging || returningPot != null || tracker?.Ready != true)
                return;

            dragging = true;
            dragTab = bagTab;
            dragIndex = index;
            dragPointer = ev.pointerId;
            dragPoint = ev.position;
            dragGhost = InventoryIcon(dragTab, index, 0, 0, 76, GardenUi.Paper);
            dragGhost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            UpdateDrag(ev);
        }

        void UpdateDrag(PointerEventData ev)
        {
            if (!dragging || ev.pointerId != dragPointer)
                return;

            dragPoint = ev.position;
            if (dragGhost != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.Frame, dragPoint, null, out var local))
            {
                dragGhost.anchoredPosition = new Vector2(local.x - ui.Frame.rect.xMin - 38,
                    local.y - ui.Frame.rect.yMax + 90);
            }
        }

        void EndDragging()
        {
            CancelReturningPot();
            dragging = false;
            tracker?.HidePlacement();
            if (dragGhost != null)
            {
                dragGhost.gameObject.SetActive(false);
                Destroy(dragGhost.gameObject);
                dragGhost = null;
            }
        }

        void DropFromBag(PointerEventData ev)
        {
            if (!dragging || ev.pointerId != dragPointer)
                return;

            EndDragging();
            if (OverTray(ev.position) || tracker?.Ready != true)
                return;

            switch (dragTab)
            {
                case InventoryTab.Seeds: DropSeed(ev.position); break;
                case InventoryTab.Fertilizer: ApplyFertilizer(FindPlot(ev.position), dragIndex == 1); break;
                case InventoryTab.Decor: PlaceDecoration(dragIndex, ev.position); break;
                default: DropPot(ev.position); break;
            }
        }

        void DropPot(Vector2 point)
        {
            if (placedPots[dragIndex] >= progress.potStock[dragIndex])
                return;
            var anchor = tracker.Place(point);
            if (anchor == null)
            {
#if UNITY_IOS && !UNITY_EDITOR
                Announce(tracker.PlacementHint);
#else
                Announce(tracker.HasDetectedPlaneTracking
                    ? "Find a clear flat spot before releasing."
                    : "Surface placement requires ARKit or ARCore.");
#endif
                return;
            }

            var plot = new GardenPlot(anchor, dragIndex, art, ui, view);
#if UNITY_IOS && !UNITY_EDITOR
            var site = GardenForPlacement(anchor);
#else
            if (gardenFrame == null)
                gardenFrame = CreateGardenFrame(anchor);
#endif
            int storedIndex = progress.storedPlants.FindIndex(saved => saved.pot == dragIndex);
            if (storedIndex >= 0)
            {
                plot.Restore(progress.storedPlants[storedIndex]);
                progress.storedPlants.RemoveAt(storedIndex);
            }
#if UNITY_IOS && !UNITY_EDITOR
            var frame = localGardens[site];
            plot.AttachToGardenFrame(frame);
            if (anchor != plot.Anchor)
                tracker.Release(anchor);
            plot.RecordPlacement(frame);
            site.plots.Add(plot.Record);
            site.layoutRevision++;
            primaryGarden = site;
#else
            plot.RecordPlacement(gardenFrame);
            progress.garden.Add(plot.Record);
#endif
            placedPots[dragIndex]++;
            plots.Add(plot);
            progress.RecordMission(GardenMission.Goal.Place);
            SavePlantCare(plot);
#if UNITY_IOS && !UNITY_EDITOR
            Debug.Log("Tiny Garden saved a placed pot.");
#endif
            plot.WaitingForPlacement = true;
            plot.Model.gameObject.SetActive(false);
            QueueFarmer(GardenFarmer.ActionKind.Place, plot, () =>
            {
                plot.WaitingForPlacement = false;
                if (GardenTracking.IsTracked(plot.Anchor))
                {
                    plot.Model.gameObject.SetActive(true);
                    StartCoroutine(art.PlayEffect(plot.Model, GardenArt.Effect.Placement));
                }
                PlayGardenSound("PlacePot", 0);
            });
            if (plot.State == GardenPlot.Stage.Empty)
                SelectBag(InventoryTab.Seeds);
            else
            {
                RenderRun();
                Announce("Planted pot placed.");
            }
        }

        void DropSeed(Vector2 point)
        {
            GardenPlot plot = FindPlot(point);
            if (plot == null || plot.State != GardenPlot.Stage.Empty)
            {
                Announce("Release the seed over an empty pot.");
                return;
            }
            if (!progress.Sow(dragIndex) || !plot.Sow(dragIndex))
                return;
            progress.RecordMission(GardenMission.Goal.Sow);
            SavePlantCare(plot);
            plot.ShowPlant(false);
            QueueFarmer(GardenFarmer.ActionKind.Sow, plot, () =>
            {
                plot.ShowPlant(true);
                if (plot.Model.gameObject.activeInHierarchy)
                {
                    StartCoroutine(plot.AnimateSeeds(farmer.ToolTip));
                    StartCoroutine(art.PlayEffect(plot.Model, GardenArt.Effect.Seeds));
                }
                PlayGardenSound("SowSeed", 3);
            });
            RenderRun();
            Announce("Tap the water icon to care for this seed.");
        }

        GardenPlot FindPlot(Vector2 point, bool includeBadge = false)
        {
            if (tracker?.Ready != true)
                return null;
            Ray ray = view.ScreenPointToRay(point);
            float closest = float.PositiveInfinity;
            GardenPlot target = null;
            foreach (GardenPlot plot in plots)
            {
                if (busyPlots.Contains(plot) || !GardenTracking.IsTracked(plot.Anchor) || !plot.TryTap(ray, point, includeBadge, out float distance) || distance >= closest)
                    continue;
                closest = distance;
                target = plot;
            }
            return target;
        }

        void HoldPot(Vector2 point)
        {
            if (dragging || overlay != GardenOverlay.None || NeedsRestore)
                return;

            if (TryReturnDecoration(point))
                return;
            var plot = FindPlot(point);
            if (plot == null)
                return;
            if (plot.State != GardenPlot.Stage.Empty)
            {
                Announce("Harvest the plant before returning this pot.");
                return;
            }

            returningPot = plot;
            returnGhost = ui.ProductIcon(plot.PotIndex, 0, 0, 80, GardenUi.Paper);
            MoveReturningPot(point);
            PlayButtonSound();
            Announce("Drag the pot onto the bag icon.");
        }

        void MoveReturningPot(Vector2 point)
        {
            if (returnGhost != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.Frame, point, null, out var position))
                returnGhost.localPosition = position + new Vector2(-40, 40);
        }

        void CancelReturningPot()
        {
            returningPot = null;
            if (returnGhost != null)
                Destroy(returnGhost.gameObject);
            returnGhost = null;
        }

        void DropReturningPot(Vector2 point)
        {
            var plot = returningPot;
            CancelReturningPot();
            if (plot == null || overlay != GardenOverlay.None || tracker?.Ready != true ||
                bagButton == null || !RectTransformUtility.RectangleContainsScreenPoint(bagButton, point))
                return;

            ReturnPot(plot);
        }

        void ReturnPot(GardenPlot plot)
        {
            if (busyPlots.Contains(plot) || plot.State != GardenPlot.Stage.Empty || !plots.Remove(plot))
                return;

            plot.Model.SetParent(stage, true);
#if UNITY_IOS && !UNITY_EDITOR
            bool gardenRemoved = RemoveSpatialPot(plot);
#else
            progress.garden.Remove(plot.Record);
            bool gardenRemoved = progress.garden.Count == 0;
            if (gardenRemoved)
            {
                ReturnGardenDecorations(progress.previewDecorations);
                progress.gardenMapAnchor = "";
            }
            if (plot.Anchor != gardenOrigin)
                tracker.Release(plot.Anchor);
            if (plots.Count == 0)
            {
                tracker.Release(gardenOrigin);
                gardenOrigin = null;
                gardenFrame = null;
            }
#endif
            placedPots[plot.PotIndex]--;
            progress.Save();
            QueueFarmer(GardenFarmer.ActionKind.Return, plot, () =>
            {
                Destroy(plot.Model.gameObject);
                PlayGardenSound("Popup", 4);
                Announce(gardenRemoved ? "Last pot returned. Empty garden removed." : "Pot returned to your bag.");
            });
            RenderRun();
        }

        void TouchPlot(Vector2 point)
        {
            if (dragging || overlay != GardenOverlay.None)
                return;
            var plot = FindPlot(point, true);
            if (plot == null)
                return;

            switch (plot.State)
            {
                case GardenPlot.Stage.Water:
                    plot.Water();
                    progress.RecordMission(GardenMission.Goal.Water);
                    SavePlantCare(plot);
                    if (plot.State == GardenPlot.Stage.Fertilizer)
                        plot.ShowPlant(false);
                    QueueFarmer(GardenFarmer.ActionKind.Water, plot, () =>
                    {
                        plot.ShowPlant(true);
                        if (plot.Model.gameObject.activeInHierarchy)
                            StartCoroutine(art.PlayEffect(plot.Model, GardenArt.Effect.Water, farmer.ToolTip));
                        PlayGardenSound("Water", 7);
                    });
                    break;
                case GardenPlot.Stage.Fertilizer:
                    ApplyFertilizer(plot);
                    break;
                case GardenPlot.Stage.Ready:
                    Transform harvestedPlant = plot.HarvestFlower;
                    if (harvestedPlant == null)
                        break;
                    QueueFarmer(GardenFarmer.ActionKind.Harvest, plot, () =>
                    {
                        if (!plot.ClearBloom(out _))
                            return;
                        MarkGardenActivity(plot);
                        var reward = progress.Harvest(plot.PotIndex, plot.SeedIndex);
                        if (plot.Model.gameObject.activeInHierarchy)
                            StartCoroutine(art.PlayEffect(plot.Model, GardenArt.Effect.Harvest));
                        PlayGardenSound("Harvest", 15);
                        if (overlay == GardenOverlay.None)
                        {
                            RenderRun();
                            Announce($"+{reward.Coins} coins · +{reward.Xp} XP" +
                                (reward.LevelUp ? $" · Level {progress.Level}!" : ""));
                        }
                    }, harvestedPlant);
                    break;
                case GardenPlot.Stage.Empty:
                    if (bagOpen)
                        SelectBag(InventoryTab.Seeds);
                    else
                        Announce("Open your bag and choose a seed.");
                    break;
            }
        }

        void MarkGardenActivity(GardenPlot plot)
        {
#if UNITY_IOS && !UNITY_EDITOR
            var site = progress.gardens.Find(garden => garden.plots.Contains(plot.Record));
            if (site != null)
            {
                site.lastActivityUtcTicks = System.DateTime.UtcNow.Ticks;
                primaryGarden = site;
            }
#endif
        }

        void SavePlantCare(GardenPlot plot)
        {
            MarkGardenActivity(plot);
            progress.Save();
        }

        void ApplyFertilizer(GardenPlot plot, bool premium = false)
        {
            if (plot == null || plot.State != GardenPlot.Stage.Fertilizer)
            {
                Announce("Water this plant before adding fertilizer.");
                return;
            }
            int stock = premium ? progress.bloomBoostStock : progress.fertilizerStock;
            if (stock <= 0)
            {
                Announce(!premium && progress.bloomBoostStock > 0 ? "Drag Bloom Boost from your bag." : "Buy fertilizer in the Shop.");
                return;
            }
            if (!plot.Fertilize(premium ? .65f : 1f))
                return;

            if (premium)
                progress.bloomBoostStock--;
            else
                progress.fertilizerStock--;
            progress.RecordMission(GardenMission.Goal.Fertilize);
            SavePlantCare(plot);
            QueueFarmer(GardenFarmer.ActionKind.Fertilize, plot, () =>
            {
                if (plot.Model.gameObject.activeInHierarchy)
                    StartCoroutine(art.PlayEffect(plot.Model, GardenArt.Effect.Fertilizer, farmer.ToolTip));
                PlayGardenSound("SowSeed", 6);
            });
            RenderRun();
        }

        void QueueFarmer(GardenFarmer.ActionKind action, GardenPlot plot, System.Action contact, Transform flower = null)
        {
            farmer ??= new GardenFarmer(art, view, stage);
            busyPlots.Add(plot);
            farmerActions.Enqueue(PerformFarmerAction(action, plot, contact, flower));
            if (!farmerRunning)
                StartCoroutine(RunFarmerQueue());
        }

        IEnumerator RunFarmerQueue()
        {
            farmerRunning = true;
            while (farmerActions.Count > 0)
                yield return farmerActions.Dequeue();
            farmerRunning = false;
        }

        IEnumerator PerformFarmerAction(GardenFarmer.ActionKind action, GardenPlot plot, System.Action contact, Transform flower)
        {
            if (action == GardenFarmer.ActionKind.Place)
            {
                float trackingDeadline = Time.unscaledTime + 1f;
                while (overlay == GardenOverlay.None && tracker?.Ready == true &&
                    !GardenTracking.IsTracked(plot.Anchor) && Time.unscaledTime < trackingDeadline)
                    yield return null;
            }

            Vector3 target = plot.Model.position;
            Quaternion rotation = plot.Model.rotation;
            bool Visible()
            {
                if (overlay != GardenOverlay.None || tracker?.Ready != true)
                    return false;
                if (action != GardenFarmer.ActionKind.Return && !GardenTracking.IsTracked(plot.Anchor))
                    return false;
                Vector3 point = view.WorldToViewportPoint(target + Vector3.up * .10f);
                return point.z > .06f && point.x > -.10f && point.x < 1.10f &&
                    point.y > -.10f && point.y < 1.10f;
            }

            yield return farmer.Perform(action, target, rotation, plot.PotIndex, flower, Visible, contact);
            busyPlots.Remove(plot);
        }

        void Announce(string message)
        {
            gardenMessage = message;
            hintUntil = Time.unscaledTime + 4;
            if (gardenHint != null)
            {
                gardenHint.text = message;
                if (!bagOpen)
                    gardenHint.transform.parent.gameObject.SetActive(true);
            }
        }

        static void StartGardenMusic()
        {
            if (music != null)
                return;

            var player = new GameObject("Garden audio");
            DontDestroyOnLoad(player);
            uiSound = player.AddComponent<AudioSource>();
            uiSound.playOnAwake = false;
            uiSound.clip = Resources.Load<AudioClip>("TinyGarden/Audio/Popup");
            uiSound.volume = .75f;
            music = player.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.clip = Resources.Load<AudioClip>("TinyGarden/Audio/GardenTheme");
            music.loop = true;
            music.volume = .24f;
            if (music.clip != null)
                music.Play();
        }

        static void PlayButtonSound()
        {
            if (uiSound != null && uiSound.clip != null)
                uiSound.PlayOneShot(uiSound.clip);
        }

        void PlayGardenSound(string clipName, int fallbackNote)
        {
            var clip = Resources.Load<AudioClip>("TinyGarden/Audio/" + clipName);
            if (clip != null)
                sound.PlayOneShot(clip, .7f);
            else
                art.Chime(sound, fallbackNote);
        }

#if UNITY_EDITOR_OSX
        void StartEditorAr()
        {
            editorAr = new EditorArFeed(view);
            reticle = art.Reticle(stage);
            tracker = new GardenTracking(view, reticle, () => editorAr.Ready, editorAr) { IsOccupied = HasPotAt };
            ui.EnableWorldTouch(TouchPlot, HoldPot, MoveReturningPot, DropReturningPot);
            RenderRun();
        }

        void RenderEditorArWaiting()
        {
            tracker.HidePlacement();
            ui.Button("‹", 32, 34, 66, 62, () => Go("MainMenu"));
            ui.Card("Editor AR link", 26, 718, 548, 262, GardenUi.Cream);
            ui.Label("iPhone AR Tracking", 51, 740, 498, 56, 33, GardenUi.Forest, true);
            editorArStatus = ui.Label(editorAr.Status, 51, 809, 498, 120, 24, GardenUi.Muted);
        }

        void StartMacCamera(bool iPhone)
        {
            macCamera?.Dispose();
            useIPhoneCamera = iPhone;
            macCameraStatus = -1;
            macCamera = new MacCameraFeed(transform, iPhone, view);
            foreach (var plot in plots)
                plot.Model.gameObject.SetActive(false);
            RenderMacCamera();
        }

        void RenderMacCamera()
        {
            if (macCamera.Live)
            {
                if (tracker == null)
                {
                    view.orthographic = false;
                    view.transform.position = new Vector3(0, .94f, -1.26f);
                    view.transform.LookAt(new Vector3(0, .06f, .18f));
                    reticle = art.Reticle(stage);
                    tracker = new GardenTracking(view, reticle, () => macCamera?.Live == true) { IsOccupied = HasPotAt };
                    ui.EnableWorldTouch(TouchPlot, HoldPot, MoveReturningPot, DropReturningPot);
                }
                RenderRun();
                return;
            }

            ui.Clear();
            ui.Button("‹", 32, 34, 66, 62, () => Go("MainMenu"));
            ui.Panel("Camera badge", 115, 35, 370, 62, GardenUi.Cream);
            ui.Label(useIPhoneCamera ? "iPhone Camera" : "Mac Camera", 120, 36, 360, 60, 27, GardenUi.Forest, true, TextAnchor.MiddleCenter);
            ui.Panel("Camera status", 26, 763, 548, 259, GardenUi.Cream);
            bool live = macCamera.Live;
            bool failed = macCamera.Failed;
            ui.Label(live ? "Live camera" : failed ? "Camera unavailable" : "Starting camera…",
                51, 780, 498, 51, 33, GardenUi.Forest, true);
            string hint = live ? "Use your phone to place a pot with AR tracking." :
                failed ? macCamera.Error ?? (useIPhoneCamera ? "Connect your iPhone using Continuity Camera." : "Check macOS camera permissions and try again.") :
                "Allow camera access if macOS asks.";
            ui.Label(hint, 51, 830, 498, 76, 22, GardenUi.Muted);
            ui.Button(useIPhoneCamera ? "Use Mac Camera" : "Use iPhone Camera",
                51, 930, failed ? 310 : 498, 70, () => StartMacCamera(!useIPhoneCamera), true);
            if (failed)
                ui.Button("Retry", 375, 930, 174, 70, () => StartMacCamera(useIPhoneCamera));
        }
#endif

        void RestartRun() => Begin();

        void RenderComplete()
        {
            ShowGardenModel(progress.pot, progress.seed, false, false);
            ui.Label("Tiny Garden", 34, 76, 532, 110, 56, GardenUi.Forest, true, TextAnchor.MiddleCenter);
            ui.Button("Start AR", 43, 832, 514, 83, Begin, true);
            ui.Button("Main Menu", 43, 931, 514, 70, () => Go("MainMenu"));
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && screen == ScreenKind.Play)
            {
#if UNITY_IOS && !UNITY_EDITOR
                CloseFrontCamera();
#endif
                EndDragging();
                progress?.Save();
            }
        }

        void OnDestroy()
        {
#if UNITY_IOS && !UNITY_EDITOR
            frontCamera?.Dispose();
#endif
#if UNITY_EDITOR_OSX
            macCamera?.Dispose();
            editorAr?.Dispose();
#endif
            tracker?.Dispose();
            ui?.Dispose();
            art?.Dispose();
        }
    }
}
