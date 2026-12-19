"""Cut-out rig built from the reference sprite: RotSprite rotation, compositing, outline repair."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import math
import numpy as np
from PIL import Image, ImageDraw
from parts import SRC, SH, SW, build, part_img

CW = CH = 96
GROUND = 92                       # y of the paw-bottom outline row
PARTS = {k: part_img(m) for k, m in build().items()}

PAL = np.load(HERE + '/pal30.npy').astype(np.uint8)
L = 'abcdefghijklmnopqrstuvwxyzABCD'
C = {ch: tuple(int(v) for v in PAL[i]) + (255,) for i, ch in enumerate(L)}
C['_'] = (0, 0, 0, 0)
C['M'] = (58, 20, 32, 255)        # mouth interior
C['P'] = (196, 104, 136, 255)     # tongue light
OUT = C['a']


# ---------------------------------------------------------------- RotSprite
def _pack(a):
    return (a[..., 0].astype(np.uint32) << 24) | (a[..., 1].astype(np.uint32) << 16) | \
           (a[..., 2].astype(np.uint32) << 8) | a[..., 3].astype(np.uint32)


def _unpack(p):
    return np.stack([(p >> 24) & 255, (p >> 16) & 255, (p >> 8) & 255, p & 255], -1).astype(np.uint8)


def scale2x(p):
    P = np.pad(p, 1, mode='edge')
    A, B, Cc, D, E = P[:-2, 1:-1], P[1:-1, 2:], P[1:-1, :-2], P[2:, 1:-1], P[1:-1, 1:-1]
    e0 = np.where((Cc == A) & (Cc != D) & (A != B), A, E)
    e1 = np.where((A == B) & (A != Cc) & (B != D), B, E)
    e2 = np.where((D == Cc) & (D != B) & (Cc != A), Cc, E)
    e3 = np.where((B == D) & (B != A) & (D != Cc), D, E)
    h, w = p.shape
    o = np.empty((h * 2, w * 2), p.dtype)
    o[0::2, 0::2], o[0::2, 1::2], o[1::2, 0::2], o[1::2, 1::2] = e0, e1, e2, e3
    return o


def rotsprite(img, pivot, ang):
    """rotate RGBA (H,W,4) clockwise by ang degrees about pivot; returns (img, new_pivot) same size frame"""
    if abs(ang) < 1e-6:
        return img, pivot
    h, w = img.shape[:2]
    px, py = pivot
    R = int(math.ceil(math.hypot(max(px, w - px), max(py, h - py)))) + 2
    D = 2 * R
    can = np.zeros((D, D, 4), np.uint8)
    ox, oy = R - int(round(px)), R - int(round(py))
    can[oy:oy + h, ox:ox + w] = img
    p = _pack(can)
    for _ in range(3):
        p = scale2x(p)
    big = Image.fromarray(_unpack(p), 'RGBA')
    big = big.rotate(-ang, resample=Image.NEAREST, center=(R * 8, R * 8))
    a = np.asarray(big)
    small = a[3::8, 3::8].copy()
    return small, (R, R)


# ---------------------------------------------------------------- canvas ops
class Canvas:
    def __init__(self):
        self.a = np.zeros((CH, CW, 4), np.uint8)

    def paste(self, img, pivot, target):
        """paste RGBA so that img pivot lands on target (canvas coords)"""
        h, w = img.shape[:2]
        ox, oy = int(round(target[0] - pivot[0])), int(round(target[1] - pivot[1]))
        x0, y0 = max(0, ox), max(0, oy)
        x1, y1 = min(CW, ox + w), min(CH, oy + h)
        if x1 <= x0 or y1 <= y0:
            return
        sub = img[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
        m = sub[..., 3] > 0
        self.a[y0:y1, x0:x1][m] = sub[m]

    def part(self, name, pivot, target, ang=0.0, img=None, flipx=False):
        src = PARTS.get(name) if img is None else img
        if flipx:
            src = src[:, ::-1]
            pivot = (src.shape[1] - 1 - pivot[0], pivot[1])
        r, pv = rotsprite(src, pivot, ang)
        self.paste(r, pv, target)

    def fill(self, pts, tex_box, tex_off=(0, 0), shade=1.0, ellipse=None):
        """fill polygon (or ellipse box) with coat texture: random 5x5 patches ('texture bombing')
        taken from the reference's torso inside tex_box (x0,y0,x1,y1)"""
        src = SRC if shade == 1.0 else darken(SRC, shade)
        origins = _origins(tex_box)
        m = Image.new('L', (CW, CH), 0)
        if ellipse:
            ImageDraw.Draw(m).ellipse(ellipse, fill=1)
        else:
            ImageDraw.Draw(m).polygon(pts, fill=1)
        ys, xs = np.nonzero(np.asarray(m))
        B = 5
        for y, x in zip(ys, xs):
            bx, by = (x + tex_off[0]) // B, (y + tex_off[1]) // B
            h = (bx * 73856093 ^ by * 19349663 ^ hash(tex_box) & 0xffff) % len(origins)
            ox, oy = origins[h]
            self.a[y, x] = src[oy + (y + tex_off[1]) % B, ox + (x + tex_off[0]) % B]

    def arc(self, box, a0, a1, ch='a'):
        m = Image.new('L', (CW, CH), 0)
        ImageDraw.Draw(m).arc(box, a0, a1, fill=1, width=1)
        self.a[np.asarray(m) > 0] = C[ch]

    def px(self, x, y, ch):
        self.a[y, x] = C[ch]

    def img(self):
        return Image.fromarray(repair(self.a), 'RGBA')


_ORI = {}


def _origins(box):
    if box not in _ORI:
        x0, y0, x1, y1 = box
        tor = PARTS['torso']
        lum = SRC[..., 0] * .3 + SRC[..., 1] * .59 + SRC[..., 2] * .11
        ok = (tor[..., 3] > 0) & (lum > 14)
        res = []
        for oy in range(y0, y1 - 4):
            for ox in range(x0, x1 - 4):
                if ok[oy:oy + 5, ox:ox + 5].all():
                    res.append((ox, oy))
        if not res:
            raise ValueError(f'no texture blocks in {box}')
        _ORI[box] = res
    return _ORI[box]


def _lum(a):
    return a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11


def repair(a):
    a = a.copy()
    for _ in range(2):
        op = a[..., 3] > 0
        P = np.pad(op, 1)
        nb = P[:-2, 1:-1].astype(int) + P[2:, 1:-1] + P[1:-1, :-2] + P[1:-1, 2:]
        # pinholes
        hole = ~op & (nb >= 3)
        a[hole] = OUT
        op = a[..., 3] > 0
        P = np.pad(op, 1)
        nb = P[:-2, 1:-1].astype(int) + P[2:, 1:-1] + P[1:-1, :-2] + P[1:-1, 2:]
        a[op & (nb == 0)] = 0                                  # lonely pixels
    # close the silhouette outline where an exposed pixel isn't dark
    op = a[..., 3] > 0
    light = op & (_lum(a) > 34)
    Lp = np.pad(light, 1)
    touch = Lp[:-2, 1:-1] | Lp[2:, 1:-1] | Lp[1:-1, :-2] | Lp[1:-1, 2:]
    a[~op & touch] = OUT
    return a


def darken(img, f=0.72):
    """shade a part darker (far-side limbs), snapped back to the palette"""
    out = img.copy()
    m = img[..., 3] > 0
    rgb = img[..., :3][m].astype(float) * f
    pal = PAL.astype(float)
    idx = ((rgb[:, None] - pal[None]) ** 2).sum(2).argmin(1)
    out[..., :3][m] = PAL[idx]
    return out


def crop_part(name, keep):
    """keep only pixels of a part where keep(x, y) is true (source coords)"""
    img = PARTS[name].copy()
    ys, xs = np.mgrid[0:SH, 0:SW]
    img[~keep(xs, ys)] = 0
    return img


def edit(img, rows, x0, y0):
    """overwrite pixels of a part image from a letter map ('.' = keep, '_' = clear)"""
    img = img.copy()
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            if ch != '.':
                img[y0 + j, x0 + i] = C[ch]
    return img
