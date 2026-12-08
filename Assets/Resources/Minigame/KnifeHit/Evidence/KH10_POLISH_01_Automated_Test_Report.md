# Knife Hit Automated Regression Report

- Unity: 6000.3.25f1
- Git HEAD at run start: not supplied
- Result: PASS
- Passed assertions/results: 941
- Failed assertions/results: 0
- Runtime Console errors: none captured
- Play Mode: real Unity Editor Play Mode executed by the Editor-only regression runner. Projectile movement, swept collision, attachment, failure and victory ran through production components.
- Input: the production action's Space and mouse-left binding paths and its same-frame request deduplication are checked in Play Mode. The callback is invoked via reflection because Editor-injected virtual-device events do not reach Player-mode InputActions in this batch setup. Play Mode collision scenarios invoke the production controller request handler via reflection; keyboard/mouse end-to-end input is not verified here.
- Limitations: visual judgement and player-build FPS are not tested. GC allocations were not measured.
- Human evidence: user supplied 12/12 PASS for KH-04-FIX-01, recorded separately from this automated run.

## Results

| Suite | Check | Result | Detail |
|---|---|---|---|
| ENV | Editor method entered after script compilation | PASS | Unity Editor compilation completed sufficiently to load the test runner assembly. |
| ENV | Unity version | 6000.3.25f1 | ProjectVersion.txt is checked by the host command. |
| ENV | Git HEAD | not supplied | Branch feature/minigame-knife-hit |
| ASSERT | Runtime KnifeHitController assembly is available to the Editor test assembly | PASS |  |
| EDIT | Compile/load Editor regression runner | PASS |  |
| ASSERT | Pivot (0.00, 0.00) creates valid geometry:  | PASS |  |
| ASSERT | Pivot (0.00, 0.00) produces finite local tip/base coordinates | PASS |  |
| ASSERT | Pivot (23.00, 94.50) creates valid geometry:  | PASS |  |
| ASSERT | Pivot (23.00, 94.50) produces finite local tip/base coordinates | PASS |  |
| ASSERT | Pivot (23.00, 0.00) creates valid geometry:  | PASS |  |
| ASSERT | Pivot (23.00, 0.00) produces finite local tip/base coordinates | PASS |  |
| ASSERT | Pivot (11.50, 141.75) creates valid geometry:  | PASS |  |
| ASSERT | Pivot (11.50, 141.75) produces finite local tip/base coordinates | PASS |  |
| ASSERT | Physical part 0 is invariant for pivot case 1 | PASS |  |
| ASSERT | Physical part 1 is invariant for pivot case 1 | PASS |  |
| ASSERT | Physical part 2 is invariant for pivot case 1 | PASS |  |
| ASSERT | Physical part 0 is invariant for pivot case 2 | PASS |  |
| ASSERT | Physical part 1 is invariant for pivot case 2 | PASS |  |
| ASSERT | Physical part 2 is invariant for pivot case 2 | PASS |  |
| ASSERT | Physical part 0 is invariant for pivot case 3 | PASS |  |
| ASSERT | Physical part 1 is invariant for pivot case 3 | PASS |  |
| ASSERT | Physical part 2 is invariant for pivot case 3 | PASS |  |
| ASSERT | Center pivot pixel values normalize to (0.5, 0.5) | PASS |  |
| EDIT | Four pivot shapes and physical equivalence | PASS |  |
| ASSERT | Fantasy dagger sprite is loaded from the module | PASS |  |
| ASSERT | Fantasy dagger keeps the KH04 collision silhouette size at 100 PPU with Point filtering | PASS |  |
| ASSERT | Loaded Sprite rect/pivot/PPU/bounds validate:  | PASS |  |
| ASSERT | Sprite.bounds matches pixel pivot and pixels-per-unit conversion | PASS |  |
| ASSERT | Loaded knife tip local point is finite and above its handle base | PASS |  |
| ASSERT | Enchanted log sprite is square, 100 PPU and Point filtered | PASS |  |
| ASSERT | Enchanted log Sprite bounds match configured collision radius | PASS |  |
| EDIT | Sprite bounds conversion and production tip | PASS |  |
| ASSERT | A through-center segment returns the first lower boundary contact | PASS |  |
| ASSERT | A path outside the target circle is a miss | PASS |  |
| ASSERT | An exact tangent boundary is detected | PASS |  |
| ASSERT | A high-speed segment crossing the entire circle does not tunnel | PASS |  |
| EDIT | Wood sweep hit, miss, tangent and high-speed traversal | PASS |  |
| ASSERT | Swept blade detects a between-frame crossing with finite contact | PASS |  |
| ASSERT | Separated parallel blades remain a clear miss | PASS |  |
| ASSERT | Blade contact at configured combined radius/padding is detected | PASS |  |
| ASSERT | Production swept collision detects the incoming blade crossing the embedded knife handle | PASS |  |
| ASSERT | Production swept collision detects the incoming blade crossing the embedded knife guard | PASS |  |
| ASSERT | Production swept collision detects the incoming blade crossing the embedded knife blade | PASS |  |
| EDIT | Embedded handle/guard/blade sweep and clearance | PASS |  |
| ASSERT | Attachment geometry shape for pivot (0.00, 0.00) | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 0, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 45, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle -90, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 180, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 0, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 45, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle -90, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 180, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 0, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 45, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle -90, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 180, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 0, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 45, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle -90, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (0.00, 0.00), angle 180, scale 0.18 | PASS |  |
| ASSERT | Attachment geometry shape for pivot (23.00, 94.50) | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 0, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 45, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle -90, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 180, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 0, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 45, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle -90, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 180, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 0, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 45, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle -90, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 180, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 0, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 45, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle -90, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 94.50), angle 180, scale 0.18 | PASS |  |
| ASSERT | Attachment geometry shape for pivot (23.00, 0.00) | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 0, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 45, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle -90, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 180, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 0, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 45, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle -90, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 180, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 0, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 45, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle -90, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 180, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 0, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 45, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle -90, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (23.00, 0.00), angle 180, scale 0.18 | PASS |  |
| ASSERT | Attachment geometry shape for pivot (11.50, 141.75) | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 0, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 45, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle -90, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 180, scale 0.45 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 0, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 45, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle -90, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 180, scale 0.56 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 0, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 45, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle -90, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 180, scale 0.28 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 0, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 45, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle -90, scale 0.18 | PASS |  |
| ASSERT | Attachment tip/depth at pivot (11.50, 141.75), angle 180, scale 0.18 | PASS |  |
| EDIT | Pivot-aware attachment offsets, angles, scales and depth | PASS |  |
| ASSERT | Zero PPU is rejected | PASS |  |
| ASSERT | NaN rect dimensions are rejected | PASS |  |
| ASSERT | Infinite pivot is rejected | PASS |  |
| ASSERT | Zero contact normal uses deterministic upward fallback | PASS |  |
| EDIT | Reject invalid geometry inputs | PASS |  |
| ASSERT | The saved KnifeHit scene is active in Play Mode | PASS |  |
| ASSERT | Saved scene controller and Inspector references are valid | PASS |  |
| ASSERT | Saved scene counter initializes to eight throws | PASS |  |
| ASSERT | Saved scene contains exactly two initial embedded knives | PASS |  |
| ASSERT | Saved scene preview and projectile use the shared 0.45 knife visibility scale | PASS |  |
| ASSERT | Initial embedded knives use the same configured visual scale | PASS |  |
| ASSERT | HUD retains both counters and the mouse/Space instruction | PASS |  |
| ASSERT | HUD has no active duplicate throw progress bar | PASS |  |
| ASSERT | Saved KnifeHit camera is orthographic | PASS |  |
| ASSERT | Saved scene provides exactly one EventSystem with the Input System UI module | PASS |  |
| ASSERT | Saved scene has complete feedback references and all five module audio clips | PASS |  |
| ASSERT | Feedback AudioSource is local 2D and does not play on scene load | PASS |  |
| ASSERT | Saved scene has no Missing Script components | PASS |  |
| ASSERT | Required Knife Hit hierarchy objects are not duplicated | PASS |  |
| PLAY | KH04-P01 saved scene wiring and initialization | PASS |  |
| ASSERT | Five authored module WAV clips load as AudioClip assets | PASS |  |
| ASSERT | ThrowStarted emits one throw particle burst | PASS |  |
| ASSERT | Throw burst uses the module URP particle shader with transparent alpha blending | PASS |  |
| ASSERT | Burst material uses a readable circular alpha texture, not a solid square | PASS |  |
| ASSERT | Throw spark count, size, lifetime and sprite sorting stay subtle | PASS |  |
| ASSERT | ThrowStarted plays its short audio cue | PASS |  |
| ASSERT | Successful attachment and Victory emit independent hit and result effects | PASS |  |
| ASSERT | Impact and Victory bursts use transparent URP material, restrained count/size/lifetime and shrink/fade | PASS |  |
| ASSERT | Victory panel starts its short unscaled result animation | PASS |  |
| ASSERT | Particle bursts and result animation finish and clean up | PASS |  |
| ASSERT | Disabling feedback unsubscribes its gameplay events | PASS |  |
| ASSERT | Re-enabling feedback subscribes once without duplicate bursts | PASS |  |
| PLAY | KH08 feedback events, audio and effect lifecycle | PASS |  |
| ASSERT | Simulated run 1 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 1 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 2 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 2 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 3 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 3 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 4 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 4 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 5 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 5 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 6 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 6 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 7 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 7 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 8 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 8 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 9 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 9 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 10 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 10 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 11 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 11 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 12 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 12 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 13 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 13 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 14 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 14 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 15 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 15 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 16 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 16 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 17 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 17 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 18 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 18 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 19 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 19 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 20 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 20 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 21 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 21 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 22 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 22 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 23 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 23 restores the two-knife baseline | PASS |  |
| ASSERT | Simulated run 24 reaches exactly one terminal RunResult | PASS |  |
| ASSERT | Simulation reset 24 restores the two-knife baseline | PASS |  |
| ASSERT | Seeded cadence includes both successful and failed runs | PASS |  |
| BALANCE | Seeded player-cadence simulation | PASS | runs=24; interval=0.45-1.35s; wins=9 (38 %); successful duration mean=7.55s, median=7.45s; config=8 knives/2 initial/90deg-s/15u-s/0.2s |
| PLAY | KH09 seeded human-cadence timing simulation | PASS |  |
| ASSERT | Production KnifeHitInput action is created and enabled in Play Mode | PASS |  |
| ASSERT | Production throw action binds Space | PASS |  |
| ASSERT | Production throw action binds mouse-left | PASS |  |
| ASSERT | Production callback deduplicates multiple throw sources in one frame | PASS |  |
| ASSERT | Production callback accepts a new request on the next frame | PASS |  |
| ASSERT | Disabling KnifeHitInput disables its InputAction | PASS |  |
| PLAY | KH-03 input binding configuration and same-frame deduplication | PASS |  |
| ASSERT | Runtime fixture is wired and starts in Ready | PASS |  |
| ASSERT | Production throw-request handler starts a projectile that reaches a real swept wood collision | PASS |  |
| ASSERT | Successful hit adds one embedded knife and decrements the counter once | PASS |  |
| ASSERT | Exactly one success result carries the updated counter | PASS |  |
| ASSERT | Attached sprite tip is within tolerance at the configured inset depth without sideways pivot offset | PASS |  |
| ASSERT | Same projectile is stopped and parented under EmbeddedKnives | PASS |  |
| ASSERT | Successful projectile leaves no active flight object | PASS |  |
| PLAY | KH04-P02 gameplay throw request and successful attachment | PASS |  |
| ASSERT | Incoming blade hits an initial embedded knife before wood contact | PASS |  |
| ASSERT | Initial knife collision enters Defeat without decrementing the counter | PASS |  |
| ASSERT | Failed throw adds no knife (before=2, after=2) | PASS |  |
| ASSERT | Failed throw leaves no flying projectile (count=0) | PASS |  |
| ASSERT | Defeat locks the throw input | PASS |  |
| PLAY | KH04-P03 two initial knives and defeat on knife collision | PASS |  |
| ASSERT | First projectile completes a real successful attachment | PASS |  |
| ASSERT | Second real throw detects the knife attached by the first throw | PASS |  |
| ASSERT | New-knife collision neither decrements remaining count nor duplicates attachment | PASS |  |
| PLAY | KH04-P04 collision with a newly attached knife | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 1 | PASS |  |
| ASSERT | Victory throw 1 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 1 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 2 | PASS |  |
| ASSERT | Victory throw 2 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 2 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 3 | PASS |  |
| ASSERT | Victory throw 3 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 3 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 4 | PASS |  |
| ASSERT | Victory throw 4 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 4 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 5 | PASS |  |
| ASSERT | Victory throw 5 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 5 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 6 | PASS |  |
| ASSERT | Victory throw 6 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 6 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 7 | PASS |  |
| ASSERT | Victory throw 7 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 7 adds/decrements exactly once | PASS |  |
| ASSERT | Production collision query finds a safe lane for victory throw 8 | PASS |  |
| ASSERT | Victory throw 8 reaches wood through the selected lane | PASS |  |
| ASSERT | Victory throw 8 adds/decrements exactly once | PASS |  |
| ASSERT | Eight successful throws reach Victory with zero remaining | PASS |  |
| ASSERT | Two initial plus eight thrown knives produce exactly ten attachments | PASS |  |
| ASSERT | Victory cannot accept another throw or publish another result | PASS |  |
| PLAY | KH04-P05 eight successful hits reach Victory | PASS |  |
| ASSERT | Retry cycle 1 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 1 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 1 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 1 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 1 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 2 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 2 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 2 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 2 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 2 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 3 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 3 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 3 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 3 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 3 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 4 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 4 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 4 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 4 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 4 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 5 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 5 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 5 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 5 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 5 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 6 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 6 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 6 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 6 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 6 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 7 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 7 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 7 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 7 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 7 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 8 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 8 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 8 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 8 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 8 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 9 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 9 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 9 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 9 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 9 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 10 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 10 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 10 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 10 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 10 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 11 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 11 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 11 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 11 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 11 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 12 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 12 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 12 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 12 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 12 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 13 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 13 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 13 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 13 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 13 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 14 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 14 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 14 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 14 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 14 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 15 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 15 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 15 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 15 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 15 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 16 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 16 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 16 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 16 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 16 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 17 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 17 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 17 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 17 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 17 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 18 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 18 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 18 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 18 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 18 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 19 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 19 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 19 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 19 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 19 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | Retry cycle 20 finds a safe target lane for throw 1 | PASS |  |
| ASSERT | Retry cycle 20 completes throw 1 through real collision | PASS |  |
| ASSERT | Retry cycle 20 finds a safe target lane for throw 2 | PASS |  |
| ASSERT | Retry cycle 20 completes throw 2 through real collision | PASS |  |
| ASSERT | Run 20 reaches Victory from actual throws | PASS |  |
| ASSERT | RunCompleted publishes one Victory summary with the successful throw count | PASS |  |
| ASSERT | Victory displays only its result panel and enables Retry | PASS |  |
| ASSERT | Victory stops target rotation, disables input and leaves no flying projectile | PASS |  |
| ASSERT | Retry returns Victory to Ready and resets the counters | PASS |  |
| ASSERT | Retry re-enables rotation at the original target angle | PASS |  |
| ASSERT | Retry removes only the run's attachments and restores the two original knives | PASS |  |
| ASSERT | Retry hides result UI and uses no serialized duplicate listener | PASS |  |
| ASSERT | Retry keeps both counters/instructions with no progress bar or stale UI reference | PASS |  |
| ASSERT | Retry restores input and clears all previous projectiles | PASS |  |
| ASSERT | The initial embedded knives provide a real Defeat collision lane after repeated resets | PASS |  |
| ASSERT | Defeat publishes one independent RunResult after a real knife collision | PASS |  |
| ASSERT | Defeat presents its own panel and preserves run progress/counters | PASS |  |
| ASSERT | Defeat stops rotation/input and cleans the colliding projectile | PASS |  |
| ASSERT | Retry after Defeat restores the original scene gameplay setup | PASS |  |
| ASSERT | Retry itself does not emit a duplicate RunCompleted callback | PASS |  |
| PLAY | KH05 result events, Retry after Victory/Defeat and 20 reset cycles | PASS |  |
| ASSERT | Target rotates in the configured negative direction | PASS |  |
| ASSERT | Swept wood collision succeeds while target rotates in reverse | PASS |  |
| PLAY | KH04-P06 reverse rotation and successful hit | PASS |  |
| ASSERT | Actual Play Mode swept collision succeeds at 15 units/s | PASS |  |
| ASSERT | Speed 15 resolves once and cleans up the flying object | PASS |  |
| ASSERT | Actual Play Mode swept collision succeeds at 30 units/s | PASS |  |
| ASSERT | Speed 30 resolves once and cleans up the flying object | PASS |  |
| ASSERT | Actual Play Mode swept collision succeeds at 60 units/s | PASS |  |
| ASSERT | Speed 60 resolves once and cleans up the flying object | PASS |  |
| PLAY | KH04-P07 projectile speeds 15, 30 and 60 units/s | PASS |  |
| ASSERT | Target crosses angle 359 degrees in the positive direction | PASS |  |
| ASSERT | Swept wood collision succeeds near angle 359 at rotation speed 90 | PASS |  |
| ASSERT | Target crosses angle 0 degrees in the positive direction | PASS |  |
| ASSERT | Swept wood collision succeeds near angle 0 at rotation speed 90 | PASS |  |
| ASSERT | Target crosses angle 1 degrees in the positive direction | PASS |  |
| ASSERT | Swept wood collision succeeds near angle 1 at rotation speed 90 | PASS |  |
| ASSERT | Target crosses angle 359 degrees in the negative direction | PASS |  |
| ASSERT | Swept wood collision succeeds near angle 359 at rotation speed -90 | PASS |  |
| ASSERT | Target crosses angle 0 degrees in the negative direction | PASS |  |
| ASSERT | Swept wood collision succeeds near angle 0 at rotation speed -90 | PASS |  |
| ASSERT | Target crosses angle 1 degrees in the negative direction | PASS |  |
| ASSERT | Swept wood collision succeeds near angle 1 at rotation speed -90 | PASS |  |
| PLAY | KH04-P08 angles 359, 0 and 1 degrees in both rotation directions | PASS |  |
| ASSERT | Repeated throw requests while a projectile is active create only one projectile | PASS |  |
| ASSERT | One active projectile publishes a single result | PASS |  |
| ASSERT | Cooldown rejects an immediate additional throw request | PASS |  |
| ASSERT | Rejected cooldown request cannot decrement the counter twice | PASS |  |
| PLAY | KH04-P09 cooldown and result uniqueness | PASS |  |
| ASSERT | A projectile is active before controller disable | PASS |  |
| ASSERT | Disabling controller destroys the transient projectile | PASS |  |
| ASSERT | Disabling controller releases/disables the Input System action | PASS |  |
| ASSERT | Re-enabling a nonterminal controller re-enables input exactly once | PASS |  |
| ASSERT | Unloading a runtime fixture scene destroys controller/input and releases their lifecycle subscriptions | PASS |  |
| ASSERT | Runtime fixture scene unload removes all projectile/test GameObjects | PASS |  |
| PLAY | KH04-P10 controller disable and fixture teardown | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 15 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=2; speed=15; mean=0.0461ms; p95=0.0557ms; max=0.0772ms; substeps~25; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 30 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=2; speed=30; mean=0.0458ms; p95=0.0542ms; max=0.0652ms; substeps~50; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 2 knives at 60 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=2; speed=60; mean=0.0461ms; p95=0.0557ms; max=0.0929ms; substeps~100; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 15 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=5; speed=15; mean=0.0840ms; p95=0.0937ms; max=0.1088ms; substeps~25; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 30 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=5; speed=30; mean=0.0917ms; p95=0.1083ms; max=0.3112ms; substeps~50; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 5 knives at 60 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=5; speed=60; mean=0.0865ms; p95=0.0959ms; max=0.2021ms; substeps~100; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 15 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=10; speed=15; mean=0.1531ms; p95=0.1712ms; max=0.2756ms; substeps~25; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 30 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=10; speed=30; mean=0.1533ms; p95=0.1780ms; max=0.2573ms; substeps~50; GC allocation not captured |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| ASSERT | Performance sample resolves target path with 10 knives at 60 units/s | PASS |  |
| PERF | Knife collision timing | PASS | knives=10; speed=60; mean=0.1519ms; p95=0.1673ms; max=0.2039ms; substeps~100; GC allocation not captured |
| PLAY | KH04 performance samples for 2, 5 and 10 embedded knives | PASS |  |
| PLAY | No Unity runtime Console errors | PASS | No Error, Exception or Assert logs captured. |
