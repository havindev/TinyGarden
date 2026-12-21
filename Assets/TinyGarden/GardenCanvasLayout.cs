using UnityEngine;
using UnityEngine.UI;

namespace TinyGarden
{
    public sealed class GardenCanvasLayout : MonoBehaviour
    {
        public RectTransform safeArea;
        public RectTransform frame;
        public RectTransform touchLayer;
        public Image backdrop;
        public Sprite roundedSurface;
        public GameObject home;
        public GameObject cover;
        public GameObject shopPage;
        public GameObject shopPopup;
        public Button shopExit;
        public Button[] shopCategories;
        public ScrollRect shopCatalog;
        public RectTransform shopRowTemplate;
        public GameObject arHud;
        public Button arBack;
        public Button arShop;
        public Button arBag;
        public Button arFlipCamera;
        public Button arGardens;
        public GardenFeaturePanel gardenPicker;
        public RectTransform bagDrawer;
        public Text bagHint;
        public Button[] bagCategories;
        public Button play;
        public Button shop;
        public Button journal;
        public Button missions;
        public Button help;
        public GardenStreetMap streetMap;
        public Button[] featureButtons;
        public GardenFeaturePanel[] featurePanels;
        public GardenFeaturePanel[] guidePanels;
        public RawImage homeBackground;
        public RawImage secondaryBackground;
        public Image homePlayPlate;
        public RectTransform homeHeroFrame;
        public RawImage homeWordmark;
    }

    [System.Serializable]
    public sealed class GardenFeaturePanel
    {
        public GameObject root;
        public Button close;
        public Button action;
        public Text summary;
        public ScrollRect list;
        public RectTransform row;
    }
}
