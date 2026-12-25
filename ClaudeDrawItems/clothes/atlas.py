"""ov/<item>/<clip>.png -> the app's clothes: one packed picture per item (cropped, deduplicated frames) and wear.json.

    python atlas.py [out folder]          (default: the app's src/App/Assets/Sprites)

writes <out>/clothes/<item>.png (+ <item>_right.png for the 2027 glasses) and <out>/wear.json:
  items = [{key, piece, name, slot, file, rects: [[x, y, w, h] in the picture], clips: {clip: [picture, x, y] per frame},
            colours: [{colour, label, swatch, swap: [[from, to] 0xRRGGBB]}], right?: {file, rects, clips}}]
piece and colour are the app's ClothesPiece and ClothesColour names (Core/Clothes); no colours = one look (ClothesColour.Only),
the first colour is the picture as drawn (empty swap). x, y = where the picture's top-left goes in his 96 px frame (can be
negative: hats stick out); picture -1 = nothing on that frame."""
import json, io, os, sys, numpy as np, items as I, items2 as I2, items3, items4, dress as DR
from PIL import Image
A = os.path.join(os.path.dirname(DR.GEN), 'src', 'App', 'Assets', 'Sprites') + '/'
J = json.load(open(A + 'ronda_anim.json'))['clips']
L = lambda p: np.array(Image.open(p).convert('RGBA'))
ORDER = ['paws', 'body', 'neck', 'face', 'head']             # drawn over him in this order, one item a slot
PIECE = dict(collar='Collar', hivis='HiVisVest', raincoat='Raincoat', puffer='PufferVest', boots='TrailBoots', bowtie='BowTie',
             rainboots='RainBoots', box='Box', cone='Cone', hotdog='HotDog', propeller='PropellerHat', bandana='Bandana',
             bomber='BomberJacket', tactical='Harness', scarf='Scarf', beanie='Beanie', visor='Visor', partyhat='PartyHat',
             tuxbow='TuxedoBowTie', glasses='NewYearGlasses', santahat='SantaHat', santacoat='SantaCoat', santaboots='SantaBoots',
             fieldjacket='CamoJacket', helmet='CamoHelmet', dogtags='DogTags', combatboots='CombatBoots', suit='PinstripeSuit', fedora='Fedora',
             tie='SilkTie', twotone='TwoToneShoes', banana='BananaPeel', plunger='Plunger', sixseven='SixSevenGlasses', slides='SocksAndSlides',
             moonsuit='MoonSuit', moonhelmet='MoonHelmet', moonboots='MoonBoots', classicsuit='ClassicSuit', tracksuit='Tracksuit')
COLOUR = {('hivis', 'yellow'): 'NeonYellow', ('hivis', 'orange'): 'NeonOrange', ('puffer', 'forest'): 'Green'}

def frames(k, n):
    b = n[:-4] if n.endswith('_zzz') else n; f = J[n]['frames']; a = L(f'ov/{k}/{b}.png'); w = a.shape[1] // f; p = (w - 96) // 2
    fr = [a[:, i * w:i * w + w].copy() for i in range(f)]
    if b != n:                                       # the floating Z's stay in front of his clothes
        z = (L(A + f'strips/{n}.png') != L(A + f'strips/{b}.png')).any(-1)
        for i in range(f): fr[i][p:p + 96, p:p + 96][z[:, i * 96:i * 96 + 96]] = 0
    return fr, p

def pack(k, out, name, maps):
    uniq = {}; rects = []; idx = {}
    for n in J:
        fr, p = frames(k, n); idx[n] = []
        for q in fr:
            ys, xs = np.nonzero(q[..., 3])
            if not len(ys): idx[n] += [-1, 0, 0]; continue
            y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; s = q[y0:y1, x0:x1]; h = (s.shape, s.tobytes())
            if h not in uniq: uniq[h] = len(rects); rects.append(s)
            idx[n] += [uniq[h], int(x0) - p, int(y0) - p]
    order = sorted(range(len(rects)), key=lambda i: -rects[i].shape[0]); W = 1024; x = y = sh = 0; pos = {}
    for i in order:
        h, w = rects[i].shape[:2]
        if x + w > W: x = 0; y += sh; sh = 0
        pos[i] = (x, y); x += w; sh = max(sh, h)
    at = np.zeros((y + sh, W, 4), np.uint8)
    for i, (px, py) in pos.items(): h, w = rects[i].shape[:2]; at[py:py + h, px:px + w] = rects[i]
    at[at[..., 3] == 0] = 0; cols = sorted({tuple(c) for c in at[at[..., 3] > 0].tolist()}); assert len(cols) < 255
    ix = np.zeros(at.shape[:2], np.uint8)
    for i, c in enumerate(cols): ix[(at == c).all(-1)] = i + 1
    im = Image.fromarray(ix, 'P'); im.putpalette([0, 0, 0] + [v for c in cols for v in c[:3]])
    path = os.path.join(out, 'clothes', name + '.png'); im.save(path, transparency=bytes([0] + [c[3] for c in cols]), optimize=True)
    back = L(path); back[back[..., 3] == 0] = 0; assert np.array_equal(back, at), k            # the file reads back exactly
    for n in J:                                                                                # and every frame is where the index says
        fr, p = frames(k, n); r = idx[n]
        for f, q in enumerate(fr):
            i, x0, y0 = r[3 * f:3 * f + 3]; got = np.zeros_like(q)
            if i >= 0: px, py = pos[i]; h, w = rects[i].shape[:2]; got[y0 + p:y0 + p + h, x0 + p:x0 + p + w] = at[py:py + h, px:px + w]
            q = q.copy(); q[q[..., 3] == 0] = 0; assert np.array_equal(got, q), (k, n, f)
    have = {c[:3] for c in cols}
    for m in maps:
        miss = [a for a in m if I.hx(a) not in have]
        if miss: print('  not used in', k, miss)
    print(k, len(rects), 'pictures', at.shape[:2], os.path.getsize(path) // 1024, 'KB')
    return dict(file=f'clothes/{name}.png', rects=[[*pos[i], rects[i].shape[1], rects[i].shape[0]] for i in range(len(rects))], clips=idx)

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else A
    os.makedirs(os.path.join(out, 'clothes'), exist_ok=True)
    items = []
    for it in I.ITEMS:
        mainc = getattr(it, 'vel', {}).get('m') or it.pal.get('a') or it.pal.get('l2') or it.pal.get('s2') or (0, 0, 0)
        cs = [dict(colour=COLOUR.get((it.key, v), v.capitalize()), label=l, swatch='#' + m.get('%02x%02x%02x' % mainc, '%02x%02x%02x' % mainc),
                   swap=[[int(a, 16), int(b, 16)] for a, b in m.items()]) for v, (l, m) in (it.variants or {}).items()]
        e = dict(key=it.key, piece=PIECE[it.key], name=it.name, slot=it.slot, **pack(it.key, out, it.key, [m for l, m in (it.variants or {}).values()]), colours=cs)
        if os.path.isdir(f'ov/{it.key}_r'): e['right'] = pack(it.key + '_r', out, it.key + '_right', [])
        items.append(e)
    doc = dict(frameSize=96, order=ORDER, items=items)
    path = os.path.join(out, 'wear.json')
    with open(path, 'w', encoding='utf-8', newline='\n') as fh:
        fh.write('{\n  "frameSize": 96,\n  "order": ' + json.dumps(ORDER) + ',\n  "items": [\n')
        fh.write(',\n'.join('    ' + json.dumps(v, separators=(',', ':')) for v in items))
        fh.write('\n  ]\n}\n')
    assert json.load(open(path)) == json.loads(json.dumps(doc))
    total = os.path.getsize(path) + sum(os.path.getsize(os.path.join(out, 'clothes', f)) for f in os.listdir(os.path.join(out, 'clothes')))
    print('wear.json', os.path.getsize(path) // 1024, 'KB; all', total // 1024, 'KB')
