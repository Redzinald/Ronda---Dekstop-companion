"""Resting and sleeping: lying down, resting, dozing off with his head sinking onto his paws, sleeping, a dream
twitch, waking up with a yawn, getting up and stretching. 96x96, facing left, paws on row 92. Lying is the fall rig
(fall.py) with the front-first lie-down from pet2.py, a neck that slopes down to the head when it rests on his paws,
and breathing (the back rises, the head follows a frame later).

lie_down    72  16 fps  from the idle rest frame: sniffs the spot, turns round twice, then lies down slowly in one even
                        fold, his back level all the way down (front paws reaching forward, hind legs folding under,
                        the tail settling on the floor), a deep breath as he settles; ends on rest_loop's first frame
rest_loop   24   8 fps  lying awake, head up: slow breathing, a blink, an ear flick (3 s, loops)
doze_off    16   8 fps  his eyes get heavy, his head sinks onto his paws, his eyes open once more (fighting it), then
                        close; ends on sleep_loop's first frame (2 s)
sleep_loop  24   8 fps  asleep, chin on his paws: deep slow breathing, a breath every 3 s, his ears soft (loops)
sleep_dream 24  16 fps  a dream, in place of one sleep_loop now and then: eyelids flicker, front paws paddle a little,
                        a silent woof (lips puff), ear twitches; starts and ends on sleep_loop's first frame
wake_up     30  16 fps  eyes open, head comes up, a big yawn, gets up front end first, a play-bow stretch, stands;
                        ends on the idle rest frame
get_up       6  16 fps  from rest_loop (awake): gets up front end first, ends on the idle rest frame
"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import anim as A
import fall as F
import feed                                              # registers the 'chew' mouth
import poses3 as PS
import happy as HP
import pet as PT
import pet2 as Q
from dog import Layer, compose, spline, rasterize, darken, W, H, rot as A_rot

LYING = dict(Q.DOWN[-1], pitch=1, nh=((64, 91), 76), fh=((60, 90), 76))   # dy 18: forearms forward, hind legs folded
FLAT = 0.72                                              # lying flat: back level with his neck, no hip hump


class Pose(F.Pose):
    """fall.Pose, then flattened toward the floor (row 92) by k: lying, his chest spreads and his withers drop
    (about 20 px above the ground instead of the standing body's 27)"""
    def __init__(self, pitch=0.0, dx=0.0, dy=0.0, k=1.0):
        super().__init__(pitch, dx, dy)
        self.k = k

    def T(self, p):
        x, y = super().T(p)
        return (x, 92 - (92 - y) * self.k)


def neck_weight(x, y):
    """how much a neck outline point follows the head down: the crest little (so the topline stays level from his
    ears back along his back), the throat more"""
    if x < 41 and y < 52:
        return 0.4 if y < 46 else 0.7
    return 0.0


CREST = ((36, 40), (39, 44), (42, 47.4), (50, 46.8))         # the outline's points along the top of his neck
CREST_AT = (0.0, 0.2, 0.45, 0.74)                         # where they sit on the lying neck: 0 skull, 1 withers
WITHERS = (60, 47.3)


def lying_amount(pose):
    """0 standing, 1 lying flat"""
    return min(1.0, max(0.0, (1 - pose.k) / (1 - FLAT)))


def head_at(pose, neck):
    return pose.T((A.HEAD_AT[0] + neck[0], A.HEAD_AT[1] + neck[1]))


def crest(pose, neck, breath, back=False):
    """the top of his neck when he lies: one slope from the back of his skull, easing out level into his back.
    Returns y(t) as points, t from 0 (skull) to 1 (withers). back: he's on his back, his head hanging past his
    shoulders, so the slope goes all the way to it"""
    hx, hy = head_at(pose, neck)
    wx, wy = pose.T((WITHERS[0], WITHERS[1] - breath))
    ax, ay = hx - 0.5, min(hy - 1.5, wy + 1.0)             # never lower than his back: chin down, it stays level
    if back:
        ay = hy - 3.5
    return lambda t, d=0.0: (ax + (wx - ax) * t, wy + (ay - wy) * (1 - t) ** 1.7 + d)


def on_crest(p, q, top, u):
    """outline point p (standing), now at q: moved onto the lying neck by u if it belongs to the top of his neck"""
    return lerp(q, top(CREST_AT[CREST.index(p)]), u) if u and p in CREST else q


def fill_nape(B, nape, top, u, at=(0, 0)):
    """the dark of his nape: lying, it runs back along the slope and fades into his coat, speckle by speckle"""
    if not u:
        B.shape(spline(nape), 'saddle_dk', 11, at)
        return
    flat = [top(0.0, 3.0), top(0.05, 0.6), top(0.3, 0.6), top(0.48, 1.4), top(0.34, 4.2), top(0.12, 7.0)]
    x0, x1 = top(0.0)[0], top(1.0)[0]
    fade = np.clip(((np.arange(W) - x0) / (x1 - x0) - 0.08) / 0.4, 0, 1)[None]
    patch = rasterize(spline([lerp(p, q, u) for p, q in zip(nape, flat)]))
    B.fill(patch & B.mask & (speckle() >= u * fade), 'saddle_dk', 11, at)


def merge_shoulder(nfl, pose):
    """flattened, his upper arm reaches higher than fall.NF_MERGE: no outline across his neck"""
    nfl.merge_poly([pose.T(p) for p in ((28, 44), (48, 44), (48, 72), (28, 58))])


def body_layer(pose, neck=(0.0, 0.0), breath=0.0, u=None, belly=False):
    """u: how much of the lying neck (None: by how flat he lies); belly: he's on his back, his tan underside shows"""
    B = Layer(sep=True)
    u = lying_amount(pose) if u is None else u
    top = crest(pose, neck, breath, belly)

    def move(p, full=False):
        x, y = p
        w = 1.0 if full else neck_weight(x, y)
        if belly and w and not full:
            w = 1.0 if y < 46 else 0.8                            # his throat follows his head all the way
        x, y = x + neck[0] * w, y + neck[1] * w
        if y <= 56 and x >= 40:
            y -= breath * min(1.0, (x - 40) / 8)                  # the back rises, the neck barely
        return pose.T((x, y))

    B.shape(spline([on_crest(p, move(p), top, u) for p in PS.STAND_SIL]), 'coat', 7)
    B.shape(spline([move(p) for p in F.SAD]), 'saddle', 8)
    B.shape(spline([pose.T(p) for p in F.BELLY]), 'coat_dk', 10)
    fill_nape(B, [move(p, full=True) for p in F.NAPE], top, u)
    B.shape(spline([pose.T(p) for p in F.CHEST]), 'chest', 9)
    if belly:
        B.shape(spline([pose.T(p) for p in Q.BELLY]), 'tan', 12)
    return B


def speckle(at=(0, 0)):
    """a fixed random number 0 to 1 for every pixel, pinned to `at`: which pixels change first as something fades"""
    y, x = np.mgrid[0:H, 0:W].astype(np.int64)
    n = ((x - at[0]) * 73856093 ^ (y - at[1]) * 19349663) & 0xffffffff
    n = (n ^ (n >> 13)) * 1274126177 & 0xffffffff
    return ((n ^ (n >> 16)) & 1023) / 1024


def soften_ruff(head, under, at, u):
    """lying, his head rests against his neck and shoulder: the black cut-out edge there goes, and the coat right
    behind his cheek is a little darker instead (a soft shadow). u: how much of the edge, 0 to 1"""
    if not u:
        return
    lum = head.rgba[..., 0] * .3 + head.rgba[..., 1] * .59 + head.rgba[..., 2] * .11
    below = np.zeros((H, W), bool)
    for L in under:
        below |= L.mask
    go = speckle((round(at[0]), round(at[1]))) < u
    go &= np.arange(W)[None] > at[0] - 9                   # the back of his head only, not his chin on his paws
    for _ in range(2):
        coat = below & ~head.mask
        near = np.zeros((H, W), bool)
        near[:, :-1] |= coat[:, 1:]; near[:-1, :-1] |= coat[1:, 1:]; near[1:, :-1] |= coat[:-1, 1:]
        air = ~(below | head.mask)
        rim = air.copy()
        rim[1:] |= air[:-1]; rim[:-1] |= air[1:]; rim[:, 1:] |= air[:, :-1]; rim[:, :-1] |= air[:, 1:]
        cut = head.mask & below & near & ~rim & (lum < 30) & go
        if not cut.any():
            break
        head.mask[cut] = False; head.fixed[cut] = False; head.rgba[cut] = 0
        left = cut.copy()
        for L in reversed(under):                         # shade whatever is on top there
            hit = left & L.mask
            if hit.any():
                L.rgba[hit] = darken(L.rgba[hit][None], 0.5)[0]
            left &= ~hit


def rig(pitch=0.0, dy=0.0, nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((75, 92), 0), fh=((70, 91), 0),
        head=None, tail=('hang', -24), breath=0.0, k=1.0, u=None, legs=True, belly=False):
    """u: how much of the lying neck (None: by k); legs=False: rolling over, they're out of sight; belly: on his back"""
    hd = dict(eyes='open', mouth='closed', ear=0.0, tilt=0.0, dx=0.0, dy=0.0)
    hd.update(head or {})
    pose = Pose(pitch, 0, dy, k)
    u = lying_amount(pose) if u is None else u
    far = Layer(sep=True, side=True)
    if legs:
        F.front_leg(far, pose, F.FF_ELBOW, ff[0], ff[1], ff[2], dark=True, paw='small')
        F.hind_leg(far, pose, F.FH_STIFLE, F.FH_BACK, fh[0], fh[1], dark=True)
    kind, tang = tail
    tl = PS.tail_layer(pose.T(F.TAIL_UP if kind == 'up' else F.TAIL_HANG), tang, hang=(kind == 'hang'))
    body = body_layer(pose, (hd['dx'], hd['dy']), breath, u, belly)
    nhl, nfl = Layer(sep=True, side=True), Layer(sep=True, side=True)
    if legs:
        F.hind_leg(nhl, pose, F.NH_STIFLE, F.NH_BACK, nh[0], nh[1])
        nhl.merge_poly([pose.T(p) for p in F.NH_MERGE])
        F.front_leg(nfl, pose, F.NF_ELBOW, nf[0], nf[1], nf[2], paw='big')
        nfl.merge_poly([pose.T(p) for p in F.NF_MERGE])
        if u:
            merge_shoulder(nfl, pose)
    at = head_at(pose, (hd['dx'], hd['dy']))
    hl = A.head_layer(A.head_img(hd['eyes'], hd['mouth'], hd['ear']), at, hd['tilt'])
    soften_ruff(hl, [body, nfl], at, u)
    return compose([tl, far, body, nhl, nfl, hl])


def lie(hdy=13, hdx=0, tilt=-2, eyes='open', mouth='closed', ear=10, tail=20, breath=0, nf=None, ff=None, k=FLAT):
    d = LYING
    return rig(pitch=d['pitch'], dy=d['dy'], nf=nf or d['nf'], ff=ff or d['ff'], nh=d['nh'], fh=d['fh'],
               head=dict(eyes=eyes, mouth=mouth, ear=ear, tilt=tilt, dy=hdy, dx=hdx), tail=('hang', tail),
               breath=breath, k=k)


# ================================================================ the clips
TAIL = -55                                                # tail lying on the floor behind him, curving down from the rump
REST = dict(hdy=8, hdx=0, tilt=-2, ear=8)                 # lying awake, head up
SLEEP = dict(hdy=14, hdx=-1, tilt=-8, ear=-8)             # chin on his paws, ears soft


def stand(**kw):
    return PT.dog(**kw)


def rest_pose(breath=0.0, eyes='open', ear=None, hdy=None, mouth='closed', tilt=None):
    return lie(hdy=REST['hdy'] if hdy is None else hdy, hdx=REST['hdx'], tilt=REST['tilt'] if tilt is None else tilt,
               eyes=eyes, mouth=mouth, ear=REST['ear'] if ear is None else ear, tail=TAIL, breath=breath)


def sleep_pose(breath=0.0, eyes='closed', mouth='closed', ear=None, hdy=None, nf=None, ff=None):
    return lie(hdy=SLEEP['hdy'] if hdy is None else hdy, hdx=SLEEP['hdx'], tilt=SLEEP['tilt'], eyes=eyes, mouth=mouth,
               ear=SLEEP['ear'] if ear is None else ear, tail=TAIL, breath=breath, nf=nf, ff=ff)


# ---------------------------------------------------------------- going to bed
def circle(revs=2, step=18):
    """turning round on the spot before lying down, head low, sniffing the place, tail low (turn3d)"""
    n = int(360 * revs / step)
    out = []
    for i in range(1, n):
        ramp = min(1.0, i / 4.0, (n - i) / 4.0)
        lift = {'nf': -3, 'fh': -3} if (i // 2) % 2 else {'nh': -3, 'ff': -3}      # a step every 2 frames
        out.append(HP.render_one('spin', dict(yaw=i * step, curl=30 * ramp, head_lead=10 * ramp,
                                              tail=(0.3, 0.3 * math.sin(i * 0.8)), lift=lift, mouth='closed',
                                              eyes='half', ndy=6 * ramp)))
    return out


def stretch():
    """a slow play-bow stretch, eyes shut at the bottom of it"""
    spec = [(-6, 41, 1.0, 20, 0, 'open'), (-12, 37, 1.2, 16, -1, 'open'), (-17, 33, 0.8, 14, -2, 'half'),
            (-21, 30, 0.2, 12, -3, 'half'), (-24, 28, 0.0, 10, -4, 'closed'), (-25, 27, 0.0, 10, -4, 'closed'),
            (-25, 26.5, 0.0, 10, -4, 'closed'), (-25, 26.5, 0.0, 10, -3, 'closed'), (-24, 27, 0.0, 12, -2, 'half'),
            (-19, 31, 0.0, 14, 0, 'open'), (-12, 36, 0.4, 16, 1, 'open'), (-5, 40, 0.8, 18, 1, 'open')]
    out = []
    for pitch, x, bend, wag, tilt, eyes in spec:
        kind, f = HP.bow(pitch, x, bend, wag, tilt, eyes=eyes)
        f = dict(f); f['head'] = dict(f['head'], mouth='closed')
        out.append(HP.render_one(kind, f))
    return out


def lerp(a, b, s):
    if isinstance(a, tuple):
        return tuple(lerp(x, y, s) for x, y in zip(a, b))
    return a + (b - a) * s


DOWN_KEYS = [  # (pitch, dy, k, nf, ff, nh, fh, head dy, tilt, tail): stand -> the front goes down -> lying
    (0, 0, 1.0, ((42, 92), 0, 0), ((34.5, 91), 0, 0), ((75, 92), 0), ((70, 91), 0), 1, -4, -36),
    (-9, 4, 1.0, ((37, 91), -5, 2.5), ((32.5, 90), -4, 2.5), ((75, 92), 3), ((70, 91), 3), 3, -7, -40),
    (-13, 8, 1.0, ((33, 91), -8, 3), ((29.5, 90), -6, 3), ((75, 92), 6), ((70, 91), 6), 4, -8, -40),
    (-12, 12, 0.95, ((29, 91), -5, 1), ((26, 90), -5, 1), ((72, 92), 35), ((67, 91), 35), 5, -6, -30),
    (-6, 16, 0.84, ((24, 91), 0, 0), ((21, 90), 0, 0), ((67, 91), 65), ((63, 90), 65), 7, -4, 50),
    (1, 18, FLAT, LYING['nf'], LYING['ff'], LYING['nh'], LYING['fh'], REST['hdy'], REST['tilt'], TAIL),
]


def slow_lie_down(steps=3):
    """the front-first lie-down with in-betweens: `steps` frames between each pair of key poses"""
    out = []
    for a, b in zip(DOWN_KEYS[:-1], DOWN_KEYS[1:]):
        for j in range(steps):
            s = j / steps
            pitch, dy, k, nf, ff, nh, fh, hdy, tilt, tail = (lerp(x, y, s) for x, y in zip(a, b))
            out.append(rig(pitch=pitch, dy=dy, nf=nf, ff=ff, nh=nh, fh=fh, k=k, tail=('hang', tail),
                           head=dict(eyes='open', ear=8, tilt=tilt, dy=hdy)))
    out.append(rest_pose())
    return out


def _hock(heel, ang):
    hx, hy = A_rot((heel[0] - 2, heel[1] - 14), heel, ang)
    return (hx, hy + 1.5)


def _heel_for(hock, ang):
    """the paw position that puts the hock at `hock` with the paw-to-hock angle `ang` (inverse of _hock)"""
    vx, vy = A_rot((-2, -14), (0, 0), ang)
    return (hock[0] - vx, hock[1] - 1.5 - vy)


def _hind_ang(pose, stifle0, heel, length):
    """the paw-to-hock angle that keeps the hock `length` from the stifle, paw planted at `heel`"""
    st = pose.T(stifle0)
    best = 0.0
    for a10 in range(0, 801):
        a = a10 / 10
        hx, hy = _hock(heel, a)
        if math.hypot(hx - st[0], hy - st[1]) <= length:
            best = a
            break
    return best


FRONT_LEN = {'n': None, 'f': None}


def _front(pose, elbow0, heel, length):
    """carpus flex (front_leg's bend) for a planted paw: a two-bone knee for the elbow -> pastern distance"""
    e = pose.T(elbow0)
    px, py = heel[0] - 2.6, heel[1] - 5.2
    d = math.hypot(px - e[0], py - e[1])
    a, b = 0.62 * length, 0.38 * length
    if d >= length - 0.05:
        return 0.0
    x = (a * a - b * b + d * d) / (2 * d)
    upright = max(0.0, min(1.0, ((py - e[1]) / d - 0.55) / 0.4))   # the wrist flexes back only while the leg is
    return math.sqrt(max(0.0, a * a - x * x)) * upright             # under him, not once it reaches forward


def _front_target(pose, elbow0, floor_y, length):
    """where a straight front leg puts the paw for this body height (the forearm reaching forward as he sinks)"""
    e = pose.T(elbow0)
    py = floor_y - 5.2
    dy = py - e[1]
    dx = math.sqrt(max(0.0, length * length - dy * dy))
    return e[0] - dx + 2.6


def ease(s):
    return s * s * (3 - 2 * s)


def fold_down(n=24):
    """lying down the way a dog does it from standing: a slow even fold, his back level all the way down, the front
    paws reaching forward in two steps each as his chest sinks, the hind legs folding under (the hocks drop to the
    floor, the hind paws come forward under him). Ends one frame before rest_pose()."""
    st = Pose(0, 0, 0, 1.0)
    nf_len = math.hypot(41.5 - 2.6 - F.NF_ELBOW[0], 92 - 5.2 - F.NF_ELBOW[1])
    ff_len = math.hypot(34.5 - 2.6 - F.FF_ELBOW[0], 91 - 5.2 - F.FF_ELBOW[1])
    nh_len = math.hypot(*(a - b for a, b in zip(_hock((75, 92), 0), F.NH_STIFLE)))
    fh_len = math.hypot(*(a - b for a, b in zip(_hock((70, 91), 0), F.FH_STIFLE)))
    end = LYING
    nh_end, fh_end = _hock(*end['nh']), _hock(*end['fh'])
    # the front paws: two lifted steps each, the far paw two frames after the near one
    steps = {'n': [(4, 8, 34.0), (12, 17, None)], 'f': [(6, 10, 28.0), (14, 19, None)]}
    us = [ease(i / (n - 1)) for i in range(n)]
    poses = [Pose(1.0 * u - 2.0 * math.sin(math.pi * i / (n - 1)), 0, 18 * u, 1 - (1 - FLAT) * u)
             for i, u in enumerate(us)]
    paws = {}
    for side, elbow0, x0, x_end, fy0, fy_end, ln in (('n', F.NF_ELBOW, 42.0, end['nf'][0][0], 92, end['nf'][0][1], nf_len),
                                                     ('f', F.FF_ELBOW, 34.5, end['ff'][0][0], 91, end['ff'][0][1], ff_len)):
        xs, lifts = [x0] * n, [0.0] * n
        x = x0
        for a, b, to in steps[side]:
            target = x_end if to is None else min(x, to)
            for i in range(a, b + 1):
                t = (i - a) / (b - a)
                xs[i] = x + (target - x) * ease(t)
                lifts[i] = 2.0 * math.sin(math.pi * t)
            for i in range(b + 1, n):
                xs[i] = target
            x = target
        paws[side] = [(xs[i], (fy0 + (fy_end - fy0) * us[i]) - lifts[i]) for i in range(n)], ln
    frames = []
    for i, (u, pose) in enumerate(zip(us, poses)):
        legs = {}
        for side, elbow0 in (('n', F.NF_ELBOW), ('f', F.FF_ELBOW)):
            pl, ln = paws[side]
            heel = pl[i]
            legs[side + 'f'] = (heel, 0, min(4.0, _front(pose, elbow0, heel, ln)))
        for side, stifle0, heel0, ln, h_end, end_leg in (('n', F.NH_STIFLE, (75, 92), nh_len, nh_end, end['nh']),
                                                        ('f', F.FH_STIFLE, (70, 91), fh_len, fh_end, end['fh'])):
            SPLIT = 0.45
            if u <= SPLIT:
                legs[side + 'h'] = (heel0, _hind_ang(pose, stifle0, heel0, ln))
            else:
                p0 = Pose(1.0 * SPLIT, 0, 18 * SPLIT, 1 - (1 - FLAT) * SPLIT)
                a0 = _hind_ang(p0, stifle0, heel0, ln)
                hk0 = _hock(heel0, a0)
                w = ease((u - SPLIT) / (1 - SPLIT))
                ang = a0 + (end_leg[1] - a0) * w
                hk = (hk0[0] + (h_end[0] - hk0[0]) * w, hk0[1] + (h_end[1] - hk0[1]) * w)
                hx, hy = _heel_for(hk, ang)
                floor = heel0[1] + (end_leg[0][1] - heel0[1]) * w
                legs[side + 'h'] = ((hx, min(floor, hy)), ang)
        hdy = 1 + (REST['hdy'] - 1) * u
        tilt = -4 + (REST['tilt'] + 4) * u
        want = -32 + (TAIL + 32) * u                 # the tail settles back onto the floor as his rump comes down
        for tail in [want - 3 * j for j in range(0, 12)]:
            img = rig(pitch=pose.pitch, dy=pose.dy, k=pose.k, nf=legs['nf'], ff=legs['ff'], nh=legs['nh'],
                      fh=legs['fh'], tail=('hang', tail), head=dict(eyes='open', ear=8, tilt=tilt, dy=hdy))
            if not (img[93:, :, 3] > 0).any():
                break
        else:
            raise AssertionError(f'fold_down frame {i} goes below the floor')
        frames.append(img)
    return frames


def lie_down():
    """sniffs the spot, turns round twice, stands a moment, then lies down slowly in one even fold, his back level;
    ends on rest_loop's first frame"""
    sniff = [stand(head_dy=1, tilt=-4, eyes='half', tail=('hang', -30)), stand(head_dy=2, tilt=-8, eyes='half', tail=('hang', -30))]
    after = [stand(head_dy=1, tilt=-3, tail=('hang', -30)), stand(tail=('hang', -32)), stand(tail=('hang', -32))]
    fold = fold_down()
    settle = [rest_pose(breath=b) for b in (0.5, 1.0, 0.6, 0.2, 0.0)]  # a deep breath as he settles
    return sniff + circle() + after + fold[1:] + settle


# ---------------------------------------------------------------- lying, dozing, sleeping
BREATH_AWAKE = [0, 0.3, 0.7, 1.0, 1.0, 0.8, 0.5, 0.2, 0, 0, 0, 0]          # 1.5 s a breath


def rest_loop():
    """24 frames, 8 fps: lying awake, head up: breathing, a blink, an ear flick"""
    frames = []
    for f in range(24):
        b, lag = BREATH_AWAKE[f % 12], BREATH_AWAKE[(f - 1) % 12]
        eyes = 'half' if f in (9, 11) else 'closed' if f == 10 else 'open'
        ear = {17: 14, 18: 22, 19: 10}.get(f, REST['ear'])
        frames.append(rest_pose(breath=b, eyes=eyes, ear=ear, hdy=REST['hdy'] - round(lag * 0.6)))
    return frames


def doze_off():
    """16 frames, 8 fps: from rest_loop's first frame to sleep_loop's first frame: heavy eyes, the head sinks, his
    eyes open once more, then close, a deep sigh, chin on his paws"""
    spec = [  # head dy, tilt, eyes, ear
        (8, -2, 'open', 8), (8, -2, 'half', 8), (9, -3, 'half', 6), (10, -4, 'half', 4), (11, -5, 'closed', 2),
        (12, -6, 'closed', 0), (11, -5, 'half', 2), (10, -4, 'open', 4), (10, -4, 'half', 2), (11, -5, 'closed', 0),
        (12, -6, 'closed', -2), (13, -7, 'closed', -4), (13, -7, 'closed', -5), (14, -8, 'closed', -6),
        (14, -8, 'closed', -7), (14, -8, 'closed', -8)]
    breath = [0, 0, 0.3, 0.7, 1, 1, 0.8, 0.5, 0.2, 0, 0.4, 1.0, 1.4, 1.0, 0.5, 0]      # a deep sigh on 10-13
    return [lie(hdy=h, hdx=-1 if h >= 12 else 0, tilt=t, eyes=e, ear=ea, tail=TAIL, breath=breath[i])
            for i, (h, t, e, ea) in enumerate(spec)]


def sleep_breath(f):
    return 1.5 * (1 - math.cos(2 * math.pi * f / 24)) / 2            # one slow breath in 3 s


def sleep_loop():
    return [sleep_pose(breath=sleep_breath(f), hdy=SLEEP['hdy'] - (1 if sleep_breath(f - 1) > 1.2 else 0))
            for f in range(24)]


def sleep_dream():
    """24 frames, 16 fps, at sleep_loop's first frame's breath: eyelids flicker, the front paws paddle, a muffled
    woof (frame 10, the lips puff), an ear twitch"""
    nf0, ff0 = LYING['nf'], LYING['ff']
    frames = []
    for f in range(24):
        eyes = 'half' if f in (4, 12, 13) else 'closed'
        mouth = 'chew' if f in (10, 11) else 'closed'
        ear = {18: -2, 19: 2, 20: -4}.get(f, SLEEP['ear'])
        nf, ff = nf0, ff0
        if 6 <= f < 18:                                          # paddling: near and far paw in turn
            ph = (f - 6) % 4
            dx = [0, -1.5, 0, 1.0][ph]
            if (f - 6) // 4 % 2 == 0:
                nf = ((nf0[0][0] + dx, nf0[0][1] - (1 if ph == 1 else 0)), nf0[1] - 8 * (ph == 1), nf0[2])
            else:
                ff = ((ff0[0][0] + dx, ff0[0][1] - (1 if ph == 1 else 0)), ff0[1] - 8 * (ph == 1), ff0[2])
        frames.append(sleep_pose(eyes=eyes, mouth=mouth, ear=ear, hdy=SLEEP['hdy'] - (1 if f in (10, 11) else 0),
                                 nf=nf, ff=ff))
    return frames


# ---------------------------------------------------------------- Zzz (the _zzz versions)
ZC = {'O': (34, 44, 74, 255), '#': (236, 242, 252, 255)}
ZS = {4: ["####", "..#.", ".#..", "####"],
      5: ["#####", "...#.", "..#..", ".#...", "#####"],
      6: ["######", "....#.", "...#..", "..#...", ".#....", "######"]}
# a Zzz every 1.5 s: three Z's set off 0.3 s apart along the same path, up and back over him, growing as they
# rise (z, Z, Z in a diagonal line). None is up at the start (and so the end) of the 1.5 s, so the zzz loops join
# sleep_loop, doze_off and wake_up seamlessly.
Z_LIFE = [(0.05, 0.95), (0.35, 1.25), (0.65, 1.42)]       # born, gone (s into the 1.5 s cycle)
Z_FROM, Z_PATH = (30, 61), (12, -26)                      # from above his head, up and back over him


def draw_z(img, cx, cy, size):
    """a light Z with a dark shadow one pixel down and to the right, so it reads on any background"""
    rows = ZS[size]
    h, w = len(rows), len(rows[0])
    ox, oy = int(round(cx - w / 2)), int(round(cy - h / 2))
    pts = [(ox + x, oy + y) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch == '#']
    fill = set(pts)
    for x, y in pts:
        for sx, sy in ((x + 1, y + 1), (x + 1, y), (x, y + 1)):
            if (sx, sy) not in fill and 0 <= sy < 96 and 0 <= sx < 96:
                img[sy, sx] = ZC['O']
    for x, y in pts:
        if 0 <= y < 96 and 0 <= x < 96:
            img[y, x] = ZC['#']


def zzz(img, t):
    """the Z's at time t (s) into the 1.5 s cycle"""
    out = img.copy()
    t %= 1.5
    for t0, t1 in Z_LIFE:
        if t0 <= t < t1:
            u = (t - t0) / (t1 - t0)
            size = 4 if u < 0.3 else 5 if u < 0.65 else 6          # small z, growing into a big Z as it rises
            draw_z(out, Z_FROM[0] + Z_PATH[0] * u, Z_FROM[1] + Z_PATH[1] * u, size)
    return out


def with_zzz(frames, fps):
    return [zzz(im, f / fps) for f, im in enumerate(frames)]


# ---------------------------------------------------------------- waking, getting up
def get_up_frames(eyes='open', ear=6):
    """pet2's front-first getting up, the body filling out again as it leaves the floor"""
    ks = [0.88, 0.96, 1.0]
    out = []
    for d, k, tail in zip(Q.UP, ks, (-50, -42, -36)):      # the tail lifts off the floor as he gets up
        hdy, tilt = d['h']
        out.append(rig(pitch=d['pitch'], dy=d['dy'], nf=d['nf'], ff=d['ff'], nh=d['nh'], fh=d['fh'],
                       head=dict(eyes=eyes, ear=ear, tilt=tilt, dy=hdy), tail=('hang', tail), k=k))
    return out


def get_up():
    """6 frames, 16 fps: from rest_loop's first frame to the idle rest frame"""
    return get_up_frames() + [stand(head_dy=-1, tilt=1, tail=('hang', -36)), stand(tail=('hang', -30)), A.idle_frame()]


def wake_up():
    """from sleep_loop's first frame: eyes open, head up, a big yawn, gets up front end first, a play-bow stretch,
    stands; ends on the idle rest frame"""
    frames = [sleep_pose(eyes='half'), sleep_pose(eyes='open', ear=-2), lie(hdy=11, tilt=-4, ear=2, tail=TAIL),
              rest_pose(ear=6)]
    yawn = [(8, 2, 'half', 'closed'), (7, 5, 'closed', 'yawn'), (6, 7, 'closed', 'yawn'), (6, 8, 'closed', 'yawn'),
            (7, 6, 'closed', 'yawn'), (8, 2, 'half', 'closed')]
    for hdy, tilt, eyes, mouth in yawn:
        frames.append(rest_pose(hdy=hdy, tilt=tilt, eyes=eyes, mouth=mouth))
    frames.append(rest_pose())
    frames += get_up_frames()
    frames.append(stand(head_dy=-1, tilt=1, tail=('hang', -36)))
    frames += stretch()
    frames += [stand(head_dy=-1, tilt=1, tail=('hang', -40)), stand(tail=('hang', -34)), stand(tail=('hang', -28)),
               A.idle_frame()]
    return frames


def clips():
    sl, dr = sleep_loop(), sleep_dream()
    return {'lie_down': (lie_down(), 16, False), 'rest_loop': (rest_loop(), 8, True), 'doze_off': (doze_off(), 8, False),
            'sleep_loop': (sl, 8, True), 'sleep_loop_zzz': (with_zzz(sl, 8), 8, True),
            'sleep_dream': (dr, 16, False), 'sleep_dream_zzz': (with_zzz(dr, 16), 16, False),
            'wake_up': (wake_up(), 16, False), 'get_up': (get_up(), 16, False)}


SOUNDS = {'lie_down': [{'frame': 1, 'sound': 'sniff', 'chance': 0.6}]
                      + [{'frame': f, 'sound': 'step', 'chance': 0.5} for f in (6, 14, 22, 30, 38)]
                      + [{'frame': 68, 'sound': 'sigh', 'chance': 0.5}],
          'doze_off': [{'frame': 10, 'sound': 'sigh'}],
          'wake_up': [{'frame': 5, 'sound': 'yawn'}]}
# he sleeps silently: no snoring (the user's decision, 2026-12-17) and no woof in the dream, only the lips puff
