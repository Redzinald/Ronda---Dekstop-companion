"""Head variants: hand pixel edits on the reference head (source coords)."""
from rig import PARTS, edit

import numpy as np
BASE = PARTS['head'].copy()
# soften the cheek's bottom outline so the head blends into the throat
_ys, _xs = np.mgrid[0:BASE.shape[0], 0:BASE.shape[1]]
_lum = BASE[..., 0] * .3 + BASE[..., 1] * .59 + BASE[..., 2] * .11
BASE[(_ys >= 43) & (_xs >= 17)] = 0
BASE[(_ys == 42) & (_xs >= 18) & (_lum < 22)] = 0

# rows start at x0 given; '.' keep, '_' clear, letters = palette (see rig.C)
MOUTH = {
    'tongue': None,                                   # the original panting mouth
    'closed': (7, 39, ["......adi",
                       ".azBzzzpp",
                       "__aaaaacc",
                       "_______",
                       "___"]),
    'yawn':   (7, 39, ["......ahi",
                       ".AMMMMMMh",
                       ".aMMMMMMh",
                       ".aMMPmMhc",
                       ".aAmumppc",
                       "._azBzphc",
                       "..._aaaac_"]),
    'bark':   (7, 39, ["......ahi",
                       ".AMMMMMMh",
                       ".aMMPmMhc",
                       ".aAmumppc",
                       "._azBzphc",
                       "..._aaaac_"]),
}
EYES = {
    'open': [],
    'closed': [(13, 29, ["ggggg"]), (13, 30, ["grggr"]), (13, 31, ["ggrr"]), (9, 30, ["o"])],
    'half':   [(14, 29, ["rrr"]), (14, 30, ["aiia"]), (9, 30, ["o"])],
    'up':     [(14, 29, ["cDia"]), (14, 30, ["aaaa"]), (9, 29, ["D"]), (9, 30, ["a"])],
}


def head(eyes='open', mouth='tongue'):
    img = BASE
    m = MOUTH[mouth]
    if m:
        img = edit(img, m[2], m[0], m[1])
    for x0, y0, rows in EYES[eyes]:
        img = edit(img, rows, x0, y0)
    return img
