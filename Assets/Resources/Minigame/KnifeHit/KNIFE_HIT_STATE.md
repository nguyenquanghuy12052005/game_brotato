# Knife Hit — trạng thái

## KH-02 — DONE

Người dùng đã trực tiếp chạy Unity Editor 6000.3.25f1 và xác nhận `BUILD FOUNDATION: PASS`, `VALIDATE FOUNDATION: PASS`; Console có 0 errors và Game View hiển thị bố cục prototype 16:9. Đã kiểm tra tĩnh scene serialization, config, prefab, sprites, `.meta` và các tham chiếu. Play Mode chưa chạy.

## KH-03 — DONE

Người dùng đã trực tiếp xác nhận 15/15 acceptance KH-03 trong Unity 6000.3.25f1: compile, Setup/Validate, xoay mục tiêu và dao cắm, chuột/Space, chặn giữ phím/spam, bay và dọn projectile, preview, ném lặp và thoát Play Mode sạch. Đây là kiểm thử thủ công của người dùng, không phải automation của Codex.

## KH-04 — DONE

Đã triển khai swept collision cho wood circle và ba phần hình học dao (handle/pommel, guard, blade), gồm chuyển động quay của target giữa frame. Dao trúng wood được gắn lại dưới `EmbeddedKnives` tại đúng tip/inset; va chạm với dao cũ hoặc mới dẫn đến Defeat mà không giảm lượt. Tám lần gắn đưa controller đến Victory; input bị khóa sau kết quả terminal.

KH-04-FIX-01 dùng `Sprite.rect`, pixel pivot, PPU và kiểm tra chéo `Sprite.bounds`, không yêu cầu pivot cố định. Automated Editor runner chạy Batch Mode Unity 6000.3.25f1: 548 PASS, 0 FAIL, 0 SKIP; compile/load và runtime Console sạch. Play Mode xác minh scene wiring, ném/gắn thật, collision/Defeat, Victory, quay thuận/ngược, high-speed 15/30/60 units/s, boundary angles, cooldown/result uniqueness và lifecycle cleanup. User manual evidence remains 12/12 PASS for KH-04-FIX-01.

Input caveat: virtual device events from the Editor cannot drive Player-mode InputActions in the headless run. The runner checks production binding paths and callback deduplication; gameplay collision runs invoke the production request handler, not success/failure methods. Thus the automated report makes no keyboard/mouse end-to-end claim. Separate user-reported KH-03 manual result is 15/15 PASS.

Performance: 40 collision-query samples for each of 2/5/10 embedded knives at 15/30/60 units/s; measured means were 0.056–0.197 ms in Batch Mode. GC allocation and player-build FPS were not measured. Evidence files are in `Evidence/`; see [CHECKPOINT.md](CHECKPOINT.md) for details and the KH-05–KH-12 test workflow.

## Git

- Branch `feature/minigame-knife-hit`.
- KH-02 commit riêng: `ac9241fa5420ee221736c28d5fc5996b594e3b4b` (`feat(knife-hit): add standalone module foundation`).
- KH-03: `0d00936542171b530d737af4fb938e102abe0c00` (`feat(knife-hit): add target rotation and knife throwing`), người dùng xác minh 15/15.
- KH-04 đã được commit riêng dưới message `feat(knife-hit): detect hits and attach knives`; chỉ stage thay đổi trong module Knife Hit và `.meta` tương ứng.
- Không stage công việc balancing hoặc ProjectSettings có sẵn.

## KH-05 — COMPLETE GAME LOOP (verified)

Đã hoàn thiện luồng Ready → Playing → Victory/Defeat → Retry → Ready. `ThrowResolved` là event từng lần ném; `KnifeHitRunResult`/`RunCompleted` cung cấp kết quả toàn lượt và phát đúng một lần. Kết thúc lượt khóa input/dừng target, hiện đúng panel; Retry dọn projectile/dao gắn trong lượt, trả config/count/góc target/hai dao ban đầu/cooldown/UI/input về trạng thái Ready. Listener Button được gắn và tháo theo lifecycle; Retry không phát yêu cầu ném.

Unity 6000.3.25f1 compile sau Assets → Refresh. Menu Build Foundation: PASS, scene có 27 GameObjects. Regression baseline + KH-05: **815 PASS, 0 FAIL, 0 SKIP**; gồm 20 chu kỳ Victory → Retry bằng collision thật và Defeat → Retry. Bằng chứng mới tại `Evidence/KH05_*`; evidence KH-04 gốc được giữ lại. Computer Use đã quan sát Unity/Game View và gửi input Space thủ công ở baseline; kiểm thử gameplay mới xác minh qua production Play Mode runner. Kiểm thử chuột/bàn phím end-to-end trong lượt mới vẫn Needs verification.

KH-05 commit: pending.

## KH-06 đến KH-10 — ĐANG THỰC HIỆN

Chưa đánh dấu hoàn tất trước khi có acceptance/evidence riêng cho art, UI, feedback, balancing và regression cuối.
