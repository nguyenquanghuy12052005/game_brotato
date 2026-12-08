# KH10 Regression Summary

- Unity: 6000.3.25f1; branch: `feature/minigame-knife-hit`; Batch Mode exit code: 0.
- Full suite: **881 PASS, 0 FAIL, 0 SKIP**. See `KH10_Automated_Test_Report.md` for every recorded check.
- Saved scene initialization checks Inspector references, camera, required hierarchy, no Missing Script and no duplicate required objects. Build Foundation also passed its structural validation.
- Edit Mode XML: 7/7 suites passed. Play Mode XML: 16/16 suites passed. Production collision, attachment, game states, Retry (including 20 cycles), feedback lifecycle, input binding setup, seeded balance simulation and performance matrix were exercised.
- No Unity runtime Error, Exception or Assert was captured. Startup contained licensing/network handshake warnings; they did not prevent script compilation or test completion.
- Input caveat: Mouse/Space bindings and deduplication are automated, but no headless end-to-end device input claim. Prior manual evidence is listed in `CHECKPOINT.md`. Audio playback was called in headless Play Mode; speaker quality remains unjudged.
- Performance is an Editor microbenchmark: collision mean 0.044–0.152 ms across 2/5/10 knives × 15/30/60 units/s; worst cell maximum 0.315 ms. GC and player-build FPS were not measured.
- KH-09 seeded cadence simulation: 16/24 wins (67%), mean/median successful duration 7.48/7.45 s. Simulation is not a human study; baseline config retained.
- Evidence files: automated report, Edit/Play XML and performance CSV. Raw Unity startup log and runner session remain in ignored `Temp/`.
