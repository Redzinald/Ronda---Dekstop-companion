"""Ronda v0.3 poses. Canvas 96x96, facing left, near paws' sole row = 92, far paws = 91.

Proportions (standing): withers 44px high, body (point of chest -> buttock) 49px (10:9),
chest depth 24px down to the elbow, legs 7px wide (+outline), cat feet from the reference.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
from dog import (Layer, compose, spline, capsule, ell, rasterize, rot, head_layer, TAIL, TAIL_BASE, SRC,
                 FPAW_BIG, FPAW_BIG_PIV, FPAW_SM, FPAW_SM_PIV, HPAW, HPAW_PIV, HLOW, HLOW_PIV, HLOW_TOP, W, H)
import math

from PIL import Image
import numpy as np


# ---------------------------------------------------------------- limbs
def front_leg(L, elbow, wrist, paw_heel, r=(3.3, 2.7, 2.2), dark=False, paw='big', paw_ang=0.0):
    """elbow -> forearm -> carpus -> pastern (slightly forward) -> reference paw (heel at paw_heel)"""
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    pimg, ppiv = (FPAW_BIG, FPAW_BIG_PIV) if paw == 'big' else (FPAW_SM, FPAW_SM_PIV)
    pastern = (paw_heel[0] - 2.6, paw_heel[1] - 5.2)
    L.shape(capsule(elbow, r[0], wrist, r[1]), tan, 1)
    L.shape(capsule((wrist[0] + 0.5, wrist[1]), r[1] + 0.2, pastern, r[2]), tan, 2)   # carpus at the back
    up = (elbow[0] + 0.5, elbow[1] - 6)
    L.shape(capsule(up, r[0] + 1.2, elbow, r[0]), coat, 3)     # upper arm (blue) blends into the chest
    L.paste(pimg, ppiv, paw_heel, paw_ang, shade=0.72 if dark else 1.0)


def hind_leg(L, stifle, _hock_unused, paw_heel, back_top, dark=False, ang=0.0, tex_at=(0, 0), lean_rows=False):
    """second thigh (stifle & back of thigh -> hock) + the reference's exact hock->paw pixels.
    The hock is derived from where the (rotated) reference lower leg starts, so the joint always meets."""
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    if lean_rows:
        hk = (paw_heel[0] - 2 + 14 * math.tan(math.radians(ang)), paw_heel[1] - 14)
    else:
        hk = rot((paw_heel[0] - 2, paw_heel[1] - 14), paw_heel, ang)
    hock = (hk[0], hk[1] + 1.5)
    poly = [stifle, (stifle[0] + 4, stifle[1] - 5), back_top, (back_top[0] + 1, back_top[1] + 7),
            (hock[0] + 3.0, hock[1] - 1), (hock[0] + 2.6, hock[1] + 2), (hock[0] - 2.4, hock[1] + 2),
            (hock[0] - 2.8, hock[1] - 2), (stifle[0] + 1, stifle[1] + 3)]
    L.shape(spline(poly), coat, 4, tex_at)
    L.shape(spline([(stifle[0] + 1, stifle[1] + 2), (hock[0] - 2.8, hock[1] - 2), (hock[0] - 2.4, hock[1] + 2),
                    (hock[0] + 2.6, hock[1] + 2), (hock[0] + 3.2, hock[1] - 3), (stifle[0] + 6, stifle[1])]), tan, 5, tex_at)
    # exact lower leg; placed so its sole heel lands on paw_heel
    if lean_rows:
        L.paste_leaning(HLOW, HLOW_PIV, paw_heel, ang, shade=0.72 if dark else 1.0)
    else:
        L.paste(HLOW, HLOW_PIV, paw_heel, ang, shade=0.72 if dark else 1.0)


def tail_layer(base, ang, hang=True, shade=1.0):
    L = Layer(sep=True, rim=False)
    if hang:      # vertical flip = tail hanging down, curve still bowing away from the body
        L.paste(TAIL, TAIL_BASE, base, ang, flipy=True, shade=shade)
    else:
        L.paste(TAIL, TAIL_BASE, base, ang, shade=shade)
    return L


# ---------------------------------------------------------------- standing body
STAND_SIL = [(36, 40), (39, 44), (42, 47.4), (50, 46.8), (58, 47.2), (64, 47.4), (69, 49.4), (73, 52.4),
             (76, 56.5), (77, 60.5), (76, 65), (73, 69.5), (67, 70.5), (62, 66.2), (57, 64.6), (50, 66),
             (44, 68.4), (38, 70.4), (32, 70), (28, 67), (25.6, 61.5), (25.4, 56), (27, 51), (29.5, 47), (32.5, 43.5)]


def stand_body(B, sil=STAND_SIL, dx=0, dy=0, tex_at=(0, 0)):
    """torso + neck silhouette (standing), textured: roan, dark saddle, tan/white forechest, darker belly"""
    sil = [(x + dx, y + dy) for x, y in sil]
    B.shape(spline(sil), 'coat', 7, tex_at)
    sad = [(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5), (56, 51.6), (50, 50.6)]
    B.shape(spline([(x + dx, y + dy) for x, y in sad]), 'saddle', 8, tex_at)
    belly = [(40, 69.6), (50, 65.6), (57, 64.4), (60, 65.6), (52, 67.6), (44, 69.4)]
    B.shape(spline([(x + dx, y + dy) for x, y in belly]), 'coat_dk', 10, tex_at)
    nape = [(33.5, 42.5), (36.5, 40.5), (39.5, 44.5), (41, 48.5), (38.5, 49.5), (35, 47.5)]
    B.shape(spline([(x + dx, y + dy) for x, y in nape]), 'saddle_dk', 11, tex_at)
    chest = [(26, 54), (28.4, 50.5), (29.4, 56), (29, 64), (27.6, 67), (25.8, 62), (25.4, 57)]
    B.shape(spline([(x + dx, y + dy) for x, y in chest]), 'chest', 9, tex_at)


def stand(eyes='open', mouth='closed', tail='hang', head_at=(34, 38), tilt=0.0, legs='stand'):
    far = Layer(sep=True, side=True)
    if legs == 'brace':
        front_leg(far, (33, 67), (30, 80), (31, 91), dark=True, paw='small')
        hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    elif legs == 'walk':
        front_leg(far, (40.5, 67), (45, 79), (51, 91), dark=True, paw='small', paw_ang=-8)   # pushing back
        hind_leg(far, (58, 69), None, (61, 91), (68, 61), dark=True, ang=22)               # reaching forward
    else:
        front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
        hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    if tail == 'hang':
        tl = tail_layer((75, 54), -24)
    else:                                      # raised, happy/alert
        tl = tail_layer((71, 52), 28 if tail == 'up' else 58, hang=False)
    body = Layer(sep=True)
    stand_body(body)
    nhl = Layer(sep=True, side=True)
    if legs == 'walk':
        hind_leg(nhl, (66, 70.5), None, (82, 92), (77, 61), ang=-17)                        # pushing back
    else:
        hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
    nhl.merge_poly([(62, 58), (79, 55), (79, 64), (70, 66.5), (63, 66.5)])  # thigh top blends into body
    nfl = Layer(sep=True, side=True)
    if legs == 'brace':
        front_leg(nfl, (38, 68), (35.5, 81), (37.5, 92), paw='big')                        # braced forward
    elif legs == 'walk':
        front_leg(nfl, (37, 68), (32.5, 79.5), (31, 92), paw='big')                        # reaching forward
    else:
        front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 56), (46, 56), (46, 70.2), (28, 70.2)])         # upper arm blends into chest
    hd = head_layer(eyes, mouth, head_at, tilt)
    return compose([tl, far, body, nhl, nfl, hd])


# ---------------------------------------------------------------- sitting
SIT_SIL = [(37.5, 39), (40.5, 44), (44, 49.5), (49.5, 53), (55.5, 58.5), (61, 65), (66, 72), (70.5, 78.5),
           (73, 84), (73, 89), (70.5, 91.6), (58, 91.6), (50, 88), (44, 79), (38.5, 71.5), (33, 69.8), (29.2, 65.5),
           (27.8, 59.5), (28.4, 53), (30.6, 47.5), (34, 42.5)]


def sit(eyes='open', mouth='closed', head_at=(36, 38), tilt=0.0):
    far = Layer(sep=True, side=True)
    front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    body = Layer(sep=True)
    body.shape(spline(SIT_SIL), 'coat', 7)
    body.shape(spline([(46, 51.5), (51, 55), (57, 61), (62.5, 67.5), (67.5, 74.5), (71.5, 81.5), (72, 86), (68, 82),
                       (63, 75), (57.5, 68), (51.5, 61.5), (46.5, 56)]), 'saddle', 8)
    body.shape(spline([(37.5, 40), (40.5, 44), (43.5, 49.5), (41, 51.5), (37.5, 48), (35.6, 43)]), 'saddle_dk', 11)
    body.shape(spline([(28.6, 54), (31, 50), (32, 56), (31.4, 63.5), (29.8, 66), (28.2, 61.5), (27.8, 57)]), 'chest', 9)
    haunch = Layer(sep=True)
    haunch.shape(ell(61.5, 81.5, 11.6, 9.8), 'coat', 13)
    haunch.merge_poly([(65, 68), (76, 72), (76, 93), (63, 93)])
    tl = tail_layer((71, 90), -97, hang=False)                 # tail wrapped forward along the floor
    hp = Layer(sep=True, side=True)
    hp.paste(HPAW, HPAW_PIV, (55, 92))                        # hind foot flat, toes peeking in front
    nfl = Layer(sep=True, side=True)
    front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 54), (46, 54), (46, 70.2), (28, 70.2)])
    hd = head_layer(eyes, mouth, head_at, tilt)
    return compose([far, body, haunch, tl, hp, nfl, hd])


# ---------------------------------------------------------------- lying (sphinx)
LIE_SIL = [(35, 71.5), (43, 70), (51, 70.4), (58, 71.8), (64, 73.8), (69, 76.4), (73.4, 79.6), (75.8, 83.6), (76, 88),
           (74.4, 91.6), (62, 91.6), (54, 90.4), (49, 88.4), (44.5, 89.6), (40, 91.6), (31, 91), (29, 85.5), (30, 78.5),
           (32, 74)]


def lie(eyes='open', mouth='closed', head_at=(33, 72), tilt=0.0):
    from dog import PART
    tl = tail_layer((76, 90), -97, hang=False)                # tail curled forward along the floor
    far = Layer(sep=True, rim=False)
    far.paste(PART['ff_arm'], (0, 0), (0, 30)); far.paste(PART['ff_paw'], (0, 0), (0, 30))
    body = Layer(sep=True)
    body.shape(spline(LIE_SIL), 'coat', 7)
    body.shape(spline([(46, 70.6), (57, 71.6), (64, 74.2), (69.5, 77), (73.6, 80.6), (70, 80.4), (63, 76.6), (55, 74.4), (46, 73.8)]),
               'saddle', 8)
    hp = Layer(sep=True, side=True)
    hp.paste(HPAW, HPAW_PIV, (59.5, 92))
    haunch = Layer(sep=True)
    haunch.shape(ell(66, 85, 9.4, 7.0), 'coat', 13)
    haunch.shape(spline([(59.5, 90), (65, 89), (71, 89.4), (74.6, 90.6), (73, 91.6), (60, 91.6)]), 'tan', 14)
    haunch.merge_poly([(69, 76), (80, 78), (80, 93), (69, 93)])
    near = Layer(sep=True, rim=False)
    near.paste(PART['nf_arm'], (0, 0), (0, 30)); near.paste(PART['nf_paw'], (0, 0), (0, 30))
    hd = head_layer(eyes, mouth, head_at, tilt)
    out = compose([far, body, haunch, tl, hp, near, hd])
    return np.roll(out, 2, axis=1)                          # centre the long lying body


# ---------------------------------------------------------------- dangling (dragged by the scruff)
DRAG_SIL = [(41, 23.5), (47, 27.5), (51.5, 33), (54.5, 41), (56, 51), (56.6, 61), (55, 68.5), (51.5, 73.5),
            (46, 75), (41.5, 72.5), (38, 66), (35.4, 58), (34, 50), (33.8, 42.5), (34.8, 35.5), (37, 29.5)]
HMETA = HLOW[0:11]                                           # hock -> rear pastern (no paw)


def dangle_front(L, elbow, wrist, end, dark=False, paw='big', paw_ang=-50):
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    pimg = FPAW_BIG if paw == 'big' else FPAW_SM
    entry = (9.5, 1) if paw == 'big' else (8.5, 1)            # top-back of the paw where the pastern enters
    L.paste(pimg, entry, (end[0] + 0.5, end[1] + 0.5), paw_ang, shade=0.72 if dark else 1.0)
    L.shape(capsule(elbow, 3.3, wrist, 2.7), tan, 1)
    L.shape(capsule(wrist, 2.8, end, 2.3), tan, 2)
    L.shape(capsule((elbow[0] + 1, elbow[1] - 6), 4.4, elbow, 3.3), coat, 3)


def dangle_hind(L, stifle, back_top, hock, ang=0.0, paw_ang=-40, dark=False):
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    sh = 0.72 if dark else 1.0
    poly = [stifle, (stifle[0] + 3, stifle[1] - 5), back_top, (back_top[0] + 0.5, back_top[1] + 6),
            (hock[0] + 2.8, hock[1] - 1), (hock[0] + 2.4, hock[1] + 2), (hock[0] - 2.4, hock[1] + 2), (hock[0] - 2.8, hock[1] - 2)]
    L.shape(spline(poly), coat, 4)
    L.shape(spline([(stifle[0] + 0.5, stifle[1] + 3), (hock[0] - 2.8, hock[1] - 2), (hock[0] - 2.4, hock[1] + 2),
                    (hock[0] + 2.4, hock[1] + 2), (hock[0] + 3, hock[1] - 3), (stifle[0] + 5, stifle[1] + 1)]), tan, 5)
    L.paste(HMETA, HLOW_TOP, (hock[0], hock[1] - 0.5), ang, shade=sh)
    foot = rot((hock[0] + 0.5, hock[1] + 9.5), hock, ang)
    L.paste(HPAW, (6.5, 1), foot, paw_ang, shade=sh)          # paw hangs, toes pointing down


def dragged():
    far = Layer(sep=True, side=True)
    dangle_front(far, (42.5, 52), (40.5, 60.5), (39.5, 65), dark=True, paw='small', paw_ang=-46)
    dangle_hind(far, (46.5, 70), (55, 64), (51, 78.5), ang=8, dark=True)
    tl = tail_layer((52, 71), -14)                             # hanging down, swinging out a little
    body = Layer(sep=True)
    body.shape(spline(DRAG_SIL), 'coat', 7)
    body.shape(spline([(48, 29), (52, 35), (54.6, 44), (55.4, 56), (54.8, 66), (51.5, 64), (51.4, 51), (50, 40), (46.8, 32.5)]),
               'saddle', 8)
    body.shape(spline([(34.8, 37), (37.2, 34), (38.4, 42), (38.2, 50), (36, 51), (34.4, 45)]), 'chest', 9)
    nhl = Layer(sep=True, side=True)
    dangle_hind(nhl, (40.5, 70), (51, 63), (42.5, 79.5), ang=-12)
    nhl.merge_poly([(39, 56), (58, 56), (58, 68), (39, 68)])
    nfl = Layer(sep=True, side=True)
    dangle_front(nfl, (37.5, 51), (34, 60), (32.5, 64.5), paw='big', paw_ang=-50)
    nfl.merge_poly([(31, 38), (47, 38), (47, 49), (31, 49)])
    hd = head_layer('open', 'tongue', (40, 26), 4)
    return compose([far, tl, body, nhl, nfl, hd])


def bark():
    return stand(eyes='open', mouth='bark', tail='up', head_at=(33, 37), tilt=9, legs='brace')


def happy():
    from dog import compose as _c
    L = Layer(sep=False, rim=False)
    L.paste(SRC, (0, 0), (10, 30))
    return _c([L])


POSES = {
    'idle':      lambda: stand(),
    'walk':      lambda: stand(mouth='tongue', tail='mid', legs='walk'),
    'sit_focus': lambda: sit(),
    'think':     lambda: sit(eyes='up', head_at=(36, 37), tilt=9),
    'happy':     happy,
    'bark':      bark,
    'bored':     lambda: lie(eyes='half', head_at=(33, 73)),
    'tired':     lambda: sit(eyes='closed', mouth='bark', head_at=(36, 39), tilt=7),
    'sleep':     lambda: lie(eyes='closed', head_at=(35, 77), tilt=-11),
    'dragged':   dragged,
}
def _img(a):
    return Image.fromarray(a, 'RGBA')


if __name__ == '__main__':
    import sys
    S = 6
    names = sys.argv[1].split(',') if len(sys.argv) > 1 else list(POSES)
    ref = Image.open(HERE + '/nat.png')
    sheet = Image.new('RGBA', (96 * S * (len(names) + 1), 96 * S), (162, 204, 130, 255))
    c = Image.new('RGBA', (96, 96)); c.alpha_composite(ref, (10, 29))
    sheet.alpha_composite(c.resize((96 * S, 96 * S), Image.NEAREST), (0, 0))
    for i, n in enumerate(names):
        sheet.alpha_composite(_img(POSES[n]()).resize((96 * S, 96 * S), Image.NEAREST), ((i + 1) * 96 * S, 0))
    sheet.save(HERE + '/pv.png')
    print(sheet.size)
