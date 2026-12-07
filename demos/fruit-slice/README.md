# Fruit Slice — demo chờ duyệt

Mở [index.html](index.html) trong Chrome hoặc Edge. Bản demo chạy cả qua thư mục cục bộ và máy chủ tĩnh. Giữ chuột trái và kéo qua quả, hoặc vuốt trên màn hình cảm ứng. Phiên thử có 150 xu và mỗi lần chơi lại sau thất bại tốn 50 xu. Tải lại trang sẽ tạo phiên thử mới.

Bản Unity thử trực tiếp bằng cách mở `Assets/Scenes/FruitSlice.unity` và nhấn Play. Giao diện cùng mốc **1920 × 1080 (16:9)** với MainMenu. Tài nguyên riêng được đặt ở `Assets/Resources/Minigame/FruitSlice`. Trong Editor, scene ưu tiên ba bản TiếngĐộng đã tải cục bộ bằng đường dẫn của demo. Build dùng các clip CC0 đi kèm Resources.

## Cân bằng đề xuất

| Hoa quả | Điểm | Tỷ lệ | Cỡ hiển thị (px trong sân) | Hệ số tốc độ ném |
| --- | ---: | ---: | ---: | ---: |
| Táo | 10 | 24% | 83 | 1,00 |
| Cam | 12 | 22% | 86 | 1,02 |
| Chuối | 14 | 17% | 105 | 0,94 |
| Dưa hấu | 16 | 15% | 99 | 0,95 |
| Dứa | 18 | 12% | 116 | 1,05 |
| Dâu tây | 20 | 10% | 72 | 1,09 |

Đếm ngược 3 giây, chơi 20 giây và thắng ở 480 điểm. Mỗi loạt có hai quả trong 14 giây đầu và ba quả trong sáu giây cuối. Khoảng cách giữa các loạt giảm dần và quả bay nhanh hơn về cuối lượt. Quả bom đầu xuất hiện từ đợt ném thứ hai, có ngòi phát sáng và nhãn BOM. Làn có bom được dành riêng đến lúc bom rơi khỏi sân. Chém liên tiếp trong cùng nét kéo thưởng thêm 4/8/12/16 điểm, giới hạn 16 điểm cộng mỗi quả. Combo ngắt nếu nghỉ hơn 250 ms hoặc kéo quá 220 px giữa hai quả trúng.

## Điểm kết nối ví

Demo mặc định dùng ví trong bộ nhớ. Có thể cung cấp `window.fruitSliceWallet` trước khi tải game.js với `getBalance()` và `trySpend(amount, id)`. Hàm trừ trả `{id, ok, balance}` hoặc Promise tương đương. Ví thật chịu trách nhiệm kiểm tra đủ tiền và trừ trong một giao dịch, dùng ID để nhận ra yêu cầu trùng. Demo chỉ khởi động lượt mới khi biên nhận cùng ID xác nhận thành công. Sau lỗi phản hồi, demo khóa chi tiêu để tránh trừ lại trong khi giao dịch chưa rõ trạng thái.

Xem [nguồn tài nguyên](ASSET_SOURCES.md).
