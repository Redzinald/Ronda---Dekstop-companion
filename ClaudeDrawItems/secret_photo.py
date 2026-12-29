"""The photo of a trick he hasn't learned yet: a "?" with a paw print for its dot, on black with a soft grey glow behind it.

    python ClaudeDrawItems/secret_photo.py

- Menu/secret_photo.png: 84 x 56, like the photos in trick_photos.png"""
import os
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'src', 'App', 'Assets', 'Menu', 'secret_photo.png')
W, H = 84, 56
TONES = [(48, 48, 52), (37, 37, 41), (27, 27, 30), (18, 18, 20)]
EDGES = [.42, .72, 1.0]
INK, CREAM, SHADE = (6, 6, 8), (255, 243, 214), (214, 184, 140)
HOOK = ["..######..", ".########.", "####..####", "###....###", "###....###", ".......###", "......####", ".....####.",
        "....####..", "....###...", "....###..."]
PAW = ["...##..##...", "...##..##...", ".#.##..##.#.", "##........##", "##..####..##", "...######...", "..########..",
       "..########..", "...##..##..."]


def glow():
    im = Image.new('RGBA', (W, H)); p = im.load()
    for y in range(H):
        for x in range(W):
            d = (((x - 41.5) / 40) ** 2 + ((y - 27.5) / 30) ** 2) ** .5
            d += .035 if (x + y) % 2 else -.035
            p[x, y] = TONES[sum(d > e for e in EDGES)] + (255,)
    return im


def stamp(im, rows, left, top, size):
    on = {(left + x * size + a, top + y * size + b) for y, row in enumerate(rows) for x, c in enumerate(row) if c == '#'
          for a in range(size) for b in range(size)}
    for x, y in on:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1, 2):
                if (x + dx, y + dy) not in on: im.putpixel((x + dx, y + dy), INK + (255,))
    for x, y in on: im.putpixel((x, y), (CREAM if (x, y + 1) in on else SHADE) + (255,))


def draw():
    im = glow(); stamp(im, HOOK, 32, 11, 2); stamp(im, PAW, 36, 36, 1)
    return im


if __name__ == '__main__':
    draw().save(OUT)
