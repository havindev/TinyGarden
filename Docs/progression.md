# Tiến trình và kinh tế

Từ khóa: xu, XP, cấp người chơi, cấp chậu, cửa hàng, mua hạt giống, mở khóa, nâng cấp, lưu cục bộ.

## Quyết định

- Thu hoạch cho xu và XP. XP mở cấp người chơi.
- Cửa hàng tách tab Chậu và Hạt giống. Mỗi món hiển thị giá, yêu cầu cấp và trạng thái.
- Kho lưu số lượng sở hữu theo loại, có thể mua nhiều chậu cùng loại. Cấp nâng cấp áp dụng cho loại chậu đó. Mua chậu cao cấp cần đạt cấp người chơi và đủ xu. Mỗi lần nâng một cấp chậu đều tốn xu và phải qua giới hạn cấp người chơi.
- Chậu nâng cấp tăng thưởng thu hoạch. Người chơi chọn chậu đã sở hữu và giống trong kho trước khi gieo.
- Giống mua bằng xu và được dùng khi gieo. Giống cơ bản luôn có sẵn để người chơi tiếp tục kiếm xu.
- Lưu cục bộ xu, XP, chậu đã mua, cấp từng chậu, số lượng hạt giống và lựa chọn đang trang bị.

## Danh mục và cấp mở khóa

Cấp 1 bắt đầu với 80 xu và một Terracotta. Một lần thu hoạch cơ bản thưởng 30 xu và 15 XP. Mỗi 30 XP tăng một cấp người chơi. Cấp chậu tối đa là 5 và không vượt cấp người chơi.

| Pots | Cấp mở | Giá mỗi chậu |
| --- | --- | --- |
| Terracotta | 1 | 35 |
| Jade Glaze | 3 | 100 |
| Honey Glaze | 5 | 240 |
| Blue Porcelain | 7 | 360 |
| Plum Glaze | 9 | 520 |

| Seeds | Cấp mở | Giá mỗi hạt |
| --- | --- | --- |
| Sunflower | 1 | Luôn có sẵn |
| Pink Daisy | 2 | 18 |
| Lavender | 4 | 34 |
| Bluebell | 6 | 52 |
| Cosmos | 8 | 72 |

Mua thêm tăng số lượng chậu, giữ cấp chậu hiện tại. Nâng cấp tăng cấp toàn bộ chậu cùng loại, giữ số lượng và tăng thưởng mỗi lần thu hoạch. Dữ liệu danh mục ba món cũ được mở rộng tại chỗ, giữ xu, XP và số lượng đã mua.

Đã kiểm thử trong Unity Editor việc mở dữ liệu cũ, mua lặp, điều kiện cấp và xu, trừ tiền, giới hạn nâng cấp, lưu lại chậu mới, mua và gieo giống mới, cùng năm ảnh minh họa trên mỗi tab.

## Nghiệm thu sau tích hợp

Thử mua khi đủ điều kiện, thiếu xu và thiếu cấp. Thử nâng lên quá giới hạn, kiểm tra xu chỉ trừ một lần, rồi khởi động lại để kiểm tra dữ liệu lưu. Kiểm tra vẫn có thể bắt đầu lượt khi hết xu hoặc hết giống mua.

Shop có bảy chậu và bảy giống. Daisy Clay mở ở cấp 10 với 630 xu, Midnight Star cấp 12 với 760 xu, Pansy cấp 9 với 86 xu, Calendula cấp 11 với 105 xu. Mã của năm món cũ trong từng nhóm giữ nguyên để đọc hồ sơ cũ.

Missions có sáu mục tiêu một lần gồm đặt chậu, gieo, tưới, bón phân, hái hoa và nâng cấp chậu. Mốc tính từ lần cài bản có Missions. Tiến độ ghi cùng hồ sơ, quyền nhận thưởng được đánh dấu cùng giao dịch cộng xu và XP. Unity Editor đã xác nhận một nhiệm vụ có thể nhận qua UI và không trả thưởng lần hai sau khi tải hồ sơ.
