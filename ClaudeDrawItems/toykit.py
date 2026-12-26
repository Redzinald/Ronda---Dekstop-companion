"""Toys for Ronda: draws the disc, the squeaky duck and the rope, and puts them in his jaws.

None of the toys' colours is one of the dog's, so coat swaps leave them alone. Everything is drawn at its angle (not a
rotated picture). A toy he holds sits behind his near lip and in front of the far one: it's drawn over his head, but
only where the head leaves room (outside its outline, or in the open mouth)."""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import dog as D, heads, anim as A, feed, base, walk, fall, run, sleep, bone as BN, offer as O, ballchase as BC, happy as HP
import paw_shake, tricks, flip
from dog import Layer

hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
DISC_INK, DUCK_INK, ROPE_INK = hx('0a1c3a'), hx('2b1c02'), hx('2a1a2e')
SUB = 5


def grid(n):
    N = n * SUB; yy, xx = np.mgrid[0:N, 0:N]
    return (xx + .5) / SUB - .5 - n // 2, (yy + .5) / SUB - .5 - n // 2


def finish(idx, cols, ink, n, need=.5):
    """supersampled colour indices (-1 empty) -> pixels: the most common colour of each cell, a 1 px ink ring round it"""
    k = len(cols); cells = np.stack([(idx == i).reshape(n, SUB, n, SUB).sum((1, 3)) for i in range(k)], -1)
    body = cells.sum(-1) >= SUB * SUB * need; img = np.zeros((n, n, 4), np.uint8); best = cells.argmax(-1)
    for y, x in zip(*np.nonzero(body)): img[y, x] = (*cols[best[y, x]], 255)
    r = np.zeros_like(body); r[1:] |= body[:-1]; r[:-1] |= body[1:]; r[:, 1:] |= body[:, :-1]; r[:, :-1] |= body[:, 1:]
    img[r & ~body] = (*ink, 255); return img


# ---------------------------------------------------------------- the disc
DISC_R, DISC_C = 8.6, [hx(c) for c in ('1b478f', '2a68c4', '3f8ae6', '9cc9ff', 'ffd65a', 'e8b12a', 'f4fbff')]
_disc = {}


def disc_img(ang=0.0, opening=2.2, spin=0.0):
    """ang: tilt in the picture (clockwise). opening: half height of its top seen from the side (0.8 edge on, 2.5 from a
    little above). spin: where the white mark on the rim is, degrees"""
    key = (round(ang / 3) * 3, round(opening * 5) / 5, round(spin / 30) % 12)
    if key in _disc: return _disc[key]
    n = 25; x, y = grid(n); a = math.radians(key[0]); u, v = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)
    o = key[1]; T = 1.9; top = -T / 2; idx = np.full(x.shape, -1)
    halfw = np.sqrt(np.maximum(0, 1 - (u / DISC_R) ** 2)); inside = np.abs(u) < DISC_R
    lo, hi = top - o * halfw, top + o * halfw + T * (.35 + .65 * np.minimum(1, halfw * 2.2))
    idx[inside & (v >= lo) & (v <= hi)] = 0
    idx[inside & (v > top + o * halfw) & (v < top + o * halfw + T * .55)] = 1
    plate = (u / DISC_R) ** 2 + ((v - top) / o) ** 2 < 1; idx[plate] = 2
    idx[plate & (v < top - o * halfw * .45) & (u < 2)] = 3
    if o >= 1.4:
        c = (u / 4.4) ** 2 + ((v - top) / (o * .52)) ** 2 < 1; idx[c] = 4; idx[c & (v > top + o * .12)] = 5
        s = math.radians(key[2] * 30); mu, mv = math.cos(s) * 6.6, top + math.sin(s) * o * .74
        idx[((u - mu) / 1.5) ** 2 + ((v - mv) / max(.75, o * .3)) ** 2 < 1] = 6
    _disc[key] = finish(idx, DISC_C, DISC_INK, n, .45); return _disc[key]


_wheel = {}


def wheel_img(spin=0.0):
    """the disc on its edge, seen from the side as it rolls: round, its underside dark, the white mark going round"""
    k = round(spin / 15) % 24
    if k in _wheel: return _wheel[k]
    n = 25; x, y = grid(n); r = np.hypot(x, y); idx = np.full(x.shape, -1); lit = -.5 * x - .8 * y
    idx[r < DISC_R] = 2; idx[(r < DISC_R) & (r > DISC_R - 1.7)] = 1; idx[(r < DISC_R) & (r > DISC_R - 1.7) & (lit > 4)] = 3; idx[(r < DISC_R) & (r > DISC_R - 1.7) & (lit < -5)] = 0
    idx[r < 4.6] = 4; idx[(r < 4.6) & (lit < -1.2)] = 5; idx[r < 1.1] = 2
    for t in (0, 180):
        a = math.radians(k * 15 + t); u, v = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a); idx[(np.abs(u - 5.8) < 1.0) & (np.abs(v) < (1.7 if t == 0 else .7))] = 6
    _wheel[k] = finish(idx, DISC_C, DISC_INK, n, .45); return _wheel[k]


# ---------------------------------------------------------------- the duck
DUCK_C = [hx(c) for c in ('b97f0a', 'e6ab12', 'ffd326', 'fff08c', 'e2701a', 'f58f2c', '17141a')]
_duck = {}
DUCK_BOTTOM = 6.0


def duck_img(ang=0.0, sq=0.0):
    """a rubber duck facing left. sq 0 to 1: how far it's squeezed (flatter and wider, resting on the same bottom)"""
    key = (round(ang / 4) * 4, round(sq * 4) / 4)
    if key in _duck: return _duck[key]
    n = 27; x, y = grid(n); a = math.radians(key[0]); u, v = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)
    s = key[1]; u = u / (1 + .24 * s); v = DUCK_BOTTOM - (DUCK_BOTTOM - v) / (1 - .46 * s)
    E = lambda cx, cy, rx, ry: ((u - cx) / rx) ** 2 + ((v - cy) / ry) ** 2
    idx = np.full(x.shape, -1)
    body = (E(1.2, 2.2, 6.0, 3.9) < 1) | (E(6.2, -.8, 2.3, 2.6) < 1) & (v > -3) | (np.abs(u - 1.2) < 4.6) & (v > 2.2) & (v < DUCK_BOTTOM - .3)
    idx[body] = 2; idx[body & (v > 3.9)] = 1; idx[body & (v > 5.2)] = 0; idx[body & (E(1.2, 2.2, 6.0, 3.9) > .55) & (v < .2) & (u > 1.5)] = 3
    w = E(3.0, 2.2, 3.0, 1.9) < 1; idx[w] = 1; idx[w & (v < 1.6)] = 3
    hd = E(-3.0, -3.6, 3.5, 3.4); idx[hd < 1] = 2; idx[(hd < 1) & (v > -1.5) & (u > -4)] = 1; idx[(hd < .5) & (v < -4.4) & (u < -2.4)] = 3
    bk = E(-6.9, -2.7, 2.3, 1.25) < 1; idx[bk] = 5; idx[bk & (v > -2.6)] = 4
    img = finish(idx, DUCK_C, DUCK_INK, n)
    q = (-4.1 * (1 + .24 * s), DUCK_BOTTOM - (DUCK_BOTTOM + 4.0) * (1 - .46 * s))
    ex, ey = round(q[0] * math.cos(a) - q[1] * math.sin(a)) + n // 2, round(q[0] * math.sin(a) + q[1] * math.cos(a)) + n // 2
    img[ey, ex] = (*DUCK_C[6], 255)
    if s < .5 and img[ey - 1, ex, 3]: img[ey - 1, ex] = (*DUCK_C[6], 255)
    _duck[key] = img; return img


# ---------------------------------------------------------------- the rope
ROPE_C = [hx(c) for c in ('a9a3b8', 'dedae6', 'fbf9ff', '2a68c4', '3f8ae6', 'b52a32', 'dc4448')]


def rope_path(pts, knots=(True, True), n=96, off=0.0):
    """a twisted cotton rope along pts (canvas px), a knot with a frayed end at each end wanted. -> RGBA n x n"""
    P = np.array(pts, float); N = n * SUB; idx = np.full((N, N), -1)
    seg = np.hypot(*np.diff(P, axis=0).T); L = np.concatenate([[0], np.cumsum(seg)])
    x0, y0, x1, y1 = [int(v) for v in (max(0, P[:, 0].min() - 9), max(0, P[:, 1].min() - 9), min(n, P[:, 0].max() + 10), min(n, P[:, 1].max() + 10))]
    if x1 <= x0 or y1 <= y0: return np.zeros((n, n, 4), np.uint8)
    yy, xx = np.mgrid[y0 * SUB:y1 * SUB, x0 * SUB:x1 * SUB]; x, y = (xx + .5) / SUB - .5, (yy + .5) / SUB - .5
    best, al, ac = np.full(x.shape, 1e9), np.zeros(x.shape), np.zeros(x.shape)
    for i in range(len(P) - 1):
        if seg[i] < 1e-6: continue
        d = (P[i + 1] - P[i]) / seg[i]; t = np.clip((x - P[i, 0]) * d[0] + (y - P[i, 1]) * d[1], 0, seg[i])
        dx, dy = x - P[i, 0] - d[0] * t, y - P[i, 1] - d[1] * t; q = np.hypot(dx, dy); m = q < best
        best[m] = q[m]; al[m] = (L[i] + t)[m]; ac[m] = (dx * -d[1] + dy * d[0])[m]
    sub = idx[y0 * SUB:y1 * SUB, x0 * SUB:x1 * SUB]
    ph = ((al + ac * 1.1 + off) / 6.0) % 1.0; on = best < 1.25
    sub[on] = np.where(ph < .2, 4, np.where((ph > .5) & (ph < .7), 6, np.where(ac > .4, 1, 2)))[on]
    for want, e, f in ((knots[0], 0, 1), (knots[1], -1, -2)):
        if not want: continue
        d = P[e] - P[f]; d = d / (np.hypot(*d) or 1); u, v = (x - P[e, 0]) * d[0] + (y - P[e, 1]) * d[1], -(x - P[e, 0]) * d[1] + (y - P[e, 1]) * d[0]
        fray = (u > 0) & (u < 5.6 - .5 * np.abs(v)) & (np.abs(v) < 1.1 + .26 * u); sub[fray] = np.where(np.floor(v * .9 + 9) % 3 == 0, 4, np.where(np.floor(v * .9 + 9) % 3 == 1, 2, 1))[fray]
        k = (u / 2.4) ** 2 + (v / 2.9) ** 2 < 1; sub[k] = np.where(v + u * .6 < -1.0, 2, np.where(np.abs(v - u * .5) < .55, 6, np.where(v > 1.2, 0, 1)))[k]
    return finish(idx, ROPE_C, ROPE_INK, n)


# ---------------------------------------------------------------- in his jaws
JAW = (7, 39, ["......ahi", ".MMMMMMMh", ".MMMMMMMh", ".MMMMMMMh", ".MMMMMMhc", ".._aMMMphc", "..azBzBppc", "..aaBzBpqc", "..._aaaaac"])
CLAMP = (7, 39, ["......ahi", ".MMMMMMMh", ".MMMMMMMh", ".MMMMMMhc", "..azBzphc", "..aaBzBpc", "..._aaaaac"])
MOUTHM = np.array([58, 20, 32])
STATE = dict(mouth=None, head=None, rec=[], by=[], sub=None, swing=None)
TOYS = {'disc': ('disc', JAW), 'duck': ('duck', JAW), 'ducksq': ('duck', CLAMP), 'rope': ('rope', CLAMP), 'tug': ('tug', CLAMP)}
for k, (kind, jaw) in TOYS.items(): heads.MOUTH[k] = jaw
HOLD_PT = dict(disc=(6.0, 42.0), duck=(8.0, 41.0), rope=(11.5, 41.5), tug=(8.5, 41.5))


def paste_px(L, img, cx, cy, keep=None):
    c = img.shape[0] // 2; ox, oy = round(cx) - c, round(cy) - c
    for yy, xx in zip(*np.nonzero(img[..., 3])):
        Y, X = oy + yy, ox + xx
        if 0 <= Y < 96 and 0 <= X < 96 and (keep is None or keep[Y, X]):
            L.rgba[Y, X] = img[yy, xx]; L.mask[Y, X] = L.fixed[Y, X] = True


def under(L):
    """where a held toy shows: outside the head's outline, or in the open mouth"""
    return ~L.mask | (np.abs(L.rgba[..., :3].astype(int) - MOUTHM).sum(-1) == 0)


def hang(p, ang, length, n=6, curl=0.0):
    out = [p]; a = math.radians(ang); s = length / n
    for i in range(n):
        x, y = out[-1][0] - math.sin(a) * s, out[-1][1] + math.cos(a) * s
        if y > 87: x, y = out[-1][0] - s * (1 if ang > 20 else -1) * .9, 87      # the floor
        out.append((x, y)); a *= (1 - .12); a += math.radians(curl)
    return out


def swing_now():
    try: return STATE['swing'](len(STATE['rec'])) if STATE['swing'] else 0.0
    except IndexError: return 0.0


def held_layers(hl, mouth, at, tilt):
    kind = TOYS[mouth][0]; T = Layer(sep=False, rim=False); p = run.head_map(at, tilt)(HOLD_PT[kind]); back = None
    if kind == 'disc': paste_px(T, disc_img(tilt - 5, 1.7), *p, under(hl)); STATE['rec'].append((*p, tilt - 5))
    if kind == 'duck': paste_px(T, duck_img(tilt - 4, .75 if mouth == 'ducksq' else 0), *p, under(hl)); STATE['rec'].append((*p, tilt - 4))
    if kind == 'rope':
        s = swing_now(); back = Layer(sep=False, rim=False)
        far = rope_path(hang((p[0] - 2, p[1] - .5), s * .8 + 34, 12), (False, True)); ys, xs = np.nonzero(far[..., 3]); back.rgba[ys, xs] = far[ys, xs]; back.mask[ys, xs] = back.fixed[ys, xs] = True
        im = rope_path([(p[0] + .5, p[1] - .5)] + hang((p[0] + 1.5, p[1] + .5), s - 4, 14), (False, True), off=3); ys, xs = np.nonzero(im[..., 3]); T.rgba[ys, xs] = im[ys, xs]; T.mask[ys, xs] = T.fixed[ys, xs] = True
        STATE['rec'].append((*p, s))
    if kind == 'tug':
        q = run.head_map(at, tilt); im = rope_path([q((7.5, 41.8)), q((13, 41.8))], (False, False)); u = under(hl) & (im[..., 3] > 0); T.rgba[u] = im[u]; T.mask |= u; T.fixed |= u
        STATE['rec'].append((*q((8.0, 41.8)), tilt))
    return back, T


_hi, _hl, _co = A.head_img, A.head_layer, D.compose


def head_img(eyes='open', mouth='closed', ear=0.0):
    mouth = STATE['sub'].get(mouth, mouth) if STATE['sub'] else mouth
    STATE['mouth'] = mouth; return _hi(eyes, mouth, ear)


def head_layer(img, at, tilt=0.0, pivot='center'):
    L = _hl(img, at, tilt, pivot); STATE['head'] = (L, STATE['mouth'], at, tilt); return L


def compose(layers):
    h = STATE['head']
    if h and h[1] in TOYS:
        i = next((i for i, l in enumerate(layers) if l is h[0]), None)
        if i is not None:
            b, t = held_layers(h[0], h[1], h[2], h[3]); layers = layers[:i] + ([b] if b else []) + [h[0], t] + layers[i + 1:]
    else: STATE['rec'].append(None)
    STATE['head'] = None; out = _co(layers); STATE['by'].append((out, STATE['rec'][-1])); return out


A.head_img, A.head_layer = head_img, head_layer
for m in (A, base, walk, fall, run, sleep, BN, flip): m.compose = compose


def render(fn, *a, sub=None, swing=None, **k):
    """-> (frames, toy point per frame). sub: mouths to swap ({'bone': 'duck'}). swing: frame -> the rope's swing, degrees"""
    STATE.update(rec=[], by=[], sub=sub, swing=swing); r = fn(*a, **k); m = {id(o): p for o, p in STATE['by']}
    rec = [m.get(id(f)) for f in r]; STATE.update(by=[], sub=None, swing=None); return r, rec
