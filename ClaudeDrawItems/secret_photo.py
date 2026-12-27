"""The photo of a trick he hasn't learned yet: a "?" with a paw print for its dot, over the photos' hills at night.

    python ClaudeDrawItems/secret_photo.py

- Menu/secret_photo.png: 84 x 56, like the photos in trick_photos.png"""
import math, os, random
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'src', 'App', 'Assets', 'Menu', 'secret_photo.png')
W, H = 84, 56
SKY = [(22, 27, 48), (31, 38, 64), (42, 51, 80)]
FAR_HILL, NEAR_HILL = (17, 22, 38), (12, 16, 28)
INK, CREAM, SHADE = (10, 13, 24), (255, 243, 214), (214, 184, 140)
STAR, GLOW = (170, 182, 214), (84, 98, 140)
HOOK = ["..######..", ".########.", "####..####", "###....###", "###....###", ".......###", "......####", ".....####.",
        "....####..", "....###...", "....###..."]
PAW = ["...##..##...", "...##..##...", ".#.##..##.#.", "##........##", "##..####..##", "...######...", "..########..",
       "..########..", "...##..##..."]


def night():
    im = Image.new('RGBA', (W, H)); p = im.load()
    for y in range(H):
        for x in range(W):
            c = SKY[0] if y < 20 else SKY[1] if y < 38 else SKY[2]
            if 18 <= y < 20 and (x + y) % 2: c = SKY[1]
            if 36 <= y < 38 and (x + y) % 2: c = SKY[2]
            p[x, y] = c + (255,)
    for x in range(W):
        for y in range(int(49 - 4 * math.sin((x + 8) / 16)), H): p[x, y] = FAR_HILL + (255,)
        for y in range(int(52 + 2 * math.sin(x / 13)), H): p[x, y] = NEAR_HILL + (255,)
    return im


def stars(im):
    r = random.Random(4)
    for i in range(9):
        x, y = r.randrange(4, W - 4), r.randrange(3, 34)
        if 26 < x < 58: continue
        im.putpixel((x, y), STAR + (255,))
        if i % 3 == 0:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): im.putpixel((x + dx, y + dy), GLOW + (255,))
            im.putpixel((x, y), CREAM + (255,))


def stamp(im, rows, left, top, size):
    on = {(left + x * size + a, top + y * size + b) for y, row in enumerate(rows) for x, c in enumerate(row) if c == '#'
          for a in range(size) for b in range(size)}
    for x, y in on:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1, 2):
                if (x + dx, y + dy) not in on: im.putpixel((x + dx, y + dy), INK + (255,))
    for x, y in on: im.putpixel((x, y), (CREAM if (x, y + 1) in on else SHADE) + (255,))


def draw():
    im = night(); stars(im); stamp(im, HOOK, 32, 6, 2); stamp(im, PAW, 36, 31, 1)
    return im


if __name__ == '__main__':
    draw().save(OUT)
