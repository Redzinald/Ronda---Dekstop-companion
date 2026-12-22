"""Head art for the turning dog: which drawing to use for a head yaw, and where it sits on the rotated neck.
All heads are built facing left (as the sprites are) and flipped about the turn axis when he faces right."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from dog import Layer
from rig import C
import anim as A
import side_turn as ST
import head_turn as HT
import front_head2 as FH
import look as LK
from turn3d import CX, project

# face-on barking mouth: the lip line opens into a dark mouth with the tongue at the bottom
_code_grid = HT.code_grid


def _code_grid_bark(mouth='closed', eyes='open'):
    g = _code_grid('closed' if mouth == 'bark' else mouth, eyes)
    if mouth == 'bark':
        for y, x0, s in ((24, 10, "aMMMMMa"), (25, 10, "aMPPPMa"), (26, 11, "aPPPa"), (27, 12, "aaa")):
            for i, ch in enumerate(s):
                g[y][x0 + i] = ch
    return g


HT.code_grid = _code_grid_bark

CHIN = LK.CHIN                    # (28, 51) chin of the face-on head
SKULL = (26.0, 34.0)              # back-of-skull centre for the rear head


def _mask_px(x, y):
    return np.array(FH._pick('#', x, y), np.uint8)


def back34_img(k=0.32):
    """side head turned a little away from you: eye hidden, the backs of the ears, muzzle foreshortened"""
    img = ST.build(k, 'open', 'closed')
    shut = ST.build(k, 'closed', 'closed')
    eye = (img != shut).any(-1)
    out = img.copy()
    ys, xs = np.nonzero(eye | ((shut != img).any(-1)))
    for y, x in zip(ys, xs):
        out[y, x] = _mask_px(x, y)
    # eye lid pixels of the closed variant also go dark
    lum = out[..., 0] * .3 + out[..., 1] * .59 + out[..., 2] * .11
    tan = (out[..., 0].astype(int) - out[..., 2].astype(int) > 40) & (out[..., 3] > 0)
    yy, xx = np.mgrid[0:out.shape[0], 0:out.shape[1]]
    ears = tan & (yy <= 25)
    for y, x in zip(*np.nonzero(ears)):
        out[y, x] = _mask_px(x, y)
    return out


REAR = ["..a..............a..",
        "..aa............aa..",
        ".a#a............a#a.",
        ".a##a..........a##a.",
        ".a##a..........a##a.",
        ".a###a........a###a.",
        ".a####aaaaaaaa####a.",
        "..a##############a..",
        "..a##############a..",
        "..a##############a..",
        "..a##############a..",
        "..a##############a..",
        "...a############a...",
        "...a############a...",
        "....a##########a....",
        ".....a########a.....",
        "......a######a......"]
REAR_C = (10, 10)                  # grid point placed on the skull centre


def rear_img():
    h, w = len(REAR), len(REAR[0])
    img = np.zeros((h, w, 4), np.uint8)
    for y, row in enumerate(REAR):
        for x, ch in enumerate(row):
            if ch == 'a':
                img[y, x] = C['a']
            elif ch == '#':
                img[y, x] = _mask_px(x, y)
    # blue roan speckle on the back of the skull and neck (the black mask is on the face side)
    for y in range(8, h):
        for x in range(3, w - 3):
            if img[y, x, 3] and img[y, x, 0] != C['a'][0] and (((x * 92837111) ^ (y * 689287499)) >> 3) % 7 < 2:
                img[y, x] = C['x'] if (x * 3 + y) % 3 else C['B']
    return img


def flip_layer(L):
    out = Layer(L.sep, L.rim, L.side)
    for name in ('rgba', 'mask', 'merge', 'fixed'):
        src = getattr(L, name)
        dst = np.zeros_like(src)
        for x in range(src.shape[1]):
            xx = int(round(2 * CX - 1 - x))
            if 0 <= xx < src.shape[1]:
                dst[:, xx] = src[:, x]
        setattr(out, name, dst)
    return out


def _rot_pt(p, yaw, curl, dy=0.0):
    u, v, d = project(np.array([[p[0], p[1], 0.0, 0, 0]], float), yaw, curl, dy)
    return float(u[0]), float(v[0]), float(d[0])


def head_layer(psi, yaw, curl=0.0, dy=0.0, eyes='open', mouth='closed', ndy=0.0):
    """psi: head yaw (deg); yaw/curl: the body's, for where the neck carries the head.
    Returns (Layer, behind_body)."""
    psi %= 360.0
    right = 90.0 < psi < 270.0
    pl = (180.0 - psi) % 360.0 if right else psi          # the same view, facing left
    face = (CHIN, 'chin')
    if 84 <= pl <= 96 or 264 <= pl <= 276:
        kind = 'front' if pl < 180 else 'rear'
    elif pl < 18 or pl > 345:
        kind = 'side'
    elif pl < 40:
        kind = 'st22'
    elif pl < 58:
        kind = 'st42'
    elif pl < 76:
        kind = 'ht20'
    elif pl < 84:
        kind = 'ht9'
    elif pl > 282:
        kind = 'back34'
    else:
        kind = 'rear'
    anchor = {'side': A.HEAD_AT, 'st22': A.HEAD_AT, 'st42': A.HEAD_AT, 'back34': A.HEAD_AT,
              'ht20': CHIN, 'ht9': CHIN, 'front': CHIN, 'rear': SKULL}[kind]
    u, v, d = _rot_pt(anchor, yaw, curl, dy)
    v += ndy
    if right:
        u = 2 * CX - u
    L = Layer(sep=False, rim=False)
    if kind in ('side', 'st22', 'st42', 'back34'):
        img = {'side': lambda: A.head_img(eyes, mouth), 'st22': lambda: ST.build(0.22, eyes, mouth),
               'st42': lambda: ST.build(0.42, eyes, mouth), 'back34': lambda: back34_img(0.32)}[kind]()
        dx = {'side': 0, 'st22': 1, 'st42': 2, 'back34': 1}[kind]
        L = A.head_layer(img, (u - (A.HEAD_AT[0] - anchor[0]) + dx, v - (A.HEAD_AT[1] - anchor[1])), 0.0)
    elif kind in ('ht20', 'ht9', 'front'):
        th = {'ht20': 20, 'ht9': 9, 'front': 0}[kind]
        img = HT.build(th, mouth if mouth in ('closed', 'tongue', 'bark') else ('bark' if mouth == 'yawn' else 'closed'), eyes, LK.WIDTH)
        L.paste(img, HT.ANCHOR, (u, v))
    else:
        img = rear_img()
        L.paste(img, REAR_C, (u, v))
    if right:
        L = flip_layer(L)
    behind = kind in ('rear', 'back34') or d < -4
    return L, behind, kind
