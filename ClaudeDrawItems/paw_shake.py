"""Give paw with your own hand: he holds his paw out, your cursor is a hand, you take the paw and shake it.

    paw_up          (11)  sits down, looks up, lifts his paw: the start of tricks.py's trick_paw
    paw_offer_loop  (32)  holds it out and waits for your hand: slow wag, a small "come on" lift of the paw, a blink
    paw_hold_0..16  (6)   his paw in your hand, one loop per height: 0 = 6 px above where he offers it, 6 = there, 16 = 10 px below
    paw_down        (11)  paw down, gets up: the end of trick_paw, ends on the idle rest pose

All are 16 fps and stay in place. The hands are not in the clips: the app draws them over him, like the biscuit.
Hands: seen from the side, coming from the left (he faces left), palm up, thumb on our side, hand.py's palette.
export_paw_shake.py puts them into the app."""
import numpy as np
import tricks as T
from hand import PAL

OPEN = [
    ".........OOO............",
    "........OnhhO...........",
    "........OhhlO...........",
    "OOOOO...OhllO.......OO..",
    "OCCCO..OhhlmO.....OOnhO.",
    "OCccOOOhhllmOOOOOOhhhlO.",
    "OCccOhhhlllmdnhhhhhhllO.",
    "OCccOhllllmdhllllllllO..",
    "OCckOlllllmmlllllllmO...",
    "OcckOlmmmmmmmmmmmmdO....",
    "OkkkOmmmmmmdddddOOO.....",
    "OOOOOOddddddOOOO........",
    "......OOOOOO............",
]
# the palm is under his paw, the thumb over his toes; his paw shows in the gap between them
HOLD = [
    "..........OOOOO.....",
    "OOOOO...OOnhhhlO....",
    "OCCCO.OOhhhllllmO...",
    "OCccOOhhhllllmmdO...",
    "OCccOhhhllmmOOOO....",
    "OCccOhhlllmO........",
    "OCckOhlllmmO........",
    "OCckOlllmmmdO....OO.",
    "OcckOllmmmllnOOOOhlO",
    "OkkkOlmmmllllhhhhllO",
    "OOOOOOmmmlllllllllO.",
    "......OdmmmmmmmmdO..",
    ".......OOdddddddO...",
    ".........OOOOOOO....",
]
PALM = (14, 7)                                              # the pixel of OPEN at the cursor
GRIP = (14, 7)                                              # the pixel of HOLD on the middle of his paw
HIGHEST, LOWEST = -6, 10                                    # how far you can lift and lower his paw, px
POSES = LOWEST - HIGHEST + 1
OFFERED = -HIGHEST                                          # the hold clip at the height he offers it

# his paw from high to low: (px down, elbow, wrist, heel, angle); 0 is where trick_paw holds it
KEYS = [(HIGHEST, (35.6, 65.8), (25.8, 57), (20.4, 59), 2), (0, *T.HELD), (4, *T.held(4)),
        (LOWEST, (36.4, 67), (26.6, 67.6), (22.6, 75), -34)]
LIFT = [0] * 12 + [-1, -2, -2, -1, 0, 0, -1, -2, -1] + [0] * 11          # the "come on"
OFFER_WAG = [-92, -91, -89, -87, -86, -87, -89, -91]


def picture(rows):
    a = np.zeros((len(rows), len(rows[0]), 4), np.uint8)
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in PAL:
                a[y, x] = PAL[c]
    return a


def pose(down):
    for a, b in zip(KEYS, KEYS[1:]):
        if a[0] <= down <= b[0]:
            t = (down - a[0]) / (b[0] - a[0])
            def mix(p, q):
                return tuple(map(mix, p, q)) if isinstance(p, tuple) else p + (q - p) * t
            return tuple(map(mix, a[1:], b[1:]))


def paw_middle(down):
    """the middle of his paw in his 96 px frame, where your hand takes it"""
    _, _, heel, ang = pose(down)
    return T.rot((heel[0] - 5, heel[1] - 1.5), heel, ang)


def hold(down):
    n = (down - HIGHEST) / (LOWEST - HIGHEST)
    return [T.sit(mouth='tongue', eyes='half' if down >= 5 or down <= -4 else 'open', head=(0, -2 + round(n * 2.4)),
                  tilt=8 - 4 * n, paw=pose(down), tail=wag, ear=2 + 9 * n) for wag in T.WAG]


def offer():
    return [T.sit(eyes='closed' if i in (5, 6) else 'open', head=(0, -1), tilt=6 + (d < 0), paw=pose(d),
                  tail=OFFER_WAG[i // 2 % 8], ear=3) for i, d in enumerate(LIFT)]


CLIPS = dict(paw_up=T.paw_up, paw_offer_loop=offer,
             **{f'paw_hold_{i}': (lambda d=HIGHEST + i: hold(d)) for i in range(POSES)}, paw_down=T.paw_down)
FPS = 16
HELD_AT = {'paw_offer_loop': LIFT, **{f'paw_hold_{i}': [HIGHEST + i] * len(T.WAG) for i in range(POSES)}}   # clip -> px down on each frame
