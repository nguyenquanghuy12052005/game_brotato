# BROTATO 2D – Phân tích hệ Cận chiến và toàn bộ âm thanh

## 1. Phạm vi và cách đọc

Tài liệu tổng hợp cấu trúc, luồng hành động, hoạt ảnh, VFX và âm thanh hệ Cận chiến; danh mục âm thanh toàn game và FruitSlice. Mục tiêu là giúp đọc mã, kiểm tra tài nguyên và nghe thử trong Unity.

Phân biệt ba mức thông tin trong tài liệu

- **Mã và tài nguyên** là những gì có thể đối chiếu trong repository.
- **Thiết kế/đề xuất** là yêu cầu trong tài liệu thiết kế và kế hoạch âm thanh. Các con số thử nghiệm chưa phải chỉ số cân bằng chính thức.
- **Kiểm thử thực tế** cần Play Mode và nghe bằng tai. Kết quả kiểm tra mã hoặc ảnh tĩnh không xác nhận chất lượng nghe.

Nguồn chính gồm [đặc tả Rev 2](HEXCORE_SKILL_VISUAL_POLISH_V2_1.md), [ma trận kỹ năng](HEXCORE_FORM_SKILL_MATRIX.md), [kế hoạch âm thanh](../audio/HEXCORE_AUDIO_SYSTEM_PLAN.md), [mốc phối âm](../audio/HEXCORE_AUDIO_SPOTTING.md) và [hướng dẫn Audio Preview](../audio/HEXCORE_UNITY_AUDIO_PREVIEW.md).

## 2. Vị trí và trách nhiệm

### 2.1. Thư mục Cận chiến

Nguồn nằm tại [Assets/Prefabs/Player/Melee](../../Assets/Prefabs/Player/Melee/).

| Thư mục | Nội dung |
| --- | --- |
| Swordsman | Kiếm sĩ khởi đầu, sprite và hoạt ảnh |
| Assassin | Sát thủ, sprite và hoạt ảnh |
| DaoWarrior | Đao sĩ, sprite và hoạt ảnh |
| QiSwordsman | Kiếm khí, sprite và hoạt ảnh |
| Shared/VFX | Hiệu ứng dùng chung, sóng kiếm, tuyệt kỹ và tài nguyên PixelFX |
| Shared/Audio | Các cue âm thanh dùng lại trong hệ Cận chiến |
| Scripts | Điều khiển, catalog kỹ năng, tính đòn đánh và phối hợp VFX/SFX |
| Resources | Dữ liệu tải động, gồm điểm neo hình ảnh và tài nguyên xoay đao |

Các thư mục `Frames`, `Clips` và `HexcorePreview` phục vụ những vai trò khác nhau. Khi truy vết một pose, kiểm tra clip, sprite được tham chiếu và điểm neo theo hướng. Có asset trên đĩa chưa chứng minh clip đó được dùng trong một lượt đánh.

| Script | Vai trò |
| --- | --- |
| [MeleeController.cs](../../Assets/Prefabs/Player/Melee/Scripts/MeleeController.cs) | Vòng đời điều khiển, trạng thái preview/tích hợp, hướng, di chuyển, playback và camera |
| [MeleeSkillController.cs](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs) | Catalog nguồn, pha kỹ năng, hình học vùng đánh, mục tiêu, sát thương, VFX và phát cue |
| [MeleeController.AudioStudio.cs](../../Assets/Prefabs/Player/Melee/Scripts/MeleeController.AudioStudio.cs) | Cầu nối cho sân minh họa trong Audio Preview |
| [GameplayAudio.cs](../../Assets/Scripts/Core/GameplayAudio.cs) | Nạp clip runtime theo ID/pha, phát SFX và quản lý loop |
| [CharacterProgressionTest.cs](../../Assets/Scripts/Core/CharacterProgressionTest.cs) | Điều phối lựa chọn hệ, nhánh và tiến trình trong scene thử/tích hợp |

### 2.2. Scene và phạm vi

| Scene | Cách dùng |
| --- | --- |
| [HexcoreSkillPreview](../../Assets/Scenes/HexcoreSkillPreview.unity) | Kiểm tra pose, kỹ năng, hướng và vùng đánh Cận chiến |
| [BalancingTest](../../Assets/Scenes/BalancingTest.unity) | Chọn hệ và thử chiến đấu trong lượt chơi |
| [Gameplay](../../Assets/Scenes/Gameplay.unity) | Có cấu hình thử tích hợp ba hệ |
| [GameScene](../../Assets/Scenes/GameScene.unity) | Scene vòng chơi chính theo tài liệu dự án, có luồng riêng |
| [AudioPreviewScene](../../Assets/Scenes/AudioPreviewScene.unity) | Nghe cue, lớp riêng, biến thể và xem sân minh họa |

Không suy ra rằng mọi scene đều sử dụng cùng controller hoặc cùng bộ audio chỉ từ tên scene.


### Tra cứu nhanh mã hoạt động của Kiếm sĩ

Kiếm sĩ dùng chung controller với ba nhánh. Các liên kết dưới đây mở trực tiếp file và dòng khai báo trong trình soạn thảo hỗ trợ liên kết dòng.

| Việc cần xem | Mở mã |
| --- | --- |
| Khởi tạo và điều khiển | [Start](../../Assets/Prefabs/Player/Melee/Scripts/MeleeController.cs#L262) · [UpdateIntegratedAim](../../Assets/Prefabs/Player/Melee/Scripts/MeleeController.cs#L196) · [UpdateFreePlay](../../Assets/Prefabs/Player/Melee/Scripts/MeleeController.cs#L585) |
| Chọn form và pose | [SelectForm](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L302) · [RenderOther](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L402) · [ShowBasic](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L683) |
| Đánh thường và xét trúng | [BeginBasic](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L2054) · [SampleBasicHit](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L2067) · [ApplyTrainingDamage](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L3152) |
| Bị động và phản kiếm | [TriggerPassive](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L2152) · [ResolveCounter](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L2138) |
| VFX và hoạt ảnh kỹ năng | [DrawBeat](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L757) · [PlayBasicFrame](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L1753) |
| Âm thanh theo pha | [Play](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L1696) · [PlaySkillCue](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L1718) |
| Bộ phát âm thanh gameplay | [Play](../../Assets/Scripts/Core/GameplayAudio.cs#L67) · [StartLoop](../../Assets/Scripts/Core/GameplayAudio.cs#L15) |
| Catalog 24 kỹ năng | [internal static readonly Skill[] Skills](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L42) · [private static readonly int[][] V2Slots](../../Assets/Prefabs/Player/Melee/Scripts/MeleeSkillController.cs#L1776) |

| Tài nguyên Kiếm sĩ | Mở trực tiếp |
| --- | --- |
| Visual prefab | [SwordsmanVisual.prefab](../../Assets/Prefabs/Player/Melee/Swordsman/SwordsmanVisual.prefab) |
| Animator Controller | [Swordsman.controller](../../Assets/Prefabs/Player/Melee/Swordsman/Swordsman.controller) |
| Idle hướng xuống | [Idle_Down.anim](../../Assets/Prefabs/Player/Melee/Swordsman/Clips/Idle_Down.anim) |
| Chạy hướng xuống | [Run_Down.anim](../../Assets/Prefabs/Player/Melee/Swordsman/Clips/Run_Down.anim) |
| Đánh hướng phải | [Attack_Right.anim](../../Assets/Prefabs/Player/Melee/Swordsman/Clips/Attack_Right.anim) |
| Basic hướng Đông | [Basic_East.anim](../../Assets/Prefabs/Player/Melee/Swordsman/HexcorePreview/Basic/Basic_East.anim) |
| Sprite nguồn | [Frames](../../Assets/Prefabs/Player/Melee/Swordsman/Frames) |
| Hoạt ảnh preview | [HexcorePreview](../../Assets/Prefabs/Player/Melee/Swordsman/HexcorePreview) |
| Cầu nối Audio Preview | [MeleeController.AudioStudio.cs](../../Assets/Prefabs/Player/Melee/Scripts/MeleeController.AudioStudio.cs) |

Ví dụ đọc một đòn Basic theo thứ tự: BeginBasic → ShowBasic → SampleBasicHit → ApplyTrainingDamage → Play. Với bị động, đọc TriggerPassive hoặc ResolveCounter rồi đối chiếu PlaySkillCue.

## 3. Luồng tạo hành động

```text
Input / đánh tự động
  → hướng ngắm và trạng thái nhân vật
  → chọn Basic hoặc kỹ năng hợp lệ
  → bắt đầu đồng hồ thi triển
  → pose, dịch chuyển và VFX theo từng pha
  → kiểm tra vùng đánh hoặc đường bay
  → trúng mục tiêu hợp lệ → sát thương / trạng thái / hit SFX
  → thu thế, kết thúc và hồi điều khiển
```

Trong lượt chơi tích hợp, WASD di chuyển, chuột ngắm, đòn thường tự động. Q/E/R kích hoạt các lõi theo tiến trình mở khóa. Scene preview có bộ điều khiển thử riêng, vì vậy phím ở preview có thể khác gameplay.

### 3.1. Các lớp tạo cảm giác đánh

1. **Pose** xác định vị trí thân, chân, tay và vũ khí theo frame.
2. **Dịch chuyển** cập nhật vị trí thực khi lướt hoặc giáng.
3. **VFX** đi từ tay, mũi kiếm, chân, mục tiêu hoặc điểm đáp theo loại chiêu.
4. **Hình học va chạm** xét vùng có hiệu lực tại thời điểm tương ứng.
5. **Sát thương** và trạng thái áp lên mục tiêu hợp lệ.
6. **Âm thanh** phát tiếng thi triển theo nhịp động tác, tiếng trúng theo va chạm thực.

Một vệt sáng có thể kéo dài sau khi vùng đánh hết hiệu lực. Hạt bụi và dư chấn trang trí cũng không tự tạo thêm hit.

### 3.2. Kiểm tra trúng/hụt

- Kiểm tra hướng và điểm neo theo pose, đặc biệt khi nhân vật đổi hướng.
- Mỗi mục tiêu chỉ nhận số hit theo quy tắc của từng kỹ năng. Nhiều renderer không đồng nghĩa nhiều lần sát thương.
- Đường bay nhanh cần xét đoạn quét giữa các frame để hạn chế bỏ lọt mục tiêu.
- Mục tiêu ngoài vùng không nhận sát thương hoặc tiếng trúng.
- Chiêu giáng đất vẫn có thể có tiếng chạm đất khi không trúng quái.
- Mục tiêu chết hoặc biến mất trong pha chuẩn bị phải được xử lý theo cơ chế của chiêu.
- Vùng debug phục vụ kiểm thử và nên tắt khi xem hình ảnh bình thường.

## 4. Hoạt ảnh và tài nguyên hình ảnh

### 4.1. Kiểm kê theo tạo hình

Số lượng dưới đây là kiểm kê file theo thư mục tại thời điểm phân tích, gồm cả dữ liệu phục vụ preview. Một clip có thể được dùng cho nhiều tổ hợp kỹ năng và hướng.

| Form | PNG Frames | Clip Clips | PNG HexcorePreview | Clip HexcorePreview |
| --- | ---: | ---: | ---: | ---: |
| Kiếm sĩ | 76 | 16 | 536 | 70 |
| Sát thủ | 72 | 16 | 760 | 98 |
| Đao sĩ | 84 | 16 | 760 | 98 |
| Kiếm khí | 80 | 16 | 760 | 98 |

Preview có tám hướng N, NE, E, SE, S, SW, W, NW. Một số hướng sử dụng lựa chọn tư thế từ nguồn hiện có. Kiểm tra từng hướng trong Game View để phát hiện lệch neo hoặc giật khi đổi hướng.

Các nhóm hoạt ảnh cần quan sát gồm Idle, Run, đổi hướng, Basic, lấy đà, lướt, vung, giáng, thu thế và chuỗi riêng của mỗi kỹ năng.

### 4.2. Bản sắc từng form

| Form | Hình ảnh | Hướng âm thanh |
| --- | --- | --- |
| Kiếm sĩ | Bạc, xanh nhạt, vệt sắc gọn | Thép ngân ngắn, gió kiếm rõ |
| Sát thủ | Tím, đỏ tím, dư ảnh mảnh | Dao sắc, lướt nhanh, âm hút ngắn |
| Đao sĩ | Cam vàng, cung đao dày, bụi đất | Gió nặng, kim loại trầm, đá vỡ |
| Kiếm khí | Xanh ngọc, trắng sáng, kiếm năng lượng | Tiếng ngân trong, đường bay và hội tụ |

### 4.3. VFX

| Nguồn | Vai trò |
| --- | --- |
| Shared/VFX/MeleeSkills | Hiệu ứng kỹ năng thường |
| Shared/VFX/MeleeUltimates | Hiệu ứng tuyệt kỹ |
| ThienVan | Hiệu ứng giáng của Thiên Vẫn Trảm |
| VanAnh | Hiệu ứng bóng ảnh của Vạn Ảnh Tuyệt Sát |
| QiWave | Sóng kiếm khí |
| PixelFX | Sheet và hiệu ứng hoạt ảnh dùng lại |
| Hiệu ứng tạo bằng code | Đường kiếm, vòng tác động, dấu ấn và hạt hỗ trợ |

Tài liệu Rev 2 yêu cầu neo vào tay, mũi kiếm, chân hoặc vị trí mục tiêu theo từng frame. Vòng trên mặt đất cần phối cảnh nhìn từ trên xuống. Tâm và kích thước VFX phải phản ánh hình học dùng khi tính trúng.

## 5. Toàn bộ đánh thường và 24 vị trí kỹ năng

Ma trận có 3 bị động P dùng chung, 6 kỹ năng mỗi nhánh Sát thủ/Đao sĩ/Kiếm khí và 3 lõi R dùng chung. Mã nguồn còn giữ một số tên nguồn cũ để bảo toàn ánh xạ. Tên hiển thị dưới đây theo Rev 2.

### 5.1. Đánh thường

| ID audio | Form | Hành động, hình ảnh | Âm thanh cần nghe |
| --- | --- | --- | --- |
| 049 | Kiếm sĩ | Hai nhát bạc liên tiếp, vệt mỏng bám lưỡi | Vung kiếm hai nhịp, trúng kim loại ngắn; hụt chỉ giữ tiếng vung |
| 050 | Sát thủ | Chém nhanh, chéo rồi đâm; nhát cuối tập trung ở mũi | Vút sắc, nhịp đâm khác nhịp chém, hit gọn |
| 051 | Đao sĩ | Chém ngang nặng rồi bổ; cùng silhouette cung đao | Gió có thân trầm, lực đao, đất/va chạm đúng nhịp |
| 052 | Kiếm khí | Hai nhát thuận/nghịch, mỗi nhát phóng một sóng bán nguyệt ngắn | Tiếng kiếm ngân, phóng sóng, hit riêng cho từng sóng |

Theo đặc tả, sóng Basic Kiếm khí bay khoảng 2,15 đơn vị và mỗi sóng chỉ trúng một lần trên mỗi bia. Đếm tích bị động theo quy tắc của sóng, không theo số particle.

### 5.2. Bị động dùng chung

| ID | Kỹ năng | Cơ chế và hình ảnh | Mốc âm thanh |
| --- | --- | --- | --- |
| 053 | Phong Ảnh Trảm | Sau 5 đòn Basic hợp lệ trúng, phóng sóng kiếm xuyên bia | Tích đủ → phóng → đường bay → hit từng bia |
| 054 | Hoành Nguyệt Trảm | Sau 4 đòn Basic hợp lệ, vòng kiếm khí mở quanh nhân vật | Vung ngang → vòng mở → chạm mục tiêu |
| 055 | Phản Kiếm Quyết | Phòng thủ và phản kích khi điều kiện bị đánh được thỏa | Đỡ kim loại → phản kiếm → hit thật |

P1 có sóng di chuyển cùng hitbox, không gây sát thương toàn hành lang ngay khi phát. P2 cần đọc rõ vòng quét 360°. P3 cần phân biệt tiếng đỡ với tiếng phản kích và không phát phản kích nếu chưa xảy ra.

### 5.3. Sát thủ

| ID | Kỹ năng | Diễn biến và VFX | Âm thanh theo pha |
| --- | --- | --- | --- |
| 056 | Ám Bộ Trảm | Lướt qua mục tiêu, đổi hướng và chém trong chuỗi | Bật lướt → cắt nhanh → đổi hướng → nhát kết |
| 057 | Huyết Ấn | Dấu bám trên từng quái, tích rồi kích nổ theo điều kiện | Gắn dấu → tích dấu → nổ; gộp các dấu nổ gần nhau |
| 058 | Dạ Vũ Liên Trảm | Chuỗi lướt và chém nhanh với dư ảnh | Nhịp lướt → các nhát cắt → nhát cuối mạnh hơn |
| 059 | Tàng Ảnh | Ẩn thân, đổi vị trí, tái xuất để phục kích | Hút ngắn → chuyển vị trí → tái xuất |
| 060 | Đoạt Mệnh | Đâm đơn mục tiêu, có điều kiện liên quan HP | Rút dao → xuyên → hit tập trung; thêm kết liễu khi đủ điều kiện |
| 061 | Song Ảnh Truy Sát | Hai phân thân đánh hai bên, bản thể đâm giữa | Hai tiếng lướt bên và tiếng xuyên trung tâm; hit theo mục tiêu |

Không làm mọi tiếng dao giống nhau. Với nhiều phân thân, giữ nhịp rõ và giảm chồng âm để nhát cuối còn điểm nhấn.

### 5.4. Đao sĩ

| ID | Kỹ năng | Diễn biến và VFX | Âm thanh theo pha |
| --- | --- | --- | --- |
| 062 | Chấn Địa Trảm | Lấy đà bổ đao xuống đất, sóng chấn và nứt đất | Gió nặng → giáng → đá vỡ → dư chấn → hit |
| 063 | Hoành Thiên Đao | Quét ngang với sóng đao hình quạt | Vung đao → gió quét rộng → va chạm |
| 064 | Cuồng Phong Đao | Xoay đao tạo các đợt quét quanh thân | Gió xoay → nhịp quét/va chạm → dừng |
| 065 | Bá Vương Đao Vực | Cắm đao, hút quái thường, rút đao và quét cuối | Cắm đất → âm trầm vùng hút → rút đao → quét |
| 066 | Đoạn Sơn Trảm | Chém nặng theo đường dài, vết nứt dọc | Lấy đà → chém → nứt đất lan → hit |
| 067 | Bất Diệt Chiến Ý | Cường hóa chiến đấu, Basic tạo thêm sóng trong trạng thái | Kích hoạt → lớp năng lượng ở Basic → kết thúc |

Bá Vương Đao Vực kế thừa vị trí nguồn cũ của Bất Động Chiến Thế. Vùng hút và vùng quét có chức năng riêng. Bất Diệt Chiến Ý giữ thiết kế trạng thái; mốc 5 giây trong đặc tả là thông số thử.

### 5.5. Kiếm khí

| ID | Kỹ năng | Diễn biến và VFX | Âm thanh theo pha |
| --- | --- | --- | --- |
| 068 | Nguyệt Nha Trảm | Một sóng bán nguyệt lớn xuyên nhiều bia, đẩy quái thường | Ngân → phóng → bay → xung lực tại hit |
| 069 | Lưỡng Nghi Kiếm | Hai đường kiếm đối xứng hội tụ thành chữ X | Hai đường phóng → hội tụ → nổ tâm; hit đường và tâm riêng |
| 070 | Kiếm Vũ Thiên Hà | Triệu hồi kiếm rơi theo ba đợt, phủ vùng ngắm | Tụ kiếm → từng đợt rơi → va đất; đợt cuối nổi bật |
| 071 | Thiên Kiếm Xuyên Tâm | Khóa một mục tiêu, đại kiếm xuất hiện và đâm xuống | Khóa → tụ kiếm → lao → xuyên mục tiêu |
| 072 | Phi Kiếm Truy Hồn | Phi kiếm đổi hướng qua tối đa 5 mục tiêu khác nhau | Phóng → bay → đổi hướng và hit từng mục tiêu → tan |
| 073 | Hồi Nguyệt Kiếm | Sóng lớn bay đi rồi trở về nhân vật đang di chuyển | Phóng → bay → đổi chiều → trở về; hit riêng từng lượt |

Rev 2 chuyển Kiếm Vũ Thiên Hà lên E3 và dùng nguồn cũ của Kiếm Giới. Đặc tả thử 12–18 kiếm trong ba đợt; catalog có cấu hình 15 kiếm. Thiên Kiếm Xuyên Tâm là đòn đơn mục tiêu, không tự biến phần nổ trang trí thành AOE. Phi Kiếm tối đa bốn lần nảy sau mục tiêu đầu. Hồi Nguyệt có danh sách trúng riêng cho lượt đi và lượt về.

### 5.6. Ba tuyệt kỹ HEXCORE

| ID | Kỹ năng | Cơ chế / hình ảnh | Âm thanh theo pha |
| --- | --- | --- | --- |
| 074 | Thiên Vẫn Trảm | Bật lên, lao xuống, giáng vùng lớn, nứt đất và lan dư chấn | Lấy đà → bật → gió lao → cú giáng → đá vỡ → dư chấn |
| 075 | Tam Thiên Kiếm Quyết | Ba nhát kiếm tăng dần, sóng kiếm mạnh hơn ở nhát cuối | Nhát 1 sắc gọn → nhát 2 rộng → nhát 3 dày, ngân và tắt dần |
| 076 | Vạn Ảnh Tuyệt Sát | Biến mất, nhóm bóng ảnh tấn công, đòn kết thúc | Hút/biến mất → nhịp bóng ảnh → chuỗi chém → kết liễu |

Thiên Vẫn Trảm có một cú giáng gây tác động chính; vòng lan trang trí không mặc nhiên là hit mới. Tam Thiên cần phân biệt ba nhát. Vạn Ảnh cần giữ nhịp giữa các nhóm bóng và dành khoảng trống cho đòn cuối. Thông số phạm vi, số frame và thời điểm trong preview cần đối chiếu với code hiện hành trước khi dùng để cân bằng gameplay.

## 6. Âm thanh Cận chiến trong runtime

### 6.1. Các pha và đường dẫn

[GameplayAudio.cs](../../Assets/Scripts/Core/GameplayAudio.cs) định nghĩa các pha `Windup`, `Launch`, `Travel`, `Hit`, `End`. Tên clip có dạng `071_Travel`. Bộ nạp đọc các thư mục sau.

- [GameplayAudio](../../Assets/Resources/GameplayAudio/) chứa cue cơ sở.
- [GameplayAudioRevision](../../Assets/Resources/GameplayAudioRevision/) có thể thay clip cùng tên nếu tồn tại.
- [Shared/Audio](../../Assets/Prefabs/Player/Melee/Shared/Audio/) chứa các cue dùng lại của hệ Cận chiến.

Các tên pha là quy ước của bộ nạp. Một kỹ năng không nhất thiết có đủ cả năm file.

### 6.2. Phát và giới hạn

- `GameplayAudio` chỉ phục vụ emitter trong cùng scene với instance đang hoạt động.
- SFX dùng nguồn 2D chung, âm lượng nguồn đặt ở mức 0,68.
- Cùng ID và pha được chặn phát lặp trong khoảng 0,06 giây.
- Loop gắn với đối tượng hiệu ứng, có cơ chế tạm dừng khi `Time.timeScale` bằng 0.
- Trong đường đánh Cận chiến, tiếng hit gắn với xử lý mục tiêu thực; kiểm tra thêm khi đánh nhiều bia hoặc khi mục tiêu chết.
- Clip cũ ở Shared có nhóm Foot, Dash, Swing, HeavySwing, Impact, Parry, Charge, Wave, Vanish, Return, Slam, Burst và Finisher. Đây là cue nền ngắn, có thể được dùng khi đường preview tương ứng cần chúng.
- Bản phối trong Studio, bản duyệt và file runtime có thể khác nhau. Đối chiếu tên file và pha trước khi kết luận bản nào đang phát.

Tại thời điểm kiểm tra, thư mục revision có `71_Travel.wav`, `105_Launch.wav` và `105_End.wav`. Một số quyết định duyệt trong kế hoạch chưa có override runtime tương ứng.

### 6.3. Nguyên tắc phối âm

Âm vung theo vũ khí, âm hit theo va chạm, âm đất theo điểm đáp. Chiêu duy trì cần mở, loop và tắt phù hợp. Giữ âm lượng thấp cho tiếng lặp, ưu tiên telegraph nguy hiểm và tuyệt kỹ, hạn chế âm trúng dồn dập khi nhiều mục tiêu đứng chồng.

## 7. Danh mục âm thanh toàn game

Kế hoạch có 146 ID trong 10 nhóm. Bảng chi tiết ở phụ lục lấy từ kế hoạch âm thanh, gồm đặc điểm và thời điểm đề xuất. Đây là thông tin thiết kế; trạng thái tích hợp và duyệt cần đối chiếu trong Studio và tài nguyên runtime.

| Nhóm | ID | Nội dung |
| --- | --- | --- |
| Nhân vật | 001–007, 142 | Bước chân, lướt, tiếp đất, đau, máu thấp, hồi máu, tử trận, chuyển động |
| Sự kiện trong trận | 008–014 | Bắt đầu/qua đợt, chuyển map, thắng/thua, pause/resume, cảnh báo |
| EXP và tiến trình | 015–019 | EXP, vật phẩm, tăng cấp, chọn nâng cấp, tiến hóa |
| Súng | 020–048 | Bắn cơ bản, đạn đặc biệt, nhánh Shotgun/SMG/Rocket và lõi |
| Cận chiến | 049–076 | Bốn Basic, ba P, 18 E/F theo nhánh, ba R |
| Pháp sư | 077–107 | Phép cơ bản, Hỏa/Băng/Quang/Ám và ba tuyệt kỹ |
| Quái vật và Boss | 108–125 | Sinh quái, đuổi, đánh, đau/chết, cung thủ, tinh anh và boss |
| Menu và giao diện | 126–133, 146 | Focus, click, bắt đầu, tiếp tục, chọn màn, hướng dẫn, cài đặt, thoát, quay lại |
| Môi trường | 134–137, 145 | Forest, Moon, Inferno, Tundra và khôi phục ambience |
| Nhạc nền | 138–141 | Menu Concept B, chiến đấu, boss, kết thúc |
| Bổ sung | 143–144 | Hồi chiêu và yêu cầu không hợp lệ; vòng đời Lốc lửa, trụ và đạn hết tầm |

### 7.1. Lưu ý Súng

Phân biệt tiếng nòng, đạn bay, xuyên/nảy, nổ và chạm. Shotgun cần một thân tiếng nổ cho cụm đạn; SMG phát theo viên thực. Rocket có tiếng phóng và nổ riêng. Với thêm viên, đạn hẹp và đẩy lùi, ưu tiên tiếng bắn bình thường có lực hơn; chỉ thêm lớp khi thay đổi thực sự cần nghe.

### 7.2. Lưu ý Pháp sư

Hỏa có nhiệt, cháy và bùng nổ; Băng có tinh thể, đóng băng và vỡ; Quang có âm ngân sáng; Ám có âm hút và dấu nguyền. Ngưng Đọng Thời Gian cần khóa/duy trì/giải phóng, Thiên Tinh Giáng Lâm có các đợt đáp, Thiên Cầu Ma Lực có tụ cầu và phóng theo mục tiêu.

### 7.3. Quái, UI, môi trường và nhạc

- Âm cảnh báo đòn nguy hiểm phải đi trước pha tấn công; hit và chết chỉ phát khi sự kiện thật xảy ra.
- UI cần âm ngắn, dễ phân biệt hover, xác nhận, hủy và khóa.
- Forest thiên về gió/lá; Moon có nền thưa, rộng; Inferno có lửa/dung nham; Tundra có gió lạnh.
- Nhạc menu, chiến đấu, boss và kết thúc cần chuyển mượt. Tài liệu runtime ghi nhận nhạc bản đồ từ `Resources/BiomeMusic`; không phải mọi ID môi trường đều là một ambience độc lập đã tích hợp.
- ID 142 là đề xuất chuyển động. Tài liệu runtime ghi di chuyển thường trong Gameplay không phát bước chân.

## 8. FruitSlice

### 8.1. Scene và cơ chế

- [FruitSlice.unity](../../Assets/Scenes/FruitSlice.unity)
- [FruitSlice.cs](../../Assets/Scripts/Minigame/FruitSlice.cs)
- [Tài nguyên Audio](../../Assets/Resources/Minigame/FruitSlice/Audio/)
- [Tài nguyên Sprites](../../Assets/Resources/Minigame/FruitSlice/Sprites/)
- [Nguồn tài nguyên](../minigames/FruitSlice/ASSET_SOURCES.md)

Người chơi kéo chuột để cắt trái. Mục tiêu mặc định 480 điểm trong 20 giây, có đếm ngược và combo. Đường kéo được kiểm tra theo các đoạn quét và mặt nạ alpha 48×48. Chạm bom làm thua ngay. Trái rơi không cắt không tự tạo tiếng hit.

| Trái | Điểm |
| --- | ---: |
| Táo | 10 |
| Cam | 12 |
| Chuối | 14 |
| Dưa hấu | 16 |
| Dứa | 18 |
| Dâu | 20 |

Combo xét khoảng thời gian và khoảng cách giữa các lần cắt; thưởng tăng theo số trái trong chuỗi và có giới hạn. Các đợt sau thay đổi quỹ đạo và số trái được tung.

Trong luồng boss, minigame dùng chìa và vàng theo lượt. Thắng trừ một phần HP boss; thua hoặc bỏ lượt áp phạt giảm tốc theo quy tắc của hệ điều phối. Xem [BalancingBossMinigames.cs](../../Assets/Scripts/Core/BalancingBossMinigames.cs).

### 8.2. Toàn bộ clip

| File | Điều kiện phát |
| --- | --- |
| [orchard-loop.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/orchard-loop.ogg) | Nhạc nền lặp |
| [count.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/count.ogg) | Đếm ngược và bắt đầu |
| [tick.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/tick.ogg) | Cảnh báo các giây cuối |
| [swish-1.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/swish-1.wav) | Vệt kéo |
| [swish-2.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/swish-2.wav) | Vệt kéo hoặc tung trái |
| [swish-3.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/swish-3.wav) | Biến thể vệt kéo |
| [swish-4.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/swish-4.wav) | Biến thể lúc tung trái |
| [slice-1.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/slice-1.wav) | Cắt trúng |
| [slice-2.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/slice-2.wav) | Cắt trúng |
| [slice-3.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/slice-3.wav) | Cắt trúng |
| [slice-4.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/slice-4.wav) | Cắt trúng |
| [combo.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/combo.ogg) | Combo đủ điều kiện |
| [fuse.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/fuse.wav) | Bom hiện diện |
| [explosion.wav](../../Assets/Resources/Minigame/FruitSlice/Audio/explosion.wav) | Chạm bom |
| [win.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/win.ogg) | Thắng |
| [lose.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/lose.ogg) | Thua |
| [coins.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/coins.ogg) | Giao dịch theo đường xử lý lượt chơi |
| [click.ogg](../../Assets/Resources/Minigame/FruitSlice/Audio/click.ogg) | Tương tác nút |

### 8.3. Cách phát và giấy phép

FruitSlice dùng tám nguồn SFX luân phiên, một nguồn nhạc và một nguồn loop bom. Tiếng vung được giới hạn nhịp, tiếng cắt chọn biến thể với pitch thay đổi nhẹ. Tiếng cắt chỉ phát khi đường kéo chạm phần hợp lệ của trái. Bom nổ trước tiếng thua. Có nút bật/tắt âm thanh.

Tài liệu nguồn ghi tiếng cắt dùng bản thu CC0 của Vrymaa. Nền gỗ do người dùng cung cấp còn thiếu thông tin tác giả và giấy phép. Trong Editor, ba file nghe thử cục bộ có thể được ưu tiên nếu tồn tại trong `demos/fruit-slice/Audio/TiengDong/`. Bản build dùng file trong Resources.

## 9. Mở và kiểm tra trong Unity

1. Mở project bằng phiên bản ghi trong [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt).
2. Mở `Assets/Scenes/HexcoreSkillPreview.unity`, chọn form và kỹ năng, thử các hướng và quan sát hit/hụt.
3. Mở `Assets/Scenes/AudioPreviewScene.unity`, nhấn Play và chọn nhóm Cận chiến.
4. Chọn cue, nghe bản phối, từng lớp, bản hụt và cue cũ nếu có. Thử 1× và 0,5×, tắt Animation/VFX/Dummy để tách vấn đề.
5. Đánh dấu Đạt/Cần chỉnh và lưu nhận xét theo giao diện Studio.
6. Mở `BalancingTest` để kiểm tra thời điểm phát trong trận thật. Thử một mục tiêu, nhiều mục tiêu và boss.
7. Mở `FruitSlice` để nghe nhạc, đếm ngược, cắt, combo, bom, thắng và thua.

Trong Audio Preview, tốc độ phát ảnh hưởng đồng hồ âm thanh và sân minh họa. Kiểm tra lại ở 1× để đánh giá cảm giác chơi thật.

## 10. Checklist đánh giá

| Hạng mục | Cần kiểm tra |
| --- | --- |
| Hoạt ảnh | Hướng, tư thế, điểm neo, bước chân và thu thế |
| VFX | Đúng hướng, phạm vi, phối cảnh và thời gian |
| Trúng/hụt | Hit chỉ khi có va chạm; cú chạm đất vẫn có thể phát khi hụt |
| Nhịp | Từng nhát, đợt nổ và pha kết thúc rõ ràng |
| Âm sắc | Phân biệt dao, đao, kiếm khí và ba tuyệt kỹ |
| Phối âm | Không rè, không quá lớn, không chồng âm khi nhiều quái |
| Loop | Không đứt, dừng và tiếp tục đúng trạng thái |
| FruitSlice | Cắt trúng, kéo hụt, bom, combo và kết quả đúng thời điểm |
| Tiến trình | Không phát hai lần ở UI và gameplay cho cùng một sự kiện |

## 11. Giới hạn và tài liệu bổ trợ

Phân tích này dựa trên mã, tài nguyên và tài liệu hiện có. Chưa chạy một phiên Play Mode mới hoặc nghe toàn bộ clip trong lượt lập tài liệu. Báo cáo compile và kiểm thử trước đây có giá trị trong phạm vi ghi ở từng báo cáo. Chất lượng âm thanh, timing và hình ảnh cuối cùng cần được xác nhận bằng nghe thực tế.

- [Kế hoạch âm thanh](../audio/HEXCORE_AUDIO_SYSTEM_PLAN.md)
- [Mốc phối âm](../audio/HEXCORE_AUDIO_SPOTTING.md)
- [Kế hoạch chỉnh âm](../audio/BROTATO_AUDIO_REVISION_PLAN.md)
- [Báo cáo chất lượng](../audio/HEXCORE_AUDIO_QUALITY_REPORT.md)
- [Kiểm kê audio](../audio/demo/INVENTORY.md)
- [Giấy phép audio](../audio/demo/LICENSES.md)
- [Hướng dẫn Audio Preview](../audio/HEXCORE_UNITY_AUDIO_PREVIEW.md)
- [QA hoạt ảnh](HEXCORE_ANIMATION_QA.md)
- [Báo cáo VFX](HEXCORE_VISUAL_POLISH_REPORT.md)


## Phụ lục A – 146 ID theo kế hoạch âm thanh

Trích từ [HEXCORE_AUDIO_SYSTEM_PLAN.md](../audio/HEXCORE_AUDIO_SYSTEM_PLAN.md). Các mốc và thời lượng là đề xuất của kế hoạch. M, F, L, D và các ký hiệu ưu tiên được giữ theo chú giải tài liệu gốc.


Mỗi ID có liên kết tới bản phối nghe thử và các file gameplay hiện có. Số trong cột bản phối là biến thể. File gameplay có nhãn “sửa” nằm trong thư mục revision và được ưu tiên khi trùng tên. Dấu — nghĩa là không tìm thấy file tương ứng trong hai thư mục gameplay.

### Nhân vật

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 001 | Bước chân đi và chạy | Đế giày kèm lớp bề mặt từng map, tăng nhịp theo quãng đường | Chạm chân khi đang dịch chuyển thực tế | 0,08–0,16 | 6 mỗi bề mặt | P0 | [1](../../demos/brotato-audio/audio/001-1.wav) · [2](../../demos/brotato-audio/audio/001-2.wav) · [3](../../demos/brotato-audio/audio/001-3.wav) · [4](../../demos/brotato-audio/audio/001-4.wav) | — |
| 002 | Lướt và dừng lướt | Hơi kéo hướng và một tiếng ghì đế ngắn | Bắt đầu đổi vị trí và khi khóa điểm dừng từng chiêu | 0,12–0,26 | 4 | P1 | [1](../../demos/brotato-audio/audio/002-1.wav) · [2](../../demos/brotato-audio/audio/002-2.wav) | — |
| 003 | Bật nhảy và tiếp đất | Búng đế khi cất và chạm nặng theo khối lượng | Chỉ ở skill có bật/đáp như Thiên Vẫn Trảm, cue nhảy tự do chờ cơ chế | 0,10 + 0,26 | 3 mỗi lớp | P1 | [1](../../demos/brotato-audio/audio/003-1.wav) · [2](../../demos/brotato-audio/audio/003-2.wav) | — |
| 004 | Bị thương | Tiếng chạm mềm có lực, hơi đau phi ngôn ngữ nhẹ | Máu thực giảm, gộp hit gần nhau 100 ms | 0,18–0,30 | 5 | P0 | [1](../../demos/brotato-audio/audio/004-1.wav) · [2](../../demos/brotato-audio/audio/004-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/4_Launch.wav) |
| 005 | Máu thấp | Hai nhịp trầm ngắn, nhường chỗ cảnh báo | Đề xuất một lần khi qua ngưỡng HUD đã duyệt, tắt khi hồi | 0,38–0,60 | 2 | P1 | [1](../../demos/brotato-audio/audio/005-1.wav) | — |
| 006 | Hồi máu thực | Hơi ấm đi lên và một hạt sáng | Máu tăng thành công, gộp hồi theo nhịp | 0,24–0,46 | 4 | P1 | [1](../../demos/brotato-audio/audio/006-1.wav) | — |
| 007 | Tử trận | Tiếng rơi trầm, cắt nhịp chiến đấu vào stinger | HP lần đầu về 0 | 0,4–0,8 | 2 | P0 | [1](../../demos/brotato-audio/audio/007-1.wav) · [2](../../demos/brotato-audio/audio/007-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/7_Hit.wav) |
| 142 | Đứng yên, bắt đầu và ngừng di chuyển | Idle im, trọng lượng đi vào bước đầu, bụi/đế nhỏ khi dừng gấp | Chỉ đóng mở bộ đếm bước theo vận tốc thực, không lặp cue khi giữ phím sát vách | 0,08–0,15 | 4 | P1 | [1](../../demos/brotato-audio/audio/142-1.wav) · [2](../../demos/brotato-audio/audio/142-2.wav) | — |


### Sự kiện trong trận

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 008 | Bắt đầu đợt | Trống tay và chuông gõ đôi | WaveManager chuyển active và cho sinh quái | 0,45–0,70 | 2 | P0 | [1](../../demos/brotato-audio/audio/008-1.wav) | — |
| 009 | Hoàn thành đợt và chờ chuyển | Ba hạt nhạc gọn, cue đếm đợt sau tùy HUD | Khi đợt hoàn tất, không tái phát theo bộ đếm | 0,55–0,85 | 2 | P0 | [1](../../demos/brotato-audio/audio/009-1.wav) | — |
| 010 | Chuyển bản đồ | Luồng dịch chuyển và dấu nhạc riêng từng biome | Teleport Player, bật ambience mới khi vùng đổi | 0,65–1,10 | 4 | P0 | [1](../../demos/brotato-audio/audio/010-1.wav) · [2](../../demos/brotato-audio/audio/010-2.wav) · [3](../../demos/brotato-audio/audio/010-3.wav) · [4](../../demos/brotato-audio/audio/010-4.wav) | — |
| 011 | Chiến thắng và Chơi lại | Stinger đồng sáng rồi nút reset gõ gọn | Một lần khi Victory, xác nhận lúc nhấn Chơi lại | 1,5–3,0 | 2 | P0 | [1](../../demos/brotato-audio/audio/011-1.wav) | — |
| 012 | Thất bại và Chơi lại | Hợp âm hạ có nhịp, mềm hơn vật rơi | Một lần khi Defeat, tách cue retry | 1,3–2,5 | 2 | P0 | [1](../../demos/brotato-audio/audio/012-1.wav) | — |
| 013 | Tạm dừng và tiếp tục | Hai cue đối xứng với snapshot tắt/mở dần | Ngay khi trạng thái gameplay được xác nhận, Guide chỉ phát cue UI | 0,15–0,28 | 2 mỗi loại | P1 | [1](../../demos/brotato-audio/audio/013-1.wav) | — |
| 014 | Cảnh báo nguy hiểm và báo Boss | Trống nén và hai âm định hướng, ưu tiên cao | Bắt đầu telegraph được xác nhận ở Boss test hoặc cơ chế tương lai | 0,25–0,60 | 3 | P0 | [1](../../demos/brotato-audio/audio/014-1.wav) | — |
| 143 | Hồi chiêu sẵn sàng và yêu cầu kỹ năng không hợp lệ | Chime thấp chọn lọc, chú ý phản hồi nhẹ cho phím bị từ chối | Thông báo readiness ưu tiên ultimate. SFX từ chối chỉ nếu HUD đã quyết định báo, giới hạn 1 lần/giây | 0,08–0,20 | 3 mỗi loại | P2 | [1](../../demos/brotato-audio/audio/143-1.wav) · [2](../../demos/brotato-audio/audio/143-2.wav) | — |


### EXP và tiến trình

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 015 | Nhận EXP từ quái bị hạ | Hạt thủy tinh thấp, gộp đợt chết cùng lúc | MageExperience nhận EXP thật, bỏ qua bia tập | 0,08–0,16 | 5 | P1 | [1](../../demos/brotato-audio/audio/015-1.wav) | [Launch](../../Assets/Resources/GameplayAudio/15_Launch.wav) |
| 016 | Nhặt EXP rơi và vật phẩm | EXP hạt nhỏ về người, vật phẩm chạm nặng hơn theo loại | Chờ xác nhận pickup thật, chỉ báo sau khi nhận thành công | 0,12–0,30 | 4 mỗi nhóm | P2 | [1](../../demos/brotato-audio/audio/016-1.wav) | — |
| 017 | Tăng cấp và mở bảng nâng cấp | Hợp âm búng ngắn có điểm rơi rồi nhạc nền hạ | LevelReached hoặc thao tác lên cấp thử xác nhận, gộp khi nhảy nhiều cấp | 0,65–1,00 | 2 | P1 | [1](../../demos/brotato-audio/audio/017-1.wav) | [Launch](../../Assets/Resources/GameplayAudio/17_Launch.wav) |
| 018 | Chọn nâng cấp, Sinh lực, Nhanh nhẹn, Tập trung | Tiếng xác nhận chung và lớp mềm riêng cho máu, tốc, tốc đánh | Thẻ áp dụng thành công. Nếu hồi HP cùng lúc chỉ giữ accent phù hợp | 0,14–0,28 | 3 + 3 lớp | P1 | [1](../../demos/brotato-audio/audio/018-1.wav) | [Launch](../../Assets/Resources/GameplayAudio/18_Launch.wav) |
| 019 | Tiến hóa, mở lõi và thức tỉnh HEXCORE | Ba cấp cao trào, cho từng hệ chọn lớp riêng | Chọn nhánh, kích hoạt lõi hoặc chiêu cuối thành công. Không lặp ở UI và combat | 0,70–1,50 | 3 motif + 3 lớp | P1 | [1](../../demos/brotato-audio/audio/019-1.wav) · [2](../../demos/brotato-audio/audio/019-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/19_Launch.wav) |


### Hệ Súng

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 020 | Phát bắn cơ bản và đạn trúng | Snap rõ, thân trầm ngắn, đầu đạn và hit riêng | WeaponAim hoặc loạt hợp lệ trong lab, hit sau va chạm thật | 0,08–0,18 | 6 phát + 4 hit | P0 | [1](../../demos/brotato-audio/audio/020-1.wav) · [2](../../demos/brotato-audio/audio/020-2.wav) · [3](../../demos/brotato-audio/audio/020-3.wav) · [4](../../demos/brotato-audio/audio/020-4.wav) · [5](../../demos/brotato-audio/audio/020-5.wav) · [6](../../demos/brotato-audio/audio/020-6.wav) | [Hit](../../Assets/Resources/GameplayAudio/20_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/20_Launch.wav) |
| 021 | Loạt bắn Shotgun | Một cú nổ dày, khóa cơ khí và chụm impact | Một cue khi mở cụm pellet, gộp hit cùng mục tiêu | 0,20–0,35 | 6 | P1 | [1](../../demos/brotato-audio/audio/021-1.wav) · [2](../../demos/brotato-audio/audio/021-2.wav) · [3](../../demos/brotato-audio/audio/021-3.wav) · [4](../../demos/brotato-audio/audio/021-4.wav) · [5](../../demos/brotato-audio/audio/021-5.wav) · [6](../../demos/brotato-audio/audio/021-6.wav) | [Hit](../../Assets/Resources/GameplayAudio/21_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/21_Launch.wav) |
| 022 | Loạt bắn SMG | Mỗi viên nhẹ, thay đổi accent đầu và cuối | Tạo đạn thật theo lịch loạt, không bắn sau khi hủy | 0,06–0,15 mỗi viên | 8 | P1 | [1](../../demos/brotato-audio/audio/022-1.wav) · [2](../../demos/brotato-audio/audio/022-2.wav) · [3](../../demos/brotato-audio/audio/022-3.wav) · [4](../../demos/brotato-audio/audio/022-4.wav) · [5](../../demos/brotato-audio/audio/022-5.wav) · [6](../../demos/brotato-audio/audio/022-6.wav) | [Hit](../../Assets/Resources/GameplayAudio/22_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/22_Launch.wav) |
| 023 | Phóng Rocket và vụ nổ | Piston rồi lực đẩy, nổ giòn có đất bắn | Phóng, kéo loop theo tên lửa nếu còn sống, khi nổ một lần | 0,22 + 0,40–0,65 | 4 mỗi lớp | P1 | [1](../../demos/brotato-audio/audio/023-1.wav) | [Hit](../../Assets/Resources/GameplayAudio/23_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/23_Launch.wav) |
| 024 | Đạn nảy | Tia ngân đổi độ cao theo lần đổi hướng | Từng bounce thật, giảm lực ở các lần sau | 0,08–0,13 | 4 | P1 | [1](../../demos/brotato-audio/audio/024-1.wav) | [Travel](../../Assets/Resources/GameplayAudio/24_Travel.wav) |
| 025 | Xuyên thấu | Tiếng khía kéo qua nhiều bia | Mỗi xuyên gây sát thương, gộp trùng trong cửa sổ 50 ms | 0,07–0,14 | 4 | P1 | [1](../../demos/brotato-audio/audio/025-1.wav) | [Hit](../../Assets/Resources/GameplayAudio/25_Hit.wav) |
| 026 | Đạn bung toả | Pop tách đầu đạn như hạt tỏa | Khi sinh đạn con thật, hit con giảm âm lượng | 0,12–0,20 | 4 | P1 | [1](../../demos/brotato-audio/audio/026-1.wav) | [Launch](../../Assets/Resources/GameplayAudio/26_Launch.wav) |
| 027 | Thêm viên, Đạn hẹp, Đẩy lùi | Thêm thân loạt, thu bề rộng stereo, nhấn lực hất | Trên cue bắn hoặc lần đẩy lùi thật, cùng một voice ưu tiên | 0,10–0,22 | 3 lớp | P1 | [1](../../demos/brotato-audio/audio/027-1.wav) | — |
| 028 | Đạn băng, Ném lựu đạn, Thêm đạn | Mạt băng lúc áp lạnh, pin lựu đạn rồi pop nổ, thêm nhịp viên | Sau hiệu ứng lạnh, spawn lựu đạn, nổ và từng phát được thêm thật | 0,09–0,45 | 3 mỗi nhóm | P1 | [1](../../demos/brotato-audio/audio/028-1.wav) | [Hit](../../Assets/Resources/GameplayAudio/28_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/28_Launch.wav) |
| 029 | Bùng nổ, Đẩy lùi, Thêm đạn | Nổ rộng và đất văng, lực hất, accent bệ phóng | Lần nổ có bậc, đẩy thật, thêm lần phóng nếu thực xảy ra | 0,10–0,60 | 3 lớp | P1 | [1](../../demos/brotato-audio/audio/029-1.wav) | [Hit](../../Assets/Resources/GameplayAudio/29_Hit.wav) |
| 030 | Lưỡi đạn càn quét | Lưỡi khí có cạnh kim loại lẫn hơi nòng | Phát đủ nhịp sinh sóng, hit nhẹ ở tiếp xúc | 0,26–0,38 | 4 | P1 | [1](../../demos/brotato-audio/audio/030-1.wav) · [2](../../demos/brotato-audio/audio/030-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/30_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/30_Launch.wav) |
| 031 | Áp lực công phá | Van tụ, ba cầu lửa bật liên tiếp, rạn giáp sắc | Tụ một lần, từng launch thật và từng điểm nổ, nhấn rạn giáp khi áp | 0,30 + 3 × 0,28 | 3 mỗi lớp | P1 | [1](../../demos/brotato-audio/audio/031-1.wav) · [2](../../demos/brotato-audio/audio/031-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/31_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/31_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/31_Windup.wav) |
| 032 | Phun lửa | Phụt mồi, lửa xé ổn định rồi tắt van | Bật loop theo vùng nón, 8 tick gameplay không phát 8 vụ nổ | 1,6 loop + 0,16 | 3 | P1 | [1](../../demos/brotato-audio/audio/032-1.wav) · [2](../../demos/brotato-audio/audio/032-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/32_Launch.wav) |
| 033 | Kíp nổ liên hoàn | Kíp gõ rồi cụm tên lửa rít hội tụ và nổ | Kích hoạt theo số loạt trúng cùng bia, impact tại bia | 0,50–0,85 | 3 | P1 | [1](../../demos/brotato-audio/audio/033-1.wav) · [2](../../demos/brotato-audio/audio/033-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/33_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/33_Launch.wav) |
| 034 | Băng đạn cộng hưởng | Khóa hai súng phụ và laser mảnh đối đáp | Khi hai súng ra, từng cặp laser và tắt sau cửa sổ 3 s | 0,15–0,30 lớp | 4 | P1 | [1](../../demos/brotato-audio/audio/034-1.wav) · [2](../../demos/brotato-audio/audio/034-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/34_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/34_Windup.wav) |
| 035 | Hồi máu | Slime bật mềm, hạt tim dịu | Spawn slime, cue hồi chỉ khi HP tăng, đóng khi kết thúc 5 s | 0,14–0,32 | 3 mỗi lớp | P1 | [1](../../demos/brotato-audio/audio/035-1.wav) | [Hit](../../Assets/Resources/GameplayAudio/35_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/35_Launch.wav) |
| 036 | Vết rách không gian | Vỏ không khí rách dọc hướng bay, rền và tàn | Khi vệt lan, loop theo vùng và nhấn hit thưa | 0,35 + loop | 3 | P1 | [1](../../demos/brotato-audio/audio/036-1.wav) · [2](../../demos/brotato-audio/audio/036-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/36_Launch.wav) |
| 037 | Xuyên kích hồi quy | Hạt điện trôi, tia phân nhánh gọn | Spawn quả cầu, từng nhịp xả 0,3 s theo runtime trong 2,4 s | 0,09–0,18 xả | 5 | P1 | [1](../../demos/brotato-audio/audio/037-1.wav) · [2](../../demos/brotato-audio/audio/037-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/37_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/37_Launch.wav) |
| 038 | Thiên thương | Chuông đánh dấu, cột quang từ trên xuống | Dấu vòng đặt một lần, cột khi phát và hit chỉ nếu có trúng | 0,20 + 0,45 | 3 | P1 | [1](../../demos/brotato-audio/audio/038-1.wav) · [2](../../demos/brotato-audio/audio/038-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/38_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/38_Launch.wav) |
| 039 | Giáp phản pháo | Khiên bật vàng, đỡ và trả nòng dứt khoát | Khi tạo khiên, chặn thật, rồi phản pháo thật | 0,15–0,38 mỗi pha | 4 | P1 | [1](../../demos/brotato-audio/audio/039-1.wav) · [2](../../demos/brotato-audio/audio/039-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/39_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/39_Launch.wav) |
| 040 | Lưỡi cưa bám đuổi | Đĩa xoáy có răng, tông vòng quay ổn định | Ra đĩa và ba vòng trong 2,4 s, nhấn khi sát thương thật | 0,23 + loop | 3 | P1 | [1](../../demos/brotato-audio/audio/040-1.wav) · [2](../../demos/brotato-audio/audio/040-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/40_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/40_Launch.wav) |
| 041 | Hoả lực leo thang | Khóa chế độ plasma, tiếng bắn nóng hơn và dấu độc | Đổi đạn trong 5 s, độc chỉ accent lần đầu, xuống chế độ | 0,20 + 0,09 mỗi phát | 4 mỗi lớp | P1 | [1](../../demos/brotato-audio/audio/041-1.wav) · [2](../../demos/brotato-audio/audio/041-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/41_Launch.wav) |
| 042 | Đạn phân rã | Lách giòn tách mảnh kèm âm đếm ngắn | Khi đủ hit kích hoạt, tiếp đó mỗi proc thật đã được gộp | 0,12–0,24 | 4 | P1 | [1](../../demos/brotato-audio/audio/042-1.wav) · [2](../../demos/brotato-audio/audio/042-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/42_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/42_Launch.wav) |
| 043 | Cổng xuyên kích | Hai cổng bật đối xứng, tia nối, đạn ra có chirp | Mở và đóng, loop tia, tái xuất từng viên xuyên hợp lệ có giới hạn | 0,18–0,34 + loop | 4 | P1 | [1](../../demos/brotato-audio/audio/043-1.wav) · [2](../../demos/brotato-audio/audio/043-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/43_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/43_Travel.wav) |
| 044 | Mỏ neo xuyên tâm | Cọc Tesla cắm, dây căng, đứt hoặc nổ hết hạn | Gắn neo, loop căng, hai nhánh kết thúc tách cue, choáng khi hiệu lực | 0,15–0,55 + loop | 4 | P1 | [1](../../demos/brotato-audio/audio/044-1.wav) · [2](../../demos/brotato-audio/audio/044-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/44_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/44_Launch.wav) |
| 045 | Lốc lửa | Theo VFX hiện hành là lốc băng, thân xoáy lạnh và hạt vụn | Khởi lốc, loop bay 7 s, tắt khi hết. Hợp nhất khi có nhiều lốc | 0,26 + loop + 0,32 | 3 | P1 | [1](../../demos/brotato-audio/audio/045-1.wav) · [2](../../demos/brotato-audio/audio/045-2.wav) | [End](../../Assets/Resources/GameplayAudio/45_End.wav) · [Launch](../../Assets/Resources/GameplayAudio/45_Launch.wav) · [Loop](../../Assets/Resources/GameplayAudio/45_Loop.wav) |
| 046 | Mưa thiên thạch | Dấu trời, 5 rít rơi và 5 điểm nổ biến thiên | Telegraph rồi từng quả đáp thật, accent cuối riêng | 0,25–0,65 mỗi lớp | 5 impact | P1 | [1](../../demos/brotato-audio/audio/046-1.wav) · [2](../../demos/brotato-audio/audio/046-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/46_Hit.wav) · [Travel](../../Assets/Resources/GameplayAudio/46_Travel.wav) |
| 047 | Pháo đài cơ động | Chân trụ chốt, hum và xung plasma | Đặt trụ hợp lệ, pulse theo tick trụ, tháo loop khi trụ mất | 0,24–0,45 + loop | 4 | P1 | [1](../../demos/brotato-audio/audio/047-1.wav) · [2](../../demos/brotato-audio/audio/047-2.wav) | [End](../../Assets/Resources/GameplayAudio/47_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/47_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/47_Launch.wav) · [Loop](../../Assets/Resources/GameplayAudio/47_Loop.wav) |
| 048 | Lồng đạn Hexcore | Đỉnh khóa theo vòng, cặp đạn bắn vào tâm | Lồng hình thành, từng cặp ở hai vòng, accent tâm khi có impact | 0,13–0,50 mỗi lớp | 3 | P1 | [1](../../demos/brotato-audio/audio/048-1.wav) · [2](../../demos/brotato-audio/audio/048-2.wav) | [End](../../Assets/Resources/GameplayAudio/48_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/48_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/48_Launch.wav) · [Loop](../../Assets/Resources/GameplayAudio/48_Loop.wav) |
| 144 | Hồi lượt Lốc lửa, giới hạn trụ và đạn hết tầm | Tích lượt nhẹ. Trụ thay thế có tắt nguồn ngắn. Đạn hết tầm im | Một lần khi lượt sẵn sàng theo chính sách HUD, hủy vòng trụ khi thay hoặc hết đời | 0,09–0,26 | 3 | P1 | [1](../../demos/brotato-audio/audio/144-1.wav) · [2](../../demos/brotato-audio/audio/144-2.wav) | — |


### Hệ Cận chiến

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 049 | Đánh thường Kiếm sĩ | Hai nhát thép ngang/ngược, nhát hai gọn có lực | Hai frame vung trong combo và xác nhận từng hit | 0,12–0,25 | 4 mỗi nhát | P1 | [1](../../demos/brotato-audio/audio/049-1.wav) · [2](../../demos/brotato-audio/audio/049-2.wav) · [3](../../demos/brotato-audio/audio/049-3.wav) · [4](../../demos/brotato-audio/audio/049-4.wav) | [Hit](../../Assets/Resources/GameplayAudio/49_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/49_Launch.wav) |
| 050 | Đánh thường Sát thủ | Ba nhát khô, đổi cạnh thép, ít đuôi | Từng nhát thật và hit nếu có | 0,08–0,16 | 4 mỗi nhát | P1 | [1](../../demos/brotato-audio/audio/050-1.wav) · [2](../../demos/brotato-audio/audio/050-2.wav) · [3](../../demos/brotato-audio/audio/050-3.wav) · [4](../../demos/brotato-audio/audio/050-4.wav) | [Hit](../../Assets/Resources/GameplayAudio/50_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/50_Launch.wav) |
| 051 | Đánh thường Đao sĩ | Hai tiếng gió nặng, cán và mép đao riêng | Hai nhịp chém thật, impact theo bậc nặng | 0,16–0,33 | 4 mỗi nhát | P1 | [1](../../demos/brotato-audio/audio/051-1.wav) · [2](../../demos/brotato-audio/audio/051-2.wav) · [3](../../demos/brotato-audio/audio/051-3.wav) · [4](../../demos/brotato-audio/audio/051-4.wav) | [End](../../Assets/Resources/GameplayAudio/51_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/51_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/51_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/51_Windup.wav) |
| 052 | Đánh thường Kiếm khí | Hai sóng ngắn khác cao độ, lưỡi sáng nhẹ | Từng sóng khi sinh, chạm theo từng đường | 0,14–0,23 | 4 mỗi nhát | P1 | [1](../../demos/brotato-audio/audio/052-1.wav) · [2](../../demos/brotato-audio/audio/052-2.wav) · [3](../../demos/brotato-audio/audio/052-3.wav) · [4](../../demos/brotato-audio/audio/052-4.wav) | [Hit](../../Assets/Resources/GameplayAudio/52_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/52_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/52_Travel.wav) |
| 053 | Phong Ảnh Trảm (Kiếm Lướt) | Hơi gió thoát và vệt kiếm bạc bay xuyên | Khi proc đủ 5 hit, phóng rồi trúng theo vệt. Foley đế/lướt chỉ dành cho take Kiếm Lướt cũ | 0,26–0,38 | 4 | P1 | [1](../../demos/brotato-audio/audio/053-1.wav) · [2](../../demos/brotato-audio/audio/053-2.wav) | [End](../../Assets/Resources/GameplayAudio/53_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/53_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/53_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/53_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/53_Windup.wav) |
| 054 | Hoành Nguyệt Trảm | Vòng kiếm quét 360° có quán tính và mép sắc | Khi proc đủ 4 hit, cue vòng và hit gộp quanh tâm | 0,28–0,47 | 4 | P1 | [1](../../demos/brotato-audio/audio/054-1.wav) · [2](../../demos/brotato-audio/audio/054-2.wav) | [End](../../Assets/Resources/GameplayAudio/54_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/54_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/54_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/54_Travel.wav) |
| 055 | Phản Kiếm Quyết | Chạm đỡ sáng và chém phản hướng nguồn | Tại giao dịch nhận đòn hợp lệ, đỡ rồi vung phản thật | 0,22 + 0,18 | 4 | P1 | [1](../../demos/brotato-audio/audio/055-1.wav) · [2](../../demos/brotato-audio/audio/055-2.wav) | [End](../../Assets/Resources/GameplayAudio/55_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/55_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/55_Launch.wav) |
| 056 | Ám Bộ Trảm | Hút bóng, bật ra sau mục tiêu, hai nhát đối hướng | Biến mất, tái xuất, nhát thuận và nghịch theo hai cửa sổ hit | 0,10–0,22 mỗi lớp | 4 | P1 | [1](../../demos/brotato-audio/audio/056-1.wav) · [2](../../demos/brotato-audio/audio/056-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/56_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/56_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/56_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/56_Windup.wav) |
| 057 | Huyết Ấn | Dấu đỏ mỏng, nhịp căng rồi nổ ấn | Đặt tối đa 5 dấu, nổ tại từng bia, lấy cue đại diện nếu dồn | 0,10 + 0,28 | 4 | P1 | [1](../../demos/brotato-audio/audio/057-1.wav) · [2](../../demos/brotato-audio/audio/057-2.wav) | [End](../../Assets/Resources/GameplayAudio/57_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/57_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/57_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/57_Windup.wav) |
| 058 | Dạ Vũ Liên Trảm | Ba lượt lướt chém, mỗi lượt khác sắc tiếng | Từng lần lao, từng nhát và hit riêng nếu trúng | 0,15–0,24 mỗi nhát | 4 | P1 | [1](../../demos/brotato-audio/audio/058-1.wav) · [2](../../demos/brotato-audio/audio/058-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/58_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/58_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/58_Travel.wav) |
| 059 | Tàng Ảnh | Khói nuốt rồi chém phục kích ngắn | Khi ẩn, đổi vị trí, hiện và chém thật | 0,12–0,30 mỗi lớp | 4 | P1 | [1](../../demos/brotato-audio/audio/059-1.wav) · [2](../../demos/brotato-audio/audio/059-2.wav) | [End](../../Assets/Resources/GameplayAudio/59_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/59_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/59_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/59_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/59_Windup.wav) |
| 060 | Đoạt Mệnh | Lao chặt, nhói định âm khi kết liễu | Lao, lấy lực, va chạm, accent điều kiện HP thấp khi thực áp dụng | 0,25–0,46 | 4 | P1 | [1](../../demos/brotato-audio/audio/060-1.wav) · [2](../../demos/brotato-audio/audio/060-2.wav) | [End](../../Assets/Resources/GameplayAudio/60_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/60_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/60_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/60_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/60_Windup.wav) |
| 061 | Song Ảnh Truy Sát | Hai tiếng bóng ở hai cánh và dao găm nhanh ở tâm | Từng làn bóng và khi dao giữa rời tay, hit gộp theo làn | 0,10–0,23 mỗi lớp | 4 | P1 | [1](../../demos/brotato-audio/audio/061-1.wav) · [2](../../demos/brotato-audio/audio/061-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/61_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/61_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/61_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/61_Windup.wav) |
| 062 | Chấn Địa Trảm | Đao nặng dội đất, vòng chấn gãy nhỏ | Tụ, bổ chạm đất và một accent choáng khi có hiệu lực | 0,30 + 0,52 | 4 | P1 | [1](../../demos/brotato-audio/audio/062-1.wav) · [2](../../demos/brotato-audio/audio/062-2.wav) | [End](../../Assets/Resources/GameplayAudio/62_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/62_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/62_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/62_Windup.wav) |
| 063 | Hoành Thiên Đao | Lưỡi quét rộng, dải gió lớn và hit có lực hất | Phóng dải sóng, va theo dải đang bay và đẩy thật | 0,35–0,55 | 4 | P1 | [1](../../demos/brotato-audio/audio/063-1.wav) · [2](../../demos/brotato-audio/audio/063-2.wav) | [End](../../Assets/Resources/GameplayAudio/63_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/63_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/63_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/63_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/63_Windup.wav) |
| 064 | Cuồng Phong Đao | Hai vòng gió nặng khác tông | Từng vòng có cửa sổ trúng, vòng hai nhấn khác vòng một | 0,23–0,40 mỗi vòng | 4 | P1 | [1](../../demos/brotato-audio/audio/064-1.wav) · [2](../../demos/brotato-audio/audio/064-2.wav) | [End](../../Assets/Resources/GameplayAudio/64_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/64_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/64_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/64_Windup.wav) |
| 065 | Bá Vương Đao Vực (thay slot Bất Động Chiến Thế) | Hút đất về tâm rồi một cú quét nặng | Vào thế, hút quái hợp lệ nếu có và một cú quét | 0,28 + 0,46 | 4 | P1 | [1](../../demos/brotato-audio/audio/065-1.wav) · [2](../../demos/brotato-audio/audio/065-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/65_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/65_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/65_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/65_Windup.wav) |
| 066 | Đoạn Sơn Trảm | Dồn lực, bổ dọc, vết nứt lan từng lớp | Tụ theo nhịp lấy đà, đao chạm, lan dọc hành lang | 0,40 + 0,62 | 4 | P1 | [1](../../demos/brotato-audio/audio/066-1.wav) · [2](../../demos/brotato-audio/audio/066-2.wav) | [End](../../Assets/Resources/GameplayAudio/66_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/66_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/66_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/66_Windup.wav) |
| 067 | Bất Diệt Chiến Ý | Một tiếng dựng thế, đòn thường cường hóa có xung trầm | Khi buff bắt đầu, từng xung thật, âm tan khi buff hết | 0,15–0,40 mỗi lớp | 4 | P1 | [1](../../demos/brotato-audio/audio/067-1.wav) · [2](../../demos/brotato-audio/audio/067-2.wav) | [End](../../Assets/Resources/GameplayAudio/67_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/67_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/67_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/67_Travel.wav) |
| 068 | Nguyệt Nha Trảm | Vầng sáng bén kéo dài, va mỏng có accent đẩy | Lúc phóng, đi xuyên và đẩy quái thường khi trúng | 0,30–0,50 | 4 | P1 | [1](../../demos/brotato-audio/audio/068-1.wav) · [2](../../demos/brotato-audio/audio/068-2.wav) | [End](../../Assets/Resources/GameplayAudio/68_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/68_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/68_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/68_Travel.wav) |
| 069 | Lưỡng Nghi Kiếm | Hai cao độ đối đáp rồi hợp nổ ở giao điểm | Từng đường và điểm giao tương ứng vùng nổ thật | 0,22 + 0,30 | 4 | P1 | [1](../../demos/brotato-audio/audio/069-1.wav) · [2](../../demos/brotato-audio/audio/069-2.wav) | [End](../../Assets/Resources/GameplayAudio/69_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/69_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/69_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/69_Travel.wav) |
| 070 | Kiếm Vũ Thiên Hà | Mưa 15 kiếm chia ba đợt, gõ hạt gọn | Dấu ngắm rồi 3 đợt rơi. Accent theo điểm đáp nổi bật trong từng đợt | 0,24 chuẩn bị + 0,32 mỗi đợt | 5 | P1 | [1](../../demos/brotato-audio/audio/070-1.wav) · [2](../../demos/brotato-audio/audio/070-2.wav) | [End](../../Assets/Resources/GameplayAudio/70_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/70_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/70_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/70_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/70_Windup.wav) |
| 071 | Thiên Kiếm Xuyên Tâm (thay slot Kiếm Giới) | Khóa thanh, đại kiếm rơi thẳng và chạm gọn | Khi có khóa hợp lệ, rơi và hit trên một mục tiêu | 0,18 + 0,50 | 3 | P1 | [1](../../demos/brotato-audio/audio/071-1.wav) · [2](../../demos/brotato-audio/audio/071-2.wav) | [End](../../Assets/Resources/GameplayAudio/71_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/71_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/71_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/71_Travel.wav) · [Travel sửa](../../Assets/Resources/GameplayAudioRevision/71_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/71_Windup.wav) |
| 072 | Phi Kiếm Truy Hồn | Phóng và tiếng nảy đổi cao độ theo chuỗi | Lúc phóng, 1 bia đầu và tối đa 4 bia khác thực trúng | 0,23 + 0,09 mỗi bia | 5 | P1 | [1](../../demos/brotato-audio/audio/072-1.wav) · [2](../../demos/brotato-audio/audio/072-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/72_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/72_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/72_Travel.wav) |
| 073 | Hồi Nguyệt Kiếm | Sóng đi sáng, hồi về hút tông và bắt chuôi | Khi đi, quay, hit từng lượt hợp lệ và bắt | 0,15–0,35 mỗi lớp | 4 | P1 | [1](../../demos/brotato-audio/audio/073-1.wav) · [2](../../demos/brotato-audio/audio/073-2.wav) | [End](../../Assets/Resources/GameplayAudio/73_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/73_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/73_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/73_Travel.wav) |
| 074 | Thiên Vẫn Trảm | Bật, luồng lao xuống, một nổ đất chủ lực, hai vòng rung và nứt tỏa | Mốc cất, lao, chạm đất trong bán kính thử 3,4. Hai vòng là đuôi VFX, một lần tính impact | 0,26 + 0,34 + 1,15 | 3 mỗi lớp | P1 | [1](../../demos/brotato-audio/audio/074-1.wav) · [2](../../demos/brotato-audio/audio/074-2.wav) | [End](../../Assets/Resources/GameplayAudio/74_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/74_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/74_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/74_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/74_Windup.wav) |
| 075 | Tam Thiên Kiếm Quyết | Ba lớp kiếm khí sắc, tăng quãng ngân và thân trầm theo nhát | Ba sóng ứng tầm 3,6/4,95/6,3. Hit thật gộp theo sóng, nhát ba có đuôi xé | 0,26 + 0,36 + 0,65 | 3 mỗi nhát | P1 | [1](../../demos/brotato-audio/audio/075-1.wav) · [2](../../demos/brotato-audio/audio/075-2.wav) | [End](../../Assets/Resources/GameplayAudio/75_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/75_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/75_Launch.wav) · [Windup](../../Assets/Resources/GameplayAudio/75_Windup.wav) |
| 076 | Vạn Ảnh Tuyệt Sát | Hút bóng, 2 đợt bóng tản vị trí, xuất hiện và nhát chốt trầm | Hai lượt bốn bóng lệch nhịp. Một tín hiệu hit đại diện mỗi cụm theo mask, nhát kết riêng | 0,18 + 2 cụm + 0,60 | 4 bóng + 3 chốt | P1 | [1](../../demos/brotato-audio/audio/076-1.wav) · [2](../../demos/brotato-audio/audio/076-2.wav) | [End](../../Assets/Resources/GameplayAudio/76_End.wav) · [Hit](../../Assets/Resources/GameplayAudio/76_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/76_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/76_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/76_Windup.wav) |


### Hệ Pháp sư

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 077 | Đạn phép cơ bản | Hạt phép bật tròn, bay nhẹ, va sáng nhỏ | Lúc sinh phi đạn và hit thật | 0,12–0,22 | 6 + 4 hit | P1 | [1](../../demos/brotato-audio/audio/077-1.wav) · [2](../../demos/brotato-audio/audio/077-2.wav) | — |
| 078 | Hồi phục | Tụ ấm và chuông dịu khi máu tăng | Kích hoạt thành công, lớp hồi chỉ ở giao dịch tăng HP | 0,30–0,55 | 4 | P1 | [1](../../demos/brotato-audio/audio/078-1.wav) · [2](../../demos/brotato-audio/audio/078-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/78_Launch.wav) |
| 079 | Sóng xung kích | Thủng khí dạng vòng, hút nhẹ rồi đẩy | Bật xung diện rộng, một impact đại diện nếu trúng | 0,32–0,52 | 4 | P1 | [1](../../demos/brotato-audio/audio/079-1.wav) · [2](../../demos/brotato-audio/audio/079-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/79_Launch.wav) |
| 080 | Vùng trọng lực | Thấu kính mở, nền xoáy chậm, tắt gọn | Hình thành vùng 4 s tại chuột, loop theo vùng và kết thúc | 0,32 + loop + 0,22 | 3 | P1 | [1](../../demos/brotato-audio/audio/080-1.wav) · [2](../../demos/brotato-audio/audio/080-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/80_Launch.wav) |
| 081 | Cầu lửa và thiêu đốt | Bụp mồi, rít qua khí, nổ và cháy nhẹ | Sinh cầu, contact nổ, chỉ lớp cháy khi áp trạng thái | 0,15–0,40 | 5 | P1 | [1](../../demos/brotato-audio/audio/081-1.wav) · [2](../../demos/brotato-audio/audio/081-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/81_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/81_Launch.wav) |
| 082 | Sức nổ, Sức cháy, Tầm nổ | Lớp nổ sâu, cháy sáng, bề rộng vùng | Chỉnh layer sẵn theo bậc ở sự kiện tương ứng | 0,14–0,36 | 3 lớp | P1 | [1](../../demos/brotato-audio/audio/082-1.wav) · [2](../../demos/brotato-audio/audio/082-2.wav) | — |
| 083 | Cháy lâu | Duy trì lớp khí nóng nhỏ | Đổi độ dài loop đang chạy theo hạn cháy đã áp | loop 1–2 | 2 | P1 | [1](../../demos/brotato-audio/audio/083-1.wav) · [2](../../demos/brotato-audio/audio/083-2.wav) | [Travel](../../Assets/Resources/GameplayAudio/83_Travel.wav) |
| 084 | Thêm cầu lửa | Hai bụp phụ nhanh khác cao độ | Loạt thứ ba thực sinh hai cầu phụ | 0,12–0,18 | 4 | P1 | [1](../../demos/brotato-audio/audio/084-1.wav) · [2](../../demos/brotato-audio/audio/084-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/84_Launch.wav) |
| 085 | Tập trung đốt | Nhiệt nứt gọn nhận diện mục tiêu đang cháy | Khi gây thêm sát thương thật, giới hạn theo mục tiêu | 0,10–0,18 | 3 | P1 | [1](../../demos/brotato-audio/audio/085-1.wav) · [2](../../demos/brotato-audio/audio/085-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/85_Hit.wav) |
| 086 | Nổ khi chết | Vụ bụp nóng giòn ngay điểm gục | Quái có trạng thái cháy và chết, một lần | 0,25–0,40 | 4 | P1 | [1](../../demos/brotato-audio/audio/086-1.wav) · [2](../../demos/brotato-audio/audio/086-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/86_Hit.wav) |
| 087 | Hơi thở băng, làm chậm và đóng băng | Luồng hơi thủy tinh, tích dấu nhỏ, khóa tinh thể giòn | Từng luồng, tích dấu có giới hạn, đạt ngưỡng đóng băng mới khóa | 0,12–0,32 | 5 | P1 | [1](../../demos/brotato-audio/audio/087-1.wav) · [2](../../demos/brotato-audio/audio/087-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/87_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/87_Launch.wav) |
| 088 | Làm chậm, Đóng băng, Sát thương lạnh | Hạ độ sáng luồng nền, tinh thể khóa rõ, vỡ mạt khi đủ hiệu lực | Dùng lớp tương ứng trạng thái và lần chạm hợp lệ | 0,10–0,28 | 3 lớp | P1 | [1](../../demos/brotato-audio/audio/088-1.wav) · [2](../../demos/brotato-audio/audio/088-2.wav) | — |
| 089 | Lạnh sâu | Gió tắt dần lạnh hơn khi áp slow mạnh | Khi áp hiệu lực, có thể dùng biến thể lớp slow | 0,10–0,18 | 3 | P1 | [1](../../demos/brotato-audio/audio/089-1.wav) · [2](../../demos/brotato-audio/audio/089-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/89_Hit.wav) |
| 090 | Tụ Hàn | Hai tiếng tích lạnh khác tầm cao | Mỗi tầng hợp lệ tối đa hai, tránh mỗi tick | 0,09–0,14 | 3 | P1 | [1](../../demos/brotato-audio/audio/090-1.wav) · [2](../../demos/brotato-audio/audio/090-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/90_Launch.wav) |
| 091 | Giòn vỡ | Nứt kính lạnh ngắn khi trúng quái đông | Khi thêm damage thành công lên mục tiêu đóng băng | 0,11–0,24 | 4 | P1 | [1](../../demos/brotato-audio/audio/091-1.wav) · [2](../../demos/brotato-audio/audio/091-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/91_Hit.wav) |
| 092 | Lan băng | Lách tinh thể truyền sang bia khác | Sau truyền dấu lạnh thật, gộp lan cùng cụm | 0,13–0,23 | 4 | P1 | [1](../../demos/brotato-audio/audio/092-1.wav) · [2](../../demos/brotato-audio/audio/092-2.wav) | [Travel](../../Assets/Resources/GameplayAudio/92_Travel.wav) |
| 093 | Cột sáng | Chuông đánh dấu, cột dội theo từng nhịp hit | Ở điểm chuột và các nhịp thực gây sát thương | 0,18–0,28 mỗi nhịp | 5 | P1 | [1](../../demos/brotato-audio/audio/093-1.wav) · [2](../../demos/brotato-audio/audio/093-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/93_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/93_Launch.wav) |
| 094 | Thêm nhịp, Tầm cột sáng, Sức nhịp | Thêm nhịp accent nhẹ, bề rộng và thân sáng theo bậc | Từng nhịp bổ sung và biến thể động trên cue gốc | 0,12–0,30 | 3 lớp | P1 | [1](../../demos/brotato-audio/audio/094-1.wav) · [2](../../demos/brotato-audio/audio/094-2.wav) | — |
| 095 | Dư quang | Một âm cột vọng lùi nhỏ | Ở nhịp sát thương bổ sung thực | 0,16–0,23 | 3 | P1 | [1](../../demos/brotato-audio/audio/095-1.wav) · [2](../../demos/brotato-audio/audio/095-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/95_Hit.wav) |
| 096 | Phán Quyết | Chuông trong và gõ sáng mạnh hơn ở nhịp ba | Ở nhịp gây thêm sát thương tương ứng | 0,24–0,37 | 3 | P1 | [1](../../demos/brotato-audio/audio/096-1.wav) · [2](../../demos/brotato-audio/audio/096-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/96_Hit.wav) |
| 097 | Dẫn sáng | Lướt ánh sáng mỏng báo đổi tốc | Bật buff tốc cho người chơi theo cột, không phát lại mỗi frame | 0,13–0,22 | 3 | P1 | [1](../../demos/brotato-audio/audio/097-1.wav) · [2](../../demos/brotato-audio/audio/097-2.wav) | [Travel](../../Assets/Resources/GameplayAudio/97_Travel.wav) |
| 098 | Chói mắt | Ánh sắc mềm, suy yếu có dấu gọn | Khi trạng thái giảm sát thương áp lần đầu | 0,10–0,20 | 3 | P1 | [1](../../demos/brotato-audio/audio/098-1.wav) · [2](../../demos/brotato-audio/audio/098-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/98_Hit.wav) |
| 099 | Phi đạn bóng tối và lời nguyền | Phi đạn hút, va tím mềm và dấu bám | Phóng, bay đuổi, mục tiêu nhận nguyền rồi duy trì nhỏ | 0,14–0,28 | 5 | P1 | [1](../../demos/brotato-audio/audio/099-1.wav) · [2](../../demos/brotato-audio/audio/099-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/99_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/99_Launch.wav) |
| 100 | Số mục tiêu, Sức nguyền, Suy yếu | Nhiều dấu gộp, thân trầm dày, thì thầm suy yếu | Theo số mục tiêu thật và lúc áp suy yếu, giữ một cue đại diện | 0,10–0,24 | 3 lớp | P1 | [1](../../demos/brotato-audio/audio/100-1.wav) · [2](../../demos/brotato-audio/audio/100-2.wav) | — |
| 101 | Đa ấn | Một chùm dấu tối gọn | Khi có thêm mục tiêu nguyền thực, gộp khu vực | 0,15–0,23 | 3 | P1 | [1](../../demos/brotato-audio/audio/101-1.wav) · [2](../../demos/brotato-audio/audio/101-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/101_Launch.wav) |
| 102 | Dày Vò | Nhói trầm ngắn, tăng cảm giác dồn | Ở lần trúng thứ ba gây dồn thực | 0,19–0,29 | 4 | P1 | [1](../../demos/brotato-audio/audio/102-1.wav) · [2](../../demos/brotato-audio/audio/102-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/102_Hit.wav) |
| 103 | Suy nhược | Âm hụt xuống báo giảm lực | Khi áp/đổi mức, không reset lớp âm theo mỗi tick | 0,10–0,20 | 3 | P1 | [1](../../demos/brotato-audio/audio/103-1.wav) · [2](../../demos/brotato-audio/audio/103-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/103_Hit.wav) |
| 104 | Di chúc | Dấu tan ở bia chết rồi nối qua bia sống | Chỉ khi truyền nguyền thành công | 0,20–0,32 | 4 | P1 | [1](../../demos/brotato-audio/audio/104-1.wav) · [2](../../demos/brotato-audio/audio/104-2.wav) | [Travel](../../Assets/Resources/GameplayAudio/104_Travel.wav) |
| 105 | Ngưng Đọng Thời Gian | Tiếng khóa, chiến trường lọc nhỏ, giải phóng hit dồn | Khi dừng quái, duy trì khoảng 3 s, unlock/xả hit ở đích thật | 0,30 + loop + 0,45 | 3 | P1 | [1](../../demos/brotato-audio/audio/105-1.wav) · [2](../../demos/brotato-audio/audio/105-2.wav) | [End](../../Assets/Resources/GameplayAudio/105_End.wav) · [End sửa](../../Assets/Resources/GameplayAudioRevision/105_End.wav) · [Launch](../../Assets/Resources/GameplayAudio/105_Launch.wav) · [Launch sửa](../../Assets/Resources/GameplayAudioRevision/105_Launch.wav) |
| 106 | Thiên Tinh Giáng Lâm | Thiên thể báo trước, năm đợt từ airy đến rung mạnh | Dấu vùng, từng đợt sao đáp theo lịch thực, gộp sao cùng đợt | 0,30 + 5 lớp 0,4–0,65 | 5 rơi/nổ | P1 | [1](../../demos/brotato-audio/audio/106-1.wav) · [2](../../demos/brotato-audio/audio/106-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/106_Hit.wav) · [Windup](../../Assets/Resources/GameplayAudio/106_Windup.wav) |
| 107 | Thiên Cầu Ma Lực | Cầu tụ biến thiên, phóng nhiều tiếng mảnh, va riêng | Tụ theo thời lượng thực, xả 2–8 phi đạn và hit theo từng đích | 0,30 + loop + 0,14/phát | 5 phóng + 5 hit | P1 | [1](../../demos/brotato-audio/audio/107-1.wav) · [2](../../demos/brotato-audio/audio/107-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/107_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/107_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/107_Travel.wav) |


### Quái vật và Boss

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 108 | Lính Xanh, Nâu, Đỏ, Tuyết xuất hiện và đuổi | Chung họ quái, lớp lá, bụi, than hoặc tuyết nhẹ | Spawn xác nhận, bước gần Player thưa và ngẫu nhiên | 0,10–0,25 | 4 lớp + 4 bước | P1 | [1](../../demos/brotato-audio/audio/108-1.wav) · [2](../../demos/brotato-audio/audio/108-2.wav) · [3](../../demos/brotato-audio/audio/108-3.wav) · [4](../../demos/brotato-audio/audio/108-4.wav) | — |
| 109 | Lấy đà, chém và trúng người chơi | Tiếng kéo dao chậm rồi lưỡi dứt, trúng dùng lớp thương người | EnemyMeleeAttack vào windup, swing tại cửa sổ chém và hit có giảm HP | 0,16 + 0,12 | 5 | P0 | [1](../../demos/brotato-audio/audio/109-1.wav) · [2](../../demos/brotato-audio/audio/109-2.wav) · [3](../../demos/brotato-audio/audio/109-3.wav) · [4](../../demos/brotato-audio/audio/109-4.wav) | [Launch](../../Assets/Resources/GameplayAudio/109_Launch.wav) |
| 110 | Trúng đòn và gục | Hơi tịt nhỏ và rơi mềm, theo loại bề mặt | HP giảm và chết thật. Không phát khi dọn đợt hoặc trả pool | 0,11–0,27 | 6 | P0 | [1](../../demos/brotato-audio/audio/110-1.wav) · [2](../../demos/brotato-audio/audio/110-2.wav) · [3](../../demos/brotato-audio/audio/110-3.wav) · [4](../../demos/brotato-audio/audio/110-4.wav) | [End](../../Assets/Resources/GameplayAudio/110_End.wav) |
| 111 | Tăng sức theo tuổi và hiệu ứng khống chế | Tăng chỉ số thụ động im, choáng/chậm/hết đông có lớp rõ | Chỉ phát ở transition trạng thái hợp lệ, không theo mỗi frame hoặc DoT | 0,09–0,22 | 4 | P1 | [1](../../demos/brotato-audio/audio/111-1.wav) · [2](../../demos/brotato-audio/audio/111-2.wav) | — |
| 112 | Căng dây, nhả tên, tên bay và va | Dây siết, twang rỗng, lướt tuyết và chạm | Windup, spawn mũi tên và va chạm thật. Chung bộ biến thể cho màu khi có gameplay | 0,10–0,32 | 5 | P1 | [1](../../demos/brotato-audio/audio/112-1.wav) · [2](../../demos/brotato-audio/audio/112-2.wav) | [Hit](../../Assets/Resources/GameplayAudio/112_Hit.wav) · [Launch](../../Assets/Resources/GameplayAudio/112_Launch.wav) |
| 113 | Hình thái cung thủ trong Guide và art | Tái dùng bộ cung, thêm lớp bề mặt và động tác có thật | Sau khi prefab và spawn được xác nhận, Guide chỉ xem cue riêng UI | 0,10–0,32 | 4 màu | P2 | [1](../../demos/brotato-audio/audio/113-1.wav) · [2](../../demos/brotato-audio/audio/113-2.wav) · [3](../../demos/brotato-audio/audio/113-3.wav) · [4](../../demos/brotato-audio/audio/113-4.wav) | — |
| 114 | Bước, lấy đà, chém, trúng và gục | Chân nặng, xước thép lớn, tông theo biến thể art | Khi AI tinh nhuệ được gắn, hook theo cửa sổ gốc, tăng ưu tiên gần | 0,18–0,48 | 4 mỗi nhóm | P2 | [1](../../demos/brotato-audio/audio/114-1.wav) · [2](../../demos/brotato-audio/audio/114-2.wav) | — |
| 115 | Loạt quạt đạn và lao tới | Cảnh báo trước quạt, năm đầu đạn mảnh, lao có tiếng kéo đất | Telegraph, tạo quạt 5 đạn hoặc bắt đầu dash, va nếu trúng | 0,25 + 0,15–0,35 | 4 | P1 | [1](../../demos/brotato-audio/audio/115-1.wav) · [2](../../demos/brotato-audio/audio/115-2.wav) | [Launch](../../Assets/Resources/GameplayAudio/115_Launch.wav) · [Travel](../../Assets/Resources/GameplayAudio/115_Travel.wav) · [Windup](../../Assets/Resources/GameplayAudio/115_Windup.wav) |
| 116 | Xuất hiện, đổi mạng, hồi lại và bại trận | Ba căn âm xương khô, dung nham, hơi lạnh | Khi state/phase Boss chính được triển khai và xác nhận | 0,50–1,30 | 3 × 3 trạng thái | P2 | [1](../../demos/brotato-audio/audio/116-1.wav) · [2](../../demos/brotato-audio/audio/116-2.wav) · [3](../../demos/brotato-audio/audio/116-3.wav) | — |
| 117 | Lướt áp sát | Lách xương rồi gió bẹt nhanh | Đề xuất lúc lấy đà, đầu DashTrail, chốt điểm đến | 0,25–0,45 | 4 | P2 | [1](../../demos/brotato-audio/audio/117-1.wav) · [2](../../demos/brotato-audio/audio/117-2.wav) | — |
| 118 | Xoay kiếm vòng tròn | Trục xương xoay và lưỡi thép quét | Đề xuất khi SpinSlash mở, nhấn va thực | 0,40–0,66 | 4 | P2 | [1](../../demos/brotato-audio/audio/118-1.wav) · [2](../../demos/brotato-audio/audio/118-2.wav) | — |
| 119 | Nhảy tới rồi gầm | Bật, đáp giòn và gầm xương rỗng thành sóng | Đề xuất ở Jump, tiếp đất rồi RoarShockwave | 0,18 + 0,66 | 3 | P2 | [1](../../demos/brotato-audio/audio/119-1.wav) · [2](../../demos/brotato-audio/audio/119-2.wav) | — |
| 120 | Phun lửa hình nón | Hít trầm, bụp miệng rồi luồng lửa | Đề xuất mở và đóng ConeFire theo vùng hiệu lực | 0,28 + loop | 3 | P2 | [1](../../demos/brotato-audio/audio/120-1.wav) · [2](../../demos/brotato-audio/audio/120-2.wav) | — |
| 121 | Hồi máu dung nham | Nhịp nóng tụ vào thân và sáng lên | Đề xuất lúc HealAura xuất hiện và khi hồi thật | 0,45–0,80 | 3 | P2 | [1](../../demos/brotato-audio/audio/121-1.wav) · [2](../../demos/brotato-audio/audio/121-2.wav) | — |
| 122 | Ném cầu lửa, phân tách và hố dung nham | Đá vung, các hạt lửa tách, bọt nền thấp | Đề xuất Throw, mỗi cụm cầu tách, va và hố xuất hiện/mất | 0,25–0,56 + loop | 4 | P2 | [1](../../demos/brotato-audio/audio/122-1.wav) · [2](../../demos/brotato-audio/audio/122-2.wav) | — |
| 123 | Ném cầu tuyết | Tuyết nén, bay gió rét, chạm bụp bột | Đề xuất cất tay, spawn Snowball, va khi thật | 0,18–0,39 | 4 | P2 | [1](../../demos/brotato-audio/audio/123-1.wav) · [2](../../demos/brotato-audio/audio/123-2.wav) | — |
| 124 | Cảnh báo đóng băng và nhà tù băng | Hai dấu lạnh gọn, khóa tảng rõ rồi rạn tan | Đề xuất FreezeWarning, IcePrison áp thật, kết thúc trạng thái | 0,27–0,48 | 4 | P2 | [1](../../demos/brotato-audio/audio/124-1.wav) · [2](../../demos/brotato-audio/audio/124-2.wav) | — |
| 125 | Gồng và bão tuyết | Hơi gồng sâu, gió hạt lớn, gỡ bão dịu | Đề xuất bật buff và loop Snowflake theo vùng thật | 0,38 + loop + 0,45 | 3 | P2 | [1](../../demos/brotato-audio/audio/125-1.wav) · [2](../../demos/brotato-audio/audio/125-2.wav) | — |


### Menu và giao diện

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 126 | Hover và focus bàn phím | Một tick sáng nhỏ theo phần tử | Khi mục khả dụng nhận focus mới, chống phát kép hover/focus | 0,05–0,10 | 4 | P0 | [1](../../demos/brotato-audio/audio/126-1.wav) · [2](../../demos/brotato-audio/audio/126-2.wav) · [3](../../demos/brotato-audio/audio/126-3.wav) · [4](../../demos/brotato-audio/audio/126-4.wav) | — |
| 127 | Nhấn, xác nhận và hủy | Chạm nén, pop mở, vuốt lùi nhỏ | Một lần cho mỗi thao tác hợp lệ, xác nhận dùng biến thể riêng | 0,08–0,23 | 3 mỗi nhóm | P0 | [1](../../demos/brotato-audio/audio/127-1.wav) · [2](../../demos/brotato-audio/audio/127-2.wav) | — |
| 128 | Bắt đầu | Đòn mở hành trình và nhịp pickup ngắn | Chấp nhận khởi tạo run, fade nhạc menu khi load hoàn tất | 0,45–0,72 | 2 | P0 | [1](../../demos/brotato-audio/audio/128-1.wav) · [2](../../demos/brotato-audio/audio/128-2.wav) | — |
| 129 | Chơi tiếp và trạng thái khóa | Vô hiệu im, nếu có thao tác báo khóa được hỗ trợ thì gõ nhẹ | Khi có save hợp lệ và click thành công sau tích hợp thật | 0,10–0,30 | 3 | P2 | [1](../../demos/brotato-audio/audio/129-1.wav) · [2](../../demos/brotato-audio/audio/129-2.wav) | — |
| 130 | Chọn màn và duyệt thẻ | Vuốt thẻ, click chọn, accent màu riêng bốn map | Đổi thẻ/focus và xác nhận theo hành động có thật. Khóa không tự bật âm | 0,08–0,22 | 4 map + 3 | P1 | [1](../../demos/brotato-audio/audio/130-1.wav) · [2](../../demos/brotato-audio/audio/130-2.wav) · [3](../../demos/brotato-audio/audio/130-3.wav) · [4](../../demos/brotato-audio/audio/130-4.wav) | — |
| 131 | Hướng dẫn, chuyển tab và lọc quái | Gập giấy tối giản, lọc tách nhẹ, mở chi tiết bật một hạt | Đổi tab, lọc, mở/đóng thẻ hoặc nút mẫu pause và resume | 0,08–0,20 | 4 | P1 | [1](../../demos/brotato-audio/audio/131-1.wav) · [2](../../demos/brotato-audio/audio/131-2.wav) | — |
| 132 | Cài đặt, thanh âm lượng, mute và khôi phục | Tick thanh nhẹ, cặp tắt/bật rõ, khôi phục có pop | Khi giá trị thực đổi, lấy mẫu tối đa 5 Hz, mute theo chính sách nghe | 0,07–0,23 | 3 mỗi nhóm | P1 | [1](../../demos/brotato-audio/audio/132-1.wav) · [2](../../demos/brotato-audio/audio/132-2.wav) | — |
| 133 | Thoát, cảnh báo xác nhận và quay lại | Hộp bật âm thấp, hủy/thoát phân biệt | Khi mở modal, đóng hay xác nhận thoát; không giữ tiến trình quit để chờ clip | 0,11–0,26 | 3 | P1 | [1](../../demos/brotato-audio/audio/133-1.wav) · [2](../../demos/brotato-audio/audio/133-2.wav) | — |
| 146 | Quay lại, đóng modal và ESC | Lớp hủy ngắn thống nhất giữa chuột và bàn phím | Khi điều hướng đổi thật. Không phát hover kế tiếp nếu focus được trả tự động cùng frame | 0,08–0,17 | 3 | P1 | [1](../../demos/brotato-audio/audio/146-1.wav) · [2](../../demos/brotato-audio/audio/146-2.wav) | — |


### Môi trường

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 134 | Forest | Lá xào xạc thấp, gió ấm và điểm tự nhiên thưa | Fade khi vào Forest, one-shot nền ngẫu nhiên, không báo nguy hiểm | 30–48 loop | 2 loop + 5 điểm | P0 | [1](../../demos/brotato-audio/audio/134-1.wav) | — |
| 135 | Moon | Bụi mịn stylized và rung khoáng rỗng | Khi vào Moon, tone môi trường hư cấu nhỏ | 30–48 loop | 2 loop + 4 điểm | P0 | [1](../../demos/brotato-audio/audio/135-1.wav) | — |
| 136 | Inferno | Nhiệt thở, đá lách tách và sôi xa | Khi vào Inferno, ambient địa hình, không được giống cảnh báo đòn | 30–48 loop | 2 loop + 5 điểm | P0 | [1](../../demos/brotato-audio/audio/136-1.wav) | — |
| 137 | Tundra | Gió lạnh dải mỏng, hạt tuyết và nứt nhỏ xa | Khi vào Tundra. Giữ dải trung trống cho skill băng | 30–48 loop | 2 loop + 5 điểm | P0 | [1](../../demos/brotato-audio/audio/137-1.wav) | — |
| 145 | Điểm môi trường và ambience khi trở lại scene | Cắt thưa theo RNG có khoảng cách, tránh dồn khi load | Theo listener hiện tại, đưa loop cũ về 0 khi rời vùng hoặc retry | 1–3 mỗi điểm | 4–5 mỗi vùng | P1 | [1](../../demos/brotato-audio/audio/145-1.wav) · [2](../../demos/brotato-audio/audio/145-2.wav) · [3](../../demos/brotato-audio/audio/145-3.wav) · [4](../../demos/brotato-audio/audio/145-4.wav) | — |


### Nhạc nền

| ID | Hành động / kỹ năng | Đặc điểm âm thanh | Thời điểm phát | Thời lượng | Biến thể | Ưu tiên | Bản phối nghe thử | File gameplay |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 138 | Main Menu · Đại chiến sinh tồn | Groove nhanh, pluck đồng và synth sạch, motif ba nốt HEXCORE | Khi mở menu, loop xuyên panel, fade sang trận | 48–72 | 1 loop + 2 STEM | P0 | [1](../../demos/brotato-audio/audio/138-1.wav) · [2](../../demos/brotato-audio/audio/138-2.wav) · [3](../../demos/brotato-audio/audio/138-3.wav) | — |
| 139 | Chiến đấu bốn map | Chung nhịp, biến tấu nhạc cụ cho Forest, Moon, Inferno, Tundra | Mỗi khu vực vào phách, tăng năng lượng khi wave active | 45–75 | 4 loop + 3 STEM mỗi map | P0 | [1](../../demos/brotato-audio/audio/139-1.wav) · [2](../../demos/brotato-audio/audio/139-2.wav) · [3](../../demos/brotato-audio/audio/139-3.wav) · [4](../../demos/brotato-audio/audio/139-4.wav) | — |
| 140 | Boss và cao trào | Ostinato rõ, trống lớn giữ chỗ cảnh báo, stem tăng theo phase | Khi Boss active thật, đổi cường độ trên phách, nhả khi rời hoặc chết | 45–70 | 1 test + 3 map | P2 | [1](../../demos/brotato-audio/audio/140-1.wav) · [2](../../demos/brotato-audio/audio/140-2.wav) · [3](../../demos/brotato-audio/audio/140-3.wav) | — |
| 141 | Kết thúc trận, chiến thắng/thất bại | Stinger chuyển sang đuôi ngắn, nền menu trở lại khi tải lại menu | Victory/Defeat một lần rồi decay hoặc loop nhẹ theo màn hình | 3–8 | 2 kết quả | P0 | [1](../../demos/brotato-audio/audio/141-1.wav) · [2](../../demos/brotato-audio/audio/141-2.wav) | — |


## Phụ lục B – Timeline trong catalog Cận chiến

Nguồn là `MeleeSkillController.cs`. Tên nguồn được giữ nguyên để tìm trong mã. ID audio theo tên hiển thị Rev 2. P/E/F là vị trí thiết kế Rev 2. Thời lượng là tổng các pha catalog, dùng cho preview, có thể khác thời gian hiệu lực thực tế trong trận.

| ID audio | Tên trong catalog nguồn | Form nguồn | Thứ tự pha | Tổng giây |
| --- | --- | --- | --- | ---: |
| 053 | Q1 · Kiếm Lướt / Phong Ảnh Trảm | 0 | Prepare → Advance → Swing → Hit → Recover | 0.900 |
| 054 | Q2 · Hoành Nguyệt Trảm | 0 | Prepare → Swing → Hit → Recover | 1.320 |
| 055 | Q3 · Phản Kiếm Quyết | 0 | Prepare → Guard → Swing → Hit → Recover | 1.160 |
| 056 | E1 · Ám Bộ Trảm | 1 | Prepare → Vanish → Return → Swing → Hit → Swing → Hit → Recover | 1.310 |
| 057 | E2 · Huyết Ấn | 1 | Prepare → Swing → Mark → Charge → Burst → Recover | 1.530 |
| 059 | E3 · Tàng Ảnh | 1 | Prepare → Vanish → Advance → Return → Swing → Hit → Recover | 1.550 |
| 062 | E1 · Chấn Địa Trảm | 2 | Prepare → Charge → Swing → Land → Recover | 1.280 |
| 063 | E2 · Hoành Thiên Đao | 2 | Prepare → Charge → Swing → Hit → Recover | 1.580 |
| 065 | E3 · Bất Động Chiến Thế | 2 | Prepare → Guard → Aura → Swing → Hit → Swing → Recover | 2.050 |
| 068 | E1 · Nguyệt Nha Trảm | 3 | Prepare → Swing → Wave → Hit → Recover | 1.140 |
| 069 | E2 · Lưỡng Nghi Kiếm | 3 | Prepare → Swing → Wave → Swing → Hit → Burst → Recover | 1.470 |
| 071 | E3 · Kiếm Giới | 3 | Prepare → Swing → Mark → Aura → Burst → Burst → Recover | 1.760 |
| 074 | R1 · Thiên Vẫn Trảm | -1 | Prepare → Rise → Dive → Swing → Land → Recover | 1.750 |
| 075 | R2 · Tam Thiên Kiếm Quyết | -1 | Prepare → Charge → Swing → Wave → Swing → Wave → Charge → Swing → Wave → Burst → Recover | 2.520 |
| 076 | R3 · Vạn Ảnh Tuyệt Sát | -1 | Prepare → Vanish → Clone → Clone → Return → Swing → Hit → Recover | 2.110 |
| 058 | F1 · Dạ Vũ Liên Trảm | 1 | Prepare → Advance → Swing → Hit → Advance → Swing → Hit → Advance → Swing → Hit → Recover | 1.910 |
| 060 | F2 · Đoạt Mệnh | 1 | Prepare → Advance → Charge → Swing → Hit → Burst → Recover | 1.370 |
| 061 | F3 · Song Ảnh Truy Sát | 1 | Prepare → Clone → Swing → Clone → Hit → Recover | 1.440 |
| 064 | F1 · Cuồng Phong Đao | 2 | Prepare → Charge → Swing → Hit → Swing → Hit → Recover | 2.130 |
| 066 | F2 · Đoạn Sơn Trảm | 2 | Prepare → Charge → Charge → Swing → Land → Burst → Recover | 1.680 |
| 067 | F3 · Bất Diệt Chiến Ý | 2 | Prepare → Guard → Aura → Swing → Hit → Swing → Hit → Recover | 1.790 |
| 070 | F1 · Kiếm Vũ Thiên Hà | 3 | Prepare → Charge → Swing → Rain → Rain → Hit → Recover | 1.710 |
| 072 | F2 · Phi Kiếm Truy Hồn | 3 | Prepare → Swing → Chase → Hit → Recover | 2.430 |
| 073 | F3 · Hồi Nguyệt Kiếm | 3 | Prepare → Swing → Wave → Recall → Catch → Recover | 1.880 |

Form nguồn 0 là Kiếm sĩ, 1 là Sát thủ, 2 là Đao sĩ, 3 là Kiếm khí, -1 là dùng chung. Ví dụ nguồn E3 Tàng Ảnh được dùng ở vị trí F1 của Sát thủ theo ánh xạ Rev 2. Các tên Q/E/F trong chuỗi nguồn có thể mang ý nghĩa cũ. Dùng `V2Slots` và tên hiển thị Rev 2 khi đối chiếu giao diện.
