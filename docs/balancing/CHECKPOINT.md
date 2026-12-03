# TASK-03 checkpoint

Ngày cập nhật: 2026-12-03. Nhánh `codex/task-03-combat-balance`; chưa merge.

## Đã hoàn thành

- `CombatBalanceTest.unity` là bản sao cô lập của `Gameplay.unity` (`eb0c0e54`). Ba scene Gameplay, GameScene và Magical chưa sửa.
- CSV đòn thường baseline/đề xuất: 120 mẫu Melee và 312 mẫu Gun/Mage mỗi cấu hình. CSV Q/E/R: 81 mẫu Melee và 189 mẫu Gun/Mage mỗi cấu hình. Các phép chạy hợp lệ đều qua Play Mode và Console không có lỗi.
- Cooldown R Gun đã đo bổ sung bằng `GunHexcoreUltimate.CooldownLeft` và `TornadoRechargeLeft`: Lốc lửa 12 giây, Pháo đài cơ động 7 giây; baseline và đề xuất giống nhau (`10902800`).
- Các commit bằng chứng gần nhất: `c55732ef`, `159c3f5c`, `b30264f4`, `803359c7`, `10902800`. Báo cáo tiến độ nằm trong `BALANCING_STATE.md`.

## Đang làm

- Đã đo xong hai Ultimate Gun còn thiếu. Mưa thiên thạch và Lồng đạn Hexcore đều 5 giây, 6/6 cast mỗi chiêu/cấu hình. Bốn lựa chọn R Gun nay có dữ liệu cooldown Play Mode riêng.
- Chốt bảng so sánh từng nhánh, trạng thái PASS/FAIL/Needs verification, giới hạn CSV cũ và tiêu chí chưa đo.
- Commit công cụ đo và lớp cấu hình thử nghiệm. Riêng `MageCombat.cs` có thay đổi không liên quan của thành viên khác ở điều kiện `status != null`; chỉ stage hunk TASK-03.

## Giữ nguyên

- Thay đổi chưa commit của thành viên khác: `Packages/packages-lock.json`, `ProjectSettings/ProjectVersion.txt`, `docs/STATE.md` và hunk null guard trong `MageCombat.cs`. `docs/STATE.md` có conflict markers sẵn; không ghi đè.
- Unity MCP không khả dụng; dùng Editor/Play Mode trực tiếp. Chưa kiểm chứng khả năng sống sót trước áp lực wave, tỉ lệ thắng, Boss/Elite hoặc tích hợp GameScene.
