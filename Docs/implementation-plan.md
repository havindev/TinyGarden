# Kế hoạch dựng Vườn Tí Hon

Từ khóa: kế hoạch, milestone, backlog, prototype, UI Unity, Vuforia, Android APK, nghiệm thu.

## Phạm vi bản nộp

Game casual chăm cây AR trên Android, màn hình dọc. Vườn mở cho phép đặt và chăm nhiều chậu, thu hoạch tại chỗ, gieo tiếp hoặc tự kết thúc. Người chơi nhận xu và XP để mua chậu, nâng cấp chậu và mua giống. Luồng chính đi qua MainMenu và ARGame. Complete được giữ làm scene bố cục cũ. Cửa hàng có trong MainMenu và trong popup của vườn AR. Hướng dẫn nằm trong menu.

Đã dựng UI tiếng Anh, giao diện và điều hướng trong Editor, kinh tế lưu cục bộ và luồng Vuforia trên điện thoại. Build Android là hướng bản nộp. Xcode là hướng cài thử trên iPhone cá nhân. AR hiện vẫn cần xác minh trên thiết bị có Vuforia license đã cấu hình.

## Mốc triển khai

| Mốc | Việc cần làm | Kiểm tra để chốt |
| --- | --- | --- |
| **1. Khung UI và điều hướng** | Tạo ba scene và đăng ký theo thứ tự khởi động. Dựng nút, thẻ, HUD xu/cấp và chữ tiếng Anh theo [Art Direction](art-direction.md). Dựng Cửa hàng với hai tab, Cách chơi, túi chậu/hạt kéo thả và các trạng thái AR. Giữ SampleScene trong dự án. | Từ MainMenu vào được cả hai tab shop và hướng dẫn. Kiểm tra điều hướng và trạng thái thiếu camera AR trong Editor. Chữ và nút nằm trong safe area ở ít nhất hai tỷ lệ màn hình dọc. |
| **2. Gameplay và kiểm tra AR sớm** | Dựng đặt chậu → gieo → tưới → bón phân → đếm ngược 60 giây → nở hoa → thu hoạch. Trên Android, thử Vuforia Ground Plane với một chậu mẫu trước khi làm nhiều asset. | Kiểm tra đồng hồ và UI trong Editor. Trên thiết bị tương thích, đặt chậu lên sàn, kệ hoặc bề mặt ngang khác, đổi góc, mất tracking rồi phục hồi. Kiểm tra quyền camera, đặt lại chậu và trở về menu. |
| **3. Tiến trình, kinh tế và lưu** | Thay dữ liệu mẫu bằng cấu hình chậu, giống, giá và ngưỡng XP. Dùng chung dữ liệu cho HUD, shop, kho và Complete. Lưu hồ sơ cục bộ, kiểm tra điều kiện mua/nâng cấp và ghi thưởng thu hoạch một lần. | Kiểm tra đủ/thiếu cấp, đủ/thiếu xu, nâng quá giới hạn, hết giống mua, chạm thu hoạch liên tục và khởi động lại app. Giống cơ bản luôn cho phép chơi tiếp. |
| **4. Asset và hoàn thiện** | Tạo một chậu đất nung và cây hướng dương để duyệt chất liệu clay trước. Sau khi thống nhất hình khối, làm hai biến thể chậu, các giống mua, icon và phản hồi nghe nhìn. Ưu tiên hoạt ảnh nở hoa, báo mở khóa và hướng dẫn phục hồi tracking. | Chậu và cây đọc rõ ở kích thước thật. Các trạng thái gieo, tưới, nở và thu hoạch có phản hồi dễ phân biệt. Kiểm tra đồng bộ giữa menu, AR, kết quả và shop. |
| **5. APK bản nộp** | Build APK Android và cài thử trên thiết bị thật. Chạy từ lần mở đầu tiên đến thu hoạch, mua hoặc nâng chậu, rồi mở lại app để kiểm tra lưu. Kiểm tra cả lần chạy với hồ sơ mới. | Bản cài mở thẳng MainMenu. Camera và anchor đã được xác minh trên thiết bị đã thử. Toàn bộ luồng chơi, shop và tiến trình hoạt động trên bản APK. Ghi rõ thiết bị và các trường hợp đã kiểm thử. |

## Thứ tự ưu tiên khi cần cắt phạm vi

1. Giữ đủ ba scene, một chậu mặc định, một giống cơ bản và lượt AR chạy ổn định.
2. Giữ cửa hàng, một chậu mở theo cấp, một giống mua được và nâng cấp có giới hạn theo cấp.
3. Thêm biến thể còn lại và hiệu ứng sau khi bản đầu chạy trọn lượt trên Android.

## Phụ thuộc và quyết định cần kiểm chứng

- Mốc AR cần Vuforia license hợp lệ và thiết bị Android hỗ trợ Ground Plane. UI, cửa hàng và đồng hồ có thể được kiểm tra trong Editor.
- Chậu gắn với anchor trong lượt. Hồ sơ lưu bố cục, trạng thái cây và mốc thời gian tăng trưởng. Khi mở lại ứng dụng, **Restore Garden** phục hồi bố cục sau khi người chơi căn lại điểm và hướng của chậu cũ nhất còn trong vườn.
- Giá và ngưỡng XP trên ảnh là minh họa. Chốt thông số sau khi chơi thử thời lượng một lượt và số lượt để mở chậu tiếp theo.
- Khi cập nhật một mốc, ghi kết quả vào tài liệu đúng chủ đề. Xem [UI và scene](ui-scenes.md), [vòng chơi](gameplay.md), [tiến trình](progression.md) và [AR Android](android-ar.md).

## Bản kiểm thử hiện tại

- APK thử nghiệm nằm tại `Builds/Android/TinyGarden-Final.apk`. Đã kiểm tra chữ ký APK, cấu trúc tệp và cấu hình Android ARM64 với SDK tối thiểu 29. Cần chạy trọn một lượt AR trên thiết bị Android tương thích.
- Unity Editor đã kiểm thử danh mục năm chậu và năm giống, lưu và đọc dữ liệu cũ, điều kiện mua/nâng cấp, tiếng bấm nút, VFX và việc tự dọn hiệu ứng. Unity đã nhập bản nhạc Pixabay dài 59,5 giây.
- Đã xuất `Builds/iOS/TinyGarden-Final`, ký bằng Xcode và cài cập nhật thành công trên iPhone 17 Pro Max. Lệnh mở ứng dụng thành công. Luồng camera, nhận diện mặt phẳng và phản hồi âm thanh/VFX qua thao tác chạm thực tế vẫn cần nghiệm thu trên thiết bị.
- Bản `Builds/iOS/TinyGarden-PotReturn` gồm lưu vườn và thao tác giữ rồi kéo chậu vào túi. Đã cài cập nhật và mở ứng dụng trên iPhone 17 Pro Max. Thử căn lại mốc và kéo thả bằng tay trên camera AR vẫn là bước nghiệm thu thiết bị.
- Bản `Builds/iOS/TinyGarden-Spatial` chuyển Play AR trên iPhone sang AR Foundation và ARKit, thêm lưu bản đồ và tự định vị lại vườn đã có bản đồ, cùng điều kiện chỉ cất chậu trống. Unity Editor đã kiểm tra điều kiện cất chậu trước và sau thu hoạch. Xcode build thành công và đã cài cập nhật trên iPhone. Điện thoại đang khóa lúc yêu cầu mở ứng dụng, nên chưa xác minh camera, việc lưu bản đồ hoặc định vị lại ngoài thực tế.
