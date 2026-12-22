"""Ronda brings the ball back and offers it to you (your cursor). 96x96, facing left (the app turns him to face the
cursor), paws on row 92. The ball is drawn by the app at each frame's ball point, as in ballchase.py.

carry_start / carry_loop / carry_stop  16 fps  a fast trot with the ball in his mouth, tail up: he brings it to you.
                                               3x his walk: 6 px a frame, a stride every 6 frames (0.375 s).
                                               Moves 1, 2, 2, 4 / 6 each / 4, 2, 2, 1, 0, 0.
offer_start, offer_loop, offer_end     16 fps  standing in front of you with the ball, his front paws going up and
                                               down in turn (excited "take it, throw it!"), each step nudging the
                                               ball toward you, tail wagging fast. offer_loop loops.
offer_up_start, offer_up_loop,         16 fps  the same with the cursor above him: head raised, ball held up to
offer_up_end                                   you, front end lifting a little with each paw.
offer_wait_loop, offer_up_wait_loop     8 fps  waiting calmly instead of stamping (24 frames, 3 s): breathing, a slow
                                               wag, a blink, an ear flick, nose lifted a little. Joins straight onto
                                               the stamping loops both ways; a give can start from any frame.
ball_give, ball_give_up                16 fps  you take the ball (from the level or the raised pose): his jaws open
                                               on frame 1 and the ball goes with your cursor; he pants, wags and
                                               settles to the idle rest frame.
Everything starts and ends on the hold rest frame (ballchase.HOLD_REST) except the gives, which end on idle."""
import os, sys, copy
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import ballchase as B
import walk as W
import fall as F
import anim as A
from base import stand_frame

HOLD = B.HOLD_REST
WAG = [('hang', -34), ('hang', -42), ('hang', -48), ('hang', -42)]          # fast happy wag, tail out behind


# ------------------------------------------------------------------ carrying it back: a fast trot, 3x the walk
# Diagonal pairs move together (near front with far hind), as in walk.py, but a stride takes 6 frames (0.375 s)
# instead of 16, reaches further and the paws lift higher. Stance paws slide back 6 px a frame = the app's move, so
# they stay put on the ground. The body is lowest mid-stance and 1 px up as the pairs change over.
TA, TN = 9.0, 6                       # swing amplitude either side of neutral, frames per stride
TLF, TLH = 5.0, 4.5                   # lift at mid-swing (front, hind)
T_BOB = [1, 0, 0, 1, 0, 0]
T_HEAD = [0, 1, 0, 0, 1, 0]           # the head follows the body a frame later
T_TAIL = [56, 60, 62, 58, 54, 52]
T_SPEED = 6                           # px a frame: 4 * TA / TN
assert T_SPEED == 4 * TA / TN


def trot_legs(theta):
    legs = {}
    for k, ph in W.PHASE.items():
        lift_max = TLF if k in ('nf', 'ff') else TLH
        u = ((theta + ph) / (2 * np.pi)) % 1.0
        if u < 0.5:
            fwd, lift = TA * (1 - 4 * u), 0.0
        else:
            s = (u - 0.5) * 2
            e = s * s * (3 - 2 * s)
            fwd, lift = -TA + 2 * TA * e, lift_max * np.sin(np.pi * s)
        legs[k] = (W.NEUTRAL[k] - fwd, float(lift))
    return legs


def trot_loop():
    return [('walk', dict(legs=trot_legs(2 * np.pi * k / TN), bob=T_BOB[k], head_dy=-T_HEAD[k],
                          tail=('up', T_TAIL[k]), mouth='chew')) for k in range(TN)]


def trot_start():
    """hold pose -> loop frame 0 in 4 frames (moves 1, 2, 2, 4). The far front paw takes a small step first, then
    the near front and far hind swing forward while the other pair pushes."""
    L0 = trot_legs(0.0)
    nf = [(41.5, 0), (38.5, 3.5), (35, 5), (33.5, 2.5)]       # -> 32.5
    fh = [(70, 0), (67, 3), (63.5, 4.5), (62, 2)]             # -> 61
    ff = [(37, 2), (39, 0), (41, 0), (43, 0)]                 # planted from frame 1: 39 + 2 + 2 + 4 = 47 = L0
    nh = [(75, 0), (76, 0), (78, 0), (80, 0)]                 # planted: 75 + 1 + 2 + 2 + 4 = 84 = L0
    assert abs(L0['ff'][0] - 47) < 1e-6 and abs(L0['nh'][0] - 84) < 1e-6
    assert abs(L0['nf'][0] - 32.5) < 1e-6 and abs(L0['fh'][0] - 61) < 1e-6
    tails = [('hang', -40), ('up', 92), ('up', 74), ('up', 60)]
    return [('walk', dict(legs=dict(nf=nf[i], ff=ff[i], nh=nh[i], fh=fh[i]), bob=[0, 0, 1, 0][i],
                          tail=tails[i], mouth='chew')) for i in range(4)]


def trot_stop():
    """after the loop (from loop frame 0's place) -> hold pose, moves 4, 2, 2, 1, 0, 0: the near front and far hind
    stay planted and the other pair steps up under him"""
    nf = [(32.5, 0), (36.5, 0), (38.5, 0), (40.5, 0), (41.5, 0)]
    fh = [(61, 0), (65, 0), (67, 0), (69, 0), (70, 0)]
    ff = [(47, 0), (43, 3.5), (38.5, 4.5), (35.5, 2), (34.5, 0)]
    nh = [(84, 0), (80.5, 3), (77.5, 4), (75.5, 1.5), (75, 0)]
    tails = [('up', 56), ('up', 66), ('up', 80), ('hang', -48), ('hang', -42)]
    seq = [('walk', dict(legs=dict(nf=nf[i], ff=ff[i], nh=nh[i], fh=fh[i]), bob=[1, 0, 0, 0, 0][i],
                         tail=tails[i], mouth='chew')) for i in range(5)]
    return seq + [('stand', dict(HOLD))]


T_MOVE = {'carry_start': [1, 2, 2, 4], 'carry_loop': [T_SPEED] * TN, 'carry_stop': [4, 2, 2, 1, 0, 0]}


# ------------------------------------------------------------------ waiting calmly with it (no stamping)
def wait_frames(up=False):
    """8 fps, 24 frames (3 s): stands holding the ball out to you, breathing, eyes on you, a slow hopeful wag, a
    blink, an ear flick and a little lift of the head as if to say "well?". Starts and ends on the pose the gives
    start from, so ball_give / ball_give_up can follow any frame's end."""
    base = dict(head_dx=0, head_dy=-6, tilt=20) if up else dict(head_dx=-1, head_dy=0, tilt=2)
    wag = [-32, -32, -38, -38, -44, -44, -38, -38]
    lift = [0] * 13 + [1, 2, 3, 3, 3, 2, 1] + [0] * 4          # tilt added: he lifts his nose a bit, then lowers it
    out = []
    for i in range(24):
        j = i % 12
        f = dict(breath=A.BREATH[j], head_dx=base['head_dx'], head_dy=base['head_dy'] - A.HEADUP[j],
                 tilt=base['tilt'] + lift[i], mouth='chew', tail=('hang', wag[i % 8]))
        if i in (8, 10): f['eyes'] = 'half'
        if i == 9: f['eyes'] = 'closed'
        if i in (17, 18, 19): f['ear'] = (14, 22, 8)[i - 17]
        out.append(('stand', f))
    return out


def walk_mouth(f):
    at = (A.HEAD_AT[0] + f.get('head_dx', 0), A.HEAD_AT[1] - f.get('bob', 0) + f.get('head_dy', 0))
    return B.R.head_map(at, 0.0)(B.MOUTH)


# ------------------------------------------------------------------ offering it
REST_LEGS = dict(nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((75, 92), 0), fh=((70, 91), 0))


def paws(phase, high=False):
    """front paws in turn, each lifted high and forward (forearm up, wrist folded), like pawing at you:
    0 near paw up high, 1 near paw still up, 2 near paw coming down, 3 both down, 4-7 the same with the far paw"""
    k = 1.15 if high else 1.0
    legs = dict(REST_LEGS)
    if phase == 0:
        legs['nf'] = ((38.5 - 1 * k, 92 - 10 * k), -38, 3.4)
    elif phase == 1:
        legs['nf'] = ((38.5 - 1.5 * k, 92 - 11 * k), -42, 3.6)
    elif phase == 2:
        legs['nf'] = ((40.5, 92 - 4 * k), -12, 1.6)
    elif phase == 4:
        legs['ff'] = ((31 - 1 * k, 91 - 9 * k), -36, 3.0)
    elif phase == 5:
        legs['ff'] = ((31 - 1.5 * k, 91 - 10 * k), -40, 3.2)
    elif phase == 6:
        legs['ff'] = ((33.2, 91 - 3.5 * k), -12, 1.4)
    return legs


def offer_frames(up=False):
    out = []
    for i in range(8):
        lift = i in (0, 1, 4, 5)                                     # a paw is up: the front end comes up with it
        nudge = [-2, -2, -1, 0, -2, -2, -1, 0][i]                    # and the ball is pushed at you
        if up:
            f = dict(pitch=5 if lift else 3, dy=-1 if lift else 0, **paws(i, high=True),
                     head=dict(mouth='chew', tilt=24 if lift else 21, dx=nudge * 0.5, dy=-7 if lift else -6,
                               eyes='half' if i == 6 else 'open'),
                     tail=WAG[i % 4])
        else:
            f = dict(pitch=2 if lift else 0, dy=-1 if lift else 0, **paws(i),
                     head=dict(mouth='chew', tilt=4 if lift else 1, dx=nudge, dy=0 if lift else 1,
                               eyes='half' if i == 6 else 'open'),
                     tail=WAG[i % 4])
        out.append(('hop', f))
    return out


def offer_start(up=False):
    if up:
        return [('stand', dict(HOLD, head_dy=-2, tilt=8, tail=WAG[1])),
                ('stand', dict(HOLD, head_dy=-4, tilt=15, tail=WAG[2])),
                ('hop', dict(pitch=3, dy=0, **REST_LEGS, head=dict(mouth='chew', tilt=20, dx=0, dy=-6), tail=WAG[3]))]
    return [('stand', dict(HOLD, head_dx=-1, tilt=2, tail=WAG[1])),
            ('hop', dict(pitch=0, dy=0, **REST_LEGS, head=dict(mouth='chew', tilt=2, dx=-1, dy=1), tail=WAG[2]))]


def offer_end(up=False):
    if up:
        return [('hop', dict(pitch=2, dy=0, **REST_LEGS, head=dict(mouth='chew', tilt=15, dx=0, dy=-4), tail=WAG[1])),
                ('stand', dict(HOLD, head_dy=-2, tilt=7, tail=WAG[2])),
                ('stand', dict(HOLD))]
    return [('stand', dict(HOLD, head_dx=-1, tilt=1, tail=WAG[1])),
            ('stand', dict(HOLD))]


def give(up=False):
    """you take it: the jaws open on frame 1 and the ball goes with your cursor; he pants and settles"""
    h0 = dict(HOLD, head_dy=-6, tilt=20) if up else dict(HOLD, head_dx=-1, tilt=2)
    frames = [('stand', h0),
              ('stand', dict(h0, mouth='bark', tail=WAG[1], ball=False)),                   # lets go
              ('stand', dict(head_dy=-3 if up else 0, tilt=10 if up else 0, mouth='tongue', tail=WAG[2], ball=False)),
              ('stand', dict(head_dy=-1 if up else 0, tilt=4 if up else 1, mouth='tongue', tail=WAG[3], ball=False)),
              ('stand', dict(tilt=1, mouth='tongue', tail=WAG[0], ball=False)),
              ('stand', dict(mouth='tongue', tail=('hang', -36), ball=False)),
              ('stand', dict(tail=('hang', -30), eyes='half', ball=False)),
              ('idle', None)]
    return frames


# ------------------------------------------------------------------ rendering and the ball point
def fall_mouth(f):
    hd = dict(eyes='open', mouth='closed', ear=0.0, tilt=0.0, dx=0.0, dy=0.0); hd.update(f.get('head') or {})
    pose = F.Pose(f.get('pitch', 0.0), f.get('dx', 0.0), f.get('dy', 0.0))
    at = pose.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']))
    return B.R.head_map(at, hd['tilt'])(B.MOUTH)


def ball_at(kind, f):
    if kind == 'walk':
        return walk_mouth(f)
    if kind == 'hop':
        return fall_mouth(f)
    if kind == 'stand':
        return None if f.get('ball') is False else B.mouth_stand(**f)
    return None


def render_one(kind, f, with_ball=True):
    if kind == 'idle':
        img = A.idle_frame()
    elif kind == 'walk':
        img = W.frame(**f)
    elif kind == 'hop':
        img = F.frame(**f)
    else:
        img = stand_frame(**{k: v for k, v in f.items() if k != 'ball'})
    b = ball_at(kind, f)
    return B.paste_ball(img, b) if (b is not None and with_ball) else img


def clips():
    out = {}
    for name, seq in (('carry_start', trot_start()), ('carry_loop', trot_loop()), ('carry_stop', trot_stop())):
        out[name] = dict(seq=seq, move=list(T_MOVE[name]), fps=16, loop=name == 'carry_loop')
    out['offer_wait_loop'] = dict(seq=wait_frames(), fps=8, loop=True)
    out['offer_up_wait_loop'] = dict(seq=wait_frames(True), fps=8, loop=True)
    out['offer_start'] = dict(seq=offer_start(), fps=16, loop=False)
    out['offer_loop'] = dict(seq=offer_frames(), fps=16, loop=True)
    out['offer_end'] = dict(seq=offer_end(), fps=16, loop=False)
    out['offer_up_start'] = dict(seq=offer_start(True), fps=16, loop=False)
    out['offer_up_loop'] = dict(seq=offer_frames(True), fps=16, loop=True)
    out['offer_up_end'] = dict(seq=offer_end(True), fps=16, loop=False)
    out['ball_give'] = dict(seq=give(), fps=16, loop=False)
    out['ball_give_up'] = dict(seq=give(True), fps=16, loop=False)
    for c in out.values():
        c.setdefault('move', [0] * len(c['seq']))
        c['ball'] = [ball_at(k, f) for k, f in c['seq']]
    return out


SOUNDS = {'offer_loop': [{'frame': 3, 'sound': 'step', 'chance': 0.5}, {'frame': 7, 'sound': 'step', 'chance': 0.5}],      # a paw comes down
          'offer_up_loop': [{'frame': 3, 'sound': 'step', 'chance': 0.5}, {'frame': 7, 'sound': 'step', 'chance': 0.5}],
          'ball_give': [{'frame': 1, 'sound': 'squeak'}],
          'ball_give_up': [{'frame': 1, 'sound': 'squeak'}],
          'carry_start': [{'frame': 3, 'sound': 'step'}],
          'carry_loop': [{'frame': 0, 'sound': 'step'}, {'frame': 3, 'sound': 'step'}],
          'carry_stop': [{'frame': 4, 'sound': 'step'}]}


if __name__ == '__main__':
    from sheet import sheet
    for name, c in clips().items():
        fr = [render_one(k, f) for k, f in c['seq']]
        lows = [int(np.nonzero(x[..., 3].any(1))[0].max()) for x in fr]
        tops = [int(np.nonzero(x[..., 3].any(1))[0].min()) for x in fr]
        xs = [(int(np.nonzero(x[..., 3].any(0))[0].min()), int(np.nonzero(x[..., 3].any(0))[0].max())) for x in fr]
        print(name, len(fr), 'low', max(lows), 'top', min(tops), 'x', min(a for a, b in xs), max(b for a, b in xs))
