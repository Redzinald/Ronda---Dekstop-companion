"""the app's clothes back into ov/ (the opposite of atlas.py), so a new clip can be added without drawing every old one again:

    python unpack.py            then  python build.py 0 1  (draws only what's missing)  and  python atlas.py"""
import json, os
import numpy as np
from PIL import Image
import dress as DR
A = os.path.join(os.path.dirname(DR.GEN), 'src', 'App', 'Assets', 'Sprites') + '/'


def unpack(e, name):
    pic = np.array(Image.open(A + e['file']).convert('RGBA')); P = DR.PAD; S = 96 + 2 * P; os.makedirs(f'ov/{name}', exist_ok=True)
    for clip, v in e['clips'].items():
        if clip.endswith('_zzz'): continue
        n = len(v) // 3; o = np.zeros((n, S, S, 4), np.uint8)
        for f in range(n):
            i, x, y = v[3 * f:3 * f + 3]
            if i >= 0: px, py, w, h = e['rects'][i]; o[f, y + P:y + P + h, x + P:x + P + w] = pic[py:py + h, px:px + w]
        Image.fromarray(np.concatenate(o, 1)).save(f'ov/{name}/{clip}.png')


if __name__ == '__main__':
    for it in json.load(open(A + 'wear.json'))['items']:
        unpack(it, it['key'])
        if 'right' in it: unpack(it['right'], it['key'] + '_r')
