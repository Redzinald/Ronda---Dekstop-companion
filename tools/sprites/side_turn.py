"""In-between heads on the SIDE end of the turn: the side head (anim.head_img) with its muzzle foreshortened,
as it is when he has turned a little toward you. Rows above the eyes stay; from the eyes down the muzzle is
squeezed toward the face (the nose pixels are kept, sampled nearest)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import anim as A

BASE = 15.0           # the muzzle is squeezed toward this column (just in front of the near eye)


def build(k, eyes='open', mouth='closed', ear=0.0):
    """k: how much of the muzzle's length is lost (0 = side head, 0.4 = a lot)"""
    src = A.head_img(eyes, mouth, ear)
    h, w = src.shape[:2]
    out = src.copy()
    for y in range(h):
        t = min(1.0, max(0.0, (y - 29) / 4.0))          # nothing above the eyes, full squeeze from row 33
        kk = k * t
        if kk <= 0:
            continue
        row = src[y]
        new = row.copy()
        new[:int(BASE)] = 0
        for x in range(int(BASE)):
            sx = BASE - (BASE - (x + 0.5)) / (1 - kk)    # dest column x samples this source column
            if sx >= 0:
                new[x] = row[int(sx)]
        out[y] = new
    return out
