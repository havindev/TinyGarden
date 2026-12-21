# Lộ trình hoàn thiện Tiny Garden

Từ khóa: polish, gameplay, UI, UX, Garden Journal, bộ sưu tập, nhiệm vụ, dữ liệu AR, QA.

## Hướng chơi

Tiny Garden là game chăm cây AR nhịp chậm. Người chơi đặt chậu ở các không gian thật, nhìn mèo nông dân chăm vườn và quay lại để thu hoạch. Tưới, bón phân và thu hoạch là các bước tương tác. Đồng hồ sau khi bón phân vẫn chạy khi đóng app. Vườn không có màn thắng bắt buộc.

## Thứ tự triển khai

| Ưu tiên | Hạng mục | Điều kiện hoàn thành |
| --- | --- | --- |
| 1 | **Garden Journal** đọc trạng thái mỗi vườn và các chậu trong túi. | Có đường vào từ Main Menu và menu AR. Sổ hiển thị đúng nước, phân, thời gian còn lại và hoa chín từ hồ sơ. Xem được khi camera chưa nhận ra vườn. |
| 2 | **Chốt luồng camera, tay chạm và dữ liệu.** Kiểm thử vòng trọn trên iPhone và APK Android, nhìn cây từ góc khác, mất tracking, thoát hẳn và vào lại. Thêm mã chậu và tên vườn ổn định để theo dõi khi nhiều bản đồ ở gần. | Trồng ở hai nơi, chậu và cây không đổi lẫn. Đóng ở từng mốc chăm vẫn giữ đúng trạng thái. Thao tác lặp không trừ vật phẩm hay trả thưởng hai lần. |
| 3 | **UI gameplay và hướng dẫn theo bước.** Hướng dẫn thao tác kế tiếp ngay lần đầu vào AR. Đưa Shop, Bag và Journal về cùng kiểu icon và thẻ. Cho phép chỉnh âm lượng nhạc/SFX. | Người mới đặt, gieo, tưới, bón và thu hoạch được từ hướng dẫn trong game. Nút vẫn dễ chạm trên màn dọc 16:9 và 20:9. |
| 4 | **Vòng lặp sau thu hoạch.** Thêm bộ sưu tập các giống đã thu hoạch và việc làm vườn tùy chọn. Thử đơn hàng đổi hoa lấy xu sau khi dữ liệu thu hoạch đã ổn định. | Có lý do trồng nhiều giống, hoàn thành mục tiêu ở nhiều vườn. Hồ sơ cũ vẫn dùng được và có đường kiếm xu khi thiếu phân hoặc giống mua. |
| 5 | **Trình bày và phát hành.** Làm biểu cảm mèo, đồng bộ nhạc/SFX/VFX, rà soát hiệu năng và bản cài. | Mở app, chăm cây, lưu và mở lại vườn trên máy thật. Báo rõ khả năng lưu vị trí của từng nền tảng. |

## Phạm vi đợt đầu

Garden Journal là màn trong menu hiện có. Sổ đọc trực tiếp hồ sơ đang dùng cho AR và cập nhật số giây còn lại ngay khi đang mở. Bấm Play AR hoặc Resume Garden để tiếp tục chơi. Các tên Garden 1, Garden 2 đang lấy từ thứ tự trong hồ sơ. Đặt tên vườn, bộ sưu tập và đơn hàng là các bước tiếp theo.

Kiểm thử đợt đầu trong Unity Editor đã đi qua nút Journal, bốn trạng thái chăm cây, cập nhật đồng hồ trong khi sổ đang mở và nút Play AR. Cần xem lại bố cục trên màn hình điện thoại và nghiệm thu bằng vườn thật trước khi phát hành.

## Visual refresh and returning-player loop

- Main Menu uses a rounded illustrated diorama, a standalone Tiny Garden wordmark and a raised Play button. Orders, Collection and Map keep their own shortcuts. Shop, Missions, Garden Journal and Help have illustrated headers and remain editable in the shared Canvas prefab.
- Missions and Journal use separate visible scroll containers. The former shared Shop container was inactive while either page was open.
- Shop now offers ten pots, ten flower varieties, five decorations and two fertilizers. Higher-level additions are Cloud Glaze, Berry Sundae, Moonstone, Snowdrop, Peony and Moonflower. Mushroom Stool and Songbird Bath add new AR decoration silhouettes. The product previews are renders of the live Unity models.
- Bloom Boost unlocks at level 5, costs 28 coins, and reduces the growing phase from 60 to 39 seconds. It has separate inventory and is applied by dragging from the Fertilizer tab. Growth duration and the existing UTC deadline are persisted together.
- Daily quests reward sowing two seeds, harvesting two flowers, and delivering a cat order. Progress resets on the next UTC day; older mission progress and claimed collection rewards are retained. Collection milestones are 3, 5, 7 and 10 varieties, preserving the older seven-variety reward.

Play Mode verification found visible content in Missions and Journal, ten active cards in each of Pots and Seeds, five Decor cards and two fertilizer products. Progress tests verified a daily reward cannot be claimed twice, Bloom Boost is gated to level 5, the purchase charges 28 coins, and its stock persists on reload. Unity compiled the iOS player scripts. Device AR behavior remains unverified for this revision.

## December iOS verification

The Editor reopened each Main Menu destination, rendered all shop categories, and fetched map tiles. A temporary plot exercised sowing, watering, feeding with Bloom Boost, save/load while growing, reopening with an elapsed timer, and harvest. Isolated progress checks verified purchase and upgrade gates, seed and decor purchases, flower delivery, collection claims and persistence. The iOS device still needs physical validation for plane placement, GPS and floor-by-floor restore.

The signed iOS release with the two-column Market, coin-first prices and red level locks was exported as `Builds/iOS/TinyGarden-Release-20261209-CoinUI/Unity-iPhone.xcodeproj`. Xcode built it successfully. CoreDevice installed it over `com.tinygarden.ar` and confirmed launch on the connected iPhone. The existing app container was updated in place.

On the physical iPhone, Unity logged the first ARKit camera frame with horizontal plane detection and scene depth enabled. CoreDevice also confirmed the app was running after a subsequent launch. The release check did not establish successful pot placement, indoor GPS accuracy or restore on multiple floors.
