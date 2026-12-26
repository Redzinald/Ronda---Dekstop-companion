"""The squeaky duck in the new look: its 34 clips (squeaky.py has the poses) with a real pose between every two frames of the fast
ones (tween.py), and all the clothes. Not part of make.py: run it from this folder, after make.py install if that ran.

    python mkbuild.py                       (once: makes build2.py)
    python duck32.py coat 0 2               two terminals: 0 2 and 1 2, about 5 minutes -> dout/, dmeta/
    python duck32.py wear 0 2               the same, about 15 minutes -> dov/
    python duck32.py install                strips, props/duck.png, ronda_anim.json, sounds.json, clothes/ and wear.json

squeaky.py moves finished drawings about (slid, sheared, half lifted, the duck in front or behind); each step is noted here, so a new
frame gets the same steps halfway, and what sticks out of his frame (hats) goes the same way."""
import sys, os, json, math, traceback, numpy as np
from PIL import Image
WEAR = len(sys.argv) > 1 and sys.argv[1] == 'wear'
if WEAR: import build2 as B, wearfix, items as I, items2 as I2
import newdog as W, tween as TW, dress as DR
import toykit as K, toys as T, squeaky as SQ, pet2 as Q, bone as BN
FAST = 'duck_trot_start duck_trot_loop duck_trot_stop duck_offer_loop duck_offer_up_loop duck_pick duck_nudge duck_spook duck_wiggle duck_dive duck_put_down duck_dig duck_roll duck_get_up duck_pull duck_sit_on duck_chomp duck_proud'.split()
NEXT = dict(duck_trot_start='duck_trot_loop')
JOBS = {}; _add = T.add
def add(name, fn, *a, sub=None, swing=None, **k):
    _add(name, fn, *a, sub=sub, swing=swing, **k); JOBS[name] = lambda: K.render(fn, *a, sub=sub, swing=swing)
# ---------------------------------------------------------------- noting what is drawn
_held = K.held_layers
def held_layers(hl, mouth, at, tilt): b, t = _held(hl, mouth, at, tilt); t.tag = ('held', mouth); return b, t
K.held_layers = held_layers
STEP, LOOSE = {}, {}
F = {n: getattr(SQ, n) for n in ('loose', 'over', 'shift', 'shear', 'lifted')}
def loose(x, ang=0, sq=0., up=0.): im = F['loose'](x, ang, sq, up); LOOSE[id(im)] = (im, (x, ang, sq, up)); return im
def over(back, front):
    o = F['over'](back, front); b, f = LOOSE.get(id(back)), LOOSE.get(id(front)); STEP[id(o)] = (o, front, ('behind', *b[1])) if b else (o, back, ('front', *f[1])); return o
def noted(n):
    def g(im, *a, **k): o = F[n](im, *a, **k); v = {'shift': (k.get('dx', a[0] if a else 0), k.get('dy', a[1] if len(a) > 1 else 0))}.get(n, a); STEP[id(o)] = (o, im, (n, *v)); return o
    return g
SQ.loose, SQ.over = loose, over
for _n in ('shift', 'shear', 'lifted'): setattr(SQ, _n, noted(_n))
if __name__ == '__main__' or os.environ.get('DUCK'): T.add = SQ.add = add; SQ.squeaky()
C = T.C
def ink(a): a = a.copy(); a[(a[..., :3] == (22, 24, 30)).all(-1) & (a[..., 3] > 0)] = (3, 4, 5, 255); a[a[..., 3] == 0] = 0; return a
def at(a, pad, rows=None, cols=None):
    """the padded picture with its pixels taken from rows(y, x) and cols(y, x), in frame px"""
    n = a.shape[0]; y, x = np.mgrid[-pad:n - pad, -pad:n - pad]; sy, sx = (rows(y, x) if rows else y), (cols(y, x) if cols else x)
    ok = (sy >= -pad) & (sy < n - pad) & (sx >= -pad) & (sx < n - pad); out = np.zeros_like(a); out[ok] = a[sy[ok] + pad, sx[ok] + pad]; return out
PADDED = dict(shift=lambda a, p, dx, dy: at(a, p, lambda y, x: y - int(round(dy)), lambda y, x: x - int(round(dx))), shear=lambda a, p, t: at(a, p, None, lambda y, x: x - np.round(t * (92 - y) / 40).astype(int)),
              lifted=lambda a, p, h: at(a, p, lambda y, x: y + np.round(h * np.clip((x - 40) / 16, 0, 1)).astype(int)), upside=lambda a, p: at(a, p, lambda y, x: Q.FLIP_C - y), squash=lambda a, p, s: at(a, p, lambda y, x: np.round(92 - (92 - y) / s).astype(int)))
def step(im, s):
    n, a = s[0], s[1:]
    if n in ('behind', 'front'): d = F['loose'](*a); return F['over'](d, im) if n == 'behind' else F['over'](im, d)
    if n == 'shift': return F['shift'](im, int(round(a[0])), int(round(a[1])))
    return F[n](im, *a)
class Pic:
    """one frame: his drawing (a Take) and the steps after it"""
    def __init__(s, take, steps, pt=None): s.take, s.steps, s.pt = take, list(steps), pt
    def draw(s, item, name, n, i, fr=None, lift=()):
        DR.EXTRA.clear(); DR.LIFT = list(lift); DR.CLIP = (name, n, 16); DR.CALL = i; DR.FRAME = {i: i if fr is None else fr}; DR.ITEM = item
        try: im = s.take.draw()
        finally: DR.ITEM = None
        for q in s.steps: im = step(im, q)
        e = DR.EXTRA[-1][0] if item is not None and DR.EXTRA else None
        if e is not None:
            for q in s.take.ps + s.steps:
                if q[0] in PADDED: e = PADDED[q[0]](e, DR.PAD, *q[1:])
        return im, e
def pics(name):
    TW.DER.clear(); STEP.clear(); LOOSE.clear(); TW.LOG.clear(); DR.ITEM = None; DR.EXTRA.clear(); DR.LIFT = []; DR.CLIP = (name, 12, 8); TW.REC[0] = True
    try: fr, rec = JOBS[name]()
    finally: TW.REC[0] = False
    by = {id(g['out']): g for g in TW.LOG}; out = []; keep.append((fr, list(TW.LOG), dict(STEP), dict(TW.DER), dict(LOOSE), dict(TW.HI)))
    for f, r in zip(fr, C[name]['rec']):
        q, ps, st = f, [], []
        while id(q) not in by:
            if id(q) in STEP: _, q, p = STEP[id(q)]; st.insert(0, p)
            else: _, q, p = TW.DER[id(q)]; ps.insert(0, p)
        out.append(Pic(TW.Take(by[id(q)], ps), st, r))
    return out
keep = []
lerp = lambda a, b: tuple((p + q) / 2 for p, q in zip(a, b))
tagof = lambda L: getattr(L, 'tag', (0,))[0]
MISS = []
def between(a, b, d, slide, last, name, i):
    ducks = lambda t: [(k, L) for k, L in enumerate(t.layers) if tagof(L) in ('held', 'dk', 'ext')]
    def bare(t): return TW.Take(dict(layers=[L for L in t.layers if tagof(L) not in ('held', 'dk', 'ext')], spin=None, grav=t.grav, bow=t.bow), t.ps)
    da, db = ducks(a.take), ducks(b.take)
    try: m = TW.mid(bare(a.take), bare(b.take), d); ok = True
    except Exception as e: MISS.append((name, i, repr(e)[:60])); m = TW.Take(dict(layers=list(bare(a.take).layers), spin=None, grav=a.take.grav, bow=a.take.bow), a.take.ps); ok = False
    pt = a.pt if a.pt is None or b.pt is None else lerp(a.pt, b.pt)
    for k, L in da:
        t = tagof(L)
        if t == 'held':
            if not ok: m.layers.insert(k, L); continue
            H = m.head; p, tilt = TW.anchor(H); _, N = _held(H, L.tag[1], p, tilt); m.layers.insert(next(j for j, x in enumerate(m.layers) if x is H) + 1, N); pt = K.STATE['rec'][-1]; continue
        o = db[0][1] if db and tagof(db[0][1]) in ('dk', 'ext') else None; v = L.tag[1:] if t == 'dk' else L.tag[2:]
        if o is not None: v = lerp(v, o.tag[1:] if tagof(o) == 'dk' else o.tag[2:])
        N = SQ.Layer(sep=False, rim=False)
        if t == 'ext':
            q = lerp(L.tag[1], o.tag[1]) if o is not None and tagof(o) == 'ext' else (L.tag[1][0] * .5 + (SQ.PIN + 2) * .5, L.tag[1][1] * .45 + 86.5 * .55); im = SQ.band((SQ.PIN + 2, 86.5), q); ys, xs = np.nonzero(im[..., 3]); N.rgba[ys, xs] = im[ys, xs]; N.mask[ys, xs] = N.fixed[ys, xs] = True
        K.paste_px(N, K.duck_img(v[2], v[3]), v[0], v[1]); m.layers.insert(k, N)
    A, B = {s[0]: s for s in a.steps}, {s[0]: s for s in b.steps}; st = []
    for n in ('shear', 'shift', 'lifted'):
        if n in A or n in B: x = A.get(n, B.get(n)); z = (0.,) * (len(x) - 1); st.append((n, *lerp(A.get(n, (n, *z))[1:], B.get(n, (n, *z))[1:])))
    k = next((k for k in ('behind', 'front') if k in A), None); k2 = next((k for k in ('behind', 'front') if k in B), None)
    if k and not last: v = lerp(A[k][1:], B[k2][1:]) if k2 else A[k][1:]; st.append((k, v[0] + (slide if k2 else 0), *v[1:]))
    return Pic(m, st, None if last else pt)
def clip(name):
    """-> frames in playing order, how far he has moved on each new one (x, up)"""
    TW.HI.clear(); P = pics(name); n = len(P); c = C[name]
    if name not in FAST: return P, None, None
    mv = [m or 0 for m in c['move']] or [0] * n; up = c.get('up') or [0] * n; du = [up[i + 1] - up[i] if i + 1 < n else 0 for i in range(n)]; sm = [TW.split(round(v)) if v == int(v) else (v / 2, v / 2) for v in mv]; su = [TW.split(v) for v in du]
    nx = P[0] if c['loop'] else pics(NEXT[name])[0] if name in NEXT else None; out = []
    for i in range(n):
        b = P[i + 1] if i + 1 < n else nx; out.append(P[i])
        out.append(P[i] if b is None else between(P[i], b, (sm[i][0] - mv[i] / 2, su[i][0] - du[i] / 2), sm[i][0] - mv[i] / 2, c.get('out') == i, name, i))
    return out, [s[0] for s in sm], [s[0] for s in su]
SOUND = dict(toy='duck_squeak', toy_small='duck_squeak_small', toy_long='duck_squeak_long')
SOUNDS = dict(duck_squeak=(3, 'Duck squeak', 'the squeaky duck: he bites it, it hits something'), duck_squeak_small=(3, 'Small duck squeak', 'a light touch, a soft hit'), duck_squeak_long=(2, 'Long duck squeak', 'he lands on it, a hard hit'),
              duck_squeeze=(3, 'You squeeze the duck', 'you press it'), duck_let_go=(2, 'The duck fills up again', 'you let go of it'))
def loose_duck(ang, v=0., h=0.):
    """the duck turned by ang, then squashed by the floor (v) or a wall (h): flatter that way, wider the other, its eye with it"""
    keep = K.grid; f = ((1 + .85 * h) / (1 + .22 * v), (1 + .85 * v) / (1 + .22 * h)); K._duck.clear(); K.grid = lambda m: tuple(g * q for g, q in zip(keep(m), f))
    try: im = K.duck_img(ang, 0).copy()
    finally: K.grid = keep; K._duck.clear()
    if v or h:
        eye = (im[..., :3] == K.DUCK_C[6]).all(-1); im[eye & (im[..., 3] > 0), :3] = K.DUCK_C[2]; a = math.radians(round(ang / 4) * 4); x, y = -4.1 * math.cos(a) + 4.0 * math.sin(a), -4.1 * math.sin(a) - 4.0 * math.cos(a)
        im[round(y / f[1]) + 13, round(x / f[0]) + 13] = (*K.DUCK_C[6], 255)
    return im
def install():
    import shutil, subprocess, tempfile, where
    SP, SN = where.APP + 'Sprites/', where.APP + 'Sounds/sounds.json'; J, S = (json.load(open(p, encoding='utf-8')) for p in (SP + 'ronda_anim.json', SN)); r1 = lambda v: round(float(v), 1)
    for n, c in C.items():
        r = np.load(f'dout/{n}.npy'); m = json.load(open(f'dmeta/{n}.json')); N = len(c['frames']); z = len(r) // N; mv = [v or 0 for v in c['move']]; up = c.get('up'); assert z == (2 if n in FAST else 1), n
        half = lambda whole, first: [round(v, 2) for w, f in zip(whole, first) for v in (f, w - f)] if z == 2 else [round(w, 2) for w in whole]
        whole = lambda l: [int(v) if v == int(v) else v for v in l]; Image.fromarray(np.concatenate(r, 1)).save(SP + f'strips/{n}.png'); e = dict(file=f'strips/{n}.png', frames=len(r))
        if c['fps'] * z != 8: e['fps'] = c['fps'] * z
        e.update(loop=c['loop'], movePxPerFrame=whole(half(mv, m['half'])))
        if up: e['moveUpPxPerFrame'] = whole(half([up[i + 1] - up[i] if i + 1 < N else 0 for i in range(N)], m['uhalf']))
        out = c['out'] * z if 'out' in c else None; pt = [None if p is None or out is not None and i > out else p for i, p in enumerate(m['pt'])]
        if any(pt): e.update({k: [None if p is None else r1(p[q]) for p in pt] for q, k in enumerate(('duckX', 'duckY', 'duckAngle'))})
        if 'catch' in c: e['catchFrame'] = c['catch'] * z
        if out is not None: e['duckLeavesFrame'] = out
        J['clips'][n] = e; cues = {}
        for q in sorted(c['cues'], key=lambda q: q[1] not in SOUND): cues.setdefault(q[0] * z, dict(frame=q[0] * z, sound=SOUND.get(q[1], q[1]), **({'chance': q[2]} if len(q) > 2 else {})))      # one sound a frame
        if cues: S['clipEvents'][n] = [cues[k] for k in sorted(cues)]
    for n, (k, label, used) in SOUNDS.items(): S['files'][n] = [f'{n}_{i}.wav' for i in range(1, k + 1)]; S['labels'][n] = dict(label=label, usedFor=used)
    ROWS = [(0, 0)] + [(i / 4, 0) for i in (1, 2, 3, 4)] + [(0, i / 4) for i in (1, 2, 3, 4)]; Image.fromarray(np.concatenate([np.concatenate([loose_duck(a, v, h) for a in range(0, 360, 10)], 1) for v, h in ROWS])).save(SP + 'props/duck.png')
    open(SP + 'ronda_anim.json', 'w', encoding='utf-8', newline='\n').write(json.dumps(J, indent=2)); open(SN, 'w', encoding='utf-8', newline='\n').write(json.dumps(S, indent=2) + '\n')
    with tempfile.TemporaryDirectory() as t:                                                         # the app's clothes plus these, packed again
        os.makedirs(t + '/ov'); old = json.load(open(SP + 'wear.json', encoding='utf-8'))
        for e in [q for i in old['items'] for q in (i, i.get('right'))if q]: e['clips'] = {n: v for n, v in e['clips'].items() if not n.startswith('duck_')}
        json.dump(old, open(t + '/old.json', 'w')); clothes = where.GEN + '/clothes'
        code = "import json, sys; sys.path[:0] = [%r, %r]; import unpack as U\nfor i in json.load(open('old.json'))['items']:\n    U.unpack(i, i['key'])\n    if 'right' in i: U.unpack(i['right'], i['key'] + '_r')" % (clothes, where.GEN)
        subprocess.run([sys.executable, '-c', code], cwd=t, check=True); shutil.copytree('dov', t + '/ov', dirs_exist_ok=True); subprocess.run([sys.executable, clothes + '/atlas.py'], cwd=t, check=True)
if __name__ == '__main__':
    what, a, b = sys.argv[1], *(map(int, sys.argv[2:4]) if len(sys.argv) > 3 else (0, 1)); names = sorted(JOBS, key=lambda n: -len(C[n]['frames']) * (2 if n in FAST else 1))
    if what == 'coat':
        os.makedirs('dout', exist_ok=True); os.makedirs('dmeta', exist_ok=True); ns = sys.argv[4].split(',') if len(sys.argv) > 4 else names[a::b]
        for n in ns:
            MISS.clear(); keep.clear(); p, mh, uh = clip(n); r = ink(np.stack([q.draw(W.Coat(), n, len(p), i)[0] for i, q in enumerate(p)])); old = f'dout16/{n}.npy'
            if os.path.exists(old): o = np.load(old); e = r[::2] if mh else r; bad = [i for i in range(len(o)) if not np.array_equal(o[i], e[i])]; print(n, len(r), 'finished frames that differ', bad, flush=True)
            low = [i for i in range(len(r)) if (r[i][93:, :, 3] > 0).any() and not n == 'duck_dive']; print('   held', [m[1:] for m in MISS][:60], 'low', low, flush=True)
            np.save(f'dout/{n}.npy', r); json.dump(dict(half=mh, uhalf=uh, pt=[None if q.pt is None else [round(float(v), 1) for v in q.pt] for q in p]), open(f'dmeta/{n}.json', 'w'))
    elif what == 'install': install()
    else:
        PD = DR.PAD; IT = [i.key for i in I.ITEMS] + ['glasses_r', 'sixseven_r']
        if len(sys.argv) > 4 and sys.argv[4]: IT = sys.argv[4].split(',')
        import build32 as B32
        B.CALM |= {'duck_hold_loop', 'duck_sit_loop', 'duck_tilt', 'duck_sniff_loop', 'duck_stalk_loop'}; I2.QUICK |= {'duck_dive', 'duck_dig', 'duck_spook', 'duck_roll', 'duck_pick', 'duck_wiggle'}
        ns = sys.argv[5].split(',') if len(sys.argv) > 5 else names[a::b]; import time
        for n in ns:
            if all(os.path.exists(f'dov/{k}/{n}.png') for k in IT): continue
            t0 = time.time(); keep.clear(); p, mh, uh = clip(n); c = C[n]; N = len(c['frames']); z = 2 if mh else 1; up = c.get('up') or [0] * N; look = np.load(f'dout/{n}.npy')
            lift = [up[i // z] + (uh[i // 2] if z == 2 and i % 2 else 0) for i in range(len(p))]; any_up = any(lift)
            B.J['clips'][n] = dict(frames=N, fps=c['fps'], loop=c['loop'], movePxPerFrame=c['move'])
            it = I.BYKEY['collar']; it.swing = None; it.log = []; DR.SWING = {}; DR.MIRRORED = set()
            for f in range(N): p[f * z].draw(it, n, N, f, lift=[lift[f * z]] * N if any_up else [])
            log, it.log = it.log, None; DR.LIFT = up if any_up else []; sw = B.swing(n, log, N)
            sws = [sw[i // z] if i % z == 0 else (sw[i // z] + sw[(i // z + 1) % N if c['loop'] else min(i // z + 1, N - 1)]) / 2 for i in range(len(p))]
            plain = [q.draw(None, n, N, 0)[0] for q in p]; assert all(np.array_equal(x[..., 3], y[..., 3]) for x, y in zip(plain, look)), n
            for k in IT:
                if os.path.exists(f'dov/{k}/{n}.png'): continue
                it = I.BYKEY[k]; out = []; pal = [v[0] * 65536 + v[1] * 256 + v[2] for q in ('pal', 'brass', 'vel') for v in getattr(it, q, {}).values()] + [3 * 65536 + 4 * 256 + 5]
                for i, q in enumerate(p):
                    if i % z and q is p[i - 1]: out.append(out[-1]); continue
                    f = i // z; DR.SWING = {f: sws[i]}; DR.MIRRORED = set(); w = 96 + 2 * PD
                    if hasattr(it, 'swing'): it.swing = DR.SWING
                    d, e = q.draw(it, n, N, f, B32.Half(f + .5) if i % z else f, [lift[i]] * N if any_up else [])
                    x = plain[i]; m = (d != x).any(-1); assert not (m & (d[..., 3] == 0)).any(), (n, k, i); big = np.zeros((w, w, 4), np.uint8)
                    if e is not None: big = e.copy(); big[93 + int(math.floor(lift[i])) + PD:] = 0
                    y = big[PD:-PD, PD:-PD]; y[(x[..., 3] > 0) | m] = 0; o = np.where(m[..., None], d, 0).astype(np.uint8); code = o[..., 0].astype(int) * 65536 + o[..., 1].astype(int) * 256 + o[..., 2]
                    o[m & np.isin(code, W.OLDPAL) & ~np.isin(code, pal)] = 0; y[m] = o[m]; out.append(I2.real(big))
                os.makedirs(f'dov/{k}', exist_ok=True); Image.fromarray(np.concatenate(out, 1)).save(f'dov/{k}/{n}.png')
            print(n, 'done', round(time.time() - t0), flush=True)
