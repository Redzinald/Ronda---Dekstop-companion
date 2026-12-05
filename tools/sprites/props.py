"""Props in Ronda's pixel style: food bowl with kibble, red rubber ball."""
import numpy as np

def _hx(h):
    h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)

COL = {
    'a': _hx('#030405'),            # outline (same as the dog)
    'R': _hx('#ef6f7c'), 'r': _hx('#c23b4a'), 'd': _hx('#7a1f2b'), 'D': _hx('#4e1219'),
    'W': _hx('#fefefc'),
    'h': _hx('#572e1b'), 'p': _hx('#916343'), 'q': _hx('#be875a'), 'j': _hx('#6e402b'),
    's': _hx('#c2c9cf'), 'S': _hx('#86929a'),
}

# food bowl, 24x10, rim seen slightly from above with a kibble mound
BOWL = [
    "........jphpqhpj........",
    "......hpqjhpqphjqh......",
    "....aahjphqjpqhjphaa....",
    "..aRRRRRRRRRRRRRRRRRRa..",
    ".aRrrrrrrrrrrrrrrrrrrRa.",
    ".arrrrrrrrrrrrrrrrrrrra.",
    "..arrrrrrrrrrrrrrrrrra..",
    "..adrrrrrrrrrrrrrrrrda..",
    "...addddddddddddddddda..",
    "....aaaaaaaaaaaaaaaaa...",
]
# red rubber ball, 9x9
BALL = [
    "..aaaaa..",
    ".aRRrrra.",
    "aRWRrrrda",
    "aRRrrrrda",
    "arrrrrrda",
    "arrrrrdda",
    "arrrrddda",
    ".adddDDa.",
    "..aaaaa..",
]


def sprite(rows):
    h, w = len(rows), max(len(r) for r in rows)
    a = np.zeros((h, w, 4), np.uint8)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in COL:
                a[y, x] = COL[ch]
    return a


BOWL_IMG = sprite(BOWL)
BALL_IMG = sprite(BALL)
