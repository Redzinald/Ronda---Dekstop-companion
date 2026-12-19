"""Front-facing Ronda head v2 (longer muzzle, big nose low on it, dog lips instead of a cat-style w mouth): same layout idea as v1 but every area is filled with speckle sampled from
the matching area of the reference head (mask, blaze, muzzle, cheek), so it matches the art style.
Region codes: # mask, + blaze, % tan, = muzzle, - muzzle side shade, @ outline; letters = exact palette pixels."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys
sys.path.insert(0, HERE)
import numpy as np
from rig import C, darken
from parts import SRC

FW, FH = 27, 28
ROWS = {
    8:  "......@####+++++####@......",
    9:  ".....@#####+++++#####@.....",
    10: "....@#######+++#######@....",
    11: "...@####%%##+++##%%####@...",
    12: "..@####%%%##+++##%%%####@..",
    13: "..@#####aa##+++##aa#####@..",
    14: ".@#####aDia#+++#aDia#####@.",
    15: ".@####%%ic%#===#%ci%%####@.",
    16: ".@p#%%%%%%#=====#%%%%%%#p@.",
    17: ".@p%%%%%%%-=====-%%%%%%%p@.",
    18: ".@pp%%%%%-=======-%%%%%pp@.",
    19: ".@pp%%%%%-=======-%%%%%pp@.",
    20: "..@p%%%%-=========-%%%%p@..",
    21: "..@p%%%%-==aelea==-%%%%p@..",
    22: "...@p%%%-=aaaaaaa=-%%%p@...",
    23: "...@p%%%-==aacaa==-%%%p@...",
    24: "....@p%%%-=laeal=-%%%p@....",
    25: ".....@p%%%l==C==l%%%p@.....",
    26: "......@pp%%%===%%%pp@......",
    27: ".......@@pp%%%%%pp@@.......",
}
TONGUE = {24: (12, "aMa"), 25: (12, "PyP"), 26: (12, "aPa"), 27: (13, "a")}

# reference areas to sample each region's speckle from (x0, y0, x1, y1) in reference coords
REGION_SRC = {'#': (16, 28, 26, 33), '+': (10, 24, 15, 28), '%': (15, 32, 23, 39), '=': (7, 32, 14, 38)}


def _patches(box, B=2):
    x0, y0, x1, y1 = box
    lum = SRC[..., 0] * .3 + SRC[..., 1] * .59 + SRC[..., 2] * .11
    out = []
    for y in range(y0, y1 - B + 1):
        for x in range(x0, x1 - B + 1):
            blk = SRC[y:y + B, x:x + B]
            if (blk[..., 3] > 0).all() and (lum[y:y + B, x:x + B] > 8).all():
                out.append((x, y))
    return out


PATCH = {k: _patches(v) for k, v in REGION_SRC.items()}
SHADE = darken(SRC, 0.72)


MIX = {   # letter weights per region, measured off the reference face and trimmed of stray hues
    '#': [('g', 40), ('f', 26), ('e', 16), ('d', 10), ('l', 5), ('c', 3)],
    '+': [('C', 34), ('B', 26), ('x', 14), ('z', 12), ('A', 10), ('l', 4)],
    '=': [('C', 30), ('B', 26), ('z', 20), ('A', 14), ('x', 10)],
    '-': [('x', 34), ('t', 26), ('r', 20), ('s', 14), ('n', 6)],
    '%': [('v', 40), ('w', 30), ('p', 12), ('y', 10), ('q', 5), ('h', 3)],
}


def _pick(code, x, y):
    tot = sum(w for _, w in MIX[code])
    h = (((x // 2) * 92837111) ^ ((y // 2) * 689287499) ^ (x * 283923481) ^ (y * 12582917) ^ ord(code)) % tot
    for ch, w in MIX[code]:
        if h < w:
            return C[ch]
        h -= w
    return C[MIX[code][0][0]]


def _tex(code, x, y):
    return _pick(code, x, y)


def build(mouth='closed'):
    img = np.zeros((FH, FW, 4), np.uint8)
    for y, row in ROWS.items():
        for x, ch in enumerate(row):
            if ch == '.':
                continue
            if ch == '@':
                img[y, x] = C['a']
            elif ch in '#+%=-':
                img[y, x] = _tex(ch, x, y)
            else:
                img[y, x] = C[ch]
    if mouth == 'tongue':
        for y, (x0, s) in TONGUE.items():
            for i, ch in enumerate(s):
                img[y, x0 + i] = C[ch]
    # ears: the reference near ear on the right, mirrored on the left (they sit over the skull top)
    ear = SRC[17:27, 18:29].copy()
    ys, xs = np.mgrid[0:ear.shape[0], 0:ear.shape[1]]
    ear[~((ear[..., 3] > 0) & ((ys <= 4) | (xs >= 3 + (ys - 4))))] = 0
    for ox, e in [(14, ear), (2, ear[:, ::-1])]:
        h, w = e.shape[:2]
        for y in range(h):
            for x in range(w):
                if e[y, x, 3] and 0 <= ox + x < FW and (img[y, ox + x, 3] == 0 or y < 10):
                    img[y, ox + x] = e[y, x]
    return img


ANCHOR = (13, 27)

if __name__ == '__main__':
    from PIL import Image
    import front_head as V1
    S = 14
    ims = [V1.build('closed'), build('closed'), build('tongue')]
    out = Image.new('RGBA', (FW * S * 3 + 40, 29 * S), (162, 204, 130, 255))
    for i, a in enumerate(ims):
        out.alpha_composite(Image.fromarray(a, 'RGBA').resize((a.shape[1] * S, a.shape[0] * S), Image.NEAREST), (i * (FW * S + 20), 0))
    out.save(HERE + '/front_head2.png')
