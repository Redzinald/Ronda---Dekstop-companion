"""trick_flip: the wall backflip. Out of the gallop he leaps at the side of the screen (a side with no monitor beyond
it), runs up it with his front then hind paws, kicks off and turns a backflip, landing on his hind paws first.
16 fps, 96x96, facing left. He starts right after a whole run_loop and ends on the exact idle rest frame.

Everything is posed in the world: x = sprite px from the wall, h = px above the floor. A paw on the floor or the wall is
given in the world, so it never slides. Each frame is then drawn in its own 96x96 window; the app moves that window by
MOVE_X (away from the wall is minus) and MOVE_Y (up is plus)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from dog import Layer, compose, rot
import poses3 as P, anim as A, run as R
import feed                                               # registers the 'chew' mouth
import base, fall as F, dog

HC = (A.HEAD_AT[0] + A.HEAD_C[0] - A.NECK_SRC[0], A.HEAD_AT[1] + A.HEAD_C[1] - A.NECK_SRC[1])   # head centre, standing
LOCAL = (52.0, 57.0)
TEX_AT = [(0, 0)]                                         # his coat is pinned to his body, so the speckles don't swim
_px = dog.tex_px
dog.tex_px = lambda name, x, y, salt=0: _px(name, x - TEX_AT[0][0], y - TEX_AT[0][1], salt)


def draw(cx, h, pitch, flex=0, nf=None, ff=None, nh=None, fh=None, head=(0, 0), tilt=0, atilt=None, eyes='open', mouth='closed',
         ear=0, tail=-24, win=None):
    wx, wh = win                                          # window's left edge, height of its row 0 over the floor (row 93 = floor line)
    lx, ly = cx - wx, wh - h                              # body centre inside the window
    TEX_AT[0] = (round(lx - LOCAL[0]), round(ly - LOCAL[1]))
    body = R.Body(flex, pitch, lx - LOCAL[0], ly - LOCAL[1])
    def leg(s, front):
        if s[0] == 'w':                                   # planted: ('w', x, h, paw angle, extra)
            k = dict(s[4]); x, y, a = s[1] - wx, wh - s[2], s[3]
            peel = k.pop('peel', 0)                       # on the wall: the heel comes away, the toes stay
            if peel: x, y = rot((x, y), (x, y - 9), -peel); a -= peel
            return dict(k, x=x, y=y, a=a)
        if front:                                         # ('b', elbow offset, forearm, carpus, paw): angles in his own body
            return ('swing', s[1], s[2] - pitch + flex, s[3], s[4])
        return ('swing', s[1] - pitch - flex, s[2] - pitch - flex, s[3] - pitch - flex, s[4])
    t = atilt if atilt is not None else tilt + body.rot_total('front')
    c = body.T((HC[0] + head[0], HC[1] + head[1]), 'front')
    a = (c[0] - A.HEAD_C[0] + A.NECK_SRC[0], c[1] - A.HEAD_C[1] + A.NECK_SRC[1])
    far = Layer(sep=True, side=True)
    R.front_leg(far, body, R.FF_ELBOW, leg(ff, True), dark=True, paw='small')
    R.hind_leg(far, body, R.FH_HIP, R.FH_BUTT, leg(fh, False), dark=True)
    tl = R.tail_layer(body, tail)
    bl = R.body_layer(body, a, t)
    nhl = Layer(sep=True, side=True)
    R.hind_leg(nhl, body, R.NH_HIP, R.NH_BUTT, leg(nh, False))
    nhl.merge_poly([body.T(p, 'rear') for p in [(61, 54), (79, 52), (79.5, 62.5), (70, 64), (61, 63)]])
    nfl = Layer(sep=True, side=True)
    R.front_leg(nfl, body, R.NF_ELBOW, leg(nf, True), paw='big')
    nfl.merge_poly([body.T(p, 'front') for p in [(29, 55), (45, 55), (45, 66.5), (29, 66.5)]])
    for l in (nhl, nfl): l.fixed |= l.mask & l.merge      # no rim light where the leg runs into the body
    hl = A.head_layer(A.head_img(eyes, mouth, ear), a, t)
    out = compose([tl, far, bl, nhl, nfl, hl])
    TEX_AT[0] = (0, 0)
    return out, wx, wh


# ------------------------------------------------------------------ poses of the legs in his own body
E0 = (0, 0)
def FR(fa, ca=0, prel=-10, e=E0): return ('b', e, fa, ca, prel)
def HR(ta, ga, ma, prel=-10): return ('b', ta, ga, ma, prel)
REACH_N, REACH_F = FR(-55, -8, 10, (-4, -2)), FR(-66, -8, 10, (-4, -2))
TUCK_N, TUCK_F = FR(-62, 105, -25, (-3, -3)), FR(-74, 100, -25, (-3, -3))
HTUCK_N, HTUCK_F = HR(-72, 38, -42, -5), HR(-82, 28, -50, -5)

def W(x, h, a=0, **k): return ('w', x, h, a, k)
WN, WF = 1.0, 1.0                                         # paw soles sit on the wall's edge

# hind take-off spot on the floor
TO = 118
LAND = 50                                                 # the window's left edge at the end (from the wall)

POSES = [
    # 5: both hind paws land well under him, front end already lifting
    dict(cx=105, h=35, pitch=8, flex=7, nf=FR(-52, 95, -20, (-3, -3)), ff=FR(-66, 90, -20, (-3, -3)), nh=W(TO - 9, 1, 0, m=8), fh=W(TO - 15, 2, 0, m=8),
         head=(-3, 4), tilt=0, ear=-12, tail=-52, mouth='tongue'),
    # 6: the hind legs drive, eyes on the wall
    dict(cx=90, h=46, pitch=27, flex=-2, nf=FR(-60, 30, -15, (-4, -2)), ff=FR(-70, 30, -15, (-4, -2)), nh=W(TO - 9, 1, -24, toe=1, m=42), fh=W(TO - 15, 2, -22, toe=1, m=40),
         head=(-3, 2), tilt=-8, ear=-14, tail=-54),
    # 7-8: in the air, stretched at the wall
    dict(cx=75, h=56, pitch=31, flex=-5, nf=REACH_N, ff=REACH_F, nh=HR(34, 66, 62, -40), fh=HR(24, 62, 56, -40), head=(-5, 6), tilt=-12, ear=-16, tail=-60),
    dict(cx=58, h=64, pitch=40, flex=-3, nf=REACH_N, ff=REACH_F, nh=HR(-8, 80, 70, -30), fh=HR(-20, 74, 58, -30), head=(-4, 6), tilt=-10, ear=-16, tail=-62),
    # 9: front paws meet the wall
    dict(cx=43, h=71, pitch=53, nf=W(WN, 73, 90), ff=W(WF, 78, 90), nh=HR(-30, 48, 14, -20), fh=HR(-42, 42, 8, -20), head=(1, 0), tilt=-6, ear=-10, tail=-60),
    # 10: the front legs give, hind legs swing in under him
    dict(cx=36, h=75, pitch=68, flex=4, nf=W(WN, 73, 90), ff=W(WF, 78, 90), nh=HR(-66, 26, -30, 0), fh=HR(-76, 18, -36, 0), head=(3, 0), tilt=0, ear=-4, tail=-52),
    # 11: hind paws plant on the wall
    dict(cx=32, h=77, pitch=82, flex=5, nf=W(WN, 74, 90, peel=22), ff=FR(-62, 95, -20, (-2, -3)), nh=W(WN, 51, 90, m=100), fh=W(WF, 56, 90, m=100), head=(4, 0), tilt=6, ear=4, tail=-44),
    # 12: coiled against the wall
    dict(cx=28, h=79, pitch=94, flex=6, nf=FR(-76, 105, -20, (-2, -3)), ff=FR(-88, 100, -20, (-2, -3)), nh=W(WN, 51, 90, m=108), fh=W(WF, 56, 90, m=108), head=(5, 0), tilt=14, ear=8, tail=-40),
    # 13: kicks off, head thrown back
    dict(cx=44, h=88, pitch=112, flex=-5, nf=FR(-50, 70, -20, (-3, -3)), ff=FR(-62, 70, -20, (-3, -3)), nh=W(-2, 51, 90, peel=38, m=114), fh=W(-2, 56, 90, peel=34, m=112), head=(6, 0), tilt=24, ear=4, tail=-34),
]
# 14-21: the flip. centre on a thrown arc, turning fastest while tucked
AIR_P = [138, 169, 203, 238, 271, 302, 329, 352]
VX, VY, G2 = 7.1, 8.5, 1.5
AIR = [
    dict(nf=FR(-58, 85, -20, (-3, -3)), ff=FR(-70, 85, -20, (-3, -3)), nh=HR(-14, 44, 18, -40), fh=HR(-24, 38, 12, -40), flex=-4, head=(6, 0), tilt=26, ear=0, tail=-40),
    dict(nf=TUCK_N, ff=TUCK_F, nh=HR(-40, 45, -5, -20), fh=HR(-50, 38, -12, -20), flex=2, head=(5, 1), tilt=22, ear=-6, tail=-30),
    dict(nf=TUCK_N, ff=TUCK_F, nh=HTUCK_N, fh=HTUCK_F, flex=7, head=(4, 1), tilt=18, ear=-10, tail=-20),
    dict(nf=TUCK_N, ff=TUCK_F, nh=HTUCK_N, fh=HTUCK_F, flex=8, head=(3, 1), tilt=16, ear=-10, tail=-18),
    dict(nf=TUCK_N, ff=TUCK_F, nh=HTUCK_N, fh=HTUCK_F, flex=7, head=(2, 1), tilt=14, ear=-8, tail=-24),
    dict(nf=FR(-52, 75, -20, (-3, -2)), ff=FR(-64, 72, -20, (-3, -2)), nh=HR(-58, 38, -20, 0), fh=HR(-68, 30, -28, 0), flex=4, head=(1, 1), tilt=12, ear=2, tail=-40),
    dict(nf=FR(-40, 40, -15, (-3, -1)), ff=FR(-52, 38, -15, (-3, -1)), nh=HR(-42, 36, -4, 0), fh=HR(-52, 30, -10, 0), flex=1, head=(0, 0), tilt=12, ear=12, tail=-60),
    dict(nf=FR(-30, 12, -8, (-2, 0)), ff=FR(-40, 10, -8, (-2, 0)), nh=HR(-30, 34, 2, 4), fh=HR(-38, 30, -2, 4), flex=0, head=(0, 0), tilt=8, ear=18, tail=-86),
]
for i, d in enumerate(AIR):
    t = i + 1
    POSES.append(dict(d, cx=44 + VX * t, h=87 + VY * t - G2 * t * t, pitch=AIR_P[i]))

# where the 96x96 window goes on frames 5-21 (left edge from the wall, top over the floor): he and every hat fit in the room
# the app has around his frame, and it moves as evenly as that allows
WINDOWS = [(54, 92), (35, 94), (21, 102), (4, 112), (-9, 120), (-15, 124), (-15, 126), (-11, 131), (-5, 139),
           (1, 144), (11, 146), (18, 145), (24, 141), (29, 133), (34, 122), (42, 110), (53, 99)]


def frames():
    """list of (image, window x from the wall, window top over the floor)"""
    out = []
    # 0-4: the first five strides of the gallop
    for k in range(5):
        out.append((R.frame(R.F[k]), 56 + 14 * (5 - k), 93))
    out += [draw(**p, win=w) for p, w in zip(POSES, WINDOWS)]
    # 22-: landing, hind paws first
    N = lambda **k: (F.frame(**k), LAND, 93)
    out += [
        N(pitch=9, dx=-2, dy=1, nf=((33, 87), -18, 0), ff=((29, 85.5), -14, 0), nh=((75, 92), 6), fh=((70, 91), 6), head=dict(ear=14, tilt=-2, mouth='bark'), tail=('up', 40)),
        N(pitch=1, dx=0, dy=3, nf=((42, 92), 0, 1.2), ff=((34.5, 91), 0, 1.0), nh=((75, 92), 11), fh=((70, 91), 11), head=dict(ear=-4, tilt=-7, dy=1, eyes='half'), tail=('up', 62)),
        N(pitch=-1, dx=0, dy=5, nf=((42, 92), 0, 2.0), ff=((34.5, 91), 0, 1.7), nh=((75, 92), 14), fh=((70, 91), 14), head=dict(ear=-10, tilt=-9, dy=2, eyes='closed'), tail=('up', 84)),
        N(pitch=0, dx=0, dy=2, nf=((42, 92), 0, .8), ff=((34.5, 91), 0, .7), nh=((75, 92), 6), fh=((70, 91), 6), head=dict(ear=2, tilt=-3, mouth='tongue'), tail=('up', 70)),
    ]
    S = lambda **k: (base.stand_frame(**k), LAND, 93)
    for i, t in enumerate([50, 38, 28, 40, 52, 40, 28, 38]):    # proud of himself: head up, tail wagging
        out.append(S(head_dy=-1 - (1 <= i <= 6), tilt=4, mouth='tongue', eyes='half' if i in (3, 4) else 'open', ear=(4, 6, 6, 4, 4, 6, 6, 4)[i], tail=('up', t)))
    out += [S(head_dy=-1, tilt=2, tail=('up', 58)), S(tail=('hang', -40)), (A.idle_frame(), LAND, 93)]
    return out


def moves(fr):
    """px the app moves the window as each frame ends: toward the wall, up"""
    x = [f[1] for f in fr]; y = [f[2] for f in fr]
    return [x[i] - x[i + 1] for i in range(len(fr) - 1)] + [0], [y[i + 1] - y[i] for i in range(len(fr) - 1)] + [0]


def flip():
    return [f[0] for f in frames()]


FPS = 16
CLIPS = dict(trick_flip=flip)
SOUNDS = {'trick_flip': [{'frame': 1, 'sound': 'step'}, {'frame': 2, 'sound': 'step'}, {'frame': 6, 'sound': 'whoosh'}, {'frame': 9, 'sound': 'step'},
                         {'frame': 11, 'sound': 'step'}, {'frame': 13, 'sound': 'whoosh'}, {'frame': 22, 'sound': 'land'}]}
