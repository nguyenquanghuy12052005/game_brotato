# KH10_POLISH_01 Regression Summary

Automated suites cover the saved scene, runtime success/defeat/attachment/victory/retry, feedback lifecycle, reverse and boundary rotation, input bindings, cleanup, sprite geometry and swept collision. See `KH10_POLISH_01_Automated_Test_Report.md` for per-assertion output.

User-reported manual result: 12/12 PASS for KH-04-FIX-01. Automated and manual evidence are kept separate.

## KH-10-POLISH-01 Visual verification

- Branch: `feature/minigame-knife-hit`
- Unity: `6000.3.25f1`
- Build Foundation: PASS; Validate Foundation: PASS
- Regression: 941 PASS / 0 FAIL / 0 SKIP; runtime Unity errors: 0
- Direct input: mouse-left and Space each successfully threw/attached a knife in Game View.
- Ready screenshot: `KH10_POLISH_01_Ready_00.png` (8 remaining, 0/8, no green bar)
- Playing screenshot: `KH10_POLISH_01_Playing_01.png` (7 remaining, 1/8, knife visibly attached)
- Shared knife visual scale: 0.45; sprite remains 46×189 at PPU100/Point. Existing collision capsule geometry derives from the same sprite and scale; embed depth remains 0.1.
- HUD keeps both counters and the mouse/Space prompt. Progress bar was a visual-only duplicate and is removed from controller wiring.
- Victory, Defeat, Retry after either result, real swept collisions, 20 reset cycles and 8/8 Victory passed automated Play Mode regression. Full manual victory/defeat/retry was not repeated in this polish pass.
- Performance: 2/5/10 knives at 15/30/60 units/s, 40 samples/cell; mean 0.046–0.153ms, observed max 0.312ms. Editor timing only; no GC/player-build frame profile.
