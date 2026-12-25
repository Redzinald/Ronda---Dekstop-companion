"""every item on every clip -> ov/<item>/<clip>.png : only the pixels the item changes (same 96x96 frames)

    python build.py <part> <parts> [item,item,...]

renders the clips part::parts (run several in parallel, e.g. 0 2 and 1 2); without a list, every item.
Checks first that each plain clip matches the app's strip exactly."""
import sys, os, json, math, time
import numpy as np
from PIL import Image
import dress as DR, allclips
G = allclips.clip_groups(); DR.hook_modules()
import pet as P, pet2 as Q, sleep as S, items as I, items2 as I2, items3, items4
for n, f in dict(pet_start=P.start_frames, pet_loop=P.loop_frames, pet_end=P.end_frames, pet_cursor_start=P.cursor_start,
                 pet_cursor_loop=P.cursor_loop, pet_cursor_end=P.cursor_end, pat_start=Q.pat_start, pat_loop=Q.pat_loop, pat_end=Q.pat_end,
                 belly_start=Q.belly_start, belly_loop=Q.belly_loop, belly_end=Q.belly_end, lie_down=S.lie_down, rest_loop=S.rest_loop,
                 doze_off=S.doze_off, sleep_loop=S.sleep_loop, sleep_dream=S.sleep_dream, wake_up=S.wake_up, get_up=S.get_up).items(): G[n] = f
APP = os.path.join(os.path.dirname(DR.GEN), 'src', 'App', 'Assets', 'Sprites') + '/'
J = json.load(open(APP + 'ronda_anim.json')); FPS = J['fps']

def run(name, item):
    DR.ITEM = item; DR.CALL = 0; DR.HAND_I = 0; DR.EXTRA.clear(); cl = J['clips'][name]; up = cl.get('moveUpPxPerFrame'); DR.LIFT = [0, *np.cumsum(up)[:-1].tolist()] if up else []; DR.CLIP = (name, cl['frames'], cl.get('fps', FPS))
    try: return np.stack(G[name]())
    finally: DR.ITEM = None

CALM = {'idle_loop', 'idle_blink', 'look_loop', 'look_blink', 'rest_loop', 'sleep_loop', 'doze_off', 'ball_hold_loop', 'offer_wait_loop', 'offer_up_wait_loop',
        'bone_hold_loop', 'bone_chew_loop'}
def swing(name, log, n):
    """the tag: a damped pendulum hung on the collar, driven by how the collar moves"""
    cl = J['clips'][name]; fps = cl.get('fps', FPS); mv = cl.get('movePxPerFrame') or [0] * n
    ids = []                                                        # dressed frame -> animation frame (lie_down tries poses)
    for k, r in enumerate(log):
        ids.append(0 if k == 0 else ids[-1] + (0 if len(log) > n and abs(r[1] - log[k - 1][1]) + abs(r[2] - log[k - 1][2]) < 1e-9 else 1))
    m = ids[-1] + 1; D = np.zeros((m, 4))
    for i, r in zip(ids, log): D[i] = r[1], r[2], r[4], r[5]
    D[:, 0] -= np.array([0, *np.cumsum((list(mv) + [0] * m)[:m])[:-1]])      # where the app has carried him
    if DR.LIFT: D[:, 1] -= np.array((DR.LIFT + [0] * m)[:m])
    loop, dt, L, grav = cl.get('loop'), 1 / fps, 5.0, 1000.0 if fps > 8 else 520.0
    gain = .3 if name in CALM else .75 if name == 'walk_loop' else 1.0 if fps > 8 else .8
    step = np.zeros((m, 4)); step[1:] = D[1:] - D[:-1]                         # how far collar and head moved into each frame
    if loop: step[0] = D[0] - D[-1]; step[0, 0] -= mv[-1] if mv else 0
    th = w = 0.0; out = []; prev = step[-1] if loop else np.zeros(4)
    for r in range(8 if loop else 1):
        for i in range(m):
            dv = np.clip(step[i] - prev, -3, 3); prev = step[i]
            w -= gain * (4.2 * dv[0] + 4.2 * dv[1] + 2.4 * dv[2] + 2.6 * dv[3])        # rad/s per px of jolt
            for _ in range(8):
                w += (-(grav / L) * math.sin(th) - 4.5 * w) * dt / 8; th += w * dt / 8
            if abs(th) > 1.0: th = math.copysign(1.0, th); w *= .3
            out.append(th)
    last = out[-m:]
    return {r[0]: last[i] for i, r in zip(ids, log)}

def moved(a, how, pad=0):
    """a drawing (or its padded overlay) after what the clip did to it: slid sideways, mirrored, turned upside down"""
    k, dx = how
    if k == 'mirrored': a = a[:, ::-1]
    if k == 'upside': u = np.zeros_like(a); r = np.arange(len(a)); q = 135 - (r - pad) + pad; g = (q >= 0) & (q < len(a)); u[r[g]] = a[q[g]]; a = u
    if dx: a = np.roll(a, dx, 1); a[:, slice(0, dx) if dx > 0 else slice(dx, None)] = 0
    return a

def match(plain, ex):
    """for each animation frame: which drawing it came from (some clips draw a pose twice) and what the clip did to it"""
    n, m = len(plain), len(ex); out = []; last = -1
    for i in range(n):
        A = plain[i][..., 3] > 0; best = (9, 0, None, None)
        for j in ([i] if m == n else range(m)):                  # as many drawings as frames: they come in order
            o = ex[j][1][..., 3] > 0; c = {(k, 0): (A != moved(o, (k, 0))).sum() / A.sum() for k in ('as is', 'mirrored', 'upside')}
            if m == n and min(c.values()) > .02:
                for k in ('as is', 'mirrored'):
                    for dx in range(-8, 9): c[k, dx] = (A != moved(o, (k, dx))).sum() / A.sum()
            k = min(c, key=c.get); best = min(best, (c[k], abs(j - last - 1), j, k))
        ok = best[0] < .15; last = best[2] if ok else last + 1; out.append((best[2], best[3]) if ok else (None, None))
    return out

def main(which, names):
    rep = {}; P = DR.PAD
    for n in names:
        if all(os.path.exists(f'ov/{k}/{n}.png') for k in which): print(n, 'already made', flush=True); continue
        DR.HANDS.clear(); DR.SWING = {}; DR.FRAME = {}; DR.MIRRORED = set(); plain = run(n, None)
        ref = np.array(Image.open(APP + f'strips/{n}.png').convert('RGBA')); assert np.array_equal(np.concatenate(plain, 1), ref), n
        it = I.BYKEY['collar']; it.swing = None; it.log = []; run(n, it); log, it.log = it.log, None; how = match(plain, DR.EXTRA)
        if len(DR.EXTRA) != len(plain):                          # drawn in another order than it plays: swing and spin in playing order
            by = {r[0]: r for r in log}; log = [by[j] for j, _ in how]; DR.FRAME = {j: i for i, (j, _) in enumerate(how)}
        it.swing = DR.SWING = swing(n, log, len(plain))
        if len(DR.EXTRA) != len(plain) or any(j is None for j, _ in how): print(n, len(plain), 'frames,', len(DR.EXTRA), 'drawings, unmatched', [i for i, h in enumerate(how) if h[0] is None])
        DR.MIRRORED = {j for j, h in how if h and h[0] == 'mirrored'}
        for k in which:
            if os.path.exists(f'ov/{k}/{n}.png'): continue                 # already made (a restarted run picks up where it stopped)
            it = I.BYKEY[k]; d = run(n, it); m = (d != plain).any(-1); ex = list(DR.EXTRA)
            assert not (m & (d[..., 3] == 0)).any(), (n, k)
            ov = np.where(m[..., None], d, 0).astype(np.uint8)
            pal = {tuple(v) for a in ('pal', 'brass', 'vel') for v in getattr(it, a, {}).values()}
            cols = {tuple(int(v) for v in c) for c in ov[m][:, :3]}
            if cols - pal: rep[f'{k}/{n}'] = [int(sum(((ov[..., :3] == c).all(-1) & m).sum() for c in cols - pal)), sorted(cols - pal)[:4]]
            big = np.zeros((len(ov), 96 + 2 * P, 96 + 2 * P, 4), np.uint8); lost = 0
            for i in range(len(ov)):
                j, h = how[i]; e = ex[j][0] if j is not None else None; lost += j is None
                if e is not None: big[i] = moved(e, h, P); big[i, 93 + (DR.LIFT[i] if DR.LIFT else 0) + P:] = 0
                mid = big[i, P:-P, P:-P]; mid[(plain[i][..., 3] > 0) | m[i]] = 0; mid[m[i]] = ov[i][m[i]]
            if lost and any(e[0] is not None for e in ex): print('not placed', k, n, lost)
            os.makedirs(f'ov/{k}', exist_ok=True); Image.fromarray(I2.real(np.concatenate(big, 1))).save(f'ov/{k}/{n}.png')
        print(n, 'done', flush=True)
    json.dump(rep, open(f'rep_{os.getpid()}.json', 'w')); print('odd colours', rep)

if __name__ == '__main__':
    names = [n for n in J['clips'] if not n.endswith('_zzz')]
    a, b = int(sys.argv[1]), int(sys.argv[2]); which = sys.argv[3].split(',') if len(sys.argv) > 3 else [i.key for i in I.ITEMS] + ['glasses_r', 'sixseven_r']
    names.sort(key=lambda n: -J['clips'][n]['frames'])
    t = time.time(); main(which, names[a::b]); print('done', round(time.time() - t))
