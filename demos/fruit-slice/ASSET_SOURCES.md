# Fruit Slice — nguồn tài nguyên

Demo sử dụng tệp cục bộ, không gọi nguồn bên ngoài trong lúc chơi. Hình trái cây và bom được tạo riêng cho demo. Các bộ nguồn bên thứ ba được dùng theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

| Tệp trong demo | Tác giả và nguồn | Xử lý |
| --- | --- | --- |
| `Sprites/apple.png`, `orange.png`, `banana.png`, `watermelon.png`, `pineapple.png`, `strawberry.png` và các tệp `-1.png`, `-2.png` cùng tên | Hình tạo riêng bằng OpenAI ImageGen cho demo | Tách hai bảng sprite thành 18 PNG nền trong suốt. Mặt cắt thể hiện phần thịt và hạt theo từng loại quả. |
| `Sprites/bomb.png` | Hình đạo cụ trò chơi tạo riêng bằng OpenAI ImageGen cho demo | PNG nền trong suốt. Canvas bổ sung ánh ngòi cháy và nhãn nhận diện khi quả bom vào sân. |
| `Sprites/forest.jpg` | Nền Forest có sẵn của BROTATO 2D, dựa trên Roboden. Dự án ghi CC0 trong [Roboden-LICENSE.txt](../../Assets/Resources/BrotatoMenu/Maps/Roboden-LICENSE.txt). | Thu nhỏ từ ảnh menu và phủ tối khi vẽ sân. |
| `Fonts/LiberationSans.ttf` | Liberation Sans của Google và Red Hat, [SIL Open Font License 1.1](Fonts/LiberationSans%20-%20OFL.txt). | Dùng lại từ font có sẵn trong dự án để hiển thị rõ dấu tiếng Việt ở tiêu đề kết quả. Scene Unity dùng tham chiếu đến font gốc. |
| `Audio/slice-1.wav` đến `slice-4.wav` | Vrymaa, [Food - Slicing a fruit](https://freesound.org/people/Vrymaa/sounds/807394/), CC0 | Bốn nhát cắt từ bản nghe công khai chất lượng cao, mốc 2,51 / 7,27 / 10,34 / 12,44 giây. Cắt sát tiếng, fade ngắn và cân mức. Demo thay đổi cao độ nhẹ theo loại quả. |
| `Audio/swish-1.wav` đến `swish-4.wav` | artisticdude, [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack), CC0 | Các clip nguồn cùng tên. Bỏ đuôi và khoảng lặng đầu nếu có. Vung dùng ba biến thể, ném dùng hai biến thể nhẹ hơn. |
| `Audio/explosion.wav` | Listener, [Dynamite sound effect](https://opengameart.org/content/dynamite-sound-effect), CC0 | Tách cú nổ chính, fade ngắn và cân mức. |
| `Audio/fuse.wav` | themightyglider, [Simple Fuse Sound](https://opengameart.org/content/simple-fuse-sound), phối từ [bản thu của j1987](https://freesound.org/people/j1987/sounds/111325/), CC0 | Chuyển sang WAV, lọc trầm và thêm fade ngắn ở hai đầu. |
| `Audio/click.ogg`, `count.ogg`, `tick.ogg`, `combo.ogg` | Kenney, [Interface Sounds](https://opengameart.org/content/interface-sounds), CC0 | Lần lượt `click_003`, `switch_002`, `tick_001`, `confirmation_002`. Điều chỉnh âm lượng và cao độ khi phát. |
| `Audio/coins.ogg` | Kenney, [50 RPG sound effects](https://opengameart.org/node/21999), CC0 | Dùng `handleCoins.ogg` khi ví xác nhận trừ xu thành công. |
| `Audio/win.ogg`, `lose.ogg` | Kenney, [85 Short music jingles](https://opengameart.org/content/85-short-music-jingles), CC0 | Lần lượt `jingles_NES00.ogg`, `jingles_NES13.ogg`. |
| `Audio/orchard-loop.ogg` | aqrezes, [arcade background music](https://opengameart.org/content/arcade-background-music), CC0 | Chuyển bản WAV vòng lặp sang OGG và giảm mức phát so với hiệu ứng. |

## Bản nghe thử trên máy

Ba clip TiếngĐộng.com được tải từ liên kết công khai mà người dùng chọn, chuyển từ MP3 sang OGG, giảm mức và thêm fade ngắn. Studio ưu tiên các bản này khi có trong `Audio/TiengDong/`. Thư mục bị loại khỏi Git và bản ZIP phát hành. Trang [Bản quyền TiếngĐộng.com](https://tiengdong.com/copyright) cho phép tải và sử dụng trong dự án, đồng thời yêu cầu tự xác minh quyền của từng clip. Quyền phân phối ba bản dưới đây cùng game chưa được xác minh.

| Tệp nghe thử | Nguồn và thông tin tác giả trên trang |
| --- | --- |
| `Audio/TiengDong/win.ogg` | [Âm thanh Chúc Mừng Chiến Thắng](https://tiengdong.com/am-thanh-chuc-mung-chien-thang), mục tác giả ghi “tiếng chiến thắng”. |
| `Audio/TiengDong/lose.ogg` | [Tiếng khán giả ồ Thất Vọng](https://tiengdong.com/tieng-khan-gia-o-that-vong), mục tác giả ghi `notification-sounds`. |
| `Audio/TiengDong/orchard-loop.ogg` | [Nhạc nền hoạt hình Vui nhộn Dễ thương](https://tiengdong.com/nhac-nen-hoat-hinh-vui-nhon-de-thuong), mục tác giả ghi “Tổng hợp”. |

Vệt chém, nước ép, khói, chớp, rung, bảng điểm và giao diện được dựng trong Canvas/CSS. Trang Pixabay trả HTTP 403 khi tải Fruit Slice, Knife slice và Cartoon Explosion Impact. Các đường dẫn tải Kenney trực tiếp cũng trả HTTP 403, nên demo lấy các gói CC0 do Kenney đăng trên OpenGameArt.


