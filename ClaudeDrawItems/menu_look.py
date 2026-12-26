"""The menu's look "under the grass": earth, planks, holes, wooden plates and buttons, day and night.

    python ClaudeDrawItems/menu_look.py

Writes to src/App/Assets/Menu, all shown at 2x. Names, sizes, frames and places: docs/menu/LOOK_SPEC.md.
Reads bone.png and the stall_*.png of clothes/shop.py from the same folder."""
import math
import random
from pathlib import Path
import numpy as np
from PIL import Image

MENU = Path(__file__).resolve().parents[1] / 'src/App/Assets/Menu'
W, H = 214, 317                                     # the card
GROUND_Y, TABS_Y, TABS_H = 140, 108, 41
P = {'day': dict(card='2b1a0e', wo='3a2113', wl='f0c68a', wf='d09556', wg='bf8348', wh='d79f60', wd='b4773f', nail='5d666e',
                 co='3a2113', cl='fffaf0', cf='f8edda', cd='e2cda6', tile='f8edda', flat='c79a5f', flatl='d6ab70', flatd='b08349',
                 ao='1c3a1b', al='7dbb68', af='3f8040', ad='244f26', son=('2c5a2c', '4d9a4a', '5fb35a'), glyph='2e180b',
                 s0='5f3d25', s1='523319', s2='6d4a2e', s3='462b17', hole='3b2415', hole2='2d1a0e', rim='7d5636',
                 stone='8d979f', stonel='b9c3ca', stoned='5f6a73', wall=('e3c08b', 'cfa569', 'edd0a0')),
     'night': dict(card='0c0812', wo='15101c', wl='b0845f', wf='825b45', wg='744f3e', wh='8c644b', wd='6b4838', nail='4b5470',
                   co='15101c', cl='fff3d6', cf='e9d5b0', cd='c9ae84', tile='d9c49c', flat='6b4838', flatl='7a5444', flatd='563929',
                   ao='3a2408', al='fff0c4', af='ffc861', ad='b5761b', son=('8a5a18', 'e0a23c', 'f0b850'), glyph='fff3d6',
                   s0='33263a', s1='2a1f31', s2='3e2f45', s3='231929', hole='1d1523', hole2='150e1a', rim='514058',
                   stone='56607e', stonel='76819f', stoned='3b4460', wall=('a9784a', '8f6238', 'b98a59'))}
CLEAR = (0, 0, 0, 0)
rgba = lambda c: tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


class Art:
    def __init__(self, w, h):
        self.im = Image.new('RGBA', (w, h), CLEAR); self.p = self.im.load(); self.w, self.h = w, h

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h: self.p[x, y] = rgba(c) if isinstance(c, str) else c

    def rect(self, x, y, w, h, c):
        for j in range(y, y + h):
            for i in range(x, x + w): self.px(i, j, c)


def put(im, o, x, y): im.alpha_composite(o.im if isinstance(o, Art) else o, (x, y))
def shade(im, x, y, w, h, a): im.alpha_composite(Image.new('RGBA', (w, h), (0, 0, 0, a)), (x, y))
def picture(name): return Image.open(MENU / f'{name}.png').convert('RGBA')


def stack(frames):
    w, h = max(f.width for f in frames), frames[0].height; im = Image.new('RGBA', (w, h * len(frames)), CLEAR)
    for i, f in enumerate(frames): im.alpha_composite(f, (0, i * h))
    return im


# ---- plates and wood

def plate(w, h, o, l, f, d, edge=3, down=0):
    """a raised plate: outline, light top edge, thick lower edge; `down` rows lower when pressed"""
    a = Art(w, h); t = down; a.rect(0, t, w, h - t, o); a.rect(1, t + 1, w - 2, h - t - 2, f); a.rect(1, t + 1, w - 2, 1, l)
    e = max(1, edge - down); a.rect(1, h - 1 - e, w - 2, e, d)
    for x in (0, w - 1):
        for y in (t, h - 1): a.px(x, y, CLEAR)
    return a


def cream(w, h, p, edge=3, down=0): return plate(w, h, p['co'], p['cl'], p['cf'], p['cd'], edge, down)
def accent(w, h, p, edge=3, down=0): return plate(w, h, p['ao'], p['al'], p['af'], p['ad'], edge, down)
def flat(w, h, p): return plate(w, h, p['wo'], p['flatl'], p['flat'], p['flatd'], 1)


def wood(w, h, p, seed, edge=2, nails=True):
    r = random.Random(seed); a = plate(w, h, p['wo'], p['wl'], p['wf'], p['wd'], edge)
    for _ in range(max(2, w * h // 110)):
        y = r.randint(3, max(3, h - edge - 3)); x = r.randint(2, max(2, w - 8)); n = r.randint(4, max(5, w // 3)); c = p[r.choice(['wg', 'wh', 'wg'])]
        a.rect(x, y, min(n, w - 2 - x), 1, c)
    if nails:
        for x in (2, w - 3): a.px(x, 3, p['nail'])
    return a


def glyph(rows, colours):
    a = Art(max(map(len, rows)), len(rows))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in colours: a.px(x, y, colours[c])
    return a


def faint(a): a.im.putalpha(a.im.getchannel('A').point(lambda v: v * 90 // 255)); return a


INK = {'k': '2a1a10', 'w': 'fffaf0', 'c': 'e9d3a8', 'r': 'd8433a', 'R': 'a82c2a', 'b': '4f8fd0', 'B': '3569a4', 'l': '8fc0ec', 'g': '9aa5ad', 'G': '66717a', 'h': 'd3dbe0', 'n': 'b4773f', 'm': 'f0c68a', 't': 'd09556'}
ICON = {k: glyph(v, INK) for k, v in {
    'care': ['...kkk.kkk...', '...kwk.kwk...', 'kkkkwk.kwkkkk', 'kwwkkk.kkkwwk', 'kkwwkkkkkwwkk', '.kkkkwwwkkkk.', '...kwwwwwk...', '..kwwwwwwwk..', '..kwwwwwwwk..', '..kcwwcwwck..', '..kkcckcckk..', '....kk.kk....'],
    'tricks': ['....kkkkk....', '..kkrrwwwkk..', '.krrkkkkkwwk.', '.krk.....kwk.', 'kwk.......krk', 'kwk.......krk', 'kwk.......krk', '.krk.....kwk.', '.krrkkkkkwwk.', '..kkwwrrrkk..', '....kknkk....', '....kknkk....'],
    'shop': ['..kkkkkkkkk..', '.krwwrrrwwrk.', '.krwwrrrwwrk.', 'krrwwrrrwwrrk', 'krrwwrrrwwrrk', 'kRkccRRRcckRk', '.kkkkkkkkkkk.', '..kt.....tk..', '..kt.....tk..', '.kkkkkkkkkkk.', '.kmtttttttnk.', '.kkkkkkkkkkk.'],
    'clothes': ['...kk...kk...', '..klbkkkbbk..', '.klbbbbbbbbk.', 'klbbbbbbbbbBk', 'kbbkbbbbbkbBk', 'kbk.kbbbBk.kk', '.k..kbbbBk...', '....kbbbBk...', '....kbbbBk...', '....kbbbBk...', '....kBBBBk...', '....kkkkkk...'],
    'stats': ['....kkkkkk...', '....kmmmmk...', '....kttkkk...', '....kttttk...', '....kttkkk...', '....kttttk...', '....kttkkk...', '....kttttk...', '....kttkkk...', '....kttttk...', '....knnnnk...', '....kkkkkk...'],
    'gear': ['....kkk....', '.kk.khk.kk.', '.khkkgkkhk.', '..kgggggk..', 'kkkgkkkgkkk', 'khggk.kggGk', 'kkkgkkkgkkk', '..kgggggk..', '.kgkkGkkGk.', '.kk.kGk.kk.', '....kkk....'],
    'close': ['kk.....kk', 'kwk...kwk', '.kwk.kwk.', '..kwkwk..', '...kwk...', '..kwkwk..', '.kwk.kwk.', 'kwk...kwk', 'kk.....kk']}.items()}
SIGNS = {'<': ['....k', '...kk', '..kk.', '.kk..', 'kk...', '.kk..', '..kk.', '...kk', '....k'], '-': ['kkkkkkkk'] * 2, '+': ['...kk...'] * 3 + ['kkkkkkkk'] * 2 + ['...kk...'] * 3}
SIGNS['>'] = [row[::-1] for row in SIGNS['<']]
PLAY = ['k...', 'kk..', 'kkk.', 'kkkk', 'kkk.', 'kk..', 'k...']


# ---- the card's edge

def masks(w, h, steps=(5, 3, 2, 1, 1)):
    """the card with stepped corners, and the same without its 1 px edge"""
    full = np.ones((h, w), bool)
    for y, n in enumerate(steps):
        for x in range(n): full[np.ix_((y, h - 1 - y), (x, w - 1 - x))] = False
    pad = np.pad(full, 1); inside = np.ones_like(full)
    for dy in (0, 1, 2):
        for dx in (0, 1, 2): inside &= pad[dy:h + dy, dx:w + dx]
    return full, inside


FULL, INSIDE = masks(W + 2, H + 2)
CARD = INSIDE[1:-1, 1:-1]


def tail(p):
    a = Art(15, 22)
    for y in range(22):
        n = int(round(14 - (abs(y - 10.5) - .5) * 1.36))
        for x in range(n + 1): a.px(x, y, p['card'] if x == n or y in (0, 21) else p['s0'])
    return a


# ---- earth

def soil(w, h, p, seed):
    r = random.Random(seed); a = Art(w, h); a.rect(0, 0, w, h, p['s0'])
    for _ in range(w * h // 34):
        x, y = r.randint(0, w), r.randint(0, h); c = p[r.choice(['s1', 's1', 's2'])]
        a.rect(x, y, r.choice([1, 2, 2, 3, 4]), 1, c)
        if r.random() < .35: a.rect(x + 1, y + 1, r.choice([1, 2]), 1, c)
    return a


def stone(p, w, h):
    a = Art(w, h); cx, cy = (w - 1) / 2, (h - 1) / 2
    for y in range(h):
        for x in range(w):
            if ((x - cx) / (w / 2)) ** 2 + ((y - cy) / (h / 2)) ** 2 <= 1: a.px(x, y, p['stonel'] if y < h * .34 and x < w * .7 else p['stone'] if y < h * .67 else p['stoned'])
    return a


def hole(w, h, p, seed):
    """a hole he dug: dark, with a crumbly rim and loose earth along the lower edge"""
    r = random.Random(seed); a = Art(w, h); round_ = 12

    def rough(n, most):
        v, out = 0, []
        for _ in range(n):
            if r.random() < .28: v = max(0, min(most, v + r.choice([-1, 1])))
            out.append(v)
        return out
    top, bottom, left, right = rough(w, 3), rough(w, 2), rough(h, 2), rough(h, 2); inside = np.zeros((h, w), bool)
    for y in range(h):
        for x in range(w):
            if y < 1 + top[x] or y >= h - 1 - bottom[x] or x < 1 + left[y] or x >= w - 1 - right[y]: continue
            dx, dy = max(round_ - x, x - (w - 1 - round_), 0), max(round_ - y, y - (h - 1 - round_), 0)
            inside[y, x] = dx * dx + dy * dy <= round_ * round_ + 6
    for y in range(h):
        for x in range(w):
            if inside[y, x]: a.px(x, y, p['hole2'] if y < 4 or not inside[y - 3:y, x].all() else p['hole'])
            elif inside[max(0, y - 1):y + 2, max(0, x - 1):x + 2].any(): a.px(x, y, p['rim'] if y > h * .45 else p['s3'])
    for _ in range(w // 5):
        x = r.randint(6, w - 8); y = h - 4 - r.randint(0, 2)
        if inside[min(h - 1, y), x]: a.rect(x, y, r.choice([1, 2]), 1, p['s2'])
    return a


def boards(w, h, p):
    """the light wall behind him and behind the goods"""
    face, line, light = p['wall']; a = Art(w, h); a.rect(0, 0, w, h, face); r = random.Random(4)
    for y in range(9, h, 10): a.rect(0, y, w, 1, line); a.rect(0, y + 1, w, 1, light)
    for y in range(0, h, 10): a.rect(r.randint(20, w - 20), y, 1, min(9, h - y), line)
    for _ in range(w * h // 160): a.rect(r.randint(0, w - 7), r.randint(0, h - 1), r.randint(3, 6), 1, line if r.random() < .5 else light)
    return a


STONES = ((3, 160, 6, 5), (205, 172, 7, 5), (2, 214, 5, 4), (206, 232, 6, 6), (12, 304, 11, 7), (52, 308, 6, 4), (150, 305, 8, 5), (196, 303, 10, 7), (4, 276, 6, 5))
FEW_STONES = ((2, 160, 6, 5), (206, 172, 6, 5), (2, 214, 5, 4), (206, 240, 6, 6))       # pages that need the bottom


def earth(p, holes=(), full=True):
    im = soil(W, H, p, 11).im
    for x, y, w, h, seed in holes: put(im, hole(w, h, p, seed), x, y)
    for x, y, w, h in STONES if full else FEW_STONES: put(im, stone(p, w, h), x, y)
    if full: put(im, picture('bone'), 101, 304); put(im, soil(13, 3, p, 5), 100, 309)          # half buried
    return im


def stall(name, p):
    front = picture(name); im = Image.new('RGBA', front.size, CLEAR); put(im, boards(front.width - 6, front.height - 14, p), 3, 9); put(im, front, 0, 0); return im


def toys_off(look, p):
    """stall_toys_off without its see-through, in front of grey boards, then dimmed as one picture"""
    a = np.array(picture(f'stall_toys_off_{look}')); a[a[..., 3] > 0, 3] = 255
    im = Image.new('RGBA', (84, 56), CLEAR); put(im, boards(78, 42, p), 3, 9); put(im, Image.fromarray(a), 0, 0)
    n = np.array(im).astype(float); n[..., :3] = (n[..., :3] @ [.3, .59, .11])[..., None] * .8; n[..., 3] *= .55
    return Image.fromarray(n.astype(np.uint8))


def grounds(look, p):
    yield 'care', earth(p, [(10, 149, 95, 73, 3), (109, 149, 95, 73, 4), (10, 227, 62, 73, 5), (76, 227, 62, 73, 6), (142, 227, 62, 73, 8)])
    im = earth(p)
    for i in range(3): put(im, wood(194, 38, p, 60 + i, 3), 10, 150 + i * 43); shade(im, 11, 188 + i * 43, 192, 2, 70)
    yield 'tricks', im
    im = earth(p)
    for y, h, seed in ((147, 88, 80), (239, 64, 81)): put(im, wood(194, h, p, seed, 3), 10, y); shade(im, 11, y + h, 192, 2, 70)
    for y in (172, 191, 211, 259, 279): a = Art(182, 2); a.rect(0, 0, 182, 1, p['wd']); a.rect(0, 1, 182, 1, p['wl']); put(im, a, 16, y)
    yield 'options', im
    im = earth(p, [(10, 149, 194, 73, 3), (10, 227, 95, 73, 5), (109, 227, 95, 73, 6)])
    put(im, stall(f'stall_snacks_{look}', p), 15, 151); put(im, stall(f'stall_clothing_{look}', p), 15, 229); put(im, toys_off(look, p), 114, 229)
    yield 'shop', im
    im = earth(p, full=False); put(im, boards(188, 72, p), 13, 177)
    yield 'clothing', im
    for name, h in (('clothes', 80), ('stats', 74)):
        im = earth(p, full=False); face, line, light = p['wall']; put(im, plate(196, h, p['wo'], light, face, line, 1), 9, 146); put(im, boards(194, h - 4, p), 10, 147)
        yield name, im


# ---- tabs and buttons

TABS = (('care', 0, 43), ('tricks', 43, 43), ('shop', 86, 42), ('clothes', 128, 43), ('stats', 171, 43))


def tabs(picked, p):
    """the planks that hold the lawn up; the picked one is painted cream and sits lower"""
    im = Image.new('RGBA', (W, TABS_H), CLEAR)
    for i, (_, x, w) in enumerate(TABS):
        if i != picked: put(im, wood(w, 33, p, 20 + i), x, 0); shade(im, x, 33, w, 3, 60)
    if picked is not None:
        _, x, w = TABS[picked]; left = max(0, x - 1); w = min(W - left, w + 2); put(im, cream(w, 37, p), left, 0); shade(im, left + 1, 37, w - 2, 3, 80)
    for i, (name, x, w) in enumerate(TABS): put(im, ICON[name], x + (w - ICON[name].w) // 2, 11 if i == picked else 9)
    return im


def corner_button(name, on, p):
    b = cream(18, 19, p) if on else wood(18, 19, p, {'gear': 176, 'close': 197}[name], 3, False)
    put(b.im, ICON[name], (18 - ICON[name].w) // 2, (16 - ICON[name].h) // 2 + (name == 'close')); return b.im


def wood_button(sign, off, p):
    b = wood(19, 19, p, ord(sign), 3, False); g = glyph(SIGNS[sign], {'k': p['glyph']})
    put(b.im, faint(g) if off else g, (19 - g.w) // 2, (17 - g.h) // 2); return b.im


def play_button(off, p):
    b = cream(20, 19, p); g = glyph(PLAY, {'k': '3a2113'}); put(b.im, faint(g) if off else g, 8, 5); return b.im


def framed(a, w, y=0): im = Image.new('RGBA', (w, 22), CLEAR); put(im, a, 0, y); return im


def plates(w, p):
    return stack([framed(a, w, y) for a, y in ((accent(w, 22, p), 0), (accent(w, 22, p, down=2), 0), (cream(w, 22, p), 0), (cream(w, 22, p, down=2), 0), (flat(w, 20, p), 1))])


def wood_plates(w, p):
    return stack([framed(a, w, y) for a, y in ((cream(w, 22, p), 0), (cream(w, 22, p, down=2), 0), (wood(w, 22, p, 85, 3, False), 0), (wood(w, 20, p, 85, 1, False), 2), (flat(w, 20, p), 1))])


def shelf_tabs(on, p):
    im = Image.new('RGBA', (172, 19), CLEAR); x = 0
    for i, w in enumerate((31, 31, 31, 31, 40)): put(im, cream(w, 19, p) if on else wood(w, 19, p, 40 + i, 3, False), x, 0); x += w + 2
    return im


def ball():
    """his red ball, the knob of the switches and the volume"""
    a = Art(13, 13)
    for y in range(13):
        for x in range(13):
            d = math.hypot(x - 6, y - 6)
            if d <= 6.35: a.px(x, y, '2a1a10' if d > 5.25 else 'a82c2a' if x + y > 13 * 1.18 else 'd8433a')
    for x, y in ((4, 3), (3, 4), (4, 4)): a.px(x, y, 'ffd9d0')
    return a


def switch(on, p):
    light, face, low = p['son'] if on else ('2d1a0e', '4a2e1b', '4a2e1b'); a = plate(28, 13, p['wo'], light, face, low, 1)
    for x, sx in ((0, 1), (27, -1)):
        for y, sy in ((0, 1), (12, -1)): a.px(x + sx, y, CLEAR); a.px(x, y + sy, CLEAR); a.px(x + sx, y + sy, p['wo'])
    im = Image.new('RGBA', (30, 13), CLEAR); put(im, a, 1, 0); put(im, ball(), 16 if on else 0, 0); return im


def tile(w, p):
    """plate, wooden strip, strip of the picked one, yellow ring: four layers of one size"""
    layers = [Image.new('RGBA', (w + 2, 54), CLEAR) for _ in range(4)]
    put(layers[0], plate(w, 51, p['co'], p['cl'], p['tile'], p['cd'], 2), 1, 1); shade(layers[0], 2, 52, w - 2, 2, 70)
    put(layers[1], wood(w, 15, p, 70, 2, False), 1, 37); put(layers[2], accent(w, 15, p, 2), 1, 37)
    ring = Art(w + 2, 54)
    for x in range(1, w + 1): ring.px(x, 0, 'ffd94f'); ring.px(x, 52, 'ffd94f')
    for y in range(1, 52): ring.px(0, y, 'ffd94f'); ring.px(w + 1, y, 'ffd94f')
    put(layers[3], ring, 0, 0); return stack(layers)


def colour_dot(chosen):
    """the edge around a colour, and a white ring for the chosen one; the app fills the middle"""
    a = Art(11, 11)
    for y in range(11):
        for x in range(11):
            d = math.hypot(x - 5, y - 5)
            if chosen and 4.1 < d <= 5.3: a.px(x, y, 'fffaf0')
            elif 2.7 < d <= 3.6: a.px(x, y, '3a2113')
    return a.im


def main():
    save = lambda im, name: (im.im if isinstance(im, Art) else im).save(MENU / f'{name}.png')
    for look, p in P.items():
        a = np.zeros((H + 2, W + 2, 4), np.uint8); a[FULL & ~INSIDE] = rgba(p['card']); save(Image.fromarray(a), f'frame_{look}'); save(tail(p), f'tail_{look}')
        for name, im in grounds(look, p):
            a = np.array(im); a[~CARD] = 0; save(Image.fromarray(a[GROUND_Y:]), f'ground_{name}_{look}')
        save(stack([tabs(i, p) for i in (None, 0, 1, 2, 3, 4)]), f'tabs_{look}_6f')
        save(stack([corner_button('gear', False, p), corner_button('gear', True, p), corner_button('close', False, p)]), f'corner_buttons_{look}_3f')
        save(stack([wood_button(s, off, p) for off in (False, True) for s in '<>-+']), f'wood_buttons_{look}_8f')
        save(stack([shelf_tabs(on, p) for on in (False, True)]), f'shelf_tabs_{look}_2f')
        save(stack([play_button(off, p) for off in (False, True)]), f'play_button_{look}_2f')
        save(stack([switch(on, p) for on in (False, True)]), f'switch_{look}_2f')
        for w in (64, 70, 94): save(plates(w, p), f'plate_{w}_{look}_5f')
        save(wood_plates(94, p), f'plate_94_wood_{look}_5f')
        for w in (36, 40, 45, 56): save(tile(w, p), f'tile_{w}_{look}_4f')
    save(ball(), 'slider_ball'); save(stack([colour_dot(c) for c in (False, True)]), 'colour_dot_2f')


if __name__ == '__main__':
    main()
