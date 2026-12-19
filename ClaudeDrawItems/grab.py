"""Ronda grab clips (8 fps, 96x96, facing left).

  pick_up        (3)  idle -> held: the scruff is pulled up, front paws leave the floor, the body swings under the hand
  dragged_loop   (8)  held: swings gently from the scruff (pendulum), paws and tail trail the swing, ears flop
  dragged_blink  (8)  the same loop with a blink; swap it in every 3-6 s like idle_blink
  regrab         (2)  caught mid-fall -> held: the body swings back under the hand, legs still kicking

Every frame has an ANCHOR: the scruff pixel the app keeps under the cursor (dangle frames all use (47, 28)).
Frames drawn from the standing body reuse fall.frame (body pitch + paws in world space).
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys, math
sys.path.insert(0, HERE)
import numpy as np
from dog import Layer, compose, spline, rot
import poses3 as P
import anim as A
import fall as F

GRAB = (47.0, 28.0)                 # scruff in the dangle pose (on the back of the neck outline)
SCRUFF_STAND = (38.5, 43.0)         # the same spot on the standing body (STAND_SIL between (36,40) and (39,44))
DRAG_SADDLE = [(48, 29), (52, 35), (54.6, 44), (55.4, 56), (54.8, 66), (51.5, 64), (51.4, 51), (50, 40), (46.8, 32.5)]
DRAG_CHEST = [(34.8, 37), (37.2, 34), (38.4, 42), (38.2, 50), (36, 51), (34.4, 45)]


def dangle_frame(sway=0.0, nf=(0, 0), ff=(0, 0), nh=(0, 0), fh=(0, 0), tail=0.0, ear=0.0,
                 eyes='open', mouth='tongue', tilt=0.0, head_follow=True):
    """poses3.dragged() swung by `sway` degrees around the scruff (positive = clockwise = body swings left).
    nf/ff/nh/fh: extra paw offsets (px) for trailing and kicking; tail: extra angle (deg)."""
    R = lambda p: rot(p, GRAB, sway)
    add = lambda p, d, k=1.0: (p[0] + d[0] * k, p[1] + d[1] * k)
    far = Layer(sep=True, side=True)
    P.dangle_front(far, R((42.5, 52)), add(R((40.5, 60.5)), ff, 0.5), add(R((39.5, 65)), ff), dark=True, paw='small',
                   paw_ang=-46 + sway)
    P.dangle_hind(far, R((46.5, 70)), R((55, 64)), add(R((51, 78.5)), fh), ang=8 + sway, dark=True)
    tl = P.tail_layer(R((52, 71)), -14 + sway + tail)
    body = Layer(sep=True)
    body.shape(spline([R(p) for p in P.DRAG_SIL]), 'coat', 7)
    body.shape(spline([R(p) for p in DRAG_SADDLE]), 'saddle', 8)
    body.shape(spline([R(p) for p in DRAG_CHEST]), 'chest', 9)
    nhl = Layer(sep=True, side=True)
    P.dangle_hind(nhl, R((40.5, 70)), R((51, 63)), add(R((42.5, 79.5)), nh), ang=-12 + sway)
    nhl.merge_poly([R(p) for p in [(39, 56), (58, 56), (58, 68), (39, 68)]])
    nfl = Layer(sep=True, side=True)
    P.dangle_front(nfl, R((37.5, 51)), add(R((34, 60)), nf, 0.5), add(R((32.5, 64.5)), nf), paw='big', paw_ang=-50 + sway)
    nfl.merge_poly([R(p) for p in [(31, 38), (47, 38), (47, 49), (31, 49)]])
    # small swings keep the head still (re-rotating the face every frame makes it flicker); big swings turn it
    at, tl_ = (R((40, 26)), 4 + sway * 0.5 + tilt) if head_follow else ((40, 26), 4 + tilt)
    hd = A.head_layer(A.head_img(eyes, mouth, ear), at, tl_, pivot='neck')
    return compose([far, tl, body, nhl, nfl, hd])


def about(pitch, fixed, shift=(0.0, 0.0)):
    """dx, dy that keep body point `fixed` in place when fall.frame pitches the body"""
    r = rot(fixed, F.PIVOT, pitch)
    return fixed[0] - r[0] + shift[0], fixed[1] - r[1] + shift[1]


def hang_heel(pitch, dx, dy, elbow0, drop=(-1.5, 20.5)):
    e = F.Pose(pitch, dx, dy).T(elbow0)
    return (e[0] + drop[0], e[1] + drop[1])


def _stand_anchor(f):
    return F.Pose(f.get('pitch', 0.0), f.get('dx', 0.0), f.get('dy', 0.0)).T(SCRUFF_STAND)


# ------------------------------------------------------------------ pick_up
def pick_up_frames():
    out = []
    # 1. grabbed: scruff pulled up, front end rises about the hind legs, front paws leave the floor
    p, (dx, dy) = 14.0, about(14.0, F.NH_STIFLE)
    out.append(('stand', dict(pitch=p, dx=dx, dy=dy,
                              nf=(hang_heel(p, dx, dy, F.NF_ELBOW, (-2.0, 20.0)), -26, 0),
                              ff=(hang_heel(p, dx, dy, F.FF_ELBOW, (-1.5, 19.0)), -22, 0),
                              nh=((75, 92), 5), fh=((70, 91), 5),
                              head=dict(eyes='open', mouth='bark', ear=16, tilt=10), tail=('hang', -36))))
    # 2. swinging up: body at 42 deg, hind toes leaving the floor, front legs hang
    p = 42.0
    dx, dy = about(p, F.NH_STIFLE, (-13.0, 2.0))
    out.append(('stand', dict(pitch=p, dx=dx, dy=dy,
                              nf=(hang_heel(p, dx, dy, F.NF_ELBOW, (-1.0, 20.5)), -40, 0),
                              ff=(hang_heel(p, dx, dy, F.FF_ELBOW, (-0.5, 19.5)), -36, 0),
                              nh=(hang_heel(p, dx, dy, F.NH_STIFLE, (5.0, 21.0)), -18),
                              fh=(hang_heel(p, dx, dy, F.FH_STIFLE, (5.0, 20.0)), -14),
                              head=dict(eyes='open', mouth='bark', ear=12, tilt=12), tail=('hang', -20))))
    # 3. almost under the hand: the dangle pose still swung back, paws trailing
    out.append(('dangle', dict(sway=-24, nf=(2.0, 0), ff=(2.0, 0), nh=(3.0, -1), fh=(2.5, -1), tail=-6, ear=10,
                               mouth='closed')))
    return out


# ------------------------------------------------------------------ held loop
def dragged_loop_frames(blink=False, n=8):
    out = []
    for k in range(n):
        th = 2 * math.pi * k / n
        eyes = 'open'
        if blink:
            eyes = {3: 'half', 4: 'closed', 5: 'half'}.get(k, 'open')
        out.append(('dangle', dict(sway=3.5 * math.sin(th),
                                   nf=(1.4 * math.cos(th - 0.6), 0.6 * math.sin(th + 0.6)),
                                   ff=(1.2 * math.cos(th - 0.6), -0.6 * math.sin(th + 0.6)),
                                   nh=(1.8 * math.cos(th - 0.7), 0), fh=(1.6 * math.cos(th - 0.7), 0),
                                   tail=-6 * math.cos(th - 0.8), ear=3 + 3 * math.sin(th - 0.7), eyes=eyes,
                                   head_follow=False)))
    return out


# ------------------------------------------------------------------ caught mid-fall
def regrab_frames():
    fs0 = dict(F.SEQ['fall_start'][0])          # body at 52 deg, legs still reaching: the swing back up
    return [('stand', fs0),
            ('dangle', dict(sway=-20, nf=(3.0, -3.0), ff=(2.0, -2.0), nh=(4.0, -3.0), fh=(3.0, -2.0), tail=-8, ear=14,
                            mouth='bark'))]


SEQ = {'pick_up': pick_up_frames(), 'dragged_loop': dragged_loop_frames(),
       'dragged_blink': dragged_loop_frames(blink=True), 'regrab': regrab_frames()}
LOOPING = {'dragged_loop', 'dragged_blink'}


def render_one(kind, f):
    return dangle_frame(**f) if kind == 'dangle' else F.frame(**f)


def anchor_of(kind, f):
    if kind == 'dangle':
        return rot(GRAB, GRAB, f.get('sway', 0.0))            # the pivot itself: always (47, 28)
    return _stand_anchor(f)


def render(name):
    return [render_one(k, f) for k, f in SEQ[name]]


def anchors(name):
    return [tuple(round(v, 1) for v in anchor_of(k, f)) for k, f in SEQ[name]]


def fall_anchors(name):
    """scruff of the fall clips' frames (for a mid-air grab before regrab starts)"""
    return [tuple(round(v, 1) for v in _stand_anchor(f)) if f else None for f in F.SEQ[name]]


if __name__ == '__main__':
    from PIL import Image, ImageDraw
    assert np.array_equal(dangle_frame(), P.dragged()), 'dangle_frame(0) must equal the dragged pose'
    S = 4
    for name in SEQ:
        fr, an = render(name), anchors(name)
        out = Image.new('RGBA', (len(fr) * 96 * S, 96 * S + 18), (162, 204, 130, 255)); d = ImageDraw.Draw(out)
        for i, (f, a) in enumerate(zip(fr, an)):
            x = i * 96 * S
            out.alpha_composite(Image.fromarray(f, 'RGBA').resize((96 * S, 96 * S), Image.NEAREST), (x, 0))
            d.rectangle([x, 0, x + 96 * S - 1, 96 * S - 1], outline=(140, 180, 110))
            ax, ay = x + (a[0] + 0.5) * S, (a[1] + 0.5) * S
            d.ellipse([ax - 4, ay - 4, ax + 4, ay + 4], outline=(230, 30, 40), width=2)
            ys, xs = np.nonzero(f[..., 3])
            d.text((x + 6, 96 * S + 3), f'{i} anchor={a} x{xs.min()}-{xs.max()} y{ys.min()}-{ys.max()}', fill=(0, 0, 0))
        out.save(f'{HERE}/cs_{name}.png')
        print(name, len(fr), an)
