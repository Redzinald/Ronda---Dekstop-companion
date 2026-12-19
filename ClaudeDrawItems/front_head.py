"""Front-facing Ronda head (looking at the camera), built in the reference's palette and pixel style.
Left half is drawn by hand, the right half is its mirror; ears are the reference's near-ear pixels."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys
sys.path.insert(0, HERE)
import numpy as np
from rig import C            # palette letters -> RGBA
from parts import SRC
import string

LAB = np.load(HERE + '/lab.npy')
CH = string.ascii_lowercase + string.ascii_uppercase

FW, FH = 27, 29              # face grid; centre column 13

# left half, columns 0..13 (13 = centre), rows 6..25; '.' = transparent
LEFT = {
    8:  "......agfgfxBC",
    9:  ".....agfgfgxCC",
    10: "....agfgegfxBC",
    11: "....agfegfgxBC",
    12: "...agfgwvgfxBC",
    13: "...agfcaabgxCB",
    14: "..agfgaDiagxBC",
    15: "..agfgcaiwgxCB",
    16: "..agvwgfgfxzBC",
    17: "..avwvwgxzBCzB",
    18: "..avvwvwzBCzBC",
    19: "...avwvwzBCzBz",
    20: "...avvwvzBzaaa",
    21: "....avwvzBaaba",
    22: ".....avvzBzaaa",
    23: "......avzBzBza",
    24: ".......apzBaaa",
    25: "........apzBzB",
    26: ".........apzBz",
    27: "..........aaaa",
}
# eyes after mirroring: same light direction on both (glint up-left of the pupil)
RIGHT_EYE = {13: (17, "baac"), 14: (17, "aDia"), 15: (17, "wiac")}
NOSE_GLINT = [(12, 21), (14, 21)]


def _letters_to_rgba(grid):
    a = np.zeros((FH, FW, 4), np.uint8)
    for y in range(FH):
        for x in range(FW):
            ch = grid[y][x]
            if ch != '.':
                a[y, x] = C[ch]
    return a


def build(mouth='closed'):
    g = [['.'] * FW for _ in range(FH)]
    for y, row in LEFT.items():
        for x, ch in enumerate(row):
            g[y][x] = ch
            if x < 13:
                g[y][26 - x] = ch
    for y, (x0, s) in RIGHT_EYE.items():
        for i, ch in enumerate(s):
            g[y][x0 + i] = ch
    for x, y in NOSE_GLINT:
        g[y][x] = 'l'
    if mouth == 'tongue':
        for (x, y, ch) in [(12, 25, 'm'), (13, 25, 'u'), (14, 25, 'm'), (12, 26, 'm'), (13, 26, 'y'), (14, 26, 'm'),
                           (13, 27, 'm'), (12, 27, 'a'), (14, 27, 'a'), (13, 28, 'a')]:
            g[y][x] = ch
    img = _letters_to_rgba(g)
    # ears: the reference's near ear (rows 17-26, x 18-28) on the right, mirrored on the left
    ear = SRC[17:27, 18:29].copy()
    ys, xs = np.mgrid[0:ear.shape[0], 0:ear.shape[1]]
    keep = (ear[..., 3] > 0) & ((ys <= 4) | (xs >= 3 + (ys - 4)))      # ear only, not the skull below it
    ear[~keep] = 0
    for (ox, e) in [(14, ear), (2, ear[:, ::-1])]:
        h, w = e.shape[:2]
        for y in range(h):
            for x in range(w):
                if e[y, x, 3] and 0 <= ox + x < FW and y < FH:
                    if img[y, ox + x, 3] == 0 or y < 10:
                        img[y, ox + x] = e[y, x]
    return img


ANCHOR = (13, 27)     # bottom-centre of the chin (canvas placement point)

if __name__ == '__main__':
    from PIL import Image
    S = 14
    out = Image.new('RGBA', (FW * S * 2 + 20, FH * S), (162, 204, 130, 255))
    for i, m in enumerate(['closed', 'tongue']):
        out.alpha_composite(Image.fromarray(build(m), 'RGBA').resize((FW * S, FH * S), Image.NEAREST), (i * (FW * S + 20), 0))
    out.save(HERE + '/front_head.png')
