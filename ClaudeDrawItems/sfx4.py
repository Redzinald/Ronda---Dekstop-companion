"""Ronda sound effects v3: softer and missing sounds, made in code with the models of sfx2.py.
export_sounds.py puts them in the app; `python sfx4.py <folder>` only writes the WAVs and prints how loud they are."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from scipy.io import wavfile
from sfx2 import (SR, T, interp, bp, lp, hp, rms, formants, room, mix, trim_tail, voice, pad, paw, claw, huff,
                  glottal_flow, s_squeak)


def aw(x):
    """A-weighted copy: how loud each part is to an ear"""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6
    a = 12194 ** 2 * f ** 4 / ((f ** 2 + 20.6 ** 2) * np.sqrt((f ** 2 + 107.7 ** 2) * (f ** 2 + 737.9 ** 2)) * (f ** 2 + 12194 ** 2))
    return np.fft.irfft(X * a * 1.2589, len(x))


def loudest(x):
    """loudest 125 ms, A-weighted, in dB (LAFmax)"""
    c = np.cumsum(np.r_[0, aw(np.r_[x, np.zeros(SR // 8)]) ** 2])
    h = SR // 8
    return 10 * np.log10(np.max(c[h:] - c[:-h]) / h + 1e-15)


def finish(x, la, peak_db=-5.0, fade=0.004, tail=0.012):
    """levelled by ear (LAFmax), not by RMS, so soft sounds sit right next to each other"""
    x = trim_tail(hp(x - np.mean(x), 60), -56)
    x = x * 10 ** ((la - loudest(x)) / 20)
    lim = 10 ** (peak_db / 20)
    if np.max(np.abs(x)) > 0.7 * lim:
        x = lim * np.tanh(x / lim)
        x = x * min(1.4, 10 ** ((la - loudest(x)) / 20))
    a, b = int(fade * SR), int(tail * SR)
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


def unit(x):
    return x / (np.max(np.abs(x)) + 1e-12)


def swell(t, up, down, p=1.4):
    d = t[-1]
    return (np.clip(t / up, 0, 1) * np.clip((d - t) / down, 0, 1)) ** p


# ------------------------------------------------------------------ voice and breath
def s_yawn(seed):
    """a real yawn is mostly air: a slow breath in, a wide open 'haaah' sinking in pitch, lips closing"""
    r = np.random.default_rng(seed)
    ti = T(0.42)
    inn = formants(r.standard_normal(len(ti)), [(interp(ti, [0, .42], [650, 1050]), 380), (1900, 700)]) * swell(ti, .3, .1)
    d = 0.95
    t = T(d)
    out = formants(r.standard_normal(len(t)), [(interp(t, [0, .25, d], [560, 820, 420]), 260), (interp(t, [0, .25, d], [1200, 1450, 1000]), 380), (2600, 700)])
    out = lp(out, 3000) * swell(t, .16, .6)
    v = voice(d, [(0, 250), (.25, 330), (.6, 260), (1, 170)], r, [(0, .3), (.3, 1), (.8, .4), (1, .1)], F=(430, 330, 1080, 330, 2450, 100, 3500),
              bw=(240, 300, 420, 520), oq=.78, jitter=.022, shimmer=.1, noise=.5, attack=.2, decay_from=.45, tau=.17, lowpass_hz=2400)
    x = mix(1.5, [(0, unit(inn) * .33), (.36, unit(out) * .62), (.36, unit(v) * .55)])
    tc = T(.02)
    x = x + mix(1.5, [(1.3, lp(r.standard_normal(len(tc)), 900) * np.exp(-tc / .004) * .12)])
    return finish(room(x, r, mix=.1), -27, fade=.02, tail=.08)


def s_grumble(seed):
    """content dog being petted: a low closed-mouth 'mmrrm' sinking away into a breath"""
    r = np.random.default_rng(seed)
    d = .85 + .1 * r.random()
    x = voice(d, [(0, 118), (.25, 136), (.7, 112), (1, 92)], r, [(0, .02), (.4, .14), (1, .02)], F=(330, 260, 820, 260, 2100, 0, 3200),
              bw=(170, 240, 420, 520), oq=.7, jitter=.035, shimmer=.16, sub=.22, noise=.4, attack=.14, decay_from=.55, tau=.17, lowpass_hz=1500)
    t = T(d)
    x = unit(x * (.86 + .14 * np.sin(2 * np.pi * 21 * t + 1)))
    te = T(.45)
    b = formants(r.standard_normal(len(te)), [(560, 260), (1250, 420)]) * swell(te, .1, .32)
    return finish(room(mix(d + .4, [(0, x), (d - .22, unit(lp(b, 2200)) * .17)]), r, mix=.09), -31, fade=.02, tail=.06)


def s_whine(seed):
    """one small sad whine through the nose, lower and breathier than the held one"""
    r = np.random.default_rng(seed)
    d = .62 + .06 * r.random()
    x = voice(d, [(0, 520), (.3, 700), (.62, 640), (1, 470)], r, [(0, .2), (.4, .4), (1, .15)], F=(620, 160, 1500, 200, 2700, 0, 3700),
              bw=(280, 380, 520, 620), oq=.78, jitter=.012, shimmer=.07, noise=.22, attack=.13, decay_from=.55, tau=.12, lowpass_hz=2600, vib=(5, .018))
    t = T(d)
    br = bp(r.standard_normal(len(t)), 600, 2600) * swell(t, .2, .3)
    return finish(room(unit(x) + unit(br) * .12, r, mix=.12), -27, fade=.015, tail=.06)


def nose(r, d, amp, f):
    t = T(d)
    x = formants(r.standard_normal(len(t)), [(f, 600), (f * 2.05, 1100)])
    return unit(lp(x, 3800)) * np.sin(np.pi * np.clip(t / d, 0, 1) ** .7) ** 1.6 * amp


def s_sniff(seed, pattern):
    """air through a wet nose, without the hiss"""
    r = np.random.default_rng(seed)
    return finish(room(mix(.6, [(s, nose(r, .075 + .02 * r.random(), a, 1150 + 200 * r.random())) for s, a in pattern]), r, rt=.12, mix=.07), -31.5, fade=.008)


# ------------------------------------------------------------------ eating
def crackle(r, n, lo, hi, spread, tau, length=.2):
    out = []
    for _ in range(n):
        t = T(.012)
        c = bp(r.standard_normal(len(t)), lo, hi) * np.exp(-t / (tau * (.5 + r.random())))
        out.append((.004 + spread * r.random() ** 1.4, c * (.35 + r.random())))
    return mix(length, out)


def chewed(r, seed_n, lo, hi, spread, tau, body, la):
    t = T(.07)
    jaw = lp(r.standard_normal(len(t)), 420) * np.exp(-t / .02)
    x = unit(crackle(r, seed_n, lo, hi, spread, tau)) + mix(.2, [(0, unit(jaw) * body)])
    return finish(room(x, r, rt=.1, mix=.05), la)


def s_chew(seed):
    """kibble chewed with the mouth shut: heard through his cheeks"""
    r = np.random.default_rng(seed)
    return chewed(r, int(r.integers(7, 11)), 450, 2100, .1, .0022, .7, -33)


def s_biscuit(seed):
    """the first bite: the biscuit snaps, mouth still open"""
    r = np.random.default_rng(seed)
    t = T(.03)
    snap = bp(r.standard_normal(len(t)), 900, 4200) * np.exp(-t / .0045)
    x = mix(.24, [(0, unit(snap)), (.012, unit(crackle(r, 9, 900, 3800, .1, .0016)) * .6), (0, unit(lp(r.standard_normal(len(t)), 500) * np.exp(-t / .01)) * .5)])
    return finish(room(x, r, rt=.1, mix=.05), -29)


def s_gulp(seed):
    """a swallow: the throat closes with a soft 'glk', then opens"""
    r = np.random.default_rng(seed)
    d = .17
    t = T(d)
    f = interp(t, [0, .05, .11, d], [330, 520, 300, 210])
    tone = np.sin(2 * np.pi * np.cumsum(f) / SR) * swell(t, .018, .1, 1.2)
    wet = formants(r.standard_normal(len(t)), [(f * 1.6, 160), (f * 3.1, 320)]) * swell(t, .02, .1)
    tk = T(.02)
    k = bp(r.standard_normal(len(tk)), 500, 1700) * np.exp(-tk / .004)
    x = mix(.34, [(0, tone * .6), (0, unit(wet) * .55), (.002, unit(k) * .35), (.2, unit(k) * .16)])
    return finish(room(lp(x, 2400), r, rt=.1, mix=.05), -32)


def s_lick(seed):
    """one lap of the tongue over the bowl: a wet drag that lifts off"""
    r = np.random.default_rng(seed)
    d = .15 + .02 * r.random()
    t = T(d)
    f = interp(t, [0, d], [820 + 120 * r.random(), 1750])
    x = unit(formants(r.standard_normal(len(t)), [(f, 330), (f * 1.9, 700)])) * swell(t, .05, .035, 1.2)
    drops = []
    for _ in range(4):
        tb = T(.014)
        f0 = 900 + 900 * r.random()
        drops.append((d - .05 + .07 * r.random(), np.sin(2 * np.pi * (f0 * tb + f0 * 9 * tb ** 2)) * np.exp(-tb / .0035) * (.2 + .25 * r.random())))
    return finish(room(lp(mix(.28, [(0, x)] + drops), 3600), r, rt=.09, mix=.05), -35)


# ------------------------------------------------------------------ things
def ceramic(r, amp=1.0, base=1.0, dead=1.0):
    """thick glazed bowl: a few low, quickly dying partials (his bowl isn't steel)"""
    t = T(.3)
    x = sum(a * np.sin(2 * np.pi * f * base * t + 6 * r.random()) * np.exp(-t / (d * dead))
            for f, a, d in [(610, .8, .045), (980, .7, .04), (1630, .4, .028), (2480, .22, .018), (3390, .1, .012)])
    tc = T(.012)
    return (x + bp(r.standard_normal(len(t)), 300, 2600) * np.exp(-t / .006) * .7) * amp


def s_clunk(seed):
    """the bowl put down on the floor: a thud, a short clunk, and it rocks once"""
    r = np.random.default_rng(seed)
    t = T(.12)
    floor = np.sin(2 * np.pi * np.cumsum(interp(t, [0, .12], [150, 95])) / SR) * np.exp(-t / .03)
    b = .97 + .06 * r.random()
    x = mix(.5, [(0, ceramic(r, 1, b)), (0, floor * .9), (.105 + .02 * r.random(), ceramic(r, .3, b * 1.03, .7)), (.185 + .02 * r.random(), ceramic(r, .13, b * 1.05, .6))])
    return finish(room(x, r, rt=.14, mix=.07), -27)


def s_pour(seed):
    """kibble poured into the bowl: many small knocks on ceramic, duller as it fills up"""
    r = np.random.default_rng(seed)
    parts = []
    for i in range(95):
        u = min(1, max(0, r.beta(1.7, 1.9)))
        t = T(.03)
        full = u
        k = bp(r.standard_normal(len(t)), 500, 2600 - 1100 * full) * np.exp(-t / (.0022 + .001 * r.random()))
        ring = np.sin(2 * np.pi * (950 + 900 * r.random()) * t) * np.exp(-t / .008) * .5 * (1 - full) ** 1.5
        parts.append((.02 + .95 * u, (unit(k) + ring) * (.25 + .75 * r.random())))
    return finish(room(mix(1.15, parts), r, rt=.14, mix=.06), -29, tail=.04)


def s_scrape(seed):
    """the bowl starting to slide over the floor: stick, slip, then a short even drag"""
    r = np.random.default_rng(seed)
    d = .62
    t = T(d)
    rub = formants(r.standard_normal(len(t)), [(520, 200), (1180, 320), (2300, 700)])
    slip = np.zeros(len(t))
    at = 0.0
    while at < d:
        i = int(at * SR)
        m = min(len(t) - i, int(.02 * SR))
        slip[i:i + m] += np.exp(-np.arange(m) / (.007 * SR)) * (.6 + .5 * r.random())
        at += interp(at, [0, .15, d], [.03, .014, .011]) * (.8 + .4 * r.random())
    x = unit(rub * (.25 + slip)) * swell(t, .03, .38, 1.1)
    return finish(room(lp(mix(.75, [(0, x), (0, ceramic(r, .22, 1, .7))]), 3300), r, rt=.12, mix=.06), -33, tail=.05)


def s_tooth(seed):
    """the bone leaving his teeth: two dry clacks"""
    r = np.random.default_rng(seed)
    def clack(a, b):
        t = T(.05)
        x = sum(g * np.sin(2 * np.pi * f * b * t + 6 * r.random()) * np.exp(-t / q) for f, g, q in [(1150, 1, .009), (1870, .7, .007), (2950, .35, .004)])
        return (x + bp(r.standard_normal(len(t)), 700, 3500) * np.exp(-t / .0025) * .8) * a
    x = mix(.2, [(0, clack(.65, 1.0)), (.048 + .012 * r.random(), clack(1, 1.09))])
    return finish(room(x, r, rt=.12, mix=.08), -28)


def s_paper(seed):
    """wrapping paper torn open: crinkle, one long rip, bits falling"""
    r = np.random.default_rng(seed)
    d = .42
    t = T(d)
    dens = interp(t, [0, .05, .3, d], [30, 420, 900, 250]) / SR
    imp = (r.random(len(t)) < dens) * r.standard_normal(len(t)) * (r.random(len(t)) ** 2 * 3 + .4)
    rip = formants(imp + .02 * r.standard_normal(len(t)), [(interp(t, [0, d], [1500, 2900]), 1100), (4600, 2200)])
    rip = unit(rip) * swell(t, .06, .09, .8)
    cr = [(.0 + .16 * r.random(), .5), (.05, .6), (.6 + .1 * r.random(), .35), (.72 + .1 * r.random(), .25)]
    parts = [(s, unit(crackle(r, 12, 1200, 5200, .09, .0012, .13)) * a) for s, a in cr]
    return finish(room(lp(mix(1.0, [(.14, rip)] + parts), 6500), r, rt=.14, mix=.06), -26, tail=.04)


def s_pat(seed):
    """his paw put in your hand: only the soft pad, no claws"""
    r = np.random.default_rng(seed)
    t = T(.12)
    x = bp(r.standard_normal(len(t)), 260, 950) * np.exp(-t / .016) + np.sin(2 * np.pi * 240 * t) * np.exp(-t / .02) * .12
    return finish(room(unit(x) + mix(.12, [(.004, unit(bp(r.standard_normal(1800), 700, 2000) * np.exp(-np.arange(1800) / 330)) * .3)]), r, rt=.1, mix=.06), -32)


def s_soft_squeak(seed, up):
    """the same rubber ball, squeezed gently: half as loud and without the piercing top"""
    return finish(lp(s_squeak(seed, up), 3300, 1), -27)


# ------------------------------------------------------------------ "Bone collected!", "Clothing collected!"
def fade_out(t, share=.45):
    """a note's end sinks to nothing, so it never stops with a click"""
    u = np.clip((t[-1] - t) / (t[-1] * share), 0, 1)
    return u * u * (3 - 2 * u)


def collected(seed, clothes):
    """the flight and the landing: air that gathers while it flies up; a soft pop and a few glints, for clothes with
    the cloth shaken out once"""
    r = np.random.default_rng(seed)
    d = 2.02                                                   # BoneFlight, 2 s, and a breath under the pop
    t = T(d)
    f = interp(t, [0, 1.2, d], [380, 620, 1500])
    fly = unit(formants(r.standard_normal(len(t)), [(f, 260), (f * 2.2, 700)])) * (t / d) ** 2.2 * np.clip((d - t) / .05, 0, 1)
    tp = T(.16)
    pop = np.sin(2 * np.pi * np.cumsum(interp(tp, [0, .035, .16], [330, 640, 520])) / SR) * np.exp(-tp / .032) * fade_out(tp) * np.clip(tp / .003, 0, 1)
    parts = [(0, pop * .9)]
    for i in range(13 if clothes else 9):
        tg = T(.4)
        note = [1568., 2093., 2349.3, 2637., 3136.][int(r.integers(0, 5))]
        parts.append((.05 + (.055 if clothes else .07) * i + .03 * r.random(),
                      np.sin(2 * np.pi * note * tg) * np.exp(-tg / .07) * fade_out(tg) * np.clip(tg / .002, 0, 1) * .16 * (.55 + .45 * r.random()) * .93 ** i))
    if clothes:
        tc = T(.24)
        fc = interp(tc, [0, .108, .24], [500, 1500, 750])
        cloth = unit(lp(formants(r.standard_normal(len(tc)), [(fc, 500), (fc * 2.1, 1200)]), 4200)) * np.sin(np.pi * (tc / .24) ** .8) ** 2
        parts.append((0, cloth * .6))
    return fly, mix(1.2, parts), r


def s_collect_fly(seed):
    fly, _, r = collected(seed, False)
    return finish(room(fly, r, rt=.25, mix=.09), FLY, fade=.1, tail=.05)


def s_collect_land(seed, clothes):
    _, land, r = collected(seed, clothes)
    return finish(room(land, r, rt=.25, mix=.09), LAND_CLOTHES if clothes else LAND_BONE, tail=.1)


FLY, LAND_BONE, LAND_CLOTHES = -32.0, -25.7, -25.5


SET = {
    'yawn': [(s_yawn, (301,)), (s_yawn, (302,))],
    'grumble': [(s_grumble, (311,)), (s_grumble, (312,)), (s_grumble, (313,))],
    'sad_whine': [(s_whine, (321,)), (s_whine, (322,))],
    'sniff': [(s_sniff, (331, ((0, 1), (.13, .75)))), (s_sniff, (332, ((0, .8), (.12, 1), (.33, .6))))],
    'chew': [(s_chew, (341 + i,)) for i in range(4)],
    'biscuit': [(s_biscuit, (351,)), (s_biscuit, (352,))],
    'gulp': [(s_gulp, (361,)), (s_gulp, (362,))],
    'lick': [(s_lick, (371 + i,)) for i in range(3)],
    'clunk': [(s_clunk, (381,)), (s_clunk, (382,))],
    'pour': [(s_pour, (391,))],
    'scrape': [(s_scrape, (401,)), (s_scrape, (402,))],
    'tooth': [(s_tooth, (411,)), (s_tooth, (412,))],
    'paper': [(s_paper, (421,)), (s_paper, (422,))],
    'pat': [(s_pat, (431,)), (s_pat, (432,))],
    'squeak': [(s_soft_squeak, (201, True)), (s_soft_squeak, (202, False))],
    'collect_fly': [(s_collect_fly, (521,)), (s_collect_fly, (523,))],
    'collect_bone': [(s_collect_land, (521, False)), (s_collect_land, (523, False))],
    'collect_clothes': [(s_collect_land, (522, True)), (s_collect_land, (524, True))],
}


def build(out):
    os.makedirs(out, exist_ok=True)
    for name, vs in SET.items():
        for i, (fn, a) in enumerate(vs, 1):
            x = fn(*a)
            wavfile.write(f'{out}/{name}_{i}.wav', SR, (np.clip(x, -1, 1) * 32767).astype(np.int16))
            P = np.abs(np.fft.rfft(x)) ** 2
            f = np.fft.rfftfreq(len(x), 1 / SR)
            print(f'{name}_{i:<3d} {len(x) / SR:5.2f}s  loud {loudest(x):6.1f}  peak {20 * np.log10(np.max(np.abs(x))):6.1f}  centre {(P * f).sum() / P.sum():5.0f} Hz  '
                  f'<200 {P[f < 200].sum() / P.sum() * 100:3.0f}%  200-2k {P[(f >= 200) & (f < 2000)].sum() / P.sum() * 100:3.0f}%  >2k {P[f >= 2000].sum() / P.sum() * 100:3.0f}%')


if __name__ == '__main__':
    build(sys.argv[1] if len(sys.argv) > 1 else 'new')
