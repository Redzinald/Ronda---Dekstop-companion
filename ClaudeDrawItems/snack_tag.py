"""The snacks sign: the bones sign that hangs under Ronda's name, with the biscuit in place of the bone.

    python ClaudeDrawItems/snack_tag.py

Writes src/App/Assets/Menu/snacks_tag_day.png and snacks_tag_night.png, 34 x 19, shown at 2x like bones_tag."""
import math
import os
import numpy as np
from PIL import Image
import biscuit as B

MENU = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Assets', 'Menu')

ANG, MIDDLE = -24, (9.4, 9.9)                            # tilted like on the Snacks button; its middle on the sign
KNOBS = [(-3.9, -1.5, 1.62), (-4.0, 1.5, 1.6), (4.0, -1.5, 1.6), (3.9, 1.5, 1.62)]        # along, across, radius


def _inside(w, h, dx=0.0, dy=0.0):
    a = math.radians(ANG); ca, sa = math.cos(a), math.sin(a)
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    x, y = xx - MIDDLE[0] - dx, yy - MIDDLE[1] - dy
    u, v = x * ca + y * sa, -x * sa + y * ca
    d = np.maximum(np.abs(u) - 4, np.abs(v) - 1.5)
    for ku, kv, r in KNOBS:
        d = np.minimum(d, np.hypot(u - ku, v - kv) - r)
    return d < 0


def tag(bones_tag):
    """bones_tag: the bones sign, 34x19 RGBA. The biscuit is lighter than on the button, or it would look like the wood"""
    im = bones_tag.copy(); h, w = im.shape[:2]
    edge = im[7, 5].copy()                               # the bone's outline
    for y in range(7, 14):                               # the board's own rows over the old bone
        im[y, 3:16] = im[y, 17]
    m = _inside(w, h)
    im[m] = (*B.LIGHT, 255)
    im[m & ~_inside(w, h, .5, 1.0)] = (*B.INSIDE, 255)
    im[m & ~_inside(w, h, -.5, -1.0)] = (*B.MID, 255)
    for x, y in ((7, 11), (11, 9)):
        im[y, x] = (*B.CARROT, 255)
    p = np.pad(m, 1)
    near = p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    im[near & ~m] = edge
    return im


if __name__ == '__main__':
    for look in ('day', 'night'):
        bones_tag = np.array(Image.open(os.path.join(MENU, f'bones_tag_{look}.png')).convert('RGBA'))
        Image.fromarray(tag(bones_tag)).save(os.path.join(MENU, f'snacks_tag_{look}.png'))
