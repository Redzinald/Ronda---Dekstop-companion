"""v0.5 additions: eating, ball carry, ball play bow, look at camera. Same canvas rules as poses3."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys
sys.path.insert(0, HERE)
import math
import numpy as np
from dog import Layer, compose, spline, SRC, W, H
import poses3 as P
import anim as A
from props import BOWL_IMG, BALL_IMG


def paste_into(L, img, top_left):
    """paste a small RGBA prop (no rotation) into a layer at integer top-left"""
    x0, y0 = int(round(top_left[0])), int(round(top_left[1]))
    h, w = img.shape[:2]
    for y in range(h):
        for x in range(w):
            if img[y, x, 3] and 0 <= y0 + y < H and 0 <= x0 + x < W:
                L.rgba[y0 + y, x0 + x] = img[y, x]; L.mask[y0 + y, x0 + x] = True; L.fixed[y0 + y, x0 + x] = True


def head_point(src_pt, at, tilt, pivot='center'):
    """where a point of the reference head lands on the canvas for anim.head_layer(at, tilt, pivot)"""
    pv = A.HEAD_C if pivot == 'center' else A.NECK_SRC
    tgt = (at[0] + pv[0] - A.NECK_SRC[0], at[1] + pv[1] - A.NECK_SRC[1])
    a = math.radians(tilt)
    x, y = src_pt[0] - pv[0], src_pt[1] - pv[1]
    return (tgt[0] + x * math.cos(a) - y * math.sin(a), tgt[1] + x * math.sin(a) + y * math.cos(a))


# ------------------------------------------------------------------ eating (standing, head in the bowl)
EAT_SIL = [(31, 61), (36, 53), (42.5, 47.6), (50, 46.8), (58, 47.2), (64, 47.4), (69, 49.4), (73, 52.4),
           (76, 56.5), (77, 60.5), (76, 65), (73, 69.5), (67, 70.5), (62, 66.2), (57, 64.6), (50, 66),
           (44, 68.4), (38, 70.4), (32, 70), (28, 67), (25.6, 64), (23, 69), (21.8, 65.5), (24.5, 62), (28, 60.4)]


def eating(eyes='half', head_tilt=-45, head_at=(31, 62), tail_tip=0):
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    tl = P.tail_layer((71, 52), 58, hang=False)               # tail up, happy
    A.shear_tail(tl, 52, 0)
    body = Layer(sep=True)
    body.shape(spline(EAT_SIL), 'coat', 7)
    body.shape(spline([(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5),
                       (56, 51.6), (50, 50.6)]), 'saddle', 8)
    body.shape(spline([(32, 60), (36.5, 52.4), (41.5, 48.2), (42.5, 51.5), (38, 55.5), (34, 61.5)]), 'saddle_dk', 11)
    body.shape(spline([(25.4, 60), (27.4, 58.4), (28.6, 62), (28.4, 66), (27, 67.6), (25.4, 64)]), 'chest', 9)
    nhl = Layer(sep=True, side=True)
    P.hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
    nhl.merge_poly([(62, 58), (79, 55), (79, 64), (70, 66.5), (63, 66.5)])
    nfl = Layer(sep=True, side=True)
    P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 56), (46, 56), (46, 70.2), (28, 70.2)])
    hd = A.head_layer(A.head_img(eyes, 'closed'), head_at, head_tilt, pivot='neck')
    bowl = Layer(sep=False, rim=False)
    paste_into(bowl, BOWL_IMG, (6, 83))
    return compose([tl, far, body, nhl, nfl, hd, bowl])


# ------------------------------------------------------------------ ball in mouth (standing, proud)
def ball_carry():
    at, tilt = (34, 37), 6
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    tl = P.tail_layer((71, 52), 30, hang=False)
    body = Layer(sep=True)
    P.stand_body(body)
    nhl = Layer(sep=True, side=True)
    P.hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
    nhl.merge_poly([(62, 58), (79, 55), (79, 64), (70, 66.5), (63, 66.5)])
    nfl = Layer(sep=True, side=True)
    P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 56), (46, 56), (46, 70.2), (28, 70.2)])
    hd = A.head_layer(A.head_img('open', 'bark'), at, tilt)
    cx, cy = head_point((10.5, 41.5), at, tilt)
    ball = Layer(sep=False, rim=False)
    paste_into(ball, BALL_IMG, (cx - 4, cy - 4))
    # lower lip/teeth over the bottom of the ball so it sits *in* the jaws
    lip = Layer(sep=False, rim=False)
    jaw = A.head_img('open', 'bark')
    jl = np.zeros_like(jaw); jl[42:45, 8:16] = jaw[42:45, 8:16]
    lip.paste(jl, A.HEAD_C, (at[0] + A.HEAD_C[0] - A.NECK_SRC[0], at[1] + A.HEAD_C[1] - A.NECK_SRC[1]), tilt)
    return compose([tl, far, body, nhl, nfl, hd, ball, lip])


# ------------------------------------------------------------------ play bow with the ball in front
def ball_bow():
    L = Layer(sep=False, rim=False)
    L.paste(SRC, (0, 0), (10, 30))
    b = Layer(sep=False, rim=False)
    paste_into(b, BALL_IMG, (2, 84))
    return compose([L, b])


# ------------------------------------------------------------------ looking at the camera (sitting, face to viewer)
import front_head2 as FH_


def look_camera(mouth='closed', at=(33, 52)):
    from dog import ell, capsule
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    body = Layer(sep=True)
    body.shape(spline(P.SIT_SIL), 'coat', 7)
    body.shape(spline([(46, 51.5), (51, 55), (57, 61), (62.5, 67.5), (67.5, 74.5), (71.5, 81.5), (72, 86), (68, 82),
                       (63, 75), (57.5, 68), (51.5, 61.5), (46.5, 56)]), 'saddle', 8)
    body.shape(spline([(28.6, 54), (31, 50), (32, 56), (31.4, 63.5), (29.8, 66), (28.2, 61.5), (27.8, 57)]), 'chest', 9)
    haunch = Layer(sep=True)
    haunch.shape(ell(61.5, 81.5, 11.6, 9.8), 'coat', 13)
    haunch.merge_poly([(65, 68), (76, 72), (76, 93), (63, 93)])
    tl = P.tail_layer((71, 90), -97, hang=False)
    hp = Layer(sep=True, side=True)
    hp.paste(P.HPAW, P.HPAW_PIV, (55, 92))
    nfl = Layer(sep=True, side=True)
    P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 54), (46, 54), (46, 70.2), (28, 70.2)])
    hd = Layer(sep=False, rim=False)
    hd.paste(FH_.build(mouth), FH_.ANCHOR, at)
    return compose([far, body, haunch, tl, hp, nfl, hd])


POSES = {'eating': eating, 'ball_carry': ball_carry, 'ball_bow': ball_bow,
         'look_camera': look_camera, 'look_camera_tongue': lambda: look_camera('tongue')}

if __name__ == '__main__':
    from PIL import Image
    S = 6
    names = sys.argv[1].split(',') if len(sys.argv) > 1 else list(POSES)
    out = Image.new('RGBA', (96 * S * len(names), 96 * S), (162, 204, 130, 255))
    for i, n in enumerate(names):
        out.alpha_composite(Image.fromarray(POSES[n](), 'RGBA').resize((96 * S, 96 * S), Image.NEAREST), (i * 96 * S, 0))
    out.save(HERE + '/pv5.png'); print(out.size)
