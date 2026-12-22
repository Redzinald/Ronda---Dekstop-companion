"""Shared standing frame for the bark and happy clips: the idle pose (anim.idle_frame) with a tail that can
come up, so a frame with default arguments is pixel-identical to the idle rest frame."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from dog import Layer, compose
import poses3 as P
import anim as A
import feed as FD                       # registers the 'chew' mouth (jaw a little open)


def tail_of(kind, ang, breath=0, sway=0):
    if kind == 'hang':
        tl = P.tail_layer((75, 54 - breath), ang)
        A.shear_tail(tl, 58, sway)
        return tl
    return P.tail_layer((71, 52 - breath), ang, hang=False)


def stand_frame(breath=0, head_dx=0, head_dy=0, tilt=0.0, eyes='open', mouth='closed', ear=0.0,
                tail=('hang', -24), sway=0, pivot='center'):
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    tl = tail_of(tail[0], tail[1], breath, sway)
    sil = []
    for x, y in P.STAND_SIL:
        if y <= 56:
            y -= breath
        if x < 41 and y < 52:
            k = 1.0 if y < 46 else 0.8
            x, y = x + head_dx * k, y + head_dy * k
        sil.append((x, y))
    body = Layer(sep=True)
    P.stand_body(body, sil=sil)
    nhl = Layer(sep=True, side=True)
    P.hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
    nhl.merge_poly([(62, 58), (79, 55), (79, 64), (70, 66.5), (63, 66.5)])
    nfl = Layer(sep=True, side=True)
    P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 56), (46, 56), (46, 70.2), (28, 70.2)])
    hd = A.head_layer(A.head_img(eyes, mouth, ear), (A.HEAD_AT[0] + head_dx, A.HEAD_AT[1] + head_dy), tilt, pivot)
    return compose([tl, far, body, nhl, nfl, hd])


if __name__ == '__main__':
    assert np.array_equal(stand_frame(), A.idle_frame())
    print('rest frame ok')
