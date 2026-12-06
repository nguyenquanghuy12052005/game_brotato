"""Run: python Tests/check_yeti_priority.py -- static branch-order regression."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
source = (root / 'Assets/Scripts/Enemy/YetiBossAI.cs').read_text(encoding='utf-8')
update = source.split('private void Update()', 1)[1].split('private IEnumerator', 1)[0]
branches = re.findall(r'if \(Time.time >= (next\w+)\)\s*\{(.*?)\n        \}', update, re.S)
assert [name for name, _ in branches] == ['nextThrow', 'nextFreeze', 'nextBlizzard']
for (_, body), skill in zip(branches, ['ThrowSnowball', 'FreezeCast', 'Blizzard']):
    assert f'StartCoroutine({skill}(' in body and 'return;' in body
# First ready branch wins; this is priority, not a forced three-skill cycle.
for ready, expected in [((True, True, True), 'nextThrow'),
                        ((False, True, True), 'nextFreeze'),
                        ((False, False, True), 'nextBlizzard'),
                        ((False, False, False), None)]:
    actual = next((name for (name, _), is_ready in zip(branches, ready) if is_ready), None)
    assert actual == expected
print('PASS: Yeti ready-skill priority throw > freeze > blizzard (static, not Play Mode).')
