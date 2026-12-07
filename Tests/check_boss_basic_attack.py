"""Run: python Tests/check_boss_basic_attack.py. Static/simulation, not Play Mode."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
def src(rel):
    return (root / rel).read_text(encoding='utf-8')

skel = src('Assets/Scripts/Enemy/SkeletonBossAI.cs')
golem = src('Assets/Scripts/Enemy/LavaGolemBossAI.cs')
yeti = src('Assets/Scripts/Enemy/YetiBossAI.cs')

for text, name in ((skel, 'Skeleton'), (golem, 'Golem'), (yeti, 'Yeti')):
    body = text.split('private void Update()')[1].split('// ---- Chiêu 1')[0]
    assert 'basicStreak' in body, f'{name} must use the normal-attack streak'
    assert 'basicStreak >= 2' in body, f'{name} must cap the streak'

def cd(text, name):
    return float(re.search(name + r'\s*=\s*([\d.]+)f', text).group(1))

assert cd(skel, 'dashCooldown') < min(cd(skel, 'spinCooldown'), cd(skel, 'roarCooldown'))
assert cd(golem, 'coneCooldown') < cd(golem, 'throwCooldown')
assert cd(yeti, 'throwCooldown') < min(cd(yeti, 'freezeCooldown'), cd(yeti, 'blizzardCooldown'))

# Preserve the existing close-range sword attack alongside the three skills.
assert 'IEnumerator MeleeAttack' in skel
assert 'StartCoroutine(MeleeAttack())' in skel
assert 'meleeDamage = 25' in skel and 'meleeCooldown = 1.6f' in skel

# Simulate the streak rule: basic must dominate whenever it is off cooldown.
def simulate(cool, basic_cd, secondaries):
    """Secondaries: list of cooldowns. Returns counts over 300 seconds."""
    t = 0.0
    streak = 0
    counts = {'basic': 0, 'extra': 0}
    next_basic = 0.0
    next_extra = {i: 0.0 for i in range(len(secondaries))}
    while t < 300:
        ready_extra = [i for i, n in next_extra.items() if t >= n]
        if streak >= 2 and ready_extra:
            streak = 0
            i = ready_extra[0]
            next_extra[i] = t + secondaries[i]
            counts['extra'] += 1
            t += cool[1]
        elif t >= next_basic:
            streak += 1
            next_basic = t + basic_cd
            counts['basic'] += 1
            t += cool[0]
        elif ready_extra:
            streak = 0
            i = ready_extra[0]
            next_extra[i] = t + secondaries[i]
            counts['extra'] += 1
            t += cool[1]
        else:
            t += 0.05
    return counts

for name, basic_cd, secondaries in (
        ('Skeleton', 3, [10, 14]),
        ('Golem', 3, [8]),
        ('Yeti', 3, [12, 20])):
    result = simulate((0.6, 0.9), basic_cd, secondaries)
    ratio = result['basic'] / max(1, result['basic'] + result['extra'])
    assert ratio > 0.5, f'{name} basic attack ratio too low: {ratio:.2f}'
    print(f'  {name}: basic {result["basic"]} / extra {result["extra"]} = {ratio*100:.0f}% basic')

print('PASS: skill 1 is the most frequent attack for all three bosses.')
