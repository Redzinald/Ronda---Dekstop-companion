"""Ronda's empty bowl at any tilt, in bowl.py's shape and colours: a small solid of revolution, looked up a ray at a time.
bowl.py's pictures stay the ones used whenever it stands on the floor."""
import math
import numpy as np
import bowl as B

R, RB, HT, TH = 11.4, 7.1, 9.0, 2.2             # rim radius, foot radius, height, wall thickness (px)
FLOOR_H = 2.2                                    # inside floor above the foot
SIZE, C, SUB = 57, 28, 5                         # picture size, pixel of the grip point, samples a side
NEAR = 2.6                                       # half the width of his muzzle: wall nearer to you than this is in front of it
GRIP = (R - 1.3, 0.0, HT)                        # the bit of rim he holds (bowl coords: x forward-back, y to you, z up)
PAW = B.PAL['paw']
# the paw print: ovals on the wall (px round it from the side that faces you, height, half sizes): four toes and a pad
PRINT = [(-2.6, 5.5, .75, .8), (-0.75, 6.5, .75, .85), (0.75, 6.5, .75, .85), (2.6, 5.5, .75, .8), (0, 4.3, 1.9, 1.35), (0, 3.1, 1.0, .7)]
_CACHE = {}


def _r(h):
    t = np.clip((HT - h) / HT, 0, 1)
    return R - (R - RB) * t ** 1.6


def view(phi, elev):
    """rows: where the bowl's x, y, z axes go on the screen (x right, y down, z to you)"""
    e, a = math.radians(elev), math.radians(phi)
    ax, ay, az = (1, 0, 0), (0, math.sin(e), math.cos(e)), (0, -math.cos(e), math.sin(e))
    c, s = math.cos(a), math.sin(a)
    turn = lambda v: (v[0] * c - v[1] * s, v[0] * s + v[1] * c, v[2])
    return np.array([turn(ax), turn(ay), turn(az)])


def point(p, phi, elev):
    """a bowl point on the screen, relative to the grip"""
    q = (np.array(p) - np.array(GRIP)) @ view(phi, elev)
    return q[0], q[1]


def picture(phi, elev):
    """(back, front): RGBA pictures whose pixel (C, C) is the grip point. phi: turned clockwise in the picture (minus: his
    far edge hangs down); elev: how far its opening is turned to you (15 = as it stands on the floor)"""
    key = (round(phi, 1), round(elev, 1))
    if key in _CACHE:
        return _CACHE[key]
    M = view(phi, elev)
    n = SIZE * SUB
    v = (np.arange(n) + 0.5) / SUB - 0.5 - C
    sx, sy = np.meshgrid(v, v)
    origin = np.array(GRIP) @ M                                    # screen position of the grip
    sx, sy = sx + origin[0], sy + origin[1]
    inv = M.T                                                      # screen -> bowl
    hit = np.zeros(sx.shape, bool)
    P = np.zeros(sx.shape + (3,))
    for z in np.arange(20, -20, -0.2):
        q = np.stack([sx, sy, np.full_like(sx, z)], -1) @ np.linalg.inv(M)
        h, rad = q[..., 2], np.hypot(q[..., 0], q[..., 1])
        ro = _r(h)
        solid = (h >= 0) & (h <= HT) & (rad <= ro) & ~((h > FLOOR_H) & (rad < ro - TH))
        new = solid & ~hit
        P[new] = q[new]; hit |= new
    x, y, h = P[..., 0], P[..., 1], P[..., 2]
    rad, ro = np.hypot(x, y), _r(h)
    lip = hit & (h > HT - 0.95) & (rad > ro - TH - 0.1)
    inside = hit & ~lip & (rad < ro - 0.8) & (h > FLOOR_H - 0.3)
    foot = hit & ~lip & ~inside & (h < 0.35) & (rad < RB - 0.4)
    wall = hit & ~lip & ~inside & ~foot
    # which way the wall faces on the screen
    nb = np.stack([x / np.maximum(rad, .01), y / np.maximum(rad, .01), np.full_like(x, -0.45)], -1) / math.hypot(1, .45)
    ns = nb @ M
    cat = np.zeros(sx.shape, int)
    names = [None, 'rim', 'body', 'shade', 'hi', 'paw', 'in_wall', 'in_shadow', 'in_floor']
    cat[lip] = 1
    cat[wall] = 2
    cat[wall & (ns[..., 0] > 0.36 + 0.35 * (abs(phi) / 60))] = 3
    cat[foot] = 3
    az = np.arctan2(x, y) * 9.0
    paw = np.zeros_like(hit)
    for pa, ph, ra, rh in PRINT:
        paw |= wall & (((az - pa) / ra) ** 2 + ((h - ph) / rh) ** 2 <= 1)
    deep = HT - h                                                    # the inside: dark under the rim, light toward the middle
    cat[inside] = 8
    cat[inside & (deep < 2.7)] = 6
    cat[inside & (deep < 1.75)] = 7
    shine = wall & (np.abs(az + 7.6 - (HT - h) * .35) < 0.8) & (h > HT - 3.4) & (h < HT - 1) & (abs(phi) < 25)
    cat[shine] = 4
    front = hit & (y > NEAR) & ~inside
    out = []
    count = lambda m: m.reshape(SIZE, SUB, SIZE, SUB).sum((1, 3))
    total = count(hit)
    solid = total >= SUB * SUB / 2
    for _ in range(2):                                              # no single pixels sticking out
        p = np.pad(solid, 1).astype(int)
        solid &= (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) > 1
    votes = np.stack([count(cat == k) for k in range(1, 9)], -1)
    best = votes.argmax(-1) + 1
    best[count(paw) >= 0.42 * SUB * SUB] = 5
    isfront = count(front) * 2 >= total
    imgs = [np.zeros((SIZE, SIZE, 4), np.uint8) for _ in range(2)]
    ring = np.zeros_like(solid)
    ring[1:] |= solid[:-1]; ring[:-1] |= solid[1:]; ring[:, 1:] |= solid[:, :-1]; ring[:, :-1] |= solid[:, 1:]
    ring &= ~solid
    for Y, X in zip(*np.nonzero(solid)):
        imgs[int(isfront[Y, X])][Y, X] = (*B.PAL[names[best[Y, X]]], 255)
    for Y, X in zip(*np.nonzero(ring)):                                 # the outline goes with the part it touches
        nb4 = [(Y + a, X + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= Y + a < SIZE and 0 <= X + b < SIZE and solid[Y + a, X + b]]
        imgs[int(any(isfront[q] for q in nb4))][Y, X] = (*B.PAL['out'], 255)
    _CACHE[key] = tuple(imgs)
    return _CACHE[key]
