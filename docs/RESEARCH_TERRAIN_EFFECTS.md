# Nghiên cứu hiệu ứng địa hình — Moon / Inferno / Tundra

Ngày kiểm tra: 2026-12-06. Phạm vi nghiên cứu: đọc mã nguồn, asset và YAML scene hiện tại; chưa chạy Play Mode. Sau nghiên cứu, parent xác nhận user đã cho phép triển khai; ghi chú triển khai ở cuối. Không chạy Generate Roboden Maps, không sửa núi hay scene trong phần việc này.

## 1. Kết luận quan trọng: đây không phải các ô Tilemap đã paint

`BuildBiome` tạo ba lớp `Tilemap_<Biome>_Ground`, `_Decor`, `_Block`, nhưng cả bốn biome hiện tại đi vào nhánh `CreateReferenceDecorations`, **không** đi vào `ScatterDecorations`. Hàm này cắt PNG `Sprites/<Biome>/Whole/`, tạo GameObject con với SpriteRenderer và chỉ thêm BoxCollider2D khi `BlocksMovement` là true. Vì vậy tên lớp có chữ Tilemap không chứng minh các vũng nằm trong dữ liệu Tilemap. [Builder:991–1068](../Assets/Editor/RobodenMapBuilder.cs#L991-L1068), [tạo sprite/collider:760–858](../Assets/Editor/RobodenMapBuilder.cs#L760-L858).

YAML hiện tại xác nhận `_Decor.m_Tiles: {}`, các mảng tile rỗng: [Moon:27953–27971](../Assets/Scenes/GameScene.unity#L27953-L27971), [Inferno:45200–45218](../Assets/Scenes/GameScene.unity#L45200-L45218), [Tundra:60400–60411](../Assets/Scenes/GameScene.unity#L60400-L60411). Asset Tile thực sự còn thấy là nền, ví dụ [Moon_Ground_tiles_0:13–36](../Assets/Tilesets/Roboden/Tiles/Moon_Ground/Moon_Ground_tiles_0.asset#L13-L36), không phải crater/lava/snow. **GetTile(WorldToCell(playerPosition)) trên Decor sẽ không phát hiện ba loại vũng hiện tại.**

## 2. Nhận diện chính xác bằng asset và scene

| Yêu cầu | Asset thực tế | Vùng chứa trong scene | Loại cần loại trừ |
|---|---|---|---|
| Moon hố tròn hồng/đỏ | `oil.png`, các sprite Whole `oil_0` đến `oil_7` | con `Moon_oil_*` của `Tilemap_Moon_Decor` | `landcrack*` là vết nứt xanh đậm; không phải hố hồng |
| Inferno dung nham | Whole `lava_0..2`, `lava2_3..8`, `lava3_6`, `lava3_8`, `lava4_2` | con `Inferno_lava_*`, `Inferno_lava2_*`, `Inferno_lava3_*`, `Inferno_lava4_*` của `Tilemap_Inferno_Decor` | `geyser` riêng, núi, nền; `lava5` chỉ có trong bảng Decor cũ, chưa phải sprite Whole đang dùng |
| Tundra tuyết trắng | Whole `snowpile3_0` đến `snowpile3_8` | con `Tundra_snowpile3_*` của `Tilemap_Tundra_Decor` | cây tuyết, núi tuyết, nền trắng/xanh, `landcrack*` |

Đối chiếu hình trực tiếp: [Moon oil](../Assets/Tilesets/Roboden/Moon/oil.png), [Moon landcrack3](../Assets/Tilesets/Roboden/Moon/landcrack3.png), [Tundra snowpile3](../Assets/Tilesets/Roboden/Tundra/snowpile3.png). Bố trí dùng oil và các biến thể được ghi trong [MoonPlacements/AddOuterMoonDecorations:337–399](../Assets/Editor/RobodenMapBuilder.cs#L337-L399); lava thực dùng trong [InfernoPlacements:426–443](../Assets/Editor/RobodenMapBuilder.cs#L426-L443).

Bằng chứng serialized cụ thể:

- [Moon_oil_57:11465–11555](../Assets/Scenes/GameScene.unity#L11465-L11555): chỉ Transform + SpriteRenderer, Layer 0, Untagged; parent fileID `482254198` là [Moon Decor:27810–27825](../Assets/Scenes/GameScene.unity#L27810-L27825). Không có trigger/collider cho vũng.
- [Inferno_lava3_31:580–669](../Assets/Scenes/GameScene.unity#L580-L669): Transform + SpriteRenderer; sprite GUID `e3210dcd...` trỏ [lava3_6 meta](../Assets/Tilesets/Roboden/Sprites/Inferno/Whole/lava3_6.png.meta#L2). Parent Inferno Decor có offset `(66,-11)` [45048–45064](../Assets/Scenes/GameScene.unity#L45048-L45064).
- [Tundra_snowpile3_99:260–350](../Assets/Scenes/GameScene.unity#L260-L350): Transform + SpriteRenderer; GUID `913722ed...` trỏ [snowpile3_1 meta](../Assets/Tilesets/Roboden/Sprites/Tundra/Whole/snowpile3_1.png.meta#L2). Layer 0/Untagged không phân biệt tuyết với object khác.
- Có object trùng tên/suffix `(1)`, `(2)` do sửa tay: [Moon_oil_56 (2):32228](../Assets/Scenes/GameScene.unity#L32228), [Inferno_lava3_69 (1):33552](../Assets/Scenes/GameScene.unity#L33552). Không dùng tên như khóa duy nhất hoặc tái dựng vị trí từ builder.
- Map thực đặt tâm X **42 / 84 / 126**, biên halfWidth **17**, halfHeight **10** theo [MapManager serialized:56055–56110](../Assets/Scenes/GameScene.unity#L56055-L56110). Các số 35/70/105 trong handoff cũ đã lỗi thời.

## 3. Phương án phát hiện nhỏ, không đổi map

1. Khi khởi tạo, lấy SpriteRenderer con trong đúng ba Decor root; cache từng renderer/transform + loại hiệu ứng. Dùng sprite reference/whitelist asset là chắc nhất; nếu cần không nối Inspector thì kết hợp đúng root và prefix sprite `oil_`, `lava_`/`lava2_`/`lava3_`/`lava4_`, `snowpile3_`. Không quét theo màu pixel, không coi mọi Layer 0 là địa hình, không gọi Find mỗi frame. Phải nhận cả object duplicate hiện tại.
2. Dùng tọa độ **world hiện tại** của renderer/transform; không hardcode tọa độ từ builder. World bounds chỉ làm broad phase, sau đó kiểm vùng cục bộ để tránh các góc PNG trong suốt.
3. Lựa chọn phù hợp hơn rectangle lớn: cache outline bằng `Sprite.GetPhysicsShapeCount` + `GetPhysicsShape`, đổi world XY về local sprite và point-in-polygon; áp dụng flipX/flipY nếu có. Unity mô tả shape là chuỗi đoạn khép kín bao quanh sprite và có thể có nhiều shape/holes; cần xét toàn bộ shape và kiểm thực tế vùng hole. [Unity GetPhysicsShape](https://docs.unity.cn/6000.0/Documentation/ScriptReference/Sprite.GetPhysicsShape.html), [GetPhysicsShapeCount](https://docs.unity.cn/6000.0/Documentation/ScriptReference/Sprite.GetPhysicsShapeCount.html). Import của [oil_0:49–56](../Assets/Tilesets/Roboden/Sprites/Moon/Whole/oil_0.png.meta#L49-L56) đang bật fallback physics shape. Tuy nhiên chưa đọc outline runtime; **Needs verification** số shape/độ sát viền sau import. Nếu thiếu shape thì ellipse cục bộ có thể là fallback có chủ ý, không âm thầm coi cả hình chữ nhật là lava.
4. Phương án nhẹ hơn là ellipse cho crater và rectangle thu nhỏ cho lava/snow; chỉ chấp nhận nếu nhóm đồng ý sai số ở góc/viền. Không cần bật Texture Read/Write hoặc đổi import chỉ để đọc alpha. Không thêm collider vật lý chặn di chuyển vào vũng.
5. Xác định mẫu kiểm tại root Rigidbody2D/player position (điểm chân trong gameplay), không tâm artwork cao trên đầu. Nếu yêu cầu toàn collider chạm vũng thì đó là luật khác, phải kiểm biên collider. Với bước di chuyển lớn/teleport, phép kiểm điểm mỗi FixedUpdate có thể bỏ lỡ vũng mỏng; crossing tuyệt đối cần đoạn từ vị trí cũ đến mới hoặc substep, không kết luận sampling bảo đảm mọi crossing.

## 4. Moon: thêm vị trí, không thêm quota và không đổi loại quái

Hiện `EnemySpawner` chọn loại trước, rồi thử 16 điểm thỏa khoảng cách tối thiểu; nếu thất bại dùng cạnh xa nhất, sau instantiate mới tăng `spawnedPerType`. [SpawnEnemy:225–261](../Assets/Scripts/Enemy/EnemySpawner.cs#L225-L261). Quota/cap/delay nằm ở [ConfigureForWave:74–92](../Assets/Scripts/Enemy/EnemySpawner.cs#L74-L92), [Update/PickType:170–222](../Assets/Scripts/Enemy/EnemySpawner.cs#L170-L222).

Điểm móc nhỏ nhất là **lựa chọn vị trí** sau khi biết prefab đang sinh là lính thường: thêm các crater Moon hợp lệ vào lựa chọn, vẫn giữ spawn viền là fallback. Không tạo spawner thứ hai, không cộng quota, không dùng crater cho cung thủ/tinh nhuệ/boss nếu user chỉ yêu cầu normal. `SpawnBoss` có đường riêng [143–168](../Assets/Scripts/Enemy/EnemySpawner.cs#L143-L168), phải giữ nguyên. Chỉ thử crater đúng map đang hoạt động, trong biên, cách Player ít nhất `minimumPlayerDistance`, và không giao núi hiện tại. Cache vị trí **không đồng nghĩa bỏ kiểm collider núi**: một vùng có thể bị núi chỉnh tay che; nếu không có chỗ an toàn thì fallback viền thay vì kẹt đợt.

Spawn đúng tâm crater là bản đơn giản; nếu lấy ngẫu nhiên trong bounds, phải kiểm lại thuộc outline và không ở góc trong suốt. Tỉ lệ crater/viền chưa được user nêu: cần để tunable hoặc ghi rõ mặc định đề xuất, không khẳng định là luật đã chốt.

## 5. Inferno: 2 HP — điểm cần chốt enter hay periodic

Cụm “đi qua mất 2 HP” chưa đủ xác định đứng yên có tiếp tục mất máu không. Hai luật khác nhau:

- **Enter/crossing**: chuyển từ không ở bất kỳ lava nào sang ở ít nhất một lava → `TakeDamage(2)` một lần; ở yên không tick; ra rồi vào lại mới xét hit mới. Nên hợp union của cả hồ, tránh mất 2 HP mỗi sprite nhỏ của hồ 3×3. Nếu hồ có khe ảnh nhỏ, cần xác nhận ranh giới mong muốn, không tự nối toàn bộ rectangle lớn.
- **Periodic**: đứng trong lava thì tick 2 HP mỗi N giây; N chưa được chỉ định. Không gọi damage mỗi frame để rồi vô tình dùng i-frame 0.75s làm DPS thiết kế.

`PlayerHealth.TakeDamage` bỏ qua damage khi invulnerable/dead/cooldown; cooldown dùng chung tất cả nguồn, khởi tạo 0.75s. [PlayerHealth:6–36](../Assets/Scripts/Player/PlayerHealth.cs#L6-L36). Vì thế một lần enter vừa sau trúng đòn có thể không trừ 2 HP; reentry quá nhanh cũng có thể bị chặn. Giữ API này là tương thích an toàn với one-life/death/immunity; **không** ghi thẳng currentHealth hoặc bỏ i-frame nếu chưa được yêu cầu. Nếu user muốn *mọi* crossing luôn mất đúng 2 bất chấp hit khác thì phải chốt riêng chính sách immunity, không âm thầm sửa PlayerHealth. Cần bỏ xử lý terrain khi combat không Playing/timeScale=0; Update vẫn được gọi lúc pause.

## 6. Tundra: 50% trong vùng, độc lập ApplySlow của Yeti

`ApplySlow(multiplier,duration)` hiện lưu **một** multiplier và ghi đè slowUntil; không có source key, không cộng dồn/max-duration. [PlayerController:19–30](../Assets/Scripts/Player/PlayerController.cs#L19-L30). `FixedUpdate` dùng nó cho boss slow và freeze có ưu tiên trả về trước [115–135](../Assets/Scripts/Player/PlayerController.cs#L115-L135). Yeti gọi API này một lần trong Blizzard [YetiBossAI:240–244](../Assets/Scripts/Enemy/YetiBossAI.cs#L240-L244).

**Không** gọi `ApplySlow(0.5, nhỏ)` liên tục từ terrain, cũng không `ApplySlow(1,0)` khi rời tuyết: cả hai ghi đè và có thể xóa/rút ngắn debuff Blizzard. Phương án nhỏ, tương thích: một hệ số terrain riêng (`1` ngoài vùng, `0.5` trong tuyết) trong PlayerController; setter chỉ đổi kênh này. Tính tốc độ với `Min(terrainMultiplier, activeBossSlow)` nếu chủ ý là hiệu ứng mạnh nhất thắng, hoặc nhân nếu muốn hai slow chồng thành 25%; **phải ghi rõ lựa chọn**, không tự biến hai yêu cầu 50% thành 25%. Đề xuất Min để không buff/nerf boss ngầm. Freeze vẫn khóa hoàn toàn. Reset kênh terrain khi disable/đổi map; không xóa slowUntil của boss. Không sửa moveSpeed gốc rồi khôi phục bằng phép nhân ngược.

## 7. Unity primary docs và giới hạn kiểm chứng

- [Tilemap.GetTile — Unity 6 docs](https://docs.unity.cn/6000.0/Documentation/ScriptReference/Tilemaps.Tilemap.GetTile.html): lấy TileBase ở tọa độ **cell**.
- [GridLayout.WorldToCell — Unity 6 docs](https://docs.unity.cn/6000.0/Documentation/ScriptReference/GridLayout.WorldToCell.html): đổi world position sang cell position. Nếu tương lai map thực sự paint terrain tile thì dùng Tilemap đúng lớp để đổi cell rồi so sánh TileBase reference; không so màu nền. Hai API không nhận diện SpriteRenderer con.
- Các URL `docs.unity3d.com` được thử nhưng redirect sang trang chủ docs.unity.com; mirror chính chủ `docs.unity.cn` trả nội dung API, mang nhãn Unity 6 Beta 6000.0. Project đang Unity 6000.3.22f1 theo hướng dẫn repo; không nâng version/package để làm tính năng.

Đã thực hiện: đọc mã, kiểm serialized scene, lần GUID qua meta, xem trực tiếp ba ảnh để phân biệt oil/landcrack/snow; fetch API chính chủ. Chưa thực hiện: Unity import, runtime outline count, compile tính năng mới, Play Mode, test hiệu ứng/va núi. Không dùng các tài liệu architecture/game design cũ làm bằng chứng runtime khi mâu thuẫn mã/scene mới.

## 8. Bản triển khai được parent cho phép sau nghiên cứu

Đã thêm [MapTerrainEffects](../Assets/Scripts/Core/MapTerrainEffects.cs): cache renderer theo đúng parent/sprite, outline vật lý dùng chung theo sprite; nếu không có outline dùng ellipse trong sprite.bounds. Kiểm điểm XY, không đọc alpha texture, không thay import/scene. Lava dùng union các patch và một hit khi enter; snow qua kênh `SetTerrainSlow` riêng do parent tích hợp; API `TryGetMoonSpawn(Vector3,float,out Vector3)` chỉ thử tâm crater, khoảng cách và non-trigger blockers radius 0.5. Parent chịu trách nhiệm nối component, chỉ cho normal dùng crater và kiểm biên map. Đây là contract tích hợp, không phải kết quả Play Mode.

Giới hạn cố ý: fallback ellipse có thể khác mép pixel; shape runtime chưa xem; sampled FixedUpdate có thể bỏ lỡ crossing tốc độ cao; tâm crater bị chặn sẽ bỏ cả crater thay vì tìm một điểm khác trong cùng hố; không tự nối khe hình ảnh giữa patch. Parent cần compile sau khi thêm `PlayerController.SetTerrainSlow`. Đã chạy kiểm geometry Python độc lập (square ngoài/trong và even/odd inner hole): PASS sau sửa assertion sai của test thử đầu tiên; đây không phải Unity physics test. `git diff --check` không báo whitespace error (có cảnh báo LF/CRLF của file ngoài phạm vi).

Checklist triển khai/kiểm thật: normal Moon spawn cả crater lẫn viền, không nhân quota/cap; crater bị núi che/Player gần thì fallback; đi trong một hồ nhiều sprite không lặp enter; đứng yên/ra vào theo chính sách chốt; lava cùng enemy-hit tôn trọng immunity; HP=0 một lần Game Over; tuyết vào/ra đúng 50% và không kéo dài sau rời vùng; Yeti slow/freeze không bị xóa; đổi map/pause/retry reset terrain; đứng trên góc trong suốt không kích hoạt ngoài ý muốn; diff scene/núi không thay đổi.
