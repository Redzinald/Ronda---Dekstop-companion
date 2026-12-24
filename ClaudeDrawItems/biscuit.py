"""Ronda's snack: the bone biscuit from the Snacks button, small enough for his mouth. It's the cursor while you hold it.

snack_cursor.png  24x20 art px, shown at 2x (48x40): the biscuit tilted like on the button. The point of the cursor (the
                  hot spot) is its middle, art px (12, 10).
biscuit_img(ang, eaten)  the biscuit turned to any angle, drawn at that angle (not a rotated picture). eaten: how many px of
                  its left end are bitten off."""
import math
import numpy as np

hexc = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))
INK = hexc('#1c130f')                                    # the Snacks button's colours; none is one of the dog's
LIGHT, MID, BAKED = hexc('#f0cc92'), hexc('#d9a562'), hexc('#b0713a')
CARROT, CRUMB = hexc('#e8762c'), hexc('#a5682f')
INSIDE = hexc('#f7deb0')                                 # where it's broken
SIZE = 31
KNOBS = [(-6.9, -2.35, 2.75), (-7.1, 2.3, 2.6), (7.1, -2.25, 2.6), (6.9, 2.4, 2.8)]       # along, across, radius
SPOTS = [(-7, -2, CARROT), (-6, -2, CARROT), (-2, 1, CARROT), (3, -1, CARROT), (4, -1, CARROT), (7, 2, CARROT),
         (-7, 3, CRUMB), (0, -1, CRUMB), (6, -3, CRUMB)]
_DONE = {}


def _field(u, v):
    d = np.maximum(np.abs(u) - 6.6, np.abs(v) - 2.35)
    for ku, kv, r in KNOBS:
        k = np.hypot(u - ku, v - kv) - r
        h = np.clip(.5 + .5 * (d - k) / 1.2, 0, 1)
        d = d * (1 - h) + k * h - 1.2 * h * (1 - h) * .5
    return d


def biscuit_img(ang=0.0, eaten=0.0):
    """31x31, its middle is pixel (15, 15). ang in degrees clockwise; eaten px gone from the left end"""
    key = (round(ang), eaten)
    if key in _DONE:
        return _DONE[key]
    a = math.radians(key[0]); ca, sa = math.cos(a), math.sin(a)
    c = SIZE // 2
    yy, xx = np.mgrid[0:SIZE, 0:SIZE].astype(float)

    def solid(dx=0.0, dy=0.0):
        x, y = xx - c - dx, yy - c - dy
        u, v = x * ca + y * sa, -x * sa + y * ca
        m = _field(u, v) < 0
        if eaten:
            m &= u > -9.9 + eaten + .9 * np.sin(v * 2.1 + 1)             # an uneven break
        return m, u, v
    inside, u, v = solid()
    for _ in range(2):
        p = np.pad(inside, 1).astype(int)
        inside &= (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) > 1
    im = np.zeros((SIZE, SIZE, 4), np.uint8)
    im[inside] = (*MID, 255)
    im[inside & ~solid(.7, 1.3)[0]] = (*LIGHT, 255)                       # lit from above
    im[inside & ~solid(-.7, -1.3)[0]] = (*BAKED, 255)                     # browned underneath
    if eaten:
        im[inside & (u < -9.9 + eaten + .9 * np.sin(v * 2.1 + 1) + 1.1)] = (*INSIDE, 255)
    for su, sv, col in SPOTS:
        x, y = round(c + su * ca - sv * sa), round(c + su * sa + sv * ca)
        if inside[y, x] and (not eaten or su > -8.4 + eaten):
            im[y, x] = (*col, 255)
    pad = np.pad(inside, 1)
    near = pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]
    im[near & ~inside] = (*INK, 255)
    _DONE[key] = im
    return im


CURSOR_ANG, CURSOR_SIZE, HOT = -27, (24, 20), (12, 10)


def cursor_img():
    b, c = biscuit_img(CURSOR_ANG), SIZE // 2
    w, h = CURSOR_SIZE
    return b[c - HOT[1]:c - HOT[1] + h, c - HOT[0]:c - HOT[0] + w].copy()
