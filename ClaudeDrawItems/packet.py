"""Ronda's happy pack: occasional happy events. 96x96 frames, facing left, paws on row 92, 16 fps.

happy_turn       turns round to face the other way (ends on the idle frame mirrored across the 96 px frame)
happy_bark       playful barking: bounces up on each happy bark, front end dips between, tail wagging wide
happy_spin       spins round twice, nothing else
happy_spin_bark  spins round twice, barking as he goes
happy_spin_hop   spins twice, then two hops with a happy bark on each (the first happy animation)
happy_bow        play bow, pounce feint, tippy taps (quiet)
happy_feet       excited fast feet: all four paws going up and down on the spot
"""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import happy as HP
import turn3d as T
import fall as F
import anim as A
from base import stand_frame

WAG = HP.WAG


# ------------------------------------------------------------------ happy_turn
def turn_frames():
    out = []
    yaws, curls = [30, 60, 90, 120, 150], [10, 22, 26, 20, 8]
    for i, (y, c) in enumerate(zip(yaws, curls)):
        lift = {'nf': -3, 'fh': -3} if i % 2 == 0 else {'nh': -3, 'ff': -3}
        out.append(('turn', dict(yaw=y, curl=c, head_lead=8, tail=(0.9, math.sin(i * 2.2) * 0.8), lift=lift,
                                 mouth='tongue', shift=-6.0 * y / 180.0)))
    return out


TURN = ([HP.START[0], HP.START[2]] + turn_frames() +
        [('mstand', dict(head_dy=-1, tilt=3, tail=('up', 52), mouth='tongue')),
         ('mstand', dict(head_dy=-1, tilt=2, tail=('up', 40), mouth='tongue', breath=1)),
         ('mstand', dict(head_dy=-1, tilt=1, tail=('up', 60), mouth='tongue', breath=1)),
         ('mstand', dict(tilt=1, tail=('hang', -44), mouth='tongue')),
         ('mstand', dict(tail=('hang', -36), eyes='half')),
         ('mstand', dict(tail=('hang', -30))),
         ('midle', None)])


# ------------------------------------------------------------------ happy_bark
def bark_cycle(k):
    w = lambda i: WAG[(i + k) % 4]
    paws_up = dict(nf=((40.5, 87), -16, 1.6), ff=((33.5, 86), -14, 1.3))
    rest = dict(nh=((75, 92), 0), fh=((70, 91), 0))
    return [
        ('hop', dict(pitch=8, dy=-3, **paws_up, **rest, head=dict(mouth='yawn', tilt=13, dy=-1), tail=('up', w(0)))),     # yip 1
        ('hop', dict(pitch=5, dy=-2, nf=((41, 89.5), -8, 1.0), ff=((34, 88.5), -6, 0.8), **rest,
                     head=dict(mouth='chew', tilt=8), tail=('up', w(1)))),
        ('hop', dict(pitch=-3, dy=1, nf=((40.5, 92), 0, 1.2), ff=((34, 91), 0, 1.0), nh=((75, 92), 3), fh=((70, 91), 3),
                     head=dict(mouth='bark', tilt=10), tail=('up', w(2)))),                                              # yip 2
        ('hop', dict(pitch=-8, dy=3, nf=((40, 92), 0, 2.0), ff=((33.5, 91), 0, 1.7), nh=((75, 92), 6), fh=((70, 91), 6),
                     head=dict(mouth='tongue', tilt=3, dy=1), tail=('up', w(3)))),
        ('hop', dict(pitch=-5, dy=2, nf=((40, 92), 0, 1.6), ff=((33.5, 91), 0, 1.3), nh=((75, 92), 5), fh=((70, 91), 5),
                     head=dict(mouth='tongue', tilt=6, dy=1, eyes='half' if k == 1 else 'open'), tail=('up', w(4)))),
        ('hop', dict(pitch=-3, dy=1, nf=((40.5, 92), 0, 1.0), ff=((34, 91), 0, 0.8), nh=((75, 92), 3), fh=((70, 91), 3),
                     head=dict(mouth='tongue', tilt=8), tail=('up', w(5)))),
        ('hop', dict(pitch=-1, dy=0, nf=((41.5, 92), 0, 0.4), ff=((34.5, 91), 0, 0.3), **rest,
                     head=dict(mouth='tongue', tilt=7), tail=('up', w(6)))),
        ('hop', dict(pitch=-2, dy=1, nf=((41, 92), 0, 0.9), ff=((34.5, 91), 0, 0.7), nh=((75, 92), 2), fh=((70, 91), 2),
                     head=dict(mouth='tongue', tilt=4), tail=('up', w(7)))),                                             # gathers for the next
    ]


BARK = HP.START[:2] + bark_cycle(0) + bark_cycle(1) + bark_cycle(2) + HP.SETTLE_B
BARK_SOUNDS = [{'frame': 2 + 8 * k, 'sound': 'happy_bark'} for k in range(3)]


# ------------------------------------------------------------------ spins
SPIN = HP.START + HP.spin(2) + HP.SETTLE
SPIN_BARK_AT = (0, 10)                        # spin-frame index of each happy bark's first yip (his face is toward you)


def spin_bark():
    sp = HP.spin(2)
    for i in SPIN_BARK_AT:
        for d, m in ((0, 'yawn'), (1, 'chew'), (2, 'bark'), (3, 'bark')):
            if i + d < len(sp):
                sp[i + d][1]['mouth'] = m
    st = [(k, dict(f) if f else f) for k, f in HP.SETTLE]          # and one more as he comes out of it
    for j, (m, t) in enumerate((('yawn', 13), ('chew', 8), ('bark', 10), ('bark', 8))):
        st[j][1].update(mouth=m, tilt=t)
    return HP.START + sp + st


SPIN_BARK = spin_bark()
SPIN_BARK_SOUNDS = ([{'frame': len(HP.START) + i, 'sound': 'happy_bark'} for i in SPIN_BARK_AT] +
                    [{'frame': len(HP.START) + len(HP.spin(2)), 'sound': 'happy_bark'}])


# ------------------------------------------------------------------ happy_feet
def feet_frames(n=24):
    """front paws take turns every 2 frames, the hind paws between them: a quick on-the-spot patter"""
    out = []
    for i in range(n):
        ph = i % 4
        nf, ff = ((42, 92), 0, 0), ((34.5, 91), 0, 0)
        nh, fh = ((75, 92), 0), ((70, 91), 0)
        if ph == 0:
            nf = ((40, 84.5), -26, 3.2); fh = ((70.5, 87.5), -14)
        elif ph == 1:
            nf = ((41, 89), -10, 1.6); fh = ((70.3, 90), -5)
        elif ph == 2:
            ff = ((32.5, 83.5), -26, 2.8); nh = ((75.5, 88.5), -14)
        else:
            ff = ((33.5, 88), -10, 1.4); nh = ((75.3, 91), -5)
        out.append(('hop', dict(pitch=[2, 1, -1, 0][ph], dy=[-2, -1, -2, -1][ph], nf=nf, ff=ff, nh=nh, fh=fh,
                                head=dict(mouth='tongue', tilt=[3, 5, 7, 5][ph] + (2 if (i // 8) % 2 else 0), dy=-1,
                                          eyes='half' if i in (10, 11, 20) else 'open'),
                                tail=('up', WAG[i % 4]))))
    return out


FEET = HP.START[:2] + feet_frames(28) + HP.SETTLE_B
FEET_SOUNDS = [{'frame': 2 + i, 'sound': 'step'} for i in range(0, 28, 4)]


def render_one(kind, f):
    if kind == 'turn':
        f = dict(f); sh = f.pop('shift')
        img = T.spin_frame(**f)[0]
        k = int(round(sh))
        out = np.zeros_like(img)
        if k < 0:
            out[:, :k] = img[:, -k:]
        elif k > 0:
            out[:, k:] = img[:, :-k]
        else:
            out = img
        return out
    if kind == 'mstand':
        return stand_frame(**f)[:, ::-1].copy()
    if kind == 'midle':
        return A.idle_frame()[:, ::-1].copy()
    return HP.render_one(kind, f)


BARK_ONCE = BARK[:8] + BARK[24:]                # the first bark, then straight to the last one's settling (poses 7 and 23 match)
SEQ = {'happy_turn': TURN, 'happy_bark': BARK, 'happy_bark_once': BARK_ONCE, 'happy_spin': SPIN, 'happy_spin_bark': SPIN_BARK,
       'happy_feet': FEET}
SOUNDS = {'happy_bark': BARK_SOUNDS, 'happy_bark_once': [{'frame': 2, 'sound': 'happy_bark', 'loudness': 0.7}],
          'happy_spin_bark': SPIN_BARK_SOUNDS, 'happy_feet': FEET_SOUNDS}


def render(name):
    return [render_one(k, f) for k, f in SEQ[name]]


if __name__ == '__main__':
    import tempfile
    from sheet import sheet
    for n in sys.argv[1:] or SEQ:
        fr = render(n)
        sheet(fr, os.path.join(tempfile.gettempdir(), f'{n}.png'), S=2, cols=10)
        print(n, len(fr))
