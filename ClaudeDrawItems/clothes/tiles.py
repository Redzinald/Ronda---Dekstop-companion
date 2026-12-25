"""The menu's small clothes pictures (56 x 51): each piece on him, him at 40%, and him in each full costume.
python tiles.py  adds the pieces and costumes below to the end of src/App/Assets/Menu/clothes_tiles.png and costume_tiles.png, in this order
(the order of the end of ClothesCatalog). Running it again replaces them. Needs wear.json and clothes/ from atlas.py."""
import json, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.join(HERE, '..', '..', 'src', 'App', 'Assets') + '/'
W, H, ROOM = 56, 51, 48; ORDER = ['paws', 'body', 'neck', 'face', 'head']
OLD_PIECES, OLD_COSTUMES = 30, 6
# piece: where its tile's corner lies in his 96 x 96 frame
PIECES = [('CamoHelmet', (-4, 11)), ('Fedora', (-4, 11)), ('Plunger', (-4, 4)), ('SixSevenGlasses', (-5, 20)), ('DogTags', (5, 33)), ('SilkTie', (5, 35)), ('CamoJacket', (18, 39)),
          ('PinstripeSuit', (18, 39)), ('BananaPeel', (20, 32)), ('CombatBoots', (23, 57)), ('TwoToneShoes', (23, 57)), ('SocksAndSlides', (23, 57)),
          ('MoonHelmet', (-2, 8)), ('MoonSuit', (20, 34)), ('ClassicSuit', (20, 39)), ('Tracksuit', (20, 39)), ('MoonBoots', (23, 57))]
COSTUMES = [('Military', (0, 15), [('CamoHelmet', 'Woodland'), ('DogTags', 'Steel'), ('CamoJacket', 'Woodland'), ('CombatBoots', 'Black')]),
            ('Mafia', (0, 18), [('Fedora', 'Black'), ('SilkTie', 'Red'), ('PinstripeSuit', 'Black'), ('TwoToneShoes', 'Black')]),
            ('Brainrot', (6, 9), [('Plunger', None), ('SixSevenGlasses', 'Lime'), ('BananaPeel', None), ('SocksAndSlides', 'Blue')]),
            ('Astronaut', (4, 9), [('MoonHelmet', None), ('MoonSuit', 'White'), ('MoonBoots', 'White')])]
items = {i['piece']: i for i in json.load(open(ASSETS + 'Sprites/wear.json', encoding='utf-8'))['items']}

def worn(name, colour=None):
    """the piece on the first idle frame, on a canvas with room around his frame"""
    it = items[name]; i, x, y = it['clips']['idle_loop'][:3]; ax, ay, w, h = it['rects'][i]
    a = np.array(Image.open(ASSETS + 'Sprites/' + it['file']).convert('RGBA'))[ay:ay + h, ax:ax + w]; out = a.copy(); key = (a[..., 0].astype(int) << 16) | (a[..., 1].astype(int) << 8) | a[..., 2]
    for c in it['colours']:
        if c['colour'] == colour:
            for s, t in c['swap']: m = key == s; out[m, 0], out[m, 1], out[m, 2] = t >> 16, (t >> 8) & 255, t & 255
    im = Image.new('RGBA', (96 + 2 * ROOM,) * 2); im.paste(Image.fromarray(out), (ROOM + x, ROOM + y)); return im

def dog(alpha=1.0):
    a = np.array(Image.open(ASSETS + 'Sprites/strips/idle_loop.png').convert('RGBA'))[:, :96]; a[..., 3] = np.round(a[..., 3] * alpha)
    im = Image.new('RGBA', (96 + 2 * ROOM,) * 2); im.paste(Image.fromarray(a), (ROOM, ROOM)); return im

def cut(im, at): return im.crop((ROOM + at[0], ROOM + at[1], ROOM + at[0] + W, ROOM + at[1] + H))

def append(file, keep, tiles):
    path = ASSETS + f'Menu/{file}.png'; old = Image.open(path).convert('RGBA'); out = Image.new('RGBA', ((keep + len(tiles)) * W, H)); out.paste(old.crop((0, 0, keep * W, H)), (0, 0))
    for i, t in enumerate(tiles): out.paste(t, ((keep + i) * W, 0))
    out.save(path); print(file, keep + len(tiles), 'pictures')

if __name__ == '__main__':
    tiles, names = [], []
    for name, at in PIECES:
        for c in [c['colour'] for c in items[name]['colours']] or [None]:
            im = dog(.4); im.alpha_composite(worn(name, c)); tiles.append(cut(im, at)); names.append(name + (' ' + c if c else ''))
    append('clothes_tiles', OLD_PIECES, tiles); print(', '.join(names))
    full = []
    for name, at, pieces in COSTUMES:
        im = dog()
        for p, c in sorted(pieces, key=lambda q: ORDER.index(items[q[0]]['slot'])): im.alpha_composite(worn(p, c))
        full.append(cut(im, at))
    append('costume_tiles', OLD_COSTUMES, full)
