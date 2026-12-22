"""Ronda chases a bouncing ball: run (start, loop, stop), catch it at three heights, hold it, drop it.
96x96 frames, facing left, paws on row 92, 16 fps (the hold loop 8 fps).

The ball is drawn by the app, not baked in: every catch/hold/drop frame lists the ball's centre in his frame
(`ballX`, `ballY`; null = the ball isn't in his mouth, the app keeps flying it). `catchFrame` is the first frame
with the ball in his mouth: the ball must be at that frame's (ballX, ballY) when the frame shows, or it's a miss
(play the same clip and keep flying the ball: his jaws snap shut on air).

Run: the gallop rig (run.py) with the body kept level and the paws skimming the floor in the flight phases, so
it reads as running, not bounding. Planted paws move back exactly the px the app moves him, so they never slide."""
import os, sys, copy, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import run as R
import anim as A
import feed                                    # registers the 'chew' mouth (jaw a little open: holds the ball)
import props
from dog import rot
from base import stand_frame

BALL = props.sprite(props.BALL)                # 9x9 red rubber ball
BALL_R = 4.5
MOUTH = (10.0, 41.5)                           # ball centre in the side-head image when he holds it
IDLE_FRONT, IDLE_HIND = (42, 34.5), (75, 70)   # near/far front and hind heels standing


# ------------------------------------------------------------------ helpers
def head_pose(spec):
    """(at, tilt) of the head for a run-rig spec, exactly as run.frame places it"""
    b = spec['body']
    body = R.Body(b.get('flex', 0), b.get('pitch', 0), b.get('dx', 0), b.get('dy', 0))
    hd = dict(R.HEAD); hd.update(spec.get('head', {}))
    if 'ay' in hd:
        for _ in range(3):
            at = body.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']), 'front')
            hd['dy'] += hd['ay'] - at[1]
    at = body.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']), 'front')
    tilt = hd['atilt'] if 'atilt' in hd else hd['tilt'] + body.rot_total('front')
    return at, tilt


def mouth_run(spec):
    at, tilt = head_pose(spec)
    return R.head_map(at, tilt)(MOUTH)


def mouth_stand(head_dx=0, head_dy=0, tilt=0.0, **_):
    return R.head_map((A.HEAD_AT[0] + head_dx, A.HEAD_AT[1] + head_dy), tilt)(MOUTH)


DY0 = sum(b[2] for b in R.BODY) / len(R.BODY)
AY0 = sum(R.HEAD_Y) / len(R.HEAD_Y)


def level(spec, k_dy=0.25, k_pitch=0.35, k_head=0.25):
    """the gallop's rise and fall cut to a quarter, its rocking to a third: at this size a full gallop bounce
    reads as hopping"""
    f = copy.deepcopy(spec)
    b = f['body']
    b['dy'] = DY0 + (b['dy'] - DY0) * k_dy
    b['pitch'] = b['pitch'] * k_pitch
    b['flex'] = b['flex'] * 0.7
    if 'ay' in f['head']:
        f['head']['ay'] = AY0 + (f['head']['ay'] - AY0) * k_head
    if 'atilt' in f['head']:
        f['head']['atilt'] = f['head']['atilt'] * 0.7
    return f


def lowest(img):
    return int(np.nonzero(img[..., 3].any(1))[0].max())


def skim(spec, floor=90):
    """in the flight frames keep the lowest paw skimming the floor (2 px up) instead of sailing over it"""
    f = copy.deepcopy(spec)
    for _ in range(4):
        low = lowest(R.frame(f))
        if low >= floor:
            break
        for leg in ('nf', 'ff', 'nh', 'fh'):
            v = f[leg]
            if isinstance(v, tuple) and v[0] == 'ik':
                f[leg] = (v[0], v[1], v[2] + (floor - low)) + tuple(v[3:])
    return f


def with_body(spec, **body):
    f = copy.deepcopy(spec)
    f['body'] = dict(f['body'], **body)
    return f


def with_head(spec, **head):
    f = copy.deepcopy(spec)
    f['head'] = dict(f['head'], **head)
    return f


def paste_ball(img, c):
    """the app draws the ball centred on (ballX, ballY); previews do the same here"""
    out = img.copy()
    x0, y0 = int(round(c[0] - BALL_R)), int(round(c[1] - BALL_R))
    for y in range(9):
        for x in range(9):
            if BALL[y, x, 3] and 0 <= y0 + y < 96 and 0 <= x0 + x < 96:
                out[y0 + y, x0 + x] = BALL[y, x]
    return out


# ------------------------------------------------------------------ run
# start_run: the gallop rig's two take-off frames; the moves are fixed so the hind paws that push stay planted
# (the old 0, 6 slid them 6 px back). stop_run: its three braking frames; moves 12, 8, 4 so the planted front
# paws stay put (the old 12, 10, 8, 4 slid them 2 and 4 px).
RUN_START = [copy.deepcopy(s) for s in R.START]
RUN_LOOP = [skim(level(s)) for s in R.F]
RUN_STOP = [skim(copy.deepcopy(R.STOP[0]))] + [copy.deepcopy(s) for s in R.STOP[1:]]
MOVE_START, MOVE_LOOP, MOVE_STOP = [6, 10], [R.RUN_SPEED] * 8, [12, 8, 4, 0]

# ------------------------------------------------------------------ holding the ball
HOLD_TAIL = [('hang', -36), ('hang', -41), ('hang', -46), ('hang', -41)]   # tail held out behind, a slow happy wag
HOLD_REST = dict(mouth='chew', tail=HOLD_TAIL[0])                 # every catch ends here, hold and drop start here


def hold_frames():
    out = []
    for i in range(12):
        f = dict(breath=A.BREATH[i], head_dy=-A.HEADUP[i], mouth='chew', tail=HOLD_TAIL[(i // 3) % 4],
                 eyes='half' if i in (6, 7) else 'open')
        out.append(('stand', f))
    out[0] = ('stand', dict(HOLD_REST))
    return out


# ------------------------------------------------------------------ catches (each starts after a run_loop cycle)
def run_spec(spec, ball=False):
    return ('run', dict(spec=spec, ball=ball))


def catch_mid():
    """ball at head height: as he brakes he stretches his neck out and snaps it out of the air"""
    s0, s1, s2 = RUN_STOP
    return [run_spec(with_body(with_head(s0, dx=-7, ay=41, atilt=2, mouth='bark', ear=-16), dx=-1)),
            run_spec(with_body(with_head(s1, dx=-8, ay=40, atilt=4, mouth='chew', ear=-14), dx=0), ball=True),        # catch
            run_spec(with_head(s2, dx=-4, ay=39, atilt=1, mouth='chew', ear=-8), ball=True),
            ('stand', dict(HOLD_REST))], MOVE_STOP


def catch_low():
    """ball below his head: he drops his head as he brakes and scoops it up, then lifts it"""
    s0, s1, s2 = RUN_STOP
    return [run_spec(with_body(with_head(s0, dx=-6, ay=50, atilt=-12, mouth='bark', ear=-14), dx=-1)),
            run_spec(with_body(with_head(s1, dx=-6, ay=60, atilt=-26, mouth='yawn', ear=-10), dx=0)),
            run_spec(with_body(with_head(s2, dx=-6, ay=64, atilt=-30, mouth='chew', ear=-6), dx=1), ball=True),      # catch
            run_spec(with_head(s2, dx=-4, ay=50, atilt=-12, mouth='chew', ear=-4), ball=True),
            ('stand', dict(HOLD_REST, head_dy=1, tilt=-2)),
            ('stand', dict(HOLD_REST))], [12, 8, 0, 4, 0, 0]


def render_one(kind, f, with_ball=True):
    if kind == 'idle':
        return A.idle_frame()
    if kind == 'run':
        img = R.frame(f['spec'])
        return paste_ball(img, mouth_run(f['spec'])) if f['ball'] and with_ball else img
    if kind == 'stand':
        return paste_ball(stand_frame(**f), mouth_stand(**f)) if with_ball else stand_frame(**f)
    raise ValueError(kind)


def ball_at(kind, f):
    if kind == 'idle':
        return None
    if kind == 'run':
        return mouth_run(f['spec']) if f['ball'] else None
    if kind == 'stand':
        return mouth_stand(**f)
    return None


def catch_high():
    """ball above his head: a running leap. The last stride gathers (hind paws land well under him), both hind
    legs drive, the front end rises, he stretches up and snaps the ball at the top of the jump, then comes down
    front paws first, hind paws after, and brakes to a stand."""
    F = RUN_LOOP
    up = lambda s, **h: with_head(s, **h)
    mv = [14, 14, 14, 14, 14, 10, 9, 8, 8, 8, 8, 8, 8, 7, 5, 3, 0, 0]
    seq = [run_spec(up(F[0], atilt=0)), run_spec(up(F[1], atilt=2)), run_spec(up(F[2], atilt=4)),
           run_spec(up(F[3], atilt=6)), run_spec(up(F[4], atilt=8))]
    # gather: near hind lands well under him (from F[5]), then the far hind beside it, body sinks, front lifts
    nh5 = F[5]['nh']['x']
    seq.append(run_spec(up(F[5], atilt=10, mouth='closed')))
    nh6 = nh5 + mv[5]
    seq.append(run_spec(dict(body=dict(flex=6, pitch=14, dx=-2, dy=2), head=dict(dx=-4, dy=4, ay=40, atilt=18, ear=-12, mouth='closed'),
                             tail=-40, nf=('ik', 2, 10, -1, 0, (0, -3)), ff=('ik', -4, 9, -1, -10, (-3, -3)),
                             nh={'x': nh6, 'y': 92, 'm': 18}, fh={'x': nh6 - 4, 'y': 91, 'm': 14})))
    # drive: hind legs straighten onto their toes, front end up, mouth opens, eyes on the ball
    nh7 = nh6 + mv[6]
    seq.append(run_spec(dict(body=dict(flex=-2, pitch=28, dx=-2, dy=-4), head=dict(dx=-4, dy=2, ay=26, atilt=30, ear=-16, mouth='bark'),
                             tail=-56, nf=('ik', -2, 6, -1, -10, (-2, -4)), ff=('ik', -6, 7, -1, -20, (-3, -4)),
                             nh={'x': nh7, 'y': 92, 'a': -25, 'toe': 1, 'm': 40}, fh={'x': nh7 - 4, 'y': 91, 'a': -22, 'toe': 1, 'm': 36})))
    # rising and reaching, the snap at the top, the turn over
    air = [(-4, 32, -10, 22, 34, 'yawn', ('ik', -4, 4, -1, -20, (-2, -5)), ('ik', 8, 26, 70, -20)),
           (-6, 31, -14, 18, 36, 'yawn', ('ik', -6, 5, -1, -25, (-2, -5)), ('ik', 10, 25, 60, -20)),
           (-6, 26, -16, 17, 30, 'chew', ('ik', -8, 7, 1, -25, (-3, -4)), ('ik', 8, 23, 40, -10)),    # catch
           (-4, 14, -13, 20, 16, 'chew', ('ik', -12, 12, 1, -25, (-5, -3)), ('ik', 4, 21, 20, 0)),
           (-2, 2, -7, 26, 4, 'chew', ('ik', -14, 15, 1, -15, (-6, -2)), ('ik', 0, 22, 10, 0))]
    for k, (flex, pitch, dy, ay, tilt, mouth, nf, nh) in enumerate(air):
        ff = (nf[0], nf[1] + 2, nf[2] + 1) + nf[3:]
        fh = (nh[0], nh[1] - 3, nh[2] + 1) + nh[3:]
        seq.append(run_spec(dict(body=dict(flex=flex, pitch=pitch, dx=-2, dy=dy),
                                 head=dict(dx=-4, dy=2, ay=ay, atilt=tilt, ear=-18, mouth=mouth),
                                 tail=-62 + k * 4, nf=nf, ff=ff, nh=nh, fh=fh), ball=mouth == 'chew'))
    # front paws land and stay; hind paws come down under him; he brakes and straightens up with the ball
    n = len(mv)
    plant = lambda x_end, k: x_end - sum(mv[k:n - 1])
    seq.append(run_spec(dict(body=dict(flex=-4, pitch=-12, dx=-2, dy=-2), head=dict(dx=-3, dy=2, ay=40, atilt=-2, ear=-12, mouth='chew'),
                             tail=-46, nf={'x': plant(42, 13), 'y': 92, 'e': (-2, 0)}, ff={'x': plant(34.5, 13) - 2, 'y': 89, 'a': -10, 'e': (-2, 0)},
                             nh=('ik', 2, 20, 30, 0), fh=('ik', 6, 19, 40, 0)), ball=True))
    seq.append(run_spec(dict(body=dict(flex=2, pitch=-6, dx=-1, dy=1), head=dict(dx=-2, dy=2, ay=42, atilt=-4, ear=-8, mouth='chew'),
                             tail=-42, nf={'x': plant(42, 14), 'y': 92, 'e': (-1, 0)}, ff={'x': plant(34.5, 14), 'y': 91, 'e': (-1, 0)},
                             nh={'x': plant(75, 14), 'y': 92, 'm': 10}, fh={'x': plant(70, 14), 'y': 91, 'm': 10}), ball=True))
    seq.append(run_spec(dict(body=dict(flex=2, pitch=-1, dx=-1, dy=2), head=dict(dx=-1, dy=2, ay=41, atilt=-3, ear=-6, mouth='chew'),
                             tail=-38, nf={'x': plant(42, 15), 'y': 92}, ff={'x': plant(34.5, 15), 'y': 91},
                             nh={'x': plant(75, 15), 'y': 92, 'm': 8}, fh={'x': plant(70, 15), 'y': 91, 'm': 8}), ball=True))
    seq.append(('stand', dict(HOLD_REST, head_dy=1, tilt=-1)))
    seq.append(('stand', dict(HOLD_REST)))
    assert len(seq) == len(mv), (len(seq), len(mv))
    return seq, mv


def ball_drop():
    """he lowers his head and lets go; the ball drops, bounces twice and rolls a little ahead of him, while he
    straightens up and his tail settles. The last frame is the idle rest frame with the ball on the floor."""
    heads = [dict(HOLD_REST),
             dict(HOLD_REST, head_dy=2, tilt=-6, tail=HOLD_TAIL[1]),
             dict(head_dy=4, tilt=-10, mouth='bark', tail=('hang', -44)),            # lets go
             dict(head_dy=4, tilt=-12, mouth='chew', tail=('hang', -40), eyes='half'),
             dict(head_dy=3, tilt=-10, mouth='closed', tail=('hang', -36)),
             dict(head_dy=3, tilt=-8, tail=('hang', -32)),
             dict(head_dy=2, tilt=-6, tail=('hang', -30)),
             dict(head_dy=2, tilt=-4, tail=('hang', -28)),
             dict(head_dy=1, tilt=-2, tail=('hang', -26)),
             dict(head_dy=1, tilt=-1, tail=('hang', -25)),
             dict(tilt=0, tail=('hang', -24)),
             None]                                                                  # idle
    # the ball: in his mouth for frames 0-1, then falling from where it left his mouth
    g, floor, e = 5.4, 88.5, 0.45                     # px/frame^2 at 16 fps (a 50 cm dog is about 70 px), floor, bounce
    x, y = mouth_stand(**heads[1]); y += 1.0
    vx, vy = -0.8, 0.0
    balls = [mouth_stand(**heads[0]), mouth_stand(**heads[1])]
    for _ in range(len(heads) - 2):
        vy += g; y += vy; x += vx
        if y > floor:
            y = floor - (y - floor) * e; vy = -vy * e; vx *= 0.8
            if abs(vy) < 2.5:
                y, vy = floor, 0.0
        balls.append((x, y))
    seq = [('stand', h) if h else ('idle', None) for h in heads]
    return seq, [0] * len(seq), balls


def run_clips():
    return {'start_run': ([('run', dict(spec=s, ball=False)) for s in RUN_START], MOVE_START),
            'run_loop': ([('run', dict(spec=s, ball=False)) for s in RUN_LOOP], MOVE_LOOP),
            'stop_run': ([('run', dict(spec=s, ball=False)) for s in RUN_STOP] + [('idle', None)], MOVE_STOP)}


# ------------------------------------------------------------------ all clips: frames, moves, ball per frame
def clips():
    out = {}
    for name, (seq, mv) in run_clips().items():
        out[name] = dict(seq=seq, move=mv, fps=16, loop=name == 'run_loop', ball=None)
    for name in ('catch_high', 'catch_mid', 'catch_low'):
        seq, mv = globals()[name]()
        balls = [ball_at(k, f) for k, f in seq]
        out[name] = dict(seq=seq, move=mv, fps=16, loop=False, ball=balls,
                         catch=next(i for i, b in enumerate(balls) if b is not None))
    hold = hold_frames()
    out['ball_hold_loop'] = dict(seq=hold, move=[0] * len(hold), fps=8, loop=True, ball=[ball_at(k, f) for k, f in hold])
    seq, mv, balls = ball_drop()
    out['ball_drop'] = dict(seq=seq, move=mv, fps=16, loop=False, ball=balls)
    return out


SOUNDS = {'catch_high': [{'frame': 7, 'sound': 'whoosh'}, {'frame': 10, 'sound': 'squeak'}, {'frame': 13, 'sound': 'step'}, {'frame': 14, 'sound': 'step'}],
          'catch_mid': [{'frame': 1, 'sound': 'squeak'}],
          'catch_low': [{'frame': 2, 'sound': 'squeak'}],
          'ball_drop': [{'frame': 4, 'sound': 'bounce'}]}
