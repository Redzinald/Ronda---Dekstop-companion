"""Ronda waits for a snack: the biscuit is your cursor (biscuit.py), he sits down, his head follows it, and when it comes to
his mouth he takes it and crunches it. 96x96, facing left, paws on row 92.

snack_sit         14  16 fps  from the idle rest frame: ears prick, he looks up, sits down; ends on snack_look_3's pose
snack_look_0..8   24   8 fps  sitting, his nose pointing at the cursor: one strip per head angle (ANGLES, 12 degrees apart, from
                              down at the floor to almost straight up). All of them breathe, sweep the tail, blink, lick
                              his lips and shuffle his front paws on the same frames, so the app changes strip in the
                              middle of the loop and keeps the frame number
snack_turn        13  16 fps  the cursor went behind him: up, round to the other side, sits down again; ends mirrored
snack_take_0..8   8   16 fps  from each head angle: opens his mouth, reaches, has it (the biscuit is in the strip from frame
                              TAKEN on, so the cursor turns back to normal there) and brings his head level
snack_crunch      72  16 fps  tosses it further in, crunches it with crumbs flying, swallows, licks his lips twice
snack_crumbs      37  16 fps  gets up and licks the crumbs off the floor; ends on the idle rest frame
snack_up          6   16 fps  no snack after all: gets up from snack_look_3's pose; ends on the idle rest frame

aim() says which snack_look strip to show for a cursor position. export_snack.py puts everything into the app."""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import numpy as np
import rig as RG
import heads
import feed as FD                                       # registers the 'chew' mouth
import anim as A
import poses3 as P
import pet as PT
import pet2 as Q
import biscuit as B
from base import stand_frame
from dog import Layer, compose, spline, ell, HPAW, HPAW_PIV

# ---------------------------------------------------------------- mouths
# licking his lips: his tongue comes out at the front, curls up over his nose, slides back in
def _over(base, x0, y0, rows):
    """a mouth from heads.MOUTH with more pixels drawn over it"""
    bx, by, brows = base
    g = {(bx + i, by + j): ch for j, r in enumerate(brows) for i, ch in enumerate(r) if ch != '.'}
    g.update({(x0 + i, y0 + j): ch for j, r in enumerate(rows) for i, ch in enumerate(r) if ch != '.'})
    xs, ys = [p[0] for p in g], [p[1] for p in g]
    return (min(xs), min(ys), [''.join(g.get((x, y), '.') for x in range(min(xs), max(xs) + 1)) for y in range(min(ys), max(ys) + 1)])


_SHUT = heads.MOUTH['closed']
heads.MOUTH['lick1'] = _over(_SHUT, 5, 38, [".uuu.",
                                            "uPPuu",
                                            "muPu.",
                                            ".mm.."])
heads.MOUTH['lick2'] = _over(_SHUT, 3, 35, ["uu....",
                                            "uP....",
                                            "uPu...",
                                            "muPuuu",
                                            ".muPPu",
                                            "..mmmu"])
heads.MOUTH['lick3'] = _over(_SHUT, 3, 32, [".uu...",
                                            "uPPu..",
                                            "uPPu..",
                                            "uPu...",
                                            "uPu...",
                                            "uPu...",
                                            "muPuuu",
                                            ".muPPu",
                                            "..mmmu"])
# jaws round the biscuit: * = biscuit, or the inside of his mouth; + = biscuit, or nothing. His near lower lip covers
# the biscuit's lower edge
_JAW = {'shut': (7, 39, ["......ahi",
                         "+****MMMh",
                         "+***MMMhc",
                         "++azBzphc",
                         "+++aaaacc",
                         "+++____"]),
        'wide': (7, 39, ["......ahi",
                         "+*****MMh",
                         "+*****MMh",
                         "+*****Mhc",
                         "+****Mphc",
                         "++azBzphc",
                         "++aazBpqc",
                         "+++.aaaac"])}


def _with_biscuit(jaw, x, y, ang, low=99):
    """the biscuit held in his jaws, its middle at head px (x, y): it shows in front of his mouth and in the gap"""
    for k, rgb in zip('1234567', (B.INK, B.LIGHT, B.MID, B.BAKED, B.CARROT, B.CRUMB, B.INSIDE)):
        RG.C[k] = (*rgb, 255)
    letter = {RG.C[k][:3]: k for k in '1234567'}
    y0, w, h = 26, 30, 30
    grid = [['.'] * w for _ in range(h)]
    jx, jy, rows = _JAW[jaw]
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            grid[jy - y0 + j][jx + i] = ch
    img, c = B.biscuit_img(ang), B.SIZE // 2
    for yy, xx in zip(*np.nonzero(img[..., 3])):
        X, Y = xx - c + x, yy - c + y - y0
        if not (0 <= X < w and 0 <= Y < h) or Y + y0 > low:
            continue
        face = heads.BASE[Y + y0, X, 3] > 0 and Y + y0 <= 39                # his nose and upper lip stay in front
        if grid[Y][X] in '*+' or (grid[Y][X] == '.' and X < 10 and not face):
            grid[Y][X] = letter[tuple(int(q) for q in img[yy, xx, :3])]
    return (0, y0, [''.join(r).replace('*', 'M').replace('+', '_') for r in grid])


heads.MOUTH['b_out'] = _with_biscuit('shut', 10, 42, -6)            # just taken: most of it sticks out
heads.MOUTH['b_open'] = _with_biscuit('wide', 11, 43, -10)          # tossing it further in
heads.MOUTH['b_mid'] = _with_biscuit('shut', 14, 42, -4)
heads.MOUTH['b_midopen'] = _with_biscuit('wide', 14, 43, -4)
heads.MOUTH['b_in'] = _with_biscuit('shut', 17, 40, 0, low=42)
heads.MOUTH['b_inopen'] = _with_biscuit('wide', 17, 42, 0, low=45)


# ---------------------------------------------------------------- sitting, with a neck that follows his head
ANGLES = [-36, -24, -12, 0, 12, 24, 36, 48, 60]               # how far his nose is up from the resting sit, one per snack_look strip
LEVEL = 3                                                # ANGLES[LEVEL] = 0
SIT_AT = (36, 38)                                        # tricks.sit's head
TAIL_Y = 86.5                                            # his tail lies on the floor behind him


def neck(a):
    """where the back of his skull goes when his nose is `a` degrees up: back and a little up; down and forward"""
    if a >= 0:
        return a * .045, -a * .055
    return a * .06, -a * .14


def sit_sil(a, hdx, hdy, breath):
    """tricks.sit's outline; the nape and the throat go with the head, and the throat stretches when he looks up"""
    up = max(0.0, a) / 60
    out = []
    for i, (x, y) in enumerate(P.SIT_SIL):
        k = {0: 1.0, 1: .7, 2: .25, 20: 1.0, 19: .75, 18: .3}.get(i, 0.0)
        x, y = x + hdx * k, y + hdy * k
        if i in (18, 19, 20):                            # chest, throat, under his jaw
            x -= up * {18: .6, 19: 2.2, 20: 4.4}[i]
            y -= up * {18: 0, 19: .5, 20: 2.0}[i]
        if 2 <= i <= 5 or i in (16, 17):                 # breathing: his back and his chest swell by a pixel
            x += (breath * .8) if i <= 5 else -breath * .6
            y -= breath * .5 if i <= 5 else 0
        out.append((x, y))
    return out


def tail_layer(sweep, lift=0.0):
    """his tail on the floor behind him, sweeping: sweep -1 (toward us) to 1 (away); at both ends it points partly out of
    the picture, so it looks shorter"""
    ang = 74 - lift - 7 * (sweep > .3)
    f = 1 - .34 * abs(sweep)
    L = P.tail_layer((71, TAIL_Y), ang, hang=False)
    out = Layer(sep=True, rim=False)
    x0 = 70
    for x in range(x0, 96):
        src = x0 + int(round((x - x0) / f))
        if src < 96:
            out.rgba[:, x], out.mask[:, x], out.fixed[:, x] = L.rgba[:, src], L.mask[:, src], L.fixed[:, src]
    low = np.nonzero(out.mask.any(1))[0].max()
    if low > 91:                                         # never through the floor
        d = low - 91
        for q in ('rgba', 'mask', 'fixed'):
            v = getattr(out, q); w = np.zeros_like(v); w[:-d] = v[d:]; setattr(out, q, w)
    return out


def front_paw(L, near, lift):
    """a front leg on the floor, or shuffling: the paw up by `lift` px, folding at the wrist"""
    if near:
        if not lift:
            return P.front_leg(L, (38.5, 68), (38.5, 81), (42, 92), paw='big')
        P.front_leg(L, (38.2, 68), (37.2 - lift * .3, 80 - lift * .7), (41 - lift * .2, 92 - lift), paw='big')
    else:
        P.front_leg(L, (33, 67), (32 - lift * .3, 80 - lift * .7), (34.5 - lift * .2, 91 - lift), dark=True, paw='small')


def head_img(eyes, mouth, ear, far):
    return PT.head_img(eyes, mouth, ear, far) if far else A.head_img(eyes, mouth, ear)


def sit(a=0.0, eyes='open', mouth='closed', ear=0.0, far=0.0, reach=0.0, head=(0, 0), tail=(0.0, 0.0), breath=0, paws=(0, 0)):
    """reach: px his head goes toward where his nose points; paws: how far (near, far) front paw is off the floor"""
    ear += -4 - max(0.0, a) * .38                        # pricked, and still up when his nose points at the sky
    nx, ny = neck(a)
    th = math.radians(a + 8)
    nx, ny = nx + head[0] - reach * math.cos(th), ny + head[1] - reach * math.sin(th)
    farl = Layer(sep=True, side=True)
    front_paw(farl, False, paws[1])
    body = Layer(sep=True)
    body.shape(spline(sit_sil(a, nx, ny, breath)), 'coat', 7)
    body.shape(spline([(46, 51.5), (51, 55), (57, 61), (62.5, 67.5), (67.5, 74.5), (71.5, 81.5), (72, 86), (68, 82),
                       (63, 75), (57.5, 68), (51.5, 61.5), (46.5, 56)]), 'saddle', 8)
    nape = [(37.5, 40), (40.5, 44), (43.5, 49.5), (41, 51.5), (37.5, 48), (35.6, 43)]
    body.shape(spline([(x + nx * k, y + ny * k) for (x, y), k in zip(nape, (1, .7, .2, .1, .4, .9))]), 'saddle_dk', 11)
    chest = [(28.6, 54), (31, 50), (32, 56), (31.4, 63.5), (29.8, 66), (28.2, 61.5), (27.8, 57)]
    body.shape(spline([(x + min(0, nx) * k, y + ny * k) for (x, y), k in zip(chest, (.3, .6, .2, 0, 0, 0, .1))]), 'chest', 9)
    haunch = Layer(sep=True)
    haunch.shape(ell(61.5, 81.5, 11.6, 9.8), 'coat', 13)
    haunch.merge_poly([(65, 68), (76, 72), (76, 93), (63, 93)])
    tl = tail_layer(*tail)
    hind = Layer(sep=True, side=True)
    hind.paste(HPAW, HPAW_PIV, (55, 92))
    near = Layer(sep=True, side=True)
    front_paw(near, True, paws[0])
    near.merge_poly([(30, 54), (46, 54), (46, 70.2), (33, 70.2)])
    hd = A.head_layer(head_img(eyes, mouth, ear, far), (SIT_AT[0] + nx, SIT_AT[1] + ny), a)
    return compose([tl, farl, body, haunch, hind, near, hd])


# ---------------------------------------------------------------- standing, with his nose down on the floor
def low(s=1.0, dx=0.0, dy=0.0, dtilt=0.0, eyes='half', mouth='closed', tail=('hang', -24), bob=0.0):
    """feed.frame without the bowl"""
    return FD.frame(s, dx=dx, dy=dy, dtilt=dtilt, eyes=eyes, mouth=mouth, tail_=tail, bob=bob, bowl=False)


# ---------------------------------------------------------------- crumbs
FLOOR = 91                                               # the row crumbs lie on, next to his near paws
CRUMB_COLS = [B.MID, B.LIGHT, B.BAKED, B.MID, B.CARROT, B.LIGHT]


class Crumbs:
    """bits of biscuit falling out of his mouth: they drop, bounce once and lie on the floor"""

    def __init__(self, seed=5):
        self.rng, self.bits = np.random.default_rng(seed), []

    def burst(self, x, y, n):
        for i in range(n):
            r = self.rng
            self.bits.append(dict(x=x + r.uniform(-2, 3), y=y + r.uniform(-1, 1), vx=r.uniform(-1.5, .9), vy=r.uniform(-2.4, .3),
                                  c=CRUMB_COLS[r.integers(len(CRUMB_COLS))], w=2 if i % 3 == 0 else 1, hops=0, floor=FLOOR + int(r.integers(-2, 2))))

    def bite(self, i, pose):
        """crunch()'s frame i: crumbs fly if his teeth clamp down on it"""
        if i in BITES:
            self.burst(*mouth_at(pose['a'], head=pose.get('head', (0, 0)), q=(9, 43)), BITES[i])

    def step(self):
        for b in self.bits:
            if b['hops'] > 1:
                continue
            b['vy'] += 1.5
            b['x'] += b['vx']; b['y'] += b['vy']
            if b['y'] >= b['floor']:
                b['y'], b['hops'] = b['floor'], b['hops'] + 1
                b['vy'], b['vx'] = -.34 * b['vy'], b['vx'] * .5
            b['x'] = min(24.0, max(3.0, b['x']))         # in front of his paws, inside the frame

    def draw(self, im):
        out = im.copy()
        for b in self.bits:
            x, y = int(round(b['x'])), int(round(b['y']))
            for k in range(b['w']):
                if 0 <= x + k < 96 and 0 <= y < 96 and (out[y, x + k, 3] == 0 or y < 80):
                    out[y, x + k] = (*b['c'], 255)
        return out


def mouth_at(a, reach=0.0, head=(0, 0), q=(8, 42)):
    """a head-image point on the canvas, for sit()'s head"""
    import run as R
    nx, ny = neck(a)
    th = math.radians(a + 8)
    return R.head_map((SIT_AT[0] + nx + head[0] - reach * math.cos(th), SIT_AT[1] + ny + head[1] - reach * math.sin(th)), a)(q)


# ---------------------------------------------------------------- the clips
SWEEP8 = [(0.0, 3), (.9, 0), (0.0, 3), (-.9, 0)]                                       # 8 fps: two sweeps a second
SWEEP16 = [(0.0, 3), (.6, 1), (1.0, 0), (.6, 1), (0.0, 3), (-.6, 1), (-1.0, 0), (-.6, 1)]
N_LOOK = 24
LICKS = {10: 'lick1', 11: 'lick3', 12: 'lick2', 13: 'lick1'}


def _fold(p, dy, nh, a):
    return dict(pitch=p, dy=dy, nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((nh, 92), a), fh=((nh - 5, 91), a), h=(0, 2), tail=-40)


FOLD = [_fold(6, 2, 74, 12), _fold(14, 5, 72.5, 36), _fold(24, 7.5, 69, 62)]           # his hind end goes down, his front stays up
SHUFFLE = {16: (3, 0), 18: (0, 3), 20: (3, 0), 22: (0, 2)}                             # tippy taps: he can't wait


def look_loop(a):
    out = []
    for f in range(N_LOOK):
        j = f % 12
        paws = SHUFFLE.get(f, (0, 0))
        dy = -A.HEADUP[j] if f < 15 else (-1 if any(paws) else 0)
        out.append(sit(a, eyes={5: 'closed', 6: 'half', 12: 'half'}.get(f, 'open'), mouth=LICKS.get(f, 'closed'), head=(0, dy),
                       ear=3 if f in (11, 12) else 0, breath=A.BREATH[j] if f < 15 else 0, tail=SWEEP8[f % 4], paws=paws))
    return out


def sit_down():
    st = lambda **kw: stand_frame(**dict(dict(ear=-6), **kw))
    down = [dict(d, tail=t) for d, t in zip(FOLD, (-52, -46, -34))]
    out = [st(tail=('hang', -34)), st(eyes='up', head_dy=-1, tilt=4, tail=('hang', -48)),
           st(eyes='up', head_dy=-1, tilt=7, tail=('up', 56)), st(eyes='up', head_dy=-1, tilt=8, tail=('up', 40)),
           st(head_dy=-1, tilt=7, tail=('up', 58))]
    out += [Q.step(d, ear=-4, head_up=4) for d in down]
    out += [sit(5, head=(0, 2), tail=(.6, 2)), sit(8, head=(0, 1), tail=(1, 0)), sit(6, tail=(.6, 1)), sit(3, tail=(0, 3)),
            sit(0, tail=(-.6, 1)), sit(0, tail=(-.9, 0))]
    return out


def turn():
    """ends mirrored, sitting: the app flips his facing"""
    import packet as PK
    m = lambda im: im[:, ::-1].copy()
    out = [sit(4, eyes='half', head=(0, 1), tail=(.6, 1)), Q.step(FOLD[2], ear=-4), Q.step(FOLD[1], ear=-4)]
    out += [PK.render_one(k, dict(f, mouth='closed')) for k, f in PK.turn_frames()]
    out += [m(Q.step(dict(FOLD[1], tail=-46), ear=-4)), m(Q.step(dict(FOLD[2], tail=-34), ear=-4)),
            m(sit(4, head=(0, 2), tail=(.6, 2))), m(sit(6, head=(0, 1), tail=(1, 0))), m(sit(2, tail=(.6, 1)))]
    return out


TAKEN = 2                                                # snack_take's first frame with the biscuit in his mouth
BISCUIT_IN_HEAD = (10, 42)                               # the biscuit's middle in the head picture (mouth b_out)


def take_spec(a):
    out = [dict(a=a, mouth='bark', reach=1.5, ear=4), dict(a=a, mouth='yawn', reach=3, ear=10),
           dict(a=a, mouth='b_out', reach=3.2, ear=14, eyes='half'), dict(a=a, mouth='b_out', reach=1.8, ear=8)]
    return out + [dict(a=a * k, mouth='b_out', reach=r) for k, r in ((.72, 1), (.38, 0), (.12, 0), (0, 0))]


def take(a):
    return [sit(tail=SWEEP16[i % 8], **s) for i, s in enumerate(take_spec(a))]


def biscuit_point(a):
    """where the biscuit is on snack_take's TAKEN frame: (x, y, angle) in his 96 px frame"""
    x, y = mouth_at(a, reach=take_spec(a)[TAKEN]['reach'], q=BISCUIT_IN_HEAD)
    return round(x, 1), round(y, 1), round(a - 6)


NECK_AT, EYE_AT = (34, 46), (22, 38)                     # frame px, facing left: what his head turns about; his eye


def aim(x, y):
    """which snack_look strip looks at a biscuit at frame px (x, y), him facing left. The app does the same: far away he looks
    at it from his eye; within 50 px of his mouth he turns so that his mouth comes to it"""
    def deg(dy, dx):
        a = math.degrees(math.atan2(dy, dx))
        return a + 360 if a < -120 else a                # behind and below him counts as far up, not far down
    points = [biscuit_point(a)[:2] for a in ANGLES]
    mouths = [deg(NECK_AT[1] - py, NECK_AT[0] - px) for px, py in points]
    look, to_mouth = deg(EYE_AT[1] - y, EYE_AT[0] - x) + 4, deg(NECK_AT[1] - y, NECK_AT[0] - x)
    i = 0
    while i < len(ANGLES) - 2 and to_mouth > mouths[i + 1]:
        i += 1
    reach = ANGLES[i] + 12 * (to_mouth - mouths[i]) / (mouths[i + 1] - mouths[i])
    far = min(1.0, max(0.0, (math.hypot(x - points[LEVEL][0], y - points[LEVEL][1]) - 20) / 30))
    limit = lambda t: min(ANGLES[-1], max(ANGLES[0], t))
    return round((limit(look) * far + limit(reach) * (1 - far) - ANGLES[0]) / 12)


BITES = {10: 6, 15: 5, 20: 4, 26: 3, 32: 3, 38: 2, 44: 1}         # frame his teeth clamp down on -> crumbs


def crunch_spec():
    H = dict(eyes='half')
    s = [dict(a=0, mouth='b_out'), dict(a=2, mouth='b_out'), dict(a=3, mouth='b_out'), dict(a=1, mouth='b_out'),       # got it (0-3)
         dict(a=-7, mouth='b_out', head=(0, 1)), dict(a=-10, mouth='b_out', head=(0, 1)),                                 # tosses it in (4-9)
         dict(a=6, mouth='b_open', head=(0, -1)), dict(a=20, mouth='b_open', head=(0, -1)),
         dict(a=22, mouth='b_midopen', head=(0, -1), **H), dict(a=12, mouth='b_midopen', **H),
         dict(a=-2, mouth='b_mid', head=(0, 1), eyes='closed', ear=12), dict(a=-3, mouth='b_mid', eyes='closed', ear=9),   # CRUNCH (10)
         dict(a=2, mouth='b_midopen', ear=4, **H), dict(a=8, mouth='b_midopen', **H), dict(a=9, mouth='b_inopen', **H),
         dict(a=-3, mouth='b_in', head=(0, 1), eyes='closed', ear=12), dict(a=-3, mouth='b_in', eyes='closed', ear=9),     # CRUNCH (15)
         dict(a=2, mouth='b_in', ear=4, **H), dict(a=6, mouth='b_inopen', **H), dict(a=6, mouth='b_inopen', **H),
         dict(a=-3, mouth='closed', head=(0, 1), eyes='closed', ear=12), dict(a=-3, mouth='closed', eyes='closed', ear=8)]  # CRUNCH (20)
    # chews with his side teeth, his head tipping to one side and the other
    for k, (base, lean, wide) in enumerate([(3, 0, 1), (7, 1, 0), (2, 0, 1), (6, 1, 0)]):
        up = dict(head=(lean, 0), eyes='half' if k < 2 else 'open')
        s += [dict(a=base, mouth='chew', ear=4, **up), dict(a=base + 4, mouth='bark' if wide else 'chew', **up),
              dict(a=base + 5, mouth='bark' if wide else 'chew', **up), dict(a=base + 2, mouth='chew', ear=3, **up),
              dict(a=base - 4, mouth='closed', ear=12, head=(lean, 1), eyes='closed' if k % 2 == 0 else 'half'),
              dict(a=base - 4, mouth='closed', ear=8, head=(lean, 1), eyes='half')]
    s += [dict(a=6, mouth='closed'), dict(a=12, mouth='closed', head=(0, -1), **H), dict(a=16, mouth='closed', head=(-1, -1), eyes='closed'),   # gulp
          dict(a=16, mouth='closed', head=(-1, -1), eyes='closed'), dict(a=6, mouth='closed', head=(0, 1), eyes='closed'), dict(a=2, mouth='closed', **H)]
    s += [dict(a=2, mouth='lick1', **H), dict(a=4, mouth='lick2', **H), dict(a=5, mouth='lick3', eyes='closed', ear=4), dict(a=4, mouth='lick3', eyes='closed', ear=4),
          dict(a=3, mouth='lick2', **H), dict(a=2, mouth='lick1'), dict(a=2, mouth='closed'), dict(a=2, mouth='closed'),
          dict(a=2, mouth='lick1'), dict(a=4, mouth='lick3', **H), dict(a=3, mouth='lick3', **H), dict(a=2, mouth='lick1')]
    s += [dict(a=0, mouth='closed'), dict(a=-8, mouth='closed'), dict(a=-20, mouth='closed'), dict(a=-30, mouth='closed'),          # spots the crumbs
          dict(a=-34, mouth='closed', ear=-2), dict(a=-34, mouth='closed', ear=-2), dict(a=-33, mouth='closed'), dict(a=-33, mouth='closed')]
    return s


def crunch():
    cr, out = Crumbs(), []
    for i, d in enumerate(crunch_spec()):
        im = sit(tail=SWEEP16[i % 8], **d)
        cr.bite(i, d)
        out.append(cr.draw(im))
        cr.step()
    return out


def fallen():
    """the crumbs as crunch() leaves them on the floor"""
    cr = Crumbs()
    for i, d in enumerate(crunch_spec()):
        cr.bite(i, d)
        cr.step()
    return cr


WAG_UP = [44, 54, 62, 54]


def crumbs():
    """gets up, his nose goes to the floor, licks the crumbs up from front to back, and stands up to the idle rest frame"""
    cr = fallen()
    for _ in range(8):
        cr.step()
    lying = sorted(cr.bits, key=lambda b: b['x'])
    out = [Q.step(dict(d, tail=t, h=(d['h'][0] + 2, d['h'][1] - 10)), ear=-2) for d, t in zip(FOLD[::-1], (-34, -46, -56))]
    out += [low(.45, tail=('up', 90)), low(.8, dy=2, dtilt=4, tail=('up', 66))]
    sniff = [dict(dx=0, dy=6, dtilt=12), dict(dx=-1, dy=7, dtilt=14), dict(dx=-1, dy=6, dtilt=13)]
    out += [low(1, eyes='open', tail=('up', WAG_UP[i % 4]), **d) for i, d in enumerate(sniff)]
    first = len(out)
    lick = [('chew', 6, 13), ('tongue', 7, 16), ('lick1', 7, 18), ('closed', 6, 14)]
    n_lick = 5
    for k in range(n_lick):
        x = [-3, -2, 0, 1, 2][k]
        for i, (m, dy, t) in enumerate(lick):
            out.append(low(1, dx=x + (-.5 if i == 1 else 0), dy=dy, dtilt=t, mouth=m, eyes='half', tail=('up', WAG_UP[(k * 4 + i) % 4])))
    gone = {}                                             # crumb -> the frame his tongue takes it, from front to back
    for i, b in enumerate(lying):
        gone[id(b)] = first + 1 + 4 * min(n_lick - 1, i * n_lick // len(lying)) + (i % 2)
    out += [low(.85, dtilt=6, mouth='lick1', eyes='half', tail=('up', 60)), low(.55, mouth='lick3', eyes='half', tail=('up', 84)),
            low(.25, dtilt=2, mouth='lick2', eyes='open', tail=('hang', -56)), stand_frame(tilt=3, mouth='lick1', tail=('hang', -48)),
            stand_frame(tilt=4, head_dy=-1, mouth='tongue', tail=('hang', -36)), stand_frame(tilt=4, head_dy=-1, mouth='tongue', tail=('hang', -46), breath=1),
            stand_frame(tilt=3, head_dy=-1, mouth='tongue', tail=('hang', -36), breath=1), stand_frame(tilt=1, tail=('hang', -30)), A.idle_frame()]
    fr = []
    for i, im in enumerate(out):
        all_bits = cr.bits
        cr.bits = [b for b in all_bits if i < gone[id(b)]]
        fr.append(cr.draw(im)); cr.bits = all_bits
    return fr


def get_up():
    return [sit(4, head=(0, 1), tail=(.6, 1))] + [Q.step(d, ear=-2) for d in FOLD[::-1]] + [stand_frame(tail=('hang', -30)), A.idle_frame()]


CLIPS = dict(snack_sit=sit_down, snack_turn=turn, snack_crunch=crunch, snack_crumbs=crumbs, snack_up=get_up)
for _i, _a in enumerate(ANGLES):
    CLIPS[f'snack_look_{_i}'] = lambda a=_a: look_loop(a)
    CLIPS[f'snack_take_{_i}'] = lambda a=_a: take(a)
FPS = {name: 8 if name.startswith('snack_look') else 16 for name in CLIPS}
SOUNDS = {'snack_sit': [{'frame': 0, 'sound': 'ear_flick'}, {'frame': 2, 'sound': 'sniff'}],
          'snack_turn': [{'frame': f, 'sound': 'step'} for f in (3, 5, 7)],
          'snack_crunch': [{'frame': f, 'sound': 'crunch'} for f in BITES],
          'snack_crumbs': [{'frame': 5, 'sound': 'sniff'}]}
