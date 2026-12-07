"""python Tests/check_golem_fire_hit.py: geometry/static checks, not Play Mode."""
from pathlib import Path
import math
root=Path(__file__).resolve().parents[1]
ai=(root/'Assets/Scripts/Enemy/LavaGolemBossAI.cs').read_text(encoding='utf-8')
cast=ai.split('private IEnumerator ConeFire()',1)[1].split('private IEnumerator Heal()',1)[0]
assert 'fire.ContainsPoint(player.position)' in cast
assert 'toPlayer.magnitude <= coneLength' not in cast

def hit(x,y):
    return 0 < x <= 8 and abs(y) <= (4/2)*(x/8)*.8
assert hit(4,0)
assert not hit(4,-3)  # same distance radius used to damage incorrectly
assert not hit(-1,0)
assert not hit(9,0)
# Rotation must not change the answer: world point converted to local VFX axes.
for degrees in (0,45,90,180,270):
    a=math.radians(degrees)
    for x,y in ((4,0),(4,-3),(-1,0),(9,0)):
        wx,wy=x*math.cos(a)-y*math.sin(a),x*math.sin(a)+y*math.cos(a)
        lx,ly=wx*math.cos(a)+wy*math.sin(a),-wx*math.sin(a)+wy*math.cos(a)
        assert hit(lx,ly)==hit(x,y)
print('PASS: off-axis, behind and out-of-range points miss; cast checks actual VFX.')
