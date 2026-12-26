"""Ronda and the squeaky duck: what he does with it that he does with nothing else. 96x96, facing left, paws on row 92, 16 fps.
sniffs it and gets a fright, stalks and pounces, digs at it till it shoots out behind him, rolls on it, pins it and pulls
till it snaps back, squeaks back at you, sits and tilts his head at your squeaks. Carrying, offering: toys.shared('duck')."""
import math
import numpy as np
import toys as T, toykit as K
from toys import BN, BC, O, HP, A, R, F, S, st, idle, low, pose, REST, WAG, dog, duck_layer, duck_y, add, C
import pet2 as Q, snack as SN, look as LK, head_turn as HT, poses3 as P3
from dog import Layer
import dog as D

lerp = S.lerp


def keyed(keys, n, wag=()):
    """keys: {frame: changes to the pose} -> n poses, numbers gliding from key to key, words and the duck switching on theirs"""
    ks = sorted(keys); cur, full = {}, {}
    for k in ks: cur = dict(cur, **keys[k]); full[k] = cur
    out = []
    for f in range(n):
        a = max(k for k in ks if k <= f); b = min((k for k in ks if k > f), default=a); t = S.ease((f - a) / (b - a)) if b > a else 0
        p = {q: v if isinstance(v, (str, bool)) or q == 'duck' else lerp(v, full[b][q], t) for q, v in full[a].items()}
        if full[a]['tk'] != full[b]['tk']: p['tail'] = full[a]['tail']
        if any(x <= f < y for x, y in wag): p['tk'] = 'up'; p['tail'] = WAG[f % 4]
        out.append(p)
    return out


def shift(img, dx=0, dy=0):
    out = np.zeros_like(img); h, w = img.shape[:2]
    ys, xs = np.nonzero(img[..., 3]); y, x = ys + dy, xs + dx; ok = (y >= 0) & (y < h) & (x >= 0) & (x < w); out[y[ok], x[ok]] = img[ys[ok], xs[ok]]; return out


def shear(img, top):
    """the picture leans: its row 92 stays, 40 px above goes `top` px to the right"""
    out = np.zeros_like(img); ys, xs = np.nonzero(img[..., 3]); x = xs + np.round(top * (92 - ys) / 40).astype(int); ok = (x >= 0) & (x < 96); out[ys[ok], x[ok]] = img[ys[ok], xs[ok]]; return out


def over(back, front):
    out = back.copy(); m = front[..., 3] > 0; out[m] = front[m]; return out


def loose(x, ang=0, sq=0., up=0.):
    L = duck_layer(x, duck_y(ang, sq) - up, ang, sq); return np.where(L.mask[..., None], L.rgba, 0).astype(np.uint8)


# ---------------------------------------------------------------- finding it: a sniff, a nudge, a fright
AT = 14.0
NOSE = dict(pitch=-19, nf=((32, 92), 0, .6), ff=((27, 91), 0, .5), tilt=-25, hdy=9.5, hdx=1, ear=4, tail=-40)


def sniff_start(): return [pose(p) for p in keyed({0: dict(REST), 2: dict(tilt=-6, hdy=2, ear=8), 7: dict(NOSE, tilt=-24, hdy=9)}, 8)]


def sniff_loop():
    out = []
    for i in range(16):
        s = [0, 1, 2, 1][i % 4] if i < 12 else 0; out.append(pose(dict(REST, **dict(NOSE, hdy=9 + .6 * s, tilt=-24 - s, hdx=1 - [0, .5, 1, 1.5, 2, 2, 2, 1.5, 1, .5, 0, 0, 0, 0, 0, 0][i], ear=4 + (8 if i in (7, 8) else 0), tail=-40 - 3 * [0, 1, 2, 1][i % 4]))))
    return out


def nudge(): return [pose(p) for p in keyed({0: dict(REST, **dict(NOSE, tilt=-24, hdy=9)), 1: dict(hdx=3), 3: dict(hdx=-1.5, tilt=-22, hdy=9.5)}, 4)]


def spook():
    """it squeaked at him: he shoots backwards off all four paws, lands low, stares, then leans in with one paw up. 40 frames"""
    J = lambda **k: k
    keys = {0: dict(REST, **dict(NOSE, tilt=-14, hdy=6, ear=22, hdx=2)),
            1: J(pitch=-4, dy=2, nf=((38, 92), 0, 1.5), ff=((32, 91), 0, 1.4), nh=((75, 92), 10), fh=((70, 91), 10), tilt=-6, hdy=3, hdx=5, ear=-24, tail=-14),
            2: J(pitch=4, dy=-6, nf=((34, 84), -24, .6), ff=((28, 82), -22, .4), nh=((71, 88), 14), fh=((66, 86), 14), tilt=0, hdy=1, hdx=5, ear=-34, tail=-4),
            3: J(pitch=5, dy=-10, nf=((33, 80), -30, .8), ff=((27, 78), -28, .6), nh=((72, 83), 10), fh=((67, 81), 10), tilt=2, ear=-30, tail=4),
            4: J(pitch=0, dy=-7, nf=((35, 85), -18, .2), ff=((29, 84), -16, .2), nh=((76, 87), 2), fh=((71, 86), 2), tilt=0, ear=-10, tail=-6),
            5: J(pitch=-9, dy=5, nf=((34, 92), 0, 1.0), ff=((28, 91), 0, .9), nh=((76, 92), 14), fh=((71, 91), 14), tilt=-6, hdy=2, hdx=4, ear=14, tail=-30),
            6: J(pitch=-13, dy=6, tilt=-8, hdy=2, hdx=3, ear=20),
            8: J(pitch=-12, dy=5, tilt=-4, hdy=0, hdx=2, ear=18, tail=-24), 13: J(ear=22, tilt=-4), 14: J(ear=2), 15: J(ear=20),
            17: J(tilt=-13), 21: J(tilt=-13, ear=14), 23: J(tilt=-2),                                     # his head goes to one side
            28: J(pitch=-13, dy=4, tilt=-14, hdy=6, hdx=-4, ear=12, nf=((31, 87), -18, 1.4), tail=-34),     # neck stretched out, a paw up
            32: J(tilt=-16, hdy=7, hdx=-5, ear=8), 35: J(tilt=-10, hdy=4, hdx=-2, nf=((34, 92), 0, 1.0), tail=-44)}
    fin = dict(CROUCH); keys[39] = fin
    return [pose(p) for p in keyed(keys, 40)]


# ---------------------------------------------------------------- the stalk: a heeler's creep, a wiggle, a mousing leap
CROUCH = dict(REST, pitch=-6, dy=10, nf=((36, 92), 0, 1.6), ff=((29, 91), 0, 1.5), nh=((75, 92), 24), fh=((70, 91), 24), tilt=-3, hdy=9, hdx=-5, ear=8, tail=-52)


def stalk_start(): return [pose(p) for p in keyed({0: dict(REST), 2: dict(ear=14, tilt=2, hdy=-1), 7: CROUCH}, 8)]


def stalk_loop():
    """32 frames, 24 px: one slow paw at a time, the body gliding, his head dead still; he freezes with a paw up in the middle"""
    out, mv = [], []; T_ = [0] * 32
    prog = np.concatenate([np.linspace(0, .5, 14, endpoint=False), np.full(5, .5), np.linspace(.5, 1, 13, endpoint=False)])
    for i in range(32):
        ph = prog[i]
        def leg(x, y, off, lift, ang, ln=24):
            u = (ph + off) % 1.0; sw = .25
            if u < sw:
                s = u / sw; e = s * s * (3 - 2 * s); return ((x + ln * (.375 - .75 * e), y - lift * math.sin(math.pi * s)), ang - 16 * math.sin(math.pi * s))
            return ((x - ln * .375 + ln * .75 * (u - sw) / (1 - sw), y), ang)
        nf, ff, nh, fh = leg(37, 92, 0.62, 7, 0), leg(30, 91, .12, 6, 0), leg(76, 92, .87, 4, 24), leg(71, 91, .37, 4, 24)
        up = lambda l, y: 1.4 + .8 * (y - l[0][1]) / 7
        out.append(pose(dict(CROUCH, dy=10 + .7 * math.sin(4 * math.pi * ph), nf=(*nf, up(nf, 92)), ff=(*ff, up(ff, 91)), nh=nh, fh=fh, ear=8 + (4 if 15 <= i <= 17 else 0), eyes='open')))
    nxt = list(prog[1:]) + [1.0]; return out, [round(24 * (b - a), 2) for a, b in zip(prog, nxt)]


def wiggle():
    """24 frames: down on his elbows, rump up and swinging, hind paws treading, faster and faster, then still"""
    out = []; ph = 0
    for i in range(24):
        a = min(1, i / 4); ph += 2 * math.pi / (7 if i < 9 else 5); w = math.sin(ph) * (0 if i >= 21 else a)
        p = dict(CROUCH, pitch=lerp(-6, -14, a) + 1.0 * abs(w), dy=lerp(10, 6, a), nf=((lerp(36, 32, a), 92), 0, 1.0), ff=((lerp(29, 25.5, a), 91), 0, .9), hdy=lerp(9, 4, a), hdx=lerp(-5, -3, a), tilt=-4 + a * -2, ear=8 + 8 * a, tk='up', tail=48 + 26 * w,
                 dx=1.6 * w, nh=((75 + .6 * w, 92 - 2.6 * max(0, w)), 14), fh=((70 + .6 * w, 91 - 2.6 * max(0, -w)), 14))
        if i >= 21: p.update(tail=60, pitch=-12, dy=8, hdy=2, ear=18)
        out.append(pose(p))
    out[0] = pose(CROUCH); return out


PIN = 17.5
ON = dict(nf=((25.5, 88), -4, 0), ff=((21, 88), -4, 0))


def dive():
    """springs up in a high arc, comes down nose first with both front paws on it: a long squeak. Stamps on it three more
    times, then snatches it up. 46 frames; `up`: how high the app draws his frame"""
    H = lambda **k: dict(dict(mouth='closed', eyes='open'), **k); fr, mv, up = [], [], []
    def put(im, m=0, u=0): fr.append(im); mv.append(m); up.append(u)
    put(dog(pitch=-6, dy=10, nf=((33, 92), 0, 1.6), ff=((27, 91), 0, 1.4), nh=((75, 92), 26), fh=((70, 91), 26), head=H(tilt=0, dy=2, dx=-1, ear=12), tail=('up', 40)))
    put(dog(pitch=16, dy=3, dx=-2, nf=((35, 84), -26, 1.4), ff=((30, 82), -24, 1.2), nh=((76, 92), -8), fh=((71, 91), -8), head=H(tilt=6, dy=0, dx=-1, ear=-6), tail=('hang', -20)), 6, 0)
    put(dog(pitch=26, dy=-6, dx=-4, nf=((31, 72), -50, 1.8), ff=((27, 69), -46, 1.6), nh=((78, 92), -30), fh=((73, 91), -28), head=H(tilt=2, dy=2, ear=-18), tail=('hang', -8)), 7, 3)
    put(dog(pitch=12, dy=-4, dx=-2, nf=((30, 78), -56, 2), ff=((26, 75), -52, 1.8), nh=((79, 88), -34), fh=((74, 86), -30), head=H(tilt=-10, dy=3, ear=-16), tail=('up', 30)), 7, 15)
    put(dog(pitch=-6, dy=-3, nf=((29, 83), -40, 1.4), ff=((25, 80), -36, 1.2), nh=((75, 86), 4), fh=((70, 84), 6), head=H(tilt=-24, dy=6, ear=-8), tail=('up', 44)), 6, 23)
    put(dog(pitch=-22, dy=1, dx=1, nf=((26, 90), -8, .2), ff=((21.5, 89), -8, .1), nh=((73, 80), 26), fh=((68, 78), 26), head=H(tilt=-34, dy=9, ear=0), tail=('up', 52)), 5, 21)
    put(dog(pitch=-31, dy=4, dx=2, nf=((25.5, 91), 0, 0), ff=((21, 90), 0, 0), nh=((74, 80), 20), fh=((69, 78), 20), head=H(tilt=-36, dy=10, ear=4, mouth='bark'), tail=('up', 60)), 3, 8)
    def B(p, w, sq, lift=0., hop=0., **h):
        return dog(**BN.bow(p, 25.5, 0.0, w, head=h, bone=(PIN, duck_y(0, sq), 0, sq), over=True, nf=((25.5, 88 - lift + (0 if sq > .8 else -3 + 3 * sq)), -4 - lift * 1.5, lift * .1), ff=((21, 88 - lift * .8 + (0 if sq > .8 else -3 + 3 * sq)), -4 - lift * 1.5, lift * .1),
                            nh=((75, 92 - hop), 0), fh=((70, 91 - hop), 0)))
    put(B(-29, 34, 1., 0, 7, tilt=-22, dy=8, mouth='bark', ear=16)); put(B(-26, 26, 1., 0, 1, tilt=-18, dy=7, mouth='bark', ear=22)); put(B(-24, 44, 1., tilt=-15, dy=6, mouth='tongue', ear=8))
    for _ in range(3): put(B(-24, WAG[len(fr) % 4], .75, tilt=-15, dy=6, mouth='tongue', ear=4))
    for k in range(3):                                                                        # stamp, stamp, stamp: both paws at once
        for p, l, s, t, m in ((-19, 5, .25, -10, 'tongue'), (-15, 10, 0., -8, 'tongue'), (-21, 4, .25, -14, 'bark'), (-26, 0, 1., -18, 'bark'), (-25, 0, 1., -15, 'tongue')): put(B(p, WAG[len(fr) % 4], s, l, tilt=t, dy=6 - l * .2, mouth=m, ear=16 if l > 8 else -6 if l else 8))
    for i in range(4): put(B(-24, WAG[len(fr) % 4], .5, tilt=[-10, -5, -4, -8][i], dy=[4, 3, 3, 4][i], mouth='tongue', ear=[4, 12, 16, 6][i]))
    dn = dict(nf=((29.5, 92), 0, 0), ff=((25, 91), 0, 0))
    put(dog(**BN.bow(-26, 27, 0.0, 40, head=dict(tilt=-22, dy=11, mouth='bark'), bone=(PIN - 1, duck_y(), 0, 0), over=True, **dn))); put(dog(**BN.bow(-27, 27, 0.0, 46, head=dict(tilt=-28, dy=13, mouth='ducksq'), **dn)))
    put(dog(**BN.bow(-22, 29, 0.0, 34, head=dict(tilt=-12, dy=7, mouth='ducksq', dx=1)))); put(dog(**BN.bow(-13, 33, 0.0, 48, head=dict(tilt=2, dy=4, mouth='duck', dx=1), nf=((33, 90), 0, 0), ff=((28.5, 89), 0, 0))))
    put(dog(pitch=5, dy=-3, nf=((38.5, 87), -18, .8), ff=((33.5, 86), -16, .6), nh=((76, 91.5), -5), fh=((71, 90.5), -5), head=dict(tilt=5, dy=2, dx=1, mouth='duck'), tail=('up', 58)))
    put(dog(pitch=0, dy=1, nf=((41, 92), 0, 1.0), ff=((34.5, 91), 0, .8), nh=((75.5, 92), 5), fh=((70.5, 91), 5), head=dict(tilt=0, dy=4, mouth='duck'), tail=('up', 72)))
    for a in ((-1, -46), (0, -42), (0, -36)): put(low('duck', a[0], 0, 0, a[1]))
    return fr, mv, up


# ---------------------------------------------------------------- digging at it
def put_down():
    """he lowers his head and lets go of it between his paws. 10 frames, ends at the dig's first pose"""
    keys = {0: dict(REST, mouth='duck', hdx=-2, hdy=5, tilt=1, tail=-36), 4: dict(pitch=-19, nf=((33, 92), 0, .8), ff=((28, 91), 0, .7), tilt=-18, hdy=8.5, hdx=0, ear=6),
            5: dict(mouth='bark', duck=(12, -6, 0, 1)), 6: dict(duck=(12.5, 0, .25), tilt=-14, hdy=6, mouth='closed'), 7: dict(duck=(12.5, 0, 0)), 9: dict(DIG0, duck=(12.5, 0, 0))}
    return [pose(p) for p in keyed(keys, 10)]


DIG0 = dict(REST, pitch=-15, dy=1, nf=((34, 92), 0, .8), ff=((29, 91), 0, .8), tilt=-10, hdy=4, hdx=1, ear=10, tk='up', tail=46)


def dig():
    """64 frames: both front paws going like a digger, scraping it in under him, a squeak at every scrape. On frame OUT it
    shoots out between his hind legs. He digs on, stops: where did it go? Looks at the floor, then back under his belly"""
    out, info = [], []
    path = {0: 12.5, 4: 13, 6: 17, 8: 16, 10: 21, 12: 20, 14: 26, 16: 25.5, 18: 31, 20: 33, 22: 40, 24: 49, 25: 60, 26: 73, 27: 88}
    ks = sorted(path)
    def paw(u, x0, y):                                        # one stroke in 4 frames: reaches out over it, down, rakes back along the floor
        u %= 1.0
        if u < .5: s = u * 2; return ((x0 + 9 - 21 * s, y - 12 * math.sin(math.pi * min(1, s * .85 + .1))), -30 + 26 * s, 1.4)
        s = (u - .5) * 2; return ((x0 - 12 + 21 * s, y - .5), -4 - 18 * s, .4)
    for i in range(40):
        a = min(1, i / 3); u = i / 4
        nf, ff = paw(u, 31, 92), paw(u + .5, 27, 91); p = dict(DIG0, pitch=-16 + 1.5 * math.sin(math.pi * i), dy=1.5 + (1 if i % 2 else 0), tail=[46, 58, 46, 36][i % 4], ear=[10, -2, -8, 2][i % 4], mouth='tongue' if i > 6 else 'closed', tilt=-14 + [0, -2, 0, 2][i % 4] - (4 if i < 26 else 0), hdy=6 + (i % 2), hdx=1 + (1.5 if i > 12 else 0),
                               nh=((75, 92), 4), fh=((70, 91), 4), nf=nf, ff=ff)
        im = pose(p); d = None
        if i <= 27:
            b = next(k for k in ks if k >= i); q = max(k for k in ks if k <= i); x = path[q] if b == q else lerp(path[q], path[b], (i - q) / (b - q)); hit = i % 2 == 0 and i < 26
            ang = 0 if i < 4 else [0, 14, -10, 8, -14, 6][i % 6] if i < 22 else (i - 21) * -40; d = (x, ang, .75 if hit else 0, 0 if i < 22 else [0, 0, 1, 3, 5, 5][i - 22])
            im = over(loose(*d), im) if x > 24 else over(im, loose(*d)) if False else over(loose(*d), im)
        out.append(im); info.append(None if d is None else (d[0], duck_y(d[1], d[2]) - d[3], d[1]))
    keys = {0: dict(DIG0, tilt=-14, hdy=6, hdx=2.5, mouth='tongue', nf=((36, 92), 0, 1), ff=((30, 91), 0, .8)), 3: dict(mouth='closed', ear=18, tilt=-18, hdy=7, hdx=1), 7: dict(pitch=-20, nf=((32, 92), 0, .4), ff=((27, 91), 0, .4), tilt=-25, hdy=9.5, ear=12), 9: dict(tilt=-22, hdy=8.5, hdx=-1), 11: dict(tilt=-26, hdy=9.5, hdx=2),
            14: dict(pitch=-14, nf=((36, 92), 0, .8), ff=((30, 91), 0, .7), tilt=-10, hdy=3, hdx=1, ear=20, tk='hang', tail=-40), 17: dict(tilt=-15, hdy=3), 20: dict(tilt=-15, hdy=3, ear=10),        # head on one side: where is it?
            23: dict(tilt=-2, hdy=-1, pitch=-4, nf=((40, 92), 0, .4), ff=((33.5, 91), 0, .3), ear=16, hdx=2), 27: dict(REST, ear=14, hdy=-1, hdx=1)}
    out += [pose(p) for p in keyed(keys, 28, wag=((0, 5),))]; return out, info + [None] * 28


OUT_F = 27


# ---------------------------------------------------------------- rolling on it
def roll():
    """76 frames: puts it down, drops his shoulder on it and rolls over: wriggles on his back with it squeaking under him, legs in
    the air. Rolls back up, it pops out in front of his nose. Ends lying with it in his jaws (duck_get_up follows)"""
    U = 24.0; sq_at = lambda i: 1. if i % 4 < 2 else .5
    out = [low('duck')] + put_down()[1:7]
    fold = [Q.fold(i) for i in range(2, 5)] + [S.rest_pose(ear=6)]; fx = [15, 18, 21, 23]
    for f, x in zip(fold, fx): out.append(over(f, loose(x)) if x < 17 else over(loose(x), f))
    out.append(over(loose(U, 0, .5), S.rest_pose(ear=-6, hdy=11, tilt=-10)))                                     # chin and shoulder down on it
    lift = 3; under = lambda im, sq, d=0: over(shift(im, d, -lift), loose(U + 6, 0, sq))
    out += [under(Q.on_side(26), .75), under(Q.squash(Q.back_pose(legs=False, eyes='open', tail=74), 0.62), 1.), under(Q.squash(Q.back_pose(flail=1.0, eyes='open', tail=74), 0.82), 1.)]
    n0 = len(out)
    for i in range(36):                                                                                    # wriggle, a rest, wriggle
        go = not 16 <= i < 22; w = math.sin(2 * math.pi * i / 6) if go else 0; b = Q.back_pose(kick=(3 * w, 2 * abs(w), 14 * w), paws=2 * abs(w), flail=.8 * w, eyes='closed' if go and i % 12 < 9 else 'half', tail=78 + 5 * w, mouth='bark')
        out.append(under(shear(b, 5 * w), 1. if go and w > .3 else .75, round(-1.6 * w)))
    out += [under(Q.squash(Q.back_pose(flail=-0.9, eyes='open', tail=72), 0.82), .75), under(Q.squash(Q.back_pose(legs=False, eyes='open', tail=74), 0.62), .5), over(loose(20, 0, .25), Q.on_side(20))]
    hop = [(17, 0, 10), (13.5, 3, 24), (12, 4, 14), (11.5, 0, 0), (11.5, 2, -8), (11.5, 0, 0)]
    for i, (x, u, a) in enumerate(hop): out.append(over(S.rest_pose(ear=[16, 22, 22, 18, 14, 10][i], hdy=[7, 6, 5, 5, 6, 7][i], tilt=[2, 4, 2, -2, -4, -5][i]), loose(x, a, .5 if i == 3 else 0, u)))
    for h, t, m in ((8, -6, 'closed'), (9, -10, 'bark')): out.append(over(S.rest_pose(ear=8, hdy=h, tilt=t, mouth=m), loose(11.5)))
    out += [T.duck_lie(9, -10, 'ducksq', nf=S.LYING['nf']), T.duck_lie(8, -6, 'ducksq', nf=S.LYING['nf']), T.duck_lie(6, 0, ear=8, nf=S.LYING['nf']), T.duck_lie(7, -3, ear=6, nf=S.LYING['nf'])]
    return out, n0


# ---------------------------------------------------------------- pinning it and pulling
def band(foot, head):
    """the rubber between his paws and his teeth, thinner the longer it gets"""
    n = 96; SUB = K.SUB; N = n * SUB; yy, xx = np.mgrid[0:N, 0:N]; x, y = (xx + .5) / SUB - .5, (yy + .5) / SUB - .5; idx = np.full((N, N), -1)
    fx, fy = foot; hx_, hy = head; L = math.hypot(hx_ - fx, hy - fy) or 1; u = ((x - fx) * (hx_ - fx) + (y - fy) * (hy - fy)) / L ** 2; side = ((x - fx) * (hy - fy) - (y - fy) * (hx_ - fx)) / L
    w = np.clip(4.8 - .13 * L, 1.15, 4) + 9 * np.clip(.42 - u, 0, 1) ** 2 + 5 * np.clip(u - .7, 0, 1) ** 2
    on = (u > -.05) & (u < 1.02) & (np.abs(side) < w); idx[on] = 2; idx[on & (side < -.3 * w)] = 1; idx[on & (side > .35 * w)] = 3
    return K.finish(idx, K.DUCK_C, K.DUCK_INK, n)


def tugged(p, w, sq=.75, ext=False, hop=0., **h):
    """in a play bow with both paws on the duck; ext: its back end is in his teeth, so it stretches from his paws to his mouth"""
    f = BN.bow(p, 25.5, 0.0, w, head=h); keep = BN.bone_layer; q = R.head_map(S.Pose(f['pitch'], f['dx'], f['dy'], 1.0).T((A.HEAD_AT[0] + h.get('dx', 0), A.HEAD_AT[1] + h.get('dy', 0))), h.get('tilt', 0))((9.0, 42.5))
    def layer(x, y, ang, s):
        l = Layer(sep=False, rim=False)
        if ext:
            im = band((PIN + 2, 86.5), q); ys, xs = np.nonzero(im[..., 3]); l.rgba[ys, xs] = im[ys, xs]; l.mask[ys, xs] = l.fixed[ys, xs] = True
        l.tag = ('ext', q, x, y, ang, s) if ext else ('dk', x, y, ang, s)
        K.paste_px(l, K.duck_img(ang, s), x, y); return l
    BN.bone_layer = layer
    try: return dog(**dict(f, bone=(PIN, duck_y(0, sq) - hop, 0, sq), over=not ext, nf=((25.5, 88 if sq > .4 else 86.5), -4, 0), ff=((21, 88 if sq > .4 else 86.5), -4, 0)))
    finally: BN.bone_layer = keep


def pull():
    """he pins it with both paws, takes its tail in his teeth and pulls: it stretches and stretches, slips out and snaps back flat
    with a long squeak. He blinks, looks at it, and goes again, shaking his head this time. Then he picks it up. 94 frames"""
    out, snaps = put_down()[:8], []; g = lambda *a, **k: out.append(tugged(*a, **k))
    g(-20, 40, 0., dy=5, tilt=-10, ear=10); g(-24, 28, .5, dy=6, tilt=-12, ear=12); g(-25, 44, .75, dy=6, tilt=-14, ear=8)
    def bout(n, shake):
        for p, t, y, m in ((-26, -20, 9, 'bark'), (-27, -26, 12, 'bark'), (-27, -27, 12.5, 'chew'), (-27, -26, 12, 'chew')): g(p, WAG[len(out) % 4], .75, ext=m == 'chew', dy=y, tilt=t, mouth=m, ear=2)
        for i in range(n):
            e = 1 - (1 - (i + 1) / n) ** 1.5; j = [0, .8, .2, -.8][i % 4] * e; s = [0, 8, 0, -8][i % 4] if shake and i > n * .4 else 0
            g(-27 + 15 * e + j * .8, [66, 58, 50, 58][i % 4], .75, ext=True, dy=12 - 13 * e + j, dx=5 * e, tilt=-26 + 30 * e + s, mouth='chew', eyes='closed' if s else 'half' if e > .5 else 'open', ear=-14 * e - s * 1.6)
        snaps.append(len(out))
        for p, y, x, t, m, e, ear, sq, hop in ((-7, -4, 7, 14, 'bark', 'closed', 24, 1., 0), (-6, -4, 7, 13, 'bark', 'closed', 30, .75, 0), (-9, -2, 6, 8, 'closed', 'closed', 18, .25, 1), (-13, 0, 5, 2, 'closed', 'closed', 6, .75, 0), (-16, 1, 4, 0, 'closed', 'half', 4, .5, 0)): g(p, 30, sq, hop=hop, dy=y, dx=x, tilt=t, mouth=m, eyes=e, ear=ear)
        for i in range(9): g(-20 - [0, 1, 1, 1, 1, 2, 3, 4, 4][i], [30, 30, 30, 30, 34, 50, 40, 26, 40][i], .5 if i < 6 else .75, dy=[2, 2, 2, 2, 2, 3, 4, 5, 6][i], dx=[3, 2, 1, 1, 1, 1, 1, 0, 0][i], tilt=[-4, -9, -12, -12, -12, -10, -8, -10, -14][i], ear=[10, 18, 20, 18, 16, 12, 6, 2, 2][i], mouth='closed' if i < 5 else 'tongue')
    bout(15, False); bout(18, True)
    return out + dive()[0][-9:], snaps


# ---------------------------------------------------------------- squeaking back at you
def wow():
    """you squeezed it in his mouth: he freezes, ears straight up, and looks at you. 10 frames"""
    return [low('ducksq', 0, 1, 0, -30, ear=14), low('ducksq', -2, 2, 2, -24, ear=24), low('duck', -4, 2, 4, -22, ear=26), low('duck', -5, 2, 5, -22, ear=26), low('duck', -5, 2, 5, -22, ear=24, eyes='half'), low('duck', -5, 2, 5, -24, ear=24),
            low('duck', -5, 2, -3, -28, ear=22), low('duck', -5, 2, -8, -34, ear=20), low('duck', -5, 2, -8, -40, ear=18), low('duck', -3, 1, -3, -44, ear=10)]


def chomp():
    """one squeak back: a big squeeze, his whole head going into it. 6 frames"""
    g = lambda **k: dog(**dict(dict(tail=('up', 50)), **k))
    return [g(head=dict(BN.carry(ddy=-5, dtilt=5), mouth='duck', ear=6), tail=('up', 40)), g(pitch=-2, dy=1, nf=((41.5, 92), 0, .6), ff=((34.5, 91), 0, .5), head=dict(BN.carry(ddy=1, dtilt=-7), mouth='ducksq', ear=-8), tail=('up', 58)),
            g(pitch=-3, dy=1.5, nf=((41.5, 92), 0, .8), ff=((34.5, 91), 0, .7), head=dict(BN.carry(ddy=2, dtilt=-8), mouth='ducksq', ear=-10, eyes='half'), tail=('up', 66)), g(head=dict(BN.carry(ddy=-1, dtilt=-2), mouth='duck', ear=2), tail=('up', 54)),
            g(head=dict(BN.carry(ddy=-4, dtilt=3), mouth='duck', ear=10), tail=('up', 40)), g(head=dict(BN.carry(ddy=-5, dtilt=5), mouth='duck', ear=8), tail=('up', 30))]


def proud():
    """your turn: front paws pattering, tail going, eyes on you. 16 frames"""
    out = []
    for i in range(12):
        n = i % 4 < 2; out.append(dog(pitch=1, dy=-1 if i % 2 else 0, nf=((40.5, 87.5), -12, 2.4) if n else ((42, 92), 0, 0), ff=((34.5, 91), 0, 0) if n else ((33, 86.5), -12, 2.0), head=dict(BN.carry(ddy=-5, dtilt=4 + (3 if n else 0)), mouth='duck', ear=8), tail=('up', WAG[i % 4])))
    return out + [low('duck', -3, 1, 3, -48), low('duck', -2, 1, 1, -44), low('duck', -1, 0, 0, -40), low('duck')]


# ---------------------------------------------------------------- sitting and listening to your squeaks
TILTS = list(range(-24, 25, 4))


def sit_face(roll=0., theta=0., eyes='open', mouth='closed', dy=0., breath=0, sweep=0., dx=0.):
    """sitting side on, his face to you, his head rolled to one side about the back of his skull. roll: + = to the picture's right"""
    keep = A.head_layer; box = []
    def face(img, at, tilt=0., pivot='center'):
        im = HT.build(theta, mouth, eyes, LK.WIDTH); L = Layer(sep=False, rim=False); ax, ay = HT.ANCHOR; piv = (ax, ay - 13); L.paste(im, piv, (LK.CHIN[0] + 3 + dx + roll * .07, LK.CHIN[1] - 13 + dy + abs(roll) * .05), roll); return L
    SN.A.head_layer = face
    try: return SN.sit(0, tail=(sweep, 0 if sweep else 1), breath=breath, head=(1, 1 + dy))
    finally: SN.A.head_layer = keep


def sit_side(k, dx=1):
    keep = SN.head_img; SN.head_img = lambda e, m, ear, far: LK.ST.build(k, e, m, 6)
    try: return SN.sit(0, tail=(0, 1), head=(dx, 0))
    finally: SN.head_img = keep


def sit_down():
    return [st(ear=10), st(ear=16, head_dy=-1)] + [Q.step(d, ear=4, head_up=4) for d in [dict(x, tail=t) for x, t in zip(SN.FOLD, (-52, -46, -34))]] + [SN.sit(4, head=(0, 2), ear=8), SN.sit(2, ear=10), sit_side(.22), sit_side(.42, 2), sit_face(0, 20), sit_face(0, 9), sit_face(0, 0, dy=-1), sit_face()]


def sit_loop():
    return [sit_face(0, 0, 'closed' if i == 9 else 'half' if i in (8, 10) else 'open', 'tongue' if 16 <= i < 24 else 'closed', dy=-A.HEADUP[i % 12], breath=A.BREATH[i % 12], sweep=[0, .5, .9, .5, 0, -.5, -.9, -.5][i % 8]) for i in range(24)]


def sit_up():
    return [sit_face(0, 9), sit_face(0, 20), sit_side(.42, 2), sit_side(.22), SN.sit(0, ear=8)] + [Q.step(d, ear=4) for d in Q.UP] + [st(ear=8, tail=('hang', -44)), idle()]


def tilts(): return [sit_face(r, 0, dy=-1) for r in TILTS]


# ---------------------------------------------------------------- sitting on it by accident
SIT_X = 63.0


def lifted(img, h):
    """he sits on the duck: his hind end is h px higher, his front paws stay on the floor"""
    out = np.zeros_like(img)
    for x in range(96):
        d = round(h * min(1, max(0, (x - 40) / 16))); out[:96 - d, x] = img[d:, x]
    return out


def sit_on():
    """he puts it down, strolls over it, forgets it and sits: SQUEAK. Shoots up, looks at you, works it out, then sits on it on
    purpose, up and down, up and down. The last time it squirts out behind him. -> frames, moves, duck per frame, squeaks, out"""
    out, mv, info, sq_at = [], [], [], []; x = [12.5]
    def put(im, m=0., sq=0., up=0., front=False, duck=True, ang=0.):
        d = loose(x[0], ang, sq, up) if duck else None
        out.append(im if d is None else over(im, d) if front else over(d, im)); info.append((x[0], duck_y(ang, sq) - up, ang) if duck else None); mv.append(round(m, 2)); x[0] += m
    for f in put_down()[:6]: out.append(f); mv.append(0); info.append((12.5, 86, 0))
    for p in keyed({0: dict(REST, pitch=-19, nf=((33, 92), 0, .8), ff=((28, 91), 0, .7), tilt=-14, hdy=6, ear=6), 5: dict(REST, ear=6, hdy=-1, tilt=3)}, 6): put(pose(p))
    k = (SIT_X - 12.5) / 44
    for n, ms in (('start_walk', [.5, .5, 1, 1, 1.5, 1.5]), ('walk_loop', [2] * 16), ('stop_walk', [1.5, 1.5, 1, 1, .5, .5, 0, 0])):
        for f, m in zip(K.walk.render(n), ms): put(f, m * k)
    x[0] = SIT_X; hip = lambda n: Q.step(SN.FOLD[n], ear=4, head_up=4); T1 = lambda i: SN.SWEEP16[i % 8]
    for f in (st(ear=6, head_dy=-1), st(head_dy=-1, tilt=4, eyes='half'), hip(0), hip(1)): put(f)
    sit = lambda im, sq, h: put(lifted(im, h), 0, sq, 0, True)
    put(lifted(hip(2), 4), sq=.5, front=True)
    sq_at.append((len(out), 'toy_long')); sit(SN.sit(2, ear=20, eyes='open', tail=T1(0)), 1., 3); sit(SN.sit(4, ear=26, head=(0, -1), tail=T1(0)), 1., 3)
    for i in range(5): sit(SN.sit(5, ear=[26, 26, 22, 24, 26][i], head=(0, -1), tail=T1(0)), 1., 3)                              # frozen: what was that?
    J = lambda **q: pose(dict(REST, **q))                                                                       # up like a spring, rump first
    put(J(pitch=4, dy=4, nh=((73, 92), 20), fh=((68, 91), 20), ear=-10, hdy=2, tail=-20), sq=.5)
    put(J(pitch=-12, dy=-6, nf=((41, 92), 0, .6), ff=((34, 91), 0, .5), nh=((78, 84), -22), fh=((73, 82), -20), ear=-24, tilt=-6, tk='up', tail=70)); put(J(pitch=-14, dy=-9, nf=((40, 90), -6, .2), ff=((33.5, 89), -6, .2), nh=((79, 79), -30), fh=((74, 77), -28), ear=-30, tilt=-8, tk='up', tail=84), up=2)
    put(J(pitch=-6, dy=-3, nf=((41, 92), 0, .2), ff=((34, 91), 0, .2), nh=((77, 87), -10), fh=((72, 86), -10), ear=-6, tilt=-4, tk='up', tail=70)); put(J(pitch=0, dy=3, nf=((42, 92), 0, 1), ff=((34.5, 91), 0, .8), nh=((76, 92), 11), fh=((71, 91), 11), ear=16, hdy=1, tail=-14))
    for i in range(5): put(J(dy=1, ear=[22, 24, 20, 24, 22][i], hdy=-1, nh=((75.5, 92), 4), fh=((70.5, 91), 4), tail=-14))
    for f in LK.render('look_turn'): put(f)                                                                      # did you see that?
    for i in range(14): put(LK.look_frame(eyes='closed' if i in (5, 9) else 'open', head_dy=-1 if i % 8 < 5 else 0, tail=[0, 1, 0, -1][i // 2 % 4]))
    for i in (0, 1): put(LK.render('look_back')[i])                                                                # stays half turned to you
    for n in (0, 0, 1, 1): put(hip(n))                                                                           # and lowers it again, carefully
    put(lifted(hip(2), 5), sq=.25, front=True); put(lifted(hip(2), 4), sq=.5, front=True)
    face = lambda i, h=3, m='closed', s=1.: sit(sit_face(0, 0, 'open', m, dy=-1 if i % 2 else 0, sweep=[0, .6, 1, .6, 0, -.6, -1, -.6][i % 8]), s, h)
    sq_at.append((len(out), 'toy'))
    sit(sit_side(.22), 1., 3); sit(sit_side(.42, 2), 1., 3); sit(sit_face(0, 20), 1., 3); sit(sit_face(0, 9), .75, 3)
    for i in range(12): face(i, m='tongue', s=.75)
    for r in range(4):                                                                                          # on purpose: up, down
        up_ = [(5, .5), (8, .25), (8, 0.), (5, .5)]
        for j, (h, s) in enumerate(up_): face(r * 7 + j, h, 'tongue', s)
        sq_at.append((len(out), 'toy'))
        for j in range(3): face(r * 7 + 4 + j, 3, 'tongue', 1.)
    face(0, 5, 'tongue', .5); face(1, 8, 'tongue', .25)
    sq_at.append((len(out), 'toy_long')); cut = len(out)
    for i, (dx, u, a) in enumerate(((4, 1, 20), (10, 4, 60), (12, 9, 100))): x[0] += dx; put(lifted(sit_face(0, 0, 'open', 'closed', sweep=0), [3, 1, 0][i]), 0, [1., .25, 0][i], u, i == 0, True, a)
    o = len(out) - 1
    for f in [sit_face(0, 0, 'closed'), sit_face(0, 0)] + [sit_face(r, 0, dy=-1) for r in (8, 16, 22, 22, 22, 22, 22, 14, 4)] + sit_up(): put(f, duck=False)
    return out, mv, info, sq_at, o


def squeaky():
    T.shared('duck'); P_ = {}
    def keep(fn):
        def g():
            r = fn(); P_['x'] = r[1:]; return r[0]
        return g
    ld = T.with_loose
    add('duck_sniff_start', sniff_start); add('duck_sniff_loop', sniff_loop, loop=True, cues=[(1, 'sniff')]); add('duck_nudge', nudge, cues=[(3, 'toy')], duckAt=AT)
    add('duck_spook', spook, move=[0, 0, -7, -8, -7] + [0] * 35, cues=[(2, 'whoosh', .6), (5, 'step'), (6, 'step')])
    add('duck_stalk_start', stalk_start); fr, mv = stalk_loop(); add('duck_stalk_loop', keep(stalk_loop), loop=True, move=mv, cues=[(6, 'step', .4), (24, 'step', .4)])
    add('duck_wiggle', wiggle, cues=[(3, 'step', .5), (9, 'step', .5), (14, 'step', .5), (19, 'step', .5)])
    n = len(ld(dive)[0]); add('duck_dive', keep(lambda: ld(dive)), move=[0] * n, catch=7, cues=[(1, 'whoosh'), (7, 'toy_long'), (7, 'land'), (16, 'toy'), (21, 'toy'), (26, 'toy'), (33, 'toy'), (36, 'step')]); C['duck_dive']['move'], C['duck_dive']['up'] = P_['x']
    for i in range(7, n):
        if C['duck_dive']['rec'][i] is None: C['duck_dive']['rec'][i] = (PIN, 86, 0)
    add('duck_put_down', lambda: ld(put_down), cues=[(6, 'toy_small')])
    add('duck_dig', keep(lambda: ld(dig)), cues=[(i, 'toy' if i % 4 else 'toy_small') for i in range(4, 26, 2)] + [(i, 'scrape', .5) for i in range(0, 40, 4)] + [(42, 'sniff'), (50, 'sniff')], out=OUT_F); C['duck_dig']['rec'] = P_['x'][0]
    add('duck_roll', keep(lambda: ld(roll))); n0 = P_['x'][0]; N = len(C['duck_roll']['frames'])
    C['duck_roll']['cues'] = [[6, 'toy_small'], [12, 'toy']] + [[n0 + i, 'toy'] for i in (1, 7, 13, 23, 29, 34)] + [[n0 + 17, 'pant'], [n0 + 42, 'toy_small'], [N - 4, 'toy']]
    add('duck_pull', keep(lambda: ld(pull))); s = P_['x'][0]; N = len(C['duck_pull']['frames']); C['duck_pull']['cues'] = [[5, 'toy_small'], [s[0] - 15, 'toy_small'], [s[0] - 12, 'growl', .6], [s[0], 'toy_long'], [s[0] + 3, 'toy_small'], [s[1] - 18, 'toy_small'], [s[1] - 10, 'growl'], [s[1], 'toy_long'], [s[1] + 3, 'toy_small'], [N - 8, 'toy'], [N - 5, 'step']]
    add('duck_get_up', T.duck_get_up)
    add('duck_wow', wow); add('duck_chomp', chomp, cues=[(1, 'toy')]); add('duck_proud', proud, cues=[(i, 'step', .6) for i in (0, 2, 4, 6, 8, 10)])
    for nme, d in (('duck_put_down', (12.5, 86, 0)), ('duck_roll', (30, 88, 0)), ('duck_pull', (PIN, 87, 0))): C[nme]['rec'] = [r or d for r in C[nme]['rec']]     # where to press on it
    add('duck_sit_on', keep(lambda: ld(sit_on))); m_, i_, q_, o_ = P_['x']; c = C['duck_sit_on']; c['move'], c['rec'], c['out'] = m_, i_, o_
    c['cues'] = [[5, 'toy_small']] + [[i, 'step', .6] for i in range(14, 42, 8)] + [list(q) for q in q_] + [[q_[0][0] + 11, 'step'], [o_ + 14, 'ear_flap', .3]]
    for nme, fn, lp in (('duck_sit', sit_down, False), ('duck_sit_loop', sit_loop, True), ('duck_sit_up', sit_up, False), ('duck_tilt', tilts, False)): add(nme, fn, loop=lp)


T.squeaky = squeaky
