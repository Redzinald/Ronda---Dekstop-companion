"""The lines that pop out of the squeaky duck -> src/App/Assets/Sprites/props/squeak_lines.png
Cells of 48 x 48 with the duck's middle in the centre. 5 columns: 1/16 s each. 9 rows: up, in front (facing left), in front on the floor; each small, normal, long."""
import math, os
from PIL import Image

SIZE, INK, WHITE = 48, (42, 26, 46, 255), (251, 249, 255, 255)
FANS = [(-130, -90, -50), (-140, 180, 140), (180, -150, -120)]
LENGTHS = [
    [(10, 11), (11, 13), (13, 15), (15, 16), (16, 16)],
    [(10, 12), (11, 15), (13, 17), (15, 18), (17, 18)],
    [(10, 13), (11, 17), (13, 20), (16, 22), (20, 22)],
]


def cell(fan, start, end):
    im, dots = Image.new('RGBA', (SIZE, SIZE)), set()
    for degrees in fan:
        t, n = math.radians(degrees), max(1, (end - start) * 3)
        for k in range(n + 1):
            r = start + (end - start) * k / n
            dots.add((math.floor(SIZE / 2 + r * math.cos(t)), math.floor(SIZE / 2 + r * math.sin(t))))
    for x, y in dots:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if 0 <= x + dx < SIZE and 0 <= y + dy < SIZE:
                im.putpixel((x + dx, y + dy), INK)
    for dot in dots:
        im.putpixel(dot, WHITE)
    return im


if __name__ == '__main__':
    sheet = Image.new('RGBA', (SIZE * 5, SIZE * 9))
    for f, fan in enumerate(FANS):
        for l, steps in enumerate(LENGTHS):
            for s, (a, b) in enumerate(steps):
                sheet.paste(cell(fan, a, b), (s * SIZE, (f * 3 + l) * SIZE))
    sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../src/App/Assets/Sprites/props/squeak_lines.png'))
