"""Rebuild the silver blaze coat into the app.

    python ClaudeDrawItems/silver/export.py [out folder] [clip,clip,...]

Draws every clip of ronda_anim.json and the two puppy strips of the Stats page in the coat of silver.py, into
src/App/Assets/Sprites/strips_silver/: the same names, frames, anchors and moves as strips/, so ronda_anim.json and wear.json
hold for both. About 5 minutes. It checks that his outline is the app's on every frame; only colours may differ.
A new clip: add it to clothes/allclips.py, export its blue strip, then run this with its name."""
import os, sys, json, subprocess, types
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(1, os.path.join(HERE, '..', 'clothes'))
import numpy as np
from PIL import Image
import silver as S

APP = os.path.join(HERE, '..', '..', 'src', 'App', 'Assets', 'Sprites')
CLIPS = json.load(open(os.path.join(APP, 'ronda_anim.json'), encoding='utf-8'))['clips']
SNACK = ('snack_', 'high_five_')                                          # drawn with snack.py loaded, the others without it: it changes letters and licks they use
load = lambda n: np.array(Image.open(os.path.join(APP, 'strips', n + '.png')).convert('RGBA'))
PUP = dict(S.LET, C='s3', B='s2', z='s2', A='s2', x='s1', t='g5', r='g4', s='g4', v='g4', w='g5', y='s1', p='g3', q='g3')     # whiter: he's still colouring in


def clips(out, names):
    if not names[0].startswith(SNACK):
        for m in ('snack', 'high_five'): sys.modules[m] = types.ModuleType(m); sys.modules[m].CLIPS = {}
    import allclips
    G = allclips.clip_groups()
    import pet as P, pet2 as Q, sleep as SL
    G.update(pet_start=P.start_frames, pet_loop=P.loop_frames, pet_end=P.end_frames, pet_cursor_start=P.cursor_start,
             pet_cursor_loop=P.cursor_loop, pet_cursor_end=P.cursor_end, pat_start=Q.pat_start, pat_loop=Q.pat_loop, pat_end=Q.pat_end,
             belly_start=Q.belly_start, belly_loop=Q.belly_loop, belly_end=Q.belly_end, lie_down=SL.lie_down, rest_loop=SL.rest_loop,
             doze_off=SL.doze_off, sleep_loop=SL.sleep_loop, sleep_dream=SL.sleep_dream, wake_up=SL.wake_up, get_up=SL.get_up)
    for n in names:
        o = S.finish(np.concatenate(list(G[n]()), 1))[1]; ref = load(n)
        assert np.array_equal(o[..., 3], ref[..., 3]), f'{n}: his outline is not the app\'s'
        Image.fromarray(o).save(os.path.join(out, n + '.png'))
        if n + '_zzz' in CLIPS:                                           # the same sleep with Z's floating up: the Z's go on top
            z = load(n + '_zzz'); m = (z != ref).any(-1); o = o.copy(); o[m] = z[m]
            Image.fromarray(o).save(os.path.join(out, n + '_zzz.png'))
        print(n, flush=True)


def puppies(out):
    """read from the app's strips, recoloured by place (his head) and colour (the rest)"""
    for n in ('puppy_idle_loop', 'puppy_tired_loop'):
        a = np.array(Image.open(os.path.join(APP, 'strips', n + '.png')).convert('RGBA')); o = a.copy()
        for f in range(a.shape[1] // 96):
            F = a[:, f * 96:f * 96 + 96]; O = o[:, f * 96:f * 96 + 96]
            top = int(np.nonzero(F[:, :50, 3].any(1))[0][0])                                  # his head rides up and down: noise and eyes go with it
            for y, x in zip(*np.nonzero(F[..., 3])):
                ch = S.INV.get(tuple(int(v) for v in F[y, x, :3])); h = y - top
                if ch is None or ch not in PUP: continue
                t = PUP[ch]
                if x < 50 and h <= 24 and not (h > 22 and ch in 'BCzx'):
                    r = S.noise(x, h); tan = ch in 'hijkpqvwy'
                    if tan and 11 <= h <= 13 and (33 <= x <= 36 or x <= 27): t = 'am' if ch in 'hj' and h == 13 or ch in 'ji' else 'k2'
                    elif tan and h <= 9: t = 'w2' if ch in 'vwq' else 'w1'
                    elif tan: t = 'w2' if h > 19 and r < .3 else 'k3' if r < .35 else 'k2'
                    elif ch in 'defg': t = 'k1' if r < .5 else 'k2' if r < .9 else 'k3'
                    elif ch in 'CB' and h < 16: t = 's4' if r < .6 else 's3'
                    elif ch == 'r': t = 'g4'
                    elif ch == 'l' and h > 3: t = 'k3'
                O[y, x, :3] = S.TONE[t]
        Image.fromarray(o).save(os.path.join(out, n + '.png'))
        print(n, flush=True)


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(APP, 'strips_silver'); os.makedirs(out, exist_ok=True)
    if len(sys.argv) > 3:                                                 # one of the two passes
        clips(out, sys.argv[2].split(',')); sys.exit()
    names = sys.argv[2].split(',') if len(sys.argv) > 2 else [n for n in CLIPS if not n.endswith('_zzz')]
    for snack in (False, True):
        some = [n for n in names if n.startswith(SNACK) == snack]
        if some: subprocess.run([sys.executable, __file__, out, ','.join(some), 'pass'], check=True)
    if len(sys.argv) < 3: puppies(out)
