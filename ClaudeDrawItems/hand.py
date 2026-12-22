"""The mini hand that pets Ronda: a small pixel hand seen from the side, palm down, fingers pointing left (toward
his nose), thumb on our side, a sleeve cuff at the wrist. Hand-placed pixels, outlined like the dog."""
import numpy as np
from PIL import Image

PAL = {'O': (11, 14, 18, 255),
       'h': (255, 230, 206, 255), 'l': (246, 202, 168, 255), 'm': (230, 170, 130, 255), 'd': (194, 124, 94, 255),
       'n': (255, 240, 228, 255),
       'C': (126, 166, 220, 255), 'c': (82, 120, 180, 255), 'k': (54, 82, 134, 255)}
ROWS = [
    "...............OOOOO",
    "..........OOOOOOCCCO",
    ".....OOOOOhhhhhOCccO",
    "...OOhhhhhlllllOCccO",
    "..OnlllllllmmmmOcckO",
    ".OnlmmmmmmlmmmmOcckO",
    ".OllllllllldmmmOckkO",
    ".OOOddddddmmmmdOkkkO",
    "...OlmmmmmmmmdOOOOOO",
    "...OOddmmmmddO......",
    ".....OOOOOOOO.......",
]
ROWS = [r.ljust(20, '.') for r in ROWS]
H, W = len(ROWS), len(ROWS[0])
HAND = np.zeros((H, W, 4), np.uint8)
for y, r in enumerate(ROWS):
    for x, ch in enumerate(r):
        if ch in PAL:
            HAND[y, x] = PAL[ch]
# the palm line the hand rests on (thumb excluded): bottom of the fingers and of the back of the hand
PALM = HAND[..., 3] > 0
PALM[9:, :] = False

if __name__ == '__main__':
    S = 16
    Image.fromarray(HAND).resize((W * S, H * S), Image.NEAREST).save('/tmp/hand.png')
