# Art Direction UI

Từ khóa: art direction, style reference, ImageGen, clay, bảng màu, asset, icon, chất liệu, typography.

![Bảng Art Direction của Vườn Tí Hon](References/ui-art-direction.png)

## Tiêu chí duyệt asset

Ưu tiên vẻ dễ thương của đồ chơi nặn tay. Chậu thấp, thân tròn, lá mập, hoa hơi quá khổ và vài sai lệch nhẹ giữa các cánh giúp từng cây có cá tính. Dùng màu lì, bóng mềm và bề mặt sạch. Giảm hạt trang trí, quầng sáng, độ bóng nhựa và chi tiết vụn để giữ hình rõ ở kích thước icon.

Duyệt mỗi bộ ở kích thước sử dụng thật trên màn hình Android. Kiểm tra hình chậu cân, vành và lòng chậu liền mạch, lá mọc từ thân, ánh sáng cùng hướng, mép alpha sạch và các biến thể cùng tỷ lệ. Dựng chữ tiếng Anh và icon trạng thái bằng UI Unity. Tên hiển thị trong game là Tiny Garden. Với prop 3D đặt trong AR, dùng ảnh làm mẫu để dựng mesh và material đơn giản, xem được từ mọi phía.

## Dùng khi tạo asset

Mỗi lần tạo ảnh mới, đính kèm ảnh trên với vai trò tham chiếu phong cách. Chỉ rõ vùng cần tham chiếu, chẳng hạn chậu đất nung ở Main Menu hoặc icon ở dải dưới. Lấy hình dáng, chất liệu, màu và ánh sáng từ vùng đó. Xuất từng prop hoặc icon riêng, căn giữa và yêu cầu nền trong suốt nếu cần compositing. Phần chữ, giá, trạng thái khóa và thanh tiến độ được dựng thành UI Unity riêng để cập nhật được khi chạy.

- **Chất liệu và hình khối.** 3D clay thủ công, đất nung mờ, men gốm satin, cạnh bo tròn và chi tiết lớn đọc được trên màn hình nhỏ. Hoa hướng dương có cánh vàng dày, nhụy nâu, lá xanh có gân nhẹ. Chậu khởi đầu có họa tiết mầm hai lá.
- **Ánh sáng.** Nguồn sáng khuếch tán ấm từ trên trái, bóng tiếp xúc mềm. Giữ hướng sáng và góc nhìn thống nhất giữa các ảnh sản phẩm trong shop.
- **UI.** Nút chính xanh có chữ kem, nút phụ kem có chữ xanh đậm. Thẻ bo mềm, chữ đậm, icon khối lớn. Dùng font bo tròn dễ đọc ở kích thước mobile. Trong AR, để vùng giữa thoáng và gom điều khiển vào thẻ dưới.
- **Biến thể chậu.** Đất nung cam, gốm men xanh, gốm kem viền mật ong. Dùng cùng tỷ lệ và ngôn ngữ hình khối để nhận ra đây là cùng một bộ.

| Vai trò | Hex |
|---|---|
| Giấy kem | `#FFF5DF` |
| Xanh rừng | `#254D3B` |
| Xanh nhạt | `#A2BC87` |
| Xanh lá | `#5E8F50` |
| Đất nung | `#CC7658` |
| Mật ong | `#F2BF54` |
| Chữ tối | `#25382C` |

## Ghi chú khi dựng Unity

Ảnh là bản tham chiếu bố cục và phong cách. Nhãn trên ảnh dùng tiếng Việt. Nhãn khi triển khai trong Unity dùng tiếng Anh. Cảnh bàn gỗ minh họa phần xem camera. Dùng camera thật khi tích hợp AR. Nhãn “Nâng cấp” cạnh chậu cấp 3 trên ảnh chỉ minh họa hình thức nút. Tài khoản cấp 1 phải thấy chậu đó bị khóa. Nút Nâng cấp chỉ xuất hiện cho chậu đã sở hữu và hiển thị trạng thái đúng theo điều kiện ở [tiến trình và kinh tế](progression.md).

## Prompt gốc

Tạo bằng ImageGen tích hợp.

> Use case: ui-mockup. Create a polished wide landscape ART DIRECTION board for the original Vietnamese Android cozy AR gardening game “Vườn Tí Hon”, meant as canonical visual reference for subsequent game asset generation. Editorial studio presentation on warm cream paper. Four LARGE equal fully visible portrait Android screen designs in a straight row, each screen with clear rectangular frame, no device perspective. Composition must prioritize the screens; small shared design token strip below. Art style: tactile handmade matte glazed clay 3D toy diorama with rounded low-poly forms, no outlines on 3D props, warm diffuse upper-left sunlight and soft contact shadows. Color reference: paper cream #FFF5DF, forest #254D3B, sage #A2BC87, leaf #5E8F50, terracotta #CC7658, honey #F2BF54, ink #25382C. Friendly rounded bold readable typography, tasteful Vietnamese diacritics. 1 Main Menu: title “Vườn Tí Hon”, clay terracotta planter with sunflower and jade leaves on a pale round plinth, top HUD “80 xu” and “Cấp 1”, buttons “Chơi”, “Cửa hàng”, “Cách chơi”. 2 AR gameplay: actual-looking quiet sunlit wood tabletop camera feed fills most of screen, same clay planter sitting physically on tabletop, subtle green placement ring, small top status “Chăm cây”, bottom cream action card “Tưới nước” with clear progress and green button. 3 Complete: cream backdrop, same clay sunflower bloom with floating petal sparks, “Thu hoạch!”, reward tiles “+30 xu” and “+15 XP”, buttons “Chơi lại” and “Về menu”. 4 Shop: heading “Cửa hàng”, HUD “80 xu” and “Cấp 1”, tabs “Chậu” and “Hạt giống”, vertical readable tiles showing terracotta pot owned, sage glazed ceramic pot “Cấp 3”, ivory-and-honey glazed pot “Cấp 5”, price and upgrade or locked treatment. Below these mockups put a narrow orderly shared design kit with six large color swatches, sample primary and secondary buttons, silhouettes/icons for coin, seed packet, water droplet, sun, lock and terracotta/sage/honey colored pots. Put optional title “Vườn Tí Hon / UI Art Direction” above if room. Keep whitespace, high contrast, generous margins, usable touch target spacing and short copy. No filler paragraphs, no brand logos or watermarks, no ornamental frames, no excessive embellishments. Highest clarity artwork.

## Bộ icon và chậu trong Unity

- Atlas `Assets/TinyGarden/Resources/TinyGarden/ShopIcons.png` gồm sáu icon đất sét. Hàng trên là Terracotta, Jade Glaze và Honey Glaze. Hàng dưới là Sunflower, Pink Daisy và Lavender. Mỗi icon chiếm một ô trong lưới 3 × 2. Game cắt sprite theo ô và dùng lại tranh khi đổi tab.
- Chậu trong menu, AR và kết quả dùng chung mesh có vành bo tròn, lòng chậu và lớp men tách màu. Mô hình AR đọc được theo nhiều góc nhìn. Ảnh shop thể hiện chất liệu ở kích thước icon.
- Bảng màu nút, độ tương phản và bóng nhẹ dùng chung giữa Shop, MainMenu, bảng thao tác AR và kết quả. Màu nền thẻ thể hiện chậu hay giống đang chọn.

Atlas tạo bằng ImageGen tích hợp với ảnh Art Direction ở đầu tài liệu làm tham chiếu phong cách.

> Create one square transparent game shop icon atlas, style reference attached Vườn Tí Hon: charming handmade matte clay 3D collectibles, natural diffuse upper-left soft light, subtle ceramic texture. Exact evenly spaced 3 columns by 2 rows, six distinct isolated icons, centered within their cells with generous margins and same apparent scale. Top row left to right: rounded terracotta plant pot with tiny cream sprout emblem; sage ceramic planter with same motif; ivory ceramic planter with a honey-yellow glaze lip. Bottom row left to right: cream sunflower seed packet with tiny modeled yellow flower emblem; blush pink daisy seed packet; muted lavender seed packet with purple lavender sprig. Three-quarter camera angle. No text, no type, no framing, no grid lines, no UI, no scenery. No objects crossing cells. Transparent background; no floating decorations.

## Âm thanh tương tác

Ba clip tương tác ban đầu dưới `Assets/TinyGarden/Resources/TinyGarden/Audio` được cắt ngắn, lọc trầm và làm mờ phần đuôi từ các âm thanh phát hành theo [Pixabay Content License](https://pixabay.com/service/license-summary/).

- Đặt chậu, `PlacePot.wav`, 0,42 giây. [Ceramic Plate Set Down, bbrocer](https://pixabay.com/sound-effects/film-special-effects-ceramic-plate-set-down-71330/)
- Rải hạt, `SowSeed.wav`, 0,85 giây. [Pouring Grains of Salt, MattiaMarcelli](https://pixabay.com/sound-effects/film-special-effects-pouring-grains-of-salt-534995/)
- Tưới cây, `Water.wav`, 0,62 giây. [Watering Plants, Angellu16](https://pixabay.com/sound-effects/household-watering-plants-27218/)


Nhạc nền `GardenTheme.wav` là bản guitar nhẹ dài khoảng 59 giây, phát xuyên scene và tự lặp. Bản trong game làm mờ nhẹ đoạn đầu và cuối, dùng mức âm lượng thấp để giữ rõ tiếng thao tác. [Treehouse Lullaby (Short Version), Nomagician, Pixabay](https://pixabay.com/music/lullabies-treehouse-lullaby-short-version-by-nomagician-music-493229/)

Game dùng clip riêng cho bấm nút (`Popup.wav`), mua đồ, nâng cấp, nhận nắng và thu hoạch. Các clip này được soạn riêng cho Tiny Garden.

Hiệu ứng AR gắn vào anchor của từng chậu. Khi đặt chậu, vòng bụi sáng lan sát mặt phẳng. Hạt rơi theo cụm và đất nảy nhẹ. Tưới tạo dòng giọt xanh và tia bắn trên đất. Khi thu hoạch, bông hoa nhấc lên, xoay và thu nhỏ giữa các hạt sáng vàng. Các hiệu ứng tự dọn sau khi chạy xong.

Mèo nông dân là mô hình 3D phong cách đất nặn, lông cam, tạp dề xanh và mũ rơm. Gói hạt và bình tưới có đầu phát hiệu ứng riêng. Khi thu hoạch, mèo cầm chính bông hoa vừa hái. Khi cất chậu, mèo mang chậu cùng loại với chậu đã nhấc.

Mèo chạy chậm hơn, bước chân bớt dồn và giữ tư thế thao tác lâu hơn. Hành động bón phân dùng túi riêng có nhãn màu kem, mèo nghiêng và lắc túi, hạt phân màu nâu rơi từ miệng túi vào đất.

`Assets/TinyGarden/Resources/TinyGarden/ShopCollection.png` được tạo bằng ImageGen tích hợp. Prompt yêu cầu atlas trong suốt 2×2 với chậu Daisy Clay hồng viền kem, chậu Midnight Star chàm có dấu sao, gói Pansy tím kem và gói Calendula cam nhiều lớp. Phong cách đất nặn lì, sáng nhẹ từ trên trái, triển khai độc lập với khung UI. Các món có màu và hình dáng tương ứng trong mô hình Unity.

## Chibi vinyl direction for 3D gameplay assets

[Farmer and prop reference](art/chibi-vinyl-reference.png) was generated with the built-in ImageGen tool from the user-provided collectible-toy photograph. The prompt requested an original ginger tabby gardener, front and rear three-quarter views, an inset glossy eye treatment, sage overalls, and matching sunflower and watering-can props. Use the reference for an oversized head, compact body, clean silhouettes, satin vinyl surfaces and controlled highlights. Keep the terracotta hue on the planter with a smooth glazed finish. This sheet is the visual reference for future Unity 3D models.

## Chibi vinyl art in Unity

Main Menu, navigation, AR HUD, Shop, Garden Book and the launcher icon now use a consistent chibi vinyl treatment. The built-in ImageGen prompts used the approved ginger cat reference, sage gardener clothing, toy glass eyes, smooth finish and softly rounded props. The themed images are in `Assets/TinyGarden/UI`; the existing UI prefab keeps its texture references and layout.

GardenArt and GardenFarmer provide the live 3D meshes and materials. The farmer uses a molded tail, oversized head, glossy eyes and overalls. Its motion pivots and prop contact points are retained. Pots use glazed shells and low-gloss soil. The flower catalog uses sculpted petals and thicker leaves. Rounded details also apply to the gardening tools, decor and VFX props.

Use **Tiny Garden > Bake Vinyl Item Icons** in Edit Mode to render the catalog from the same live models. The menu bakes seven pots, seven flowers, three decorations, fertilizer, the water status icon and the coin icon. Store sizes, order, texture paths and prefab bindings stay stable.

[Render from the actual Unity meshes](art/chibi-vinyl-unity.png). Editor verification checked the farmer mesh hierarchy and animation pivots, the iOS icon slots, and the new shop, fertilizer and decor textures in Play Mode. The art update has not been installed on the iPhone.

## Chibi game UI refresh

Built-in ImageGen created three original assets using the chibi vinyl reference. GardenHeroVinyl is the farmer and sunflower garden diorama. GardenWordmarkVinyl is the molded game title. GardenGuideVinyl is the transparent atlas for Missions, Journal, Help and Market. All are referenced by the editable Canvas prefab. Re-bake item images with **Tiny Garden > Bake Vinyl Item Icons** when catalog meshes change.

## Main Menu composition study

[Full-screen Main Menu mockup](art/main-menu-chibi-direction.png) was generated with built-in ImageGen using the current menu and original chibi character as references. The brief uses a single garden background, an aligned level and coin row, a central logo and farmer, a raised Play button, and a 4+3 grid with the three lower icons centered. This image is an art-direction preview awaiting layout implementation.

`Assets/TinyGarden/UI/GardenBackdropVinyl.png` is the full-bleed menu scenery generated by built-in ImageGen. The prompt asks for a soft chibi garden with leafy edges and a quiet center, with the interface and farmer authored as separate Unity objects.

The secondary-screen polish uses `Assets/TinyGarden/UI/GardenSecondaryVinyl.png`, an ImageGen atlas of the cat with an order envelope, sticker album, garden backpack and market stall. Shop catalog cards use the live Unity product renders in a two-column layout. The edited secondary-screen artwork and card layout are serialized in the shared Canvas prefab.
