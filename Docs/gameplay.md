# Vòng chơi

Từ khóa: sandbox, casual, túi, drag and drop, nhiều chậu, anchor, tưới, nắng, thời gian, thu hoạch.

1. Mở **Play**, bấm biểu tượng túi ở giữa cạnh dưới để mở **Pots / Seeds**. Vuốt từ phải sang trái trong danh sách để xem thêm món. Kéo chậu lên khỏi danh sách và thả vào vị trí muốn đặt. Bề mặt ngang hợp lệ và còn trống có vòng xanh. Nếu mất hit hoặc tracking, vòng tắt. Thả ở vị trí không hợp lệ giữ nguyên số chậu trong túi.
2. Đổi sang **Seeds** và kéo gói hạt vào chậu trống. Hạt rơi vào chậu kèm âm thanh. Giống mua trừ một hạt sau khi gieo thành công.
3. Khi hiện giọt nước, chạm chậu hoặc icon của nó để tưới. Ba lần tưới làm hạt nảy mầm. Sau lần tưới thứ ba, cây cần một liều phân bón. Kéo **Garden Fertilizer** từ túi vào chậu hoặc chạm nhãn **Needs fertilizer** nếu còn phân. Mèo rải phân, rồi cây tiếp tục theo bộ đếm trưởng thành.
4. Mỗi cây đếm riêng 60 giây. Có thể đặt và chăm chậu khác trong lúc chờ. Thanh tiến trình hiện lại khi camera tìm được đúng chậu trong cùng lượt.
5. Khi hoa nở, chạm trực tiếp hoa hoặc nhãn **Tap to harvest**. Xu và XP được lưu ngay, chậu trống để gieo tiếp. Có thể mở Shop trực tiếp trong AR. Bấm quay về Main Menu để mở menu trong cùng phiên, rồi bấm **Resume Garden** để trở về các chậu đang trồng.

Túi lưu tổng số chậu sở hữu. Game chỉ dành chậu đã đặt trong lượt hiện tại. Shop và menu AR giữ nguyên anchor, cây, số lần tưới và đồng hồ. Cây tiếp tục trưởng thành theo thời gian thực khi các bảng đang mở. Khi đóng hẳn ứng dụng, game giữ chậu đã đặt, bố cục tương đối, giống, số lần tưới và thời điểm trưởng thành. Trên iPhone, nếu đã lưu bản đồ, mở AR và lia chậm camera quanh khu vực cũ để chậu tự hiện. Trên iPhone, chậu đầu tiên ở chỗ mới tự tạo một vườn và bắt đầu lưu bản đồ. Vườn cũ chưa có bản đồ trả chậu về túi, giữ cây và đồng hồ. Android dùng **Restore Garden** để căn lại. Chậu trong vườn được trừ khỏi số chậu có thể kéo từ túi. Bản cũ được cấp một bản sao cho mỗi loại chậu đã sở hữu.

## Nghiệm thu trên thiết bị

Dùng nhiều chậu, trồng hai loại cây, thử gieo chồng, thả ngoài bề mặt, quay camera khỏi mặt phẳng, đợi hai đồng hồ lệch nhau, thu hoạch riêng từng chậu và gieo lại trong cùng lượt. Trong lúc một cây lớn, mở Shop mua thêm giống, quay về menu rồi Resume Garden và kiểm tra timer giảm, chậu giữ vị trí và giống vừa mua có ngay trong túi.

Đã kiểm tra trong Unity Editor hai chậu có bộ đếm lệch nhau, không thể gieo hoặc thu hoạch hai lần trên cùng trạng thái, gieo lại được sau thu hoạch, cả hai tab tạo mục kéo và hồ sơ cũ giữ chậu đã mua. Hit test bề mặt, anchor và các thao tác chạm thật cần kiểm tra trên iPhone hoặc Android.

Kiểm thử lưu vườn trong Unity Editor dùng hồ sơ có ba chậu cùng loại. Sau khi lưu rồi đọc lại, ba chậu vẫn nằm trong bố cục và số chậu khả dụng bằng 0. Kiểm tra cũng đi qua việc đổi tọa độ mốc, khôi phục số lần tưới, cây chín lúc app đóng và chặn thu hoạch hai lần. Việc căn lại mốc và hướng qua camera thật cần kiểm tra trên thiết bị.

Giữ chậu khoảng nửa giây rồi kéo vào biểu tượng túi để cất chậu. Thả ngoài icon hủy thao tác. Chỉ cất được chậu trống. Chậu có cây phải thu hoạch trước. Nếu hồ sơ từ bản thử trước đã cất chậu có cây, kéo loại chậu đó ra để giữ cây và tiếp tục chăm. Cất chậu cập nhật ngay cả dữ liệu vườn lẫn số chậu khả dụng. Nếu cất chậu cũ nhất, lần khôi phục tiếp theo lấy chậu cũ nhất còn lại làm mốc.

Unity Editor đã kiểm tra hai luồng chạm và giữ, cất chậu trống và có cây, chặn cộng tồn kho hai lần, ghi lại số lượng sau khi tải hồ sơ, giữ cây khi đặt lại và dọn bố cục khi cất chậu cuối. Cần kiểm tra kéo thả bằng tay khi camera AR hoạt động trên thiết bị.

Trong Play AR, mèo nông dân chạy từ ngoài khung tới đúng chậu để đặt, gieo, tưới, hái hoa hoặc cất chậu, rồi chạy ra khỏi khung. Mỗi chậu chỉ nhận một thao tác tại một thời điểm, các chậu khác có thể xếp hàng. Game ghi tiến trình ngay khi thao tác hợp lệ. Nếu camera mất mốc hoặc mở menu trong lúc chạy hoạt ảnh, game hoàn tất phản hồi mà vẫn giữ tiến trình đã lưu.

Phân bón nằm ở tab **Fertilizer** trong túi và Shop. Mỗi hồ sơ có hai liều ban đầu, mỗi liều mua thêm giá 10 xu. Cây phải tưới đủ mới dùng được và mỗi chậu chỉ dùng một liều cho mỗi lần gieo. Kho phân bón được lưu cùng hồ sơ.

Kiểm thử lưu cây đi qua gieo, tưới dở, chờ bón phân, đang lớn và chín trong lúc app đóng. Cây đã đến hạn được dựng trực tiếp ở trạng thái có hoa khi tải lại. Game chỉ nhận thu hoạch khi có thao tác chạm hợp lệ trên hoa hoặc nhãn thu hoạch. Nhả tay hoặc thao tác bị hủy khi app vào nền không tự kích hoạt thu hoạch. Chậu chuyển sang trống và nhận thưởng cùng lúc mèo hái hoa.
