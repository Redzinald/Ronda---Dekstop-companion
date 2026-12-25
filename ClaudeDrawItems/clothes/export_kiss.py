"""The kiss trick's close-up for the app: src/App/Assets/Sprites/kiss/ (needs opencv: pip install opencv-python)

    python ClaudeDrawItems/clothes/export_kiss.py dog              him, his tongue, the slobber, the hearts, the sounds
    python ClaudeDrawItems/clothes/export_kiss.py wear 0 2         the clothes: every 2nd piece from the first (run 0 2 and 1 2 side by side)
    python ClaudeDrawItems/clothes/export_kiss.py json             kiss.json, once both are there

The show is ../kiss.py, the clothes kisswear.py. Every picture is cropped, repeated ones are stored once. In kiss.json a layer is
[picture, x, y] per frame, x and y in that frame's own big pixels ("pixel": how many sprite px each is), picture -1 = nothing."""
import json, os, pickle, sys, wave
HERE = os.path.dirname(os.path.abspath(__file__)); GEN = os.path.dirname(HERE)
for p in (GEN, HERE): sys.path.insert(0, p)
import numpy as np
from PIL import Image
ASSETS = os.path.join(GEN, '..', 'src', 'App', 'Assets'); OUT = os.path.join(ASSETS, 'Sprites', 'kiss')
TMP = os.path.join(HERE, 'ov', '_kiss')


class Pack:
    def __init__(s): s.rects, s.seen = [], {}
    def add(s, im):
        if im is None or not im[..., 3].any(): return [-1, 0, 0]
        ys, xs = np.nonzero(im[..., 3]); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        q = im[y0:y1, x0:x1].copy(); q[q[..., 3] == 0] = 0; k = (q.shape, q.tobytes())
        if k not in s.seen: s.seen[k] = len(s.rects); s.rects.append(q)
        return [s.seen[k], int(x0), int(y0)]
    def save(s, name):
        W = max([1024] + [r.shape[1] for r in s.rects]); x = y = sh = 0; pos = {}
        for i in sorted(range(len(s.rects)), key=lambda i: -s.rects[i].shape[0]):
            h, w = s.rects[i].shape[:2]
            if x + w > W: x = 0; y += sh; sh = 0
            pos[i] = (x, y); x += w; sh = max(sh, h)
        at = np.zeros((y + sh, W, 4), np.uint8)
        for i, (px, py) in pos.items(): h, w = s.rects[i].shape[:2]; at[py:py + h, px:px + w] = s.rects[i]
        path = os.path.join(OUT, name); os.makedirs(os.path.dirname(path), exist_ok=True)
        v = at.view(np.uint32)[..., 0]; cols, ix = np.unique(v, return_inverse=True)
        if len(cols) <= 256:
            c = cols.view(np.uint8).reshape(-1, 4); im = Image.fromarray(ix.reshape(v.shape).astype(np.uint8), 'P')
            im.putpalette(c[:, :3].tobytes()); im.save(path, transparency=c[:, 3].tobytes(), optimize=True)
        else: Image.fromarray(at).save(path, optimize=True)
        back = np.array(Image.open(path).convert('RGBA')); back[back[..., 3] == 0] = 0; assert np.array_equal(back, at), name
        print(name, len(s.rects), 'pictures', at.shape[:2], len(cols), 'colours', os.path.getsize(path) // 1024, 'KB', flush=True)
        return dict(file='kiss/' + name, rects=[[*pos[i], r.shape[1], r.shape[0]] for i, r in enumerate(s.rects)])


def dog():
    import kiss as Q
    R = []
    for im in Q.frames(): R.append(dict(Q.CUR)); Q.CUR.clear()
    M = Q.MARK; a, w = M['come'], M['wag']; tail = w
    for i in range(w, M['end']):
        if R[i].get('hearts') or (R[i].get('glass') is not None and R[i]['glass'][..., 3].any()): tail = i + 1
    os.makedirs(TMP, exist_ok=True); pickle.dump([{k: r[k] for k in ('b', 'body', 'head', 'under', 'over', 'grown') if k in r} for r in R[a:w]], open(os.path.join(TMP, 'dog.pkl'), 'wb'))
    near = [1.0] * (w - a); n1, n2 = M['boop'] - a, M['back'] - a
    for i in range(1, n1 + 1): near[i - 1] = round((i / n1) ** .95, 4)
    for i in range(1, w - M['back'] + 1): near[n2 + i - 1] = round((1 - i / (w - M['back'])) ** 1.05 * .985, 4)
    d = Pack(); under, over = [], []
    for r in R[a:w]: under += d.add(r['body']); over += d.add(r['head'])
    t = Pack(); front = [v for r in R[a:w] for v in t.add(r.get('front'))]
    g = Pack(); glass = [v for r in R[a:tail] for v in g.add(r.get('glass'))]
    h = Pack(); size = {n: h.add(Q.heart_img(n, 1))[0] for n in Q.SIZES}
    doc = dict(fps=Q.FPS, canvas=[Q.W, Q.H], paws=[Q.MX, Q.GY], frames=tail - a, dogFrames=w - a, near=near + [0.0] * (tail - w), pixel=[r['b'] for r in R[a:w]], glassPixel=Q.G,
               dog=dict(d.save('dog.png'), under=under, over=over), tongue=dict(t.save('tongue.png'), over=front), glass=dict(g.save('glass.png'), over=glass),
               hearts=dict(h.save('hearts.png'), over=[[v for n, b, x, y in r.get('hearts', []) for v in (size[n], b, x, y)] for r in R[a:tail]]),
               sounds=[dict(frame=f - a, sound='lick_big' if n == 'lick' else n) for f, n in sorted(Q.CUES) if f >= a])
    json.dump(doc, open(os.path.join(TMP, 'doc.json'), 'w')); print(doc['frames'], doc['dogFrames'], doc['sounds'])


def wear(a, n):
    import wearfront as WF, kisswear as KW
    R = pickle.load(open(os.path.join(TMP, 'dog.pkl'), 'rb'))
    for key in (WF.KEYS + ['glasses_r', 'sixseven_r'])[a::n]:
        if os.path.exists(os.path.join(TMP, key + '.json')): continue
        p = Pack(); under, over = [], []
        for r in R: u, o = KW.worn(key, r); under += p.add(u); over += p.add(o)
        name = key.replace('_r', '_right') if key.endswith('_r') else key
        e = dict(p.save(f'clothes/{name}.png'), under=under, over=over); json.dump(e, open(os.path.join(TMP, key + '.json'), 'w'))
        KW._big.clear(); KW._parts.clear(); KW._done.clear()


def write():
    old = json.load(open(os.path.join(ASSETS, 'Sprites', 'wear.json'))); doc = json.load(open(os.path.join(TMP, 'doc.json'))); items = []
    L = lambda k: json.load(open(os.path.join(TMP, k + '.json')))
    for it in old['items']:
        e = dict(key=it['key'], piece=it['piece'], slot=it['slot'], **L(it['key']))
        if 'right' in it: e['right'] = L(it['key'] + '_r')
        items.append(e)
    one = lambda v: json.dumps(v, separators=(',', ':'))
    with open(os.path.join(OUT, 'kiss.json'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n' + ''.join(f'  "{k}": {one(v)},\n' for k, v in doc.items()) + '  "items": [\n' + ',\n'.join('    ' + one(v) for v in items) + '\n  ]\n}\n')
    print(len(items), 'pieces', os.path.getsize(os.path.join(OUT, 'kiss.json')) // 1024, 'KB')


if __name__ == '__main__':
    {'dog': dog, 'json': write}[sys.argv[1]]() if sys.argv[1] != 'wear' else wear(int(sys.argv[2]), int(sys.argv[3]))
