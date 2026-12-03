# TASK-03 checkpoint

Ngày cập nhật: 2026-12-03. Nhánh `codex/task-03-combat-balance`; chưa merge.

## Đã hoàn thành

- `CombatBalanceTest.unity` là bản sao cô lập của `Gameplay.unity` (`eb0c0e54`). Ba scene Gameplay, GameScene và Magical chưa sửa.
- CSV đòn thường baseline/đề xuất: 120 mẫu Melee và 312 mẫu Gun/Mage mỗi cấu hình. CSV Q/E/R: 81 mẫu Melee và 189 mẫu Gun/Mage mỗi cấu hình. Các phép chạy hợp lệ đều qua Play Mode và Console không có lỗi.
- Cooldown R Gun đã đo bổ sung bằng `GunHexcoreUltimate.CooldownLeft` và `TornadoRechargeLeft`: Lốc lửa 12 giây, Pháo đài cơ động 7 giây; baseline và đề xuất giống nhau (`10902800`).
- Các commit bằng chứng gần nhất: `c55732ef`, `159c3f5c`, `b30264f4`, `803359c7`, `10902800`. Báo cáo tiến độ nằm trong `BALANCING_STATE.md`.
- Hai Ultimate còn thiếu đã đo ở `af352e74`. Công cụ Play Mode và cấu hình thử nghiệm đã commit `28cedbe5`; hunk sát thương Hỏa thử nghiệm đã commit riêng `0c4170be`. Hunk null guard của thành viên khác vẫn chưa stage.
- Mage regression trong `Magical.unity` đã PASS toàn bộ sau khi cập nhật chính test harness; log bền vững `docs/balancing/evidence/MageRegression_Task03.txt`.

## Đã chốt TASK-03

- Bảng trước/sau 11 nhánh, Q/E/R, HP/speed, giới hạn cooldown R CSV cũ, PASS/FAIL/Needs verification đã cập nhật trong `BALANCING_STATE.md`.
- Combat Regression PASS 120 phép kiểm (`8cf3d103`); Mage Regression PASS. Compile Editor không lỗi. TASK-03 dừng tại báo cáo, không chuyển TASK-04.

## Giữ nguyên

- Thay đổi chưa commit của thành viên khác: `Packages/packages-lock.json`, `ProjectSettings/ProjectVersion.txt`, `docs/STATE.md` và hunk null guard trong `MageCombat.cs`. `docs/STATE.md` có conflict markers sẵn; không ghi đè.
- Unity MCP không khả dụng; dùng Editor/Play Mode trực tiếp. Chưa kiểm chứng khả năng sống sót trước áp lực wave, tỉ lệ thắng, Boss/Elite hoặc tích hợp GameScene.

- Combat Regression GameScene: PASS 120 phép kiểm, ALL CHECKS PASSED; sửa test harness theo 4 map × 1 wave, prefab nâu cụ thể, bỏ quái đã chết đang chờ Destroy và HP hồi khi sang map. Log: `docs/balancing/evidence/CombatRegression_Task03.txt`. Không sửa scene/prefab.

## TASK-03B checkpoint (2026-12-03)

### Micro-task 03B.02/03 — anomalies đã đo lại

- Unity MCP không có trong tool list; Unity Editor 6000.3.25f1 được dùng trực tiếp. `CombatBalanceTest.unity` ở Play Mode cho từng focused run; Console 0 error/0 warning khi hoàn tất.
- Đã xác định runner cũ không gán `EnemyController.target` cho actor test. Scene target mặc định là Player Transform fileID 230617485, khác actor Melee. Runner Editor-only hiện gán target actor đúng cho Gun/Melee/Mage, chỉ lọc moving/level/HP cần thiết và ghi khoảng cách đầu/cuối.
- QiSwordsman: baseline và proposed đều 20/20 kill trên moving targets; CSV focused + log ở `CombatAnomalyInvestigation_Task03B_Qi_Light.txt`. Anomaly cũ là lỗi harness; không sửa gameplay.
- Mage Light: baseline L4 0/2, L15 1/2; proposed L4 0/2, L15 0/2 với 100HP, aim cố định ở 7 units. Bia rời vùng cố định rồi tiến về Mage; đây là hạn chế điều kiện aim chưa tracking, chưa đủ căn cứ chỉnh damage.
- Các CSV `CombatBalance_baseline_focused_QiSwordsman_melee_INTERRUPTED.csv` và `CombatBalance_baseline_skills.csv` chứa run bị ngắt/không đủ dữ liệu; giữ nguyên nhưng không dùng làm kết quả hợp lệ.

### Còn lại

- TASK-03B.04: thêm config C test-only và chạy mẫu đại diện L15/28/40/50, so baseline/B/C.
- TASK-03B.05: runner nhiều mục tiêu 3/5/8/12 (DPS/kills/sống sót/AoE/khống chế/hút máu/QER) trong CombatBalanceTest cô lập.
- TASK-03B.06: truy nguồn cảnh báo Animator inactive và xác minh có/không ảnh hưởng damage timing; chưa kết luận.
- TASK-03B.07: compile, regression liên quan, cập nhật báo cáo/checkpoint, commit micro-task đã kiểm chứng.

### Git

- Nhánh `codex/task-03-combat-balance`; các commit Task03 trước đó vẫn là `8cf3d103` và `0cf88090`.
- Micro-task 03B.02/03 đã commit: `6c4c3e29` (`test(balance): correct focused moving target measurements`). Không stage: `MageCombat.cs`, `packages-lock.json`, `ProjectVersion.txt`, `docs/STATE.md` (thay đổi thành viên khác); `CombatBalance_baseline_skills.csv` vẫn là CSV interrupted chưa stage.
