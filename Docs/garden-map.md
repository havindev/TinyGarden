# Garden Map and indoor gardens

## Scope

Tiny Garden creates a garden automatically when the first pot is placed in a new space. The map is a private view of the player's saved gardens. It opens from a dedicated icon on the Main Menu. The Garden Map canvas, marker details, garden cards, filters, and list fallback are authored as Unity prefabs with English UI copy. Native map presentation uses an iOS bridge behind a Unity provider interface.

## Existing foundation

`SavedGarden` already contains a stable ID, AR anchor and transform, plots, optional coordinates and accuracy, activity timestamps, and world-map revisions. On iOS, GPS orders nearby candidates and ARKit attempts to relocalize to a saved world map. Reuse this data and preserve existing IDs, plant stages, plot coordinates, bag counts and economy.

## Spatial model

- A garden belongs to a particular AR space. A stable garden ID and its saved AR reference identify it. A map pin is an approximate geographic location and can group multiple gardens.
- Optional display fields are a player-editable garden name and floor label. Read system floor data when available. Treat altitude and vertical accuracy as search hints. With incomplete data, use generated names and leave the floor unknown.
- Gardens in separate rooms or floors can share GPS coordinates. Keep separate maps and show separate cards beneath an overlapping map pin. Camera relocalization and the expected anchor confirm which garden becomes interactive.
- Saving the first pot allocates its garden ID and persists the plot immediately. World-map capture completes asynchronously. Keep an explicit pending state until its reference is usable. Keep the last usable map and associated spatial revision if a new capture fails. A pending or temporarily unrecognized garden keeps its stock and progress.
- On entry to Play AR, try nearby candidates automatically. A successful match is required before presenting that garden's pots and decorations. After a bounded attempt show guidance, retry, or let the player continue into a new space. Preserve unmatched gardens. Avoid permanent duplication or automatic merging based on GPS or timeout.

## Garden Map

The Map shortcut opens a standalone native MapKit sheet above Main Menu on iPhone. The Unity prefab supplies the standalone popup for Editor and Android. A pin shows the number of gardens in its area, including separate floors when their GPS fixes are nearby. Pins are grouped within 18–35 m based on reported accuracy, with the most accurate fix used as the group coordinate. Tapping a pin resolves an approximate address with Apple reverse geocoding and displays it inside the map callout. If address lookup fails, the pin shows coordinates and accuracy. The map is an overview and does not open AR. Gardens without a fix contribute to the unlocated total. Editor and Android show totals and do not assign GPS to local preview pots.

Location collection is foreground-only. The first pot can be placed with location disabled. Persist only the fix used for that garden and optional improvements recorded during a confirmed visit. Do not upload garden world maps or private garden locations in this milestone. The Android release needs its own verified persistence implementation and can use the shared list while its map and AR adapters are developed.

## Decorations and progression

Once restore works reliably, store each decoration as a stable ID, catalog ID, garden ID and local pose relative to the same garden reference as its pots. Keep ownership and placement changes consistent so a failed save cannot duplicate an item. Purchase decorative items from the shop and place them on the confirmed garden's surfaces. Garden Map and My Gardens derive their plant status from the saved stage and timestamps. A plant awaiting water or fertilizer must retain that stage across restarts.

## Milestones and acceptance

1. Verify persistence on a physical iPhone using two floors in the same building and a third garden at a separate address. Force quit on each floor and test at different angles. Check failed relocalization, interrupted map capture, permission denial, original inventory and plant stages. The camera must never activate the wrong floor's garden when the GPS points overlap.
2. Deliver My Gardens and iOS Garden Map. Check overlapping markers, area counts, address callouts, safe area in portrait, and fallback when a fix or network is unavailable.
3. Add decor placement and retrieval. Verify that each floor restores only its own placed objects, and that collecting or moving one decoration leaves other gardens untouched.

## References

- [ARKit saving and loading world data](https://developer.apple.com/documentation/arkit/saving-and-loading-world-data)
- [ARKit session lifecycle and relocalization](https://developer.apple.com/documentation/ARKit/managing-session-life-cycle-and-tracking-quality)
- [Core Location floor availability](https://developer.apple.com/documentation/corelocation/cllocation/floor?changes=_8%2C_8)
- [MapKit annotations](https://developer.apple.com/documentation/mapkit/mapkit-annotations)
- [Google Maps SDK for iOS billing and credentials](https://developers.google.com/maps/documentation/ios-sdk/usage-and-billing)

## Continuous scan in Play AR

On iOS the horizontal plane manager runs for the life of Play AR. While a pot is dragged, raycasts test the nearest tracked plane polygon. The reticle disappears when tracking is limited, the hit leaves the polygon, a nearby pot occupies the spot, or the pot base would overhang an edge. The same checks run again on release. When tracking or plane data is missing, the existing hint shows “Move slowly to scan nearby surfaces.”

The first pot is saved immediately and the first spatial snapshot is requested when ARKit reports sufficient mapping quality. As the player explores nearby, the game can refresh an existing mapped snapshot after moving about 60 cm or turning about 35 degrees, with a cooldown for background refreshes. The camera may explore within 5 m of the original garden anchor for that refresh. This radius is separate from the rule that groups placed pots. A floor and nearby tabletop can share a garden, while placements above the vertical grouping limit create separate garden records. Older snapshots remain available as a backup.

On compatible iOS devices Unity uses ARKit environment depth to let physical objects obscure the virtual scene. The game continues using plane and anchor tracking when environment depth is unavailable. This path does not generate a traversable room mesh.

Device acceptance: place on the floor and table, verify the ring hides at edges and off surfaces, force quit, then re-enter from a different angle. Repeat on a second floor and verify each garden restores with its own objects. On a depth-capable iPhone, walk around an intervening real surface and verify it obscures the pot correctly.

Verification for this change: Unity compiled the iOS player scripts, including the iOS-only tracker. An Editor check confirmed that a tabletop 0.78 m above the floor can share a garden, while a second floor 2.8 m above and a separate area 2.5 m away remain distinct. Physical relocalization and occlusion checks are pending because Xcode did not enumerate an iPhone in this session.

## Street map in Unity Play Mode

The Garden Map prefab includes a street map with pan, wheel zoom, zoom buttons and count markers. It loads only visible OpenStreetMap raster tiles with an identifiable client and a local seven-day cache. The attribution in the popup links to OpenStreetMap. Unity Editor renders a clearly labeled, non-persistent Ho Chi Minh City demonstration marker for a local garden without GPS. iOS retains the native MapKit popup and reverse-geocoded street addresses. Android and desktop use the Unity map and can show saved coordinates when available. They do not invent street addresses or assign demo coordinates to a save.

Verified in Unity Play Mode: six visible street tiles loaded, the Editor preview showed one simulated garden marker, its callout reported one garden, and the zoom button increased the zoom level. This test used the Editor's local garden save. No device build was required.


## Full-screen map and GPS quality

The Map shortcut opens a full-screen MapKit controller on iPhone and a full-screen Unity map on Editor and Android. The authored Garden Map Screen fills the Unity safe area and preserves the back, status, zoom and attribution controls. A one-finger drag pans the map. A two-finger pinch scales it around the gesture midpoint. Desktop keeps mouse drag and pointer-centered wheel zoom.

iOS saves or refines a garden pin only near a tracked garden when two recent GPS fixes agree and the latest fix reports horizontal accuracy within 25 m. Existing pins keep their saved accuracy until improved. The iOS callout displays the approximate address and reported GPS accuracy. AR tracking handles the physical positions and floor separation independently of GPS.

Unity Play Mode verified that the map fills the safe area and hides Home. Simulated two-touch events increased zoom from 16 to 17 on a spread and returned to 16 on a pinch. Native MapKit source compiled against the iPhone SDK. Real GPS accuracy and physical touch behavior remain device checks.

On iPhone, automatic relocalization waits briefly for GPS when multiple saved maps are available, then gives the first ARKit map up to five seconds and subsequent maps up to three each, within an eight-second search window after camera startup. **Skip Scan** ends the search and keeps all saved garden records. **Scan Again** gives ARKit a wider search and up to 30 seconds. Pots are restored only after ARKit tracks the saved anchor.

A garden requires at least one placed pot, including pots with no seed. Bringing the last empty pot back to the bag removes that garden from the Journal, Map, and nearby search. Any decorations are returned to the bag and the retired spatial map and backup are removed by garden ID. Other gardens at the same coordinates keep their own records and maps. Existing decoration-only garden records are migrated on save load.

## Automatic iPhone recognition

Currently the iPhone stores progress in a local save and each ARKit world map in a file on the device. GPS ranks saved garden candidates. ARKit matches the camera view to a world map and supplies the garden origin. Individual pot positions, rotations, and growth states are stored relative to that garden. This data is currently local to the device. Opening Play AR starts the initial automatic search. Flipping the camera retains the active garden and resumes the existing rear session without starting another map search. Open the garden icon in Play AR for the **Nearby Gardens** picker and **Scan Again**. If the camera is already near a tracked garden, the scan keeps its live anchor and all placed pots. If tracking is lost or the player moves away, the scan ranks saved maps by GPS and recent activity, then rebuilds the garden on a verified ARKit anchor. A saved pin can appear in Garden Map while ARKit is still trying to match the corresponding physical space. Nearby records are listed by name and pot count. Selecting a row tries that garden first and can fall back to the current garden. GPS proximity supplies candidates, and visual relocalization confirms the selected space. Each garden keeps its own plants and coordinates.

## iPhone Garden Tags (development experiment)

The tag prototype is disabled for players. The default flow uses rear-camera world-map recognition.

Print [Garden Tags](Garden-Tags.pdf) at Actual Size (100%). Check that the black QR square measures 80 mm on each side. Leave the white border intact and secure a unique tag flat beside a pot on the same surface, within 60 cm. In Play AR, point the rear camera at the tag until “Garden Tag 001 linked” appears. The tag stays linked to that garden across app launches. Existing gardens link when the rear camera sees the tag near one of their pots.

The rear camera saves the tag’s pose relative to the existing garden frame. Each pot and decoration retains its saved garden-relative pose. Front preview estimates a camera pose from the linked tag and uses the intrinsics delivered with the same video frame. Front preview currently displays pots while the matching tag and the pot are in view. It pauses placement and plant interactions. The front feed is fitted to the screen using the same bounds as its AR projection.

Returning to rear AR first resumes the retained session. If the garden anchor is lost and the rear camera recognizes the linked tag, the game reconstructs the garden frame and creates an ARKit anchor. A saved world map provides an additional recovery path. Garden tags supplement standard ARKit placement and saved world maps. GPS identifies the area for Garden Map.

Device acceptance covers repeated rear → front → rear switching, moving and rolling the phone while viewing the tag, tag occlusion, restarting the app, and verifying garden identity and growth state at two distinct locations. On physical devices, verify that the pot base aligns with the same mark on the table and exits the image with that physical location.
