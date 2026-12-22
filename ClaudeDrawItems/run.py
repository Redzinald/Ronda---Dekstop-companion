"""Ronda run: a rotary gallop (the cattle dog's running gait). 96x96, facing left, near paws' floor row 92.

How a dog gallops (rotary gallop, double suspension): near hind lands, far hind lands, the hind legs and
spine extend into the EXTENDED flight (front legs reaching far forward, hind legs stretched back), far
fore lands, near fore lands (the lead), the front legs push off and the spine flexes into the GATHERED
flight (front legs folded back under the chest, hind legs swinging forward under the belly), repeat.

Rig: the torso bends at the waist (flex > 0 arches the back, < 0 stretches it), then pitches and moves.
Legs have real joints (front: elbow, carpus, paw; hind: hip, stifle, hock, paw). A planted paw is given
in world space and the leg is solved to reach it, so it never slides: between frames it moves back
exactly RUN_SPEED px, the distance the app moves Ronda.
"""
import sys, math
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from dog import Layer, compose, spline, capsule, rot, ell
import poses3 as P
import anim as A

GROUND = {'nf': 92, 'ff': 91, 'nh': 92, 'fh': 91}
WAIST = (54.0, 47.5)                 # spine bend point, on the top line
PIVOT = (52.0, 57.0)                 # pitch centre
FRONT_END, REAR_START = 44.0, 64.0   # the bend blends between these x

# standing torso (poses3.STAND_SIL) without the neck: withers -> back -> rump -> belly -> chest
TORSO = [(42, 47.4), (50, 46.8), (58, 47.2), (64, 47.4), (69, 49.4), (73, 52.4), (76, 56.5), (77, 60.5),
         (76, 65), (73, 69.5), (67, 70.5), (62, 66.2), (57, 64.6), (50, 66), (44, 68.4), (38, 70.4), (32, 70),
         (28, 67), (25.6, 61.5), (25.4, 56)]
SAD = [(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5), (56, 51.6), (50, 50.6)]
BELLY = [(40, 69.6), (50, 65.6), (57, 64.4), (60, 65.6), (52, 67.6), (44, 69.4)]
CHEST = [(26, 54), (28.4, 50.5), (29.4, 56), (29, 64), (27.6, 67), (25.8, 62), (25.4, 57)]

# joints in standing body space
NF_ELBOW, FF_ELBOW = (38.5, 68.0), (33.0, 67.0)
NH_HIP, FH_HIP = (69.0, 58.0), (65.0, 58.0)
NH_BUTT, FH_BUTT = (76.5, 61.0), (71.5, 61.0)        # back of the thigh, where it leaves the rump
TAIL_BASE = (74.5, 53.5)
FOREARM, PASTERN = 13.0, 6.5                          # elbow -> carpus, carpus -> paw entry
THIGH, GASKIN, META = 13.0, 13.5, 9.5                 # hip -> stifle -> hock -> paw entry
BIG_ENTRY, SM_ENTRY, H_ENTRY = (9.5, 1.0), (8.5, 1.0), (6.5, 1.0)   # where the leg enters each paw image

RUN_SPEED = 14                                        # sprite px a frame


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def vdir(a):
    """bone direction: a = degrees from straight down, positive = toward the back (+x)"""
    r = math.radians(a)
    return (math.sin(r), math.cos(r))


def add(p, v, k=1.0):
    return (p[0] + v[0] * k, p[1] + v[1] * k)


def ang_of(v):
    return math.degrees(math.atan2(v[0], v[1]))


class Body:
    def __init__(self, flex=0.0, pitch=0.0, dx=0.0, dy=0.0):
        self.flex, self.pitch, self.dx, self.dy = flex, pitch, dx, dy

    def seg_ang(self, x):
        s = smooth(FRONT_END, REAR_START, x)
        return self.flex * (2 * s - 1)              # front: -flex (chest down), rear: +flex (rump down)

    def T(self, p, seg=None):
        x, y = p
        a = self.seg_ang(x) if seg is None else (-self.flex if seg == 'front' else self.flex)
        q = rot((x, y), WAIST, a)
        q = rot(q, PIVOT, self.pitch)
        return (q[0] + self.dx, q[1] + self.dy)

    def rot_total(self, seg):
        return (-self.flex if seg == 'front' else self.flex) + self.pitch


WARN = []


def ik2(a, c, l1, l2, side):
    """joint b between a and c with |ab| = l1, |bc| = l2; side +1 puts b to the left of a->c (screen),
    -1 to the right. Out of reach: the chain straightens toward c."""
    dx, dy = c[0] - a[0], c[1] - a[1]
    d = math.hypot(dx, dy) or 1e-6
    if d > l1 + l2 + 0.6:
        WARN.append(round(d - l1 - l2, 1))
    if d >= l1 + l2 - 1e-6:
        return add(a, (dx / d, dy / d), l1)
    d = max(d, abs(l1 - l2) + 1e-6)
    x = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    h = math.sqrt(max(0.0, l1 * l1 - x * x))
    ux, uy = dx / d, dy / d
    nx, ny = uy, -ux                                 # left of the direction (screen, y down)
    return (a[0] + ux * x + nx * h * side, a[1] + uy * x + ny * h * side)


# ------------------------------------------------------------------ head and neck
def head_map(at, tilt):
    """head image point (reference coords) -> canvas, matching anim.head_layer(pivot='center')"""
    base = (at[0] + A.HEAD_C[0] - A.NECK_SRC[0], at[1] + A.HEAD_C[1] - A.NECK_SRC[1])
    def f(q):
        r = rot((q[0] - A.HEAD_C[0], q[1] - A.HEAD_C[1]), (0, 0), tilt)
        return (base[0] + r[0], base[1] + r[1])
    return f


def body_layer(body, at, tilt):
    hm = head_map(at, tilt)
    # the neck leaves the back of the skull (below the ear) and runs straight to the withers: a running dog
    # stretches its neck forward, so the top line has no bump behind the head
    skull = hm((29.0, 27.5))
    occ = hm((30.0, 30.5))
    throat = [hm((25.5, 41.0)), hm((21.0, 42.5))]                          # under the jaw
    wither = body.T((42, 47.4))
    lerp = lambda p, q, t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)
    top = [lerp(occ, wither, t) for t in (0.3, 0.55, 0.8)]                 # straight, keeps the spline from bulging
    top = [(x, y + 0.4) for x, y in top]                                    # a hair of sag, never a hump
    chest_top = body.T((27, 51))
    mid_thr = ((throat[0][0] + chest_top[0]) / 2 - 0.8, (throat[0][1] + chest_top[1]) / 2 + 0.3)
    neck_top = [skull, occ]
    mid_top = top[1]
    sil = neck_top + top + [body.T(p) for p in TORSO] + [chest_top, mid_thr] + throat
    B = Layer(sep=True)
    B.shape(spline(sil), 'coat', 7)
    B.shape(spline([body.T(p) for p in SAD]), 'saddle', 8)
    B.shape(spline([body.T(p) for p in BELLY]), 'coat_dk', 10)
    # dark nape patch along the neck top
    nape = [neck_top[0], top[0], top[1], body.T((41, 49.8)), body.T((39, 51.5)), (top[0][0], top[0][1] + 3.4),
            (occ[0] + 0.5, occ[1] + 2.6)]
    B.shape(spline(nape), 'saddle_dk', 11)
    B.shape(spline([body.T(p) for p in CHEST]), 'chest', 9)
    return B


# ------------------------------------------------------------------ legs
def front_leg(L, body, elbow0, spec, dark=False, paw='big', ground=92):
    """spec: dict(x, y = heel (back of the sole), a = paw rotation (0 flat, + toes up), e = elbow offset,
    side = +1 carpus straight/back (stance), -1 carpus folding forward (swing), toe = heel lifts about the toes)"""
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    pimg, piv, entry = (P.FPAW_BIG, P.FPAW_BIG_PIV, BIG_ENTRY) if paw == 'big' else (P.FPAW_SM, P.FPAW_SM_PIV, SM_ENTRY)
    if isinstance(spec, tuple) and spec[0] == 'ik':                   # ('ik', dx, dy from the elbow, side, paw_rel, e)
        _, ex, ey, side, prel, e_off = spec
        elbow = body.T((elbow0[0] + e_off[0], elbow0[1] + e_off[1]), 'front')
        base = body.T(elbow0, 'front')
        ent = (base[0] + ex, min(base[1] + ey, ground - 1.0 - 6.0))   # a swinging paw stays off the floor
        wrist = ik2(elbow, ent, FOREARM, PASTERN, side)
        a = -ang_of((ent[0] - wrist[0], ent[1] - wrist[1])) + prel
        heel = add(ent, rot((piv[0] - entry[0], piv[1] - entry[1]), (0, 0), a))
    elif isinstance(spec, tuple):                                     # ('swing', e, forearm, carpus, paw_rel)
        _, e_off, fa, ca, prel = spec
        elbow = body.T((elbow0[0] + e_off[0], elbow0[1] + e_off[1]), 'front')
        wrist = add(elbow, vdir(fa), FOREARM)
        ent = add(wrist, vdir(fa + ca), PASTERN)
        a = -(fa + ca) + prel
        heel = add(ent, rot((piv[0] - entry[0], piv[1] - entry[1]), (0, 0), a))
    else:
        e_off = spec.get('e', (0, 0))
        elbow = body.T((elbow0[0] + e_off[0], elbow0[1] + e_off[1]), 'front')
        a = spec.get('a', 0.0)
        heel = (spec['x'], spec['y'])
        if spec.get('toe') and a:
            heel = rot(heel, (heel[0] - piv[0], heel[1]), a)          # pivot on the toes
        ent = add(heel, rot((entry[0] - piv[0], entry[1] - piv[1]), (0, 0), a))
        wrist = ik2(elbow, ent, FOREARM, PASTERN, spec.get('side', 1))
    up = body.T((elbow0[0] + e_off[0] * 0.4 + 0.5, elbow0[1] + e_off[1] * 0.4 - 6), 'front')
    L.shape(capsule(elbow, 3.3, wrist, 2.7), tan, 1)
    L.shape(capsule(wrist, 2.8, ent, 2.2), tan, 2)
    L.shape(capsule(up, 4.6, elbow, 3.3), coat, 3)
    L.paste(pimg, piv, heel, a, shade=0.72 if dark else 1.0)
    return dict(elbow=elbow, wrist=wrist, ent=ent)


def hind_leg(L, body, hip0, butt0, spec, dark=False, ground=92):
    """spec: dict(x, y = heel, a = paw rotation, m = metatarsus angle from straight up at the paw
    (+ hock behind the paw, - hock ahead of it), toe = heel lifts about the toes)"""
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    sh = 0.72 if dark else 1.0
    hip = body.T(hip0, 'rear')
    butt = body.T(butt0, 'rear')
    if isinstance(spec, tuple) and spec[0] == 'ik':                   # ('ik', dx, dy from the hip, meta, paw_rel)
        _, ex, ey, ma, prel = spec
        ent = (hip[0] + ex, min(hip[1] + ey, ground - 1.0 - 4.0))
        hock = add(ent, vdir(ma), -META)
        stifle = ik2(hip, hock, THIGH, GASKIN, -1)
        a = -ma + prel
        heel = add(ent, rot((P.HPAW_PIV[0] - H_ENTRY[0], P.HPAW_PIV[1] - H_ENTRY[1]), (0, 0), a))
    elif isinstance(spec, tuple):                                     # ('swing', thigh, gaskin, meta, paw_rel)
        _, ta, ga, ma, prel = spec
        stifle = add(hip, vdir(ta), THIGH)
        hock = add(stifle, vdir(ga), GASKIN)
        ent = add(hock, vdir(ma), META)
        a = -ma + prel
        heel = add(ent, rot((P.HPAW_PIV[0] - H_ENTRY[0], P.HPAW_PIV[1] - H_ENTRY[1]), (0, 0), a))
    else:
        a = spec.get('a', 0.0)
        heel = (spec['x'], spec['y'])
        if spec.get('toe') and a:
            heel = rot(heel, (heel[0] - P.HPAW_PIV[0], heel[1]), a)
        ent = add(heel, rot((H_ENTRY[0] - P.HPAW_PIV[0], H_ENTRY[1] - P.HPAW_PIV[1]), (0, 0), a))
        m = math.radians(spec.get('m', 0.0))
        hock = add(ent, (math.sin(m), -math.cos(m)), META)
        stifle = ik2(hip, hock, THIGH, GASKIN, -1)                      # stifle points forward
    meta_dir = ang_of((ent[0] - hock[0], ent[1] - hock[1]))
    gdir = (hock[0] - stifle[0], hock[1] - stifle[1]); gl = math.hypot(*gdir) or 1
    gn = (gdir[1] / gl, -gdir[0] / gl)                                    # left normal of stifle->hock
    hip_front = body.T((hip0[0] - 7.5, hip0[1] + 1.5), 'rear')
    thigh = [hip_front, add(stifle, gn, 3.2), stifle,
             add(add(hock, gn, 2.3), gdir, -2.0 / gl), add(hock, gn, -2.6),
             add(add(stifle, gn, -3.6), gdir, 0.45), butt, body.T((hip0[0] + 2, hip0[1] - 5), 'rear')]
    L.shape(spline(thigh), coat, 4)
    tanp = [add(stifle, gn, 1.0), add(add(hock, gn, 2.3), gdir, -2.0 / gl), add(hock, gn, -2.6),
            add(add(stifle, gn, -3.0), gdir, 0.55)]
    L.shape(spline(tanp), tan, 5)
    L.paste(P.HMETA, P.HLOW_TOP, (hock[0], hock[1] - 0.5), -meta_dir, shade=sh)
    L.paste(P.HPAW, P.HPAW_PIV, heel, a, shade=sh)
    return dict(hip=hip, stifle=stifle, hock=hock, ent=ent)


def tail_layer(body, ang):
    base = body.T(TAIL_BASE, 'rear')
    return P.tail_layer(base, ang + body.rot_total('rear'), hang=True)


# ------------------------------------------------------------------ frame
HEAD = dict(dx=-5.0, dy=7.0, tilt=-6.0, ear=-14.0, mouth='tongue', eyes='open')


def frame(spec, debug=False):
    b = spec['body']
    body = Body(b.get('flex', 0), b.get('pitch', 0), b.get('dx', 0), b.get('dy', 0))
    hd = dict(HEAD); hd.update(spec.get('head', {}))
    if 'ay' in hd:                                  # steady head: solve the neck offset for an absolute height
        for _ in range(3):
            at = body.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']), 'front')
            hd['dy'] += hd['ay'] - at[1]
    at = body.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']), 'front')
    tilt = hd['atilt'] if 'atilt' in hd else hd['tilt'] + body.rot_total('front')
    far = Layer(sep=True, side=True)
    j = {}
    j['ff'] = front_leg(far, body, FF_ELBOW, spec['ff'], dark=True, paw='small', ground=91)
    j['fh'] = hind_leg(far, body, FH_HIP, FH_BUTT, spec['fh'], dark=True, ground=91)
    tl = tail_layer(body, spec.get('tail', -60))
    bl = body_layer(body, at, tilt)
    nhl = Layer(sep=True, side=True)
    j['nh'] = hind_leg(nhl, body, NH_HIP, NH_BUTT, spec['nh'])
    nhl.merge_poly([body.T(p, 'rear') for p in [(61, 54), (79, 52), (79.5, 62.5), (70, 64), (61, 63)]])
    nfl = Layer(sep=True, side=True)
    j['nf'] = front_leg(nfl, body, NF_ELBOW, spec['nf'], paw='big')
    nfl.merge_poly([body.T(p, 'front') for p in [(29, 55), (45, 55), (45, 66.5), (29, 66.5)]])
    hl = A.head_layer(A.head_img(hd['eyes'], hd['mouth'], hd['ear']), at, tilt)
    out = compose([tl, far, bl, nhl, nfl, hl])
    if debug:
        return out, j
    return out


# ------------------------------------------------------------------ poses
"""gallop poses: 1 extended flight, 2 far fore lands, 3 near fore lands, 4 near fore pushes off,
5 gathered flight, 6 near hind lands, 7 far hind lands, 8 far hind pushes off. Every leg runs the same cycle
(2 frames planted, 6 swinging) shifted by its footfall frame; swinging paws follow a smooth loop around their
own shoulder or hip; planted paws move back RUN_SPEED px a frame."""
H = dict(dx=-4, dy=8)
BODY = [(-6, 0, -3), (-3, -3, -1), (1, -5, 1), (5, -2, 0), (10, 3, -4), (7, 4, -2), (3, 5, -1), (-2, 3, -2)]
HEADS = [(8, -6), (9, -8), (10, -9), (9, -7), (7, -4), (7, -4), (8, -5), (8, -6)]
HEAD_Y = [44.5, 45.5, 46.5, 46.0, 44.5, 43.5, 43.5, 44.0]   # absolute neck-anchor height
HEAD_T = [-6, -7, -8, -7, -5, -4, -4, -5]                    # absolute head tilt
TAILS = [-50, -47, -45, -47, -52, -55, -53, -51]
EARS = [-16, -14, -11, -12, -16, -18, -17, -16]
DX = -3

# swing paw entry points relative to the leg's own (moving) elbow / hip
#   front: after lift-off -> folded -> swinging forward -> reaching -> descending
FSW = [(+11, +12, -1, 0, (3, -2)), (+6, +8, -1, 0, (0, -3)), (-5, +9, -1, -10, (-3, -3)),
       (-13, +12, 1, -35, (-6, -3)), (-16, +13, 1, -35, (-7, -3)), (-14, +15, 1, -25, (-6, -2))]
#   hind: after lift-off (extended back) -> flexing up behind -> folded forward -> reaching -> landing
HSW = [(+12, +27, 60, -10), (+15, +24, 78, 0), (+6, +19, 88, 0), (0, +22, 60, 0), (-12, +25, 30, 0),
       (-16, +28, 10, 0)]


def fsw(k):
    x, y, side, prel, e = FSW[k]
    return ('ik', x, y, side, prel, e)


def hsw(k):
    x, y, m, prel = HSW[k]
    return ('ik', x, y, m, prel)


def cycle(first, plant1, plant2, swing):
    seq = [plant1, plant2] + swing
    return [seq[(i - first) % 8] for i in range(8)]


V = RUN_SPEED
NF = cycle(2, dict(x=24, y=92, e=(-3, 0)), dict(x=24 + V, y=92, a=-22, toe=1, e=(3, 0)),
           [fsw(k) for k in range(6)])
FF = cycle(1, dict(x=26, y=91, e=(-3, 0)), dict(x=26 + V, y=91, a=-15, toe=1, e=(2, 0)),
           [fsw(k) for k in range(6)])
NH = cycle(5, dict(x=56, y=92, m=10), dict(x=56 + V, y=92, a=-15, toe=1, m=35),
           [hsw(k) for k in range(6)])
FH = cycle(6, dict(x=54, y=91, m=10), dict(x=54 + V, y=91, a=-20, toe=1, m=40),
           [hsw(k) for k in range(6)])

F = []
for i in range(8):
    fl, pi, dy = BODY[i]
    F.append(dict(body=dict(flex=fl, pitch=pi, dx=DX, dy=dy), head=dict(H, dy=HEADS[i][0], ay=HEAD_Y[i], atilt=HEAD_T[i], ear=EARS[i]),
                  tail=TAILS[i], nf=NF[i], ff=FF[i], nh=NH[i], fh=FH[i]))


# ------------------------------------------------------------------ transitions
IDLE_PAWS = dict(nf=dict(x=42, y=92), ff=dict(x=34.5, y=91), nh=dict(x=75, y=92), fh=dict(x=70, y=91))
START_MOVE = [0, 6]
STOP_MOVE = [12, 10, 8, 4]          # the last frame is the idle rest frame

START = [
    # crouch: weight back, head drops and reaches, ears go back, tail starts to lift
    dict(body=dict(flex=2, pitch=1, dx=-1, dy=2), head=dict(dx=-2, dy=4, ay=41, atilt=-3, ear=-8, mouth='closed'), tail=-36,
         nf=IDLE_PAWS['nf'], ff=IDLE_PAWS['ff'], nh=dict(IDLE_PAWS['nh'], m=4), fh=dict(IDLE_PAWS['fh'], m=4)),
    # launch: both hind legs drive, front legs lift and reach
    dict(body=dict(flex=-1, pitch=3, dx=-2, dy=0), head=dict(dx=-4, dy=7, ay=44, atilt=-5, ear=-14), tail=-46,
         nf=fsw(3), ff=fsw(2),
         nh=dict(x=75 + START_MOVE[1], y=92, a=-18, toe=1, m=38), fh=dict(x=70 + START_MOVE[1], y=91, a=-14, toe=1, m=32)),
]

_nf2, _ff2 = 42 - STOP_MOVE[2] - STOP_MOVE[3], 34.5 - STOP_MOVE[2] - STOP_MOVE[3]
STOP = [
    # last flight: front legs reach down to brace, hind legs swing under
    dict(body=dict(flex=-4, pitch=2, dx=-3, dy=-2), head=dict(dx=-4, dy=7, ay=44, atilt=-4, ear=-14), tail=-48,
         nf=('ik', -10, +16, 1, -20, (-5, -2)), ff=('ik', -8, +16, 1, -20, (-4, -2)),
         nh=hsw(2), fh=hsw(1)),
    # brace: front paws planted ahead, body rocks back, hind legs about to land under him
    dict(body=dict(flex=2, pitch=4, dx=-2, dy=0), head=dict(dx=-3, dy=5, ay=42, atilt=-2, ear=-12), tail=-44,
         nf=dict(x=_nf2, y=92, e=(-2, 0)), ff=dict(x=_ff2, y=91, e=(-2, 0)),
         nh=('ik', -8, +26, 20, 0), fh=('ik', -4, +24, 30, 0)),
    # hind paws planted under him, settling
    dict(body=dict(flex=1, pitch=2, dx=-1, dy=1), head=dict(dx=-1, dy=2, ay=40, atilt=-1, ear=-6), tail=-34,
         nf=dict(x=_nf2 + STOP_MOVE[2], y=92), ff=dict(x=_ff2 + STOP_MOVE[2], y=91),
         nh=dict(x=75 - STOP_MOVE[3], y=92, m=4), fh=dict(x=70 - STOP_MOVE[3], y=91, m=4)),
]



# ------------------------------------------------------------------ clips
SEQ = {'start_run': START, 'run_loop': F, 'stop_run': STOP}
MOVE = {'start_run': START_MOVE, 'run_loop': [RUN_SPEED] * 8, 'stop_run': STOP_MOVE}   # px a frame for the app
FPS = {'start_run': 12, 'run_loop': 16, 'stop_run': 12}
LOOPING = {'run_loop'}


def render(name):
    fr = [frame(sp) for sp in SEQ[name]]
    if name == 'stop_run':
        fr.append(A.idle_frame())                 # ends on the exact idle rest frame
    return fr


if __name__ == '__main__':
    from PIL import Image, ImageDraw
    S = 3
    for name in SEQ:
        fr = render(name)
        out = Image.new('RGBA', (len(fr) * 96 * S, 96 * S), (162, 204, 130, 255))
        d = ImageDraw.Draw(out)
        for i, f in enumerate(fr):
            out.alpha_composite(Image.fromarray(f, 'RGBA').resize((96 * S, 96 * S), Image.NEAREST), (i * 96 * S, 0))
            d.text((i * 96 * S + 4, 4), str(i + 1), fill=(0, 0, 0))
        out.save(os.path.join(__import__('tempfile').gettempdir(), f'cs_{name}.png'))
    print({n: len(render(n)) for n in SEQ})
