"""The hint on your cursor after a trick: a tiny mouse with its right button lit, and a biscuit hopping off it.

    python ClaudeDrawItems/snack_hint.py

Writes src/App/Assets/Sprites/props/snack_hint.png: 23 frames of 21 x 19 side by side, shown at 2x. 0-3 come in, 4-19 loop (two
presses), 20-22 go. The strip's top left corner is 12 right of and 8 below the cursor's point (screen px at 100%). Never mirrored:
the lit button has to stay on the right."""
import math
import os
import numpy as np
from PIL import Image
from biscuit import INK, LIGHT, MID, BAKED, CARROT, _field, hexc

W, H = 21, 19
IN, LOOP, OUT = 4, 16, 3
CREAM, SHADE, WHITE, GLOW, DEEP = map(hexc, ('#f8edda', '#e2cda6', '#fffaf0', '#ffa64d', '#b94f14'))
MOUSE = ["..#####..",
         ".#wc#go#.",
         "#wcc#ooo#",
         "#wc#s#oo#",
         "#cc#s#oo#",
         "#ccc#ooo#",
         "#########",
         "#wcccccs#",
         "#cccccss#",
         ".#ccsss#.",
         "..#####.."]
COLOURS = {'#': INK, 'w': WHITE, 'c': CREAM, 's': SHADE, 'g': GLOW, 'o': CARROT}
PRESS = [(True, 0, -27), (True, 1, -18), (False, 2, -10), (False, 1, -36)]        # button down, biscuit's hop in px, its tilt
STILL = (False, 0, -27)


def mouse(im, x0, y0, down):
    for y, row in enumerate(MOUSE):
        for x, ch in enumerate(row):
            if ch == '.':
                continue
            colour = COLOURS[ch]
            if down and x > 4 and y < 6:                            # the pressed button sits 1 px lower
                if y == 0:
                    continue
                colour = INK if MOUSE[y - 1][x] == '#' or ch == '#' else DEEP
            im[y0 + y, x0 + x] = (*colour, 255)


def biscuit(im, cx, cy, ang, k=.58):
    """the biscuit of biscuit.py, k times as big and without its spots"""
    a = math.radians(ang); ca, sa = math.cos(a), math.sin(a)
    yy, xx = np.mgrid[0:im.shape[0], 0:im.shape[1]].astype(float)

    def solid(dx=0., dy=0.):
        x, y = xx - cx - dx, yy - cy - dy
        return _field((x * ca + y * sa) / k, (-x * sa + y * ca) / k) < 0
    near = lambda m: (lambda p: p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:])(np.pad(m, 1).astype(int))
    m = solid()
    for _ in range(2):                                              # no lone pixels sticking out
        m &= near(m) > 1
    im[(near(m) > 0) & ~m] = (*INK, 255)
    im[m] = (*MID, 255)
    im[m & ~solid(.6, 1.)] = (*LIGHT, 255)
    im[m & ~solid(-.6, -1.)] = (*BAKED, 255)


def frame(down, hop, ang, with_mouse=True, with_biscuit=True):
    im = np.zeros((H, W, 4), np.uint8)
    if with_biscuit:
        biscuit(im, 14, 6 - hop, ang)
    if with_mouse:
        mouse(im, 0, 8, down)
    return im


def frames():
    nothing, only_mouse, both = frame(*STILL, False, False), frame(*STILL, True, False), frame(*STILL)
    press = [frame(*p) for p in PRESS]
    loop = [both] * 3 + press + [both] + press + [both] * 4
    all_frames = [nothing, only_mouse, both, both] + loop + [both, only_mouse, nothing]
    assert len(loop) == LOOP and len(all_frames) == IN + LOOP + OUT
    return all_frames


if __name__ == '__main__':
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Assets', 'Sprites', 'props', 'snack_hint.png')
    Image.fromarray(np.hstack(frames())).save(out)
