"""The tricks that go wrong, the signs after a try and what he does under them: the 10 clips, with every piece of clothing and in the black coat.
After new_look/make.py install (its mkbuild.py must have made build2.py: python mkbuild.py in new_look). From any folder:

    python build.py coat            strips -> out/       about 4 minutes
    python build.py wear 0 2        two terminals: 0 2 and 1 2, about 25 minutes -> wear/
    python build.py black           the black coat -> black/, about 5 minutes (black/make.py doesn't know these clips: run this after it)
    python build.py install         strips/, strips_silver/, props/raven.png, ronda_anim.json, clothes/ and wear.json
    python sign.py                  the signs -> Sprites/trick_sign.png and trick_sign.json

fails.py: give paw, roll over, backflip (16 fps poses, tween.py doubles them). fails2.py: high five, kiss. raven_spin.py with turning.py: spin.
raven.py: the raven. react.py: glad and sad under the sign.
sfx_signs.py: the sounds."""
import sys, os, json, math, time
HERE = os.path.dirname(os.path.abspath(__file__)); NL = os.environ.get('NEW_LOOK') or os.path.join(os.path.dirname(HERE), 'new_look'); sys.dont_write_bytecode = True
WHAT = sys.argv[1] if len(sys.argv) > 1 else ''; os.chdir(NL); sys.path[:0] = [HERE, NL]
if WHAT == 'wear': import build2 as B, wearfix, items as I, items2 as I2
import numpy as np
from PIL import Image
import newdog as W, tween as TW, d32, dress as DR, where
SP = where.APP + 'Sprites/'; FAILS = ('fail_give_paw', 'fail_spin', 'fail_roll_over', 'fail_high_five', 'fail_backflip', 'fail_kiss'); SIGN = ('sign_glad', 'sign_glad_over', 'sign_sad', 'sign_sad_over'); ALL = FAILS + SIGN
KEEP = []; MOVE = {}


def ink(a): a = a.copy(); a[(a[..., :3] == (22, 24, 30)).all(-1) & (a[..., 3] > 0)] = (3, 4, 5, 255); a[a[..., 3] == 0] = 0; return a


def record(fn, known={}):
    """a clip drawn once, every frame taken apart by tween.py. known: pictures that were drawn before -> their Take"""
    TW.DER.clear(); TW.SPN.clear(); TW.LOG.clear(); DR.ITEM = None; DR.EXTRA.clear(); DR.LIFT = []; TW.REC[0] = True
    try: fr = fn()
    finally: TW.REC[0] = False
    by = {id(g['out']): g for g in TW.LOG}; KEEP.append((fr, list(TW.LOG), dict(TW.DER), dict(TW.SPN))); o = []
    for f in fr:
        if id(f) in known: o.append(known[id(f)]); continue
        q = f; ps = []
        while id(q) not in by: _, q, d = TW.DER[id(q)]; ps.insert(0, d)
        t = TW.Take(by[id(q)], ps); t.edge = (f[..., :3] == (3, 4, 5)).all(-1) & (t.draw() != f).any(-1); o.append(t)      # outline its clip draws after the layers
    return o


def doubled(n, mv=None, up=None, cut=()):
    """16 fps poses with a real pose between every two; none after the ones in cut"""
    real, c = TW.mid, [0]

    def mid(a, b, d=(0, 0)):
        i = c[0]; c[0] += 1; return None if i in cut else real(a, b, d)
    TW.mid = mid
    try: ts, fr, ms, sm, su = TW.doubled(n, dict(movePxPerFrame=mv, moveUpPxPerFrame=up))
    finally: TW.mid = real
    KEEP.append((fr,)); pair = lambda s, w: [v for q, m, z in zip(s, ms, w or [0] * len(s)) for v in (q if m is not None else (0, z))]
    MOVE[n] = pair(sm, mv), pair(su, up); return [t for a, m in zip(ts, ms) for t in (a, a if m is None else m)]


def takes(n):
    """-> the clip's frames as Takes; how it moves is in MOVE"""
    import fails as X
    X.LOWS.clear(); DR.CLIP = (n, 12, 8)
    if n in ('fail_give_paw', 'fail_roll_over'): return doubled(n)
    if n == 'fail_backflip': X.BF = X.backflip_frames(); return doubled(n, *X.backflip_moves(), {X.CUTAT})
    if n == 'fail_spin': import raven_spin; return record(raven_spin.spin)
    import fails2 as Y
    if n == 'fail_kiss': return record(Y.lie)
    if n == 'fail_high_five':
        old = dict(high_five_start=doubled('high_five_start'), high_five_loop=TW.takes('high_five_loop')[0], get_up=doubled('fail_roll_over')[-16:]); known = {}; pics = {k: [t.draw().copy() for t in v] for k, v in old.items()}
        for k, v in old.items(): known.update({id(p): t for p, t in zip(pics[k], v)})
        KEEP.append(pics); Y.strip = pics.get; MOVE[n] = [0] * 190, [0] * 190; k = 24 + 6 + 10 + 1 + 21 + 1 + 38 + 1 + 3
        for j, v in enumerate((2, 2, 2, 1, 1, 1)): MOVE[n][0][k + j] = v
        return record(Y.high_five, known)
    import react as Z
    out = []
    for f in Z.CLIPS[n](): t = getattr(f, '__self__', None); out.append(t if isinstance(t, TW.Take) else record(lambda: [f()])[0])
    return out


def coated(t, n, i):
    a = ink(d32.coat(t, n, i)); e = getattr(t, 'edge', None)
    if e is not None: a[e & (a[..., 3] > 0)] = (3, 4, 5, 255)
    return a


def coat(folder):
    os.makedirs(f'{HERE}/{folder}', exist_ok=True)
    for n in ALL:
        a = np.stack([coated(t, n, i) for i, t in enumerate(takes(n))]); KEEP.clear(); np.save(f'{HERE}/{folder}/{n}.npy', a); z = [0] * len(a); mv, up = MOVE.get(n, (z, z))
        json.dump([[int(v) if v == int(v) else v for v in l] for l in (mv, up)], open(f'{HERE}/{folder}/{n}.json', 'w')); print(n, len(a), 'below the floor', [i for i, f in enumerate(a) if f[93:, :, 3].any()], flush=True)


def moved(e, ps):
    """what sticks out of his frame goes along when tween.py mirrors, turns or squashes the finished drawing"""
    P = DR.PAD; n = len(e); y, x = np.mgrid[-P:n - P, -P:n - P]
    for q in ps:
        if q[0] == 'mirror': e = e[:, ::-1]; continue
        sy, sx = {'shift': lambda: (y, x - q[1]), 'upside': lambda: (135 - y, x), 'squash': lambda: (np.round(92 - (92 - y) / q[1]).astype(int), x)}[q[0]]()
        ok = (sy >= -P) & (sy < n - P) & (sx >= -P) & (sx < n - P); o = np.zeros_like(e); o[ok] = e[sy[ok] + P, sx[ok] + P]; e = o
    return e.copy()


def wear(part, parts, only=None, clips=None):
    import build32
    P = DR.PAD; w = 96 + 2 * P; items = only or [i.key for i in I.ITEMS] + ['glasses_r', 'sixseven_r']; B.CALM |= {'sign_sad', 'fail_kiss'}; I2.QUICK |= {'fail_backflip', 'fail_roll_over', 'fail_high_five'}
    for n in clips or sorted(ALL, key=lambda n: -len(np.load(f'{HERE}/out/{n}.npy')))[part::parts]:
        if all(os.path.exists(f'{HERE}/wear/{k}/{n}.png') for k in items): continue
        t0 = time.time(); ts = takes(n); N = len(ts); look = np.load(f'{HERE}/out/{n}.npy'); mv, up = json.load(open(f'{HERE}/out/{n}.json')); high = any(up); LF = [0, *np.cumsum(up)[:-1].tolist()] if high else []
        B.J['clips'][n] = dict(frames=N, fps=32, loop=False, movePxPerFrame=mv); mir = {i for i, t in enumerate(ts) if ('mirror',) in t.ps}

        def draw(it, i): DR.EXTRA.clear(); DR.LIFT = LF; DR.CLIP = (n, N, 32); DR.CALL = i; DR.FRAME = {}; DR.MIRRORED = mir; DR.ITEM = it; a = ts[i].draw(); DR.ITEM = None; return a, DR.EXTRA[-1][0] if it is not None and DR.EXTRA else None
        it = I.BYKEY['collar']; it.swing = None; it.log = []; DR.SWING = {}
        for i in range(N): draw(it, i)
        log, it.log = it.log, None; DR.LIFT = LF; sw = B.swing(n, log, N); plain = [draw(None, i)[0].copy() for i in range(N)]
        assert all(np.array_equal(x[..., 3], y[..., 3]) for x, y in zip(plain, look)), n
        for k in items:
            if os.path.exists(f'{HERE}/wear/{k}/{n}.png'): continue
            it = I.BYKEY[k]; out = []; DR.SWING = sw; pal = [v[0] * 65536 + v[1] * 256 + v[2] for q in ('pal', 'brass', 'vel') for v in getattr(it, q, {}).values()] + [3 * 65536 + 4 * 256 + 5]
            if hasattr(it, 'swing'): it.swing = sw
            for i in range(N):
                if i and ts[i] is ts[i - 1]: out.append(out[-1]); continue
                d, e = draw(it, i); x = plain[i]; m = (d != x).any(-1); assert not (m & (d[..., 3] == 0)).any(), (n, k, i); b = np.zeros((w, w, 4), np.uint8)
                if e is not None: b = moved(e, ts[i].ps); b[93 + int(LF[i] if high else 0) + P:] = 0
                y = b[P:-P, P:-P]; y[(x[..., 3] > 0) | m] = 0; o = np.where(m[..., None], d, 0).astype(np.uint8); c = o[..., 0].astype(int) * 65536 + o[..., 1].astype(int) * 256 + o[..., 2]
                o[m & np.isin(c, W.OLDPAL) & ~np.isin(c, pal)] = 0; y[m] = o[m]; out.append(I2.real(b))
            os.makedirs(f'{HERE}/wear/{k}', exist_ok=True); Image.fromarray(np.concatenate(out, 1)).save(f'{HERE}/wear/{k}/{n}.png')
        KEEP.clear(); print(n, 'done', round(time.time() - t0), 's', flush=True)


def black():
    """the same drawings in a copy of new_look with the black coat's colours, as black/make.py does"""
    import shutil, subprocess, tempfile
    gen = os.path.dirname(HERE)
    with tempfile.TemporaryDirectory() as t:
        shutil.copytree(gen, t + '/ClaudeDrawItems', ignore=shutil.ignore_patterns('previews', '__pycache__', 'out*', 'mid', 'ov*', 'final*', 'dout', 'dov', 'wear', 'trick_signs')); os.makedirs(t + '/src/App/Assets/Sprites/strips')
        shutil.copytree(where.APP + 'Sprites', t + '/src/App/Assets/Sprites', dirs_exist_ok=True); w = t + '/ClaudeDrawItems/new_look'
        for f in ('blackcoat.py', 'black_stand.npy', 'black_head.npy'): shutil.copy(f'{gen}/black/{f}', w)
        with open(w + '/newdog.py', 'a', encoding='utf-8') as f: f.write("\nexec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'blackcoat.py'), encoding='utf-8').read())\n")
        subprocess.run([sys.executable, HERE + '/build.py', 'black_coat'], env=dict(os.environ, NEW_LOOK=w, PYTHONUTF8='1'), check=True)
    for n in ALL:
        a, b = np.load(f'{HERE}/out/{n}.npy'), np.load(f'{HERE}/black/{n}.npy'); assert np.array_equal(a[..., 3], b[..., 3]), n


def install():
    import shutil, subprocess, tempfile, raven
    J = json.load(open(SP + 'ronda_anim.json', encoding='utf-8')); png = lambda n: np.array(Image.open(n).convert('RGBA'))
    for n in ALL:
        for f, d in (('out', 'strips'), ('black', 'strips_silver')): Image.fromarray(np.concatenate(np.load(f'{HERE}/{f}/{n}.npy'), 1)).save(f'{SP}{d}/{n}.png')
        mv, up = json.load(open(f'{HERE}/out/{n}.json')); e = dict(file=f'strips/{n}.png', frames=len(mv), fps=32, loop=False, movePxPerFrame=mv)
        if any(up): e['moveUpPxPerFrame'] = up
        J['clips'][n] = e
    open(SP + 'ronda_anim.json', 'w', encoding='utf-8', newline='\n').write(json.dumps(J, indent=2)); Image.fromarray(np.concatenate(raven.flap(), 1)).save(SP + 'props/raven.png')
    with tempfile.TemporaryDirectory() as t:                     # the app's clothes plus these, packed again
        os.makedirs(t + '/ov'); old = json.load(open(SP + 'wear.json', encoding='utf-8'))
        for e in [q for i in old['items'] for q in (i, i.get('right')) if q]: e['clips'] = {n: v for n, v in e['clips'].items() if n not in ALL}
        json.dump(old, open(t + '/old.json', 'w')); clothes = where.GEN + '/clothes'
        code = "import json, sys; sys.path[:0] = [%r, %r]; import unpack as U\nfor i in json.load(open('old.json'))['items']:\n    U.unpack(i, i['key'])\n    if 'right' in i: U.unpack(i['right'], i['key'] + '_r')" % (clothes, where.GEN)
        subprocess.run([sys.executable, '-c', code], cwd=t, check=True); shutil.copytree(HERE + '/wear', t + '/ov', dirs_exist_ok=True); subprocess.run([sys.executable, clothes + '/atlas.py'], cwd=t, check=True)


if __name__ == '__main__':
    if WHAT == 'coat': coat('out')
    elif WHAT == 'black_coat': coat('black')
    elif WHAT == 'black': black()
    elif WHAT == 'install': install()
    elif WHAT == 'wear': wear(*(map(int, sys.argv[2:4]) if len(sys.argv) > 3 else (0, 1)), sys.argv[4].split(',') if len(sys.argv) > 4 and sys.argv[4] else None, sys.argv[5].split(',') if len(sys.argv) > 5 else None)
