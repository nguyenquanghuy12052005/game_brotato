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

KH-03 commit: `feat(knife-hit): add target rotation and knife throwing` (recorded in module state after commit).

## KH-04 — HUMAN ACTION REQUIRED

KH-04 collision/attachment implementation is pending user verification. The collision stop threshold in KH-03 is temporary until real hit resolution is verified. Follow the KH-04 validation and Play Mode checklist below when the code is ready.

### KH-04 Unity Editor handoff

Run **Tools → Minigame → Knife Hit → Setup Collision**, then **Validate Collision**. Send the full Console output. In Play Mode test successful wood hits, collisions with both initial knives and newly attached knives, edge cases around 0/360 degrees, repeated successful hits and one projectile result per throw. Confirm attachment follows target rotation, knife count decrements once per success and input locks after failure or exhaustion. Do not assess Victory/Defeat/Retry UI in KH-04.

Unity compile and Play Mode results for KH-04 must be supplied by the user; they have not been run by the coding agent.
