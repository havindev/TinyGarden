# Orders, Collection, Garden Map and Decor

## Flows

- Main Menu has separate icon buttons for Orders, Collection and Map. Orders and Collection open independent prefab-authored pages. Map opens a modal above Main Menu.
- Harvest gives the existing coin and XP rewards and adds one flower to a shared stock. Cat Orders consume the required flowers and award coins and XP. The three offers persist between sessions and a delivery replaces its offer. Orders only request varieties unlocked when that offer is generated.
- The first harvest of each variety unlocks its illustration. Discovering 3, 5 or 7 varieties earns a Garden Sign, Cat Statue or Honey Lantern and bonus XP. Delivering flowers keeps the discovery permanently. Older saves retain existing plants, coins and XP and track collections from the next harvest.
- Buy items in Shop > Decor. In Play AR, open Bag > Decor and drag a stocked item onto a clear surface near your pots. The ring previews placement while dragging. Hold a placed decoration to return it to the bag. iOS persists its pose relative to the matched garden anchor. The preview follows its existing local garden restore flow.
- Garden Map opens a native MapKit street map directly from the Map tab on iPhone. Each pin shows how many gardens are nearby. Tap a pin to see its approximate street address. Editor and Android show saved and unlocated totals. The map uses fixes saved by Play AR and has no action that opens a garden.

## Assets and prefabs

`Assets/TinyGarden/UI/GardenBookIcons.png` was created with built-in ImageGen. The four cell illustrations are a cat order envelope, collection guide, map with a pin, and a lantern and cat statue in the existing hand-cut paper style. The Flower Collection reuses the existing illustrated seed catalog. Three AR decoration models are built with the same ceramic, wood and plant materials used by the garden.

Edit Cat Orders Page, Flower Collection Page, Garden Map Popup and both Decor category buttons in `Assets/Prefabs/UI/Tiny Garden Canvas.prefab`. The interactive basemap is a native iOS view. Android and Editor use the garden list.

## Acceptance

Check the three Main Menu shortcuts and the Decor tabs in Shop and Bag. Verify that a delivery consumes only the listed stock, confirm that a milestone can only be claimed once, and verify that the save round-trips. On iPhone, check MapKit with two gardens in one building and a third farther away. From each floor, resume its garden, place a decoration, force quit, and confirm the decoration restores to its original surface. Hold it and restart to verify it stays in inventory. Test without location permission to confirm that the list remains usable.

## Verification

Unity Play Mode verified all four tabs and the Shop shortcut. The save checks verified flower stock consumption, a blocked duplicate delivery without enough flowers, a blocked duplicate milestone claim and a persisted decoration reward. Unity compiled the iOS player scripts, and Clang accepted the MapKit bridge against the iPhone SDK. Map pins, return-to-garden camera matching and physical decoration placement still need a connected iPhone test.

Unity exported `Builds/iOS/TinyGarden-GardenBook/Unity-iPhone.xcodeproj` successfully. The exported project includes the native bridge and links MapKit. Xcode did not enumerate a connected physical iPhone in this session, so no install was attempted.

## Separate navigation verification

Unity Play Mode opened the Orders page, Collection page and Map popup independently. The map overlay kept the Home Menu visible. Shop showed three available decor catalog entries, and the Bag rendered all three decor entries with the placement hint. The iOS MapKit source passed compilation against the iPhone SDK.
