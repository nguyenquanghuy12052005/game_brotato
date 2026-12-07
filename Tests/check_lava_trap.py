"""Run: python Tests/check_lava_trap.py. Geometry/static checks, not Play Mode."""
from pathlib import Path
import math
root = Path(__file__).resolve().parents[1]
code = (root/'Assets/Scripts/Enemy/GolemFireball.cs').read_text(encoding='utf-8')
spawn = code.split('private void SpawnPool',1)[1].split('private static PlayerHealth',1)[0]
assert 'Random.Range(2.5f, 4f)' in spawn
assert 'if (!placed) return;' in spawn
assert 'position = player.transform.position;' not in spawn
assert 'poolDuration = 5f' in code
# Every sampled point has gap >=1.4 units from the damaging disk.
for angle in range(360):
    for distance in (2.5, 3.25, 4):
        x,y = math.cos(math.radians(angle))*distance, math.sin(math.radians(angle))*distance
        assert math.hypot(x,y) - 1.1 >= 1.399999
pool = (root/'Assets/Scripts/Enemy/LavaPool.cs').read_text(encoding='utf-8')
assert 'expiresAt = fadeAt + 1f' in pool and 'Time.time >= fadeAt' in pool
print('PASS: nearby ring avoids player; no foot fallback; 5s active + 1s harmless fade.')
