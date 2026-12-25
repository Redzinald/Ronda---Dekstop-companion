"""Ronda's clothes for the kiss close-up: each piece as he wears it from the front (wearfront.py), its corners rounded, its outlines
thinned as he gets bigger, bent with his face from the sprite's to the close-up's, and set on the same pixel grid as he is."""
import math
import numpy as np, cv2
import wearfront as WF, items as I
import kissface as KF
import kiss as Q
U = 8                                                                    # picture px a unit after rounding the corners
OX, OY = 51 + 16, 24 + 16                                                # unit (0, 0) in wearfront's 128 px pictures


def scale2x(a):
    """the usual pixel-art doubling: rounds stair steps, keeps every colour"""
    v = a.view(np.uint32)[..., 0]; p = np.pad(v, 1, mode='edge')
    B, D, F, H_ = p[:-2, 1:-1], p[1:-1, :-2], p[1:-1, 2:], p[2:, 1:-1]
    o = np.repeat(np.repeat(v, 2, 0), 2, 1); g = (B != H_) & (D != F)
    o[0::2, 0::2] = np.where(g & (D == B), D, v); o[0::2, 1::2] = np.where(g & (B == F), F, v)
    o[1::2, 0::2] = np.where(g & (D == H_), D, v); o[1::2, 1::2] = np.where(g & (H_ == F), F, v)
    return o.view(np.uint8).reshape(*o.shape, 4)


def thin(big, one, d):
    """outlines and creases one sprite px wide would be four big pixels wide up close: leave about one"""
    lum = one[..., :3].astype(float) @ (.3, .59, .11); on = one[..., 3] > 200
    if not on.any() or d <= 0: return big
    lim = min(60, np.percentile(lum[on], 60) * .55)
    dk = on & (lum < lim)
    fat = cv2.dilate(cv2.erode(dk.astype(np.uint8), np.ones((2, 2), np.uint8), borderValue=0), np.ones((2, 2), np.uint8), anchor=(0, 0), borderValue=0) > 0
    line = dk & ~fat
    cols = {tuple(c) for c in one[line][:, :3]}
    L = np.zeros(big.shape[:2], bool); l8 = cv2.resize(cv2.dilate(line.astype(np.uint8), np.ones((3, 3), np.uint8)), None, fx=U, fy=U, interpolation=0) > 0
    for c in cols: L |= (big[..., :3] == c).all(-1) & (big[..., 3] > 200)
    f8 = cv2.resize(fat.astype(np.uint8), None, fx=U, fy=U, interpolation=0) > 0
    L &= l8 & ~f8
    body = (big[..., 3] > 200) & ~L
    if not body.any(): return big
    dist, lab = cv2.distanceTransformWithLabels((~body).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    out = cv2.distanceTransform((big[..., 3] > 0).astype(np.uint8), cv2.DIST_L2, 5)
    go = L & (out > 2.2) & ((dist <= 3 * d) | ((out < U + 3) & (dist <= 6 * d)))
    ys, xs = np.nonzero(body); at = np.zeros(lab.max() + 1, int); at[lab[ys, xs]] = np.arange(len(ys))
    r = big.copy(); k = at[lab[go]]; r[go] = big[ys[k], xs[k]]
    return r


_parts, _big, _done = {}, {}, set()
PLAIN = ('glasses', 'glasses_r', 'sixseven', 'sixseven_r', 'dogtags')       # digits and a chain: rounding would break them


def parts(key, lift):
    if (key, lift) not in _parts: _parts[key, lift] = WF.parts(key, {'ff': -lift[0], 'nf': -lift[1]})
    if key == 'cone' and (key, lift) in _parts and (key, lift) not in _done:  # clear plastic: no gaps where his ears were on the small sprite
        u, o = _parts[key, lift]; o = o.copy(); clear = (o[..., 3] == 0).astype(np.uint8); n, lab = cv2.connectedComponents(clear, connectivity=4)
        hole = (clear > 0) & (lab != lab[0, 0]); tint = (o[..., 3] > 0) & (o[..., 3] < 200)
        v, c = np.unique(o[tint], axis=0, return_counts=True); o[hole] = v[c.argmax()]; _parts[key, lift] = (u, o); _done.add((key, lift))
    return _parts[key, lift]


def big(key, which, lift, d, fill=False):
    k = (key, which, lift, round(d, 2), fill)
    if k not in _big:
        one = np.ascontiguousarray(parts(key, lift)[which])
        if fill: one = no_ear_holes(one)
        b = one
        if key in PLAIN: _big[k] = one.repeat(U, 0).repeat(U, 1); return _big[k]
        for _ in range(3): b = scale2x(np.ascontiguousarray(b))
        _big[k] = thin(b, one, d)
    return _big[k]


def ear_holes(key):
    """the lowest row (units) where his upright ears show in front of a hat, or None"""
    if key == 'santahat': return 6
    one = parts(key, (0, 0))[1]; on = one[..., 3] > 200; low = None
    for y in range(OY, OY + 9):
        xs = np.nonzero(on[y])[0]
        if len(xs) > 1 and any(not on[y, x] for s in (-1, 1) for x in range(OX + s * 6 - 1, OX + s * 6 + 2) if xs[0] < x < xs[-1]): low = y - OY + 1
    return low


def no_ear_holes(one):
    """a hat without the gaps his ears poke through; the ears he has at that size are cut out of it again"""
    on = one[..., 3] > 200; r = one.copy()
    for y in range(OY + 9):                                               # above his brow: close the gaps in each row
        xs = np.nonzero(on[y])[0]
        if len(xs) > 1:
            for x in range(xs[0], xs[-1]):
                if not on[y, x]: r[y, x] = one[y, xs[np.argmin(np.abs(xs - x))]]
    return r


def half(top, jaw, y):
    p = sorted((b, a) for a, b in top[4:] + jaw); return np.interp(y, [q[0] for q in p], [q[1] for q in p])


def fit(key, u, v, t, o, kind):
    """where on the sprite a spot of the bigger face belongs, for this piece: glasses move with his eyes, a hat with the top of his
    head, a chin strap with his jaw"""
    if I.BYKEY[key].slot == 'face': return u / (1 + .1 * t), v + .25 * t
    if key == 'helmet':
        jaw = KF.SHUT if kind == 'closed' else KF.mix2(KF.mix2(KF.FAR['jaw'], KF.SHUT, t), KF.NEAR['jaw'], o)
        w = Q.smooth(12, 16, v); y = v - .1 * o * np.clip(v - 18, 0, 12)
        return u * (1 + w * (half(KF.FAR['top'], KF.FAR['jaw'], y) / np.maximum(half(KF.mix2(KF.FAR['top'], KF.NEAR['top'], t), jaw, v), 1) - 1)), y + .5 * t * (1 - w)
    if key in ('cone', 'moonhelmet'): return u, v
    return u, v + .5 * t


def put(src, at, s, b, ang=0.0, fish=0.0, bend=None, ears=None):
    """like kiss.py's place, for a clothes picture: every pixel ends up one of the piece's own colours, so its colour swaps still work"""
    SS = 3; f = SS / b; n = Q.W // b * SS, Q.H // b * SS
    a = math.radians(ang); c, q = math.cos(a), math.sin(a)
    X, Y = np.meshgrid((np.arange(n[0], dtype=np.float32) + .5) / f - at[0], (np.arange(n[1], dtype=np.float32) + .5) / f - at[1])
    u, v = (c * X + q * Y) / s, (-q * X + c * Y) / s
    if fish:
        g = 1 - fish * np.exp(-(u * u + v * v) / 22.); u, v = u * g, v * g
    v = v + 22
    cut = None
    if ears:
        mk, low = ears; cut = (cv2.remap(mk, ((u - KF.X0) * KF.K).astype(np.float32), ((v - KF.Y0) * KF.K).astype(np.float32), cv2.INTER_NEAREST) > 0) & (v < low)
    if bend: u, v = bend(u, v)
    pal = np.unique(src[src[..., 3] > 0].reshape(-1, 4), axis=0)
    big = cv2.remap(src, ((u + OX) * U - .5).astype(np.float32), ((v + OY) * U - .5).astype(np.float32), cv2.INTER_NEAREST, borderValue=(0, 0, 0, 0))
    lab = np.zeros(big.shape[:2], np.int32)
    code = lambda z: z.astype(np.uint32) @ np.array([1, 256, 65536, 16777216], np.uint32)
    ks = code(pal); od = np.argsort(ks); lab = np.where(big[..., 3] > 0, od[np.searchsorted(ks[od], code(big)).clip(0, len(ks) - 1)] + 1, 0)
    if cut is not None: lab[cut] = 0
    # the commonest colour in each big pixel
    h, w = lab.shape[0] // SS, lab.shape[1] // SS
    cells = lab.reshape(h, SS, w, SS).transpose(0, 2, 1, 3).reshape(h, w, SS * SS)
    out = np.zeros((h, w, 4), np.uint8); busy = np.nonzero((cells > 0).sum(-1) > SS * SS // 2)
    if len(busy[0]):
        z = cells[busy]; cnt = (z[:, :, None] == z[:, None, :]).sum(-1) * (z > 0); best = z[np.arange(len(z)), cnt.argmax(1)]
        out[busy] = pal[best - 1]
    return out


def worn(key, cur):
    """the piece on the frame kiss.py just drew: (under his head, over his head), on his pixel grid"""
    if 'grown' in cur:
        s, nose, legs = cur['grown']; lift = (legs[0], legs[1]); res = []
        for one in WF.parts(key, {'ff': -legs[0], 'nf': -legs[1]}):
            im = np.zeros((Q.H, Q.W, 4), np.uint8); w = round(128 * s); g = cv2.resize(one, (w, w), interpolation=0)
            x, y = round(nose[0] - 51 * s) - round(16 * s), round(nose[1] - 46 * s) - round(16 * s); y1 = min(Q.H, y + w); im[y:y1, x:x + w] = g[:y1 - y]; res.append(im)
        return res
    lift, p, s, b = cur['under']; k, nose, s, b, tilt, fish = cur['over']; kind, _, ear, t, o = k
    u, v = parts(key, lift); d = float(Q.smooth(.1, .7, t))
    zero = np.zeros((Q.H // b, Q.W // b, 4), np.uint8)
    under = put(big(key, 0, lift, d), p, s, b) if u[..., 3].any() else zero
    over = zero
    if v[..., 3].any():
        low = ear_holes(key) if I.BYKEY[key].slot == 'head' and key not in ('cone', 'moonhelmet') else None
        over = put(big(key, 1, (0, 0), d, low is not None), nose, s, b, tilt, fish, lambda x, y: fit(key, x, y, t, o, kind), (ear_mask(t), low) if low and ear == 'up' else None)
    return under, over


_ears = {}


def ear_mask(t):
    if t not in _ears:
        e = KF.mix2(KF.FAR['ear'], KF.NEAR['ear'], t); _ears[t] = KF.mask(e) | KF.mask([(-x, y) for x, y in e])
    return _ears[t]


ORDER = ['paws', 'body', 'neck', 'face', 'head']


def alpha_over(dst, src):
    a = src[..., 3:].astype(np.float32) / 255; b = dst[..., 3:].astype(np.float32) / 255; o = a + b * (1 - a); m = src[..., 3] > 0
    c = (src[..., :3] * a + dst[..., :3] * b * (1 - a)) / np.maximum(o, 1e-4)
    dst[m, :3] = (c[m] + .5).astype(np.uint8); dst[m, 3] = (o[m][:, 0] * 255 + .5).astype(np.uint8)


def dressed(cur, keys, swap=None):
    """the frame with clothes on, whole screen"""
    b = cur['b']; im = cur['body'].copy(); w = [(k, *worn(k, cur)) for k in sorted(keys, key=lambda k: ORDER.index(I.BYKEY[k].slot))]
    rec = lambda k, a: a if not swap or k not in swap else swap[k](a)
    for k, u, _ in w: alpha_over(im, rec(k, u))
    if cur.get('head') is not None: Q.over(im, cur['head'])
    for k, _, o in w: alpha_over(im, rec(k, o))
    im = Q.up(im, b).copy()
    if cur.get('front') is not None: Q.over(im, Q.up(cur['front'], Q.G))
    if cur.get('glass') is not None: alpha_over(im, Q.up(cur['glass'], Q.G))
    for n, hb, x, y in cur.get('hearts', []):
        g = Q.heart_img(n, hb); h, wd = g.shape[:2]; x0, y0, x1, y1 = max(0, x), max(0, y), min(Q.W, x + wd), min(Q.H, y + h)
        if x1 > x0 and y1 > y0: alpha_over(im[y0:y1, x0:x1], g[y0 - y:y1 - y, x0 - x:x1 - x])
    return im
