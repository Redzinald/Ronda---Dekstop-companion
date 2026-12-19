"""Ronda eats from his bowl, then pushes the empty bowl off the screen. 96x96 frames, facing left.

Head lowering: the neck swings down about its base near the withers (PIV), so the head travels on an arc,
forward and down, like a real dog reaching for a bowl. The torso outline has the same 25 points in the idle
and the eating pose (poses3.STAND_SIL, poses5.EAT_SIL); the neck points rotate with the head and blend into
the eating pose's, so every in-between is a clean silhouette.

The bowl is a separate prop (bowl.py) in two layers: BACK behind his head, FRONT in front of it.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys, math
sys.path.insert(0, HERE)
import numpy as np
from dog import Layer, compose, spline
import poses3 as P
import poses5 as P5
import anim as A
import walk as WK
import bowl as B
import heads

# chewing: the jaw a little open (between 'closed' and 'bark'): one row of dark mouth, the lower jaw a pixel lower
heads.MOUTH['chew'] = (7, 39, ["......ahi",
                               ".aMMMMMMh",
                               ".azBzzphc",
                               "__aaaaacc",
                               "___"])

NECK_IDX = [0, 1, 20, 21, 22, 23, 24]            # outline points that belong to the neck and throat
IDLE_AT, EAT_AT = A.HEAD_AT, (31.0, 62.0)          # head anchor (back of the skull)
EAT_TILT = -45.0
PIV = (42.1, 51.2)                                 # neck base: both anchors are 15.5 px from it


def _ang(p):
    return math.atan2(p[1] - PIV[1], p[0] - PIV[0])


A0, A1 = _ang(IDLE_AT), _ang(EAT_AT)
if A1 - A0 > math.pi:
    A1 -= 2 * math.pi
if A0 - A1 > math.pi:
    A1 += 2 * math.pi


def _rot(p, a):
    x, y = p[0] - PIV[0], p[1] - PIV[1]
    c, s = math.cos(a), math.sin(a)
    return (PIV[0] + x * c - y * s, PIV[1] + x * s + y * c)


def neck_pt(p_idle, p_eat, s):
    """a neck point at lowering s (0 idle, 1 eating): rotated with the neck, blended into the eating pose"""
    r = _rot(p_idle, (A1 - A0) * s)
    r1 = _rot(p_idle, (A1 - A0))
    return (r[0] + s * (p_eat[0] - r1[0]), r[1] + s * (p_eat[1] - r1[1]))


def head_pose(s, dx=0.0, dy=0.0, dtilt=0.0):
    at = neck_pt(IDLE_AT, EAT_AT, s)
    return (at[0] + dx, at[1] + dy), EAT_TILT * s + dtilt


def sil(s, bob=0.0):
    out = []
    for i, (pi, pe) in enumerate(zip(P.STAND_SIL, P5.EAT_SIL)):
        if i in NECK_IDX:
            x, y = neck_pt(pi, pe, s)
        else:
            x, y = pi[0] + (pe[0] - pi[0]) * s, pi[1] + (pe[1] - pi[1]) * s
        if y <= 56:
            y -= bob
        out.append((x, y))
    return out


def body_layer(s, bob=0.0):
    """torso + neck at lowering s, with the markings following the neck"""
    B_ = Layer(sep=True)
    B_.shape(spline(sil(s, bob)), 'coat', 7)
    sad = [(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5), (56, 51.6), (50, 50.6)]
    B_.shape(spline([(x, y - bob) for x, y in sad]), 'saddle', 8)
    belly = [(40, 69.6), (50, 65.6), (57, 64.4), (60, 65.6), (52, 67.6), (44, 69.4)]
    B_.shape(spline(belly), 'coat_dk', 10)
    nape_i = [(33.5, 42.5), (36.5, 40.5), (39.5, 44.5), (41, 48.5), (38.5, 49.5), (35, 47.5)]
    nape_e = [(32, 60), (36.5, 52.4), (41.5, 48.2), (42.5, 51.5), (38, 55.5), (34, 61.5)]
    B_.shape(spline([neck_pt(a, b, s) for a, b in zip(nape_i, nape_e)]), 'saddle_dk', 11)
    chest_i = [(26, 54), (28.4, 50.5), (29.4, 56), (29, 64), (27.6, 67), (25.8, 62), (25.4, 57)]
    chest_e = [(25.4, 60), (27.4, 58.4), (28.6, 62), (28.4, 66), (27, 67.6), (25.4, 64), (25.4, 61)]
    B_.shape(spline([(a[0] + (b[0] - a[0]) * s, a[1] + (b[1] - a[1]) * s) for a, b in zip(chest_i, chest_e)]), 'chest', 9)
    return B_


def tail(kind, ang, bob=0.0):
    if kind == 'hang':
        return P.tail_layer((75, 54 - bob), ang)
    return P.tail_layer((71, 52 - bob), ang, hang=False)


def prop_layer(img, at):
    L = Layer(sep=False, rim=False)
    P5.paste_into(L, img, at)
    return L


BOWL_AT = (5, 92 - (B.H - 1))                      # bowl image top-left when he eats (bottom row on the floor)


def frame(s=0.0, dx=0.0, dy=0.0, dtilt=0.0, eyes='half', mouth='closed', tail_=('hang', -24), bob=0.0,
          legs=None, food=None, bowl_at=BOWL_AT, bowl=True):
    """one frame: lowering s, head offsets, tail, optional walking legs, and the bowl with `food` pixels left"""
    layers = [tail(*tail_, bob=bob)]
    up = lambda p: (p[0], p[1] - bob)
    far = Layer(sep=True, side=True)
    if legs is None:
        P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
        P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    else:
        at = (0, -int(round(bob)))                     # walk.py pins each leg's texture to the body and paw (whole px)
        WK.front_leg_w(far, up(WK.FF_ELBOW), (legs['ff'][0], WK.GROUND['ff']), legs['ff'][1], at, dark=True, paw='small')
        WK.hind_leg_w(far, up(WK.FH_STIFLE), up(WK.FH_BACK), (legs['fh'][0], WK.GROUND['fh']), legs['fh'][1], WK.NEUTRAL['fh'], at, dark=True)
    layers.append(far)
    layers.append(body_layer(s, bob))
    nhl = Layer(sep=True, side=True)
    nfl = Layer(sep=True, side=True)
    if legs is None:
        P.hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
        P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    else:
        WK.hind_leg_w(nhl, up(WK.NH_STIFLE), up(WK.NH_BACK), (legs['nh'][0], WK.GROUND['nh']), legs['nh'][1], WK.NEUTRAL['nh'], at)
        WK.front_leg_w(nfl, up(WK.NF_ELBOW), (legs['nf'][0], WK.GROUND['nf']), legs['nf'][1], at, paw='big')
    nhl.merge_poly([(62, 58 - bob), (79, 55 - bob), (79, 64 - bob), (70, 66.5 - bob), (63, 66.5 - bob)])
    nfl.merge_poly([(28, 56 - bob), (46, 56 - bob), (46, 70.2 - bob), (28, 70.2 - bob)])
    layers += [nhl, nfl]
    if bowl:
        layers.append(prop_layer(B.back_img(B.FOOD if food is None else food), bowl_at))
    at, tilt = head_pose(s, dx, dy - bob, dtilt)
    layers.append(A.head_layer(A.head_img(eyes, mouth), at, tilt, pivot='neck'))
    if bowl:
        layers.append(prop_layer(B.front_img(), bowl_at))
    return compose(layers)


# ------------------------------------------------------------------ eating loop and the crumbs
NOSE_SRC = (4.5, 36.5)                             # nose tip in the reference head


def nose(s, dx=0.0, dy=0.0, dtilt=0.0):
    at, tilt = head_pose(s, dx, dy, dtilt)
    return P5.head_point(NOSE_SRC, at, tilt, pivot='neck')


# one bite: the mouth opens and grabs in the food, lifts to the rim with the mouthful, chews (open, shut, open), goes back in
EAT = [dict(dx=-0.5, dy=1.0, dtilt=-2, mouth='chew', tail_=('up', 46)),
       dict(dx=0.0, dy=-1.0, dtilt=4, mouth='closed', tail_=('up', 52)),
       dict(dx=0.5, dy=-2.5, dtilt=8, mouth='chew', tail_=('up', 56)),
       dict(dx=0.5, dy=-2.5, dtilt=8, mouth='closed', tail_=('up', 52)),
       dict(dx=0.5, dy=-2.0, dtilt=7, mouth='chew', tail_=('up', 46)),
       dict(dx=0.0, dy=0.0, dtilt=2, mouth='closed', tail_=('up', 42))]
N_BITES = 40                                       # 40 bites x 6 frames at 8 fps = 30 s


def visible_food():
    """food pixels (bowl coords) that his head never covers during the eating loop"""
    vis = set(B.FOOD)
    for f in EAT:
        a = frame(1.0, food=B.FOOD, **f)
        b = frame(1.0, food=[], **f)
        x0, y0 = BOWL_AT
        diff = set()
        for (x, y) in B.FOOD:
            if (a[y0 + y, x0 + x] != b[y0 + y, x0 + x]).any():
                diff.add((x, y))
        vis &= diff
    return vis


def crumb_order(mouth_x):
    """every food pixel in eating order: per column top-down (you eat from the top), columns nearest the
    mouth first, so the food recedes from his muzzle"""
    cols = {}
    for (x, y) in sorted(B.FOOD, key=lambda p: p[1]):
        cols.setdefault(x, []).append((x, y))
    order = []
    while any(cols.values()):
        best = min((c for c in cols.values() if c), key=lambda c: abs(c[0][0] - mouth_x) + 0.55 * c[0][1])
        order.append(best.pop(0))
    return order


def food_states():
    """N_BITES+1 sets of remaining food pixels; every bite takes the same number of visible pixels"""
    vis = visible_food()
    hidden = [p for p in B.FOOD if p not in vis]
    mouth_x = sum(x for x, _ in hidden) / max(1, len(hidden))
    order = crumb_order(mouth_x)
    nvis = len(vis)
    cuts, seen = [], 0
    for i, p in enumerate(order):
        if p in vis:
            seen += 1
            if seen * N_BITES // nvis > len(cuts) and len(cuts) < N_BITES - 1:
                cuts.append(i + 1)
    cuts.append(len(order))
    states = [list(B.FOOD)]
    for c in cuts:
        states.append(order[c:])
    return states, vis, mouth_x


# ------------------------------------------------------------------ the clips
# every frame: dog params (for frame()), 'bowl': bowl x in his 96 px frame (top-left; None = no bowl),
# 'move': px he moves forward on that frame (the app moves him), 'bite': this frame takes a crumb
BX = BOWL_AT[0]                                    # bowl x while he eats
PUSH_BX = -6                                       # bowl x while he pushes: his muzzle (x 16) on its near rim
PUSH_TILT = 8                                      # head 8 degrees less steep than eating: nose on the rim


def push_legs(k, n=8, a=4.0, lift=2.0):
    """slow diagonal-pair steps: planted paws slide back 2 px a frame (= his move), so feet never skate"""
    legs = {}
    for key, ph in WK.PHASE.items():
        u = ((2 * math.pi * k / n + ph) / (2 * math.pi)) % 1.0
        if u < 0.5:
            fwd, l = a * (1 - 4 * u), 0.0
        else:
            t = (u - 0.5) * 2
            e = t * t * (3 - 2 * t)
            fwd, l = -a + 2 * a * e, lift * math.sin(math.pi * t)
        legs[key] = (WK.NEUTRAL[key] - fwd, l)
    return legs


REST_LEGS = {k: (WK.NEUTRAL[k] if k != 'ff' else 34.5, 0.0) for k in WK.NEUTRAL}


def mix_legs(a, b, t):
    return {k: (a[k][0] + (b[k][0] - a[k][0]) * t, a[k][1] + (b[k][1] - a[k][1]) * t) for k in a}


def F_(s=1.0, bowl=BX, move=0, bite=False, drop=0, **kw):
    return dict(dog=dict(s=s, **kw), bowl=bowl, move=move, bite=bite, drop=drop)


# the bowl falls in front of him (28, 15, 4 px up, lands, a 1 px bounce); he glances down at it as it lands
BOWL_DROP = [-28, -15, -4, 0, -1, 0]
_LOOK = [dict(), dict(), dict(), dict(dy=1, dtilt=-4), dict(dy=1, dtilt=-4), dict()]
BOWL_LANDS = [F_(0.0, drop=d, eyes='open', tail_=('hang', -24), **k) for d, k in zip(BOWL_DROP, _LOOK)]
EAT_START = [F_(0.16, eyes='open', tail_=('hang', -36)),
             F_(0.42, eyes='open', tail_=('hang', -52)),
             F_(0.70, eyes='half', tail_=('up', 96)),
             F_(0.90, eyes='half', tail_=('up', 70)),
             F_(1.0, eyes='half', **EAT[5])]
EAT_LOOP = [F_(1.0, eyes='half', bite=(i == 0), **e) for i, e in enumerate(EAT)]
# licks the empty bowl (the bowl stays put), lifts his head out, then backs up 12 px with his head over the rim and
# puts his nose on the near rim, so the bowl only ever moves when his nose pushes it (changed 2026-12-19: the first
# version slid the bowl 11 px toward his nose while he licked, as if it moved by itself)
LICK_HEAD = [dict(dx=-0.5, dy=1.0, dtilt=-1, mouth='tongue', eyes='half', tail_=('up', 46)),
             dict(dx=-1.0, dy=0.0, dtilt=1, mouth='tongue', eyes='half', tail_=('up', 52)),
             dict(dx=0.0, dy=-1.0, dtilt=4, mouth='closed', eyes='half', tail_=('up', 56)),
             dict(dx=-0.5, dy=0.5, dtilt=2, mouth='tongue', eyes='half', tail_=('up', 52)),
             dict(dx=-0.5, dy=0.0, dtilt=4, mouth='tongue', eyes='open', tail_=('up', 46))]
LICK = [F_(1.0, bowl=BX, **h) for h in LICK_HEAD]
LICK.append(F_(0.9, bowl=BX, dtilt=4, mouth='closed', eyes='open', tail_=('up', 42)))       # head out of the bowl
# backing up: legs run the push steps backwards (phase 6 .. 1), so planted paws stay put while he moves -2 px a frame;
# the bowl stays where it is, so in his frame it moves 2 px a frame toward his nose: x 5, 5, 3, 1, -1, -3, -5, then -7
BACK = [(0.80, 3, 0.0, 44), (0.75, 2, 0.0, 48), (0.74, 2, 0.0, 52), (0.76, 3, 0.0, 50), (0.82, 5, 0.0, 46), (0.93, 7, -0.3, 44)]
for i, (s, dt, dx, wag) in enumerate(BACK):
    LICK.append(F_(s, bowl=BX - 2 * i, move=-2, legs=push_legs(6 - i),
                   dx=dx, dtilt=dt, mouth='closed', eyes='open', tail_=('up', wag)))

# the bowl moves with him, 2 px a frame, nose on the rim (changed 2026-12-19: the old 3, 3, 2, 0 px nudges
# made the bowl stop dead for a frame and then jump while his body kept moving, which looked like a glitch)
C = PUSH_BX
PUSH_BOWL = [C - 1] * 8
# his head stays still against his body (changed 2026-12-19: a bob of [-1, -1, -0.5, 0] made it move 2, 2, 1.5, 2.5 px a
# frame on screen against a torso moving exactly 2). At -0.5 his muzzle front is x 15: one pixel onto the bowl's near rim
PUSH_DX = [-0.5] * 8
PUSH_TAIL = [48, 54, 58, 54, 48, 42, 38, 42]
PUSH_LOOP = [F_(1.0, bowl=PUSH_BOWL[k], move=2, legs=push_legs(k), dx=PUSH_DX[k], dtilt=PUSH_TILT, mouth='closed',
                eyes='open', tail_=('up', PUSH_TAIL[k])) for k in range(8)]
# last shove: the bowl slides 34 px on its own (off the screen) while he stops and lifts his head (licks his lips)
L0 = push_legs(0)
# frame 0 dx -1.0 (was -2.0, which made his nose lurch 3.5 px into the shove, then 1.6): it eases out 2, 2.5, 2.6, 3.2 px
PUSH_END = [F_(1.0, bowl=C - 3, move=1, legs=mix_legs(L0, REST_LEGS, 0.3), dx=-1.0, dtilt=PUSH_TILT, eyes='open', tail_=('up', 50)),
            F_(0.96, bowl=C - 10, legs=mix_legs(L0, REST_LEGS, 0.65), dx=-1.5, dtilt=PUSH_TILT * 0.9, eyes='open', tail_=('up', 56)),
            F_(0.78, bowl=C - 17, legs=mix_legs(L0, REST_LEGS, 0.9), dtilt=PUSH_TILT * 0.7, eyes='open', tail_=('up', 52)),
            F_(0.55, bowl=C - 23, legs=REST_LEGS, dtilt=PUSH_TILT * 0.45, mouth='tongue', eyes='open', tail_=('up', 70)),
            F_(0.30, bowl=C - 28, dtilt=PUSH_TILT * 0.2, mouth='tongue', eyes='open', tail_=('up', 96)),
            F_(0.10, bowl=C - 32, mouth='closed', eyes='open', tail_=('hang', -50)),
            F_(0.0, bowl=None, mouth='closed', eyes='open', tail_=('hang', -24))]
SEQ = {'bowl_lands': BOWL_LANDS, 'eat_start': EAT_START, 'eat_loop': EAT_LOOP, 'lick_bowl': LICK, 'push_loop': PUSH_LOOP, 'push_end': PUSH_END}
LOOPING = {'eat_loop', 'push_loop'}


def render(name, food=None, with_bowl=False):
    """dog frames only (the app draws the bowl), or with the bowl baked in for previews"""
    out = []
    for f in SEQ[name]:
        bx = f['bowl']
        if with_bowl and bx is not None:
            out.append(frame(food=food, bowl_at=(bx, BOWL_AT[1] + f['drop']), **f['dog']))
        else:
            out.append(frame(bowl=False, **f['dog']))
    return out
