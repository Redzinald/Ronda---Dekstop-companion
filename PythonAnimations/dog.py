"""Ronda v0.3 renderer: anatomy-driven silhouettes filled with the reference sprite's own textures.

Head, paws and tail are the reference pixels; body and legs are shapes built to breed proportions
(withers 44px, body 49px = 10:9, chest depth 24px, legs 7-9px thick) and textured with patches
sampled from the reference coat / leg pixels.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import math, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, HERE)
from parts import SRC, build                      # noqa: E402
from rig import rotsprite, darken, C, PAL         # noqa: E402
from heads import head as head_px                 # noqa: E402

W = H = 96
GROUND = 92
OUT = np.array(C['a'], np.uint8)
MASKS = build()
PART = {}
for k, m in MASKS.items():
    a = SRC.copy(); a[~m] = 0; PART[k] = a

LUM = SRC[..., 0] * .3 + SRC[..., 1] * .59 + SRC[..., 2] * .11


# ------------------------------------------------------------------ textures (patch bombing)
def _origins(mask, box, B):
    x0, y0, x1, y1 = box
    res = []
    for oy in range(y0, y1 - B + 1):
        for ox in range(x0, x1 - B + 1):
            if mask[oy:oy + B, ox:ox + B].all():
                res.append((ox, oy))
    assert res, box
    return res


_body = MASKS['torso'] & (LUM > 14)
_legs = (MASKS['ff_arm'] | MASKS['nh_leg'] | MASKS['fh_leg'] | MASKS['nf_arm']) & (LUM > 40)
_tanish = (SRC[..., 0].astype(int) - SRC[..., 2].astype(int) > 18) | (LUM > 150)
TEX = {
    'coat':   (SRC, 6, _origins(_body, (29, 24, 58, 44), 6)),
    'saddle': (SRC, 6, _origins(_body, (55, 21, 70, 40), 6)),
    'chest':  (SRC, 3, _origins(MASKS['torso'] & (LUM > 40), (17, 42, 29, 51), 3)),
    'tan':    (SRC, 3, _origins(_legs & _tanish, (12, 44, 72, 60), 3)),
}
TEX['coat_dk'] = (darken(SRC, 0.72), 6, TEX['coat'][2])
TEX['tan_dk'] = (darken(SRC, 0.66), 3, TEX['tan'][2])
TEX['saddle_dk'] = (darken(SRC, 0.72), 6, TEX['saddle'][2])


def tex_px(name, x, y, salt=0):
    src, B, ori = TEX[name]
    bx, by = x // B, y // B
    h = ((bx + 31 * salt) * 73856093 ^ (by + 17 * salt) * 19349663) % len(ori)
    ox, oy = ori[h]
    return src[oy + y % B, ox + x % B]


# ------------------------------------------------------------------ geometry
def ell(cx, cy, rx, ry, n=36):
    return [(cx + rx * math.cos(2 * math.pi * i / n), cy + ry * math.sin(2 * math.pi * i / n)) for i in range(n)]


def hull(pts):
    pts = sorted(set((round(x, 3), round(y, 3)) for x, y in pts))
    if len(pts) <= 2: return pts
    def cr(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p in pts:
        while len(lo) >= 2 and cr(lo[-2], lo[-1], p) <= 0: lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(up) >= 2 and cr(up[-2], up[-1], p) <= 0: up.pop()
        up.append(p)
    return lo[:-1] + up[:-1]


def capsule(p1, r1, p2, r2):
    return hull(ell(p1[0], p1[1], r1, r1, 24) + ell(p2[0], p2[1], r2, r2, 24))


def spline(pts, closed=True, k=8):
    """Catmull-Rom through points"""
    P = list(pts)
    n = len(P)
    out = []
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        p0 = P[(i - 1) % n] if closed else P[max(i - 1, 0)]
        p1, p2 = P[i], P[(i + 1) % n]
        p3 = P[(i + 2) % n] if closed else P[min(i + 2, n - 1)]
        for t in np.linspace(0, 1, k, endpoint=False):
            t2, t3 = t * t, t * t * t
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2
                                    + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    if not closed: out.append(P[-1])
    return out


def rasterize(poly):
    m = Image.new('L', (W, H), 0)
    ImageDraw.Draw(m).polygon([(x - .5, y - .5) for x, y in poly], fill=1)
    return np.asarray(m).astype(bool)


def rot(p, piv, ang):
    a = math.radians(ang)
    x, y = p[0] - piv[0], p[1] - piv[1]
    return (piv[0] + x * math.cos(a) - y * math.sin(a), piv[1] + x * math.sin(a) + y * math.cos(a))


# ------------------------------------------------------------------ layers
class Layer:
    """a group of pixels that gets one outline. sep=True draws its outline over what's below
    (internal contour); merge = mask where its outline is suppressed (blends into the parent)."""

    def __init__(self, sep=True, rim=True, side=False):
        self.side = side
        self.rgba = np.zeros((H, W, 4), np.uint8)
        self.mask = np.zeros((H, W), bool)
        self.sep, self.rim = sep, rim
        self.merge = np.zeros((H, W), bool)
        self.fixed = np.zeros((H, W), bool)       # pasted pixel art: no rim shading

    def fill(self, mask, tex, salt=0, at=(0, 0)):
        """at: where the texture is pinned. Pin it to the part it covers (the body's offset, a paw's heel) so a
        moving part keeps its speckles instead of sliding through a texture fixed to the canvas"""
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            self.rgba[y, x] = tex_px(tex, x - at[0], y - at[1], salt)
        self.mask |= mask
        self.fixed &= ~mask

    def shape(self, poly, tex, salt=0, at=(0, 0)):
        self.fill(rasterize(poly), tex, salt, at)

    def paste(self, img, pivot, target, ang=0.0, flipx=False, flipy=False, shade=1.0):
        src = img
        if flipx:
            src = src[:, ::-1]; pivot = (src.shape[1] - 1 - pivot[0], pivot[1])
        if flipy:
            src = src[::-1]; pivot = (pivot[0], src.shape[0] - 1 - pivot[1])
        if shade != 1.0:
            src = darken(src, shade)
        r, pv = rotsprite(src, pivot, ang)
        h, w = r.shape[:2]
        ox, oy = int(round(target[0] - pv[0])), int(round(target[1] - pv[1]))
        for yy in range(h):
            ty = oy + yy
            if not 0 <= ty < H: continue
            for xx in range(w):
                tx = ox + xx
                if 0 <= tx < W and r[yy, xx, 3]:
                    self.rgba[ty, tx] = r[yy, xx]; self.mask[ty, tx] = True; self.fixed[ty, tx] = True

    def paste_leaning(self, img, pivot, target, ang, shade=1.0):
        """lean a pasted part by sliding whole rows sideways instead of rotating it: the rows at the pivot (a
        planted paw) stay put and every row keeps its own pixels, so the part doesn't flicker from frame to frame"""
        src = darken(img, shade) if shade != 1.0 else img
        lean = math.tan(math.radians(ang))
        ox, oy = math.floor(target[0] - pivot[0] + 0.5), math.floor(target[1] - pivot[1] + 0.5)
        for yy in range(src.shape[0]):
            ty = oy + yy
            if not 0 <= ty < H: continue
            dx = math.floor((pivot[1] - yy) * lean + 0.5)
            for xx in range(src.shape[1]):
                tx = ox + xx + dx
                if 0 <= tx < W and src[yy, xx, 3]:
                    self.rgba[ty, tx] = src[yy, xx]; self.mask[ty, tx] = True; self.fixed[ty, tx] = True

    def merge_poly(self, poly):
        self.merge |= rasterize(poly)


def _dil(m):
    o = m.copy()
    o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]
    return o


LIGHT = [np.array(C[k], np.uint8) for k in ('C', 'B', 'z')]
LIGHT_TAN = [np.array(C[k], np.uint8) for k in ('y', 'C', 'y', 'w', 'C')]


def compose(layers):
    out = np.zeros((H, W, 4), np.uint8)
    occ = np.zeros((H, W), bool)
    for L in layers:
        m = L.mask
        if not m.any(): continue
        lum = L.rgba[..., 0] * .3 + L.rgba[..., 1] * .59 + L.rgba[..., 2] * .11
        # pasted reference pieces already carry their 1px outline: only ring non-dark edge pixels
        ring = _dil(m & (~L.fixed | (lum > 30))) & ~m
        if not L.sep:
            ring &= ~occ
        ring &= ~L.merge
        # ring pixels next to the layer's own pasted outline are already dark: skip doubling
        out[ring] = (*OUT[:3], 255)
        occ |= ring
        px = L.rgba.copy()
        if L.rim:
            up = np.zeros_like(m); up[1:] = m[:-1]
            dn = np.zeros_like(m); dn[:-1] = m[1:]
            soft = ~L.fixed
            top = m & ~up & soft
            ys, xs = np.nonzero(top)
            for y, x in zip(ys, xs):          # light rim along top edges (as on the reference's back)
                if ((x * 7 + 3) * 2654435761 >> 7) % 7 < 3:
                    px[y, x] = LIGHT[x % 3]
            bot = m & ~dn & soft
            px[bot] = darken(px[bot][None], 0.78)[0]
        if L.side:
            soft = ~L.fixed
            lf = np.zeros_like(m); lf[:, 1:] = m[:, :-1]
            rt = np.zeros_like(m); rt[:, :-1] = m[:, 1:]
            edge_l = m & ~lf & soft
            edge_r = m & ~rt & soft
            ys, xs = np.nonzero(edge_l)
            for y, x in zip(ys, xs):
                px[y, x] = LIGHT_TAN[(x * 3 + y) % len(LIGHT_TAN)]
            px[edge_r] = darken(px[edge_r][None], 0.62)[0]
        out[m] = px[m]
        occ |= m
    return repair(out)


def repair(a):
    a = a.copy()
    for _ in range(2):
        op = a[..., 3] > 0
        P = np.pad(op, 1)
        nb = P[:-2, 1:-1].astype(int) + P[2:, 1:-1] + P[1:-1, :-2] + P[1:-1, 2:]
        a[~op & (nb >= 3)] = (*OUT[:3], 255)
        op = a[..., 3] > 0
        P = np.pad(op, 1)
        nb = P[:-2, 1:-1].astype(int) + P[2:, 1:-1] + P[1:-1, :-2] + P[1:-1, 2:]
        a[op & (nb == 0)] = 0
    op = a[..., 3] > 0
    lum = a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11
    light = op & (lum > 34)
    Lp = np.pad(light, 1)
    touch = Lp[:-2, 1:-1] | Lp[2:, 1:-1] | Lp[1:-1, :-2] | Lp[1:-1, 2:]
    a[~op & touch] = (*OUT[:3], 255)
    return a


# ------------------------------------------------------------------ reference pixel pieces
def crop(img, x0, y0, x1, y1):
    return img[y0:y1, x0:x1].copy()


FPAW_BIG = crop(PART['ff_paw'], 2, 51, 15, 59)       # 13x8, toes left; sole row = 7 (y58)
for (_y, _x) in [(1, 9), (1, 10), (2, 7), (2, 8)]:     # top outline at the heel (src rows 52-53)
    FPAW_BIG[_y, _x] = 0
FPAW_BIG_PIV = (11, 7)                              # back of the heel at the sole
FPAW_SM = crop(PART['nf_paw'], 11, 56, 24, 63)       # 13x7; sole row 6 (y62)
FPAW_SM_PIV = (10, 6)
HPAW = crop(PART['nh_leg'], 62, 56, 73, 62)          # 11x6; sole row 5 (y61)
HPAW_PIV = (8, 5)
HLOW = crop(PART['nh_leg'], 62, 47, 73, 62)          # hock -> rear pastern -> paw, exact reference pixels
HLOW_TOP = (6, 0)                                    # top centre (hock)
HLOW_PIV = (8, 14)                                   # heel at the sole
TAIL = PART['tail']
TAIL_BASE = (68, 23)


def head_layer(eyes='open', mouth='closed', at=(33, 39), tilt=0.0):
    L = Layer(sep=False, rim=False)
    L.paste(head_px(eyes, mouth), (28, 29), at, tilt)
    return L
