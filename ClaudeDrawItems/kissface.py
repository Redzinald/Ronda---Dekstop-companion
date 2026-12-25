"""Ronda close up, facing you, at any stage between his small sprite and a close-up traced from the user's photo of a real blue
heeler. Every outline exists twice, FAR (his front sprite, front_head2.py) and NEAR (the photo); t 0-1 goes from one to the other,
so he keeps his markings and his face never swaps. His body is the sprite's own (turn3d.py, yaw 90): same shape, same speckles in
the same places, only drawn as tufts of hair. Colours are the sprite's. Painted large, then kiss.py brings it down to chunky pixels.
Units: sprite px, x from the middle of his face, y = sprite row - 24 (nose 22, paws 68). K master pixels per unit."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, cv2
from rig import C
from dog import spline
import turn3d as T3
K = 30
X0, Y0, X1, Y1 = -18, -4, 18, 72
MW, MH = (X1 - X0) * K, (Y1 - Y0) * K
rgb = lambda ch: tuple(int(v) for v in C[ch][:3])
MIX = {'mask': [('e', 30), ('f', 26), ('g', 22), ('d', 18), ('l', 4)],
       'white': [('C', 46), ('B', 28), ('A', 14), ('z', 8), ('x', 4)],
       'grey': [('B', 28), ('C', 22), ('x', 22), ('t', 14), ('z', 14)],
       'cream': [('C', 34), ('y', 22), ('B', 22), ('w', 14), ('A', 8)],
       'tan': [('v', 46), ('w', 32), ('y', 10), ('p', 12)],
       'tan_dk': [('p', 40), ('q', 24), ('v', 22), ('k', 14)],
       'roan': [('o', 20), ('s', 18), ('l', 20), ('f', 16), ('x', 12), ('B', 8), ('t', 6)],
       'ruff': [('f', 30), ('e', 22), ('l', 20), ('g', 14), ('o', 8), ('x', 6)],
       'leg': [('v', 26), ('w', 22), ('y', 18), ('B', 14), ('C', 12), ('p', 8)],
       'earin': [('p', 30), ('j', 26), ('q', 24), ('v', 20)]}


def px(p):
    return [(int(round((x - X0) * K)), int(round((y - Y0) * K))) for x, y in p]


def mask(poly, smooth=True):
    m = np.zeros((MH, MW), np.uint8)
    cv2.fillPoly(m, [np.array(px(spline(poly) if smooth else poly), np.int32)], 255)
    return m


def mir(p):
    """close a left-right symmetric outline from its right half; points on the middle line are not doubled"""
    return p + [(-x, y) for x, y in p[::-1] if abs(x) > 1e-6]


def pick(mix, r, x=0.0, y=0.0):
    if callable(mix): return mix(x, y)                                    # a colour taken from the sprite at this place
    tot = sum(w for _, w in MIX[mix]); r *= tot
    for ch, w in MIX[mix]:
        if r < w: return C[ch][:3]
        r -= w
    return C[MIX[mix][0][0]][:3]


def fur(img, m, mix, flow, length, width, dens, order, shade, rng, ragged=.5, base=True):
    """tufts over mask m; flow(x,y) = the way the hair lies, order = drawn first when large, shade = light"""
    a = m > 0
    if base: img[a] = [*pick(mix, .3), 255]
    keep = cv2.dilate(m, np.ones((int(ragged * K) | 1,) * 2, np.uint8)) > 0
    lay = img.copy()
    ys, xs = np.nonzero(a[::4, ::4])
    i = rng.integers(0, len(ys), int(a.sum() / K / K * dens))
    P = sorted((((xs[k] * 4 + 2) / K + X0, (ys[k] * 4 + 2) / K + Y0) for k in i), key=lambda p: -order(*p))
    for x, y in P:
        d = np.array(flow(x, y), float); d /= np.hypot(*d) + 1e-6
        t = rng.normal(0, .2); c, s = math.cos(t), math.sin(t)
        d = np.array([d[0] * c - d[1] * s, d[0] * s + d[1] * c])
        L, w, q = length * rng.uniform(.7, 1.3), width * rng.uniform(.8, 1.25), np.array([-d[1], d[0]])
        k = shade(x, y)
        col = [min(255, int(v * k)) for v in pick(mix, rng.random(), x, y)]
        p = np.array([x, y])
        cv2.fillPoly(lay, [np.array(px([p - q * w / 2, p + q * w / 2, p + d * L * .6 + q * w * .35, p + d * L, p + d * L * .6 - q * w * .35]), np.int32)], (*col, 255))
    img[keep] = lay[keep]


def new():
    return np.zeros((MH, MW, 4), np.uint8)


def line(img, pts, w, col, closed=False):
    cv2.polylines(img, [np.array(px(spline(pts, closed)), np.int32)], closed, (*col, 255), max(1, int(w * K)), cv2.LINE_AA)


def fill(img, poly, col, smooth=True):
    cv2.fillPoly(img, [np.array(px(spline(poly) if smooth else poly), np.int32)], (*col, 255), cv2.LINE_AA)


# ------------------------------------------------------------ his head: FAR = the sprite, NEAR = the photo (right half, mirrored)
FAR = dict(
    top=[(0, 8), (3, 8), (5.8, 8.3), (8.2, 9.6), (9.9, 11.8), (11.2, 14.4), (11.4, 18)],
    jaw=[(10.8, 20.8), (9.8, 23), (8.4, 25), (6.8, 26.8), (4.4, 27.9), (0, 28)],
    ear=[(4, 9.4), (3.1, 6), (3.5, 2.6), (5.2, .2), (7.6, .1), (8.8, 1.6), (8.9, 6), (8.7, 9.4), (8.8, 12), (7, 12)],
    inn=[(5.2, 9), (3.7, 6.4), (4.2, 3.6), (6.2, 1.8), (7.7, 3), (7.8, 6.5), (7.2, 9.6)],
    mask=[(2.3, 8), (4.6, 8), (7.9, 9.4), (10, 12), (11.4, 14.6), (11.1, 17), (9.2, 16.6), (7.2, 15.8), (5.4, 15.9), (3.9, 17), (2.6, 16.4), (1.7, 13), (2, 10)],
    brow=[(3.4, 12.7), (3.4, 11.6), (3.8, 11), (4.9, 11), (5.6, 11.5), (5.5, 12.6), (4.4, 13)],
    blaze=[(0, 7.9), (1.9, 8), (1.6, 10), (1.4, 12.6), (1.6, 14.8), (2.6, 16.6), (0, 18)],
    muz=[(0, 14), (1.6, 16), (3.4, 17.6), (4.7, 19.6), (5.1, 22), (4.6, 24.4), (3, 26), (0, 26.4)],
    chk=[(0, 15), (1.6, 15.8), (3.6, 17.6), (4.8, 19), (5.4, 20.6), (5.5, 22), (5.2, 23.6), (4.6, 25), (3.6, 26), (2, 26.8), (0, 27)])
NEAR = dict(
    top=[(0, 7.3), (3, 7.5), (5.2, 8.1), (7.7, 9.6), (9.4, 12), (10.4, 14.9), (10.5, 18)],
    jaw=[(9.9, 21), (8.7, 23.8), (7.2, 26.7), (5.4, 29.4), (3.2, 31.2), (0, 31.8)],
    ear=[(3.7, 9.4), (4.7, 6), (6.6, 2.8), (8.8, .2), (10.3, 0), (11.3, 3), (11.5, 7.4), (10.8, 12), (9.6, 14.6), (7, 12)],
    inn=[(5.9, 9.4), (6.8, 6), (8.3, 3.2), (9.7, 1.8), (10.2, 4.4), (10.2, 8), (9.3, 12)],
    mask=[(2.5, 7.4), (4.6, 7.8), (7.7, 9.4), (9.5, 12), (10.6, 14.6), (10.2, 16), (8.6, 16.4), (7.2, 17.4), (5.6, 17.8), (4.1, 17), (2.9, 15.2), (2, 13), (2.2, 10)],
    brow=[(3.1, 12.1), (3.1, 11.2), (3.9, 10.5), (5, 10.7), (5.7, 11.5), (4.9, 11.9), (4, 12.4)],
    blaze=[(0, 7.1), (2.7, 7.3), (2, 10), (1.7, 12.6), (2, 14.6), (3.2, 16.4), (0, 18)],
    muz=[(0, 13), (2, 15.6), (4.2, 17.6), (5.5, 20), (5.7, 22.6), (4.8, 24.8), (3, 26.2), (0, 26.4)],
    chk=[(0, 15), (2, 15.4), (4.8, 17.4), (6.2, 18.6), (6.7, 20), (6.7, 21.6), (6.2, 23.2), (5.3, 24.8), (4.2, 26), (2.4, 26.9), (0, 27)])
SHUT = [(9.6, 20.6), (8.2, 23), (6.5, 25.4), (4.6, 27.1), (2.4, 28.1), (0, 28.3)]          # the jaw with his mouth closed, close up
BACK = dict(ear=[(5.4, 9), (8.6, 9.2), (12, 8.4), (14.6, 6.9), (15.8, 7.1), (15, 9.2), (13.4, 11), (12.7, 13.6), (11.6, 17), (9.6, 16.4)],
            inn=[(10.6, 11.4), (12.6, 10.2), (14, 8.9), (13, 11), (12, 13.6), (11.1, 15.4)])            # out sideways, the way they go when he smiles
mix2 = lambda a, b, t: [(p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t) for p, q in zip(a, b)]
dist = lambda x, y: math.hypot(x, y - 20.5)


def flow(x, y):
    """up over his forehead, out over his cheeks, down his jaw"""
    return (x * 1.1 + .01, (y - 20.5) * (1 if y < 20 else .9) - .4)


def ears(img, how, g, rng):
    out, inn = (g['ear'], g['inn']) if how == 'up' else (BACK['ear'], BACK['inn'])
    for s in (-1, 1):
        f = lambda p: [(s * x, y) for x, y in p]
        up = (lambda x, y: (s * .3, -1)) if how == 'up' else (lambda x, y: (s, -.35))
        sh = (lambda x, y: .8 + .03 * max(0, 11 - y)) if how == 'up' else (lambda x, y: .8 + .05 * max(0, abs(x) - 10))
        fur(img, mask(f(out)), 'mask', up, 1.5, .5, 14, (lambda x, y: -y) if how == 'up' else (lambda x, y: -abs(x)), lambda x, y: 1, rng, .3)
        fur(img, mask(f(inn)), 'earin', up, 1.6, .45, 16, lambda x, y: -y, sh, rng, .5)
        for i in range(26):                                                # pale hairs along the front edge of his ear
            a, b = np.array(inn[0]), np.array(inn[2 if how == 'up' else 1])
            p = a + (b - a) * rng.random(); L = rng.uniform(1.2, 2.2)
            d = np.array([.6, -.8]) if how == 'up' else np.array([.8, .5])
            q = np.array([-d[1], d[0]]) * .16
            cv2.fillPoly(img, [np.array(px(f([p - q, p + q, p + d * L])), np.int32)], (*rgb('vwyx'[i % 4]), 255))


def head(t, jaw, how, rng):
    """fur only: black mask, white blaze and muzzle, tan cheeks and tan spots over the eyes"""
    g = {k: mix2(FAR[k], NEAR[k], t) for k in FAR}
    img = new()
    ears(img, how, g, rng)
    out = mir(g['top'] + jaw)
    sk = mask(out)
    low = sk.copy(); low[:int((15 - Y0) * K)] = 0
    img[sk > 0] = (*rgb('f'), 255)
    fur(img, low, 'tan', flow, 1.6, .5, 16, dist, lambda x, y: 1.04 - .1 * max(0, abs(x) - 7) / 3 - .012 * max(0, y - 26) - .006 * x, rng, .6)
    ring = sk & ~mask([(x * .87, 20 + (y - 20) * .88) for x, y in out])     # darker tan toward the edge of the jaw
    ring[:int((19 - Y0) * K)] = 0
    fur(img, ring, 'tan_dk', flow, 1.2, .45, 14, dist, lambda x, y: 1.05, rng)
    fur(img, mask(mir(g['chk'])) & sk, 'cream', flow, 1.1 + .6 * t, .42, 18, dist, lambda x, y: 1.05, rng, 2.4)
    fur(img, mask(mir(g['muz'])) & sk, 'white', flow, 1.2, .4, 20, dist, lambda x, y: 1.07 - .24 * max(0, math.hypot(x / 5.4, (y - 21) / 6.4) - .62) - .012 * max(0, x), rng, 1.6)
    for s in (-1, 1):
        f = lambda p: [(s * x, y) for x, y in p]
        fur(img, mask(f(g['mask'])) & sk, 'mask', flow, 1.5, .45, 18, dist, lambda x, y: 1.1 - .05 * max(0, y - 14), rng, 1.2)
        fur(img, mask(f(g['brow'])), 'tan', flow, 1.0, .36, 24, dist, lambda x, y: .97, rng, .9)
    b = g['blaze']
    fur(img, mask(b + [(-x, y) for x, y in b[1:-1][::-1]]) & sk, 'grey', flow, 1.5, .4, 20, dist, lambda x, y: 1.12 if y < 10 else 1.02, rng, 1.3)
    e = g['ear'] if how == 'up' else BACK['ear']                           # no tufts sticking out past his outline
    ok = cv2.dilate(sk | mask(e) | mask([(-x, y) for x, y in e]), np.ones((int(.5 * K) | 1,) * 2, np.uint8))
    img[ok == 0] = 0
    return img


def nose(img, t=1.0):
    A = lambda p: [(x * (1.1 - .1 * t), y if t == 1 else y + (1 - t) * (1.0 - (y - 19.6) * .24)) for x, y in p]
    fill = lambda im, poly, col: globals()['fill'](im, A(poly), col)
    line = lambda im, pts, w, col: globals()['line'](im, A(pts), w, col)
    N = [(0, 19.6), (1.6, 19.6), (2.7, 20.3), (3.05, 21.7), (2.7, 23), (1.8, 23.9), (.7, 24.6), (-.7, 24.6), (-1.8, 23.9), (-2.7, 23), (-3.05, 21.7), (-2.7, 20.3), (-1.6, 19.6)]
    fill(img, N, rgb('a'))
    fill(img, [(x * .86, 20.1 + (y - 19.6) * .62) for x, y in N], rgb('d'))
    fill(img, [(x * .74, 20.1 + (y - 19.6) * .36) for x, y in N], rgb('f'))
    fill(img, [(-1.9, 20.7), (-1, 20.3), (.2, 20.35), (-.4, 20.9), (-1.4, 21.1)], rgb('s'))
    fill(img, [(-1.5, 20.65), (-.8, 20.45), (-.6, 20.75), (-1.2, 20.9)], rgb('C'))
    for s in (-1, 1):
        fill(img, [(s * x, y) for x, y in [(1, 22.6), (1.5, 21.9), (2.2, 21.9), (2.55, 22.5), (2, 22.9), (1.4, 23.2)]], (0, 0, 0))
        line(img, [(s * 1.0, 23.5), (s * 1.7, 23.4), (s * 2.3, 22.95)], .2, rgb('e'))
    line(img, [(0, 22.2), (0, 23.3), (0, 25.2)], .26, rgb('a'))


def eyes(img, state, t=1.0):
    z = .78 + .22 * t                                                     # his eyes open wide as he comes closer
    for s in (-1, 1):
        cx, cy = s * (4.5 + .75 * t), 14.75 - .25 * t
        P = lambda pts: [(cx + s * x * z, cy + y * z) for x, y in pts]
        if state == 'open':                                                # soft and dark, hardly any white; + x is away from his nose
            rim = [(-2.1, .85), (-1.45, -.6), (-.1, -1.45), (1.25, -1.1), (2.0, .05), (1.4, 1.1), (0, 1.5), (-1.2, 1.35)]
            fill(img, P([(x * 1.16, y * 1.16) for x, y in rim]), rgb('l'))
            fill(img, P(rim), rgb('a'))
            c = px([(cx - s * .02, cy + .05)])[0]
            cv2.circle(img, c, int(1.2 * z * K), (*(52, 28, 22), 255), -1, cv2.LINE_AA)
            cv2.ellipse(img, c, (int(.86 * z * K),) * 2, 0, 20, 160, (*rgb('i'), 255), int(.42 * z * K), cv2.LINE_AA)
            cv2.ellipse(img, c, (int(.88 * z * K),) * 2, 0, 50, 130, (*rgb('p'), 255), int(.26 * z * K), cv2.LINE_AA)
            cv2.circle(img, c, int(.6 * z * K), (*rgb('a'), 255), -1, cv2.LINE_AA)
            fill(img, P([(-1.5, -.2), (-.4, -1.15), (.9, -.95), (1.5, -.2), (.6, -.55), (-.5, -.6)]), rgb('a'))      # shadow of the lid
            cv2.circle(img, px([(cx - .5 * z, cy - .45 * z)])[0], int(.42 * z * K), (*rgb('D'), 255), -1, cv2.LINE_AA)
            cv2.circle(img, px([(cx + .5 * z, cy + .45 * z)])[0], int(.18 * z * K), (*rgb('x'), 255), -1, cv2.LINE_AA)
        else:                                                              # squeezed shut, happy
            line(img, P([(-1.9, .75), (-1.1, -.15), (0, -.5), (1.1, -.2), (1.9, .55)]), .62, rgb('a'))
            line(img, P([(-1.5, 1.35), (-.6, .75), (.4, .6), (1.4, .95)]), .2, rgb('l'))


# ------------------------------------------------------------ mouth
PINKS = [(58, 20, 32), (96, 40, 58), (138, 62, 84), (172, 86, 110), (200, 106, 132), (220, 130, 152), (237, 164, 180), (252, 216, 222)]


def lips_closed(img):
    for s in (-1, 1):
        line(img, [(0, 25.1), (s * .9, 25.9), (s * 2.1, 26.1), (s * 3.5, 25.7), (s * 4.7, 24.8), (s * 5.4, 23.8)], .3, rgb('a'))
        dots(img, s)
    line(img, [(-1.4, 27.2), (0, 27.4), (1.4, 27.2)], .2, rgb('n'))


def dots(img, s):
    for x, y in [(3.7, 22.4), (4.8, 21.7), (4, 23.7), (5.2, 23), (3.2, 24.7)]:
        cv2.circle(img, px([(s * x, y)])[0], int(.15 * K), (*rgb('t'), 255), -1, cv2.LINE_AA)


INS = [(0, 25.4), (1.6, 25.8), (3.3, 25.6), (5.2, 24.2), (6.9, 21.9), (7.5, 21.2), (7.2, 22.8), (5.9, 25.4), (4.4, 28), (3.2, 30), (1.6, 31), (0, 31.2)]
INS0 = [(0, 25.1), (.9, 25.3), (1.8, 25.3), (2.7, 25), (3.4, 24.5), (3.7, 24.2), (3.5, 24.8), (2.9, 25.5), (2.1, 26), (1.4, 26.3), (.7, 26.5), (0, 26.5)]


def mouth_open(img, pink, o=1.0, tongue=True):
    """the smile in the photo: corners high up on his cheeks, black lips, no teeth showing; o 0-1 = how far it's open (0 = the
    sprite's little mouth). pink = its own layer (own colours)"""
    fill(img, mir(mix2(INS0, INS, o)), rgb('a'))
    q = lambda p: [(x * (.3 + .7 * o), 25.4 + (y - 25.4) * (.2 + .8 * o)) for x, y in p]
    fill(pink, q(mir([(0, 25.7), (1.6, 26.1), (3.3, 26), (5, 24.9), (5.6, 24.8), (4.9, 26.4), (3.7, 28.3), (2.6, 29.9), (0, 30.4)])), PINKS[1])
    fill(pink, q(mir([(0, 27.4), (1.8, 27.6), (3, 27.6), (2.4, 29.4), (0, 30)])), PINKS[2])
    if o > .5:
        for s in (-1, 1): dots(img, s)
    if tongue: tongue_out(pink, o)


def tongue_out(pink, o=1.0):
    """hanging out over his lower lip, as in the photo"""
    q = lambda p: [(x * (.45 + .55 * o), 25.5 + (y - 25.6) * (.32 + .68 * o)) for x, y in p]
    T = [(-2.9, 26), (0, 25.6), (2.9, 26), (3.2, 28), (3.6, 30.4), (3.2, 32.4), (1.7, 33.5), (0, 33.7), (-1.7, 33.5), (-3.2, 32.4), (-3.6, 30.4), (-3.2, 28)]
    k = lambda k, d: q([(x * k, 29.6 + (y - 29.6) * k + d) for x, y in T])
    fill(pink, q(T), (0, 0, 0) if o > .35 else PINKS[2]); fill(pink, k(.9, 0), PINKS[4]); fill(pink, k(.76, -.1), PINKS[5])
    fill(pink, q([(-2.6, 26.4), (0, 26), (2.6, 26.4), (2.5, 27.4), (0, 27.9), (-2.5, 27.4)]), PINKS[3])
    line(pink, q([(0, 26), (.1, 28.4), (0, 31.6)]), .34 * (.5 + .5 * o), PINKS[2])
    fill(pink, q([(-2.3, 29.4), (-1.7, 29), (-1.5, 30.4), (-1.8, 31.8), (-2.3, 31.2)]), PINKS[6])
    fill(pink, q([(1.6, 31), (2.1, 30.4), (2.1, 31.6), (1.6, 32.2)]), PINKS[6])


CX, CY = 51, 24                                                            # the sprite's middle column and its row for y = 0


def body(lift):
    """the sprite's own body from the front, legs and all; lift = (left, right) foreleg raised, px. Each tuft of hair takes the colour
    the sprite has there, so every speckle stays where it is; only the sprite's 1 px outline is left out (kiss.py draws a new one)"""
    fr = T3.frame(90, 0, 0, (1.0, 0.0), {'ff': -lift[0], 'nf': -lift[1]})
    fr[:CY + 14] = 0                                                       # the tip of his tail behind his head
    a = fr[..., 3] > 0
    dark = fr[..., :3].astype(int).sum(-1) < 90
    p = np.pad(a, 1); edge = a & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
    ok = a & ~edge & ~dark
    ys, xs = np.nonzero(ok); col = fr[..., :3].copy()
    for y, x in zip(*np.nonzero(edge | (a & dark & ~ok))):
        near = np.argmin((ys - y) ** 2 + (xs - x) ** 2)
        col[y, x] = (fr[ys[near], xs[near], :3] * (1 if edge[y, x] else .66)).astype(np.uint8)      # shadow between his legs, no hard lines
    up = cv2.resize(a[CY + Y0:CY + Y1, CX + X0:CX + X1].astype(np.float32), (MW, MH), interpolation=cv2.INTER_NEAREST)
    m = ((cv2.GaussianBlur(up, (0, 0), .55 * K) > .5) * 255).astype(np.uint8)
    rng = np.random.default_rng(5)

    def at(x, y):
        X, Y = int(math.floor(x + rng.normal(0, .3) + CX)), int(math.floor(y + rng.normal(0, .3) + CY))
        return col[Y, X] if 0 <= Y < 96 and a[Y, X] else col[min(95, max(0, int(y + CY))), int(x + CX)] if a[min(95, max(0, int(y + CY))), int(x + CX)] else C['o'][:3]
    img = new()
    big = cv2.resize(col[CY + Y0:CY + Y1, CX + X0:CX + X1], (MW, MH), interpolation=cv2.INTER_NEAREST)
    img[m > 0, :3] = big[m > 0]; img[m > 0, 3] = 255
    fur(img, m, at, lambda x, y: (x * .05, 1), 2.1, .46, 30, lambda x, y: -y, lambda x, y: 1.0, rng, .3, base=False)
    return img


_made = {}


def get(*key):
    """('body', left, right) or ('head' / 'pink', kind, eyes, ears, t, open): kind closed, smile or lick. Painted once, then kept"""
    if key not in _made:
        if key[0] == 'body':
            _made[key] = body(key[1:])
        else:
            _, kind, ey, how, t, o = key
            pink = new()
            jaw = SHUT if kind == 'closed' else mix2(mix2(FAR['jaw'], SHUT, t), NEAR['jaw'], o)
            im = head(t, jaw, how, np.random.default_rng(1))
            if kind == 'closed': lips_closed(im)
            else: mouth_open(im, pink, o, kind == 'smile')
            nose(im, t); eyes(im, ey, t)
            _made[('head',) + key[1:]], _made[('pink',) + key[1:]] = im, pink
    return _made[key]
