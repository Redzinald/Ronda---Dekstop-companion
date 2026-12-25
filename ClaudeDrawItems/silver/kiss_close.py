"""The kiss trick's close-up in the silver blaze coat (needs opencv: pip install opencv-python-headless)

    python ClaudeDrawItems/silver/kiss_close.py

Plays kiss.py with the coat's colours and markings and writes him into src/App/Assets/Sprites/kiss/dog_silver.png, every picture
where dog.png has it. So kiss.json, his tongue, the glass, the hearts and his clothes are the same for both coats.
Run it again after clothes/export_kiss.py."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(1, os.path.dirname(HERE))
import numpy as np
from PIL import Image
import silver as S
import kissface as F

T = S.TONE
F.C = {**S.R.C, **{c: (*T[n], 255) for c, n in S.LET.items()}, **{n: (*v, 255) for n, v in T.items()}, 'i': (*T['am'], 255), 'glow': (214, 138, 66, 255)}
F.MIX = {'mask': [('k1', 34), ('k2', 34), ('k3', 20), ('k0', 8), ('k4', 4)],
         'white': [('s3', 40), ('s2', 30), ('s4', 16), ('s1', 10), ('g5', 4)],
         'grey': [('s4', 34), ('s3', 30), ('s2', 18), ('s1', 10), ('g4', 8)],
         'cream': [('s1', 28), ('g5', 24), ('s2', 20), ('g4', 16), ('g3', 12)],                    # silver running out into the black
         'tan': [('k1', 30), ('k2', 30), ('k3', 22), ('w1', 12), ('k4', 6)],
         'tan_dk': [('k0', 30), ('k1', 34), ('w1', 22), ('k2', 14)],
         'earin': [('w1', 40), ('w2', 28), ('w0', 20), ('k2', 12)],
         'roan': [('g2', 1)], 'ruff': [('k3', 1)], 'leg': [('g3', 1)]}
F.FAR['blaze'] = [(0, 7.9), (4.1, 8.1), (3.3, 10), (2.3, 12.6), (2.1, 14.8), (2.8, 16.6), (0, 18)]                   # wide on the forehead
F.NEAR['blaze'] = [(0, 7.1), (4.8, 7.7), (3.7, 10), (2.7, 12.6), (2.6, 14.6), (3.5, 16.4), (0, 18)]
_eyes = F.eyes
def eyes(*a):
    keep = F.C['p']; F.C['p'] = F.C['glow']                                # the light in his amber eyes
    try: _eyes(*a)
    finally: F.C['p'] = keep
F.eyes = eyes
_ears = F.ears
def ears(*a):
    keep = dict(F.C); F.C.update({c: F.C[n] for c, n in zip('vwyx', ('w1', 'w2', 'k4', 'w2'))})       # the hairs along his ears: dark too
    try: _ears(*a)
    finally: F.C.update(keep)
F.ears = ears
_frame = F.T3.frame
class Turned:                                                              # turn3d.py, with the coat's colours filled in
    def __getattr__(s, n): return getattr(sys.modules['turn3d'], n)
    def frame(s, *a, **k): return S.finish(_frame(*a, **k))[1]
F.T3 = Turned()
import kiss_clips as KC
for n in ('turned', 'face'):
    setattr(KC, n, (lambda f: lambda *a, **k: S.finish(f(*a, **k))[1])(getattr(KC, n)))
import kiss as K
K.LUTS['fur'] = K.lut(np.array([*T.values(), S.R.C['D'][:3], F.C['glow'][:3], (52, 28, 22)], np.float32))


def main():
    folder = os.path.join(HERE, '..', '..', 'src', 'App', 'Assets', 'Sprites', 'kiss')
    doc = json.load(open(os.path.join(folder, 'kiss.json'), encoding='utf-8')); d = doc['dog']
    ref = np.array(Image.open(os.path.join(folder, 'dog.png')).convert('RGBA')); out = np.zeros_like(ref); done = np.zeros(len(d['rects']), bool)
    frames, off, i = K.frames(), 0, 0
    for im in frames:
        cur = dict(K.CUR); K.CUR.clear(); a = K.MARK.get('come')
        if a is None: continue
        if i == doc['dogFrames']: break
        for part, where in (('body', d['under']), ('head', d['over'])):
            p, x, y = where[3 * i:3 * i + 3]
            if p < 0 or done[p]: continue
            rx, ry, w, h = d['rects'][p]; q = cur[part][y:y + h, x:x + w]; r = ref[ry:ry + h, rx:rx + w]
            assert q.shape[:2] == (h, w), (i, part); off += int(((q[..., 3] > 0) != (r[..., 3] > 0)).sum())
            q = q.copy(); m = r[..., 3] > 0; hole = m & (q[..., 3] == 0); q[hole] = (*T['ink'], 255); q[~m] = 0     # exactly dog.png's outline
            out[ry:ry + h, rx:rx + w][m] = q[m]; done[p] = True
        i += 1
    assert done.all(), 'some pictures were not drawn'
    v = out.view(np.uint32)[..., 0]; cols, ix = np.unique(v, return_inverse=True); c = cols.view(np.uint8).reshape(-1, 4)
    im = Image.fromarray(ix.reshape(v.shape).astype(np.uint8), 'P'); im.putpalette(c[:, :3].tobytes())
    path = os.path.join(folder, 'dog_silver.png'); im.save(path, transparency=c[:, 3].tobytes(), optimize=True)
    assert np.array_equal(np.array(Image.open(path).convert('RGBA'))[..., 3], ref[..., 3])
    print(len(done), 'pictures,', off, 'edge pixels moved to match,', len(cols), 'colours,', os.path.getsize(path) // 1024, 'KB')


if __name__ == '__main__':
    main()
