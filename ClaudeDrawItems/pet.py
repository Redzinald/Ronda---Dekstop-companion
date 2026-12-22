"""Petting: a mini hand comes down and strokes Ronda's head and neck, he leans into it with his eyes shut and his ears
laid back, his tail going, and little hearts pop out and float up. 96x96, facing left, paws on row 92, 16 fps.
The hand and the hearts are drawn into the strips (in front of him), so the app plays them like any other clip.

pet_start  10 frames  the hand appears above his head and comes down; he looks up at it, his ears go back, and as
                      it touches his forehead (frame 4) his eyes close, his tongue comes out and the first heart pops.
                      The hand settles with a small rub.
pet_loop   24 frames  two strokes (0.75 s each): the hand slides from his forehead over his head and down his neck,
                      lifts and comes back. His nose comes up into the stroke, the near ear is pressed flat as the
                      hand goes over it, slow happy wag, breathing. A heart pops every 6 frames (lifetime 12), at
                      four places round his head and back. Loops seamlessly.
pet_end    10 frames  the hand lifts away and is gone; he opens his eyes and looks up after it ("more?"), his ears
                      come up, the last heart floats off, and he settles to the exact idle rest frame.

pet_cursor_start / pet_cursor_loop / pet_cursor_end  (8 / 24 / 10 frames)  the same, with no hand drawn, for petting
                      with the real cursor: he looks up at it, shuts his eyes, lays his ears back, pushes his head up
                      into the petting and lets it sink once a loop, tongue out, slow wag, hearts.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import anim as A
import base
from rig import rotsprite
from hand import HAND, PALM

# ---------------------------------------------------------------- his far ear can lie back too (the near ear
# already turns with `ear`); laid back it goes behind his skull
FAR_EAR = [(5.5, 23.5), (5.5, 17.5), (8.5, 17.5), (12, 20.5), (14.5, 22.5), (13.5, 23.5)]
FAR_PIV = (10.5, 23.5)
_HEAD_IMG = A.head_img


def head_img(eyes='open', mouth='closed', ear=0.0, far=0.0):
    img = _HEAD_IMG(eyes, mouth, ear)
    if not far:
        return img
    m = A._poly_mask(FAR_EAR, img.shape[:2]) & (img[..., 3] > 0)
    e = img.copy(); e[~m] = 0
    out = img.copy(); out[m] = 0
    r, pv = rotsprite(e, FAR_PIV, far)
    ox, oy = int(round(FAR_PIV[0] - pv[0])), int(round(FAR_PIV[1] - pv[1]))
    hole = out[..., 3] == 0
    for y in range(r.shape[0]):
        for x in range(r.shape[1]):
            Y, X = oy + y, ox + x
            if r[y, x, 3] and 0 <= Y < out.shape[0] and 0 <= X < out.shape[1] and hole[Y, X]:
                out[Y, X] = r[y, x]
    return out


def dog(far=0.0, **kw):
    """base.stand_frame with the far ear laid back by `far` degrees"""
    A.head_img = lambda eyes, mouth, ear: head_img(eyes, mouth, ear, far)
    try:
        return base.stand_frame(**kw)
    finally:
        A.head_img = _HEAD_IMG


# ---------------------------------------------------------------- the hand
HAND_PIV = (8.0, 8.5)                  # middle of the palm's underside: the point that strokes him
_PALM_IMG = np.zeros_like(HAND); _PALM_IMG[PALM] = 255


def hand_at(canvas, cx, ang, air=0, press=1):
    """draw the hand on `canvas` with its palm point over frame x `cx`, turned `ang` degrees clockwise, resting on
    his outline (the palm sinks `press` px into his fur) or `air` px above it; returns the palm point"""
    img, pv = rotsprite(HAND, HAND_PIV, ang)
    palm, _ = rotsprite(_PALM_IMG, HAND_PIV, ang)
    ox = int(round(cx - pv[0]))
    alpha = canvas[..., 3] > 0
    oy = None
    for c in range(palm.shape[1]):
        X = ox + c
        rows = np.nonzero(palm[:, c, 3])[0]
        if not len(rows) or not 0 <= X < canvas.shape[1]:
            continue
        col = np.nonzero(alpha[20:, X])[0]
        if not len(col):
            continue
        need = (col[0] + 20) - rows.max() - 1 + press
        oy = need if oy is None else min(oy, need)
    oy = (oy if oy is not None else 30) - air
    out = canvas.copy()
    for y in range(img.shape[0]):
        for x in range(img.shape[1]):
            Y, X = oy + y, ox + x
            if img[y, x, 3] and 0 <= Y < out.shape[0] and 0 <= X < out.shape[1]:
                out[Y, X] = img[y, x]
    return out, (ox + pv[0], oy + pv[1])


def hand_free(canvas, cx, cy, ang=0):
    """the hand with its palm point at (cx, cy), not touching him (coming in or going away)"""
    img, pv = rotsprite(HAND, HAND_PIV, ang)
    ox, oy = int(round(cx - pv[0])), int(round(cy - pv[1]))
    out = canvas.copy()
    for y in range(img.shape[0]):
        for x in range(img.shape[1]):
            Y, X = oy + y, ox + x
            if img[y, x, 3] and 0 <= Y < out.shape[0] and 0 <= X < out.shape[1]:
                out[Y, X] = img[y, x]
    return out


# ---------------------------------------------------------------- hearts
HC = {'O': (59, 13, 22, 255), 'h': (255, 255, 255, 255), 'l': (255, 138, 152, 255), 'm': (224, 72, 90, 255),
      'd': (181, 47, 66, 255)}
HEARTS = {
    'full': [".OO.OO.",
             "OhlOmmO",
             "OlmmmmO",
             "OmmmmdO",
             ".OmmdO.",
             "..OdO..",
             "...O..."],
    'mid': [".O.O.",
            "OlOmO",
            "OmmdO",
            ".OdO.",
            "..O.."],
    'tiny': ["m.m",
             "mmm",
             ".m."],
}
LIFE = 12
SIZE_BY_AGE = ['tiny', 'mid'] + ['full'] * 8 + ['mid', 'tiny']
# where they pop out (centre, frame px) and which way they drift: in front of his face, above his neck, above his
# forehead, above his back
SPAWN = [((8, 30), -0.35), ((53, 38), 0.3), ((13, 25), -0.25), ((60, 40), 0.35)]


def heart_pos(spawn, age):
    (x, y), drift = SPAWN[spawn]
    rise = 1.45 * age - 0.03 * age * age
    sway = 1.0 * np.sin(age * 0.75 + spawn)
    return x + drift * age + sway, y - rise


def draw_heart(canvas, cx, cy, size):
    rows = HEARTS[size]
    h, w = len(rows), len(rows[0])
    ox, oy = int(round(cx - w / 2)), int(round(cy - h / 2))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            Y, X = oy + y, ox + x
            if ch in HC and 0 <= Y < canvas.shape[0] and 0 <= X < canvas.shape[1]:
                canvas[Y, X] = HC[ch]


def hearts(canvas, alive):
    """alive: [(spawn index, age)]"""
    out = canvas.copy()
    for s, age in alive:
        if 0 <= age < LIFE:
            draw_heart(out, *heart_pos(s, age), SIZE_BY_AGE[age])
    return out


# ---------------------------------------------------------------- the clips
EARS_ON = dict(ear=45, far=75)
WAG = [-30, -36, -44, -50, -54, -50, -44, -36]           # a slow, low, happy wag (2 Hz at 16 fps)
# one stroke, 12 frames: palm x (forehead to the back of his skull and the top of his neck), hand angle (the
# fingers follow his brow down at the front, the wrist drops over the back of his head), air gap on the way back,
# his head tilt (his nose comes up into the stroke)
STROKE_X = [20, 21, 23, 26, 29, 32, 35, 37, 36, 31, 25, 21]
STROKE_ANG = [-4, -2, 0, 2, 5, 9, 15, 22, 18, 8, 0, -3]
STROKE_AIR = [0, 0, 0, 0, 0, 0, 0, 0, 2, 4, 4, 2]
STROKE_TILT = [1, 1, 2, 3, 4, 5, 6, 6, 5, 4, 3, 2]
LOOP_SPAWNS = {0: 0, 6: 1, 12: 2, 18: 3}                 # loop frame -> spawn place


def near_ear(x):
    """the near ear is pressed flat while the palm goes over it"""
    return 62 if 25 <= x <= 33 else 52 if 23 <= x <= 35 else 45


def loop_hearts(f):
    """hearts alive on loop frame f (a heart spawned at loop frame s lives 12 frames, also across the loop's end)"""
    out = []
    for s, place in LOOP_SPAWNS.items():
        age = (f - s) % 24
        if age < LIFE:
            out.append((place, age))
    return out


def loop_frames():
    frames = []
    for f in range(24):
        k = f % 12
        j = (f // 2) % 12
        im = dog(breath=A.BREATH[j], head_dy=-A.HEADUP[j], tilt=STROKE_TILT[k], eyes='closed', mouth='tongue',
                 ear=near_ear(STROKE_X[k]), far=EARS_ON['far'], tail=('hang', WAG[f % 8]))
        if STROKE_AIR[k]:
            im, _ = hand_at(im, STROKE_X[k], STROKE_ANG[k], air=STROKE_AIR[k], press=0)
        else:
            im, _ = hand_at(im, STROKE_X[k], STROKE_ANG[k])
        frames.append(hearts(im, loop_hearts(f)))
    return frames


def start_frames():
    """10 frames; the hand touches on frame 4, where the heart that loop frame 0 still shows pops (place 3)"""
    spec = [  # eyes, mouth, near ear, far ear, tilt, head dy, tail, hand: ('air', cx, cy) or ('on', cx, ang)
        ('open', 'closed', 0, 0, 0, 0, ('hang', -24), ('air', 22, 12)),
        ('up', 'closed', 12, 20, 2, 0, ('hang', -26), ('air', 21, 19)),
        ('up', 'closed', 26, 40, 3, 0, ('hang', -32), ('air', 20, 24)),
        ('half', 'closed', 38, 60, 1, 1, ('hang', -40), ('air', 20, 27)),
        ('closed', 'tongue', 45, 75, 0, 1, ('hang', -48), ('on', 20, 0)),
        ('closed', 'tongue', 48, 75, 1, 0, ('hang', -54), ('on', 19, 0)),
        ('closed', 'tongue', 45, 75, 2, 0, ('hang', -50), ('on', 20, 0)),
        ('closed', 'tongue', 45, 75, 2, 0, ('hang', -44), ('on', 21, -2)),
        ('closed', 'tongue', 45, 75, 1, 0, ('hang', -36), ('on', 20, -4)),
        ('closed', 'tongue', 45, 75, 1, 0, ('hang', -30), ('on', 20, -4)),
    ]
    frames = []
    for i, (eyes, mouth, ear, far, tilt, hdy, tail, hand) in enumerate(spec):
        im = dog(eyes=eyes, mouth=mouth, ear=ear, far=far, tilt=tilt, head_dy=hdy, tail=tail)
        if hand[0] == 'air':
            im = hand_free(im, hand[1], hand[2], 0)
        else:
            im, _ = hand_at(im, hand[1], hand[2])
        if i >= 4:
            im = hearts(im, [(3, i - 4)])
        frames.append(im)
    return frames


def end_frames():
    """10 frames after loop frame 23; the heart from loop frame 18 (place 3) finishes on frames 0-5"""
    spec = [  # eyes, mouth, near ear, far ear, tilt, head dy, tail, hand palm (cx, cy) or None, breath
        ('closed', 'tongue', 42, 70, 3, 0, ('hang', -30), (24, 23), 0),
        ('half', 'tongue', 34, 55, 5, 0, ('hang', -36), (26, 17), 0),
        ('up', 'tongue', 22, 35, 7, -1, ('hang', -42), (28, 10), 0),
        ('up', 'tongue', 12, 18, 8, -1, ('hang', -46), (30, 2), 0),
        ('up', 'tongue', 6, 8, 8, -1, ('hang', -42), None, 1),
        ('open', 'tongue', 2, 0, 6, -1, ('hang', -36), None, 1),
        ('open', 'tongue', 0, 0, 4, 0, ('hang', -32), None, 1),
        ('open', 'closed', 0, 0, 2, 0, ('hang', -28), None, 0),
        ('open', 'closed', 0, 0, 1, 0, ('hang', -26), None, 0),
        ('open', 'closed', 0, 0, 0, 0, ('hang', -24), None, 0),
    ]
    frames = []
    for i, (eyes, mouth, ear, far, tilt, hdy, tail, hand, br) in enumerate(spec):
        im = dog(eyes=eyes, mouth=mouth, ear=ear, far=far, tilt=tilt, head_dy=hdy - (1 if br else 0) * 0,
                 tail=tail, breath=br)
        if hand:
            im = hand_free(im, hand[0], hand[1], 6 - 2 * i)
        if i <= 5:
            im = hearts(im, [(3, 6 + i)])
        frames.append(im)
    return frames


# ---------------------------------------------------------------- petted by the cursor: no hand drawn
# The same reaction without the hand, for petting with the real cursor (the normal cursor; nothing is swapped). Nothing
# follows a drawn hand's path: he leans his head up into the petting and lets it sink back once a loop, whatever
# the cursor does. Hearts as in pet_loop.
C_TILT = [1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 6, 6, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1]
C_EAR = [45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 55, 55, 55, 54, 53, 52, 51, 50, 49, 48, 47, 46, 45]


def cursor_loop():
    frames = []
    for f in range(24):
        j = (f // 2) % 12
        im = dog(breath=A.BREATH[j], head_dy=-A.HEADUP[j], tilt=C_TILT[f], eyes='closed', mouth='tongue',
                 ear=C_EAR[f], far=EARS_ON['far'], tail=('hang', WAG[f % 8]))
        frames.append(hearts(im, loop_hearts(f)))
    return frames


def cursor_start():
    """8 frames from the idle rest frame: he looks up at the cursor, his eyes close and his ears go back; the first
    heart pops on frame 2 (the one loop frame 0 still shows)"""
    spec = [  # eyes, mouth, near ear, far ear, tilt, tail
        ('open', 'closed', 0, 0, 0, -24), ('up', 'closed', 15, 25, 2, -30), ('half', 'tongue', 30, 50, 2, -40),
        ('closed', 'tongue', 40, 70, 1, -50), ('closed', 'tongue', 45, 75, 1, -54), ('closed', 'tongue', 45, 75, 1, -50),
        ('closed', 'tongue', 45, 75, 1, -44), ('closed', 'tongue', 45, 75, 1, -36)]
    frames = []
    for i, (eyes, mouth, ear, far, tilt, tail) in enumerate(spec):
        im = dog(eyes=eyes, mouth=mouth, ear=ear, far=far, tilt=tilt, tail=('hang', tail))
        frames.append(hearts(im, [(3, i - 2)]) if i >= 2 else im)
    return frames


def cursor_end():
    """10 frames after loop frame 23: he opens his eyes and looks up for more, his ears come up, the last heart
    floats off, and he settles to the exact idle rest frame"""
    spec = [  # eyes, mouth, near ear, far ear, tilt, head dy, tail
        ('closed', 'tongue', 42, 70, 2, 0, -30), ('half', 'tongue', 34, 55, 4, 0, -36), ('up', 'tongue', 22, 35, 6, -1, -40),
        ('up', 'tongue', 12, 18, 7, -1, -42), ('up', 'tongue', 6, 8, 7, -1, -40), ('open', 'tongue', 2, 0, 5, -1, -36),
        ('open', 'tongue', 0, 0, 4, 0, -32), ('open', 'closed', 0, 0, 2, 0, -28), ('open', 'closed', 0, 0, 1, 0, -26),
        ('open', 'closed', 0, 0, 0, 0, -24)]
    frames = []
    for i, (eyes, mouth, ear, far, tilt, hdy, tail) in enumerate(spec):
        im = dog(eyes=eyes, mouth=mouth, ear=ear, far=far, tilt=tilt, head_dy=hdy, tail=('hang', tail))
        frames.append(hearts(im, [(3, 6 + i)]) if i <= 5 else im)
    return frames


def clips():
    return {'pet_start': start_frames(), 'pet_loop': loop_frames(), 'pet_end': end_frames(),
            'pet_cursor_start': cursor_start(), 'pet_cursor_loop': cursor_loop(), 'pet_cursor_end': cursor_end()}


SOUNDS = {'pet_start': [{'frame': 4, 'sound': 'hm', 'chance': 0.5}],
          'pet_end': [{'frame': 6, 'sound': 'sigh'}],
          'pet_cursor_start': [{'frame': 2, 'sound': 'hm', 'chance': 0.5}],
          'pet_cursor_end': [{'frame': 6, 'sound': 'sigh'}]}
