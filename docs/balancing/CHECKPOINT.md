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
