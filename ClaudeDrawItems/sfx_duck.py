"""The squeaky duck's sounds -> src/App/Assets/Sounds/ (their names: new_look/duck32.py puts them in sounds.json).

    python ClaudeDrawItems/sfx_duck.py

A rubber squeeze is a reedy squeak that slides up, then a little down; letting go is the softer wheeze of the air going back in."""
import os
import numpy as np
from scipy.io import wavfile
import sfx2 as X
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Assets', 'Sounds')


def tone(rng, dur, pts, oq, air, a, r, jitter=.012, shimmer=.07):
    t = X.T(dur); f0 = X.interp(t / dur, *zip(*pts)); x = X.formants(np.diff(X.glottal_flow(f0, rng, oq=oq, jitter=jitter, shimmer=shimmer), prepend=0.), [(2300, 600), (4300, 1000)])
    return (x / np.max(np.abs(x)) + X.bp(rng.standard_normal(len(t)), 1800, 7000) * air) * np.clip(t / a, 0, 1) * np.clip((dur - t) / r, 0, 1)


def save(name, x): wavfile.write(os.path.join(OUT, name + '.wav'), X.SR, x if x.dtype == np.int16 else (np.clip(x, -1, 1) * 32767).astype(np.int16)); print(name, round(len(x) / X.SR, 2), 's')


def whole(name, seed, lo, hi, end, d1, d2, back):
    rng = np.random.default_rng(seed); k = dict(jitter=.01, shimmer=.06); sq = tone(rng, d1, [(0, lo), (.25, hi), (.7, hi * .96), (1, end)], .45, .05, .008, .03, **k)
    wh = tone(rng, d2, [(0, end * .78), (.5, end * .92), (1, end * .6)], .6, .16, .02, .05, **k) * back; save(name, X.finish(X.room(X.mix(d1 + d2 + .06, [(0, sq), (d1 + .035, wh)]), rng, rt=.15, mix=.07), -20))


def parts(name, seed, level, *ps):
    rng = np.random.default_rng(seed); at, l = 0., []
    for gap, vol, *p in ps: at += gap; l.append((at, tone(rng, *p) * vol)); at += p[0]
    save(name, X.finish(X.room(X.mix(at + .06, l), rng, rt=.15, mix=.07), level))


def squeeze(lo, hi, end, d): return (0, 1, d, [(0, lo), (.3, hi), (.7, hi * .97), (1, end)], .45, .05, .006, .025)
def wheeze(end, d, v=.35): return (.03, v, d, [(0, end * .78), (.5, end * .92), (1, end * .6)], .6, .16, .02, .05)


if __name__ == '__main__':
    for i, a in enumerate(((301, 900, 1650, 1400, .15, .12, .35), (302, 1000, 1850, 1500, .11, .10, .3), (303, 820, 1500, 1180, .24, .14, .4)), 1): whole(f'duck_squeak_{i}', *a)
    for i, a in enumerate(((1150, 1900, 1650, .055), (1250, 2050, 1750, .045), (1050, 1750, 1500, .065)), 1): parts(f'duck_squeak_small_{i}', 310 + i, -23, squeeze(*a))
    parts('duck_squeak_long_1', 321, -19, (0, 1, .42, [(0, 850), (.12, 1750), (.3, 1650), (.55, 1800), (.8, 1600), (1, 1000)], .42, .06, .006, .06), wheeze(1150, .2, .45))
    parts('duck_squeak_long_2', 322, -19, (0, 1, .36, [(0, 900), (.15, 1900), (.4, 1700), (.6, 1850), (1, 1150)], .42, .06, .006, .05), wheeze(1200, .18, .45))
    for i, a in enumerate(((900, 1650, 1450, .15), (980, 1800, 1520, .12), (850, 1560, 1350, .18)), 1): parts(f'duck_squeeze_{i}', 330 + i, -20, squeeze(*a))
    for i, a in enumerate(((1300, .15), (1420, .12)), 1): parts(f'duck_let_go_{i}', 340 + i, -27, wheeze(*a, 1))
