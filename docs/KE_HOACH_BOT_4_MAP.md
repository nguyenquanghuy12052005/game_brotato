# Kế hoạch quái (bot) — 4 map

Nhánh `feature/bot-play`. Đọc kèm: [game_bot.txt](game_bot.txt), [CHARACTER_PREFAB_PLAN](CHARACTER_PREFAB_PLAN.md).
`[?]` = chưa có thông tin, đang chặn.

## 1. Mục tiêu

Bốn map nằm trong **một scene** (`GameScene.unity` đã dựng sẵn 4 biome cạnh nhau), chuyển map bằng cách dời Player sang vùng kế. Quái đổi màu theo màu map. Mỗi map đủ 4 tầng quái, ra **theo thứ tự**, và mỗi con **tự mạnh lên khi còn sống**.

**Làm dọc từng loại quái:** xong 1 loại là chia vào 4 map và chơi thử được ngay, rồi mới làm loại kế tiếp.

| Vòng | Làm gì | Xong thì chơi được |
|---|---|---|
| 1 | Lính thường 4 màu | 4 map, mỗi map 1 màu goblin |
| 2 | Cung thủ 4 màu + AI bắn | 4 map có goblin + cung thủ |
| 3 | Tinh nhuệ 3 màu | 4 map có thêm tinh nhuệ |
| 4 | 3 trùm | map 2/3/4 có trùm riêng |

## 2. Quy tắc màu

- Map màu nào thì lính thường, cung thủ, tinh nhuệ màu đó.
- Map 1 (nâu) dùng tinh nhuệ **xanh** — kho không có file nâu.
- Map 4: cung thủ trắng **đã có sẵn** trong `snow.png` (nửa phải của bảng 8×4), không cần vẽ thêm.

## 3. Bốn tầng quái

| Tầng | Quái | Art | Đánh bằng | Số lượng cùng lúc |
|---|---|---|---|---|
| 1 | Lính thường — goblin cầm dao đá | `normal_enemy` | **Chém** (có lấy đà) | 10–20 |
| 2 | Cung thủ | `bow_enemy` | Bắn xa | 3–5 |
| 3 | Tinh nhuệ | `elite_boss` | Chém (chung động tác lính thường) | **3** |
| 4 | Trùm map | Skeleton / LavaGolem / Yeti | 3 chiêu riêng | 1 |

## 4. Phân bổ theo map

| Map | Vùng trong scene | Tâm X | Lính thường | Cung thủ | Tinh nhuệ | Trùm |
|---|---|---|---|---|---|---|
| 1 — Nâu | Forest | 0 | `brown` | `brown` | `green` ×2 | **không có** |
| 2 — Xanh | Moon | 35 | `green` | `green` | `green` ×3 | Xương khô |
| 3 — Đỏ | Inferno | 70 | `red` | `red` | `red` ×3 | Golem dung nham |
| 4 — Trắng | Tundra | 105 | `snow` | `snow` | `snow` ×3 | Yeti |

### Cách chuyển map: 1 scene, 4 vùng

Scene hiện tại **đã có sẵn cả 4 biome** nằm cạnh nhau trên trục X, cách nhau 35 unit:

| Biome | Object | localPosition X | Tâm vùng |
|---|---|---|---|
| Forest | `Tilemap_Forest_{Ground,Decor,Block}` | −15,0 | **0** |
| Moon | `Tilemap_Moon_*` | 20 | **35** |
| Inferno | `Tilemap_Inferno_*` | 55 | **70** |
| Tundra | `Tilemap_Tundra_*` | 90 | **105** |

Mỗi map rộng 30 ô (tâm ±15). Chuyển map = **dời Player và camera sang tâm vùng kế**, cộng 35 vào X:

```
Player.position.x += 35
camera tự bám theo CameraFollow
```

Không cần scene riêng, không nhân bản Player/Camera/Manager. Đổi lại: cả 4 map nằm chung file `GameScene.unity` (2 MB).

Khi sang map mới: xoá hết quái cũ, đổi bảng màu quái sang màu của map đó, reset Player về tâm vùng mới, hồi đầy máu.

## 5. Thứ tự xuất hiện

**Mỗi map là MỘT đợt duy nhất.** Đợt kết thúc khi **giết hết sạch quái**; Player chết thì thua luôn. Không có đồng hồ.

Trong cùng một đợt:

1. **Lính thường + cung thủ ra ngay** từ đầu, trộn lẫn với nhau.
2. Sau **15 giây** (spawnDelay của tinh nhuệ), **tinh nhuệ mới bắt đầu ra**, lẫn với số lính/cung còn sót.

### Số lượng từng map

| Map | Lính thường | Cung thủ | Tinh nhuệ | Tổng phải giết |
|---|---|---|---|---|
| 1 — Forest (nâu) | 15 | 10 | 4 | **29** |
| 2 — Moon (xanh) | 16 | 11 | 5 | **32** |
| 3 — Inferno (đỏ) | 17 | 12 | 6 | **35** |
| 4 — Tundra (trắng) | 18 | 13 | 7 | **38** |

Mỗi map sau, **cả ba loại đều tăng 1 con**.

### Máu từng loại

**HP ghi thẳng trong prefab** (EnemyHealth.maxHealth), KHÔNG dùng enemyHealth của đợt và không có hệ số. Spawner chỉ gọi InitializeHealth(health.MaxHealth) để reset về đúng HP của prefab.

| Loại | Prefab | HP | Số phát để giết |
|---|---|---|---|
| Lính thường | Enemy_Normal_* | 10 | 1 |
| Cung thủ | Enemy_Bow_* | 8 | 1 |
| **Tinh nhuệ** | Enemy_Elite_* | **300** | **30 (~6 giây)** |

Player bắn 10 damage/viên, 5 viên/giây. Tinh nhuệ 300 HP nên phải bắn liên tục ~6 giây mới hạ — đủ lâu để nó áp sát và chém.

Muốn đổi độ trâu: sửa Max Health trong prefab Enemy_Elite_*, không cần sửa scene.

### Quái ra ở viền map

Quái sinh ra **trên viền map hiện tại** (cách viền 1 unit), rồi chạy vào đánh Player.
Không sinh theo rìa camera.

Trước đây sinh theo rìa camera: khi Player đứng sát biên (X = 17) thì quái ra ở
X ≈ 26,9 — **ngoài map** (map chỉ tới 18), trông như quái từ ngoài bay vào. Mô phỏng
200 lần sinh: Player ở giữa thì 0/200 ra ngoài map, nhưng Player ở góc trên-phải thì
**154/200 ra ngoài**.

Sau khi sửa: 0/200 ra ngoài map ở mọi vị trí Player.

`MapManager.ApplyCurrentMap()` gọi `EnemySpawner.SetMapBounds(centerX, halfWidth, halfHeight)`
mỗi lần đổi map, nên viền sinh tự khớp map hiện tại.

Nếu Player đứng sát viền khiến mọi điểm trên viền đều quá gần (dưới `minimumPlayerDistance`),
spawner chọn điểm trên viền **xa Player nhất** thay vì bỏ qua — nếu bỏ qua thì quái
không bao giờ sinh đủ và đợt bị kẹt.

### Quái đi vòng qua núi đá

`EnemySteering.MoveAvoiding()` dùng chung cho `EnemyController` (lính, tinh nhuệ)
và `EnemyRangedMovement` (cung thủ). Quái dùng `MovePosition` nên Unity không tự
chặn khi đụng tường — phải tự né.

Thứ tự xử lý:

1. Đang lọt trong đá → đẩy ra ngoài trước.
2. Đi thẳng được → đi thẳng tới đích.
3. Bị chặn → tìm **4 góc** của khối đá đang chắn, chọn góc có tổng đường
   `quái→góc + góc→đích` ngắn nhất, rồi nhắm tới góc đó.
4. Bí hoàn toàn → trượt dọc mặt đá để thoát khỏi góc lõm.

**Cách "thử lệch góc" cũ đã bỏ** vì về nguyên tắc không vòng qua được khối đá
hữu hạn: lệch nhỏ thì vẫn đâm vào đá, lệch lớn (75–90°) thì quái đi ngang dọc
mặt đá mãi và không bao giờ qua. Nó chỉ hợp với tường dài.

Một cái bẫy đã sửa: đừng đòi "đường tới góc phải trống". Khi quái đã áp sát đá
thì tia tới chính góc đó luôn cắt qua khối đá, nên điều kiện đó loại bỏ **mọi**
góc và quái đứng yên. Chỉ cần chọn theo chi phí đường đi.

Bán kính dò (`avoidRadius`, đặt trong prefab):

| Loại | avoidRadius |
|---|---|
| Lính thường, cung thủ | 0,75 |
| Tinh nhuệ | 0,95 |

Kích thước đá thật: small 0,72×0,28 · medium 1,08×0,42 · big 1,44×0,55.
Muốn quái lọt qua khe giữa hai cục đá thì khe phải **≥ 1,8 unit**.

### Quái không chồng lên nhau

Collider của quái là **Trigger** (để đạn bắn trúng) nên vật lý Unity không tự đẩy chúng ra — nhiều con có thể nằm chồng, trông như một con.

EnemySeparation (gắn sẵn trên mọi prefab quái) mỗi frame tìm các con đứng sát trong bán kính và đẩy nhẹ ra xa:

| Loại | Bán kính tách |
|---|---|
| Lính thường, cung thủ | 0,7 unit |
| **Tinh nhuệ** | **1,0 unit** (to hơn nên cần xa hơn) |

Mô phỏng 4 tinh nhuệ đứng chồng: sau 1,2 giây khoảng cách nhỏ nhất từ 0,10 lên 0,88 unit. Không đụng vào EnemyController nên tốc độ đuổi Player giữ nguyên.

- Cap sống cùng lúc theo từng loại: **lính 10**, **cung thủ 3**, **tinh nhuệ = số lượng của map** (4/5/6/7 — tinh nhuệ ra ít nên cho ra hết một lần).
- Cap sống tổng (maxEnemiesAlive) đặt **40** để đủ chỗ cho map 4 (18 + 13 + 7 = 38).
- Sinh dần theo nhịp spawnInterval (1,5 giây), chết bao nhiêu thì sinh bù bấy nhiêu cho tới hết tổng số.
- Map màu nào thì cả ba loại quái màu đó. Map 1 (nâu) dùng tinh nhuệ **xanh** vì kho không có file nâu.
- Trùm ra sau khi giết hết tinh nhuệ — tức cuối map (GĐ 9, chưa làm).

### Kích thước map

Mỗi map rộng **36 × 22 ô** (trước là 30 × 18). Tâm các map cách nhau **42 đơn vị**
(`0 → 42 → 84 → 126`), chừa 6 ô trống giữa hai map để camera không thấy map bên cạnh.

Biên di chuyển của Player: `mapHalfWidth = 17`, `mapHalfHeight = 10`.

Núi đá nằm rải trong map chứ không phải tilemap `_Block` (tilemap đó rỗng).
Mỗi núi là một GameObject có `SpriteRenderer` + `BoxCollider2D`.

`RobodenMapBuilder` đặt vật thể theo **toạ độ pixel cố định** của bố cục gốc 448×288,
quy đổi bằng `localX = 2 + PixelX/32`. Bố cục gốc chỉ phủ tới `localX ≈ 27,5`,
đủ cho map cũ rộng 30 nhưng **để trống phần X 28–36 của map mới**.

Vì vậy `AddExtensionMountains()` sinh thêm 14–19 núi mỗi biome trong dải
`PixelX 800..1088` (`localX 27..36`), chia lưới 4×5 rồi lệch ngẫu nhiên, bỏ ~10% ô.
Seed cố định theo tên biome nên chạy lại ra cùng bố cục.

**Số biến thể sprite phải đọc từ ảnh thật**, không được đoán: mỗi biome có ảnh
rộng khác nhau (Forest `mountain_small.png` rộng 64px = 2 biến thể, Inferno rộng
128px = 4 biến thể). Đoán sai sẽ trích sprite ra ngoài ảnh, `GetPixels` ném lỗi và
**cả biome dừng giữa đường** — trang trí phía sau không được tạo, map trông trống.
`CountVariants()` đọc bề rộng ảnh; `CreateReferenceDecorations` còn kẹp biến thể
vào biên để lỗi này không tái diễn.

## 6. Quái tự mạnh lên khi còn sống

Không phụ thuộc lúc ra trận: con sống càng lâu càng mạnh.

| Chỉ số | Tăng | Dừng ở | Tối đa |
|---|---|---|---|
| Máu tối đa | +2%/giây | 60 giây | 220% |
| Sát thương chém | +1%/giây | 60 giây | 160% |
| Tốc độ chạy | — | — | 100% |

`chỉ số = gốc × (1 + min(giây_sống, 60) × %mỗi_giây)`. Máu tối đa tăng thì cộng phần chênh vào máu hiện tại, không hồi đầy.

## 7. Lính thường và tinh nhuệ — đánh gần

**Chém mới mất máu.**

| Bước | Thời gian | Việc xảy ra |
|---|---|---|
| 1 | — | Đuổi Player |
| 2 | — | Tới tầm đánh ~1,2 unit thì dừng |
| 3 | 0,35 giây | Giơ dao lấy đà (frame 1–2 của animation chặt) |
| 4 | 1 khung hình | Trừ máu nếu Player còn trong tầm (frame 3) |
| 5 | 1,5 giây | Hồi chiêu |

Animation 16 ô của lính thường là **4 động tác × 4 frame**, 1 hướng nhìn:

| Hàng | Động tác |
|---|---|
| 1 | Đứng (lặp) |
| 2 | Đi (lặp) |
| 3 | Chặt: giơ dao → chém → thu tay |
| 4 | Trúng đòn (frame 1) + chết (frame 2–4) |

Chỉ 1 hướng → đi sang trái thì lật `flipX`. Đừng dùng lại cách của `PlayerSpriteAnimator`.

Tinh nhuệ: máu ×3, sát thương ×1,5, tốc độ 80%, tầm đánh 1,4 unit.

## 8. Cung thủ

- Giữ khoảng cách **5–6 unit** (trong tầm này mới bắn được), lùi khi Player < 3,5 unit, không lao vào.
- Bắn **1 giây/phát**, đạn bay 8 unit/giây, sát thương 8.
- Máu 80% lính thường cùng đợt.
- Bắn ra **mũi tên bay trên màn hình** — thấy được, né được, trúng mới mất máu.

## 9. Trùm map — 4 mạng

| Map | Trùm | Tổng máu | Mỗi mạng |
|---|---|---|---|
| 2 | Xương khô cầm kiếm | 1200 | 300 |
| 3 | Golem dung nham | 1800 | 450 |
| 4 | Yeti | 2400 | 600 |

Mất 1 mạng thì **hồi đầy máu** cho mạng sau.

**Chọn chiêu:** mỗi trùm có 1 **chiêu mặc định** dùng bất cứ lúc nào. Các chiêu còn lại chỉ dùng khi đã hồi chiêu xong; nếu nhiều chiêu cùng sẵn sàng thì **chọn ngẫu nhiên**.

### Xương khô (map 2)

| Chiêu | Mô tả | Animation | VFX | Hồi chiêu |
|---|---|---|---|---|
| 1 | Lướt tới áp sát | `Skill1_Dash` | `DashTrail` | 8s |
| 2 | Xoay kiếm vòng tròn | `Skill2_SpinSlash` | `SpinSlash` | 10s |
| 3 | Nhảy tới rồi gầm | `Skill3_Jump` + `Skill3_Roar` | `RoarShockwave` | 14s |

### Golem (map 3)

| Chiêu | Mô tả | Animation | VFX | Hồi chiêu |
|---|---|---|---|---|
| 1 | Phun lửa hình nón | `Skill1_ConeFire` | `ConeFire` | 9s |
| 2 | Hồi máu (khi máu < 60%) | `Skill2_Heal` | `HealAura` | 15s |
| 3 | Ném cầu lửa → tách cầu nhỏ + hố dung nham | `Skill3_Throw` | `Fireball`, `LavaPool` | 12s |

Cầu lửa nhỏ dùng lại `Fireball.png` thu nhỏ.

### Yeti (map 4)

| Chiêu | Mô tả | Animation | VFX | Hồi chiêu |
|---|---|---|---|---|
| 1 | Ném 1 viên tuyết | `Skill1_Throw` | `Snowball` | 6s |
| 2 | Vòng tuyết quanh Player, không né trong 0,5–1s thì đông cứng | `Skill2_FreezeCast` | `FreezeWarning`, `IcePrison` | 12s |
| 3 | Gồng → tăng công/thủ → bão tuyết làm chậm Player | `Skill3_BlizzardCast` | `Snowflake` | 20s |

Animation và VFX của cả 3 trùm đã có sẵn, đã cắt 256×256.
Hồi chiêu dùng số ở cột trên. Yeti chiêu 3 `[?]` chọn tăng công hay tăng thủ khi nào.

## 10. Hiệu ứng lên Player

| Hiệu ứng | Nguồn | Số liệu |
|---|---|---|
| Đông cứng | Yeti chiêu 2 | đứng yên 1,5s, không bắn |
| Làm chậm | Yeti chiêu 3 | −40% tốc chạy, 3s |
| Hố dung nham | Golem chiêu 3 | 5 sát thương mỗi 0,5s, tồn tại 4s |

## 11. Art

**Đã dời vào `Assets/Art/Enemy/{Normal,Bow,Elite}/` và xoá `Assets/public/{normal,bow,elite_boss}/`.** Ảnh gốc sao lưu ở `Temp/enemy_backup/`.

| Art | File | Tình trạng |
|---|---|---|
| Lính thường nâu/xanh/đỏ | `Art/Enemy/Normal/{Brown,Green,Red}.png` | ✅ đã cắt 16 frame 256×256, PPU 110 |
| Lính thường trắng | `Art/Enemy/Normal/Snow.png` | ✅ đã cắt 16 frame, PPU 110, clip + prefab đã nối |
| Cung thủ nâu | `Art/Enemy/Bow/Brown.png` | ✅ đã cắt 16 frame, PPU 110 |
| Cung thủ xanh/đỏ | `Art/Enemy/Bow/{Green,Red}.png` | ⬜ mới import, **chưa cắt** (PPU 100, 1 sprite) |
| Cung thủ trắng | `Art/Enemy/Bow/Snow.png` | ✅ đã cắt 16 frame, PPU 110, clip + prefab đã nối (chưa có AI bắn) |
| Tinh nhuệ xanh/đỏ/trắng | `Art/Enemy/Elite/{Green,Red,Snow}.png` | ⬜ mới import, **chưa cắt** (PPU 100, 1 sprite) |
| Animation 3 trùm | `Prefabs/Enemy/Boss/*/Animations/` | ✅ đã cắt 256×256 |
| VFX 3 trùm | `Prefabs/Enemy/Boss/*/SkillAssets/` | ✅ dùng được |

Còn phải làm:

1. Cắt frame cho `Bow/{Green,Red}` và `Elite/{Green,Red,Snow}` — dùng lại quy trình connected-component đã dùng cho các file khác.
2. Tinh nhuệ phóng to ×2 so với lính thường; xem từng frame vì pose dính nhau sang ô bên.
3. Tạo clip + controller + prefab cho cung thủ 3 màu và tinh nhuệ 3 màu, đặt dưới `Prefabs/Enemy/<Loại>/<Màu>/`.

**Bài học từ snow:** khi tách ảnh gộp, phải sửa cả `internalID` và `nameFileIdTable` trong `.meta`; nếu chỉ sửa rect thì clip sẽ trỏ sai frame. PPU phải đồng nhất 110 cho mọi màu, nếu không quái lệch chiều cao.

Con nhện cũ (`spider.png`) đã xoá.

## 12. Code

Script mới:

| File | Việc |
|---|---|
| `Enemy/EnemyGrowth.cs` | Mạnh lên theo thời gian sống; nâng máu + sát thương đòn chém |
| `Enemy/EnemyMeleeAttack.cs` | Dừng ở tầm, lấy đà 0,35s, trúng thì trừ máu, hồi chiêu 1,5s |
| `Enemy/EnemyRangedMovement.cs` | Giữ khoảng cách |
| `Enemy/EnemyProjectile.cs` | Đạn của quái |
| `Enemy/BossLives.cs` | 4 mạng, hết máu → trừ mạng → hồi máu |
| `Enemy/SkeletonBoss.cs` / `LavaGolemBoss.cs` / `YetiBoss.cs` | Chiêu từng trùm |
| `Enemy/HazardZone.cs` | Vùng sát thương dưới đất |
| `Player/PlayerStatusEffects.cs` | Đông cứng, làm chậm |
| `Editor/EnemySpritePreparation.cs` | Tách nền + cắt frame + clip + controller |
| `Core/MapManager.cs` | Quản lý 4 map trong 1 scene: đổi map, dời Player +35 X, xoá quái cũ, đổi bảng màu quái |

Script sửa:

| File | Sửa |
|---|---|
| `Enemy/EnemyHealth.cs` | Thêm `GrowHealth`, event khi chết |
| `Enemy/EnemySpawner.cs` | Nhiều loại quái, trọng số, cap riêng, sinh trùm |
| `Wave/WaveManager.cs` | Đợt kết thúc khi **giết hết quái** thay vì hết giờ; `WaveSettings` thêm danh sách loại quái, tổng số phải giết, prefab trùm |
| `Core/GameManager.cs` | HUD bỏ đồng hồ, hiện số quái còn lại |
| `Player/PlayerController.cs` | Hệ số tốc độ, khoá di chuyển khi đông cứng |
| `Editor/CombatRegression.cs` | Test mới |

Dữ liệu mỗi map:

```
WaveSettings   (= một đợt trong một map)
  maxEnemiesAlive, spawnInterval, enemyHealth, enemySpeed
  enemies[]      → prefab, weight, maxAlive, healthMultiplier, totalToKill
  bossPrefab, bossLives, bossHealthPerLife   (chỉ điền ở đợt có trùm)

MapSettings    (= một map)
  mapIndex, biomeName, centerX (0 / 35 / 70 / 105)
  waves[]        → WaveSettings
```

Mỗi đợt khai báo đủ danh sách loại được ra (đợt 2 khai lính + cung thủ…). Không dùng ScriptableObject.

## 13. Giai đoạn — làm dọc theo từng loại quái

| GĐ | Việc | Xong khi | Ước lượng |
|---|---|---|---|
| ~~1~~ | ~~Cắt art + prefab goblin nâu~~ | ✅ xong | — |
| ~~2~~ | ~~4 màu goblin + spawner nhiều loại~~ | ✅ xong | — |
| **3** | **Phân map cho lính thường**: `MapSettings` + dời Player 35 đơn vị khi xong map; 4 map chỉ ra goblin màu của map | đánh hết map 1 tự sang map 2, mỗi map đúng 1 màu | 1 buổi |
| ~~4~~ | ~~Cung thủ: `EnemyRangedMovement` + `EnemyRangedAttack` + `EnemyProjectile` + 4 màu~~ | ✅ xong 2026-11-26 | — |
| ~~5~~ | ~~Phân map cho cung thủ~~ | ✅ xong 2026-11-26 — 4 map đều có lính + cung thủ cùng màu | — |
| 6 | Tinh nhuệ 3 màu + phân map | 4 map có thêm tinh nhuệ | 1 buổi |
| 7 | Khung boss 4 mạng + Xương khô | đủ 4 mạng, 3 chiêu | 1,5 buổi |
| 8 | Golem + Yeti + hiệu ứng Player | đông cứng/làm chậm/hố dung nham chạy | 2 buổi |
| 9 | Phân map cho trùm + cân bằng | map 2/3/4 có trùm riêng, chơi liền 4 map | 1 buổi |

Chuyển map: cộng **42** vào X của Player (`0 → 42 → 84 → 126`), xoá quái cũ, đổi bảng màu quái, hồi đầy máu.

## 14. Kiểm thử

`CombatRegression` hiện kiểm tra "wave 1 mọi con đều 10 HP" — sẽ sai sau khi thêm `EnemyGrowth`. Sửa và thêm:

1. Quái tăng đúng +2%/giây máu, dừng sau 60s.
2. Máu tối đa tăng thì máu hiện tại tăng theo phần chênh, không hồi đầy.
3. Spawner tôn trọng cap riêng từng loại và dừng sinh khi đủ tổng số.
4. **Đợt kết thúc khi giết hết quái**, không phải khi hết giờ.
5. Đạn cung thủ gây sát thương một lần.
6. Đòn chém: lấy đà rồi mới trừ máu; né ra thì không mất máu.
7. Trùm trừ đúng 1 mạng, hồi đầy máu, chết sau mạng thứ 4.
8. Đông cứng 1,5s; làm chậm −40% trong 3s.

Test tay: chơi trọn 1 đợt; đứng yên 30s xem quái mạnh lên; đánh trùm đủ 4 mạng.

## 15. Rủi ro

| Rủi ro | Cách né |
|---|---|
| Trùm 4 mạng × máu đầy quá dài | Chia đều máu mỗi mạng (mục 9) |
| File trắng 8×4 khác 3 màu kia | Xử lý riêng, không dùng chung tham số |
| Tinh nhuệ pose dính nhau | Cắt connected-component, xem từng frame |
| `GameScene` 2,1 MB tách tay dễ sai | Viết tool tách |
| Sửa `EnemySpawner` phá hệ wave đã test | Chạy lại `CombatRegression` |
| `Debug.Log` mỗi lần trừ máu spam Console | Gỡ khỏi `EnemyHealth.TakeDamage` |

## 16. Ngoài phạm vi

Không sửa hệ súng / `GunSkills` / `GunSkillTest`. Không đổi art Player, map, súng. Không làm HUD, menu, pause, item.
