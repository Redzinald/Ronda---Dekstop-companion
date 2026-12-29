"""The sounds of the tricks that go wrong and of the signs -> a folder of WAVs and cues.json (what plays when).

    python ClaudeDrawItems/trick_signs/sfx_signs.py <folder>

Everything here is cut from real recordings on Freesound under CC0 (public domain: free in a game that's sold, no credit needed): a raven, an
avalanche, an earthquake, rocks, feet in deep dirt, a shovel, wood that splinters, a dog's tag. Nothing is made in code but the soft paw (sfx2.py)."""
import json, os, subprocess, sys, tempfile
import numpy as np
from scipy.io import wavfile
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sfx2 import SR, T, bp, hp, lp, mix, pad, room
from sfx4 import finish, loudest, unit

REC = os.path.join(tempfile.gettempdir(), 'ronda_sign_recordings')
SOURCES = {250095: ('trouxel', 'Corbeau 1', '250/250095_2708556'), 503672: ('RavenWolfProds', 'Shovel in dirt', '503/503672_9619518'),
           817568: ('SilverDubloons', 'scrabblePieceOnWood', '817/817568_15868577'), 611827: ('AKFeniks', 'Dog Collar Jingling', '611/611827_7493314'),
           438683: ('craigsmith', 'Avalanche', '438/438683_2524442'), 438690: ('craigsmith', 'Earth Quake', '438/438690_2524442'),
           438684: ('craigsmith', 'Small Rockslide', '438/438684_2524442'),   # its first 1.5 s is a man saying the number
           438685: ('craigsmith', 'Rocks Fall in Heavy Slide', '438/438685_2524442'), 480668: ('craigsmith', 'Slow Footsteps Deep Dirt', '480/480668_2524442'),
           483354: ('craigsmith', 'Wood Splinters and Creaks', '483/483354_2524442')}


def recording(i, _c={}):
    if i not in _c:
        p = os.path.join(REC, f'{i}.wav')
        if not os.path.exists(p):
            os.makedirs(REC, exist_ok=True); subprocess.run(['curl', '-sfL', '-o', p[:-3] + 'ogg', f'https://cdn.freesound.org/previews/{SOURCES[i][2]}-hq.ogg'], check=True)
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', p[:-3] + 'ogg', '-ac', '1', '-ar', str(SR), p], check=True)
        _c[i] = wavfile.read(p)[1] / 32768
    return _c[i]


def cut(i, a, b, up=.004, down=.05, low=60, speed=1., high=None):
    """seconds a to b, eased in and out; speed under 1 = slower and deeper"""
    x = hp(recording(i), low)[int(a * SR):int(b * SR)]; n = int(len(x) / speed); x = np.interp(np.arange(n) * speed, np.arange(len(x)), x)
    if high: x = lp(x, high)
    u, d = int(up * SR), min(int(down * SR), len(x)); x[:u] *= np.linspace(0, 1, u); x[-d:] *= np.linspace(1, 0, d) ** 1.5; return x


STABS = (1.93, 2.88, 4.83, 6.23, 7.27, 8.18, 8.89)                      # the shovel goes in
def stab(k, speed, len_=.3, high=3500): a = STABS[k % len(STABS)]; return unit(cut(503672, a, a + len_, .003, .14, 60, speed, high))
def wood(speed): return unit(cut(817568, .015, .30, .001, .06, 80, speed))
def dirt(a, len_, speed=.8): return unit(cut(480668, a, a + len_, .002, .12, 50, speed))               # a heavy foot in deep earth
def rocks(a, len_, speed=1., high=6000): return unit(cut(438684, a, a + len_, .004, .15, 60, speed, high))
def slide(a, len_, speed=.8): return unit(cut(438685, a, a + len_, .004, .15, 60, speed, 3500))      # big rocks, close
def crack(a, len_, speed=.8): return unit(cut(483354, a, a + len_, .002, .08, 90, speed, 6500))       # wood that gives
def tag(a, len_, speed=1.): return unit(cut(611827, a, a + len_, .002, .1, 900, speed))


def s_raven(v):
    """two calls as it flies over, not close"""
    c = [cut(250095, *q, .02, .12, 450) for q in ((3.02, 3.48), (3.74, 4.2), (2.27, 2.7))]
    return finish(room(lp(mix(1.35, [(0, unit(c[v])), (.62, .72 * unit(c[(v + 1) % 3]))]), 5200), np.random.default_rng(v), rt=.5, mix=.12), -26)


def s_shake(v):
    """the ground trembles and swells until the sign breaks through (1.13 s), goes on under it, and dies away; small stones rattle along"""
    r = np.random.default_rng(10 + v); d = 2.35; t = T(d); up = np.interp(t, [0, .25, 1.1, 1.85, d], [0, .3, 1, .8, 0]) ** 1.2
    fit = lambda x: np.pad(x, (0, max(0, len(t) - len(x))))[:len(t)]
    roar = fit(unit(cut(438683, (8., 12.)[v], (8., 12.)[v] + 2.4, .01, .05, 45, .9, 2600))); quake = fit(unit(cut(438690, (20., 34.)[v], (20., 34.)[v] + 4.8, .01, .05, 22, 1.9)))
    tremble = 1 + .35 * np.sin(2 * np.pi * np.cumsum(11.5 + 1.5 * np.sin(2 * np.pi * .9 * t + v)) / SR)
    p = [(0, (roar + .7 * quake) * up * tremble), (0, .22 * fit(rocks((21., 9.)[v], 2.3, .95)) * up * tremble)]
    return finish(mix(d + .05, p), -24)


def s_push(v):
    """one heave: the earth bursts open, the wood groans, clods and crumbs fall back"""
    r = np.random.default_rng(20 + v)
    earth = [(0, dirt((22.68, 4.88, 7.01)[v], .5, .7)), (.015, .8 * slide((36.21, 24.6, 38.15)[v], .4, .75)), (.05, .55 * stab(v, .75))]
    wood_ = [(.03, .5 * crack((14.52, 37.25, 45.03)[v], .4, .72))]
    crumbs = [(.22, .28 * rocks((13.1, 5.38, 12.55)[v], .5)), (.34, .25 * dirt((5.75, 9.13, 15.42)[v], .4, 1.05))]
    return finish(room(mix(.95, earth + wood_ + crumbs), r, rt=.15, mix=.05), -21)


def s_drop(v):
    """the boards crack and rattle, it goes down into the earth, and the earth falls in after it"""
    r = np.random.default_rng(30 + v)
    return finish(room(mix(1.25, [(0, .55 * crack((30.45, 4.32)[v], .3, .8)), (.1, .3 * wood(.7)), (.2, .3 * wood(.6)), (.3, dirt((22.42, 13.9)[v], .5, .62)), (.31, .7 * slide((26.55, 36.21)[v], .4, .65)), (.42, .5 * stab(3 + v, .6, .32, 2600)), (.6, .3 * rocks((8.05, 14.15)[v], .55)), (.72, .22 * dirt((9.13, 5.75)[v], .4, 1.))]), r, rt=.18, mix=.06), -22)


def s_nail(v):
    """the nail jumps out of the wood and the photo slips; it falls on the floor 0.73 s later and hops"""
    r = np.random.default_rng(40 + v); f = 1.15 + .1 * v; hit = lambda k, g: [(k, g * tag(3.36, .16, f)), (k, .5 * g * wood(1.9))]
    return finish(room(mix(1.5, [(0, .8 * crack((29.95, 41.14)[v], .12, 1.2)), (.03, .2 * wood(1.3))] + hit(.733, .8) + hit(1.073, .4) + hit(1.16, .18) + hit(1.22, .1)), r, rt=.15, mix=.08), -28)


def s_rosette(v):
    """a soft tap on the wood, and a little jingle for the good boy"""
    r = np.random.default_rng(50 + v); a = ((3.36, .28), (21.92, .3))[v]
    return finish(room(mix(.75, [(0, .8 * wood(.95)), (.0, .5 * unit(pad(r))), (.07, .55 * tag(a[0], a[1], 1.)), (.24, .3 * tag(a[0], a[1], 1.12))]), r, rt=.25, mix=.1), -26)


def s_scratch(v):
    """his hind paw in his fur, eight strokes, slower at the end"""
    r = np.random.default_rng(60 + v); p = []; a = 0.
    for i in range(8):
        b = (10.0, 11.0, 12.0, 21.3, 22.1, 23.0)[r.integers(6)] + r.uniform(0, .5); x = unit(cut(438684, b, b + .1, .03, .045, 350, r.uniform(.8, .95), 2300))
        p.append((a, x * r.uniform(.75, 1))); a += .1875 if i < 6 else .2
    return finish(mix(a + .1, p), -33)


def s_claws(v):
    """no grip: his claws run on the wall, then scrape all the way down"""
    r = np.random.default_rng(70 + v); p = [(i * .065 + r.uniform(0, .015), r.uniform(.4, .6) * unit(cut(817568, .015, .09, .001, .03, 700, r.uniform(1.8, 2.4)))) for i in range(9)] + [(i * .065, .4 * pad(r)) for i in range(9)]
    a = (9.5, 22.)[v]; x = unit(cut(438684, a, a + .7, .15, .15, 900, .9, 4200)); p.append((.55, .4 * x))
    return finish(room(mix(1.45, p), r, rt=.12, mix=.06), -31)


SOUNDS = dict(raven=(s_raven, 2), sign_shake=(s_shake, 2), sign_push=(s_push, 3), sign_drop=(s_drop, 2), sign_nail=(s_nail, 2), sign_rosette=(s_rosette, 2), scratch=(s_scratch, 2), wall_claws=(s_claws, 2))
q = lambda f, s, l=None: dict(frame=f, sound=s, **({'loudness': l} if l else {}))
# which sound on which frame; the ones that aren't above are in the app already
CLIPS = dict(
    fail_give_paw=[q(4, 'step'), q(40, 'step'), q(50, 'scratch'), q(108, 'step'), q(130, 'step')],
    fail_spin=[q(8, 'step', 1.5), q(16, 'step', 1.5), q(42, 'raven'), q(60, 'step', 1.5), q(68, 'step', 1.5), q(78, 'boof', .7), q(184, 'step', 1.5), q(194, 'step', 1.5)],
    fail_roll_over=[q(20, 'land'), q(104, 'sigh', .6), q(123, 'land', .7), q(170, 'ear_flap')],
    fail_high_five=[q(103, 'land', 1.4), q(122, 'sigh', .6), q(182, 'ear_flap')],
    fail_backflip=[q(2, 'step'), q(4, 'step'), q(18, 'step'), q(20, 'wall_claws'), q(59, 'land'), q(109, 'land', 1.3), q(176, 'ear_flap')],
    fail_kiss=[q(74, 'land', .6), q(118, 'sigh', .6), q(246, 'step'), q(254, 'step')],
    sign_glad=[q(f, 'step', 1.3) for f in range(14, 46, 8)] + [q(82, 'happy_bark', .7), q(87, 'land'), q(100, 'step'), q(108, 'step')],
    sign_glad_over=[q(36, 'step')],
    sign_sad=[q(70, 'sigh', .5), q(108, 'sad_whine', .8)],
    sign_sad_over=[q(46, 'ear_flap')])
# frames from the moment the ground starts to shake; from the moment the sign is up, in ms; and as it drops
SIGN = dict(frames=[q(0, 'sign_shake'), q(36, 'sign_push'), q(46, 'sign_push'), q(57, 'sign_push', 1.2)], learnedMs=[dict(ms=200, sound='sign_rosette')], failedMs=[dict(ms=380, sound='sign_nail')], drop='sign_drop')

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for n, (f, k) in SOUNDS.items():
        for v in range(k): x = np.clip(f(v), -1, 1); wavfile.write(f'{out}/{n}_{v + 1}.wav', SR, (x * 32767).astype(np.int16)); print(n, v + 1, round(len(x) / SR, 2), 's', round(float(loudest(x)), 1), 'dB, peak', round(float(np.abs(x).max()), 2))
    json.dump(dict(versions={n: k for n, (_, k) in SOUNDS.items()}, clips=CLIPS, sign=SIGN), open(f'{out}/cues.json', 'w'), indent=1)
