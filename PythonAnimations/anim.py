"""Ronda idle animation (8 fps): seamless breathing loop + blink + one-shot fidgets.

Every frame is the v0.4 idle pose re-rendered with small offsets, so legs stay planted and the
coat texture (anchored to the canvas) never swims.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image, ImageDraw
from dog import Layer, compose, spline, rotsprite, W, H
from heads import head as head_px
import poses3 as P

FPS = 8
NECK_SRC = (28, 29)          # head anchor (back of skull) in reference coords
HEAD_C = (16, 31)            # head centre (rotation pivot for tilts)
HEAD_AT = (34, 38)           # idle head anchor on the canvas

# near-ear region (reference coords) and its base pivot, for the ear flick
EAR_POLY = [(19.5, 24.5), (20, 20), (22.5, 15.5), (28.5, 15.5), (30.5, 19.5), (30, 24.5)]
EAR_PIV = (24.5, 24.5)


def _poly_mask(poly, shape):
    m = Image.new('L', (shape[1], shape[0]), 0)
    ImageDraw.Draw(m).polygon(poly, fill=1)
    return np.asarray(m).astype(bool)


def head_img(eyes='open', mouth='closed', ear=0.0):
    img = head_px(eyes, mouth)
    if not ear:
        return img
    m = _poly_mask(EAR_POLY, img.shape[:2]) & (img[..., 3] > 0)
    e = img.copy(); e[~m] = 0
    out = img.copy(); out[m] = 0
    r, pv = rotsprite(e, EAR_PIV, ear)
    h, w = r.shape[:2]
    ox, oy = int(round(EAR_PIV[0] - pv[0])), int(round(EAR_PIV[1] - pv[1]))
    for y in range(h):
        for x in range(w):
            if r[y, x, 3] and 0 <= oy + y < out.shape[0] and 0 <= ox + x < out.shape[1]:
                out[oy + y, ox + x] = r[y, x]
    return out


def head_layer(img, at, tilt=0.0, pivot='center'):
    L = Layer(sep=False, rim=False)
    if pivot == 'center':
        tgt = (at[0] + HEAD_C[0] - NECK_SRC[0], at[1] + HEAD_C[1] - NECK_SRC[1])
        L.paste(img, HEAD_C, tgt, tilt)
    else:
        L.paste(img, NECK_SRC, at, tilt)
    return L


def shear_tail(L, base_y, amount):
    """bend the hanging tail: rows further below the base shift more (whole pixels, no resampling)"""
    if not amount:
        return
    ys = np.nonzero(L.mask.any(1))[0]
    tip = ys.max()
    rgba, mask, fixed = L.rgba.copy(), L.mask.copy(), L.fixed.copy()
    for y in range(int(base_y), tip + 1):
        t = (y - base_y) / max(1, tip - base_y)
        s = int(round(amount * t ** 1.6))
        if s == 0:
            continue
        L.rgba[y] = 0; L.mask[y] = False; L.fixed[y] = False
        if s > 0:
            L.rgba[y, s:] = rgba[y, :-s]; L.mask[y, s:] = mask[y, :-s]; L.fixed[y, s:] = fixed[y, :-s]
        else:
            L.rgba[y, :s] = rgba[y, -s:]; L.mask[y, :s] = mask[y, -s:]; L.fixed[y, :s] = fixed[y, -s:]


def idle_frame(breath=0, head_dy=0, head_dx=0, tilt=0.0, pivot='center', eyes='open', mouth='closed',
               tail=0, ear=0.0):
    """breath: px the back rises; head_dx/dy: head offset; tail: tail-tip sway px; ear: near-ear flick deg"""
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    tl = P.tail_layer((75, 54 - breath), -24)
    shear_tail(tl, 58, tail)
    # body: topline rises with the breath; neck follows the head
    sil = []
    for x, y in P.STAND_SIL:
        if y <= 56:
            y -= breath
        if x < 41 and y < 52:                       # neck / throat under the head follow it fully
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
    hd = head_layer(head_img(eyes, mouth, ear), (HEAD_AT[0] + head_dx, HEAD_AT[1] + head_dy), tilt, pivot)
    return compose([tl, far, body, nhl, nfl, hd])


# ------------------------------------------------------------------ sequences (one dict per frame)
BREATH = [0, 0, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0]
HEADUP = [0, 0, 0, 1, 1, 1, 1, 1, 1, 0, 0, 0]          # head follows the chest one frame later
TAILSW = [0, 1, 1, 2, 2, 1, 0, -1, -1, -2, -2, -1]


def loop_frames(blink=False):
    fr = []
    for i in range(12):
        f = dict(breath=BREATH[i], head_dy=-HEADUP[i], tail=TAILSW[i])
        if blink and i == 5: f['eyes'] = 'closed'
        if blink and i == 6: f['eyes'] = 'half'
        fr.append(f)
    return fr


SEQ = {
    'idle_loop':  loop_frames(False),
    'idle_blink': loop_frames(True),
    'ear_flick':  [dict(ear=a) for a in (12, 22, 14, 4)],
    'glance':     [dict(eyes='up'), dict(eyes='up', head_dy=-1), dict(eyes='up', head_dy=-1), dict(eyes='up', head_dy=-1),
                   dict(eyes='up', head_dy=-1), dict(eyes='up', head_dy=-1), dict(eyes='up'), dict(eyes='half')],
    'head_tilt':  [dict(tilt=t) for t in (4, 8, 11, 11, 11, 9, 5, 2)],
    'yawn':       [dict(tilt=3, eyes='half'), dict(tilt=6, eyes='closed', mouth='bark'),
                   dict(tilt=9, eyes='closed', mouth='yawn'), dict(tilt=11, eyes='closed', mouth='yawn'),
                   dict(tilt=11, eyes='closed', mouth='yawn'), dict(tilt=11, eyes='closed', mouth='yawn'),
                   dict(tilt=9, eyes='closed', mouth='bark'), dict(tilt=6, eyes='closed'),
                   dict(tilt=3, eyes='half'), dict(tilt=1)],
    'sniff':      [dict(head_dx=-1, head_dy=1, tilt=-3), dict(head_dx=-1, head_dy=3, tilt=-5),
                   dict(head_dx=-2, head_dy=4, tilt=-7), dict(head_dx=-2, head_dy=3, tilt=-6),
                   dict(head_dx=-2, head_dy=4, tilt=-7), dict(head_dx=-2, head_dy=3, tilt=-6),
                   dict(head_dx=-1, head_dy=2, tilt=-4), dict(head_dx=0, head_dy=1, tilt=-1)],
}
LOOPING = {'idle_loop', 'idle_blink'}


def render(name):
    return [idle_frame(**f) for f in SEQ[name]]


if __name__ == '__main__':
    import time
    t = time.time()
    allf = {n: render(n) for n in SEQ}
    print({n: len(v) for n, v in allf.items()}, round(time.time() - t, 1), 's')
    np.save(HERE + '/anim_cache.npy', {n: np.stack(v) for n, v in allf.items()}, allow_pickle=True)
