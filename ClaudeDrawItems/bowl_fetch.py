"""Ronda is hungry: he goes off the screen, comes back with his empty bowl in his mouth and puts it down in front of him.
96x96 frames, facing left, paws on row 92, all 16 fps. The bowl is a separate prop in two layers (back, Ronda, front), as in
feed.py; tilted pictures of it come from bowl_turn.py.

    bowl_hungry     from the idle rest frame: looks at the empty spot on the floor, sniffs it, licks his lips, looks up
                    with an idea (then start_walk and walk_loop, the clips he already has, until he's off the screen)
    bowl_walk_loop  walks with the bowl hanging from his jaws by its rim; loops, 2 px a frame (every planted paw stays put)
    bowl_walk_stop  pulls up; the bowl swings on and hangs still
    bowl_put_down   lowers it till its far edge touches the floor, lets go, it drops flat and rocks;
                    ends on the idle rest frame with the bowl exactly where eat_start wants it (bowlX 5)
    bowl_ask_look   waits at it: turns to you with his head on one side, licks his lips
    bowl_ask_paw    waits at it: sniffs inside and scrapes in it with his paw, twice
    bowl_pick_up    takes the near rim in his teeth, tips the bowl up and lifts it into the carrying pose
    bowl_walk_start sets off with it (then bowl_walk_loop)
    bowl_fill       you feed him: food pours into the bowl he brought (then eat_start with the full bowl)
All but the walking ones start and end on the idle rest frame or the carrying pose. export_bowl_fetch.py puts them in the app."""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import heads
import anim as A
import poses3 as P
import poses5 as P5
import walk as W
import fall as F
import sleep as S
import look as L
import bowl as B
import feed as FD
import bowl_turn as BT
import base as BS
import tricks as T
from dog import Layer, compose, spline

# ---------------------------------------------------------------- mouths
# the rim is behind his upper lip and front teeth; the lower jaw is on its far side, so only the corner of it shows
heads.MOUTH['grip'] = (7, 39, ["......ahi", ".azMMMMhh", "______ahc", "_____aac_", "___"])
# the tongue comes out over his lip, then up over his nose
heads.MOUTH['lick1'] = (7, 39, ["......adi", "PPuBzzzpp", ".Paaaaacc", "_______", "___"])
heads.MOUTH['lick2'] = (5, 34, ["........", "........", "........", "PP......", "PPu.....", "_PPu....adi", "__PPBzzzzpp", "____aaaaacc", "_________", "_____"])
GRIP_SRC = (11, 40)                                              # where the rim is, in the head picture
PHI, ELEV = -60, 30                                              # how the bowl hangs from his mouth
FLOOR = 92
BOWL_X = FD.BOWL_AT[0]                                           # where he eats from it
FOOT_X = BOWL_X + B.CX - BT.RB                                   # its foot's far edge: it tips over this


ease = lambda t: t * t * (3 - 2 * t)


def mix(a, b, t):
    if b is None:
        return a
    if isinstance(a, tuple):
        if isinstance(b, tuple) and len(a) == len(b) and a[0] == b[0] or not isinstance(a[0], str):
            return tuple(mix(p, q, t) for p, q in zip(a, b))
        return a
    if isinstance(a, (int, float)) and isinstance(b, (int, float)) and not isinstance(a, bool):
        return a + (b - a) * t
    return a


# ---------------------------------------------------------------- his neck, part way down
def neck_line(s, bob=0.0):
    """feed.sil without its two lumps between standing and eating: a hump behind his head and a bulge under his throat"""
    sil = FD.sil(s, 0.0)
    w = 1 - ease(min(1.0, max(0.0, (s - 0.6) / 0.4)))
    hx, hy = FD.head_pose(s)[0][0] - A.HEAD_AT[0], FD.head_pose(s)[0][1] - A.HEAD_AT[1]
    for i, k in ((20, 0.1), (21, 0.45), (22, 0.8), (23, 0.95)):
        x, y = P.STAND_SIL[i]
        sil[i] = mix(sil[i], (x + hx * k, y + hy * k), w)
    b = w * min(1.0, s / 0.2)
    x2, y2 = sil[2]
    p2 = (x2 + 0.8, y2 + 0.9)
    p1 = ((sil[0][0] + p2[0]) / 2 - 0.6, (sil[0][1] + p2[1]) / 2 + 0.7)
    sil[1], sil[2] = mix(sil[1], p1, b), mix(sil[2], p2, b)
    return [(x, y - bob if y <= 56 else y) for x, y in sil]


def body_layer(s, bob=0.0):
    """feed.body_layer on neck_line"""
    if s == 0:
        return FD.body_layer(s, bob)
    w = 1 - ease(min(1.0, max(0.0, (s - 0.6) / 0.4)))
    hx, hy = FD.head_pose(s)[0][0] - A.HEAD_AT[0], FD.head_pose(s)[0][1] - A.HEAD_AT[1]
    B_ = Layer(sep=True)
    B_.shape(spline(neck_line(s, bob)), 'coat', 7)
    sad = [(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5), (56, 51.6), (50, 50.6)]
    B_.shape(spline([(x, y - bob) for x, y in sad]), 'saddle', 8)
    B_.shape(spline([(40, 69.6), (50, 65.6), (57, 64.4), (60, 65.6), (52, 67.6), (44, 69.4)]), 'coat_dk', 10)
    nape_i = [(33.5, 42.5), (36.5, 40.5), (39.5, 44.5), (41, 48.5), (38.5, 49.5), (35, 47.5)]
    nape_e = [(32, 60), (36.5, 52.4), (41.5, 48.2), (42.5, 51.5), (38, 55.5), (34, 61.5)]
    nape = []
    for a, e, k in zip(nape_i, nape_e, (1, 0.8, 0.4, 0.2, 0.4, 0.9)):
        x, y = mix(FD.neck_pt(a, e, s), (a[0] + hx * k, a[1] + hy * k + 1.2 * min(1.0, s / 0.2)), w)
        nape.append((x, y - bob))
    B_.shape(spline(nape), 'saddle_dk', 11)
    chest_i = [(26, 54), (28.4, 50.5), (29.4, 56), (29, 64), (27.6, 67), (25.8, 62), (25.4, 57)]
    chest_e = [(25.4, 60), (27.4, 58.4), (28.6, 62), (28.4, 66), (27, 67.6), (25.4, 64), (25.4, 61)]
    B_.shape(spline([mix(a, b, s) for a, b in zip(chest_i, chest_e)]), 'chest', 9)
    B_.lower = s                                                  # clothes/dress.py asks for it, as on feed.body_layer
    return B_


# ---------------------------------------------------------------- the dog
def dog(s=0.0, dx=0.0, dy=0.0, dtilt=0.0, eyes='open', mouth='closed', ear=0.0, tail=('hang', -24), bob=0.0, legs=None,
        nf=None, face=None, sway=0):
    """feed.frame's dog (s: how far his neck is lowered, 0 standing to 1 eating) with ears, a free near paw
    (nf = elbow, wrist, heel, angle) and his head turning to you (face = ('side', how far) or ('front', degrees left to turn))"""
    if face is not None:
        kind, q = face
        hx, hy = (round(2.4 * q / 0.5), dy) if kind == 'side' else (L.NECK[0], L.NECK[1] + dy)
        lay = L.body_layers(round(bob), hx, hy, 0)
        lay[0] = BS.tail_of(tail[0], tail[1], round(bob), sway)
        if kind == 'side':                                       # the side head with its muzzle foreshortened
            hd = A.head_layer(L.ST.build(q, eyes, mouth, ear), (A.HEAD_AT[0] + hx, A.HEAD_AT[1] + round(dy)), 0.0)
        else:                                                     # face-on, turned q degrees; dtilt: his head on one side
            hd = Layer(sep=False, rim=False)
            hd.paste(L.HT.build(q, mouth, eyes, L.WIDTH), L.HT.ANCHOR, (L.CHIN[0] + round(dx), L.CHIN[1] + round(dy)), dtilt)
        return compose(lay + [hd])
    up = lambda p: (p[0], p[1] - bob)
    layers = [BS.tail_of(tail[0], tail[1], bob, sway)]
    far, nhl, nfl = Layer(sep=True, side=True), Layer(sep=True, side=True), Layer(sep=True, side=True)
    if legs is None:
        P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
        P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
        P.hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
        if nf is None:
            P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
        else:
            T.raised_leg(nfl, *nf)
    else:
        at = (0, -int(round(bob)))
        W.front_leg_w(far, up(W.FF_ELBOW), (legs['ff'][0], W.GROUND['ff']), legs['ff'][1], at, dark=True, paw='small')
        W.hind_leg_w(far, up(W.FH_STIFLE), up(W.FH_BACK), (legs['fh'][0], W.GROUND['fh']), legs['fh'][1], W.NEUTRAL['fh'], at, dark=True)
        W.hind_leg_w(nhl, up(W.NH_STIFLE), up(W.NH_BACK), (legs['nh'][0], W.GROUND['nh']), legs['nh'][1], W.NEUTRAL['nh'], at)
        W.front_leg_w(nfl, up(W.NF_ELBOW), (legs['nf'][0], W.GROUND['nf']), legs['nf'][1], at, paw='big')
    nhl.merge_poly([(62, 58 - bob), (79, 55 - bob), (79, 64 - bob), (70, 66.5 - bob), (63, 66.5 - bob)])
    nfl.merge_poly([(28, 56 - bob), (46, 56 - bob), (46, 70.2 - bob), (28, 70.2 - bob)])
    at, tilt = head_at(s, dx, dy, dtilt, bob)
    layers += [far, body_layer(s, bob), nhl, nfl, A.head_layer(A.head_img(eyes, mouth, ear), at, tilt, pivot='neck')]
    return compose(layers)


def head_at(s=0.0, dx=0.0, dy=0.0, dtilt=0.0, bob=0.0, **_):
    return FD.head_pose(s, dx, dy - bob, dtilt)


# ---------------------------------------------------------------- the bowl
def low(phi, elev):
    """its lowest row without the outline: like bowl.py's bowl it stands with that row on the floor, outline cut off"""
    b, f = BT.picture(phi, elev)
    solid = lambda p: (p[..., 3] > 0) & (p[..., :3] != np.array(B.PAL['out'])).any(-1)
    return int(np.nonzero((solid(b) | solid(f)).any(1))[0].max()) - BT.C


def bowl_layers(bowl, pose):
    """[(back, front), x, y] of the picture's top left corner in his frame.
    ('floor', x)              standing on the floor, bowl.py's own pictures
    ('held', swing, elev)     hanging from his jaws, turned with his head, swing degrees more
    ('fill', frame)           standing there while food pours into it
    ('tip', phi, elev, x, up) on the floor on its foot's edge at x (phi < 0: the far edge, phi > 0: the near one), up px off it"""
    if bowl is None:
        return None
    if bowl[0] == 'floor':
        return (B.back_img([]), B.front_img()), round(bowl[1]), FLOOR - (B.H - 1)
    if bowl[0] == 'fill':
        return fill_picture(bowl[1]), BOWL_X, FLOOR - (B.H - 1) - POUR_TOP
    if bowl[0] == 'held':
        at, tilt = head_at(**pose)
        gx, gy = P5.head_point(GRIP_SRC, at, tilt, 'neck')
        phi, elev = PHI + (tilt - CARRY_TILT) * 0.6 + bowl[1], bowl[2]
        return BT.picture(phi, elev), math.floor(gx + 0.5) - BT.C, math.floor(gy + 0.5) - BT.C
    _, phi, elev, x, up = bowl
    ex, _ = BT.point((-BT.RB if phi <= 0 else BT.RB, 0, 0), phi, elev)
    return BT.picture(phi, elev), round(x - ex) - BT.C, FLOOR - low(phi, elev) - round(up) - BT.C


def held_low(bowl, pose):
    """the lowest row of the bowl while he holds it"""
    (b, f), x, y = bowl_layers(bowl, pose)
    return y + int(np.nonzero(((b[..., 3] > 0) | (f[..., 3] > 0)).any(1))[0].max())


# ---------------------------------------------------------------- moving
REST = dict(s=0.0, dx=0.0, dy=0.0, dtilt=0.0, eyes='open', mouth='closed', ear=0.0, tail=('hang', -24), bob=0.0, nf=None, face=None, bowl=None)
# his near paw at the bowl: just off the floor, folded under the elbow, over the rim, on the bottom of the bowl (elbow, wrist, heel, angle)
PAW = dict(off=((38.5, 68.0), (38.0, 79.5), (41.0, 90.0), -3.0), fold=((38.5, 68.0), (34.0, 76.0), (35.0, 83.5), -24.0),
           over=((38.0, 67.5), (32.0, 73.5), (28.5, 79.5), -30.0), on=((38.0, 68.0), (32.5, 75.0), (28.0, 82.5), -8.0),
           back=((38.5, 68.0), (33.5, 76.0), (30.5, 82.5), -14.0))


def tween(keys, n, smooth=True):
    ks, full, cur = sorted(keys), {}, dict(REST)
    for k in ks:
        cur = dict(cur, **keys[k]); full[k] = cur
    out = []
    for f in range(n):
        a = max(k for k in ks if k <= f)
        b = min((k for k in ks if k > f), default=a)
        t = (f - a) / (b - a) if b > a else 0.0
        t = ease(t) if smooth else t
        out.append({q: mix(v, full[b][q], t) for q, v in full[a].items()})
    return out


def draw(f):
    """(his picture, the bowl's layers) of one pose"""
    f = dict(f)
    bowl = f.pop('bowl', None)
    move = f.pop('move', 0)
    img = dog(**f)
    return img, bowl_layers(bowl, f), move


# ---------------------------------------------------------------- carrying it
CARRY = dict(s=0.2, dx=1.5, dy=0.5, dtilt=11.0, mouth='grip')     # neck low and reaching forward, as he carries his bone
CARRY_TILT = FD.head_pose(CARRY['s'], dtilt=CARRY['dtilt'])[1]
SWING = [3 * math.sin(2 * math.pi * (2 * k - 3) / W.N) for k in range(W.N)]          # twice a stride, a beat behind his steps
HELD = ('held', 0.0, float(ELEV))


def step3(v, q=1.5):
    return q * round(v / q)                                       # a few set angles, so its edge doesn't crawl


def walk_loop():
    out = []
    for k in range(W.N):
        f = dict(REST, **CARRY)
        f.update(legs=W.loop_legs(2 * math.pi * k / W.N), bob=W.BOB[k], tail=('up', W.TAILW[k]), bowl=('held', step3(SWING[k]), float(ELEV)), move=2)
        f['dy'] = CARRY['dy'] - W.HEAD[k]
        f.pop('nf')
        out.append(f)
    return out


def walk_stop():
    st = W.stop_frames()
    swing = [2, 5, 8, 9, 7, 2, -3, -5]                            # he stops, it swings on, then back
    out = []
    for i, (q, w) in enumerate(zip(st, swing)):
        f = dict(REST, **CARRY)
        f.pop('nf')
        f.update(legs=q['legs'], bob=q.get('bob', 0), tail=q['tail'], bowl=('held', float(w), float(ELEV)), move=W.MOVE['stop_walk'][i])
        out.append(f)
    return out


HOLD = dict(CARRY, tail=('hang', -36), bowl=HELD)


# ---------------------------------------------------------------- putting it down
DOWN = dict(s=0.77, dx=-1.5, dy=1.5, dtilt=20.0)                  # its far edge rests on the floor
LETS_GO = 18
TIP = [-60, -57, -49, -35, -14, 0]                                # it tips over its foot's edge, faster and faster
ROCK = [6, 8, 5, 0, -4, -4, 0, 3, 2, 0]                           # and rocks flat


def tipping(phi):
    if not phi:
        return ('floor', BOWL_X)
    return ('tip', float(phi), 15 + 11 * (max(0, -phi) / 60) ** 0.7, FOOT_X if phi < 0 else FOOT_X + 2 * BT.RB, 0.0)


def put_down():
    go, n = LETS_GO, LETS_GO + 28
    keys = {0: dict(HOLD, bowl=('held', -3.0, 30.0)),
            2: dict(bowl=('held', 0.0, 30.0)),
            5: dict(dy=-0.5, dtilt=13.0, tail=('hang', -42)),          # a breath, then down
            15: dict(DOWN, bowl=('held', 6.0, 26.0), tail=('hang', -50)),
            go: dict(DOWN, mouth='chew', bowl=None),                     # lets go
            go + 2: dict(s=0.70, dx=-0.5, dy=0.0, dtilt=22.0, tail=('hang', -46)),
            go + 5: dict(s=0.42, dx=0.0, dtilt=8.0, mouth='closed', ear=-12.0, eyes='half'),     # clonk: he pulls back
            go + 7: dict(s=0.36, dtilt=5.0, ear=-6.0, eyes='open'),
            go + 11: dict(s=0.40, dtilt=0.0, ear=6.0),                   # watches it rock
            go + 16: dict(s=0.42, dtilt=-2.0, ear=0.0, tail=('hang', -36)),
            go + 24: dict(s=0.0, dtilt=0.0, tail=('hang', -26)),
            n - 1: dict(REST)}
    out = tween(keys, n)
    for i, phi in zip(range(go, n), TIP + ROCK + [0] * n):
        out[i]['bowl'] = tipping(phi) if i > go else ('tip', -60.0, 26.0, FOOT_X, 0.0)
    return out


# ---------------------------------------------------------------- picking it up again and setting off
def on_rim(phi, elev, s, dtilt):
    """head offsets that keep his jaws on the near rim while the bowl tips over its foot's far edge"""
    (_, _), x, y = bowl_layers(('tip', phi, elev, FOOT_X, 0.0) if phi else ('floor', BOWL_X), {})
    if phi:
        gx, gy = x + BT.C, y + BT.C
    else:
        gx, gy = BOWL_X + 2 * B.CX - 1.5, FLOOR - B.H + 1 + B.RIM_C        # the near end of the standing bowl's rim
    at, tilt = head_at(s=s, dtilt=dtilt)
    hx, hy = P5.head_point(GRIP_SRC, at, tilt, 'neck')
    return gx - hx, gy - hy


BITES, LIFTS = 11, 19                                             # his teeth close on the rim; the bowl leaves the floor


def pick_up():
    n = 32
    keys = {0: dict(REST), 1: dict(REST),
            6: dict(s=0.62, dtilt=2.0, tail=('hang', -30)),
            9: dict(s=0.97, dtilt=2.0, mouth='chew', eyes='half', tail=('hang', -36)),
            BITES: dict(s=0.99, dtilt=0.0, mouth='grip'),
            LIFTS: dict(DOWN, eyes='open', tail=('hang', -50)),
            n - 3: dict(HOLD, dy=-0.5, dtilt=13.0, tail=('hang', -42)), n - 1: dict(HOLD)}
    out = tween(keys, n)
    dx1, dy1 = on_rim(0, 15.0, 0.99, 0.0)
    for f in range(n):
        q = out[f]
        if f < BITES:
            q['bowl'] = ('floor', BOWL_X)
            t = ease(max(0.0, (f - 6) / (BITES - 6)))
            q['dx'], q['dy'] = dx1 * t, dy1 * t
        elif f <= LIFTS:                                          # he pulls the near rim up, the bowl tips onto its far edge
            t = (f - BITES) / (LIFTS - BITES)
            phi = -60.0 * ease(t)
            elev = 15 + 11 * (-phi / 60) ** 0.7
            q['bowl'] = ('tip', phi, elev, FOOT_X, 0.0) if phi < -0.5 else ('floor', BOWL_X)
            q['dx'], q['dy'] = on_rim(phi if phi < -0.5 else 0, elev, q['s'], q['dtilt'])
        else:
            t = ease((f - LIFTS) / (n - 1 - LIFTS))
            q['bowl'] = ('held', 6.0 * (1 - t), 26.0 + 4.0 * t)
            if f < n - 3:                                         # from where the bowl left the floor into the carrying pose
                u = ease((f - LIFTS) / (n - 3 - LIFTS))
                x0, y0 = on_rim(-60.0, 26.0, DOWN['s'], DOWN['dtilt'])
                q['dx'], q['dy'] = mix(x0, HOLD['dx'], u), mix(y0, -0.5, u)
    return out


def walk_start():
    out = []
    for i, (q, w) in enumerate(zip(W.start_frames(), (-1, -4, -6, -6, -4, -3))):        # the bowl hangs back as he sets off
        f = dict(REST, **CARRY)
        f.pop('nf')
        f.update(legs=q['legs'], bob=q.get('bob', 0), tail=q['tail'], bowl=('held', float(w), float(ELEV)), move=W.MOVE['start_walk'][i])
        out.append(f)
    return out


# ---------------------------------------------------------------- hungry: the idea
def hungry():
    n = 40
    keys = {0: dict(REST),
            3: dict(s=0.10, dtilt=-2.0, tail=('hang', -28)),
            9: dict(s=0.62, dx=-0.5, dtilt=2.0, tail=('hang', -32)),             # where his bowl always stands: nothing there
            11: dict(s=0.66, dx=-1.0, dtilt=0.0), 13: dict(s=0.62, dx=-1.0, dtilt=3.0), 15: dict(s=0.66, dx=-1.5, dtilt=0.0),
            17: dict(s=0.62, dx=-1.5, dtilt=3.0), 19: dict(s=0.64, dx=-1.0, dtilt=1.0),
            27: dict(s=0.0, dx=0.0, dtilt=3.0, tail=('hang', -34)),
            33: dict(dtilt=3.0, tail=('hang', -40)),
            35: dict(dtilt=0.0, dy=-1.0, ear=12.0, tail=('hang', -46)), 37: dict(ear=6.0, dy=-1.0, tail=('hang', -40)),
            n - 1: dict(REST)}
    out = tween(keys, n)
    for f, m in ((26, 'lick1'), (27, 'lick1'), (28, 'lick2'), (29, 'lick2'), (30, 'lick2'), (31, 'lick1'), (32, 'lick1')):
        out[f]['mouth'] = m
    return out


# ---------------------------------------------------------------- waiting at it
def wag(out, slow=False):
    """a low, hopeful wag; the bowl on the floor. Starts and ends on the idle rest frame"""
    n = len(out)
    for f, q in enumerate(out):
        env = min(1.0, f / 10, (n - 1 - f) / 10)
        q['tail'] = ('hang', -24 - env * (12 - 9 * math.cos(2 * math.pi * f / 8)))
        q['bowl'] = ('floor', BOWL_X)
    return out


def ask_look():
    """turns to you, puts his head on one side, blinks, licks his lips, turns back"""
    n = 57
    out = tween({0: dict(REST), n - 1: dict(REST)}, n)
    turn = {3: ('side', 0.22), 4: ('side', 0.22), 5: ('side', 0.42), 6: ('front', 20), 7: ('front', 9)}
    turn.update({f: ('front', 0) for f in range(8, 49)})
    turn.update({49: ('front', 9), 50: ('front', 20), 51: ('side', 0.42), 52: ('side', 0.22), 53: ('side', 0.22), 54: ('side', 0.08)})
    lean = tween({0: dict(dtilt=0.0), 14: dict(dtilt=0.0), 18: dict(dtilt=9.0), 30: dict(dtilt=9.0), 34: dict(dtilt=0.0), 48: dict(dtilt=0.0)}, 49)
    for f, v in turn.items():
        out[f].update(face=v, dy=-1.0 if f < 48 else 0.0)
        if v == ('front', 0):
            out[f].update(dtilt=3.0 * round(lean[f]['dtilt'] / 3.0))
        out[f]['bob'] = 1.0 if f % 24 in range(6, 18) else 0.0
    for f in range(36, 44):
        out[f]['mouth'] = 'tongue'
    for f, e in ((22, 'half'), (23, 'closed'), (24, 'half')):
        out[f]['eyes'] = e
    return wag(out)


SCRAPES = (37, 45)


def ask_paw():
    """looks into the bowl and sniffs, scrapes in it with his paw, twice, and looks up again"""
    n, sniff, tap = 78, 9, SCRAPES[0]
    keys = {0: dict(REST), 1: dict(REST),
            sniff: dict(s=0.52, dx=-1.0, dtilt=-3.0), sniff + 3: dict(s=0.57, dtilt=-6.0), sniff + 6: dict(s=0.52, dtilt=-2.0),
            sniff + 9: dict(s=0.57, dtilt=-6.0), sniff + 12: dict(s=0.52, dtilt=-2.0), sniff + 16: dict(s=0.50, dx=-0.5, dtilt=-2.0),
            tap - 7: dict(s=0.38, dx=0.0, dtilt=0.0, nf=PAW['off']), tap - 5: dict(s=0.33, nf=PAW['fold']),
            tap - 2: dict(s=0.28, dtilt=3.0, nf=PAW['over']),                                  # paw up and over the rim
            tap: dict(s=0.33, dtilt=0.0, nf=PAW['on']), tap + 3: dict(s=0.33, nf=PAW['back']),     # down on the bottom, a scrape
            tap + 6: dict(s=0.29, dtilt=2.0, nf=PAW['over']),
            tap + 8: dict(s=0.34, dtilt=0.0, nf=PAW['on']), tap + 11: dict(nf=PAW['back']),        # and again
            tap + 14: dict(s=0.33, nf=PAW['fold']), tap + 16: dict(s=0.36, nf=PAW['off']), tap + 17: dict(nf=None),
            tap + 20: dict(s=0.38, dtilt=-1.0),
            tap + 28: dict(s=0.0, dx=0.0, dtilt=0.0), n - 1: dict(REST)}
    out = wag(tween(keys, n))
    for f, q in enumerate(out):
        if not tap - 7 <= f <= tap + 16:
            q['nf'] = None
    for t, rock in ((tap, (3, 5, 5, 3, 0, -3, 0)), (tap + 8, (3, 5, 6, 4, 0, -4, -3, 0, 2, 0))):       # the rim gives under his paw
        for i, phi in enumerate(rock):
            out[t + i]['bowl'] = tipping(phi)
    return out


# ---------------------------------------------------------------- fed: food pours into the bowl he brought
POUR = range(3, 21)                                               # frames on which a handful starts to fall
FALL_V, FALL_G = 9.0, 5.4                                         # px a frame, px a frame squared, as everything he drops


def kibble():
    """[(frame it starts, x, size, colour)]: kibble falling behind his head into the bowl"""
    rnd = np.random.RandomState(7)
    out = []
    for f in POUR:
        for _ in range(3 if f % 2 else 2):
            out.append((f + rnd.uniform(0, 1), int(round(rnd.normal(B.CX, 3.0))), rnd.choice([1, 2, 2]), rnd.choice(['kib', 'kib', 'kib_lt', 'kib_dk'])))
    return out


KIBBLE = kibble()
POUR_TOP = 72                                                     # px above the bowl picture's top where the kibble appears


def food_level(f):
    """0 empty to 1 full at frame f: it rises as the kibble lands"""
    land = 5
    return ease(min(1.0, max(0.0, (f - POUR[0] - land) / (len(POUR) + 1))))


def fill_picture(f):
    """(back, front) of the standing bowl with the food that's in it and the kibble in the air, POUR_TOP rows taller"""
    t = food_level(f)
    if t >= 1:
        food = B.FOOD
    else:                                                         # fills from the floor up, a little higher in the middle
        rank = sorted(B.FOOD, key=lambda p: -(p[1] - 0.10 * abs(p[0] - B.CX)))
        food = rank[:round(t * len(rank))]
    back = np.zeros((POUR_TOP + B.H, B.W, 4), np.uint8)
    front = np.zeros_like(back)
    back[POUR_TOP:] = B.back_img(food)
    front[POUR_TOP:] = B.front_img()
    top = {x: min([y for q, y in food if q == x], default=B.RIM_C + 1) for x in range(B.W)}
    for f0, x, size, col in KIBBLE:
        a = f - f0
        if a < 0:
            continue
        y = FALL_V * a + FALL_G * a * a / 2
        if y >= POUR_TOP + top.get(x, B.RIM_C) - 1:
            continue
        for j in range(size):
            for i in range(size):
                Y, X = int(y) + j, x + i
                if 0 <= Y < back.shape[0] and 0 <= X < B.W and Y < POUR_TOP + 6:
                    back[Y, X] = (*B.PAL['kib_dk' if j == size - 1 and size > 1 and col == 'kib' else col], 255)
    return back, front


def fill():
    n = 32
    keys = {0: dict(REST), 3: dict(eyes='up', ear=10.0, dy=-1.0, tail=('hang', -44)), 5: dict(eyes='up', ear=4.0, dx=1.0),
            8: dict(s=0.16, dx=2.0, dy=0.0, dtilt=1.0, eyes='open', ear=0.0),
            13: dict(s=0.32, dx=2.0, dtilt=-4.0), 22: dict(s=0.32, dx=2.0, dtilt=-4.0),
            26: dict(s=0.22, dx=1.0, dtilt=0.0, mouth='chew'), n - 2: dict(s=0.0, dx=0.0, dtilt=0.0, mouth='closed'), n - 1: dict(REST)}
    out = tween(keys, n)
    for f, q in enumerate(out):
        env = min(1.0, f / 5, (n - 1 - f) / 5)
        q['tail'] = ('hang', -24 - env * (18 - 12 * math.cos(2 * math.pi * f / 6)))        # a quicker, wider wag
        q['bowl'] = ('fill', f)
    for f in (15, 16, 20, 21):
        out[f]['mouth'] = 'lick1'
    for f in (17, 18, 19):
        out[f]['mouth'] = 'lick2'
    return out


# ---------------------------------------------------------------- preview helpers
def flat(fr, pad=40):
    """one picture with his frame starting at x = pad: bowl back, Ronda, bowl front"""
    img, bowl, _ = fr
    o = np.zeros((96, 96 + pad, 4), np.uint8)

    def put(p, x, y):
        for Y, X in zip(*np.nonzero(p[..., 3])):
            if 0 <= Y + y <= FLOOR + (p is img) and 0 <= X + x + pad < o.shape[1]:
                o[Y + y, X + x + pad] = p[Y, X]
    if bowl:
        put(bowl[0][0], bowl[1], bowl[2])
    put(img, 0, 0)
    if bowl:
        put(bowl[0][1], bowl[1], bowl[2])
    return o


# ---------------------------------------------------------------- all clips
SEQ = {'bowl_hungry': hungry, 'bowl_walk_start': walk_start, 'bowl_walk_loop': walk_loop, 'bowl_walk_stop': walk_stop, 'bowl_put_down': put_down,
       'bowl_ask_look': ask_look, 'bowl_ask_paw': ask_paw, 'bowl_pick_up': pick_up, 'bowl_fill': fill}
LOOPING = {'bowl_walk_loop'}
FPS = 16
CLACK = LETS_GO + len(TIP) - 1                                    # the bowl lands flat
SOUNDS = {'bowl_hungry': [{'frame': 9, 'sound': 'sniff'}],
          'bowl_walk_start': [{'frame': 4, 'sound': 'step'}],
          'bowl_walk_loop': [{'frame': 1, 'sound': 'step'}, {'frame': 9, 'sound': 'step'}],
          'bowl_walk_stop': [{'frame': 5, 'sound': 'step'}],
          'bowl_put_down': [{'frame': CLACK, 'sound': 'bowl'}],
          'bowl_ask_paw': [{'frame': 9, 'sound': 'sniff', 'chance': 0.5}, {'frame': SCRAPES[0], 'sound': 'step'}, {'frame': SCRAPES[1], 'sound': 'step'}],
          'bowl_fill': [{'frame': POUR[0] + 5, 'sound': 'bowl'}]}


def clips():
    """{name: [(his picture, the bowl's (back, front), x, y or None, px he moves)]}"""
    return {n: [draw(f) for f in fn()] for n, fn in SEQ.items()}


def dogs(name):
    """only him, for the clothes (clothes/allclips.py)"""
    return [dog(**{k: v for k, v in f.items() if k not in ('bowl', 'move')}) for f in SEQ[name]()]


CLIPS = {n: (lambda n=n: dogs(n)) for n in SEQ}
