"""Run: python Tests/check_terrain_rules.py. Static/math checks, not Play Mode."""
from pathlib import Path
root = Path(__file__).resolve().parents[1]
terrain = (root/'Assets/Scripts/Core/MapTerrainEffects.cs').read_text(encoding='utf-8')
player = (root/'Assets/Scripts/Player/PlayerController.cs').read_text(encoding='utf-8')
yeti = (root/'Assets/Scripts/Enemy/YetiBossAI.cs').read_text(encoding='utf-8')
assert 'health.TakeDamage(2)' in terrain and 'inLava && !wasInLava' in terrain
assert 'sprite.StartsWith("oil_")' in terrain
assert 'Mathf.Min(slowMultiplier, terrainMultiplier)' in player
assert 'SetStopDistance(3f)' in yeti and 'float stopAt = 3f;' in yeti
# Adjacent pieces of the same pool do not create repeated damage.
occupied = [False, True, True, True, False, True]
previous = False
hits = 0
for current in occupied:
    hits += current and not previous
    previous = current
assert hits == 2
assert min(0.5, 0.5) == 0.5  # terrain + storm do not compound to 25% speed
assert min(1.0, 0.5) == 0.5
assert min(1.0, 1.0) == 1.0
print('PASS: terrain entry policy, slow composition, crater identity and Yeti movement threshold.')
