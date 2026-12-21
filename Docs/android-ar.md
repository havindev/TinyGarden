# AR và Android

Từ khóa: Android, APK, Vuforia, Ground Plane, PlaneFinderBehaviour, anchor, tracking, quay quanh chậu.

## Quyết định

- Android là nền tảng phát hành đầu tiên. Màn hình dọc.
- Dự án đã có Vuforia Engine 11.4.4. Hướng tích hợp là Ground Plane, tự dò bề mặt ngang và tạo anchor khi người chơi xác nhận điểm đặt. Ví dụ sàn, kệ hoặc ghế. Không có bước quét bàn riêng.
- Sau khi đặt, chậu thuộc anchor trong lượt AR hiện tại. Có thể nhìn chậu từ góc khác khi camera hướng tới chậu và tracking đủ tốt.
- Khi mở lại sau khi đóng ứng dụng, dùng **Restore Garden** để căn lại mốc của chậu cũ nhất còn trong vườn trên mặt phẳng thật. Game dựng lại vị trí tương đối của các chậu theo mốc đó. Hướng camera khi xác nhận quyết định hướng cả vườn. Căn đúng mốc và hướng cũ để khớp với bố cục trước.
- Luồng chơi dùng camera AR trên thiết bị. Khi mất tracking, hiện hướng dẫn phục hồi và tạm khóa tác vụ cần vị trí.

## Trạng thái và xác minh

Android Build Support, SDK, NDK và OpenJDK có trong Unity Editor đã cài. Đã cấu hình Unity cho Android ARM64, IL2CPP, dọc. Nhánh Ground Plane đã tích hợp trong mã nguồn. Kiểm thử AR thật cần Vuforia license hợp lệ, quyền camera và thiết bị hỗ trợ. Kiểm tra quét mặt bàn, đặt, vòng quanh, mất tracking, cấp lại quyền camera và điều hướng sau khi thu hoạch trước khi chốt APK AR.


## Cài thử iPhone qua Xcode

Máy Mac có Unity iOS Build Support và Xcode 26.3. Dùng **Tiny Garden → Export iOS Xcode Project** trong Unity để xuất vào `Builds/iOS/TinyGarden`. Trong Xcode, chọn iPhone đã tin cậy, bật Developer Mode trên máy nếu được yêu cầu và ký bằng Apple Account Personal Team. Provisioning miễn phí hết hạn sau 7 ngày. TestFlight thuộc Apple Developer Program, 99 USD/năm cho đăng ký cá nhân. Test đặt chậu bằng camera cần thiết bị tương thích và license. Bản Xcode đã xuất trước các thay đổi mới nhất. Chờ duyệt lại trong Unity trước khi xuất bản mới.

- [Apple Developer account overview](https://developer.apple.com/help/account/basics/about-your-developer-account/)
- [Unity iOS build process](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/iphone/ios-building-and-delivering/build-process)
- [Vuforia supported versions](https://developer.vuforia.com/library/vuforia-engine/platform-support/supported-versions/)

## Kiểm thử trước khi build

Dùng Unity Editor để kiểm tra MainMenu, hướng dẫn, hai tab Shop, chọn chậu và giống, điều hướng và trạng thái camera. Kiểm tra luồng camera thật, anchor và chăm cây trên thiết bị. Dùng khung dọc 1080 × 1920 và 1080 × 2400 trong Game View. Chờ duyệt bản Editor trước khi build lại.

Scene ARGame có một **AR Camera** gắn VuforiaBehaviour. Trên điện thoại, game kích hoạt component khi camera được phép. Trên macOS Editor, Game View hiển thị webcam thật qua helper AVFoundation riêng vì WebCamTexture làm Unity 6000.6.12f1 bị văng. Nếu thư mục Library được tạo lại, chạy `sh Tools/build-mac-camera.sh` rồi mở ARGame trong Play Mode. Webcam hiển thị hình trực tiếp. Đặt chậu bằng Ground Plane dùng tracking trên điện thoại.

Trong Game View macOS, **Use iPhone Camera** chuyển sang nguồn Continuity Camera và **Use Mac Camera** quay về webcam tích hợp. iPhone cần hiện trong macOS trước khi Unity nhận được khung hình. Game View lật trục dọc của ảnh từ AVFoundation để hiển thị đúng chiều.

## Kiểm thử bản cài iPhone

1. Mở project Xcode mới nhất, chọn target **Unity-iPhone**, bật **Automatically manage signing** và chọn **Personal Team**. Chọn iPhone làm Run Destination và chạy bằng **Product → Run**.
2. Trên iPhone, mở **Play → Start AR** rồi cấp quyền camera. Thử đặt chậu trên sàn hoặc kệ ngang khi vòng xanh hiện.
3. Đi vòng quanh chậu, quay ra chỗ khác rồi hướng về vị trí cũ. Xác nhận chậu giữ vị trí và các bước chăm sóc chỉ mở khi tracking khả dụng.
4. Gieo, tưới ba lần, bón phân và đợi đủ 60 giây. Xác nhận thanh trên cây, hoạt ảnh nở, **Harvest**, xu và XP.
5. Về Shop, thử mua hoặc nâng cấp khi đủ điều kiện, mở lại app và kiểm tra lưu tiến trình.

## Bản sửa màn trống khi Start AR

Xcode xác nhận bản iPhone ban đầu dừng bằng NullReferenceException trong hàm tạo GardenTracking. Khi PlaneFinderBehaviour được tạo bằng AddComponent, hai sự kiện hit test chưa có sẵn. Bản sửa khởi tạo các sự kiện trước khi đăng ký listener, hiển thị trạng thái mở camera trước khi khởi động Vuforia và báo lỗi nếu khởi tạo thất bại. Đã kiểm tra listener trong Unity. Bản Xcode mới nằm ở `Builds/iOS/TinyGarden-AR-Fix`.

## Đặt nhiều chậu bằng kéo thả

Điểm thả đi qua hit test màn hình của Vuforia. Vòng xanh chỉ hiện khi hit hiện tại nằm trên bề mặt ngang, tracking thiết bị ổn định và vị trí trống đủ xa các chậu khác. Game xóa vòng khi kéo khỏi mặt phẳng hoặc kéo về khay, và hit test lần nữa khi thả. Mỗi chậu tạo một anchor riêng. Luồng này yêu cầu fusion nền tảng ARKit hoặc ARCore để tránh đặt lên mặt phẳng giả định của chế độ cảm biến.

- [Vuforia Ground Plane](https://developer.vuforia.com/library/vuforia-engine/environments/ground-plane/ground-plane/)
- [Điều kiện hit test theo Fusion Provider](https://developer.vuforia.com/references/native/structVuHitTestConfig.html)


## Định vị lại không gian trên iPhone

iPhone dùng AR Foundation với ARKit. Camera dò mặt phẳng ngang và chỉ nhận điểm đặt nằm trong đường biên mặt phẳng. Sau khi ARKit thu đủ đặc trưng, game lưu bản đồ cục bộ cùng ID anchor của vườn. Lần vào AR tiếp theo, game nạp bản đồ và giữ các chậu ẩn đến khi ARKit nhận ra lại đúng anchor. Trạng thái **Finding your garden…** hướng dẫn lia chậm camera quanh vị trí đã chơi. Bản iPhone nhiều vườn tự tạo vườn khi đặt chậu đầu tiên; game giữ bản đồ hợp lệ từ bản cũ và đưa chậu từ hồ sơ chưa có bản đồ về túi, giữ cây và đồng hồ. Trên Android, Vuforia vẫn dùng mốc căn tay.

- [Unity ARKit world tracking](https://docs.unity3d.com/Packages/com.unity.xr.arkit@6.6/manual/arkit-session.html)
- [Vuforia ARKit platform handle](https://developer.vuforia.com/references/native/structVuPlatformARKitInfo.html)

### Bản sửa màn hình Starting the camera trên iPhone

Log iPhone của bản Spatial báo `Failed to load session subsystem`. Bản CameraFix đăng ký các ARKit subsystem còn thiếu trước khi khởi tạo XR trong màn AR, và chỉ mở HUD chơi sau khi nhận khung hình và lớp nền camera được bật. Đã cài lại qua Xcode trên iPhone 17 Pro Max. Sau khi bấm Play, log thiết bị xác nhận camera sau gửi khung hình và ARKit bật dò mặt phẳng ngang. Chưa nghiệm thu lưu bản đồ rồi mở lại ứng dụng.


## Nhiều vườn trong cùng nhà trên iPhone

- Một vườn mới được tạo khi đặt chậu đầu tiên ngoài bán kính ngang 2 m hoặc lệch cao độ hơn 0,55 m so với mốc các vườn đang nhận ra. Mỗi vườn có danh sách chậu và bản đồ ARKit riêng.
- GPS khi chơi dùng để ưu tiên bản đồ gần đó. Trong cùng tòa nhà, ARKit xác nhận mốc bằng camera. Khi không có GPS, game thử các bản đồ đã lưu. Người chơi có thể đặt chậu tại nơi mới sau khi tìm xong. Không cần thao tác chọn mốc.
- Bố cục và trạng thái cây lưu ngay lúc đặt. Bản đồ lưu khi ARKit có đủ đặc trưng. Nếu đóng trước khi bản đồ được tạo, lần mở tiếp theo sẽ đưa các chậu đó về túi và giữ cây.
- Nghiệm thu trên thiết bị bằng cách đặt chậu ở tầng 1 và tầng 2, chờ **Garden location saved** ở mỗi nơi, đóng game rồi mở riêng ở từng tầng để kiểm tra đúng vườn và đúng số chậu còn trong túi.

### Không đặt được chậu sau khi tìm vườn trên iPhone

Log của bản FarmerCat cho thấy ARKit nạp bản đồ cũ lần thứ hai khi thời gian tìm vườn hết. Reset phiên không tự xóa `initialWorldMap`. Bản PlacementFix xóa bản đồ khỏi cấu hình ARKit trước khi reset để phiên mới có thể dò bề mặt. Các tệp bản đồ vườn vẫn giữ trên máy. Thông báo lúc tracking chưa ổn định hướng dẫn lia chậm camera thay vì báo thiếu ARKit.

### Ưu tiên GPS và cập nhật bản đồ

Lượt tìm tự động dùng phạm vi 35 m cộng độ sai số ngang của vị trí hiện tại và tọa độ đã lưu. Khi không có GPS dùng được, ưu tiên bản đồ mới nhận diện nhất. Một vườn duy nhất không phải chờ GPS khởi động. Nếu lần đầu không tìm được vườn, **Scan Again** thử cả các bản đồ ngoài vùng ưu tiên và cho ARKit thêm thời gian. Tầng và vị trí từng chậu do camera cùng bản đồ AR xác định.

Thay đổi chậu và cây được lưu vào hồ sơ ngay. Khi camera còn gần vườn và ARKit đã map đủ, game làm mới bản đồ sau thay đổi bố cục và định kỳ khi đang chơi. Giữ một bản đồ dự phòng để phục hồi khi không đọc hoặc giải mã được bản chính. Unity Editor đã kiểm tra khoảng cách có tính sai số, hai vườn tách riêng và tồn kho dùng chung. Kiểm tra nhận lại phòng thật cần iPhone.

Khi nhiều bản đồ nằm trong cùng phạm vi GPS, game ưu tiên vườn vừa được chăm, thay vì vườn vừa được mở. Với hồ sơ cũ chưa có thời gian chăm, ưu tiên vườn có cây đang tưới, chờ phân hoặc đang lớn. **Other Garden** thử một bản đồ khác mà không gộp, xóa hay thay đổi trạng thái cây. Kiểm thử Unity tái tạo được trường hợp cây đang tưới trong một bản lưu và hoa chín ở bản lưu vừa mở bên cạnh.

### Chơi qua iPhone Camera trong Unity Editor

Trong macOS, mở MainMenu rồi Play. Editor dùng Continuity Camera từ iPhone khi có hình. Bấm nhãn **iPhone · Preview** để đổi nguồn camera. Chuột điều khiển đầy đủ vòng chơi trên mặt phẳng preview cố định. Vị trí AR bám không gian và tìm lại vườn dùng bản chạy trên điện thoại. Đã xác nhận nhận khung hình từ iPhone và tạo điểm đặt chậu trong Editor.

## iPhone AR tracking in the macOS Editor

Enable **Tiny Garden → Use iPhone AR Tracking in Editor** before entering Play Mode. In MainMenu, choose **Play** and wait for **iPhone AR Tracking**. Install a Tiny Garden iOS build that includes the Editor AR Link. Connect the unlocked iPhone to Xcode and put the Mac and iPhone on the same trusted local network. Launch the link from the project root:

```sh
xcrun devicectl list devices
ipconfig getifaddr en0
sh Tools/start-editor-ar.sh <device-id> <mac-ip>
```

Allow local network and camera access on iPhone if prompted. Point its rear camera at a well-lit table or floor and move slowly. In the Editor, drag a pot from the bag over the detected surface. The placement ring is visible only within the detected polygon while tracking is valid. Move the iPhone after placing a pot to check that the pot remains anchored. Launch Tiny Garden normally on iPhone to return to the mobile game. Disable the Unity menu option to return to Continuity Camera preview.

The iPhone sends portrait JPEG, camera pose, projection, and horizontal plane polygons from the same ARKit frame. The Editor starts a paired TCP receiver on port 42171 only when Play AR opens. Frames use a random session token and travel directly over the local network without encryption. The Mac firewall may need to allow the Editor's incoming connection. The Editor mode uses temporary game data and does not overwrite the normal preview or iPhone save. Restart Play AR and launch the link again after restarting the phone's AR session. Persistent spatial maps remain part of native iPhone gameplay.

Editor validation exercised the paired receiver on localhost with a known camera pose and bounded polygon. An in-bounds screen ray hit the plane and an out-of-bounds ray was rejected. For device acceptance, confirm the AR Tracking badge, test the reticle crossing the edge of a real surface, move the phone around a placed pot, and confirm placement is disabled after the stream goes stale.

A signed build was installed and launched on an iPhone 17 Pro Max. The Editor received a real horizontal ARKit plane and placed a pot through the normal game placement method. Its world position stayed fixed while the iPhone camera moved. ARKit also reported limited tracking during the device check, which disables placement until tracking recovers.

## Front camera on iPhone

The camera icon in Play AR opens the front video preview. The rear ARKit session resumes after returning to rear view and retains the active garden and its loaded anchors. A new map search requires the garden search control. Automatic garden recognition uses the rear camera and a local ARKit world map. The physical-tag prototype is disabled in player builds.
