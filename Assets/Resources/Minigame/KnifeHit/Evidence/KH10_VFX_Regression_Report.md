# KH10_VFX Regression Summary

- Result: **PASS — 885 assertions/results, 0 FAIL, 0 SKIP** in Unity Editor 6000.3.25f1 Play Mode.
- Build Foundation: PASS. Validate Foundation: PASS. Runtime Error/Exception/Assert logs: none captured.
- VFX checks: module URP transparent particle shader/material, circular-alpha texture, subtle throw and impact counts/sizes/lifetimes, sorting, shrink/fade and cleanup all PASS.
- Manual Game View: a mouse throw succeeded (counter 8→7; attached 1/8) and the square blob did not persist at/after impact. The transient burst was too short for a still screenshot.
- Performance: collision query mean 0.046–0.153 ms over the 2/5/10 knife × 15/30/60 units/s matrix; slowest observed sample 0.3674 ms. Editor-only timing; GC/player-build FPS not measured.
- Scope: only the KnifeHit scene/module was edited for this task; unrelated working tree changes were preserved. The prior `KH10_*` evidence set remains intact.

See `KH10_VFX_Automated_Test_Report.md`, Edit/Play XML, and Performance CSV for detail.
