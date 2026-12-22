"""jump_forward: a short standing jump forward, a little more than one body length (60 px), e.g. to hop across onto
the next monitor when he reaches the edge: from front paws at the edge, his hind paws land 10 px past it. 16 fps, 96x96, facing left, paws on row 92.

How a dog jumps forward from a stand: eyes on the spot, weight rocks back and the hind legs fold (the load), the hind
legs drive while the front end rises, then a stretched flight (front legs reaching forward, hind legs trailing, tail
out behind for balance), the front paws land first, the hind paws come down just behind them, the legs give and
he straightens up.

The app moves him only between flight frames (no paw on the ground), so planted paws never slide: the hind paws are
planted at their idle spots until he leaves the ground, the front paws land exactly on their idle spots and stay
there, and the last frame is the exact idle rest frame."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fall as F
import anim as A
import feed                                              # registers the 'chew' mouth
from base import stand_frame

D = 60
MOVE = [0, 0, 0, 0, 11, 15, 12, 11, 11, 0, 0, 0, 0, 0]     # px a frame, in the direction he faces (sum = D)
NF0, FF0, NH0, FH0 = (42, 92), (34.5, 91), (75, 92), (70, 91)


def at(x, y, dx):
    return (x + dx, y)


def frames():
    out = [
        # eyes on the spot ahead, ears up, tail lifts a little
        ('stand', dict(head_dy=-1, tilt=-3, tail=('hang', -32))),
        # load: weight rocks back and down onto the folding hind legs, front end dips a touch
        ('hop', dict(pitch=-1, dx=1, dy=2, nf=(NF0, 0, 0.8), ff=(FF0, 0, 0.6), nh=(NH0, 9), fh=(FH0, 9),
                     head=dict(tilt=-4, dy=1), tail=('hang', -36))),
        ('hop', dict(pitch=1, dx=2, dy=4, nf=(NF0, 0, 1.4), ff=(FF0, 0, 1.1), nh=(NH0, 15), fh=(FH0, 15),
                     head=dict(tilt=-3, dy=1), tail=('hang', -36))),
        # drive: hind legs straighten and push, front end rises, front paws leave the floor
        ('hop', dict(pitch=12, dx=-3, dy=-3, nf=((35, 86), -26, 0.6), ff=((31.5, 85), -22, 0.5), nh=((75.5, 90), -24),
                     fh=((70.5, 89.5), -22), head=dict(tilt=6, dy=-1), tail=('hang', -50))),
    ]
    # flight: (pitch, body dx, dy, near fore heel, far fore heel, fore paw angle, near hind heel, far hind heel, hind angle)
    flight = [
        (12, -4, -6, (28, 83), (25.5, 82), -30, (83, 88.5), (78, 88), -32, 'up', 76),    # just off the ground
        (6, -2, -11, (24, 82), (22, 81), -18, (84, 84), (79, 83.5), -36, 'up', 70),       # stretched out
        (-1, 2, -12, (27, 85), (25, 84.5), -8, (80, 82), (75, 81.5), -16, 'up', 70),      # top: front reaching down
        (-7, 2, -6, (28, 88.5), (25, 88), -3, (79, 83), (74, 82.5), -2, 'up', 74),         # about to touch down
    ]
    for p, dx, dy, nf, ff, fa, nh, fh, ha, tk, ta in flight:
        out.append(('hop', dict(pitch=p, dx=dx, dy=dy, nf=(at(*nf, dx), fa, 0), ff=(at(*ff, dx), fa + 2, 0),
                                nh=(at(*nh, dx), ha), fh=(at(*fh, dx), ha + 2), head=dict(tilt=2 - p * 0.4, mouth='closed'),
                                tail=(tk, ta))))
    out += [
        # front paws land where their idle spots will be once the app has carried him the last few px (MOVE[8]),
        # so they stay put on the floor from here on; hind legs still swinging down
        ('hop', dict(pitch=-7, dx=2, dy=-1, nf=((NF0[0] - MOVE[8], 92), 0, 0.2), ff=((FF0[0] - MOVE[8], 91), 0, 0.2), nh=((77, 87.5), 2), fh=((72, 87), 4),
                     head=dict(tilt=-2, dy=1), tail=('up', 80))),
        # hind paws land just behind, everything gives
        ('hop', dict(pitch=-2, dx=1, dy=2, nf=(NF0, 0, 1.2), ff=(FF0, 0, 1.0), nh=(NH0, 9), fh=(FH0, 9),
                     head=dict(tilt=-5, dy=2, eyes='half'), tail=('hang', -44))),
        ('hop', dict(pitch=0, dx=0.5, dy=3, nf=(NF0, 0, 1.5), ff=(FF0, 0, 1.2), nh=(NH0, 11), fh=(FH0, 11),
                     head=dict(tilt=-4, dy=2), tail=('hang', -40))),
        # straightens up
        ('hop', dict(pitch=0, dx=0, dy=1, nf=(NF0, 0, 0.5), ff=(FF0, 0, 0.4), nh=(NH0, 4), fh=(FH0, 4),
                     head=dict(tilt=-1), tail=('hang', -36))),
        ('stand', dict(tail=('hang', -28))),
        ('idle', None),
    ]
    return out


SEQ = {'jump_forward': frames()}
FPS = {'jump_forward': 16}
SOUNDS = {'jump_forward': [{'frame': 3, 'sound': 'whoosh'}, {'frame': 8, 'sound': 'step'}, {'frame': 9, 'sound': 'step'}]}


def render_one(kind, f):
    if kind == 'idle':
        return A.idle_frame()
    if kind == 'stand':
        return stand_frame(**f)
    return F.frame(**f)


def render(name='jump_forward'):
    return [render_one(k, f) for k, f in SEQ[name]]


if __name__ == '__main__':
    import tempfile
    import numpy as np
    from sheet import sheet
    fr = render()
    assert len(fr) == len(MOVE) and sum(MOVE) == D
    print('low', [int(np.nonzero(f[..., 3].any(1))[0].max()) for f in fr])
    print('x', [(int(np.nonzero(f[..., 3].any(0))[0].min()), int(np.nonzero(f[..., 3].any(0))[0].max())) for f in fr])
    sheet(fr, os.path.join(tempfile.gettempdir(), 'cs_jump_forward.png'), S=2, cols=7)
