"""Waiting for you to throw the ball: he's given it to you (ball_give) and you're holding it. 96x96, facing left,
paws on row 92, 16 fps, on the spot. The strips are Ronda only: the ball is wherever your cursor holds it.

wait_feet_start  2  from the idle rest frame: head up at the ball, tongue out
wait_feet_loop  16  excited feet like happy_feet but half the speed: each front paw lifts and comes down in turn with
                    the opposite hind paw (a step every 4 frames, 0.25 s), head up watching the ball, fast wag; loops
wait_feet_end    4  settles to the idle rest frame
wait_bow_start   4  from the feet loop (or idle): down into a play bow, chest low, rump up
wait_bow_loop   24  the bow held while he waits (1.5 s, loops): breathing, his weight rocking a little, head up
                    watching the ball, tail wagging, a blink
wait_bow_end     5  you throw (or he gives up): springs up out of the bow onto all fours, ending on the idle rest
                    frame, ready for start_run
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import happy as HP

WAG_FAST = [22, 40, 56, 40]                              # happy.WAG: one sweep every 4 frames
WAG_BOW = [20, 30, 42, 54, 58, 54, 42, 30]              # waiting: a sweep every 8 frames


def feet_loop():
    """8 phases a cycle, two cycles: near front + far hind, then far front + near hind (packet.feet_frames' poses
    with an in-between on the way up, and a beat with all four down)"""
    rest_f, rest_h = ((42, 92), 0, 0), ((75, 92), 0)
    phases = [
        dict(nf=((41, 88.5), -16, 2.2), fh=((70.4, 89.5), -8), pitch=1, dy=-1),     # near front lifting
        dict(nf=((40, 84.5), -26, 3.2), fh=((70.5, 87.5), -14), pitch=2, dy=-2),    # up
        dict(nf=((41, 89), -10, 1.6), fh=((70.3, 90), -5), pitch=1, dy=-1),         # coming down
        dict(pitch=0, dy=-1),                                                       # all four down
        dict(ff=((33.5, 87.5), -16, 1.8), nh=((75.4, 90), -8), pitch=0, dy=-1),    # far front lifting
        dict(ff=((32.5, 83.5), -26, 2.8), nh=((75.5, 88.5), -14), pitch=-1, dy=-2),  # up
        dict(ff=((33.5, 88), -10, 1.4), nh=((75.3, 91), -5), pitch=0, dy=-1),      # coming down
        dict(pitch=0, dy=-1),                                                       # all four down
    ]
    out = []
    for i in range(16):
        p = phases[i % 8]
        out.append(('hop', dict(pitch=p['pitch'], dy=p['dy'], nf=p.get('nf', rest_f), ff=p.get('ff', ((34.5, 91), 0, 0)),
                                nh=p.get('nh', rest_h), fh=p.get('fh', ((70, 91), 0)),
                                head=dict(mouth='tongue', tilt=[9, 10, 11, 10][i // 4], dy=-1,
                                          eyes='half' if i == 13 else 'open'),
                                tail=('up', WAG_FAST[i % 4]))))
    return out


def bow_loop():
    out = []
    for i in range(24):
        breath = i % 12 < 6                                  # chest lowers and lifts every 0.75 s
        rock = 0.5 if 6 <= i < 18 else 0.0                   # his weight shifts back a touch and forward again
        out.append(HP.bow(-25 if breath else -24, 27 + rock, 0.0, WAG_BOW[i % 8],
                          tilt=[11, 12, 13, 13, 12, 11][i % 6], eyes='half' if i in (15, 16) else 'open'))
    return out


FEET_START = HP.START[:2]
FEET_END = [('stand', dict(head_dy=-1, tilt=3, tail=('up', 46), mouth='tongue')),
            ('stand', dict(head_dy=-1, tilt=1, tail=('hang', -44), mouth='tongue', breath=1)),
            ('stand', dict(tilt=1, tail=('hang', -36), mouth='closed')),
            ('idle', None)]
BOW_END = HP.POP_UP + [('stand', dict(head_dy=-1, tilt=2, tail=('up', 30), mouth='tongue')), ('idle', None)]


def clips():
    return {
        'wait_feet_start': dict(seq=FEET_START, fps=16, loop=False),
        'wait_feet_loop': dict(seq=feet_loop(), fps=16, loop=True),
        'wait_feet_end': dict(seq=FEET_END, fps=16, loop=False),
        'wait_bow_start': dict(seq=HP.BOW_DOWN, fps=16, loop=False),
        'wait_bow_loop': dict(seq=bow_loop(), fps=16, loop=True),
        'wait_bow_end': dict(seq=BOW_END, fps=16, loop=False),
    }


def render_one(kind, f):
    return HP.render_one(kind, f)


SOUNDS = {'wait_feet_loop': [{'frame': f, 'sound': 'step', 'chance': 0.5} for f in (3, 7, 11, 15)]}
