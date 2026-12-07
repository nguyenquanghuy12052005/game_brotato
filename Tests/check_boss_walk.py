"""python Tests/check_boss_walk.py: saved animation timing, not a visual test."""
from pathlib import Path
import re
root = Path(__file__).resolve().parents[1]
for boss, clip in [('Yeti', 'YetiBoss'), ('LavaGolem', 'LavaGolemBoss')]:
    text = (root/f'Assets/Prefabs/Enemy/Boss/{boss}/Animations/Clips/{clip}_Walk.anim').read_text()
    times = [float(t) for t in re.findall(r'- time: ([\d.]+)', text)]
    assert times == [0, .1, .2, .3, .4], times
    assert 'm_StopTime: 0.4' in text and 'm_LoopTime: 1' in text
    refs = re.findall(r'value: (\{[^}]+\})', text)
    assert len(refs) == 5 and refs[0] == refs[-1]
for name in ['YetiBossAI', 'LavaGolemBossAI']:
    source = (root/f'Assets/Scripts/Enemy/{name}.cs').read_text(encoding='utf-8')
    assert 'RigidbodyInterpolation2D.Interpolate' in source
    start = source.split('private void Start()', 1)[1].split('private void OnDestroy()', 1)[0]
    expected = 'coneLength * 0.8f' if name == 'LavaGolemBossAI' else '3f'
    assert f'SetStopDistance({expected})' in start  # runs after legacy melee Awake
print('PASS: even four-frame walk loop and physics interpolation for Yeti/Golem.')
