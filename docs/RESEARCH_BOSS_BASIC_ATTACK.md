# Research — mỗi trùm có đúng một "đòn thường" = skill 1 dùng nhiều nhất

Mục tiêu: xác định **skill 1 của từng trùm có thật sự là đòn dùng nhiều nhất** hay chỉ là
"được kiểm tra trước". Kết luận dưới đây dựa trên **source hiện tại trong working tree**
(không phải HEAD) và **giá trị đã serialize trong prefab**, rồi kiểm chứng lại bằng
mô phỏng sự kiện rời rạc theo đúng chuỗi ưu tiên trong `Update()`.

Trạng thái repo lúc khảo sát: `SkeletonBossAI.cs` 281 dòng, `LavaGolemBossAI.cs` 335 dòng,
`YetiBossAI.cs` 311 dòng; prefab Skeleton 261 dòng, Golem 262 dòng, Yeti 264 dòng.

## 1. Cơ chế chọn chiêu (giống nhau ở cả 3 trùm)

- Mỗi chiêu có mốc hồi riêng `next*`, đặt bằng `Time.time + cooldown` **ngay lúc bắt đầu**
  thi triển, không phải lúc kết thúc.
- `busy` chặn chọn chiêu mới trong lúc đang thi triển.
- `Update()` kiểm tra theo **thứ tự cố định**; nhánh nào thoả trước thì `return` → thắng.

Suy ra quy tắc quyết định tần suất:

> share(skill) ≈ hàm của **thời gian chu kỳ `cd + busy`** *và* **vị trí trong chuỗi ưu tiên**
> *và* **các cổng điều kiện** (khoảng cách / máu).

Chuỗi ưu tiên một mình **không đủ** để bảo đảm "nhiều nhất": một chiêu đứng đầu chuỗi nhưng
bị cổng khoảng cách khoá thì tần suất bằng **0**. Đây chính là rủi ro của Golem.

## 2. Giá trị thực tế (prefab thắng initializer trong C#)

| Trùm | Skill 1 | Skill 2 | Skill 3 |
|---|---|---|---|
| Skeleton | Dash **3s** | SpinSlash 10s | Roar 14s |
| LavaGolem | ConeFire **3s** | Heal 15s | ThrowFireball 6s |
| Yeti | Throw **3s** (gần) / **3s** (xa) | Freeze 12s | Blizzard 20s |

Nguồn: [SkeletonBoss.prefab:252–254](../Assets/Prefabs/Enemy/Boss/Skeleton/SkeletonBoss.prefab#L252-L254),
[LavaGolemBoss.prefab:248–253](../Assets/Prefabs/Enemy/Boss/LavaGolem/LavaGolemBoss.prefab#L248-L253),
[YetiBoss.prefab:246–251](../Assets/Prefabs/Enemy/Boss/Yeti/YetiBoss.prefab#L246-L251).

Lưu ý: comment/initializer trong C# và prefab **đã đồng bộ** ở lần sửa này
(`dashCooldown = 3f` ở [SkeletonBossAI.cs:33](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L33),
`coneCooldown = 3f` ở [LavaGolemBossAI.cs:23](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L23)).
Trước đó prefab còn giữ 8s và 4s — nếu ai đó revert prefab mà không đọc code, "đòn thường"
sẽ mất tính chất nhiều nhất. **Prefab là nguồn sự thật runtime.**

## 3. Kiểm chứng định lượng (mô phỏng theo đúng chuỗi ưu tiên)

Mô phỏng 300 giây tiếp xúc liên tục, bước 0.01s, áp đúng thứ tự kiểm tra trong `Update()`.
Cột "casts" = tổng số lần tung chiêu trong 300s.

### Skeleton — `approachRange 4`, `spinRadius 2.2`

Chuỗi: Dash (không cổng) → Spin (`distance <= spinRadius`) → Roar (không cổng).
Nguồn: [SkeletonBossAI.cs:143–158](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L143-L158).

| Kịch bản | casts | Dash | Spin | Roar |
|---|---|---|---|---|
| Trong tầm, `d <= 2.2` (cổng spin mở) | 150 | **98 (65.3%)** | 30 (20.0%) | 22 (14.7%) |
| Trong tầm, `d ∈ (2.2, 4]` (cổng spin khoá) | 119 | **97 (81.5%)** | 0 (0%) | 22 (18.5%) |
| `d > approachRange 4` | — | **0** | 0 | 0 |

→ Dash **là** đòn nhiều nhất, và cấu trúc đã đủ chắc: dash vừa đứng đầu chuỗi vừa có chu kỳ
ngắn nhất (`3 + 0.25 = 3.25s` so với `10 + 0.8 = 10.8s` và `14 + 1.25 = 15.25s`, tức chậm hơn
**3.3×** và **4.7×**). Không cần chỉnh cooldown thêm.

### LavaGolem — `coneLength 8`

Chuỗi: Heal (`hp <= 60%`, mỗi mạng 1 lần) → Cone (`distance <= coneLength`) → Throw.
Nguồn: [LavaGolemBossAI.cs:134–151](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L134-L151).

| Kịch bản | casts | Cone | Heal | Throw |
|---|---|---|---|---|
| Player trong nón `d <= 8` | 150 | **100 (66.7%)** | 0 (0%) | 50 (33.3%) |
| Player kiting `d > 8` | 50 | **0 (0%)** | 0 (0%) | 50 (**100%**) |
| Máu < 60% rồi vào nón | 151 | **100 (66.2%)** | 1 (0.7%) | 50 (33.1%) |

→ **Đây là xung đột thật.** Skill 1 đứng đầu chuỗi nhưng bị **cổng tung chiêu** khoá cứng.
Nếu Player giữ khoảng cách, "đòn thường" không bao giờ xuất hiện và Throw chiếm 100%.
Lưu ý: hạ cooldown **không cứu được** — đã thử `coneCooldown` 3 / 2.5 / 2 khi kiting, kết quả
vẫn Cone = 0%.

### Yeti — `throwRange 9`

Chuỗi: Throw (không cổng) → Freeze (không cổng) → Blizzard (không cổng).
Nguồn: [YetiBossAI.cs:130–147](../Assets/Scripts/Enemy/YetiBossAI.cs#L130-L147).

| Kịch bản | casts | Throw | Freeze | Blizzard |
|---|---|---|---|---|
| Mọi khoảng cách (không có cổng nào) | 137 | **97 (70.8%)** | 25 (18.2%) | 15 (10.9%) |

→ Throw **là** đòn nhiều nhất, cấu trúc đã đủ chắc (nhanh hơn Freeze **3.4×**, Blizzard **5.6×**).

## 4. Xung đột và điểm cần biết

1. **Golem — cổng khoảng cách chặn skill 1.** [LavaGolemBossAI.cs:141](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L141)
   là `distance <= coneLength && Time.time >= nextCone`. Đây là **điều kiện để được tung**,
   khác với điều kiện **để gây sát thương** ở [dòng 180–183](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L180-L183)
   (`toPlayer.magnitude <= coneLength`). Hai thứ đang bị gộp làm một.
2. **Skeleton — `approachRange` chặn cả 3 chiêu.** [Dòng 137–141](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L136-L141):
   `distance > approachRange` thì chỉ `Play(WalkState)` và `return`, nên ngoài 4 unit không chiêu
   nào chạy — kể cả Dash, vốn là chiêu **để áp sát**. Tần suất tương đối không sai, nhưng
   Dash bị cấm đúng lúc nó hữu ích nhất.
3. **Yeti — `farThrowCooldown` là logic chết trên thực tế.** [Dòng 132](../Assets/Scripts/Enemy/YetiBossAI.cs#L132)
   chọn `distance > throwRange ? farThrowCooldown : throwCooldown`, nhưng prefab lưu **cả hai đều 3**
   ([YetiBoss.prefab:248–249](../Assets/Prefabs/Enemy/Boss/Yeti/YetiBoss.prefab#L248-L249)).
   Nhánh ba ngôi tương đương một hằng số; `throwRange` chỉ còn để chọn giữa hai số bằng nhau.
4. **Golem — `Heal` chen lên đầu chuỗi.** [Dòng 134–139](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L130-L139)
   đứng **trước** Cone, nên mỗi mạng có đúng 1 lần Heal "cướp lượt". Tác động đo được rất nhỏ
   (0.7%), không đủ làm Cone mất vị trí — nhưng nó là lí do Cone không thể đạt 100%.
5. **Bố cục khai báo lộn xộn ở Skeleton.** `meleeRange` nằm **sau** `Awake()` và sau các
   `private` field ([dòng 64–66](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L64-L66)), tách khỏi
   khối `[Header]` phía trên. Tooltip của nó ghi **"Khoảng cách Golem dừng lại"** — copy-paste
   từ Golem sang, sai tên trùm.
6. **`currentState` không reset cuối coroutine ở Skeleton.** `SpinSlash`/`Roar`/`Dash`
   ([162–253](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L162-L253)) không đặt `currentState = 0`
   như Golem/Yeti vẫn làm. Hiện chưa gây lỗi vì mỗi lần `Play` đều so sánh state khác, nhưng
   không nhất quán giữa 3 script.

## 5. Trường/khai báo chết (đã quét tự động theo số lần tham chiếu thực)

### LavaGolemBossAI.cs
| Trường | Dòng | Tình trạng |
|---|---|---|
| `throwRange` | [25](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L25) | **Chết** — 0 tham chiếu code; chỉ xuất hiện trong comment [dòng 97](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L97) |
| `throwDamage` | [31](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L31) | **Chết** — 0 tham chiếu; `GolemFireball` tự có `impactDamage`/`smallDamage`/`poolDamage` ([GolemFireball.cs:12–15](../Assets/Scripts/Enemy/GolemFireball.cs#L12-L15)) |
| `body` | [58](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L58) | **Chết** — chỉ được gán ở [dòng 82](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L82), không đọc lại (Golem không dùng `MovePosition`) |
| `chaseRange` | [LavaGolemBoss.prefab:246](../Assets/Prefabs/Enemy/Boss/LavaGolem/LavaGolemBoss.prefab#L246) | **Dữ liệu serialize mồ côi** — không có field nào trong C# tên `chaseRange` (0 xuất hiện) |
| `stopAt` / `stillWalking` | [127–128](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L127-L128) | Chỉ dùng để chọn Walk/Idle; OK, không chết |

### YetiBossAI.cs
| Trường / method | Dòng | Tình trạng |
|---|---|---|
| `snowflakeVfx` | [54](../Assets/Scripts/Enemy/YetiBossAI.cs#L54) | **Chết** — 0 tham chiếu code, nhưng prefab vẫn gán sprite ([YetiBoss.prefab:263](../Assets/Prefabs/Enemy/Boss/Yeti/YetiBoss.prefab#L263)) |
| `vfxDuration` | [55](../Assets/Scripts/Enemy/YetiBossAI.cs#L55) | **Chết theo** — chỉ đọc bên trong `ShowVfx`, mà `ShowVfx` không được gọi |
| `ShowVfx(...)` | [302–310](../Assets/Scripts/Enemy/YetiBossAI.cs#L302-L310) | **Method chết** — không có call site nào |
| `farThrowCooldown` | [27](../Assets/Scripts/Enemy/YetiBossAI.cs#L27) | Sống nhưng **vô nghĩa** — luôn bằng `throwCooldown` |

### SkeletonBossAI.cs
| Trường | Dòng | Tình trạng |
|---|---|---|
| `meleeDamage`, `meleeCooldown` | — | **Đã xoá đúng** ở working tree (xác nhận qua diff prefab `-  meleeDamage` / `-  meleeCooldown`) |
| `meleeRange` | [66](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L66) | **Còn sống** — dùng ở [99](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L99) (`SetStopDistance`) và [160](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L160) (Walk/Idle). Không phải dead code, **nhưng tên sai nghĩa**: đây là *khoảng cách dừng/mốc Walk-Idle*, không phải tầm chém (không còn đòn chém) |
| `AttackState` hash | — | **Đã xoá đúng** (0 xuất hiện) — khớp việc bỏ `MeleeAttack()` |

Xác nhận Skeleton không còn đường chém thường: `IEnumerator MeleeAttack` và `nextMelee` đã biến
mất, `EnemyMeleeAttack` bị tắt ở [dòng 88–89](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L88-L89)
để không ghi đè animation chiêu.

## 6. Đề xuất chính xác để skill 1 **chắc chắn** nhiều nhất

### Skeleton — không cần đổi số, chỉ nên nới cổng
Dash đã 65–82%. Điểm cần sửa là ngữ nghĩa: cho Dash dùng được ngoài `approachRange` vì nó
là chiêu áp sát. Cách nhỏ nhất: chuyển khối [137–141](../Assets/Scripts/Enemy/SkeletonBossAI.cs#L136-L141)
xuống **dưới** nhánh Dash, để ngoài 4 unit vẫn được lướt. Không nên hạ `dashCooldown` thêm —
3s đã đủ, hạ nữa chỉ tăng burst sát thương.

### LavaGolem — bỏ cổng tung chiêu ở dòng 141 (bắt buộc)
Đổi `if (distance <= coneLength && Time.time >= nextCone)` thành `if (Time.time >= nextCone)`.
Điều kiện trúng đạn đã được kiểm riêng ở [dòng 180–183](../Assets/Scripts/Enemy/LavaGolemBossAI.cs#L180-L183),
nên vẫn giữ đúng "chỉ trúng khi Player trong nón". Kết quả mô phỏng:

| Cấu hình | Cone share (kiting) |
|---|---|
| Hiện tại (có cổng) | **0%** |
| Bỏ cổng, cone 3 / throw 6 | **66.7%** |
| Bỏ cổng, cone 3 / throw 8 | 72.0% |
| Bỏ cổng, cone 3 / throw 10 | 75.8% |
| Bỏ cổng, cone 2 / throw 8 | 79.8% |

Khuyến nghị: **bỏ cổng** + nâng `throwCooldown` 6 → 8 (prefab [dòng 250](../Assets/Prefabs/Enemy/Boss/LavaGolem/LavaGolemBoss.prefab#L250))
để có 72% kể cả khi Player chạy xa. Nếu muốn chắc hơn nữa, `coneCooldown` 3 → 2.5 và
`throwCooldown` 8 → 10 cho ~80%. Không cần đổi `healThreshold`.

### Yeti — không cần đổi số
70.8% đã đủ. Chỉ nên dọn `snowflakeVfx`/`ShowVfx`/`vfxDuration`, và quyết định dứt điểm
`farThrowCooldown`: hoặc **xoá field + nhánh ba ngôi** (vì trùng giá trị), hoặc **đặt khác đi**
(nếu muốn ném xa chậm hơn thật). Hiện trạng "hai field, một giá trị" là nợ kỹ thuật gây nhầm.

### Bảo đảm cấu trúc (áp cho cả 3)
Điều kiện đủ để skill 1 luôn nhiều nhất, giữ được bằng đúng 2 việc:
1. Skill 1 **đứng đầu** chuỗi kiểm tra trong `Update()` (đang đúng ở cả 3).
2. Skill 1 có **chu kỳ `cd + busy` nhỏ nhất** (đang đúng ở cả 3).
3. **Không** đặt cổng điều kiện lên skill 1 mà các chiêu sau không có (Golem đang vi phạm).

Nếu thoả cả 3, khi skill 1 vừa hồi xong nó luôn được chọn trước, nên số lần tung của nó
≥ `thời_gian / (cd₁ + busy₁)`, trong khi chiêu khác chỉ chen được vào đúng khoảng skill 1
đang hồi. Tỉ lệ này không phụ thuộc vị trí Player.

## 7. Kiểm tra đã chạy
- Đọc source hiện tại (281/335/311 dòng) + giá trị serialize trong 3 prefab; đối chiếu `git diff`
  để biết đâu là thay đổi của working tree.
- Quét tự động số tham chiếu từng `[SerializeField]` để liệt kê trường chết (bảng mục 5).
- Mô phỏng sự kiện rời rạc 300s × nhiều kịch bản khoảng cách/máu (mục 3, 4, 6).
- `python Tests/check_boss_basic_attack.py` → **PASS** (static check có sẵn của working tree).

**Chưa làm:** chưa chạy Play Mode, chưa biên dịch lại trong Unity. Mô phỏng giả định
Player luôn trong tầm và AI không bị gián đoạn bởi `EnemySteering`/tường/núi — thực tế tần suất
tuyệt đối sẽ thấp hơn, nhưng **thứ tự tương đối** chỉ phụ thuộc chuỗi ưu tiên + chu kỳ, nên
kết luận không đổi.
