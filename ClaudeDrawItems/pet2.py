"""Two more petting variants, for picking one at random with pet.py's stroke. Same format: 96x96, facing left,
16 fps, the mini hand (hand.py) and the hearts drawn into the strips. Every set starts on the idle rest frame and its
end clip finishes on it; each start leads into its loop, each loop loops, and each end follows its loop's last frame.

pat_start   10  the hand comes down over his head; he looks up at it, ears going back; first pat on frame 4
pat_loop    24  three quick pats on top of his head (0.5 s each): the hand drops, presses, lifts. On each pat his
                head dips a pixel, his eyes squeeze shut and his ears are pushed flat, then spring back; happy
                squint between pats, tongue out, fast wag. A heart pops on every pat.
pat_end     10  the hand lifts away; he looks up after it and settles to the idle rest frame

belly_start 24  he lies down front end first (elbows to the floor, forearms forward, then the hind end folds
                under), lies a moment, rolls over onto his back (his legs swing out of sight, then up), settles with
                his forelegs folded and paws flopped, hind legs bent and up, tan belly showing, head upside down on
                the floor with his mouth open; the hand comes down and starts scratching on frame 18
belly_loop  24  belly scratches (the hand jiggles back and forth and wanders along his belly), his eyes shut, front
                paws flopped and bobbing, tail sweeping the floor, and his near hind leg kicks (the scratch reflex)
                for most of the loop. Hearts pop out of his belly.
belly_end   18  the hand lifts away; he rolls back over, lies a moment, gets up front end first, gives a head shake
                and ends on the idle rest frame
"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import anim as A
import fall as F
import feed                                             # registers the 'chew' mouth
import pet as P
from rig import rotsprite
from hand import HAND

LIFE = P.LIFE
SPAWNS = {2: 0, 10: 1, 18: 2}                           # loop frame -> place; the place-2 heart is still up on
                                                        # loop frame 0, so each start pops it 6 frames before


def heart_pos(places, i, age):
    (x, y), drift = places[i]
    rise = 1.45 * age - 0.03 * age * age
    return x + drift * age + 1.0 * math.sin(age * 0.75 + i), y - rise


def hearts(canvas, places, alive):
    out = canvas.copy()
    for i, age in alive:
        if 0 <= age < LIFE:
            P.draw_heart(out, *heart_pos(places, i, age), P.SIZE_BY_AGE[age])
    return out


def loop_alive(f):
    return [(i, (f - s) % 24) for s, i in SPAWNS.items() if (f - s) % 24 < LIFE]


# ================================================================ pats
PAT_PLACES = [((10, 28), -0.35), ((42, 26), 0.2), ((55, 37), 0.35)]
PAT_X = 25                                               # palm over the top of his skull
PAT_AIR = [7, 4, 0, 0, 2, 4, 6, 8]                       # one pat, 8 frames
PAT_PRESS = [0, 0, 1, 2, 0, 0, 0, 0]
PAT_EAR = [34, 38, 52, 58, 46, 40, 36, 34]
PAT_WAG = [-30, -46, -58, -46]                           # a fast, happy wag (4 Hz)


def pat_dog(k, f, eyes=None):
    j = (f // 2) % 12
    contact = PAT_AIR[k] == 0
    return P.dog(breath=A.BREATH[j], head_dy=(1 if contact else 0) - A.HEADUP[j],
                 eyes=eyes or ('closed' if contact else 'half'), mouth='tongue', ear=PAT_EAR[k], far=60,
                 tail=('hang', PAT_WAG[f % 4]))


def pat_hand(im, k):
    if PAT_AIR[k]:
        out, _ = P.hand_at(im, PAT_X, -3, air=PAT_AIR[k], press=0)
    else:
        out, _ = P.hand_at(im, PAT_X, -3, press=PAT_PRESS[k])
    return out


def pat_loop():
    return [hearts(pat_hand(pat_dog(f % 8, f), f % 8), PAT_PLACES, loop_alive(f)) for f in range(24)]


def pat_start():
    frames = []
    looks = [  # eyes, near ear, far ear, tail, hand palm height above his head (None: on him, pat frame k)
        ('open', 0, 0, ('hang', -24), 24), ('up', 14, 20, ('hang', -30), 16), ('up', 26, 40, ('hang', -40), 10),
        ('half', 34, 55, ('hang', -50), 4)]
    for i, (eyes, ear, far, tail, air) in enumerate(looks):
        im = P.dog(eyes=eyes, mouth='closed' if i < 2 else 'tongue', ear=ear, far=far, tail=tail)
        im, _ = P.hand_at(im, PAT_X, -3, air=air, press=0)
        frames.append(im)
    for i, k in enumerate([2, 3, 4, 5, 6, 7]):          # first pat on frame 4, then up for the loop's first
        im = pat_hand(pat_dog(k, 20 + i), k)
        frames.append(hearts(im, PAT_PLACES, [(2, i)]))
    return frames


def pat_end():
    spec = [  # eyes, mouth, near ear, far ear, tilt, head dy, tail, palm height above his head (None: gone)
        ('half', 'tongue', 30, 50, 2, 0, ('hang', -40), 12), ('half', 'tongue', 24, 40, 4, 0, ('hang', -46), 18),
        ('up', 'tongue', 16, 28, 7, -1, ('hang', -40), 25), ('up', 'tongue', 10, 16, 8, -1, ('hang', -34), 33),
        ('up', 'tongue', 5, 6, 7, -1, ('hang', -30), None), ('open', 'tongue', 2, 0, 5, -1, ('hang', -28), None),
        ('open', 'tongue', 0, 0, 3, 0, ('hang', -27), None), ('open', 'closed', 0, 0, 2, 0, ('hang', -26), None),
        ('open', 'closed', 0, 0, 1, 0, ('hang', -25), None), ('open', 'closed', 0, 0, 0, 0, ('hang', -24), None)]
    frames = []
    for i, (eyes, mouth, ear, far, tilt, hdy, tail, air) in enumerate(spec):
        im = P.dog(eyes=eyes, mouth=mouth, ear=ear, far=far, tilt=tilt, head_dy=hdy, tail=tail)
        if air is not None:
            im, _ = P.hand_at(im, PAT_X + i, -3 + 2 * i, air=air, press=0)
        if i <= 5:
            im = hearts(im, PAT_PLACES, [(2, 6 + i)])
        frames.append(im)
    return frames


# ================================================================ belly rub
# sleep.py's lying rig, so his neck runs smoothly into his head all the way over. On his back = a frame drawn the right
# way up with his legs tucked and a light belly, flipped top to bottom; FLIP_C puts his back and his head on the floor
# in every belly frame, so nothing jumps when the legs or the tail move.

FLIP_C = 135
BELLY_PLACES = [((52, 54), 0.15), ((34, 56), -0.3), ((70, 50), 0.35)]
BELLY = [(64, 69.5), (60, 66.5), (57, 65), (50, 66.4), (44, 68.8), (37, 70.6), (33, 68), (36, 64.5),
         (42, 62.5), (49, 61.5), (56, 60.8), (61, 62.5), (65, 66)]       # his tan underside, chest to groin


def upside(img):
    out = np.zeros_like(img)
    for y in range(img.shape[0]):
        src = FLIP_C - y
        if 0 <= src < img.shape[0]:
            out[y] = img[src]
    return out


def back_pose(kick=(0.0, 0.0, 0.0), paws=0.0, tail=78.0, eyes='closed', mouth='bark', flail=0.0, legs=True):
    """him on his back: forelegs folded over his chest with the paws flopped, hind legs bent and up, tan belly,
    head upside down on the floor with his mouth open. kick: near hind paw offset and turn (the scratch reflex);
    paws: front paws bob (px); tail: on the floor behind him; flail: legs thrown about as he lands on his back"""
    kx, ky, ka = kick
    s = math.sin(flail * 2.1)
    return upside(S.rig(dy=-1, nf=((32 + 2 * flail, 81 - paws - 2 * abs(flail)), 80 + 12 * s, 2),
                        ff=((27 - flail, 80 + paws * 0.5), 80 - 10 * s, 2),
                        nh=((70 + kx + 2 * flail, 83 + ky), 60 + ka), fh=((66 - flail, 81), 65 - 6 * s),
                        head=dict(eyes=eyes, mouth=mouth, ear=30, tilt=-10, dx=-2, dy=20), tail=('up', tail),
                        u=1.0, legs=legs, belly=True))


# lying down: front end first (elbows to the floor, forearms forward), then the hind end folds under
DOWN = [
    dict(pitch=-4, dy=1, nf=((40, 92), 0, 1), ff=((34.5, 91), 0, 0.8), nh=((75, 92), 1), fh=((70, 91), 1), h=(1, -4), tail=-40),
    dict(pitch=-9, dy=4, nf=((37, 91), -5, 2.5), ff=((32.5, 90), -4, 2.5), nh=((75, 92), 3), fh=((70, 91), 3), h=(3, -7), tail=-44),
    dict(pitch=-13, dy=8, nf=((33, 91), -8, 3), ff=((29.5, 90), -6, 3), nh=((75, 92), 6), fh=((70, 91), 6), h=(4, -8), tail=-40),
    dict(pitch=-12, dy=12, nf=((29, 91), -5, 1), ff=((26, 90), -5, 1), nh=((72, 92), 35), fh=((67, 91), 35), h=(5, -6), tail=-30),
    dict(pitch=-6, dy=16, nf=((24, 91), 0, 0), ff=((21, 90), 0, 0), nh=((67, 91), 65), fh=((63, 90), 65), h=(8, -4), tail=-10),
    dict(pitch=-3, dy=18, nf=((22, 91), 0, 0), ff=((19, 90), 0, 0), nh=((64, 90), 76), fh=((60, 89), 76), h=(13, -2), tail=20),
]
# getting up: front end first, then the hind legs
UP = [
    dict(pitch=10, dy=12, nf=((37, 92), 0, 0), ff=((32, 91), 0, 0), nh=((65, 91), 75), fh=((61, 90), 75), h=(-1, 2), tail=-10),
    dict(pitch=6, dy=7, nf=((40, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((71, 92), 35), fh=((66, 91), 35), h=(-1, 2), tail=-30),
    dict(pitch=2, dy=2, nf=((41.5, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((74, 92), 8), fh=((69, 91), 8), h=(0, 1), tail=-36),
]


def step(d, eyes='open', ear=10, head_up=0):
    hdy, tilt = d['h']
    return F.frame(pitch=d['pitch'], dy=d['dy'], nf=d['nf'], ff=d['ff'], nh=d['nh'], fh=d['fh'],
                   head=dict(eyes=eyes, ear=ear, tilt=tilt + head_up, dy=hdy - head_up * 0.3), tail=('hang', d['tail']))


# lying down for a roll, 5 frames, then sleep.rest_pose: the pose (between sleep.DOWN_KEYS), how much of the smooth lying
# neck, the tail sinking to the floor
FOLD = [(0.5, 0.15, -38), (1, 0.4, -42), (2, 0.65, -46), (3, 0.85, -50), (4, 1.0, -54)]


def fold(i, ear=6):
    at, u, tail = FOLD[i]
    a = min(int(at), len(S.DOWN_KEYS) - 2)
    pitch, dy, k, nf, ff, nh, fh, hdy, tilt, _ = (S.lerp(p, q, at - a) for p, q in zip(S.DOWN_KEYS[a], S.DOWN_KEYS[a + 1]))
    return S.rig(pitch=pitch, dy=dy, nf=nf, ff=ff, nh=nh, fh=fh, k=k, u=u, tail=('hang', tail),
                 head=dict(ear=ear, tilt=tilt, dy=hdy))


def on_side(ear):
    """half way over: his back toward us, legs out of sight"""
    d = S.LYING
    return squash(S.rig(pitch=d['pitch'], dy=d['dy'], k=S.FLAT, legs=False, tail=('hang', S.TAIL),
                        head=dict(ear=ear, tilt=2, dy=7)), 0.82)


def squash(img, s):
    """a roll frame: the picture squashed to s of its height, standing on the floor (half way over he shows his
    back or his belly, which are about 0.6 of his depth). His outline stays closed: where the squash skips the
    outline's row, the edge pixel takes the outline's colour"""
    out = np.zeros_like(img)
    op = img[..., 3] > 0
    rows = [int(round(92 - (92 - y) / s)) for y in range(93)]
    for y, src in enumerate(rows):
        if 0 <= src < 93:
            out[y] = img[src]
    for up in (-1, 1):                                                  # top edges, then bottom edges
        for y, src in enumerate(rows):
            nxt = rows[y + up] if 0 <= y + up < 93 else src + 2 * up
            for x in range(96):
                if 0 <= src < 93 and op[src, x] and not (0 <= nxt < 93 and op[nxt, x]):
                    r = src
                    while 0 <= r + up < 93 and r + up != nxt and op[r + up, x]:
                        r += up
                    out[y, x] = img[r, x]
    return out


KICK = [(0, 0, 0), (-3, 2, 8), (-5, 4, 14), (-2, 1, 6)]             # pedalling up into the air, 4 frames
KICKING = range(2, 18)
SCRATCH = [0, 2, 0, -2]                                             # the hand jiggles 4 times a second
WANDER = [52, 52, 53, 54, 55, 56, 57, 57, 56, 55, 54, 53, 52, 51, 50, 49, 48, 48, 49, 50, 51, 51, 52, 52]
TAIL_SWEEP = [78, 81, 83, 84, 83, 81, 78, 75, 73, 72, 73, 75]            # his tail sweeps the floor behind him


def belly_hand(im, cx, air=0):
    """palm on his belly between the legs (only the belly under the palm's middle decides the height)"""
    img, pv = rotsprite(HAND, P.HAND_PIV, -8)
    ox = int(round(cx - pv[0]))
    alpha = im[..., 3] > 0
    tops = [np.nonzero(alpha[30:, X])[0] for X in range(int(cx) - 3, int(cx) + 4)]
    top = min(t[0] + 30 for t in tops if len(t))
    oy = int(round(top + 1 - (pv[1]))) - air
    out = im.copy()
    for y in range(img.shape[0]):
        for x in range(img.shape[1]):
            Y, X = oy + y, ox + x
            if img[y, x, 3] and 0 <= Y < 96 and 0 <= X < 96:
                out[Y, X] = img[y, x]
    return out


def belly_frame(f):
    """loop frame f"""
    kick = KICK[f % 4] if f in KICKING else (0, 0, 0)
    im = back_pose(kick=kick, paws=1 if f % 6 < 3 else 0, tail=TAIL_SWEEP[f % 12])
    return belly_hand(im, WANDER[f] + SCRATCH[f % 4])


def belly_loop():
    return [hearts(belly_frame(f), BELLY_PLACES, loop_alive(f)) for f in range(24)]


def belly_start():
    """24 frames: lies down (0-6), a beat (7-8), rolls onto his back (9-11), settles (12-14), the hand comes down
    (15-17) and starts scratching on frame 18"""
    frames = [P.dog(ear=8, tail=('hang', -40))]                      # the idle rig: no jump from idle
    frames += [fold(i, ear=8 + 3 * i) for i in range(5)] + [S.rest_pose(ear=22)]
    frames += [S.rest_pose(eyes='half', ear=24), S.rest_pose(ear=26, hdy=7, tilt=2)]
    frames.append(on_side(26))                                                  # over onto his side...
    frames.append(squash(back_pose(legs=False, eyes='open', tail=74), 0.62))    # ...and his back
    frames.append(squash(back_pose(flail=1.0, eyes='open', tail=74), 0.82))     # legs swing up
    frames += [back_pose(flail=0.7, eyes='open', tail=78), back_pose(flail=-0.3, eyes='open', tail=82),
               back_pose(flail=0.1, eyes='half', tail=80)]
    for air in (24, 15, 6):                                          # the hand comes down
        frames.append(belly_hand(back_pose(eyes='half', tail=78), 52, air=air))
    for i in range(6):                                               # contact on frame 18, scratching: the
        f = 18 + i                                                   # last 6 loop frames' hand, legs and tail
        kick = KICK[f % 4] if i >= 3 else (0, 0, 0)
        im = back_pose(kick=kick, paws=1 if f % 6 < 3 else 0, tail=TAIL_SWEEP[f % 12])
        im = belly_hand(im, WANDER[f] + SCRATCH[f % 4])
        frames.append(hearts(im, BELLY_PLACES, [(2, i)]))
    return frames


def belly_end():
    """18 frames: the hand lifts away (0-3), he rolls back over (5-7), lies a moment, gets up front first (10-12),
    shakes his head and ends on the idle rest frame"""
    frames = []
    for i, air in enumerate([5, 11, 19, 28]):
        im = back_pose(tail=TAIL_SWEEP[i], eyes='half' if i < 2 else 'open')
        frames.append(hearts(belly_hand(im, 52 + i, air=air), BELLY_PLACES, [(2, 6 + i)]))
    frames.append(hearts(back_pose(flail=0.4, eyes='open', tail=80), BELLY_PLACES, [(2, 10)]))
    frames.append(hearts(squash(back_pose(flail=-0.6, eyes='open', tail=76), 0.82), BELLY_PLACES, [(2, 11)]))
    frames.append(squash(back_pose(legs=False, eyes='open', tail=74), 0.62))
    frames += [on_side(20), S.rest_pose(ear=16, hdy=7, tilt=2), S.rest_pose(ear=10)]
    frames += S.get_up_frames()
    for spec in F.land_frames()[4:]:                                 # stretch, head shake, idle
        frames.append(A.idle_frame() if spec is None else F.frame(**spec))
    return frames


def clips():
    return {'pat_start': pat_start(), 'pat_loop': pat_loop(), 'pat_end': pat_end(),
            'belly_start': belly_start(), 'belly_loop': belly_loop(), 'belly_end': belly_end()}


SOUNDS = {'pat_start': [{'frame': 4, 'sound': 'hm', 'chance': 0.5}],
          'pat_end': [{'frame': 6, 'sound': 'sigh'}],
          'belly_start': [{'frame': 10, 'sound': 'land'}, {'frame': 18, 'sound': 'hm', 'chance': 0.5}],
          'belly_end': [{'frame': 14, 'sound': 'ear_flap'}]}


import sleep as S                                       # last: sleep.py builds on DOWN, UP and BELLY above
