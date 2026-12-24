"""Ronda's tricks from the menu (Interactives, Tricks): give paw and roll over. Spin is happy.py's happy_spin.

    trick_paw    (40)  sits down, looks up, lifts his near paw and holds it out; it's shaken twice; gets up
    trick_roll   (28)  lies down, rolls over his back and back onto his feet, gets up, shakes his head

Both are 16 fps, stay in place and start and end on the idle rest pose. The roll is pet2.py's belly rub without the hand.
export_tricks.py puts them into the app."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import anim as A
import poses3 as P
import pet2 as Q
import fall as F
from dog import Layer, compose, spline, ell, capsule, rot, HPAW, HPAW_PIV, FPAW_BIG, FPAW_BIG_PIV


def raised_leg(L, elbow, wrist, heel, ang):
    """his near foreleg held out in front: upper arm, forearm to the wrist, short pastern, his own paw on top"""
    up = (elbow[0] + 1.5, elbow[1] - 6)
    pastern = rot((heel[0] - 1.6, heel[1] - 4.6), heel, ang)
    L.shape(capsule(elbow, 3.4, wrist, 2.7), 'tan', 1)
    L.shape(capsule(wrist, 2.8, pastern, 2.3), 'tan', 2)
    L.shape(capsule(up, 4.6, elbow, 3.4), 'coat', 3)
    L.paste(FPAW_BIG, FPAW_BIG_PIV, heel, ang)


def sit(eyes='open', mouth='closed', head=(0, 0), tilt=0.0, ear=0.0, tail=-92, paw=None):
    """poses3.py's sit with his near foreleg free: paw = (elbow, wrist, heel, angle), None = on the floor"""
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    body = Layer(sep=True)
    body.shape(spline(P.SIT_SIL), 'coat', 7)
    body.shape(spline([(46, 51.5), (51, 55), (57, 61), (62.5, 67.5), (67.5, 74.5), (71.5, 81.5), (72, 86), (68, 82),
                       (63, 75), (57.5, 68), (51.5, 61.5), (46.5, 56)]), 'saddle', 8)
    body.shape(spline([(37.5, 40), (40.5, 44), (43.5, 49.5), (41, 51.5), (37.5, 48), (35.6, 43)]), 'saddle_dk', 11)
    body.shape(spline([(28.6, 54), (31, 50), (32, 56), (31.4, 63.5), (29.8, 66), (28.2, 61.5), (27.8, 57)]), 'chest', 9)
    haunch = Layer(sep=True)
    haunch.shape(ell(61.5, 81.5, 11.6, 9.8), 'coat', 13)
    haunch.merge_poly([(65, 68), (76, 72), (76, 93), (63, 93)])
    tl = P.tail_layer((71, 90), tail, hang=False)
    hind = Layer(sep=True, side=True)
    hind.paste(HPAW, HPAW_PIV, (55, 92))
    near = Layer(sep=True, side=True)
    if paw is None:
        P.front_leg(near, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    else:
        raised_leg(near, *paw)
    near.merge_poly([(30, 54), (46, 54), (46, 70.2), (33, 70.2)])
    hd = A.head_layer(A.head_img(eyes, mouth, ear), (36 + head[0], 38 + head[1]), tilt)
    return compose([far, body, haunch, tl, hind, near, hd])


# his paw's way up: off the floor -> folded under the elbow -> held out (elbow, wrist, heel, angle)
RAISE = [((38.5, 68), (36, 78), (39, 88), -16), ((37.5, 67.5), (31, 74), (30.5, 83), -34),
         ((36.5, 67), (27.5, 68.5), (24.5, 76), -38), ((36, 66.5), (26, 63.5), (21.5, 69), -26)]
HELD = ((36, 66.5), (25.5, 61), (20.5, 65), -12)
SHAKE = [0, 0, 1, 3, 4, 3, 1, 0, 1, 3, 4, 3, 1, 0, 0, 0, 0, 0]       # how far his paw is down while it's shaken, px
WAG = [-92, -89, -86, -83, -86, -89]


def held(down):
    elbow, wrist, heel, ang = HELD
    return elbow, (wrist[0], wrist[1] + down * 0.6), (heel[0], heel[1] + down), ang - down * 3


def give_paw():
    frames = [Q.step(Q.UP[2], ear=0), Q.step(Q.UP[1], ear=2), Q.step(Q.UP[0], ear=4)]             # hind end down (0-2)
    frames += [sit(head=(0, 1)), sit(tail=-91), sit(eyes='up', head=(0, -1), tilt=4, tail=-90),    # sits, looks up (3-6)
               sit(eyes='up', head=(0, -1), tilt=6, tail=-88)]
    for i, k in enumerate(RAISE):                                                                 # paw up (7-10)
        frames.append(sit(eyes='up' if i < 2 else 'open', head=(0, -1), tilt=6, paw=k, tail=WAG[i % 6]))
    for i, d in enumerate(SHAKE):                                                                 # held out, shaken twice (11-28)
        frames.append(sit(mouth='tongue', eyes='half' if 3 <= i <= 11 else 'open', head=(0, -1 + (d >= 3)), tilt=6,
                          paw=held(d), tail=WAG[i % 6], ear=8 if d >= 3 else 3))
    for i, k in enumerate(RAISE[::-1]):                                                           # paw down (29-32)
        frames.append(sit(mouth='tongue', tilt=4 - i, paw=k, tail=WAG[i % 6]))
    frames += [sit(mouth='tongue', tilt=1, tail=-89), sit(tail=-91), sit(head=(0, 1))]            # (33-35)
    frames += [Q.step(d, ear=4) for d in Q.UP] + [A.idle_frame()]                                 # gets up (36-39)
    return frames


def roll_over():
    lying = Q.DOWN[-1]
    frames = [Q.step(d, ear=6) for d in Q.DOWN]                                                   # lies down (0-5)
    frames += [Q.step(lying, ear=14), Q.step(lying, ear=22, head_up=4)]                           # a beat (6-7)
    frames += [Q.squash(Q.step(lying, ear=26, legs=False, head_up=4), 0.62),                      # over his side...
               Q.squash(Q.back_pose(legs=False, eyes='open', tail=-88), 0.62),                    # ...onto his back (9)
               Q.squash(Q.back_pose(flail=1.0, eyes='open', tail=-90), 0.82)]
    frames += [Q.back_pose(flail=0.7, eyes='open', tail=-90), Q.back_pose(flail=-0.4, eyes='half', tail=-94),    # legs in the air (11-14)
               Q.back_pose(flail=0.5, eyes='open', tail=-98), Q.back_pose(flail=-0.6, eyes='open', tail=-92)]
    frames += [Q.squash(Q.back_pose(flail=-0.9, eyes='open', tail=-92), 0.82),                    # on over (15-17)
               Q.squash(Q.back_pose(legs=False, eyes='open', tail=-92), 0.62),
               Q.squash(Q.step(lying, ear=20, legs=False, head_up=4), 0.62)]
    frames += [Q.step(lying, ear=16, head_up=4), Q.step(lying, ear=10, head_up=2)]                # lies a moment (18-19)
    frames += [Q.step(d, ear=6) for d in Q.UP]                                                    # gets up (20-22)
    for spec in F.land_frames()[4:]:                                                              # shakes his head, idle (23-27)
        frames.append(A.idle_frame() if spec is None else F.frame(**spec))
    return frames


CLIPS = dict(trick_paw=give_paw, trick_roll=roll_over)
FPS = 16
SOUNDS = {'trick_paw': [{'frame': 5, 'sound': 'hm', 'chance': 0.5}],
          'trick_roll': [{'frame': 9, 'sound': 'land'}, {'frame': 24, 'sound': 'ear_flap'}]}
