"""Tiny pixel-art renderer: shapes -> material map -> outlined, textured, palette-locked sprite."""
import math
import numpy as np
from PIL import Image, ImageDraw

W, H = 80, 80

def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))

# ---- palette (sampled from the reference, then tidied) ----
OUTLINE_C = hexc('#0b0e12')
PAL = {
    'COAT':   ['#1b2028', '#2c333d', '#464f59', '#67717c', '#8f989f', '#b8bfc4', '#dde2e4'],
    'DARK':   ['#0f1318', '#1b2028', '#2c333d', '#464f59'],
    'TAN':    ['#4a2a1d', '#7d5640', '#b0805c', '#d2a37a', '#ecd1b0'],
    'WHITE':  ['#67717c', '#8f989f', '#b8bfc4', '#dde2e4', '#f4f6f6'],
    'MASK':   ['#0b0e12', '#151a20', '#232a33', '#3a424c'],
    'NOSE':   ['#050607', '#0b0e12', '#2c333d'],
    'EYE':    ['#1a0f0a', '#2a1810', '#4a2c1c'],
    'HL':     ['#ffffff'],
    'TONGUE': ['#7d3049', '#b9506f', '#dc7f97', '#efaabb'],
    'MOUTH':  ['#2a0f18', '#3f1724'],
    'EARIN':  ['#5a3528', '#8f5f4a', '#b98468', '#d4a185'],
    'OUT':    ['#0b0e12'],
    'LID':    ['#7d868e', '#a7afb5'],
    'PAW':    ['#4a2a1d', '#7d5640', '#b0805c', '#d2a37a', '#ecd1b0'],
    'PAPER':  ['#9aa3ab', '#d9dee2', '#ffffff'],
    'RED':    ['#7a1f2b', '#c23b4a', '#ef6f7c'],
    'BLUE':   ['#25406b', '#3f6fb0', '#7fb2ea'],
}
MATS = list(PAL.keys())
MID = {i + 1: m for i, m in enumerate(MATS)}           # material id -> name
MI = {m: i + 1 for i, m in enumerate(MATS)}            # name -> id
RGB = {m: [hexc(c) for c in cs] for m, cs in PAL.items()}

# ---- deterministic noise fields ----
_rng = np.random.default_rng(7)
FINE = _rng.random((256, 256))
_low = Image.fromarray((_rng.random((64, 64)) * 255).astype(np.uint8)).resize((256, 256), Image.BICUBIC)
BLOB = np.asarray(_low).astype(float) / 255.0


def texture(mat, n, b):
    """(palette, base index) for a material given fine noise n and blob noise b"""
    if mat == 'TAN' and n > 0.93: return ('COAT', 3 if n < 0.97 else 5)
    if mat == 'PAW':
        if n < 0.10: return ('TAN', 1)
        if n < 0.55: return ('TAN', 2)
        if n < 0.80: return ('TAN', 3)
        return ('WHITE', 3)
    if mat == 'DARK' and n > 0.66: return ('COAT', 2 if n < 0.8 else (3 if n < 0.93 else 4))
    return (mat, _tex(mat, n, b))


def _tex(mat, n, b):
    if mat == 'COAT':
        if b > 0.70: return 1 if n < 0.75 else 2
        if b > 0.62: return 2 if n < 0.6 else 3
        if n < 0.22: return 2
        if n < 0.55: return 3
        if n < 0.84: return 4
        if n < 0.96: return 5
        return 6
    if mat == 'DARK':
        return 1 if n < 0.7 else (2 if n < 0.93 else 3)
    if mat == 'TAN':
        if n < 0.12: return 1
        if n < 0.72: return 2
        if n < 0.92: return 3
        return 4
    if mat == 'WHITE':
        if n < 0.10: return 1
        if n < 0.35: return 2
        if n < 0.85: return 3
        return 4
    if mat == 'MASK':
        return 1 if n < 0.8 else 2
    if mat == 'EARIN':
        return 2 if n < 0.75 else 1
    if mat == 'TONGUE':
        return 1 if n < 0.0 else 2  # flat, shading does the work
    if mat in ('NOSE', 'MOUTH', 'EYE'):
        return 0
    if mat in ('PAPER', 'RED', 'BLUE', 'LID'):
        return 1
    return 0


# ---- geometry helpers ----
def ell(cx, cy, rx, ry, n=28):
    return [(cx + rx * math.cos(2 * math.pi * i / n), cy + ry * math.sin(2 * math.pi * i / n)) for i in range(n)]


def hull(pts):
    pts = sorted(set((round(x, 3), round(y, 3)) for x, y in pts))
    if len(pts) <= 2: return pts
    def cross(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p in pts:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], p) <= 0: lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(up) >= 2 and cross(up[-2], up[-1], p) <= 0: up.pop()
        up.append(p)
    return lo[:-1] + up[:-1]


def capsule(p1, r1, p2, r2):
    return hull(ell(p1[0], p1[1], r1, r1, 20) + ell(p2[0], p2[1], r2, r2, 20))


class Xf:
    """local -> canvas transform (rotate deg, uniform scale, mirror, translate)"""
    def __init__(self, ox, oy, ang=0.0, s=1.0, flip=False):
        self.ox, self.oy, self.a, self.s, self.f = ox, oy, math.radians(ang), s, flip

    def __call__(self, pts):
        c, sn = math.cos(self.a), math.sin(self.a)
        out = []
        for x, y in pts:
            if self.f: x = -x
            x, y = x * self.s, y * self.s
            out.append((self.ox + x * c - y * sn, self.oy + x * sn + y * c))
        return out

    def p(self, x, y):
        return self(([x, y],))[0]

    def sub(self, lx, ly, ang=0.0):
        """child transform anchored at local point, with extra rotation"""
        ox, oy = self.p(lx, ly)
        return Xf(ox, oy, math.degrees(self.a) + (-ang if self.f else ang), self.s, self.f)


class Layer:
    def __init__(self, shade=0, sep=True, anchor=(0, 0), outline=True):
        self.img = Image.new('L', (W, H), 0)
        self.d = ImageDraw.Draw(self.img)
        self.shade, self.sep, self.anchor, self.outline = shade, sep, anchor, outline

    def poly(self, pts, mat):
        self.d.polygon([(x - 0.5, y - 0.5) for x, y in pts], fill=MI[mat])

    def ell(self, cx, cy, rx, ry, mat, xf=None):
        pts = ell(cx, cy, rx, ry)
        self.poly(xf(pts) if xf else pts, mat)

    def cap(self, p1, r1, p2, r2, mat):
        self.poly(capsule(p1, r1, p2, r2), mat)

    def line(self, pts, mat, w=1):
        self.d.line([(round(x - 0.5), round(y - 0.5)) for x, y in pts], fill=MI[mat], width=w)

    def px(self, x, y, mat):
        xi, yi = int(math.floor(x)), int(math.floor(y))
        if 0 <= xi < W and 0 <= yi < H:
            self.img.putpixel((xi, yi), MI[mat])

    def chain(self, joints, radii, mats):
        for i in range(len(joints) - 1):
            self.cap(joints[i], radii[i], joints[i + 1], radii[i + 1], mats[min(i, len(mats) - 1)])


def _dil(m):
    o = m.copy()
    o[1:, :] |= m[:-1, :]; o[:-1, :] |= m[1:, :]
    o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]
    return o


def render(layers):
    """composite layers back-to-front -> RGBA numpy"""
    out = np.zeros((H, W, 4), np.uint8)
    occ = np.zeros((H, W), bool)
    for L in layers:
        mat = np.asarray(L.img)
        mask = mat > 0
        if not mask.any():
            continue
        if L.outline:
            ring = _dil(mask) & ~mask
            if not L.sep:
                ring &= ~occ
            out[ring] = (*OUTLINE_C, 255)
            occ |= ring
        # rim light: top edge lighter, bottom edge darker
        up = np.zeros_like(mask); up[1:, :] = mask[:-1, :]
        dn1 = np.zeros_like(mask); dn1[:-1, :] = mask[1:, :]
        dn2 = np.zeros_like(mask); dn2[:-2, :] = mask[2:, :]
        ax, ay = L.anchor
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            m = MID[mat[y, x]]
            if m == 'OUT':
                out[y, x] = (*OUTLINE_C, 255); continue
            n = FINE[(y - ay) % 256, (x - ax) % 256]
            b = BLOB[(y - ay) % 256, (x - ax) % 256]
            pm, idx = texture(m, n, b)
            if m not in ('HL', 'OUT', 'EYE', 'NOSE', 'MOUTH', 'LID'):
                if not up[y, x]: idx += 1
                if not dn1[y, x]: idx -= 1
                elif not dn2[y, x] and m in ('COAT', 'TAN', 'TONGUE'): idx -= 1 if n < 0.5 else 0
                idx += L.shade
            pal = RGB[pm]
            idx = max(0, min(len(pal) - 1, idx))
            out[y, x] = (*pal[idx], 255)
        occ |= mask
    return out


def to_img(arr):
    return Image.fromarray(arr, 'RGBA')


def ascii_sprite(rows, cmap):
    h, w = len(rows), max(len(r) for r in rows)
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in cmap:
                im.putpixel((x, y), (*hexc(cmap[ch]), 255))
    return im
