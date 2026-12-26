"""The menu's toy pictures: the Toys stall and its page, and the toy and its swap button in the Play ball hole.
Also the tennis ball he plays with.

    python ClaudeDrawItems/menu_toys.py

Writes to src/App/Assets/Menu, and props/ball_tennis.png. Names, sizes and places: docs/menu/LOOK_SPEC.md. All shown at 2x, but icon_*
is at its final size, like the other Care icons. A new toy: add it to TOYS.
The toys are the small 3-D models of clothes/collect_models.py, so this needs gcc."""
import math
import sys
from pathlib import Path
import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent / 'clothes'))
import menu_look as look_
import shop

TOYS = {   # in Care, on the tile, on the counter: how big, and how far it's turned
    'tennis': ((.70, 0), (.42, 0), (.24, 0)),
    'rope': ((.60, -.95), (.42, 0), (.225, 0)),       # in Care it slants down to the right, clear of the swap button
    'duck': ((.70, 0), (.42, 0), (.24, 0))}
SWAP = ['.....k...', 'kkkkkkk..', '.....k...', '.........', '...k.....', '..kkkkkkk', '...k.....']

BALL = '8fa31c b6cf2a d6ea3e eef98c fbfdf2 c9cfc0'.split()      # green dark to light, then the seam in light and shade


def toy(key, k, turn=0): return shop.sprite(key, k, droll=turn)


def care_icon(key, k, turn=0):
    """in the middle of the 176 x 100 box"""
    s = toy(key, k, turn); s = s.resize((s.width * 2, s.height * 2), Image.NEAREST); im = Image.new('RGBA', (176, 100))
    im.alpha_composite(s, ((176 - s.width) // 2, (100 - s.height) // 2)); return im


def on_tile(key, k, turn=0):
    """like one picture of clothes_tiles.png"""
    s = toy(key, k, turn); im = Image.new('RGBA', (56, 51)); im.alpha_composite(s, (28 - s.width // 2, 19 - s.height // 2)); return im


def on_counter(key, k, turn=0):
    im = Image.new('RGBA', (22, 24)); shop.put(im, toy(key, k, turn), 11, 24); return im


def swap_button(p):
    b = look_.wood(14, 14, p, 9, 2, False); look_.put(b.im, look_.glyph(SWAP, {'k': p['glyph']}), 2, 3); return b.im


def toys_stall(look, p):
    """the stall in colour, in front of its boards; covers the grey one in ground_shop"""
    im = Image.new('RGBA', (84, 56)); look_.put(im, look_.boards(78, 42, p), 3, 9); im.alpha_composite(shop.stall(look, 'toys', 84, 5)); return im


def tennis_ball(k, turns=8, n=9, sub=5):
    """the 9 x 9 ball he plays with, turned k / turns clockwise"""
    v = (np.arange(n * sub) + .5) / sub - .5 - n // 2; x, y = np.meshgrid(v, v); r = 3.55; q = x * x + y * y; on = q < r * r
    z = np.sqrt(np.maximum(0, r * r - q)); a = 2 * math.pi * k / turns; x, y, z = x / r, y / r, z / r
    across, along = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)
    lit = -.45 * x - .65 * y + .6 * z; colour = np.where(lit > .82, 3, np.where(lit > .25, 2, np.where(lit > -.25, 1, 0)))
    seam = np.abs(np.hypot(across - 1.15, along * .9) - .92) < .17; colour = np.where(seam, np.where(lit > .1, 4, 5), colour); colour[~on] = -1
    cells = np.stack([(colour == i).reshape(n, sub, n, sub).sum((1, 3)) for i in range(6)], -1); body = cells.sum(-1) >= sub * sub / 2
    edge = np.zeros_like(body); edge[1:] |= body[:-1]; edge[:-1] |= body[1:]; edge[:, 1:] |= body[:, :-1]; edge[:, :-1] |= body[:, 1:]
    px = np.zeros((n, n, 4), np.uint8); px[edge] = (*bytes.fromhex('26300a'), 255)
    for i, c in enumerate(BALL): px[body & (cells.argmax(-1) == i)] = (*bytes.fromhex(c), 255)
    return px


if __name__ == '__main__':
    for look, p in look_.P.items():
        toys_stall(look, p).save(look_.MENU / f'stall_toys_{look}.png')
        shop.awning(look, 'toys', 194, 13).save(look_.MENU / f'awning_toys_{look}.png')
        swap_button(p).save(look_.MENU / f'swap_button_{look}.png')
    for key, (care, tile, counter) in TOYS.items():
        care_icon(key, *care).save(look_.MENU / f'icon_{key}.png')
        if key == 'tennis': care_icon(key, *care).save(look_.MENU / 'icon_play.png')       # his first toy: the Play ball button
        on_tile(key, *tile).save(look_.MENU / f'toy_tile_{key}.png')
        on_counter(key, *counter).save(look_.MENU / f'toy_counter_{key}.png')
    Image.fromarray(np.concatenate([tennis_ball(k) for k in range(8)], 1)).save(look_.MENU.parent / 'Sprites/props/ball_tennis.png')
