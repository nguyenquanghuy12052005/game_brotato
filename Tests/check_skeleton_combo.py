"""python Tests/check_skeleton_combo.py -- static combo contract, not Play Mode."""
from pathlib import Path
source = (Path(__file__).resolve().parents[1]/'Assets/Scripts/Enemy/SkeletonBossAI.cs').read_text(encoding='utf-8')
dash=source.split('private IEnumerator Dash()',1)[1].split('private IEnumerator SpinSlash()',1)[0]
assert 'yield return SpinSlash();' in dash
assert 'Time.time >= nextSpin' not in dash
assert dash.index('yield return SpinSlash();') < dash.index('SetMovement(true)')
assert 'health.CurrentHealth > 0' in dash
spin=source.split('private IEnumerator SpinSlash()',1)[1].split('private IEnumerator Roar()',1)[0]
assert 'Vector2.Distance(transform.position, player.position) <= spinRadius' in spin
assert 'new WaitForSeconds(0.45f)' in spin
assert 'IEnumerator MeleeAttack()' in source  # preserve sword melee
assert 'Vector2.Distance(body.position, player.position) <= spinRadius' in dash
far=source.split('if (distance > approachRange)',1)[1].split('// Chọn chiêu',1)[0]
assert 'Time.time >= nextDash' in far and 'StartCoroutine(Dash())' in far
assert 'else Play(WalkState)' in far
assert 'StartCoroutine(SpinSlash())' not in far
print('PASS: far chase/dash; close dash chains into dodgeable spin; melee preserved.')
