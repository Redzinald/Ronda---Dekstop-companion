"""Ronda's Snacks button: one bone biscuit, like those in the user's photo. export_snack.py puts it into the app.
88 x 50 art pixels, saved at 2x (176 x 100) like the other icon_*.png files."""
import math
import numpy as np
from PIL import Image

W, H = 88, 50
hexc = lambda h: np.array([int(h[i:i+2], 16) for i in (1, 3, 5)] + [255], np.uint8)
OUT = hexc('#1c130f')                         # the other icons' outline
LIGHT, MID, BAKED = hexc('#f0cc92'), hexc('#d9a562'), hexc('#b0713a')
CARROT, CRUMB = hexc('#e8762c'), hexc('#a5682f')

CX, CY, DEG, SIZE = 44.0, 25.0, -27, .94
# the four round ends: along, across, radius (a little uneven, like cut and baked dough)
KNOBS = [(-18.6, -6.2, 7.3), (-19.2, 6.0, 6.9), (19.0, -5.9, 7.0), (18.4, 6.3, 7.4)]
CARROTS = [(-19, -5, 3), (-7, 1, 3), (5, -2, 3), (19, 3, 3)]          # along, across, pixels wide
CRUMBS = [(-18, 6), (-13, -1), (0, 1), (12, 1), (19, -6)]

yy, xx = np.mgrid[0:H, 0:W].astype(float)
ca, sa = math.cos(math.radians(DEG)), math.sin(math.radians(DEG))

def field(x, y):
    u, v = ((x - CX) * ca + (y - CY) * sa) / SIZE, (-(x - CX) * sa + (y - CY) * ca) / SIZE
    d = np.maximum(np.abs(u) - 18, np.abs(v + .5 * np.sin(u * .35)) - 6.3)
    for ku, kv, r in KNOBS:
        k = np.hypot(u - ku, v - kv) - r
        h = np.clip(.5 + .5 * (d - k) / 3, 0, 1)
        d = d * (1 - h) + k * h - 3 * h * (1 - h) * .5
    return d

def draw():
    im = np.zeros((H, W, 4), np.uint8)
    inside = field(xx + .5, yy + .5) < 0
    for _ in range(2):                                          # no single pixels sticking out of the edge
        p = np.pad(inside, 1).astype(int)
        inside &= (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) > 1
    im[inside] = MID
    im[inside & (field(xx - 1.2, yy - 2.2) >= 0)] = LIGHT        # lit edge, top left
    im[inside & (field(xx + 1.8, yy + 3.8) >= 0)] = BAKED        # browned edge, bottom right
    at = lambda u, v: (round(CX + (u * ca - v * sa) * SIZE - .5), round(CY + (u * sa + v * ca) * SIZE - .5))
    for u, v in CRUMBS:
        x, y = at(u, v); im[y, x:x + 2] = CRUMB
    for n, (u, v, w) in enumerate(CARROTS):
        x, y = at(u, v); im[y, x:x + w] = CARROT
        if w > 2: im[y + (1 if n % 2 else -1), x + (0 if n % 2 else w - 1)] = CARROT
    pad = np.pad(inside, 1)
    near = pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]
    im[near & ~inside] = OUT
    return im

if __name__ == '__main__':
    Image.fromarray(draw()).resize((W * 2, H * 2), 0).save('icon_snacks.png')
