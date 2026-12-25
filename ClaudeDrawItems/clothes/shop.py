"""The Shop's front page: three market stalls, the snacks you buy and the clothes on the Clothing stall.

    python ClaudeDrawItems/clothes/shop.py

Writes to src/App/Assets/Menu, all shown at 2x:
stall_snacks_<day|night>.png     184 x 56   empty, the snacks go on the counter
stall_clothing_<day|night>.png    84 x 56   empty, three pieces go on the counter
stall_toys_off_<day|night>.png    84 x 56   the toys, greyed out: not available yet
stall_pieces.png                 37 of 36 x 37, in the order of ClothesCatalog.Pieces, standing on the bottom row
snack_amounts.png                 9 of 44 x 37, for 1 to 9 bones: 3 snacks a bone, a bucket holds 9
snack_button_<day|night>_5f.png   the Buy plate (buy_button) 64 wide instead of 94

The goods are the small 3-D models of collect_models.py, so this needs gcc."""
import json
import re
from pathlib import Path
import numpy as np
from PIL import Image
import collect_models as M

REPO = Path(__file__).resolve().parents[2]
MENU = REPO / 'src/App/Assets/Menu'
AWNING = {   # outline, top edge, cream, cream shade, then the colour and its shade
    'day': dict(o='3a2113', b='f0c68a', d='fff3dc', f='e2cfa8', wood='be8446', clothing=('cf4436', 'a83328'), snacks=('e09a2c', 'b9761b'), toys=('3f7fc4', '2f629b')),
    'night': dict(o='15101c', b='b0845f', d='b9a98c', f='93836a', wood='6f4a35', clothing=('8a3340', '6b2634'), snacks=('95662c', '744c20'), toys=('385a92', '2a4470'))}
LETTER = {'3a2113': 'o', 'f0c68a': 'b', 'cf4436': 'c', 'fff3dc': 'd', 'a83328': 'e', 'e2cfa8': 'f'}      # awning_day.png
STALL_H, FLOOR = 56, 50                             # the counter's top row; goods stand on it
rgb = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
picture = lambda name: np.array(Image.open(MENU / f'{name}.png').convert('RGBA'))


def awning(mode, kind, width, stripes):
    """awning_day.png with other stripe widths (its flat middles stretched) and colours"""
    pal, full = AWNING[mode], picture('awning_day'); out = np.zeros((13, width, 4), np.uint8)
    edge = [round(i * (width + 1) / stripes) for i in range(stripes + 1)]
    for i in range(stripes):
        s = full[:, 15 * (0 if i == 0 else 12 if i == stripes - 1 else 2 if i % 2 == 0 else 1):][:, :15]
        w = edge[i + 1] - edge[i] - (i == stripes - 1); m = s.shape[1] // 2; more = w - s.shape[1]
        out[:, edge[i]:edge[i] + w] = np.concatenate([s[:, :m], np.repeat(s[:, m:m + 1], more, 1), s[:, m:]], 1) if more >= 0 else np.concatenate([s[:, :m + more], s[:, m:]], 1)
    for y, x in np.argwhere(out[..., 3] > 0):
        k = LETTER['%02x%02x%02x' % tuple(out[y, x, :3])]; out[y, x] = (*rgb(pal[kind][k == 'e'] if k in 'ce' else pal[k]), 255)
    return Image.fromarray(out)


def sprite(key, k, **turn):
    a = Image.fromarray(M.draw(key, 96, 96, 48, 48, k=k, aa=4, **turn)); return a.crop(a.getbbox())


def put(im, s, cx, bottom): im.alpha_composite(s, (round(cx - s.width / 2), bottom - s.height))


def biscuit(k, roll): return sprite('biscuit', k, droll=roll - .5)


def pile(im, n, cx, bottom, k):
    """three biscuits, or six"""
    b = [biscuit(k, .12), biscuit(k, -.14), biscuit(k, .05)]; w, h = b[0].width, b[2].height
    up = round(h * (.62 if n == 3 else .60))
    spots = ((0, -.36, 0), (1, .36, 0), (2, 0, up)) if n == 3 else ((1, -.56, 0), (0, .56, 0), (2, 0, 0), (0, -.28, up), (1, .30, up), (2, 0, 2 * up - 1))
    for i, dx, dy in spots: put(im, b[i], cx + dx * w, bottom - dy)


def bucket(im, cx, bottom, k):
    """the back rim, then the biscuits, then the front"""
    g = sprite('bucket', k); w, h = g.size; left, top = round(cx - w / 2), bottom - h; full = Image.new('RGBA', im.size)
    for dx, up, roll in ((.0, .74, 1.62), (-.22, .60, 1.95), (.22, .62, 1.22), (-.10, .36, 1.72), (.13, .38, 1.42)):
        b = biscuit(k * .60, roll); full.alpha_composite(b, (round(cx + dx * w - b.width / 2), max(0, round(top + h * .20 - up * b.height))))
    a = np.array(g); y, x = np.mgrid[:h, :w]; ry = h * .135
    a[y < ry + ry * np.sqrt(np.clip(1 - ((x - w / 2 + .5) / (w / 2)) ** 2, 0, 1)) - 1] = 0
    im.alpha_composite(g, (left, top)); im.alpha_composite(full); im.alpha_composite(Image.fromarray(a), (left, top))


def amount(bones):
    """what you get for that many bones: a bucket for every three, the rest in a pile"""
    im = Image.new('RGBA', (44, 37)); n, rest = divmod(bones, 3); f = 37
    if n == 0: pile(im, 3 * rest, 22, f, .30 if rest == 1 else .25)
    if n == 1: bucket(im, 14 if rest else 22, f, .40 if rest else .42)
    if n == 2: back = f - 2 if rest else f; bucket(im, 12 if rest else 11, back, .37); bucket(im, 32 if rest else 33, back, .37)
    if n == 3: bucket(im, 10, f - 3, .33); bucket(im, 34, f - 3, .33); bucket(im, 22, f, .36)
    if n and rest: pile(im, 3 * rest, 22 if n == 2 else 33 if rest == 1 else 31, f, {(1, 1): .17, (1, 2): .155, (2, 1): .20, (2, 2): .17}[n, rest])
    return im


def stall(mode, kind, width, stripes):
    pal, beam = AWNING[mode], picture(f'beam_{mode}'); px = np.zeros((STALL_H, width, 4), np.uint8)
    for x in (1, width - 4) if kind == 'snacks' else (3, width - 6):
        for dx, c in enumerate((pal['o'], pal['wood'], pal['o'])): px[10:FLOOR + 1, x + dx] = (*rgb(c), 255)
    im = Image.fromarray(px); im.alpha_composite(Image.fromarray(np.concatenate([beam[:, :4], np.repeat(beam[:, 50:51], width - 8, 1), beam[:, -4:]], 1)), (0, FLOOR))
    if kind == 'toys':
        c, f = width / 2, FLOOR + 1
        put(im, sprite('disc', .40, dpitch=.28, droll=.18), c - 2, f - 3); put(im, sprite('tennis', .27), c - 19, f); put(im, sprite('duck', .36), c + 13, f)
    im.alpha_composite(awning(mode, kind, width, stripes)); return im


def greyed(im):
    """like BitmapExtensions.ToGreyscale, and paler"""
    a = np.array(im).astype(float); a[..., :3] = np.round(a[..., :3] @ (.299, .587, .114))[..., None]; a[..., 3] = np.round(a[..., 3] * .55); return Image.fromarray(a.astype(np.uint8))


FIT = dict(head=(27, 30), face=(28, 17), neck=(24, 28), body=(33, 33), paws=(27, 28))                 # how big a piece may get


def pieces():
    keys = {i['piece']: i['key'] for i in json.loads((REPO / 'src/App/Assets/Sprites/wear.json').read_text(encoding='utf-8'))['items']}
    catalog = re.findall(r'new\(ClothesPiece\.(\w+), ClothesPart\.(\w+), \[', (REPO / 'src/Core/Clothes/ClothesCatalog.cs').read_text(encoding='utf-8'))
    out = Image.new('RGBA', (36 * len(catalog), 37))
    for i, (piece, part) in enumerate(catalog):
        w, h = FIT[part.lower()]; full = sprite(keys[piece], 1.); k = min(w / full.width, h / full.height); s = sprite(keys[piece], k)
        while s.width > w + 1 or s.height > h + 1: k *= .98; s = sprite(keys[piece], k)
        put(out, s, 36 * i + 18, 37)
    return out


if __name__ == '__main__':
    for mode in ('day', 'night'):
        stall(mode, 'snacks', 184, 11).save(MENU / f'stall_snacks_{mode}.png')
        stall(mode, 'clothing', 84, 5).save(MENU / f'stall_clothing_{mode}.png')
        greyed(stall(mode, 'toys', 84, 5)).save(MENU / f'stall_toys_off_{mode}.png')
        plate = picture(f'buy_button_{mode}_5f'); Image.fromarray(np.concatenate([plate[:, :32], plate[:, -32:]], 1)).save(MENU / f'snack_button_{mode}_5f.png')
    row = Image.new('RGBA', (44 * 9, 37))
    for i in range(9): row.alpha_composite(amount(i + 1), (44 * i, 0))
    row.save(MENU / 'snack_amounts.png'); pieces().save(MENU / 'stall_pieces.png')
