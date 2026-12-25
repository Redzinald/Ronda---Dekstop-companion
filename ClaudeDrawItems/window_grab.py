"""Ronda grabs an app's window in his teeth: walks off with it, pulls it backwards, jumps for a high one. 96x96, facing
left, paws on row 92, 16 fps (window_hold_loop 8). Exported by export_window_grab.py.

The window isn't drawn. The gap between his jaws is see-through, so the real window behind him shows between his teeth.
teeth() tells where his teeth are on every frame: that's where the app keeps the window's edge.

window_spot        16  from idle: ears up, looks up at it, head on one side, wags
window_bite        10  sinks back, darts out, snaps shut on it (frame 6)
window_rear_low    14  up on his hind legs for a window over his head (bites on 5), drags it down
window_rear        14  the same, higher
window_jump        25  springs straight up (bites on 8), pulls it down
window_hold_loop   12  stands there with it
window_shake       14  shakes it
window_heave       22  it's heavy: leans in, strains, it jerks loose; again, harder
window_walk_start   6, window_walk_loop 16, window_walk_stop 7: a low, heavy four-beat walk, 2 px a frame
window_back_start   4, window_back_loop  8, window_back_stop 4: braced, stepping backwards with it
window_let_go      18  opens his jaws, gives his head a shake, stands there very pleased with himself; ends on idle
After window_bite they all start and end on window_hold_loop's first frame, except the loops."""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
import heads, anim as A, poses3 as PS, walk as W, fall as F, run as R, sleep as S, happy as HP, base, bone as BN, flip as FP
from dog import Layer, compose

# jaws clamped on the window: '_' lets it show through, A = a canine over it
heads.MOUTH['window'] = (6, 39, ["_aaaaaaahi", "____A__MMh", "_______MMh", "_aaAMMMMhc", "__aazBzphc", "_..aaBzBpc", "_..._aaaaac"])
TEETH = (9.5, 41.0)                                             # in the head picture
st, dog, idle = base.stand_frame, BN.dog, A.idle_frame
WAG = [22, 40, 56, 40]


def low(m, ddy=0, ddx=0, dt=0, tail=-36, **h):                    # standing with it, neck low and reaching, as with the bone
    return dog(head=dict(BN.carry(ddx=ddx, ddy=ddy, dtilt=dt), mouth=m, **h), tail=('hang', tail))


def hold(**k): return low('window', **k)


def hold_loop():
    return [dog(breath=A.BREATH[i], head=BN.carry(ddy=-A.HEADUP[i], eyes='half' if i in (7, 8) else 'open', mouth='window'), tail=BN.WAG[i % 4]) if i else hold() for i in range(12)]


def spot():
    """an app! ears up, he looks up at it, head on one side, tail starts"""
    q = [(0, 0, 8, -28), (-1, 2, 14, -30), (-1, 6, 12, -32), (-2, 9, 8, -34), (-2, 11, 4, -36), (-2, 11, 6, -40), (-2, 11, 6, -44), (-2, 8, 12, -46),
         (-1, 1, 16, -44), (-1, -7, 18, -40), (-1, -9, 14, -44), (-1, -9, 18, -48), (-1, -9, 12, -44), (-1, -3, 8, -40), (-2, 5, 4, -46), (-2, 8, 0, -50)]
    return [st(head_dy=a, tilt=t, ear=e, tail=('hang', w), mouth='tongue' if i > 13 else 'closed') for i, (a, t, e, w) in enumerate(q)]


def bite():
    """sinks back on his haunches, then his head darts out, jaws wide, and snaps shut on the edge (frame 6)"""
    c = lambda p, X, Y, b, **h: dog(pitch=p, dx=X, dy=Y, nf=((42, 92), 0, b * .1), ff=((34.5, 91), 0, b * .08), nh=((75, 92), b), fh=((70, 91), b), head=h, tail=('hang', -30 - 2 * max(0, 3 - X)))
    return [c(1, 1, 1, 3, tilt=5, dx=0, dy=-1, ear=4), c(2, 3, 3, 8, tilt=3, dx=1, dy=1, ear=0), c(3, 4, 4, 11, tilt=1, dx=2, dy=2, ear=-4, eyes='half'),
            c(2, 1, 3, 7, tilt=4, dx=-1, dy=2, ear=-10, mouth='chew'), c(0, -2, 1, 0, tilt=5, dx=-4, dy=3, ear=-16, mouth='yawn'),
            c(-1, -3, 1, -4, tilt=3, dx=-5, dy=4, ear=-16, mouth='yawn'),
            c(-1, -3, 1, -4, tilt=1, dx=-5, dy=4, ear=8, mouth='window', eyes='half'), c(0, -2, 1, -3, tilt=-2, dx=-4, dy=5, ear=10, mouth='window', eyes='half'),
            c(0, -1, 0, 0, tilt=2, dx=-3, dy=5, ear=2, mouth='window'), hold()]


def shake():
    q = [(8, -14, 0), (13, -22, 1), (0, 6, 0), (-12, 18, -1)]
    return [hold(ddy=1, dt=2, ear=-6), hold(ddy=2, dt=-3, ear=-10)] + [hold(ddx=q[i % 4][2], dt=q[i % 4][0], tail=[-40, -47, -52, -47][i % 4], ear=q[i % 4][1], eyes='closed' if i % 2 else 'half') for i in range(10)] + [hold(dt=3, ear=8), hold()]


# ---------------------------------------------------------------- up for a high one
def rear_up(a):
    """for a window over his head: up on his hind legs, snaps shut on it (frame 5) and drags it down with his weight"""
    def r(q, m, ear=0, eyes='open', w=0, sq=0):
        pt = 40 * a * q; X, Y = HP._hip_fixed(pt)
        return dog(pitch=pt, dx=X + 1.5 * q, dy=Y - 2 * q + sq, nf=((42 - 13 * a * q, 92 - 30 * a * q + w), -36 * a * q, 1.8 * a * q), ff=((34.5 - 7 * a * q, 91 - 29 * a * q - w), -32 * a * q, 1.6 * a * q), nh=((75, 92), 2 + sq * 3), fh=((70, 91), 2 + sq * 3),
                   head=dict(mouth=m, eyes=eyes, ear=ear, tilt=30 * a * q, dx=-1 * q, dy=q), tail=('hang', -30 + 26 * q))
    return [r(0, 'closed', 4, sq=2), r(0, 'closed', -4, sq=4), r(.35, 'chew', -10, sq=1), r(.8, 'yawn', -14), r(1.04, 'yawn', -12), r(1.06, 'window', 10, 'half'), r(1., 'window', 6, w=1.5), r(1., 'window', -4, 'half', w=-1.5),
            r(.85, 'window', -10, 'half', w=1), r(.55, 'window', -14), r(.2, 'window', 12), pull(.4, 4.5, 3, nf=((42, 92), 0, 1.2), ear=-6, wag=60, hind=75.5), hold(ddy=1, ear=4), hold()]


JUMP_FRAMES = [(0, 93), (11, 95), (10, 108), (10, 117), (9, 119), (8, 116), (6, 107), (5, 97)]                # where each frame of the leap is cut out of the world: its left edge, the height of its top row


def jump():
    """sinks, springs straight up off his hind legs, bites it at the top and comes down with it, hind paws first. -> frames, moves
    (minus = backward), how high his frame is on each frame. In the air his middle follows his real gravity (5.86 px a frame squared)"""
    out, xs, ups = [], [], []
    def put(img, x=0, up=0): out.append(img); xs.append(x); ups.append(up)
    sink = lambda p, dy, b, tilt, hdy, e=-4: F.frame(pitch=p, dy=dy, nf=((42, 92), 0, b * .1), ff=((34.5, 91), 0, b * .08), nh=((75, 92), b), fh=((70, 91), b), head=dict(tilt=tilt, dy=hdy, ear=e), tail=('hang', -34))
    for a in ((1, 0, 0, 16, -2), (3, 3, 9, 20, -2), (6, 6, 18, 24, -1), (8, 7, 21, 26, -1, -10)): put(sink(*a))
    hang = lambda p, f, a, b, c, r=-20, d=0: FP.HR(a + p + f - d, b + p + f - d, c + p + f - d, r)              # hind leg given as it hangs in the air
    P = [dict(cx=55, h=44, pitch=36, flex=2, nf=FP.FR(-50, 80, -20, (-3, -3)), ff=FP.FR(-62, 80, -20, (-3, -3)), nh=FP.W(75, 1, 0, m=14), fh=FP.W(70, 2, 0, m=14), head=(-1, 1), atilt=34, ear=-14, tail=-50),
         dict(cx=61, h=50, pitch=52, flex=-1, nf=FP.FR(-54, 70, -20, (-3, -3)), ff=FP.FR(-66, 70, -20, (-3, -3)), nh=FP.W(75, 1, -26, toe=1, m=40), fh=FP.W(70, 2, -24, toe=1, m=38), head=(2, 7), atilt=36, ear=-30, tail=-56, mouth='chew')]
    air = [(60, 63, 54, 40, 'yawn', FP.FR(-52, 80, -20, (-3, -3)), FP.FR(-66, 78, -20, (-3, -3)), (-8, 52, 34, -34), 0, -30, -54), (59.5, 71.5, 56, 40, 'yawn', FP.FR(-46, 88, -20, (-3, -3)), FP.FR(-60, 86, -20, (-3, -3)), (-22, 56, 30, -30), 1, -30, -46),
           (59, 74, 54, 36, 'window', FP.FR(-40, 92, -22, (-3, -3)), FP.FR(-56, 90, -22, (-3, -3)), (-34, 54, 20, -22), 2, -24, -40), (58, 71, 44, 26, 'window', FP.FR(-42, 70, -20, (-3, -2)), FP.FR(-56, 68, -20, (-3, -2)), (-36, 46, 10, -12), 3, -8, -44),
           (56.5, 62, 34, 16, 'window', FP.FR(-38, 40, -14, (-3, -1)), FP.FR(-50, 38, -14, (-3, -1)), (-24, 28, 0, -4), 2, 10, -56), (55, 49, 18, 6, 'window', FP.FR(-30, 16, -8, (-2, 0)), FP.FR(-40, 14, -8, (-2, 0)), (-20, 26, 4, 0), 1, 16, -70)]
    for cx, h, p, at, m, nf, ff, hl, fl, ear, tl in air:
        P.append(dict(cx=cx, h=h, pitch=p, atilt=at, mouth=m, nf=nf, ff=ff, nh=hang(p, fl, *hl), fh=hang(p, fl, *hl, d=9), flex=fl, head=(2, 6) if h > 60 and p > 40 else (0, 1), ear=ear, tail=tl))
    for i, p in enumerate(P):
        ww = JUMP_FRAMES[i]; put(FP.draw(**p, win=ww)[0], ww[0], ww[1] - 93)
    L = 3
    N = lambda **k: put(F.frame(**k), L, 0)
    N(pitch=10, dx=-1, dy=1, nf=((32, 85), -20, 0), ff=((28, 83.5), -16, 0), nh=((75, 92), 7), fh=((70, 91), 7), head=dict(ear=14, tilt=-2, mouth='window'), tail=('up', 44))
    N(pitch=1, dx=0, dy=3, nf=((42, 92), 0, 1.2), ff=((34.5, 91), 0, 1.0), nh=((75, 92), 11), fh=((70, 91), 11), head=dict(ear=-4, tilt=-7, dy=1, eyes='half', mouth='window'), tail=('up', 62))
    N(pitch=0, dx=0, dy=4, nf=((42, 92), 0, 1.7), ff=((34.5, 91), 0, 1.4), nh=((75, 92), 12), fh=((70, 91), 12), head=dict(ear=-8, tilt=-7, dy=2, mouth='window'), tail=('up', 78))
    N(pitch=0, dx=0, dy=1, nf=((42, 92), 0, .6), ff=((34.5, 91), 0, .5), nh=((75, 92), 4), fh=((70, 91), 4), head=dict(ear=2, tilt=0, mouth='window'), tail=('up', 66))
    for i, w in enumerate([50, 38, 28, 40, 52, 60]): put(st(head_dy=-2 if 1 <= i <= 4 else -1, tilt=6, mouth='window', ear=(4, 6, 6, 4)[i % 4], tail=('up', w)), L, 0)
    for im in (low('window', -4, 1, 0, -40), low('window', -2, 1, 0, -44), hold()): put(im, L, 0)
    return out, [xs[i] - xs[i + 1] for i in range(len(xs) - 1)] + [0], ups


# ---------------------------------------------------------------- walking off with it
def pull(b=0., hdx=0., tilt=0., nf=None, ff=None, eyes='open', ear=-8, wag=70, shiver=0., hind=None):
    """leaning into it like a sled dog: chest low and forward, haunches driving, hind legs stretched out behind. b 0 to 1"""
    return dog(pitch=-3 * b, dx=-2 - 2.6 * b + shiver, dy=1.5 + 3 * b, nf=nf or ((42, 92), 0, .9 * b), ff=ff or ((34.5, 91), 0, .7 * b), nh=((78, 92), -16 * b) if hind is None else ((hind, 90), -6), fh=((73, 91), -16 * b) if hind is None else ((hind - 5, 90), -6),
               head=dict(mouth='window', eyes=eyes, ear=ear, tilt=1 - 5 * b + tilt, dx=-2.5 + hdx - b, dy=5 + 1.5 * b), tail=('up', wag))


def heave():
    """the window is heavy: he leans in, strains, it jerks loose a little; again, harder, and it comes"""
    o = [hold(ear=-4), pull(.15, wag=88, hind=76.5), pull(.45, 1, wag=80)]
    o += [pull(.6, 1.2 + (.8 if i % 2 else 0), -1, eyes='half', ear=-14 - 3 * (i % 2), wag=[74, 68][i % 2], shiver=.7 * (i % 2)) for i in range(5)]
    o += [pull(.85, 0, 2, ear=8, wag=62), pull(.55, .5, 4, ear=4, wag=70), pull(.4, 1, 1, wag=78)]
    o += [pull(.75, 1.5 + (.9 if i % 2 else 0), -2, eyes='closed' if i in (3, 4) else 'half', ear=-18 - 3 * (i % 2), wag=[70, 62][i % 2], shiver=.8 * (i % 2)) for i in range(6)]
    o += [pull(1., -.5, 3, ear=12, wag=54), pull(.8, 0, 5, ear=8, wag=60), pull(.45, 0, 2, wag=66), pull(.2, 0, 0, wag=78, hind=76.5), hold(tail=-46)]
    return o


# ---- the walk: a heavy four-beat walk (hind, front, hind, front), each paw on the floor 10 frames of 16, 2 px a frame
N, DUTY, V = 16, 10 / 16, 2
PH = dict(nh=0., nf=.75, fh=.5, ff=.25)                          # near hind, near front a quarter later, then the far side
MID = dict(nf=40.5, ff=37., nh=76.5, fh=71.5)
LIFT = dict(nf=4.5, ff=4.5, nh=3.5, fh=3.5)


def legs_at(k):
    out = {}
    for n in PH:
        u = (k / N + PH[n]) % 1.; r = V * N * DUTY / 2
        if u < DUTY: out[n] = (MID[n] - r + 2 * r * u / DUTY, 0.)
        else: s = (u - DUTY) / (1 - DUTY); e = s * s * (3 - 2 * s); out[n] = (MID[n] + r - 2 * r * e, LIFT[n] * math.sin(math.pi * s))
    return out


def walk_frame(legs, drop=2., hdx=0., hdy=0., tilt=0., tail=('up', 68), eyes='open', ear=-6., lean=1.):
    up = lambda p: (p[0] - 1.5 * lean, p[1] + drop); at = (-1.5 * lean, drop); tx = (round(at[0]), round(at[1]))
    far = Layer(sep=True, side=True)
    W.front_leg_w(far, up(W.FF_ELBOW), (legs['ff'][0], 91), legs['ff'][1], tx, dark=True, paw='small')
    W.hind_leg_w(far, up(W.FH_STIFLE), up(W.FH_BACK), (legs['fh'][0], 91), legs['fh'][1], 70, tx, dark=True)
    tl = PS.tail_layer(((71 if tail[0] == 'up' else 75) - 1.5 * lean, (52 if tail[0] == 'up' else 54) + drop), tail[1], hang=tail[0] == 'hang')
    hx, hy, t = -2 - 2 * lean + hdx, 5 + lean + hdy, 1 - 2 * lean + tilt
    body = BN.reach_body(S.Pose(0, at[0], drop), (hx, hy), at=tx)
    nhl = Layer(sep=True, side=True); W.hind_leg_w(nhl, up(W.NH_STIFLE), up(W.NH_BACK), (legs['nh'][0], 92), legs['nh'][1], 75, tx); nhl.merge_poly([up(p) for p in F.NH_MERGE])
    nfl = Layer(sep=True, side=True); W.front_leg_w(nfl, up(W.NF_ELBOW), (legs['nf'][0], 92), legs['nf'][1], tx, paw='big'); nfl.merge_poly([up(p) for p in F.NF_MERGE])
    hd = A.head_layer(A.head_img(eyes, 'window', ear), (A.HEAD_AT[0] + at[0] + hx, A.HEAD_AT[1] + drop + hy), t)
    return compose([tl, far, body, nhl, nfl, hd])


def walk_pose(k):                                               # sinks as a front paw takes his weight, head nods with it and stretches on the push
    w = 2 * math.pi * 2 * k / N
    return dict(drop=[2, 2, 1, 1, 1, 1, 2, 2][k % 8], hdy=[0, 1, 1, 1, 0, 0, 0, 0][k % 8], hdx=[0, 0, 0, -1, -1, -1, 0, 0][k % 8], tilt=[0, -2, -2, 0, 2, 2, 2, 0][k % 8],
                tail=('up', 66 + 7 * math.sin(2 * math.pi * k / N)), ear=-6 + 4 * math.sin(w), eyes='open')


def walk_loop(): return [walk_frame(legs_at(k), **walk_pose(k)) for k in range(N)]


REST_L = dict(nf=42., ff=34.5, nh=75., fh=70.)
S_MOVE, Z_MOVE = [.5, 1, 1.5, 1.5, 2, 2], [2, 1.5, 1, 1, .5, 0, 0]


def blend(seq, end, mv, order):
    """legs from one stance to another; the frame moves mv, so a planted paw slides back by it; two paws at a time swing"""
    n = len(mv); cur = dict(seq); out = []; tot = 0
    for i in range(n):
        d = {}
        for q in cur:
            a, b = order[q]
            if a <= i < b:
                s = (i - a + 1) / (b - a); x0 = seq[q] + sum(mv[:a]); x1 = end[q] - sum(mv[b - 1:n - 1]) if b < n else end[q]
                d[q] = (x0 + (x1 - x0) * s * s * (3 - 2 * s), 3.2 * math.sin(math.pi * s))
            elif i < a: d[q] = (seq[q] + sum(mv[:i]), 0.)
            else: d[q] = (end[q] - sum(mv[i:n - 1]), 0.)
        out.append(d)
    return out


def walk_start():
    L = {q: v[0] for q, v in legs_at(-1).items()}
    lg = blend(REST_L, L, S_MOVE, dict(nh=(3, 6), nf=(1, 3), fh=(0, 2), ff=(4, 6)))
    return [walk_frame(g, drop=[.5, 1, 1.5, 2, 2, 2][i], lean=[.2, .4, .6, .8, 1, 1][i], tail=[('hang', -50), ('up', 96), ('up', 86), ('up', 78), ('up', 70), ('up', 64)][i]) for i, g in enumerate(lg)]


def walk_stop():
    L = {q: v[0] for q, v in legs_at(0).items()}
    lg = blend(L, REST_L, Z_MOVE, dict(ff=(0, 2), nh=(1, 3), nf=(2, 4), fh=(3, 5)))
    return [walk_frame(g, drop=[2, 1.5, 1, 1, .5, .5, 0][i], lean=[1, .9, .7, .5, .3, .1, 0][i], tail=[('up', 66), ('up', 72), ('up', 82), ('up', 92), ('hang', -52), ('hang', -46), ('hang', -40)][i]) for i, g in enumerate(lg)][:-1] + [hold()]


# ---------------------------------------------------------------- pulling it backwards
def brace(b=0., tilt=0., ear=-8, hdy=0., hdx=0., eyes='open', wag=60, step=0., mouth='window', up=0., **k):
    """leaning back on the rope: rump low, front legs braced ahead of him, neck stretched along the rope. b: how hard, 0 to 1.
    up: 0 to 1, the rope goes up to your hand"""
    f = dict(pitch=5 + 2 * up + 4 * b, dx=2.5 + 2.4 * b, dy=5.5 + 2 * b, nf=((35, 92), 0, 0), ff=((27.5, 91), 0, 0), nh=((77, 92), 15 + 7 * b), fh=((71.5, 91), 15 + 7 * b), tail_in=3,
             head=dict(mouth=mouth, eyes=eyes, ear=ear, tilt=-3 + 20 * up + tilt, dx=-5 - 1.5 * b + hdx, dy=9 + 1.5 * b - 7 * up + hdy), tail=('up', wag - 14))
    f.update(k); return dog(**f)


def back_loop():                                                 # steps back, 2 px a frame, diagonal pairs
    out = []
    for i in range(8):
        def leg(x, y, ph, lift):
            u = ((i / 8) + ph) % 1.0
            if u < .5: return x + 4 - 16 * u, y, 0.
            s = (u - .5) * 2; return x - 4 + 8 * (s * s * (3 - 2 * s)), y - lift * math.sin(math.pi * s), -10 * math.sin(math.pi * s)
        a, b, c, d = leg(35, 92, 0, 4), leg(27.5, 91, .5, 3.5), leg(78, 92, .5, 3), leg(72.5, 91, 0, 3)
        out.append(brace(.7 + .2 * math.sin(math.pi * i / 2), tilt=[0, 2, 3, 2, 0, -2, -3, -2][i], nf=((a[0], a[1]), a[2], .6 if a[1] < 91 else 0), ff=((b[0], b[1]), b[2], .5 if b[1] < 90 else 0),
                         nh=((c[0], c[1]), 13), fh=((d[0], d[1]), 13), wag=[60, 50, 42, 50][i % 4]))
    return out


def back_start(): return [hold(ddy=1, dt=-2, tail=-46), brace(0, dx=1, dy=2, nf=((39, 90), -8, .5), ff=((32, 91), 0, 0), nh=((76.5, 92), 6), fh=((71, 91), 6), wag=80, mouth='window'),
                          brace(.2, dx=2, dy=4, nf=((36, 92), 0, 0), ff=((29, 89), -6, .4), nh=((77, 92), 10), fh=((71.5, 91), 10), wag=72, mouth='window'), brace(.5, wag=66, mouth='window')]


def back_stop(): return list(reversed(back_start()))[1:] + [hold()]


def let_go():
    """opens his jaws, takes his head away, gives it a shake and stands there very pleased with himself"""
    o = [low('chew', 0, 0, 1, -40), low('bark', 1, 1, -3, -42, ear=6), st(head_dy=2, head_dx=1, tilt=-4, mouth='chew', ear=10, tail=('hang', -40)), st(head_dy=0, tilt=0, ear=6, tail=('hang', -36))]
    o += [st(tilt=t, ear=e, eyes='half' if i % 2 == 0 else 'closed', tail=('hang', -44)) for i, (t, e) in enumerate(((8, -16), (0, 6), (-9, 18), (2, -6)))]
    o += [st(head_dy=-1, tilt=t, mouth='tongue', ear=e, tail=('hang', w)) for t, e, w in ((5, 8, -40), (8, 4, -48), (8, 0, -54), (8, 0, -48), (8, 0, -40), (8, 0, -48), (7, 0, -54), (4, 0, -46))]
    return o + [st(tilt=2, tail=('hang', -36)), idle()]


# ---------------------------------------------------------------- all of them
CLIPS = {'window_spot': spot, 'window_bite': bite, 'window_rear_low': lambda: rear_up(.5), 'window_rear': lambda: rear_up(1.), 'window_jump': lambda: jump()[0], 'window_hold_loop': hold_loop,
         'window_shake': shake, 'window_heave': heave, 'window_walk_start': walk_start, 'window_walk_loop': walk_loop, 'window_walk_stop': walk_stop, 'window_back_start': back_start,
         'window_back_loop': back_loop, 'window_back_stop': back_stop, 'window_let_go': let_go}
LOOPS = ('window_hold_loop', 'window_walk_loop', 'window_back_loop')
MOVES = {'window_walk_start': S_MOVE, 'window_walk_loop': [V] * N, 'window_walk_stop': Z_MOVE, 'window_back_start': [0, -1, -1, -2], 'window_back_loop': [-2] * 8, 'window_back_stop': [-2, -1, -1, 0]}
CATCH = {'window_bite': 6, 'window_rear_low': 5, 'window_rear': 5, 'window_jump': 8}
SOUNDS = {'window_spot': [(3, 'sniff', .5)], 'window_bite': [(6, 'tooth')], 'window_rear_low': [(5, 'tooth'), (6, 'growl', .5), (10, 'step')], 'window_rear': [(5, 'tooth'), (6, 'growl', .5), (10, 'step')],
          'window_jump': [(5, 'whoosh'), (8, 'tooth'), (12, 'land')], 'window_shake': [(1, 'growl'), (3, 'ear_flap')], 'window_heave': [(3, 'growl'), (8, 'scrape'), (12, 'growl'), (17, 'scrape')],
          'window_walk_start': [(3, 'step')], 'window_walk_loop': [(0, 'step'), (4, 'step'), (8, 'step'), (12, 'step')], 'window_walk_stop': [(3, 'step')], 'window_back_start': [(1, 'growl')],
          'window_back_loop': [(0, 'step'), (2, 'growl', .2), (4, 'step')], 'window_back_stop': [(1, 'step')], 'window_let_go': [(0, 'tooth'), (5, 'ear_flap')]}


def teeth(name):
    """where his teeth are on each frame (x, y in his frame), None while his jaws aren't on the window"""
    log, img, layer, comps = [], A.head_img, A.head_layer, [(m, m.compose) for m in (base, BN, F, FP, sys.modules[__name__])]; now = [None, None]
    def head_img(eyes='open', mouth='closed', ear=0.0): now[0] = mouth; return img(eyes, mouth, ear)
    def head_layer(im, at, tilt=0.0, pivot='center'): now[1] = R.head_map(at, tilt)(TEETH) if now[0] == 'window' else None; return layer(im, at, tilt, pivot)
    def watched(real):
        def f(layers): out = real(layers); log.append((out, now[1])); return out
        return f
    try:
        A.head_img, A.head_layer = head_img, head_layer
        for m, c in comps: m.compose = watched(c)
        frames = CLIPS[name]()
    finally:
        A.head_img, A.head_layer = img, layer
        for m, c in comps: m.compose = c
    return [next((p for o, p in log if o is f), None) for f in frames]
