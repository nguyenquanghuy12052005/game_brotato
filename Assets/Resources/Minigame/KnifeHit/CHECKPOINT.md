# Knife Hit — checkpoint

## KH-02 — DONE

**Branch:** `feature/minigame-knife-hit`  
**Scene:** `Assets/Scenes/KnifeHit.unity`

### Evidence supplied by the user

- Unity Editor 6000.3.25f1, operated directly without Unity MCP.
- `BUILD FOUNDATION: PASS` at 18:40:39.
- `VALIDATE FOUNDATION: PASS` at 18:41:59.
- Console reported 2 messages, 4 warnings and 0 errors.
- Game View displayed the background, log target, two embedded knives, standby knife, counter showing 8, instructions and a 16:9 layout.

### Static serialized audit

- The scene contains the KnifeHit root, orthographic camera (size 5), target, embedded knives, throw origin, projectile root and UI prototype.
- Target and controller references point to the module config and expected scene objects/UI.
- Config, projectile prefab, placeholder sprites and their `.meta` files are present.
- The projectile foundation prefab contains its placeholder visual; KH-03 adds runtime behavior separately.
- No Build Settings or other scenes were changed as part of the Knife Hit work.

**Play Mode:** not run; no gameplay runtime result is claimed.

## KH-03 — DONE

The user directly tested the implementation in Unity Editor 6000.3.25f1 and reported **15/15 PASS**: compile, Setup/Validate Core Gameplay, target and embedded knife rotation, mouse/Space input, held-input suppression, spam protection, upward projectile travel, cleanup, preview visibility, repeated throws, no runtime Console errors, and no projectile remaining after exiting Play Mode.

The user also ran the Setup menu, so the projectile component and Controller references are serialized into the prefab and KnifeHit scene. Static review confirms those changes stay within this module and scene.

Implementation summary:

- `KnifeHitTarget` rotates `TargetRoot` by config degrees per second; its children (including embedded knives) rotate with it.
- `KnifeHitInput` creates an isolated Input System action for mouse-left and Space, suppressing same-frame duplicate callbacks and releasing the action with component lifecycle.
- `KnifeHitProjectile` moves upward by config speed, exposes previous/current positions, and ends at the target-zone threshold or upper boundary. This threshold is a temporary stop, not collision or attachment.
- `KnifeHitController` accepts one projectile at a time in Ready/Playing, observes config cooldown and toggles the standby preview. Disabling the controller unsubscribes/disables input and removes any active projectile.
- The existing Editor Builder now includes manual `Setup Core Gameplay` and `Validate Core Gameplay` menu commands. It does not run on Editor startup/compile.

KH-03 commit: `0d00936542171b530d737af4fb938e102abe0c00` (`feat(knife-hit): add target rotation and knife throwing`).

## KH-04 — DONE

Implementation and retained regression evidence were committed together as `feat(knife-hit): detect hits and attach knives` on `feature/minigame-knife-hit`.

KH-04-FIX-01 pivot/collision correction and KH-04 automated regression are complete. The user reported **12/12 PASS** for the manual KH-04-FIX-01 checks, including Setup/Validate Collision, geometry, normal throws, attachment alignment/depth, target-following rotation, one-count decrement, collision defeat and no Console errors. This manual evidence is distinct from the batch results below.

### KH-04 geometry decisions

- The knife Sprite rect is serialized as 46×189 px at 100 PPU. Its `.meta` contains per-sprite `alignment: 0` (Center) and normalized pivot data `(0,0)`. With Center alignment, the serialized custom pivot is not the effective runtime pivot; Unity's `Sprite.pivot` API reports pixels. Expected center pivot is `(23,94.5)` px, but the Editor diagnostic must confirm the actual loaded value. Geometry converts pixel coordinates using `Sprite.rect`, `Sprite.pivot` and PPU, then verifies the result against `Sprite.bounds`; it never subtracts the pivot twice or requires one specific pivot.
- The target hit is the first intersection of the swept **tip point** with a circle of `TargetRadius`, solved in `TargetRoot` local space. Target position, rotation and scale are incorporated when mapping the projectile's previous/current frame samples.
- The placeholder silhouette is modeled as three capsules: handle/pommel, horizontal guard, and blade. Their normalized bounds come from this sprite's generated silhouette; this keeps the crossguard and handle collidable without applying its widest cross-section to the whole knife. The projectile sweeps each part against each registered knife part, including both initial knives and knives attached earlier in the same run.
- Each frame sweep is subdivided by both local endpoint movement and target angular change. `CollisionAngleThreshold` (existing 0.12 rad) is the maximum angular interval per sample. `CollisionSweepStepDistance` defaults to 0.01 units; the bounded midpoint allowance is at most half a local step. The cap is 2048 samples per frame.
- `CollisionDistancePadding = 0.01` units handles visual antialias/geometry tolerance. `KnifeEmbedDepth = 0.1` places the blade tip just inside the configured wood radius, and `EmbeddedKnifeScale = 0.18` matches the initial embedded knife scale. These four geometry settings were added without changing KH-02/03 balancing values.
- At each substep the first estimated event wins: the earliest wood-circle tip entry or the earliest swept knife-capsule contact. Wood contact attaches the same projectile object under `EmbeddedKnives`; it is stopped and disabled before registration. A knife collision destroys the projectile, leaves the count unchanged and enters the minimal Defeat state.
- `KnifeHitThrowResult` reports `SuccessfulHit`, `KnifeCollision` or `MissOrOutOfBounds`, the projectile instance ID, contact point and remaining count. Success decrements once; zero remaining sets the minimal Victory state. Result panel/retry presentation remains KH-05.
- Selected-object Gizmos show target radius, embedded blade centerlines, projectile blade/travel and the last attachment point. They are Editor-only.

The project has Unity Test Framework listed but no test assembly/asmdef for this module. An Editor-only runner at `Scripts/Editor/KnifeHitAutomatedRegression.cs` therefore runs via `-executeMethod` without changing runtime assembly layout. It completed Unity 6000.3.25f1 Batch Mode Play Mode with **548 passing assertions/results, 0 failures and 0 skips**. Compile/load passed and no runtime Console errors were captured.

Automated coverage includes saved `KnifeHit.unity` hierarchy/references/camera/missing scripts, pivot and Sprite geometry, swept wood contact, handle/guard/blade collision, contact thresholds, attachment at different pivots/angles/scales/depth, real projectile success and attachment, initial and newly attached knife collision/Defeat, eight-hit Victory, negative target rotation, 15/30/60 units/s Play Mode throws, 359/0/1° boundary crossings in both rotation directions, cooldown/duplicate request guards, controller disable and fixture scene unload. The collision timing benchmark sampled 40 calls in each of nine combinations (2/5/10 embedded knives × 15/30/60 units/s); measured mean was approximately 0.056–0.197 ms, with GC allocation not captured. This is Editor timing, not a player-build FPS claim.

Input limitation: action binding paths and same-frame callback deduplication are checked against the production `KnifeHitInput` in Play Mode, while Play Mode gameplay scenarios invoke the controller's production throw-request handler via reflection. Batch-injected virtual device events do not reach Player-mode InputActions in this Editor setup, so automated keyboard/mouse end-to-end behavior was not claimed. The user's 15/15 KH-03 manual result and 12/12 KH-04-FIX-01 result provide separate manual input evidence.

Evidence is saved under `Evidence/`: `KH04_Automated_Test_Report.md`, Edit/Play XML results, `KH04_Regression_Report.md` and `KH04_Performance_Report.csv`. Unity command logs and raw session details remain under ignored `Temp/`.

For KH-05 through KH-12, prefer this automated Batch Mode workflow, keep checks inside the Knife Hit module, run compilation and regression after changes, and retain evidence. Visual presentation and player-build profiling still require appropriate later verification.

## KH-05 — COMPLETE GAME LOOP (verified)

Implemented Ready → Playing → Victory/Defeat → Retry → Ready. `ThrowResolved` remains the per-throw result event; new immutable `KnifeHitRunResult` and `RunCompleted` publish one run summary. Terminal states stop target rotation, hide the preview, disable input, show the matching result panel and enable Retry. Retry resets counters/progress/cooldown, restores the initial target angle and the two original knives, removes run attachments/projectiles and re-enables input. Listener subscription is lifecycle paired; Retry does not issue a throw.

Verification: Unity 6000.3.25f1 refreshed/compiled in the open Editor. `Tools > Minigame > Knife Hit > Build Foundation` returned PASS for `Assets/Scenes/KnifeHit.unity` (27 GameObjects, config/sprite/prefab preserved). The full KH04+KH05 regression returned **815 PASS, 0 FAIL, 0 SKIP**. KH05 Play Mode runner completed 20 full Victory→Retry cycles, a real collision Defeat→Retry, event uniqueness and cleanup. Evidence is `Evidence/KH05_*`. Existing KH04 evidence was restored unchanged. Computer Use inspected the existing Unity window and observed the baseline Game View; actual gameplay was exercised by the production Play Mode regression, while physical mouse/keyboard end-to-end remains unverified.

KH-05 commit: `ee8a0682` (`feat(knife-hit): complete game states and retry`).

## KH-06 — FANTASY PIXEL ART (verified)

Added original pixel art sprites: `Sprites/FantasyDagger.png` (46×189), `Sprites/EnchantedLog.png` (256×256) and `Sprites/EnchantedForest.png` (1920×1080). Builder imports them as Sprite/Single, 100 PPU, Point, uncompressed, no mipmaps. It upgrades only the known placeholder references and preserves customized sprites/assets. Target visual retains configured radius 1.28; dagger sprite keeps the existing 46×189 geometry. Automated import/geometry checks pass. Batch regression: `Evidence/KH06_Automated_Test_Report.md`, **818 PASS, 0 FAIL, 0 SKIP**; full performance matrix (2/5/10 embedded knives × 15/30/60 speed) is in `Evidence/KH06_Performance_Report.csv`, observed mean 0.044–0.159 ms, GC allocation not captured. Unity Computer Use visually confirmed the new target/background and physical mouse throws. No standalone player build/profile was produced.

KH-06 commit: `1524e5f1` (`art(knife-hit): add fantasy pixel art assets`).

## KH-07 — UI/UX (verified)

Improved top HUD/title, progress bar and instruction readability, added one Input System UI EventSystem, and made Victory/Defeat overlay/card/button readable and centered. In Editor Play Mode, physical mouse input completed an 8/8 Victory. A real collision then showed Defeat at 7/8; clicking Retry returned to Ready at 8 remaining/0 of 8, without an unintended throw. A controller pointer-rectangle fallback handles the button if UI raycast delivery is unavailable; duplicate click handling is state-guarded. Batch regression after these edits compiled and returned **819 PASS, 0 FAIL, 0 SKIP**; Build Foundation and Validate Foundation both PASS. Physical screenshot: `Evidence/KH07_Physical_Retry.png`. Physical Victory→Retry remains covered by KH05 automation (20 cycles), not a second manual click.

KH-07 commit: `8e27979d` (`feat(knife-hit): polish gameplay UI and UX`).

## KH-08 — FEEDBACK (verified)

Added `KnifeHitFeedback`, subscribed to existing throw/run result events. It emits lightweight presentation-only particle bursts on throw/hit/collision, plays five self-generated WAV cues (throw/embed/clash/victory/defeat), animates the result card with unscaled time, and scatters wood-chip-colored particles on Victory. Effects do not feed collision state. Builder wires a dedicated VFX root and local 2D AudioSource and validates all five clips/references. Audio import uses Unity 6.3 `defaultSampleSettings` with PCM/DecompressOnLoad. Build Foundation and validation PASS. Full Batch Mode regression: **830 PASS, 0 FAIL, 0 SKIP**, no runtime Console errors. It includes feedback event/audio/effect cleanup and disable/re-enable subscription tests. Evidence: `Evidence/KH08_*`. Audio was exercised by AudioSource PlayOneShot in headless Play Mode; audible sound quality has not been judged on physical speakers.

KH-08 commit: `cc1c1281` (`feat(knife-hit): add animation visual and audio feedback`).

## KH-09 — BALANCING (verified; baseline retained)

Baseline remains 8 required / 2 initial knives / 90°/s / 15 units/s / 0.2s. Physical Editor input produced one 8/8 Victory and one Defeat at 7/8. A seeded 24-run simulation used production projectiles/collision and 0.45–1.35s reaction intervals: **16/24 victories (67%)**, successful duration mean **7.48s**, median **7.45s**. Full suite: 881 PASS, 0 FAIL, 0 SKIP. This is a fast-cadence simulation, not a human study; its successful duration is below the 10–25s reference. The round remains brief and the observed success opportunity is reasonable for a transition minigame, so no config tuning is justified from these limited samples. If the team later requires 10+ seconds as a hard minimum, validate with more human runs before increasing cooldown.

KH-09 commit: `c06fbef3` (`balance(knife-hit): tune standalone minigame`).

## KH-10 — FINAL VERIFICATION (verified)

Final Unity 6000.3.25f1 Batch Mode run on the saved `Assets/Scenes/KnifeHit.unity` completed after KH-09 commit: **881 PASS, 0 FAIL, 0 SKIP**. Editor runner compiled/loaded; Build Foundation PASS and the regression validated serialized scene wiring, Config/prefab, camera, required hierarchy, missing scripts and duplicates. Play Mode covered production throw/attachment/collision/Victory/Defeat, Retry after both outcomes plus 20 reset cycles, result uniqueness, target reverse/boundary rotation, 15/30/60 units/s, feedback/audio/effect lifecycle, seeded simulation and collision timing. No Unity runtime Error/Exception/Assert was captured.

Input limitation: automated tests verify production Mouse/Space binding paths and callback deduplication, but do not deliver keyboard/mouse events end-to-end in this headless Batch Mode. Prior KH-03 user report includes manual Mouse/Space acceptance; KH-07 Computer Use visibly/physically verified mouse throws, Victory, Defeat and Retry after Defeat. Space was not re-tested physically in KH-10. Audio playback was exercised by AudioSource in Play Mode; speaker quality is unjudged. No player build, FPS/GC profile or controlled human balancing study was produced.

Collision timing matrix (40 samples per cell, Editor Batch Mode) had mean **0.044–0.152 ms** across 2/5/10 embedded knives and 15/30/60 units/s; largest individual cell max was 0.315 ms. GC allocation and player-build performance are unknown. This is an Editor microbenchmark, not a frame-rate claim. The KH-09 baseline was retained with the limited simulation evidence described above.

Evidence: `Evidence/KH10_Automated_Test_Report.md`, `Evidence/KH10_EditMode_Results.xml`, `Evidence/KH10_PlayMode_Results.xml`, `Evidence/KH10_Performance_Report.csv` and `Evidence/KH10_Regression_Report.md`. Unity Batch Mode exited 0. Startup log included license/network handshake warnings, but compilation completed and the runner captured no gameplay runtime errors.

KH-10 commit: `6bbdb9dd` (`test(knife-hit): verify complete standalone minigame`).


## KH-10-FIX — PARTICLE RENDERING (verified)

The original solid quads were caused by an untextured `Sprites/Default` particle material. The Editor Builder now creates `Sprites/ParticleSpark.png` (16×16 white circular alpha, Point/Clamp), migrates the generated particle material to URP Particles/Unlit with transparent alpha blending, and assigns the module material to runtime bursts when the field is empty. Throw sparks are limited to 3 particles, 0.08 units and 0.09s; impact, clash and victory bursts are capped at 6/7/14 particles with maximum size 0.11/0.12/0.16 units and lifetime 0.14/0.16/0.24s. Bursts shrink/fade and sort at order 12. Gameplay/collision code was not changed.

In the open Unity 6000.3.25f1 Editor: Assets → Refresh compiled the scripts; Build Foundation PASS; Validate Foundation PASS. The in-Editor regression completed **885 PASS, 0 FAIL, 0 SKIP**, including saved scene/material/texture validation, scene references, particle alpha, URP shader/blend, particle count/size/lifetime/sorting/fade, lifecycle/cleanup and the prior gameplay suite. Runtime captured 0 Error/Exception/Assert logs. One physical mouse throw in Game View succeeded (counter 8→7; attached 1/8); the next frame showed no magenta/yellow square blob. The sub-0.24s burst is too brief for the screenshot API to retain a transient frame, so its shape was confirmed by asset alpha checks plus particle parameter assertions rather than a saved impact-frame screenshot. Unity returned to Edit Mode.

The scene's only VFX wiring change is the `KnifeHitFeedback.particleMaterial` reference. Updated/generated assets: `Materials/KnifeHitParticles.mat`, `Sprites/ParticleSpark.png`, and their `.meta` files. Runtime feedback objects remain `KnifeHitController` (with `KnifeHitFeedback`) and its `FeedbackVfxRoot`; bursts are short-lived runtime children, not separately authored prefabs. The Builder and regression runner remain in the repository. No commit was created for this follow-up.

Current-run evidence is retained separately as `Evidence/KH10_VFX_Automated_Test_Report.md`, `Evidence/KH10_VFX_EditMode_Results.xml`, `Evidence/KH10_VFX_PlayMode_Results.xml`, `Evidence/KH10_VFX_Performance_Report.csv`, and `Evidence/KH10_VFX_Regression_Report.md`. Original `KH10_*` evidence has been restored unchanged.

## KH-10-POLISH-01 — KNIFE VISIBILITY & HUD (verified)

Removed the redundant green `UI/ThrowProgressBar/Fill` progress display. It duplicated the successful-throw counter and was not used by gameplay decisions. `KnifeHitController` no longer has a progress-image field/reference; counters, instruction, result UI and run logic remain. Builder removes only the generated Image-only bar; customized legacy content is retained but deactivated. Validator and regression reject an active leftover bar.

The fantasy dagger sprite remains 46×189 px at PPU 100 and Point filtering; its sprite rect/pivot/bounds and tip-derived capsule geometry remain unchanged. The root visual scale is unified at **0.45** (from config/embedded 0.18 and projectile/preview 0.28). Builder migrates only these recognized defaults; scene preview, projectile prefab, initial embedded knives and newly attached knives share the config scale. Attach/collision uses the same scaled Sprite-derived blade capsules and config embed depth; no target/background size, knife count or gameplay balancing was changed. Required count remains 8, initial knives 2, rotation 90°/s, speed 15, cooldown 0.2 s, radius 1.28, embed depth 0.1.

Unity 6000.3.25f1 Editor: compile/reload succeeded; Build Foundation PASS; Validate Foundation PASS. Saved scene checks have no Missing Script or duplicate required objects/references. Full Editor regression: **941 PASS / 0 FAIL / 0 SKIP**, including full 8-knife Victory, real collision Defeat, Retry after both outcomes, 20 reset cycles, collision sweep/attachment geometry at multiple scales, sprite pivot/bounds/tip and retained collision registry. Runtime Error/Exception/Assert count: 0. Mouse and Space were both exercised directly in the Game View; each throw was accepted and the attached-knife counter advanced. Computer Use visual inspection showed no green bar, counters and instruction still present, and the scaled dagger at Ready/Playing. Victory/Defeat/Retry were verified by the production Play Mode regression, not by a full manual session.

Evidence: `Evidence/KH10_POLISH_01_Ready_00.png`, `Evidence/KH10_POLISH_01_Playing_01.png`, `Evidence/KH10_POLISH_01_Automated_Test_Report.md`, `Evidence/KH10_POLISH_01_EditMode_Results.xml`, `Evidence/KH10_POLISH_01_PlayMode_Results.xml`, `Evidence/KH10_POLISH_01_Performance_Report.csv`, `Evidence/KH10_POLISH_01_Regression_Report.md`. Full suite measured collision timing mean 0.046–0.153 ms across 2/5/10 embedded knives and 15/30/60 units/s; worst recorded maximum 0.312 ms. Editor microbenchmark only; GC/player-build FPS were not measured.
