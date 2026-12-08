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

KH-05 commit: `ee8a0682` (`feat(knife-hit): complete game states and retry`).

## KH-06 — PIXEL ART

Đã thêm ba sprite fantasy pixel art nguyên bản: dagger 46×189, log target 256×256 và background 1920×1080. Builder áp dụng Sprite/Single, PPU 100, Point Filter, không nén/không mipmap; chỉ thay placeholder đã biết. Target radius/collision và dagger bounds được kiểm tra trong regression. KH06: 818 PASS/0 FAIL/0 SKIP; performance mean 0.044–0.159 ms trong editor, GC chưa đo. Hình ảnh và ném chuột đã quan sát trực tiếp trong Unity.

Commit: `1524e5f1` (`art(knife-hit): add fantasy pixel art assets`).

## KH-07 — UI/UX (VERIFIED)

Đã tăng độ rõ HUD, progress và hướng dẫn; thêm EventSystem dùng Input System UI module. Physical mouse đã hoàn tất 8/8 và hiển thị Victory; một lượt khác va chạm ở 7/8 và hiển thị Defeat. Click Retry thật trở về Ready với 8 dao, bộ đếm 0/8 và không phát sinh lần ném ngoài ý muốn. Đã sửa bố cục overlay/card/nút và thêm fallback hit-test giới hạn trong RectTransform nút. Full regression sau compile: 819 PASS/0 FAIL/0 SKIP; Build Foundation/Validate Foundation PASS. Ảnh: `Evidence/KH07_Physical_Retry.png`.

## KH-08 — FEEDBACK (VERIFIED)

Đã thêm component `KnifeHitFeedback`: VFX hạt ngắn cho throw/embed/collision/Victory, animation card kết quả bằng unscaled time và năm WAV tự tạo cho throw/embed/clash/victory/defeat. Không tham gia collision. Builder gắn riêng AudioSource 2D, clip và root VFX; validation PASS. Full regression 830 PASS/0 FAIL/0 SKIP; gồm PlayOneShot lifecycle, burst, animation, dọn hạt và disable/re-enable listener. Headless test kiểm tra AudioSource hoạt động; chất lượng âm thanh qua loa thật chưa được đánh giá. Evidence `Evidence/KH08_*`.

KH-08 commit: `cc1c1281` (`feat(knife-hit): add animation visual and audio feedback`).

## KH-09 — BALANCING (verified; baseline retained)

Baseline 8 required / 2 initial / 90°/s / 15 units/s / 0.2s giữ nguyên. Mô phỏng seeded 24 lượt dùng production controller, projectile, swept collision, attachment và Retry, với nhịp phản ứng 0.45–1.35 giây: 16/24 thắng (67%), thời lượng trung bình lượt thắng 7.48 giây, median 7.45 giây. Có đủ cả thắng/thua; mỗi lượt có đúng một RunResult và Retry trả về hai dao ban đầu. Đây là mô phỏng phản ứng nhanh, không đại diện nghiên cứu người chơi; thời lượng ngắn hơn mốc tham khảo 10–25 giây. Hai lượt chơi chuột thủ công trước đó gồm một Victory 8/8 và một Defeat 7/8. Với trò chơi chuyển tiếp và dữ liệu còn ít, chưa có cơ sở đủ mạnh để chỉnh cooldown/speed. Nếu 10 giây trở thành yêu cầu tối thiểu, cần thêm kiểm thử người chơi trước khi tăng cooldown.

Full regression KH09: 881 PASS/0 FAIL/0 SKIP. Performance collision query ở 2/5/10 dao và 15/30/60 units/s cho mean khoảng 0.044–0.148 ms; GC và player-build FPS chưa đo. Evidence `Evidence/KH09_*`.

KH-09 commit: `c06fbef3` (`balance(knife-hit): tune standalone minigame`).

## KH-10 — FINAL VERIFICATION (verified)

Unity 6000.3.25f1 Batch Mode trên scene đã lưu: **881 PASS/0 FAIL/0 SKIP**, process exit 0. Editor runner compile/load PASS, Build Foundation PASS; test scene wiring/config/prefab/camera/hierarchy/missing scripts/duplicates và chạy production Play Mode cho throw/swept collision/attachment/Defeat/Victory/Retry, 20 reset cycles, event uniqueness, reverse/boundary rotation, tốc độ projectile cao, feedback/audio/effect lifecycle, seeded balance simulation và performance. Không ghi nhận runtime Error/Exception/Assert.

Input: runner kiểm tra binding Mouse/Space và callback deduplication nhưng không phát input end-to-end trong headless Batch. KH-03 có báo cáo manual 15/15 bao gồm Mouse/Space; KH-07 Computer Use trực tiếp kiểm chứng ném chuột, Victory, Defeat và Retry từ Defeat. Không test Space bằng Computer Use trong KH-10. AudioSource playback chạy trong Play Mode, chưa đánh giá chất lượng loa thật.

Performance: collision mean 0.044–0.152 ms ở ma trận 2/5/10 dao và 15/30/60 units/s; worst cell maximum 0.315 ms. Editor-only microbenchmark; GC, FPS và player-build chưa đo. Simulation không thay thế nghiên cứu người chơi. Startup log có warning licensing/network handshake, trong khi compilation và test runner vẫn hoàn tất thành công.

Evidence `Evidence/KH10_*` gồm assertion report, Edit/Play XML, performance CSV và regression summary.

KH-10 commit: `6bbdb9dd` (`test(knife-hit): verify complete standalone minigame`).


## KH-10-FIX — PARTICLE RENDERING (verified)

Nguyên nhân ô vuông vàng là material `Sprites/Default` không có texture alpha; particle quad bị vẽ đặc và burst cũ quá lớn. Builder nay tạo sprite hạt trắng tròn alpha 16×16 (`Sprites/ParticleSpark.png`, Point/Clamp) và material `Materials/KnifeHitParticles.mat` dùng URP Particles/Unlit với alpha blending trong suốt. `KnifeHitFeedback` gán material này cho burst; giảm throw còn 3 hạt / 0.08 unit / 0.09s, impact 6 / 0.11 / 0.14s, clash 7 / 0.12 / 0.16s, victory 14 / 0.16 / 0.24s. Hạt co và fade, sorting order 12. Không sửa logic collision/gameplay.

Editor 6000.3.25f1: compile sau Assets → Refresh thành công; Build Foundation PASS; Validate Foundation PASS. Regression chạy ngay trong Editor, kết quả **885 PASS / 0 FAIL / 0 SKIP**; kiểm tra scene wiring, material URP/blend, texture alpha góc/tâm, burst count/size/lifetime/sorting/fade, lifecycle và toàn bộ suite gameplay trước đó. Không bắt được runtime Error/Exception/Assert. Thử chuột thật trong Game View: ném thành công, số dao còn 7 và đã cắm 1/8; sau va chạm không còn ô vuông magenta/vàng. Burst dưới 0.24 giây nên không giữ được frame thoáng qua bằng screenshot API; hình sprite alpha và thông số burst được xác nhận bằng test tự động. Editor đã về Edit Mode.

Scene chỉ đổi reference `KnifeHitFeedback.particleMaterial`. Object/component feedback liên quan: `KnifeHitController` + `KnifeHitFeedback`, `FeedbackVfxRoot`; burst tạo/hủy trong runtime, không có prefab riêng. Asset thay/thêm: material hạt, `ParticleSpark.png` và `.meta`. Builder và runner được giữ lại. Không tạo commit follow-up.

Evidence: `Evidence/KH10_VFX_Automated_Test_Report.md`, `Evidence/KH10_VFX_EditMode_Results.xml`, `Evidence/KH10_VFX_PlayMode_Results.xml`, `Evidence/KH10_VFX_Performance_Report.csv`, `Evidence/KH10_VFX_Regression_Report.md`. Bộ `KH10_*` gốc đã được khôi phục nguyên trạng.
## KH-10-POLISH-01 — Knife visibility and HUD (verified)

Unity Editor Build Foundation and Validate Foundation both PASS after raising the shared KnifeHit knife scale to 0.45 and removing the green throw progress bar. The bar was UI-only and duplicated `Đã cắm`; it is no longer a Controller field or required inspector reference. HUD counters and mouse/Space instruction remain. The builder safely removes only the generated Image-only bar and hides, rather than destroys, customized legacy content.

Dagger import stays 100 PPU/Point with the existing 46×189 sprite rect and pivot. Preview, projectile prefab, initial knives and attached knives share Config.EmbeddedKnifeScale=0.45; only known defaults `.28` and `.18` were migrated. Tip-derived blade/capsule geometry scales with the same transforms, embed depth remains 0.1, target radius 1.28, and the 8 required / 2 initial knives and gameplay values remain unchanged. Regression tests exercised scale-aware sweeps, spacing/attachment geometry and eight successful real collision throws to Victory.

Full Editor regression: **941 PASS / 0 FAIL / 0 SKIP**, with 0 runtime Error/Exception/Assert. It covers actual saved scene, HUD references, missing scripts/duplicates, Victory/Defeat/Retry, 20 reset cycles and collision. Direct Game View Mouse and Space throws both advanced successful attachment state. Screenshots `Evidence/KH10_POLISH_01_Ready_00.png` and `Evidence/KH10_POLISH_01_Playing_01.png` show the clean HUD and larger dagger. Visual screenshots are 522×294 Game View captures at 16:9. Automated end-to-end injected mouse/keyboard testing remains unverified; manual input was tested directly in Editor.

Performance Editor microbenchmark: mean collision time 0.046–0.153 ms over 2/5/10 embedded knives at 15/30/60 units/s; maximum sample 0.312 ms. GC allocation and player-build FPS were not measured. Evidence reports: `Evidence/KH10_POLISH_01_Automated_Test_Report.md`, `Evidence/KH10_POLISH_01_EditMode_Results.xml`, `Evidence/KH10_POLISH_01_PlayMode_Results.xml`, `Evidence/KH10_POLISH_01_Performance_Report.csv`, `Evidence/KH10_POLISH_01_Regression_Report.md`.
