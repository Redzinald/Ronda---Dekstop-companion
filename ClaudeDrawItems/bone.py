"""Ronda goes off the screen to get his bone, comes back with it and plays with it. 96x96, facing left, paws on row 92.
The bone is drawn into the strips (like the hand and the hearts), so the app plays these like any other clip.

Going off:    bone_idea        24  16 fps  from the idle rest frame: his ears prick, he sniffs, he looks where it is, his
                                           tail starts, he bounces down ready to go. Then start_run and run_loop (the
                                           clips he already has) until he's off the screen.
Coming back:  bone_trot_loop    6  16 fps  a trot with the bone in his jaws: neck low and reaching, paws lifted, tail up; loops,
                                           6 px a frame (every planted paw moves back exactly that much)
              bone_trot_stop    6  16 fps  pulls up into bone_hold_loop's first frame; moves 4, 2, 2, 1, 0, 0
              bone_hold_loop   12   8 fps  stands there with it, breathing, wagging; loops
              bone_trot_start   4  16 fps  sets off with it again (to stash it off the screen); moves 1, 2, 2, 4
Playing:      bone_toss        62  16 fps  drops into a play bow, shakes the bone, flings it up, watches it, it lands and
                                           bounces, he pounces on it with both front paws, grabs it and springs up
              bone_lie_down    30  16 fps  lies down with it in one even fold (sleep.fold_down) and settles it on his paws
              bone_chew_loop   32   8 fps  gnaws the end of it with his side teeth, the near paw holding it down; loops
              bone_play_loop   84  16 fps  plays with it lying down: gnaws, bats it from paw to paw, shakes it, flips it up
                                           and claps his paws on it; loops, on the same first frame as bone_chew_loop
              bone_get_up       9  16 fps  takes it back in his jaws and gets up front end first
You take it:  bone_taken       28  16 fps  from the hold pose, without the bone: jaws open, he looks up after it, wags; ends on
                                           the idle rest frame
              bone_taken_lying 34  16 fps  the same from bone_chew_loop's pose, then he gets up; ends on the idle rest frame
The others after bone_idea start and end on the hold pose or on bone_chew_loop's first frame."""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import rig as RG
import heads
import feed                                             # registers the 'chew' mouth
import anim as A
import poses3 as PS
import fall as F
import walk as W
import offer as O
import happy as HP
import sleep as S
from base import stand_frame
from dog import Layer, compose, spline

# ---------------------------------------------------------------- the bone
# None of its colours is one of the dog's, so coat swaps leave it alone.
INK = (3, 4, 5)
TONES = [(255, 250, 233), (241, 230, 202), (222, 205, 168), (187, 163, 122)]      # lit from above -> underside
HALF, SHAFT, KNOB, SPREAD = 7.5, 2.1, 2.7, 2.0          # half length, shaft radius, knuckle radius, knuckles apart
SIZE = 31
_BONES = {}


def bone_img(ang=0.0):
    """the bone turned to `ang` degrees (clockwise): a shaft with two knuckles at each end, shaded from above whatever
    way it's turned. Drawn at each angle (not a rotated picture), so it stays clean while it spins. Its centre is
    pixel (15, 15)."""
    key = round(ang) % 360
    if key in _BONES:
        return _BONES[key]
    c, sub = SIZE // 2, 5
    a = math.radians(key)
    ux, uy = math.cos(a), math.sin(a)
    n = SIZE * sub
    yy, xx = np.mgrid[0:n, 0:n]
    x, y = (xx + 0.5) / sub - 0.5 - c, (yy + 0.5) / sub - 0.5 - c
    u, v = x * ux + y * uy, -x * uy + y * ux             # along it, across it
    high, up = np.full(u.shape, -1.0), np.zeros_like(u)   # surface height, how much it faces the light

    def put(h, nx, ny):
        nonlocal high, up
        m = h > high
        high = np.where(m, h, high)
        up = np.where(m, -0.35 * nx - 0.94 * ny, up)

    waist = SHAFT - 0.25 * (1 - (u / HALF) ** 2)
    put(np.where((np.abs(v) < waist) & (np.abs(u) < HALF), np.sqrt(np.maximum(0, waist ** 2 - v ** 2)), -1),
        -v / SHAFT * uy, v / SHAFT * ux)
    for s in (-1, 1):
        for t in (-1, 1):
            du, dv = (u - s * HALF) / KNOB, (v - t * SPREAD) / KNOB
            d2 = du * du + dv * dv
            put(np.where(d2 < 1, KNOB * np.sqrt(np.maximum(0, 1 - d2)), -1), du * ux - dv * uy, du * uy + dv * ux)
    on = high >= 0
    cells = lambda q: q.reshape(SIZE, sub, SIZE, sub).sum((1, 3))
    count = cells(on)
    light = cells(up * on) / np.maximum(1, count)
    body = count >= sub * sub / 2
    img = np.zeros((SIZE, SIZE, 4), np.uint8)
    for Y, X in zip(*np.nonzero(body)):
        q = light[Y, X]
        img[Y, X] = (*TONES[0 if q > 0.62 else 1 if q > 0.12 else 2 if q > -0.35 else 3], 255)
    ring = np.zeros_like(body)
    ring[1:] |= body[:-1]; ring[:-1] |= body[1:]; ring[:, 1:] |= body[:, :-1]; ring[:, :-1] |= body[:, 1:]
    img[ring & ~body] = (*INK, 255)
    _BONES[key] = img
    return img


def bone_low(ang):
    """how far below its centre the bone's lowest pixel is"""
    return int(np.nonzero(bone_img(ang)[..., 3].any(1))[0].max()) - SIZE // 2


# In his jaws it's part of the head picture (heads.MOUTH), so it turns and moves with his head: the shaft behind his
# canines, the front end drooping a little, the lower jaw clamped under it.
HELD_ANG, HELD_AT = -8, (11, 42)                         # in the head image
JAWS = (7, 39, ["......ahi", ".aMMMMMMh", ".aMMMMMMh", ".aMMMMMMh", ".aMMMMMhc", ".._aMMMphc", "..azBzBppc", "..aaBzBpqc",
                "..._aaaaac"])


def _held_mouth(ang=HELD_ANG, at=HELD_AT):
    letters = {}
    for k, rgb in zip('12345', TONES + [INK]):
        RG.C[k] = (*rgb, 255); letters[rgb] = k
    x0, y0, w, h = 0, 30, 28, 24
    grid = [['.'] * w for _ in range(h)]
    for j, row in enumerate(JAWS[2]):
        for i, ch in enumerate(row):
            grid[JAWS[1] - y0 + j][JAWS[0] - x0 + i] = ch
    b, c = bone_img(ang), SIZE // 2
    for y in range(SIZE):
        for x in range(SIZE):
            if b[y, x, 3]:
                grid[at[1] - c + y - y0][at[0] - c + x - x0] = letters[tuple(int(q) for q in b[y, x, :3])]
    return (x0, y0, [''.join(r) for r in grid])


heads.MOUTH['bone'] = _held_mouth()


def head_point(q, at, tilt):
    """a head-image point on the canvas, for a head placed like anim.head_layer(pivot='center')"""
    return O.B.R.head_map(at, tilt)(q)


# ---------------------------------------------------------------- the dog with a loose bone somewhere
def reach_body(pose, neck, breath=0.0, at=(0, 0), soft=0.0):
    """fall.body_layer, but when his head goes far down the neck, withers and front of the back bend with it in one
    curve (markings too), so there's no step behind his head. breath: px his back rises; at: where the texture is pinned;
    soft: 0 to 1, toward sleep.body_layer's neck, for lying down and getting up"""
    f = min(1.0, max(0.0, (neck[1] - 6) / 7))

    def bend(p, plain, lying=0.0):
        x, y = p
        t = min(1.0, max(0.0, (60 - x) / 24))
        bent = t * t * (3 - 2 * t) if y < 54 and x >= 34 else plain
        k = plain + (bent - plain) * f
        k += (lying - k) * soft
        lift = breath if y <= 56 else 0.0
        return pose.T((x + neck[0] * k, y + neck[1] * k - lift))

    top, u = S.crest(pose, neck, breath), S.lying_amount(pose)
    throat = lambda p: (1.0 if p[1] < 46 else 0.8) if p[0] < 41 and p[1] < 52 else 0.0
    B = Layer(sep=True)
    B.shape(spline([S.on_crest(p, bend(p, throat(p), S.neck_weight(*p)), top, u) for p in PS.STAND_SIL]), 'coat', 7, at)
    B.shape(spline([bend(p, 0.0) for p in F.SAD]), 'saddle', 8, at)
    B.shape(spline([pose.T(p) for p in F.BELLY]), 'coat_dk', 10, at)
    S.fill_nape(B, [bend(p, 1.0 if p[1] < 46 else 0.8, 1.0) for p in F.NAPE], top, u, at)
    B.shape(spline([pose.T(p) for p in F.CHEST]), 'chest', 9, at)
    return B


def bone_layer(x, y, ang):
    """the loose bone, centred on (x, y). Its pixels are set directly, not pasted: clothes/dress.py takes a big paste
    for his head"""
    L, img = Layer(sep=False, rim=False), bone_img(ang)
    ox, oy = round(x) - SIZE // 2, round(y) - SIZE // 2
    for yy, xx in zip(*np.nonzero(img[..., 3])):
        if 0 <= oy + yy < 96 and 0 <= ox + xx < 96:
            L.rgba[oy + yy, ox + xx] = img[yy, xx]; L.mask[oy + yy, ox + xx] = L.fixed[oy + yy, ox + xx] = True
    return L


def dog(pitch=0.0, dx=0.0, dy=0.0, nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((75, 92), 0), fh=((70, 91), 0),
        head=None, tail=('hang', -24), k=1.0, breath=0.0, lying=False, bone=None, over=False,
        tail_in=0, soft=0.0):
    """fall.frame / sleep.rig with a bone: bone = (x, y, angle), its centre; over=False puts it behind his head and his
    near front leg, over=True in front of his head but under the near paw, over='all' in front of everything.
    tail_in: px the tail's root slides in behind his rump (a lifted tail that would leave the frame)"""
    hd = dict(eyes='open', mouth='closed', ear=0.0, tilt=0.0, dx=0.0, dy=0.0)
    hd.update(head or {})
    pose = S.Pose(pitch, dx, dy, k)
    far = Layer(sep=True, side=True)
    F.front_leg(far, pose, F.FF_ELBOW, ff[0], ff[1], ff[2], dark=True, paw='small')
    F.hind_leg(far, pose, F.FH_STIFLE, F.FH_BACK, fh[0], fh[1], dark=True)
    kind, tang = tail
    tx, ty = pose.T(F.TAIL_UP if kind == 'up' else F.TAIL_HANG)
    tl = PS.tail_layer((tx - tail_in, ty), tang, hang=(kind == 'hang'))
    body = (S.body_layer(pose, (hd['dx'], hd['dy']), breath) if lying else
            reach_body(pose, (hd['dx'], hd['dy']), breath, soft=soft))
    nhl = Layer(sep=True, side=True)
    F.hind_leg(nhl, pose, F.NH_STIFLE, F.NH_BACK, nh[0], nh[1])
    nhl.merge_poly([pose.T(p) for p in F.NH_MERGE])
    nfl = Layer(sep=True, side=True)
    F.front_leg(nfl, pose, F.NF_ELBOW, nf[0], nf[1], nf[2], paw='big')
    nfl.merge_poly([pose.T(p) for p in F.NF_MERGE])
    u = S.lying_amount(pose)
    if u:
        S.merge_shoulder(nfl, pose)
    at = pose.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']))
    hl = A.head_layer(A.head_img(hd['eyes'], hd['mouth'], hd['ear']), at, hd['tilt'])
    S.soften_ruff(hl, [body, nfl], at, u)
    layers = [tl, far, body, nhl, nfl, hl]
    if bone:
        bl = bone_layer(*bone)
        layers = ([tl, far, body, nhl, nfl, hl, bl] if over == 'all' else [tl, far, body, nhl, hl, bl, nfl] if over
                  else [tl, far, body, nhl, bl, nfl, hl])
    return compose(layers)


# ---------------------------------------------------------------- standing and trotting with it
WAG = [('hang', -36), ('hang', -42), ('hang', -48), ('hang', -42)]
# How he carries it: neck lowered and reaching forward, head just above the line of his back, as a dog does with
# something in its jaws (the user's call, 2026-12-23: with the head up at the idle height or higher the neck looked too long)
CARRY = dict(dx=-2, dy=5, tilt=1)


def carry(ddx=0, ddy=0, dtilt=0, **kw):
    return dict(dict(mouth='bone', dx=CARRY['dx'] + ddx, dy=CARRY['dy'] + ddy, tilt=CARRY['tilt'] + dtilt), **kw)


HOLD = dict(head=carry(), tail=WAG[0])                   # the pose the bone clips start from and end on


def hold():
    return dog(**HOLD)


def hold_loop():
    out = [dog(breath=A.BREATH[i], head=carry(ddy=-A.HEADUP[i], eyes='half' if i in (7, 8) else 'open'), tail=WAG[i % 4])
           for i in range(12)]
    out[0] = hold()
    return out


LIFT_F, LIFT_H = 6.5, 5.0                                # paws picked up higher than in offer.py's trot: a prance


def trot_frame(legs, bob=0, head_dy=0, tail=('up', 58)):
    """walk.frame with the head and neck carried low (CARRY)"""
    up = lambda p: (p[0], p[1] - bob)
    at = (0, -bob)
    far = Layer(sep=True, side=True)
    W.front_leg_w(far, up(W.FF_ELBOW), (legs['ff'][0], W.GROUND['ff']), legs['ff'][1], at, dark=True, paw='small')
    W.hind_leg_w(far, up(W.FH_STIFLE), up(W.FH_BACK), (legs['fh'][0], W.GROUND['fh']), legs['fh'][1], W.NEUTRAL['fh'], at, dark=True)
    tl = W.tail_layer(tail, bob)
    body = reach_body(S.Pose(0, 0, -bob), (CARRY['dx'], CARRY['dy'] + head_dy), at=at)
    nhl = Layer(sep=True, side=True)
    W.hind_leg_w(nhl, up(W.NH_STIFLE), up(W.NH_BACK), (legs['nh'][0], W.GROUND['nh']), legs['nh'][1], W.NEUTRAL['nh'], at)
    nhl.merge_poly([up(p) for p in F.NH_MERGE])
    nfl = Layer(sep=True, side=True)
    W.front_leg_w(nfl, up(W.NF_ELBOW), (legs['nf'][0], W.GROUND['nf']), legs['nf'][1], at, paw='big')
    nfl.merge_poly([up(p) for p in F.NF_MERGE])
    hd = A.head_layer(A.head_img('open', 'bone'), (A.HEAD_AT[0] + CARRY['dx'], A.HEAD_AT[1] - bob + CARRY['dy'] + head_dy), CARRY['tilt'])
    return compose([tl, far, body, nhl, nfl, hd])


def trot_legs(theta):
    legs = O.trot_legs(theta)
    return {k: (x, lift * (LIFT_F / O.TLF if k in ('nf', 'ff') else LIFT_H / O.TLH)) for k, (x, lift) in legs.items()}


def _as_trot(seq):
    """offer.py's carry_start / carry_stop poses, drawn with the bone"""
    return [trot_frame(f['legs'], bob=f['bob'], tail=f['tail']) for k, f in seq if k == 'walk']


def trot_loop():
    return [trot_frame(trot_legs(2 * math.pi * k / O.TN), bob=O.T_BOB[k], head_dy=-O.T_HEAD[k], tail=('up', O.T_TAIL[k]))
            for k in range(O.TN)]


def trot_start():
    return _as_trot(O.trot_start())


def trot_stop():
    return _as_trot(O.trot_stop()) + [hold()]


# ---------------------------------------------------------------- going off to get it
def idea():
    """he remembers his bone: ears prick, a sniff, a look where it is with his head on one side, then his tail goes and
    he bounces down ready to run (start_run follows)"""
    st = stand_frame
    out = [st(ear=8), st(ear=14, head_dy=-1, tilt=1),                                              # ears prick
           st(ear=10, head_dy=-1, tilt=4, tail=('hang', -28)), st(ear=4, head_dy=-2, tilt=6, tail=('hang', -32)),
           st(head_dy=-2, tilt=8, tail=('hang', -34)), st(head_dy=-2, tilt=9, tail=('hang', -34)),        # nose up, sniffing
           st(head_dy=-2, tilt=8, tail=('hang', -34)), st(head_dy=-2, tilt=10, tail=('hang', -34)),
           st(head_dy=-2, tilt=9, tail=('hang', -36), eyes='half'), st(head_dy=-2, tilt=6, tail=('hang', -36))]
    out += [st(head_dy=-1, tilt=t, ear=e, tail=('hang', w)) for t, e, w in                            # head on one side
            ((0, 10, -40), (-6, 16, -44), (-9, 18, -48), (-9, 16, -44), (-9, 12, -40), (-5, 6, -46))]
    out += [st(head_dy=-1, tilt=2, mouth='tongue', tail=('hang', -52)), st(head_dy=-2, tilt=5, mouth='tongue', breath=1, tail=('up', 74))]
    crouch = lambda p, dy, bend, h, t, w: F.frame(pitch=p, dy=dy, nf=((41.5, 92), 0, bend), ff=((34.5, 91), 0, bend * 0.8),
                                                  nh=((75.5, 92), 3 * bend), fh=((70.5, 91), 3 * bend),
                                                  head=dict(mouth='tongue', tilt=t, dy=h), tail=('up', w))
    out += [crouch(0, 0, 0.4, -1, 5, 56), crouch(-1, 2, 1.2, 0, 1, 42), crouch(-2, 4, 1.9, 1, -3, 34), crouch(-2, 4, 1.9, 1, -3, 50),
            crouch(0, 1, 0.7, 0, 2, 44), crouch(-1, 3, 1.5, 1, -2, 36)]
    return out


# ---------------------------------------------------------------- playing: shake it, fling it, pounce on it
FLOOR = 92                                               # the bone's lowest pixel on the floor


def on_floor(x, ang=0.0):
    return (x, FLOOR - bone_low(ang), ang)


def bow(pitch, x, bend=0.0, wag=40, **kw):
    """happy.py's play bow (hips stay put, chest goes down, heels of the front paws at x); back: leaning back, px"""
    f = dict(HP.bow(pitch, x, bend, wag)[1])
    f['dx'] += kw.pop('back', 0)
    f.update(kw)
    return f


def flight(p0, vy, vx, spin, ang0, n, g=5.4, bounce=0.34):
    """the bone in the air, a position a frame: his gravity (5.4 px a frame squared at 16 fps), lands on its knuckles,
    hops a little and comes to rest lying flat"""
    out, (x, y), ang, down = [], p0, ang0, 0
    for _ in range(n):
        out.append((x, y, ang))
        if down >= 3:
            continue
        y += vy + g / 2; vy += g; x += vx; ang += spin
        rest = FLOOR - bone_low(ang if down < 2 else 0)
        if y >= rest:
            down += 1
            y, vy, vx, spin = rest, -vy * bounce, vx * 0.5, spin * 0.3
            flat = 180 * round(ang / 180)
            if down == 1:
                spin = (flat - ang) / 4                          # turns flat during its first hop
            if down >= 2:
                ang, vy, bounce = flat, -3.2, 0.0
                y = FLOOR - bone_low(ang)
            if down >= 3:
                vy = vx = spin = 0.0
    return out


def toss():
    """from the hold pose: down into a play bow, shakes the bone, winds up and flings it; watches it up and down; it
    lands and hops; he crouches, pounces on it with both front paws, wags over it, grabs it and springs up with it"""
    B = lambda **k: dict(dict(mouth='bone'), **k)
    out = [HOLD]
    out += [bow(-5, 41, 1.3, 58, head=B(tilt=0, dy=4, dx=-2)), bow(-11, 38, 1.3, 44, head=B(tilt=-1, dy=4, dx=-1)),
            bow(-17, 33, 0.8, 32, head=B(tilt=-3, dy=4)), bow(-21, 30, 0.0, 46, head=B(tilt=-5, dy=4)),
            bow(-22, 29, 0.0, 58, head=B(tilt=-6, dy=4))]
    shake = [(7, -9, 0), (13, -16, 1), (0, 6, 0), (-13, 18, -1)]                 # tilt, ear, dx: ears a beat behind
    for i in range(12):                                                          # 4 shakes a second
        t, ear, dx = shake[i % 4]
        out.append(bow(-22 + (1 if i % 4 in (1, 3) else 0), 29, 0.0, [44, 26, 44, 60][i % 4],
                       head=B(tilt=t - 3, ear=ear, dx=dx, dy=4, eyes='closed' if i % 4 in (1, 3) else 'half')))
    out += [bow(-23, 28, 0.0, 40, head=B(tilt=-12, dy=7)), bow(-25, 27, 0.0, 30, head=B(tilt=-22, dy=10)),   # winds up
            bow(-25, 27, 0.0, 30, head=B(tilt=-23, dy=10)),
            bow(-17, 31, 0.5, 48, head=B(tilt=8, dy=1, dx=1.5, ear=-10))]
    # lets go: the bone flies, his eyes on it all the way
    look = [(24, -3, 'bark', 'open'), (28, -4, 'chew', 'up'), (30, -4, 'closed', 'up'), (30, -4, 'closed', 'up'), (28, -4, 'closed', 'up'),
            (24, -4, 'closed', 'up'), (18, -4, 'closed', 'open'), (8, -3, 'closed', 'open'), (-3, -2, 'closed', 'open')]
    lean = [0, 0, 0, 0, 0, 1, 2, 2, 2]                                           # he leans back to let it drop past his nose
    air = flight((12.6, 41), -17.6, 0.05, 47, -30, 26)
    dogs = [bow(-9 + min(i, 3) + 3 * lean[i], 36 + min(i, 3), 1.0 - 0.4 * lean[i], [60, 50, 44, 44, 44, 44, 46, 50, 56][i], back=lean[i],
                head=dict(tilt=t, dy=dy, dx=1.5 * lean[i], mouth=m, eyes=e, ear=6)) for i, (t, dy, m, e) in enumerate(look)]
    # it lands: he hops back a touch, stares at it, wiggles his rump
    dogs += [bow(1, 40, 0.4, 62, back=2, head=dict(tilt=-8, dy=-1, dx=2, ear=12)), bow(1, 41, 0.4, 56, back=1, head=dict(tilt=-9, dy=-1, dx=1, ear=10)),
             bow(-4, 40, 1.4, 48, head=dict(tilt=-10, dy=1, ear=4)), bow(-8, 38.5, 2.0, 42, head=dict(tilt=-10, dy=2)),
             bow(-10, 38, 2.2, 32, head=dict(tilt=-9, dy=3)), bow(-10, 38, 2.2, 52, head=dict(tilt=-9, dy=3)),
             bow(-10, 38, 2.2, 32, head=dict(tilt=-9, dy=3)), bow(-10, 38, 2.2, 52, head=dict(tilt=-9, dy=3, mouth='chew'))]
    # the pounce: front end up, both paws reaching, down on it
    hop = lambda **k: dict(dict(nh=((75, 92), 0), fh=((70, 91), 0)), **k)
    dogs += [hop(pitch=7, dy=-2, dx=1, nf=((36, 84), -26, 1.6), ff=((31.5, 83), -24, 1.4), nh=((75.5, 92), 6), fh=((70.5, 91), 6),
                 head=dict(tilt=-4, dy=0, mouth='chew', ear=-6), tail=('up', 40)),
             hop(pitch=11, dy=-4, dx=0, nf=((30, 75), -36, 1.4), ff=((26, 73.5), -34, 1.2), nh=((76, 92), 0), fh=((71, 91), 0),
                 head=dict(tilt=-10, dy=2, mouth='bark', ear=-10), tail=('up', 34)),
             bow(-6, 28, 0.0, 28, nf=((27, 80), -18, 0), ff=((23, 79), -18, 0), head=dict(tilt=-10, dy=3, mouth='bark', ear=-14))]
    on = dict(nf=((25, 88), -4, 0), ff=((21.5, 88), -4, 0))
    dogs += [bow(-22, 25, 0.0, 44, head=dict(tilt=-12, dy=6, mouth='tongue', ear=8), **on)]
    rest = air[-1]
    squish = {len(dogs) - 1: on_floor(rest[0], rest[2] + 5)}       # it tips as his paws land on it
    for i in range(8):                                                           # got it: paws on it, wagging
        dogs.append(bow(-24 if i % 4 < 2 else -23, 25, 0.0, HP.WAG[i % 4],
                        head=dict(tilt=[-8, -4, 1, 5, 7, 5, 0, -8][i], dy=[4, 3, 2, 1, 1, 2, 3, 5][i], mouth='tongue'), **on))
    down = dict(nf=((27, 91), 0, 0), ff=((23, 90), 0, 0))
    dogs += [bow(-25, 26, 0.0, 34, head=dict(tilt=-18, dy=9, mouth='chew'), **on), bow(-26, 26, 0.0, 46, head=dict(tilt=-28, dy=14, mouth='bark'), **on),
             bow(-26, 27, 0.0, 56, head=dict(tilt=-31, dy=16, mouth='bark'), **down)]
    for i, d in enumerate(dogs):
        b = air[i] if i < len(air) else rest
        b = squish.get(i, b)
        if i == len(dogs) - 1:                                                   # his jaws close on it and lift one end
            b = on_floor(rest[0] + 4, rest[2] - 17)
        out.append(dict(d, bone=b, over=i > 9))               # it goes up and comes down on his far side
    out += [bow(-26, 27, 0.0, 46, head=B(tilt=-26, dy=13)), bow(-23, 29, 0.0, 34, head=B(tilt=-12, dy=6)),
            bow(-14, 33, 0.0, 48, head=B(tilt=0, dy=4), nf=((33, 90), 0, 0), ff=((28.5, 89), 0, 0)),
            hop(pitch=5, dy=-3, nf=((38.5, 87), -18, 0.8), ff=((33.5, 86), -16, 0.6), nh=((76, 91.5), -5), fh=((71, 90.5), -5),
                head=B(tilt=3, dy=3, dx=-1), tail=('up', 58)),
            hop(pitch=0, dy=1, nf=((41, 92), 0, 1.0), ff=((34.5, 91), 0, 0.8), nh=((75.5, 92), 5), fh=((70.5, 91), 5),
                head=B(tilt=0, dy=5, dx=-2), tail=('up', 72)),
            dict(HOLD, tail=WAG[2]), dict(HOLD, tail=WAG[1]), HOLD]
    return [dog(**f) for f in out]


# ---------------------------------------------------------------- lying down with it and gnawing
CHEW_BONE = (13, 83, -30)                                # one end on the floor past his paws, the other in his cheek
CHEW_PAW = ((22, 89), 0, 0)                              # the near paw on top of it


def lie(hdy=3.0, hdx=0.0, tilt=-10, mouth='bark', eyes='half', ear=2, bone=CHEW_BONE, nf=CHEW_PAW, ff=None, tail=S.TAIL, breath=0.0,
        over=True, tail_in=0, pitch=0.0):
    d = S.LYING
    return dog(pitch=d['pitch'] + pitch, dy=d['dy'] - 0.5 * pitch, k=S.FLAT, nf=nf, ff=ff or d['ff'], nh=d['nh'], fh=d['fh'], lying=True, breath=breath,
               head=dict(eyes=eyes, mouth=mouth, ear=ear, tilt=tilt, dy=hdy, dx=hdx), tail=('hang', tail), bone=bone, over=over, tail_in=tail_in)


def chew_loop():
    """32 frames, 8 fps (4 s): five bites (jaws open, clamp, grind), a tug that lifts the end, a lick, a look up with an
    ear flick, and back to it. The tail thumps now and then."""
    X, Y, G = CHEW_BONE
    bite = [dict(mouth='bark', tilt=-5, hdy=0.5), dict(mouth='chew', tilt=-11, hdy=2, bone=(X, Y, G + 1)),
            dict(mouth='chew', tilt=-15, hdy=3, bone=(X, Y + 1, G + 5), eyes='closed'), dict(mouth='chew', tilt=-12, hdy=2, bone=(X, Y, G + 2))]
    tug = [dict(mouth='chew', tilt=-6, hdy=1, bone=(X, Y, G - 4)), dict(mouth='chew', tilt=-1, hdy=-1, bone=(X, Y - 1, G - 9), eyes='open'),
           dict(mouth='chew', tilt=-2, hdy=-1, bone=(X, Y - 1, G - 8), eyes='open'), dict(mouth='chew', tilt=-8, hdy=1, bone=(X, Y, G - 2))]
    lick = [dict(mouth='tongue', tilt=-10, hdy=1), dict(mouth='tongue', tilt=-4, hdy=-1), dict(mouth='tongue', tilt=-9, hdy=1),
            dict(mouth='tongue', tilt=-3, hdy=-1)]
    look = [dict(mouth='closed', tilt=0, hdy=-1, eyes='open', ear=8), dict(mouth='closed', tilt=3, hdy=-2, eyes='open', ear=16),
            dict(mouth='closed', tilt=3, hdy=-2, eyes='open', ear=22), dict(mouth='closed', tilt=0, hdy=-1, eyes='open', ear=8)]
    seq = bite + bite + tug + bite + bite + lick + look + bite
    out = []
    for i, f in enumerate(seq):
        thump, tuck = {13: (-60, 1), 14: (-67, 3), 15: (-59, 1), 25: (-61, 1), 26: (-69, 3), 27: (-60, 1)}.get(i, (S.TAIL, 0))
        out.append(lie(**dict(f, tail=thump, tail_in=tuck, breath=S.BREATH_AWAKE[i % 12] * 0.8)))
    return out


def tween(keys, n):
    """keys: {frame: pose changes}. Numbers glide from key to key (eased); mouth, eyes and over switch on their key"""
    out, ks = [], sorted(keys)
    full, cur = {}, {}
    for k in ks:
        cur = dict(cur, **keys[k]); full[k] = cur
    for f in range(n):
        a = max(k for k in ks if k <= f)
        b = min((k for k in ks if k > f), default=a)
        t = S.ease((f - a) / (b - a)) if b > a else 0.0
        out.append({q: v if isinstance(v, (str, bool)) else S.lerp(v, full[b][q], t) for q, v in full[a].items()})
    return out


PLAY_N = 84


def play_loop():
    """84 frames, 16 fps (5.25 s), lying down: gnaws it, drops it and looks at it, bats it with one paw and then the
    other, grabs it and shakes it, flips it up in the air, claps both paws on it as it lands and pulls it back in to
    gnaw. The tail thumps all the way. Starts and ends on bone_chew_loop's first frame, so lie_down leads into it, it
    mixes with chew loops, and get_up can follow it."""
    X, Y, G = CHEW_BONE
    flat, far = ((22, 91), 0, 0), S.LYING['ff']
    F0 = lambda x, a=0.0: on_floor(x, a)
    first = dict(mouth='bark', eyes='half', ear=2, tilt=-5, hdy=0.5, hdx=0, bone=(X, Y, G), nf=CHEW_PAW, ff=far, over=True, pitch=0.0)
    keys = {
        0: first,
        2: dict(mouth='chew', tilt=-11, hdy=2, bone=(X, Y, G + 1)),
        4: dict(tilt=-15, hdy=3, bone=(X, Y + 1, G + 5), eyes='closed'),
        7: dict(mouth='bark', tilt=-6, hdy=0.5, bone=(X, Y, G), eyes='half'),
        9: dict(mouth='chew', tilt=-14, hdy=3, bone=(X, Y + 1, G + 4)),
        12: dict(tilt=-3, hdy=-1, bone=(X, Y - 1, G - 8), eyes='open'),                                    # tugs an end up
        14: dict(mouth='bark', tilt=2, hdy=-3, bone=(13, 85, -16), nf=((25, 87), -10, 1), over='all', ear=8),   # lets go of it
        16: dict(mouth='closed', tilt=0, hdy=-3, bone=F0(13), nf=flat),                                     # it drops flat
        20: dict(tilt=-9, hdy=0, hdx=1, ear=14),                                                            # head on one side: what now?
        22: dict(tilt=-9, hdy=0, hdx=1, ear=10, nf=flat, bone=F0(13)),
        25: dict(mouth='chew', tilt=-6, hdy=-2, hdx=1, nf=((21, 79), -30, 2), over=True),                          # near paw up
        27: dict(tilt=-10, hdy=0, nf=((20, 87), -6, 0), bone=F0(12.6, 6)),                                    # bats it
        29: dict(tilt=-8, hdy=0, nf=((23, 90), 0, 0), bone=(13, 81, 24), over='all'),                         # it hops
        31: dict(tilt=-6, hdy=-1, nf=flat, bone=F0(14, 10)),
        33: dict(tilt=-3, hdy=-2, ff=((18, 79), -30, 2), bone=F0(14, 0)),                                     # far paw up
        35: dict(tilt=-9, hdy=0, ff=((17, 87), -6, 0), bone=F0(14, -8)),                                     # and bats it back
        37: dict(tilt=-8, hdy=0, ff=far, bone=(13.4, 82, -26)),
        39: dict(tilt=-5, hdy=1, bone=F0(13.4, -8)),
        41: dict(mouth='bark', tilt=-6, hdy=5, hdx=0, bone=F0(15, -6), ear=4),                                # dives for it
        43: dict(mouth='bone', tilt=-3, hdy=7.5, bone=F0(15, -6), nf=flat),                                  # got it
        46: dict(tilt=5, hdy=4, pitch=1.0, eyes='half', ear=0),
        58: dict(tilt=-2, hdy=5, pitch=1.0, eyes='open', ear=0),
        60: dict(tilt=-11, hdy=7, pitch=0.0),                                                             # winds up
        61: dict(tilt=-11, hdy=7),
        62: dict(tilt=6, hdy=3, pitch=1.0, hdx=0.5, ear=-8),
        63: dict(mouth='bark', tilt=20, hdy=0, hdx=2, pitch=2.0),                               # flips it up
        65: dict(mouth='closed', tilt=26, hdy=-3, hdx=2.5, eyes='up', ear=6),
        68: dict(tilt=24, hdy=-3, hdx=4, eyes='up', nf=flat, ff=far),
        70: dict(mouth='chew', tilt=8, hdy=-3, hdx=4, eyes='open', nf=((22, 80), -28, 1.6), ff=((18, 79), -28, 1.6), pitch=3.0),
        71: dict(tilt=2, hdy=-2, hdx=3.5, nf=((21, 77), -32, 2), ff=((17.5, 76), -32, 2)),            # both paws up
        73: dict(mouth='tongue', tilt=-8, hdy=0, hdx=1, nf=((21, 88), -3, 0), ff=((18, 88), -3, 0), pitch=0.0, ear=10),   # clap: got it
        77: dict(tilt=-2, hdy=-1, hdx=0, nf=((21, 88), -3, 0), ff=((18, 88), -3, 0), ear=4),
        80: dict(mouth='bark', tilt=-9, hdy=1, eyes='half', nf=((22, 88), -2, 0), ff=((18.5, 89), 0, 0)),
        PLAY_N: first}
    poses = tween(keys, PLAY_N)
    shake = [(9, -10), (13, -16), (2, 4), (-12, 18)]                       # tilt, ear, as in the play bow
    for i, f in enumerate(range(46, 58)):
        t, ear = shake[i % 4]
        poses[f].update(tilt=t - 2, ear=ear, hdy=4 + (1 if i % 4 == 3 else 0), hdx=[0, 1, 0, -1][i % 4], pitch=1.0,
                        eyes='closed' if i % 4 in (1, 3) else 'half')
    up = 63                                                                # the flip: a flight a frame until his paws stop it
    air = flight((12.4, 66), -21.2, 0.08, 43, -26, 10)
    for f in range(up, up + 10):
        poses[f]['bone'] = air[f - up]
    land = air[-1]
    for f in range(up + 10, PLAY_N):                                       # under his paws, then drawn back to his teeth
        t = S.ease(min(1.0, max(0.0, (f - 76) / (PLAY_N - 77))))
        a0 = 6 if f == up + 10 else 0
        b0 = on_floor(land[0], a0)
        poses[f]['bone'] = S.lerp(b0, (X, Y, G), t)
    for f in range(up, PLAY_N):
        poses[f]['over'] = f >= up + 9                                     # up and down on his far side, then under the near paw
    out = []
    for f, p in enumerate(poses):
        if p['mouth'] == 'bone':
            p['bone'] = None
        busy = 0.35 if f < 13 or f > 80 else 1.0
        w = busy * (0.5 - 0.5 * math.cos(2 * math.pi * f / 6))             # the tail thumps the floor
        out.append(lie(**dict(p, tail=S.TAIL - 13 * w, tail_in=round(3 * w))))
    return out


def fold_with_bone():
    """sleep.fold_down with the bone in his jaws, his head going from the carrying height to the lying one"""
    plain = S.rig

    def rig(head=None, **kw):
        u = (head['dy'] - 1) / (S.REST['hdy'] - 1)                         # 0 standing, 1 lying
        low = dict(head, mouth='bone', dx=CARRY['dx'] * (1 - u), dy=CARRY['dy'] + (S.REST['hdy'] - CARRY['dy']) * u,
                   tilt=CARRY['tilt'] + (S.REST['tilt'] - CARRY['tilt']) * u)
        return dog(head=low, soft=u, **kw)

    S.rig = rig
    try:
        return S.fold_down()
    finally:
        S.rig = plain


def lie_down():
    """from the hold pose: one even fold with the bone in his jaws, then he lets go of one end, puts a paw on it and
    gets his side teeth on the other"""
    fold = fold_with_bone()
    flat = S.LYING['nf']
    free = [dict(mouth='bone', hdy=8, tilt=-2, eyes='open', ear=8, bone=None, nf=flat)] * 2
    free += [dict(mouth='bark', hdy=7, tilt=-3, eyes='open', ear=6, bone=on_floor(16, -11), nf=flat, over='all'),
             dict(mouth='bark', hdy=5, tilt=-5, eyes='open', ear=4, bone=(14, 85, -16), nf=((26, 87), -14, 1), over='all'),
             dict(mouth='bark', hdy=3, tilt=-6, eyes='open', bone=(13, 84, -22), nf=((23, 86), -6, 0)),
             dict(mouth='chew', hdy=2, tilt=-8, eyes='half', bone=(13, 83, -27))]
    return [hold()] + fold[1:] + [lie(**f) for f in free]


def get_up():
    """from chew_loop's first frame: takes it back in his jaws, gets up front end first, ends on the hold pose"""
    flat = S.LYING['nf']
    out = [lie(mouth='chew', hdy=3, tilt=-8, eyes='open', bone=(13, 84, -23), nf=((23, 87), -5, 0)),
           lie(mouth='bark', hdy=5, tilt=-5, eyes='open', bone=(15, 85, -14), nf=((25, 88), -8, 0), over='all'),
           lie(mouth='bone', hdy=7, tilt=-3, eyes='open', ear=6, bone=None, nf=flat)]
    for d, k, tail, soft, h in zip(S.Q.UP, (0.88, 0.96, 1.0), (-50, -42, -40), (0.6, 0.3, 0.0), (6, 5, 5)):
        out.append(dog(pitch=d['pitch'], dy=d['dy'], nf=d['nf'], ff=d['ff'], nh=d['nh'], fh=d['fh'], k=k, soft=soft,
                       head=carry(ddy=h - CARRY['dy'], ear=4), tail=('hang', tail)))
    return out + [dog(head=carry(ddy=-1, dtilt=1), tail=WAG[2]), dog(head=carry(), tail=WAG[1]), hold()]


# ---------------------------------------------------------------- you take it
def taken():
    """28 frames, 16 fps, no bone in it: from the hold pose, the moment you click the bone. His jaws are still open, his
    ears go up, he looks up after it as it floats away, then he's pleased with himself; ends on the idle rest frame"""
    h = lambda m, dy, t, ear=0, dx=0, eyes='open', tail=('hang', -36), **k: dog(head=dict(mouth=m, dy=dy, tilt=t, ear=ear, dx=dx, eyes=eyes), tail=tail, **k)
    out = [h('bark', 5, 1, 4, -2), h('bark', 4, 4, 12, -2), h('chew', 2, 11, 14, -1, 'up'), h('closed', 0, 19, 10, 0, 'up'),
           h('closed', -2, 25, 8, 0, 'up'), h('closed', -3, 29, 6, 1, 'up', ('hang', -40)), h('closed', -4, 31, 4, 1, 'up', ('hang', -44))]
    out += [h('closed', -4, t, e, 1, 'up', ('hang', w)) for t, e, w in ((32, 2, -44), (31, 0, -48), (31, 0, -52), (32, 10, -48), (31, 14, -42), (31, 6, -46))]
    out += [h('chew', -3, 26, 2, 1, 'open', ('hang', -52)), h('tongue', -2, 18, 0, 0, 'open', ('hang', -46)),
            h('tongue', -2, 11, 0, 0, 'open', ('hang', -40))]
    st = stand_frame
    out += [st(head_dy=-1, tilt=t, mouth='tongue', tail=('hang', w), eyes=e) for t, w, e in
            ((6, -48, 'open'), (3, -54, 'open'), (4, -48, 'half'), (5, -40, 'half'), (4, -46, 'half'), (3, -52, 'open'), (2, -46, 'open'))]
    out += [st(head_dy=-1, tilt=1, mouth='tongue', tail=('hang', -38)), st(tilt=1, tail=('hang', -42)), st(tail=('hang', -36)),
            st(tail=('hang', -30)), A.idle_frame()]
    return out


def taken_lying():
    """34 frames, 16 fps, no bone in it: the same from bone_chew_loop's pose. He looks up after it from the floor, his tail
    thumping, then gets up front end first; ends on the idle rest frame"""
    flat = S.LYING['nf']
    h = lambda m, hdy, t, ear=2, dx=0, eyes='open', nf=flat, w=0.0: lie(mouth=m, hdy=hdy, tilt=t, ear=ear, hdx=dx, eyes=eyes, nf=nf, bone=None,
                                                                         tail=S.TAIL - 13 * w, tail_in=round(3 * w))
    out = [h('bark', 0.5, -5, 6, nf=((22, 90), 0, 0)), h('bark', 0, 0, 12), h('chew', -1, 8, 14, 1, 'up'), h('closed', -2, 16, 10, 2, 'up'),
           h('closed', -3, 23, 8, 3, 'up')]
    out += [h('closed', -3, t, e, 3, 'up', w=w) for t, e, w in
            ((27, 6, 0), (29, 4, 0.3), (29, 2, 1), (28, 0, 0.5), (28, 0, 0), (29, 10, 0.4), (28, 14, 1), (28, 6, 0.5), (28, 2, 0), (27, 2, 0.4))]
    out += [h('chew', -2, 20, 2, 2, w=1), h('tongue', -2, 12, 2, 1, w=0.5), h('tongue', -1, 6, 2, 0, w=0), h('tongue', 0, 2, 2, 0, w=0.4),
            h('tongue', 0, 1, 2, 0, 'half', w=1), h('tongue', 1, 1, 2, 0, 'half', w=0.5), h('tongue', 3, 0, 4, 0, w=0), h('closed', 6, -1, 6)]
    return out + S.get_up_frames() + [S.stand(head_dy=-1, tilt=1, tail=('hang', -36)), S.stand(mouth='tongue', head_dy=-1, tilt=2, tail=('hang', -44)),
                                      S.stand(mouth='tongue', head_dy=-1, tilt=2, tail=('hang', -50)), S.stand(mouth='tongue', head_dy=-1, tilt=2, tail=('hang', -44)),
                                      S.stand(mouth='tongue', tilt=1, tail=('hang', -36)), S.stand(tail=('hang', -40)), S.stand(tail=('hang', -30)), A.idle_frame()]


def bone_at(img):
    """the bone's centre in a drawn frame (the middle of what shows of it), or None. Its tones are nobody else's"""
    m = np.zeros(img.shape[:2], bool)
    for t in TONES:
        m |= (img[..., :3] == t).all(-1) & (img[..., 3] > 0)
    if not m.any():
        return None
    ys, xs = np.nonzero(m)
    return int(xs.min() + xs.max() + 1) // 2, int(ys.min() + ys.max() + 1) // 2


# ---------------------------------------------------------------- all clips: frames, fps, loop, moves
CLIPS = dict(bone_idea=idea, bone_trot_start=trot_start, bone_trot_loop=trot_loop, bone_trot_stop=trot_stop, bone_hold_loop=hold_loop,
             bone_toss=toss, bone_lie_down=lie_down, bone_chew_loop=chew_loop, bone_play_loop=play_loop, bone_get_up=get_up,
             bone_taken=taken, bone_taken_lying=taken_lying)
SLOW = ('bone_hold_loop', 'bone_chew_loop')              # 8 fps, the others 16
MOVES = dict(bone_trot_start='carry_start', bone_trot_loop='carry_loop', bone_trot_stop='carry_stop')      # offer.py's trot


def clips():
    out = {}
    for name, draw in CLIPS.items():
        fr = draw()
        out[name] = (fr, 8 if name in SLOW else 16, name.endswith('_loop'), list(O.T_MOVE[MOVES[name]]) if name in MOVES else [0] * len(fr))
    return out


SOUNDS = {'bone_idea': [{'frame': 0, 'sound': 'ear_flick'}, {'frame': 4, 'sound': 'sniff'}],
          'bone_trot_start': [{'frame': 3, 'sound': 'step'}],
          'bone_trot_loop': [{'frame': 0, 'sound': 'step'}, {'frame': 3, 'sound': 'step'}],
          'bone_trot_stop': [{'frame': 4, 'sound': 'step'}],
          'bone_toss': [{'frame': 7, 'sound': 'growl', 'chance': 0.4}, {'frame': 22, 'sound': 'whoosh'}, {'frame': 31, 'sound': 'step'},
                        {'frame': 42, 'sound': 'land'}],
          'bone_play_loop': [{'frame': 3, 'sound': 'crunch'}, {'frame': 9, 'sound': 'crunch'}, {'frame': 27, 'sound': 'step'},
                             {'frame': 35, 'sound': 'step'}, {'frame': 48, 'sound': 'growl', 'chance': 0.4}, {'frame': 63, 'sound': 'whoosh'},
                             {'frame': 73, 'sound': 'step'}],
          'bone_taken': [{'frame': 2, 'sound': 'ear_flick'}],
          'bone_chew_loop': [{'frame': f, 'sound': 'crunch'} for f in (1, 5, 13, 17, 29)]}      # his teeth clamp down
