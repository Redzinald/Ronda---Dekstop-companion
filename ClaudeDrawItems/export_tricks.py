"""Rebuild the tricks (give paw, roll over) and the Tricks page's pictures into the app.

    python ClaudeDrawItems/export_tricks.py

Writes trick_paw and trick_roll to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in ronda_anim.json and
their sound cues in sounds.json's clipEvents (both files keep their formatting and every other entry), and draws into
src/App/Assets/Menu/:
    trick_photos.png            420 x 56: a photo of give paw, spin, roll over, high five and backflip, 84 x 56 each, shown 1:1 (not 2x)
    trick_button_day_5f.png     70 x 110, shown at 2x: the Shop's buy_button 24 px narrower, the same 5 looks of 22 rows
    trick_button_night_5f.png
Clothes on the clips: clothes/README.md, Rebuilding."""
import os, sys, json, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import tricks as T
import high_five as H
import flip as FL

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
MENU = os.path.join(ASSETS, 'Menu')

PW, PH = 84, 56
SKY, SKY_LOW, HILL, GRASS, GRASS_DK = (176, 216, 232), (204, 231, 236), (150, 196, 138), (112, 172, 86), (96, 154, 74)
WHITE = (255, 255, 255, 255)


def load(path):
    return np.array(Image.open(path).convert('RGBA'))


def backdrop(ground):
    a = np.full((PH, PW, 4), 255, np.uint8)
    for y in range(PH):
        for x in range(PW):
            hill = ground - 9 + round(3 * math.sin(x / 13 + 1) + 1.5 * math.sin(x / 6))
            c = SKY if y < ground - 26 or (y < ground - 22 and (x + y) % 2) else SKY_LOW
            if y >= hill:
                c = HILL
            if y >= ground:
                c = GRASS if (x * 7 + y * 13) % 11 else GRASS_DK
            a[y, x, :3] = c
    return a


def turn_arrow(a, right):
    """one of the two white arrows around him in the spin photo; the right one points up"""
    def dot(x, y):
        a[y, PW - 1 - x if right else x] = WHITE
    for x, y in [(9, 16), (7, 18), (6, 20), (5, 23), (5, 26), (5, 29), (6, 32), (7, 34), (9, 36)]:
        for dx in (0, 1):
            for dy in (0, 1, 2):
                dot(x + dx, y + dy)
    tip, s = (14, -1) if right else (38, 1)
    for dx, dy in [(-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0), (3, 0), (3, -s), (3, -2 * s), (3, -3 * s), (3, -4 * s), (2, -s), (2, -2 * s),
                   (1, -s)]:
        dot(9 + dx, tip + dy)
    dot(10, tip + 1)


def photo(frame, ground, top=None, spin=False):
    """him facing right in front of the backdrop, his head at row top, or standing on the grass"""
    f = frame[:, ::-1]
    ys, xs = np.nonzero(f[..., 3])
    dx = PW // 2 - (int(xs.min()) + int(xs.max()) + 1) // 2
    dy = top - int(ys.min()) if top is not None else ground + 4 - int(ys.max())
    a = backdrop(ground)
    if spin:
        turn_arrow(a, False)
        turn_arrow(a, True)
    for y, x in zip(ys, xs):
        if 0 <= y + dy < PH and 0 <= x + dx < PW:
            a[y + dy, x + dx] = f[y, x]
    return a


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    clips = {name: draw() for name, draw in T.CLIPS.items()}
    for name, fr in clips.items():
        for k, f in enumerate(fr):
            ys, xs = np.nonzero(f[..., 3])
            assert ys.max() <= 92 and xs.min() >= 0 and xs.max() <= 95, f'{name} frame {k} leaves the frame'
        assert np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'
        Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(STRIPS, f'{name}.png'))
        anim['clips'][name] = {'file': f'strips/{name}.png', 'frames': len(fr), 'fps': T.FPS, 'loop': False, 'movePxPerFrame': [0] * len(fr)}
        sounds['clipEvents'][name] = T.SOUNDS[name]
        print(f'{name}: {len(fr)} frames at {T.FPS} fps')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')

    spin = load(os.path.join(STRIPS, 'happy_spin.png'))[:, 4 * 96:5 * 96]
    photos = [photo(clips['trick_paw'][12], 60, top=3), photo(spin, 60, top=3, spin=True), photo(clips['trick_roll'][13], 46),
              photo(H.hit()[2], 60, top=3), photo(FL.flip()[15], 51, top=0)]
    Image.fromarray(np.concatenate(photos, 1)).save(os.path.join(MENU, 'trick_photos.png'))
    for look in ('day', 'night'):
        b = load(os.path.join(MENU, f'buy_button_{look}_5f.png'))
        Image.fromarray(np.concatenate([b[:, :35], b[:, -35:]], 1)).save(os.path.join(MENU, f'trick_button_{look}_5f.png'))


if __name__ == '__main__':
    main()
