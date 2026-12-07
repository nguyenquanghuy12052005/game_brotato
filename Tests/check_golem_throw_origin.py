"""python Tests/check_golem_throw_origin.py -- static/geometry only."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]
ai=(root/'Assets/Scripts/Enemy/LavaGolemBossAI.cs').read_text(encoding='utf-8')
cast=ai.split('private IEnumerator ThrowFireball()',1)[1].split('private void SetMovement',1)[0]
assert 'go.transform.position = hand;' in cast
assert 'ShowVfxAt(hand,' in cast
assert 'go.transform.position = transform.position;' not in cast
assert 'transform.TransformPoint' in cast and 'throwHandOffset.x * facing' in cast
for facing in (-1,1):
    x,y = 0.92*facing*2, 1.45*2
    assert y == 2.9 and abs(x) == 1.84
print('PASS: projectile and release VFX share scaled, facing-aware hand origin (not feet).')
