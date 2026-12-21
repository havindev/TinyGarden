# UI và scene

Từ khóa: MainMenu, ARGame, Complete, Shop, Canvas, safe area, portrait, điều hướng.

## Hướng thiết kế

Xem [Art Direction UI](art-direction.md) để lấy ảnh và thông số tham chiếu. Bảng màu giấy kem, xanh lá đậm, vàng bơ và đất nung. Tựa đề và nội dung giao diện tiếng Anh, nút chính xanh đậm và nút phụ nền sáng. Minh họa chậu cây dùng cùng một ngôn ngữ hình khối trên menu, chơi thử và kết quả. Bố cục dọc, nội dung và các nút nằm trong safe area. Màn AR dành vùng giữa cho camera, góc ngắm và chậu.

## Luồng và thành phần

| Scene | Thành phần | Điều hướng |
| --- | --- | --- |
| MainMenu | Tên game, minh họa, xu, cấp, Chơi, Cửa hàng, Cách chơi | Chơi mở ARGame. Cửa hàng và Cách chơi là các trang trong menu |
| ARGame | Menu trong phiên, Shop, vòng vị trí đặt, túi Pots và Seeds, icon chăm cây, thanh trưởng thành và đếm ngược trên từng cây | Kéo chậu và hạt, chạm tưới và thu hoạch ngay trên từng cây trong vườn. Có thể tiếp tục trồng sau khi thu hoạch. |
| Complete | Scene cũ để xem bố cục, tách khỏi luồng vườn | Thu hoạch không chuyển scene |
| Cửa hàng | Hai tab Chậu và Hạt giống, giá xu, cấp yêu cầu, trạng thái mua/nâng cấp | Quay về MainMenu |

## Trạng thái

Unity đã có ba scene và cửa hàng trong MainMenu. Canvas dùng khung logic 600 × 1066, giao diện co theo safe area và thiết bị render ở độ phân giải gốc. Ảnh Art Direction dùng chữ Việt để tham chiếu bố cục. Tên và nội dung trong game dùng tiếng Anh.

## Nghiệm thu

Mở MainMenu, xem Cách chơi, chuyển cả hai tab shop, quay về menu, chạy trên điện thoại để đi hết lượt AR, kiểm tra kết quả, chơi lại và quay về menu. Kiểm tra nhãn tiếng Anh, safe area và thao tác chạm trên bản Android ở giai đoạn tích hợp.

## Lượt nâng cấp hình ảnh

Hai tab Shop dùng minh họa chậu và gói hạt cắt từ atlas. Nút bị khóa có nền trung tính và dòng điều kiện trên thẻ để phân biệt với tác vụ đang mở. Hai tab Shop cuộn dọc và giữ riêng vị trí cuộn. Unity Editor đã nạp đủ năm ảnh chậu và năm ảnh hạt.

Trong AR, biểu tượng cửa hàng trên HUD mở popup **Shop** với ba tab **Pots**, **Seeds** và **Fertilizer**. Nút quay lại đóng popup và trở về vườn. Biểu tượng túi ở giữa cạnh dưới bật hoặc tắt bảng đồ. Mỗi tab trong túi cuộn ngang và vẫn cho phép kéo món lên vùng camera. Nút Back từ vườn mở menu có **Resume Garden**. Shop và menu giữ scene ARGame đang chạy.

**Garden Journal** mở từ Main Menu hoặc menu đang chơi. Sổ cuộn dọc theo từng vườn, hiển thị giống cây, nhu cầu chăm và thời gian lớn còn lại. Mỗi nhóm đọc trực tiếp hồ sơ. Nút **Play AR** hoặc **Resume Garden** quay lại gameplay.

Canvas và Main Menu được lưu trong `Assets/Prefabs/UI/Tiny Garden Canvas.prefab` và gắn vào ba scene. Mở MainMenu hoặc Prefab Mode để chỉnh tiêu đề, vị trí và nút bằng Inspector. Shop và AR HUD có bố cục lưu trong prefab. Journal, Missions và các trạng thái gameplay dùng dữ liệu hồ sơ để cập nhật nội dung lúc chạy.

## Illustrated navigation

The Main Menu artwork and four icon-first navigation tiles are stored in the shared Canvas prefab. Edit their RawImage and Button components in Prefab Mode. The artwork is hidden in the in-garden menu to leave room for the active garden status. The portrait frame fits inside the device safe area, and the Home buttons anchor to its bottom edge on taller displays.

Artwork created with built-in ImageGen lives in `Assets/TinyGarden/UI`. The cover depicts a ginger gardener cat and sunflower in a hand-cut paper style. The navigation sheet pairs garden-themed illustrations with short English labels. The opaque launcher icon shows the same cat peeking out of a terracotta pot.

The shared prefab also contains the illustrated `Shop Page` and `AR HUD`, including `Bag Drawer`. Select these inactive objects in Prefab Mode and temporarily enable them to preview their layout. During Play Mode the game shows the appropriate group and binds button actions. The shop catalog clones the editable Shop Item Template and binds stock, prices and actions at runtime. Inventory entries, fertilizer details and gameplay status still use the older runtime layout.

`GardenHud.png` provides illustrated Back, Shop, Bag and Close buttons. `GardenShop.png` is the matching market stall artwork for the Shop header. Both were created with ImageGen in the same paper-cut style.

The Play button, navigation tiles, category tabs and catalog cards use a shared 9-sliced rounded sprite. Edit the Button and Image settings in Prefab Mode. Layout bounds were checked against 720 × 1280, 1170 × 2320 and 1080 × 2280 safe-area sizes in the Editor.

### Main Menu side navigation

Shop, Orders and Missions are stacked on the left of the gardener illustration. Collection, Journal, Map and Help are stacked on the right. Both stacks use the same tile width, icon size and vertical spacing. Play is centered beneath the illustration. The controls live in the shared Unity prefab inside the safe area. AR pause uses the same navigation and a narrower status card between the stacks.

[Play Mode preview of the side shortcuts](art/main-menu-side-shortcuts.png). Checked all seven buttons fit inside the Unity safe area.

The Main Menu backdrop has its own full-Canvas RawImage with aspect-fill. The matte-free farmer illustration, side shortcuts and Play remain in the responsive safe-area layout. The full-screen background is also hidden when leaving the Main Menu.

Play is anchored directly beneath the farmer art. A Unity layout check at 320×568, 390×780 and 430×872 kept all eight Home Menu buttons inside the safe area and a consistent gap between the farmer art and Play. [Latest Main Menu Play Mode preview](art/main-menu-fullscreen.png).

### Secondary-screen polish

Garden Market uses a two-column catalog with separate thumbnail wells, clearly labeled price and progression actions, and the existing four inventory categories. Orders, Collection, guide screens and the AR Bag share the chibi vinyl art and raised pastel panels. The Journal shows readable plant-state badges, and the full-screen map uses the game's parchment and forest palette.

[Garden Market Play Mode preview](art/garden-market-grid-preview.png).

Coin values use the gold coin sprite immediately before the numeric value. Level-gated purchase and upgrade buttons show a red padlock in place of the action caption. Insufficient funds keep the normal action caption and price visible with the disabled state. The requirement level stays in the product's status text.

The Main Menu Play button uses a gold face with a dark green label. The secondary screen styling command preserves these prefab colors.

## Secondary screens

Shop, Orders, Collection, Journal, Missions, and Help use the full-screen garden art and rounded inset frames. Each screen has its own illustrated header or accent. The AR bag uses a rounded layered drawer. The Unity map uses floating rounded controls over full-screen tiles. The prefab holds these surfaces and tab layouts. Shop buttons center the action or red lock, coin sprite, and amount as one group, including when the price has more digits. The Main Menu keeps its original background and controls. iPhone uses the existing native MapKit view.

## Chọn vườn trong Play AR

Trên iPhone, icon bản đồ bên trái HUD mở **Nearby Gardens**. Popup cuộn dọc, hiển thị tên, số chậu và trạng thái vườn đang mở. Chạm một dòng để chuyển vườn. **Scan Again** tìm lại khi không có vườn được định vị tại chỗ. Hai vườn cùng tọa độ có thể xuất hiện thành hai dòng riêng.

Icon, popup, lớp chặn thao tác và mẫu dòng nằm trong [Tiny Garden Canvas](../Assets/Prefabs/UI/Tiny%20Garden%20Canvas.prefab). Unity đã kiểm tra popup tạo hai dòng và định tuyến đúng thao tác chạm dòng thứ hai. Việc định vị lại hai vườn trùng tọa độ cần xác nhận trên iPhone.
