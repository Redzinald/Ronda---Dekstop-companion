"""Ronda walk (trot) loop + idle->walk and walk->idle transitions. 8 fps, 96x96, facing left.

Legs are driven per frame: each paw has a heel x (sprite px), a lift (px off the floor) and the body
bobs. Planted paws slide back 4 px a frame, so the app moves Ronda 4 px a frame to keep them still."""
import sys, math
sys.path.insert(0, '/home/claude/v3'); sys.path.insert(0, '/home/claude/v2')
import numpy as np
from dog import Layer, compose, capsule, rot, darken
import poses3 as P
import anim as A

# leg anchors (body-attached) and neutral heel x positions
NF_ELBOW, FF_ELBOW = (38.0, 68.0), (35.0, 67.0)
NH_STIFLE, FH_STIFLE = (64.5, 70.3), (60.0, 69.0)
NH_BACK, FH_BACK = (76.0, 61.0), (71.0, 61.0)
NEUTRAL = {'nf': 41.5, 'ff': 38.0, 'nh': 75.0, 'fh': 70.0}
GROUND = {'nf': 92, 'ff': 91, 'nh': 92, 'fh': 91}


def front_leg_w(L, elbow, heel, lift, dark=False, paw='big'):
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    pimg, ppiv = (P.FPAW_BIG, P.FPAW_BIG_PIV) if paw == 'big' else (P.FPAW_SM, P.FPAW_SM_PIV)
    lf = min(1.0, lift / 3.0)
    hx, hy = heel[0], heel[1] - lift
    ang = -18 * lf                                     # toes droop as the foot swings
    pastern = rot((hx - 2.6, hy - 5.2), (hx, hy), ang)
    wr = (elbow[0] + (pastern[0] - elbow[0]) * 0.62 + 1.8 * lf, elbow[1] + (pastern[1] - elbow[1]) * 0.62 - 0.8 * lf)
    L.shape(capsule(elbow, 3.3, wr, 2.7), tan, 1)
    L.shape(capsule((wr[0] + 0.5, wr[1]), 2.9, pastern, 2.2), tan, 2)
    L.shape(capsule((elbow[0] + 0.5, elbow[1] - 6), 4.5, elbow, 3.3), coat, 3)
    L.paste(pimg, ppiv, (hx, hy), ang, shade=0.72 if dark else 1.0)


def hind_leg_w(L, stifle, back, heel, lift, neutral, dark=False):
    lf = min(1.0, lift / 3.0)
    ang = -2.4 * (heel[0] - neutral) + 10 * lf          # paw ahead of the hock when reaching, behind when pushing
    P.hind_leg(L, stifle, None, (heel[0], heel[1] - lift), back, dark=dark, ang=ang)


def tail_layer(state, bob):
    """state: ('hang', ang) uses the flipped hanging tail, ('up', ang) the raised one"""
    kind, ang = state
    if kind == 'hang':
        return P.tail_layer((75, 54 - bob), ang)
    return P.tail_layer((71, 52 - bob), ang, hang=False)


def frame(legs, bob=0, head_dy=0, head_dx=0, tail=('up', 58), mouth='tongue', eyes='open'):
    """legs: {'nf': (heel_x, lift), 'ff': ..., 'nh': ..., 'fh': ...}"""
    up = lambda p: (p[0], p[1] - bob)
    far = Layer(sep=True, side=True)
    front_leg_w(far, up(FF_ELBOW), (legs['ff'][0], GROUND['ff']), legs['ff'][1], dark=True, paw='small')
    hind_leg_w(far, up(FH_STIFLE), up(FH_BACK), (legs['fh'][0], GROUND['fh']), legs['fh'][1], NEUTRAL['fh'], dark=True)
    tl = tail_layer(tail, bob)
    body = Layer(sep=True)
    P.stand_body(body, dy=-bob)
    nhl = Layer(sep=True, side=True)
    hind_leg_w(nhl, up(NH_STIFLE), up(NH_BACK), (legs['nh'][0], GROUND['nh']), legs['nh'][1], NEUTRAL['nh'])
    nhl.merge_poly([(62, 58 - bob), (79, 55 - bob), (79, 64 - bob), (70, 66.5 - bob), (63, 66.5 - bob)])
    nfl = Layer(sep=True, side=True)
    front_leg_w(nfl, up(NF_ELBOW), (legs['nf'][0], GROUND['nf']), legs['nf'][1], paw='big')
    nfl.merge_poly([(28, 56 - bob), (46, 56 - bob), (46, 70.2 - bob), (28, 70.2 - bob)])
    hd = A.head_layer(A.head_img(eyes, mouth), (A.HEAD_AT[0] + head_dx, A.HEAD_AT[1] - bob + head_dy))
    return compose([tl, far, body, nhl, nfl, hd])


# ------------------------------------------------------------------ trot loop
AF, AH = 8.0, 8.0           # paw swing amplitude (front, hind), px either side of neutral
LF, LH = 3.5, 3.0           # lift at mid-swing
PHASE = {'nf': 0.0, 'fh': 0.0, 'ff': math.pi, 'nh': math.pi}   # diagonal pairs move together


def loop_legs(theta):
    """stance: paw slides back at a constant 4 px/frame (matches the app's move, so feet never skate);
    swing: paw eases forward through the air"""
    legs = {}
    for k, ph in PHASE.items():
        a = AF if k in ('nf', 'ff') else AH
        l = LF if k in ('nf', 'ff') else LH
        u = ((theta + ph) / (2 * math.pi)) % 1.0
        if u < 0.5:                                        # on the ground
            fwd, lift = a * (1 - 4 * u), 0.0
        else:                                              # in the air
            s = (u - 0.5) * 2
            e = s * s * (3 - 2 * s)
            fwd, lift = -a + 2 * a * e, l * math.sin(math.pi * s)
        legs[k] = (NEUTRAL[k] - fwd, lift)
    return legs


N = 8
BOB = [0, 0, 1, 0, 0, 0, 1, 0]
HEAD = [0, 0, 0, 1, 0, 0, 0, 1]                           # head follows the body one frame later
TAILW = [58, 61, 63, 61, 58, 55, 53, 55]                   # tail swings with the trot


def loop_frames():
    return [dict(legs=loop_legs(2 * math.pi * k / N), bob=BOB[k], head_dy=-HEAD[k], tail=('up', TAILW[k]))
            for k in range(N)]


def _rest():
    return {k: (NEUTRAL[k] if k != 'ff' else 34.5, 0.0) for k in NEUTRAL}


def start_frames():
    """idle rest -> trot contact A (loop frame 0). Tail rises, mouth opens, near-front leads."""
    L0 = loop_legs(0.0)
    def mix(t, lifts):
        r = _rest()
        return {k: (r[k][0] + (L0[k][0] - r[k][0]) * t, lifts.get(k, 0.0)) for k in r}
    return [
        dict(legs=mix(0.15, {'nf': 2.0}), head_dx=-1, tail=('hang', -48), mouth='closed'),
        dict(legs=mix(0.5, {'nf': 3.0, 'fh': 2.0}), head_dx=-1, bob=1, tail=('up', 98), mouth='tongue'),
        dict(legs=mix(0.85, {'nf': 1.5, 'fh': 1.0}), tail=('up', 72), mouth='tongue'),
    ]


def stop_frames():
    """after loop frame 7 -> idle rest. Back pair steps up under the body, tail lowers, mouth closes."""
    L0 = loop_legs(0.0)
    r = _rest()
    def mix(t, lifts):
        return {k: (L0[k][0] + (r[k][0] - L0[k][0]) * t, lifts.get(k, 0.0)) for k in r}
    return [
        dict(legs=mix(0.3, {'ff': 2.5, 'nh': 2.0}), tail=('up', 70), mouth='tongue'),
        dict(legs=mix(0.65, {'ff': 2.0, 'nh': 1.5}), bob=1, tail=('up', 96), mouth='tongue'),
        dict(legs=mix(0.9, {}), tail=('hang', -50), mouth='closed'),
        dict(legs=mix(1.0, {}), tail=('hang', -32), mouth='closed', head_dy=1),
    ]


SEQ = {'walk_loop': loop_frames(), 'start_walk': start_frames(), 'stop_walk': stop_frames()}
MOVE = {'walk_loop': [4] * N, 'start_walk': [1, 2, 3], 'stop_walk': [3, 2, 1, 0]}   # px per frame for the app


def render(name):
    return [frame(**f) for f in SEQ[name]]


if __name__ == '__main__':
    from PIL import Image, ImageDraw
    S = 4
    for name in SEQ:
        fr = render(name)
        out = Image.new('RGBA', (len(fr) * 72 * S, 72 * S), (162, 204, 130, 255))
        d = ImageDraw.Draw(out)
        for i, f in enumerate(fr):
            out.alpha_composite(Image.fromarray(f, 'RGBA').crop((10, 22, 82, 94)).resize((72 * S, 72 * S), Image.NEAREST), (i * 72 * S, 0))
            d.text((i * 72 * S + 4, 4), str(i), fill=(0, 0, 0))
        out.save(f'/home/claude/v3/cs_{name}.png')
        print(name, len(fr))
