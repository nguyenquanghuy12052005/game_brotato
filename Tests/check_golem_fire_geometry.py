"""Run: python Tests/check_golem_fire_geometry.py (math check, not Unity rendering)."""
import math

def point(u, v, t):
    width, height, ripple = 8.0, 5.0, 0.06
    s = max(0.0, min(1.0, t / 0.1))
    grow = 0.2 + 0.8 * s*s*(3-2*s)
    wave = u*ripple*height*math.sin(u*15-t*18)
    flutter = 1+u*0.12*math.sin(u*23-t*18*1.7)
    return u*width*grow, v*height*flutter+wave

for t in (0, 0.03, 0.1, 0.4, 0.8, 1):
    assert point(0, 0, t) == (0, 0)
    assert point(0, 0.5, t) == (0, 2.5)
    if t >= 0.1:
        assert point(1, 0, t)[0] == 8
assert point(0.7, 0.5, 0.4) != point(0.7, 0.5, 0.8)
print('PASS: anchored mouth, unchanged full length, animated fire body. Not a Unity visual test.')
