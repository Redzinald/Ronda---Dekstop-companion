"""Cut the reference sprite (nat.png, 84x67) into rig parts."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import numpy as np
from PIL import Image, ImageDraw

SRC = np.array(Image.open(HERE + '/nat.png').convert('RGBA'))
SH, SW = SRC.shape[:2]

# polygons in source pixel coords (pixel centres)
POLY = {
    'tail':      [(61, 0), (80, 0), (80, 21), (73, 24), (68, 23), (64, 19)],
    'head':      [(0, 14), (31, 14), (31, 27.5), (28, 30), (26.5, 34), (26.5, 39), (25, 42.5), (15, 44.5), (0, 44.5)],
    'ff_paw':    [(0, 51), (12.5, 50), (13.5, 59.5), (0, 59.5)],
    'ff_arm':    [(12.5, 48.5), (24, 47.5), (29.5, 48), (30.5, 53.5), (22, 56.5), (12.5, 57.5)],
    'nf_paw':    [(9.5, 56.5), (20.5, 56.5), (22.5, 59), (22.5, 64.5), (9.5, 64.5)],
    'nf_arm':    [(20.5, 53.5), (38.5, 53.5), (38.5, 58.5), (31, 60.5), (22.5, 61.5), (20.5, 58)],
    'fh_leg':    [(47.5, 40.5), (58.5, 40.5), (58.5, 50), (55.5, 56), (53.5, 59.5), (42.5, 59.5), (42.5, 53.5), (48, 51.5)],
    'nh_leg':    [(58.5, 44), (64, 41.5), (73.5, 40.5), (74.5, 62.5), (60.5, 62.5), (61.5, 52), (58.5, 48)],
}
ORDER = ['tail', 'head', 'ff_paw', 'ff_arm', 'nf_paw', 'nf_arm', 'fh_leg', 'nh_leg']


def poly_mask(pts):
    im = Image.new('L', (SW, SH), 0)
    ImageDraw.Draw(im).polygon([(x, y) for x, y in pts], fill=1)
    return np.asarray(im).astype(bool)


def build():
    opaque = SRC[..., 3] > 0
    taken = np.zeros_like(opaque)
    parts = {}
    for name in ORDER:
        m = poly_mask(POLY[name]) & opaque & ~taken
        taken |= m
        parts[name] = m
    parts['torso'] = opaque & ~taken
    return parts


def part_img(mask):
    """RGBA full-size image of a part (source coords)"""
    a = SRC.copy()
    a[~mask] = 0
    return a


if __name__ == '__main__':
    parts = build()
    cols = {'tail': (255, 0, 255), 'head': (255, 255, 0), 'ff_paw': (0, 255, 255), 'ff_arm': (0, 128, 255),
            'nf_paw': (255, 128, 0), 'nf_arm': (255, 0, 0), 'fh_leg': (0, 255, 0), 'nh_leg': (128, 0, 255),
            'torso': (255, 255, 255)}
    S = 10
    base = Image.new('RGBA', (SW, SH), (162, 204, 130, 255))
    base.alpha_composite(Image.fromarray(SRC, 'RGBA'))
    ov = np.zeros((SH, SW, 4), np.uint8)
    for n, m in parts.items():
        ov[m] = (*cols[n], 110)
    base.alpha_composite(Image.fromarray(ov, 'RGBA'))
    big = base.resize((SW * S, SH * S), Image.NEAREST)
    d = ImageDraw.Draw(big)
    for x in range(0, SW, 5):
        d.line([(x * S, 0), (x * S, SH * S)], fill=(80, 0, 0) if x % 10 == 0 else (150, 90, 90))
        if x % 10 == 0: d.text((x * S + 2, 2), str(x), fill=(0, 0, 0))
    for y in range(0, SH, 5):
        d.line([(0, y * S), (SW * S, y * S)], fill=(80, 0, 0) if y % 10 == 0 else (150, 90, 90))
        if y % 10 == 0: d.text((2, y * S + 2), str(y), fill=(0, 0, 0))
    big.save(HERE + '/seg.png')
