"""Ronda sound effects v2: realistic dog sounds, synthesized from scratch (no samples, no lo-fi).

Voice model: glottal pulses (Rosenberg) with jitter, shimmer and period doubling for roughness, breath noise
pulsed with each glottal cycle, a cascade of moving formant resonators for the mouth and throat (the jaw opens
and closes during a bark), lip radiation, and a short room reverb so it sounds recorded rather than generated.
Effects (claw taps, thumps, crunch, bowl, squeaky ball) are modelled as impacts and resonances.
44.1 kHz, 16-bit mono WAV.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys, os, json
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100


# ------------------------------------------------------------------ building blocks
def T(dur):
    return np.arange(int(round(dur * SR))) / SR


def interp(u, xs, ys):
    return np.interp(u, xs, ys)


def bp(x, lo, hi, order=2):
    b, a = signal.butter(order, [max(20, lo) / (SR / 2), min(hi, SR / 2 - 100) / (SR / 2)], btype='band')
    return signal.lfilter(b, a, x)


def lp(x, fc, order=2):
    b, a = signal.butter(order, min(fc, SR / 2 - 100) / (SR / 2), btype='low')
    return signal.lfilter(b, a, x)


def hp(x, fc, order=2):
    b, a = signal.butter(order, fc / (SR / 2), btype='high')
    return signal.lfilter(b, a, x)


def rms(x):
    return float(np.sqrt(np.mean(x ** 2)) + 1e-12)


def glottal_flow(f0, rng, oq=0.6, jitter=0.02, shimmer=0.08, sub=0.0):
    """Rosenberg glottal pulses following the per-sample pitch f0; jitter/shimmer per period, sub = period doubling"""
    n = len(f0)
    out = np.zeros(n)
    t, k = 0.0, 0
    while int(t) < n:
        i = int(t)
        P = SR / max(f0[i], 25.0) * (1 + jitter * rng.standard_normal())
        P = max(P, 6.0)
        amp = max(0.15, 1 + shimmer * rng.standard_normal())
        if sub and k % 2:
            amp *= (1 - sub)
        Tp, Tn = 0.68 * oq * P, 0.32 * oq * P
        m = np.arange(int(np.ceil(Tp + Tn)) + 1, dtype=float)
        g = np.where(m <= Tp, 0.5 * (1 - np.cos(np.pi * m / Tp)), np.cos(np.pi * (m - Tp) / (2 * Tn)))
        g[m > Tp + Tn] = 0
        e = min(n, i + len(m))
        out[i:e] += amp * g[:e - i]
        t += P
        k += 1
    return out


def formants(x, tracks, block=64):
    """cascade of 2-pole resonators with moving centre frequencies; tracks = [(F, BW), ...], scalars or per-sample arrays"""
    y = x.astype(float)
    n = len(y)
    for F, BW in tracks:
        F = np.broadcast_to(np.asarray(F, float), (n,))
        BW = np.broadcast_to(np.asarray(BW, float), (n,))
        out = np.empty(n)
        zi = np.zeros(2)
        for s in range(0, n, block):
            e = min(n, s + block)
            r = np.exp(-np.pi * BW[s] / SR)
            th = 2 * np.pi * F[s] / SR
            a1, a2 = -2 * r * np.cos(th), r * r
            out[s:e], zi = signal.lfilter([1 + a1 + a2], [1, a1, a2], y[s:e], zi=zi)
        y = out
    return y


def envelope(t, attack, decay_from, tau, release=0.015):
    e = np.clip(t / max(attack, 1e-4), 0, 1)
    e = np.where(t > decay_from, np.exp(-(t - decay_from) / tau), e)
    return e * np.clip((t[-1] - t) / release, 0, 1)


def room(x, rng, rt=0.2, mix=0.13):
    """short small-room reverb: decaying noise tail plus a few early reflections, mixed by RMS"""
    n = int(rt * SR)
    k = np.arange(n)
    ir = rng.standard_normal(n) * np.exp(-6.9 * k / n)
    ir = lp(ir, 5000)
    ir[:int(0.004 * SR)] = 0
    for d, g in [(0.006, 3.0), (0.011, 2.2), (0.017, 1.6), (0.026, 1.0)]:
        ir[int(d * SR)] += g
    wet = np.zeros(len(x) + n)
    conv = signal.fftconvolve(x, ir)
    wet[:len(conv)] = conv[:len(x) + n]
    dry = np.concatenate([x, np.zeros(n)])
    return dry + wet * (mix * rms(x) / rms(wet))


def mix(total, parts):
    out = np.zeros(int(round(total * SR)))
    for start, clip in parts:
        i = int(round(start * SR))
        m = min(len(clip), len(out) - i)
        if m > 0:
            out[i:i + m] += clip[:m]
    return out


def trim_tail(x, thresh_db=-62):
    a = np.abs(x)
    lim = 10 ** (thresh_db / 20) * np.max(a)
    idx = np.nonzero(a > lim)[0]
    return x[:idx[-1] + int(0.01 * SR)] if len(idx) else x


def finish(x, rms_db, peak_db=-3.0, fade=0.004, loop=False):
    x = x - np.mean(x)
    x = hp(x, 45)                                            # no rumble below the speakers' range
    if not loop:
        x = trim_tail(x)
    x *= 10 ** (rms_db / 20) / rms(x)
    lim = 10 ** (peak_db / 20)
    if np.max(np.abs(x)) > 0.7 * lim:                        # soft limiter: peaks stay under the ceiling
        x = lim * np.tanh(x / lim)
    nf = int(fade * SR)
    x[:nf] *= np.linspace(0, 1, nf)
    x[-nf:] *= np.linspace(1, 0, nf)
    return x


# ------------------------------------------------------------------ voice
def voice(dur, f0_pts, rng, jaw_pts, F=(380, 420, 1050, 550, 2500, 300, 3700), bw=(160, 200, 300, 420),
          oq=0.62, jitter=0.03, shimmer=0.12, sub=0.0, noise=0.3, harsh_pts=None, attack=0.004, decay_from=0.3,
          tau=0.08, lowpass_hz=7500, vib=(0, 0)):
    """one vocalisation. f0_pts / jaw_pts / harsh_pts: [(u 0..1, value)] contours over the duration.
    F = (F1 base, F1 range, F2 base, F2 range, F3 base, F3 range, F4); jaw 0..1 opens the mouth (raises F1, F2)."""
    t = T(dur)
    u = t / dur
    f0 = interp(u, *zip(*f0_pts))
    if vib[0]:
        f0 = f0 * (1 + vib[1] * np.sin(2 * np.pi * vib[0] * t))
    flow = glottal_flow(f0, rng, oq=oq, jitter=jitter, shimmer=shimmer, sub=sub)
    exc = np.diff(flow, prepend=0.0)
    exc /= np.max(np.abs(exc)) + 1e-9
    harsh = interp(u, *zip(*(harsh_pts or [(0, 1.0), (0.15, 0.6), (1, 0.4)])))
    breath = hp(rng.standard_normal(len(t)), 500) * (0.25 + flow / (np.max(flow) + 1e-9))
    grit = rng.standard_normal(len(t))
    src = exc + noise * harsh * (0.55 * breath + 0.45 * grit) * 0.35
    jaw = interp(u, *zip(*jaw_pts))
    F1, F2 = F[0] + F[1] * jaw, F[2] + F[3] * jaw
    F3 = F[4] + F[5] * jaw
    # the excitation is already the derivative of the glottal flow (that includes lip radiation): net -6 dB/oct
    y = formants(src, [(F1, bw[0]), (F2, bw[1]), (F3, bw[2]), (F[6], bw[3])])
    y = lp(y, lowpass_hz)
    return y * envelope(t, attack, decay_from * dur, tau)


def bark(rng, peak=480, dur=0.21, rough=0.3, noise=0.55, open_=1.0):
    """'ruff': fast rise, peak, falling pitch; the jaw snaps open then closes"""
    return voice(dur, [(0, 0.6 * peak), (0.13, peak), (0.45, 0.84 * peak), (1, 0.55 * peak)], rng,
                 [(0, 0.25), (0.14, 1.0 * open_), (0.55, 0.75 * open_), (1, 0.3)],
                 F=(400, 380, 1100, 520, 2550, 250, 3700), bw=(170, 210, 320, 450),
                 oq=0.6, jitter=0.05, shimmer=0.2, sub=rough, noise=noise,
                 harsh_pts=[(0, 1.0), (0.12, 0.7), (1, 0.45)], attack=0.004, decay_from=0.32, tau=0.06)


def yip(rng, peak=1150, dur=0.12):
    return voice(dur, [(0, 0.7 * peak), (0.22, peak), (1, 0.78 * peak)], rng, [(0, 0.5), (0.2, 1.0), (1, 0.6)],
                 F=(800, 300, 1900, 400, 3200, 200, 4300), bw=(220, 260, 380, 500), oq=0.55, jitter=0.012,
                 shimmer=0.06, noise=0.12, attack=0.003, decay_from=0.25, tau=0.045)


def whine(rng, base=1050, dur=0.8, rise=1.28, nasal=4000):
    return voice(dur, [(0, base), (0.4, base * rise), (1, base * 0.9)], rng, [(0, 0.4), (1, 0.4)],
                 F=(1150, 150, 2500, 200, 3500, 0, 4500), bw=(320, 420, 520, 600), oq=0.72, jitter=0.008,
                 shimmer=0.05, noise=0.07, attack=0.08, decay_from=0.75, tau=0.09, lowpass_hz=nasal, vib=(5.5, 0.025))


# ------------------------------------------------------------------ the sound set
def s_bark(seed, peak=480):
    rng = np.random.default_rng(seed)
    x = mix(0.62, [(0.0, bark(rng, peak)), (0.27 + 0.02 * rng.random(), bark(rng, peak * 0.95, 0.19))])
    return finish(room(x, rng), -16)


def s_happy_bark(seed, peak=620):
    rng = np.random.default_rng(seed)
    x = mix(0.42, [(0.0, bark(rng, peak, 0.14, rough=0.1, noise=0.32)), (0.17, bark(rng, peak * 1.05, 0.13, rough=0.08, noise=0.3))])
    return finish(room(x, rng), -17)


def s_yip(seed, peak=1150):
    rng = np.random.default_rng(seed)
    return finish(room(yip(rng, peak), rng, mix=0.1), -19)


def s_boof(seed, peak=300):
    """soft closed-mouth 'boof': low, puffed cheeks, mostly breath"""
    rng = np.random.default_rng(seed)
    x = voice(0.14, [(0, 0.75 * peak), (0.2, peak), (1, 0.68 * peak)], rng, [(0, 0.1), (0.25, 0.3), (1, 0.05)],
              F=(330, 200, 850, 300, 2300, 0, 3400), bw=(200, 260, 400, 500), oq=0.68, jitter=0.03, shimmer=0.12,
              sub=0.12, noise=0.6, attack=0.01, decay_from=0.3, tau=0.05, lowpass_hz=1900)
    return finish(room(x, rng, mix=0.12), -21)


def s_whine(seed):
    rng = np.random.default_rng(seed)
    return finish(room(whine(rng), rng, mix=0.12), -23)


def s_hm(seed):
    """questioning 'mm?' through the nose for the head tilt"""
    rng = np.random.default_rng(seed)
    x = voice(0.3, [(0, 600), (0.7, 880), (1, 920)], rng, [(0, 0.1), (1, 0.1)],
              F=(380, 0, 1200, 0, 2500, 0, 3500), bw=(260, 340, 450, 550), oq=0.7, jitter=0.01, shimmer=0.05,
              noise=0.08, attack=0.04, decay_from=0.7, tau=0.05, lowpass_hz=1700, vib=(6, 0.015))
    return finish(room(x, rng, mix=0.1), -25)


def s_yawn(seed):
    """breath in, a squeaky rising 'eee-ahh-oww', a small jaw click at the end"""
    rng = np.random.default_rng(seed)
    dur = 0.66
    v = voice(dur, [(0, 650), (0.33, 1420), (0.6, 1080), (1, 470)], rng, [(0, 0.1), (0.35, 1.0), (0.75, 0.6), (1, 0.15)],
              F=(420, 520, 2300, -1300, 2900, -300, 3800), bw=(200, 240, 360, 480), oq=0.7, jitter=0.012, shimmer=0.07,
              noise=0.35, attack=0.12, decay_from=0.7, tau=0.09, lowpass_hz=6000, vib=(4.5, 0.012))
    tb = T(0.16)
    inhale = bp(rng.standard_normal(len(tb)), 700, 2600) * np.sin(np.pi * tb / tb[-1]) ** 2 * 0.25
    tc = T(0.03)
    click = bp(rng.standard_normal(len(tc)), 900, 3500) * np.exp(-tc / 0.003) * 0.6
    x = mix(0.95, [(0.0, inhale * np.max(np.abs(v))), (0.09, v), (0.09 + dur + 0.02, click * np.max(np.abs(v)))])
    return finish(room(x, rng, mix=0.12), -22)


def s_sigh(seed):
    """'hmmfff': a short nasal hum, then a long breath out"""
    rng = np.random.default_rng(seed)
    hum = voice(0.24, [(0, 175), (1, 150)], rng, [(0, 0.05), (1, 0.05)], F=(300, 0, 900, 0, 2300, 0, 3300),
                bw=(220, 300, 420, 520), oq=0.7, jitter=0.02, shimmer=0.08, noise=0.25, attack=0.03, decay_from=0.5,
                tau=0.06, lowpass_hz=900)
    t = T(0.85)
    breath = formants(rng.standard_normal(len(t)), [(620, 300), (1350, 400), (2500, 600)])
    breath = lp(breath, 3000) * interp(t, [0, 0.12, 0.3, 0.85], [0, 1, 0.7, 0]) ** 1.3
    x = mix(1.0, [(0.0, hum / np.max(np.abs(hum)) * 0.5), (0.1, breath / np.max(np.abs(breath)))])
    return finish(room(x, rng, mix=0.1), -26)


def sniff_burst(rng, dur=0.05, amp=1.0):
    t = T(dur)
    x = bp(rng.standard_normal(len(t)), 1800, 7500)
    x = formants(x, [(2800 + 300 * rng.random(), 900)])
    e = np.clip(t / 0.014, 0, 1) * np.clip((dur - t) / 0.008, 0, 1)
    return x * e * amp


def s_sniff(seed, pattern=((0, 1), (0.07, 0.8), (0.25, 0.95), (0.32, 0.7))):
    rng = np.random.default_rng(seed)
    x = mix(0.45, [(st, sniff_burst(rng, 0.045 + 0.01 * rng.random(), a)) for st, a in pattern])
    return finish(room(x, rng, mix=0.08), -26)


def s_pant(seed, cycles=9, period=0.17):
    """happy panting, seamless loop: 'hah' out (voiced a little), 'hh' in"""
    rng = np.random.default_rng(seed)
    parts = []
    for c in range(cycles):
        st = c * period
        a = 1 + 0.12 * rng.standard_normal()
        te = T(0.085)
        ex = formants(rng.standard_normal(len(te)), [(760, 260), (1380, 320), (2650, 500)])
        hah = voice(0.085, [(0, 240), (1, 220)], rng, [(0, 0.6), (1, 0.6)], F=(500, 300, 1200, 200, 2600, 0, 3600),
                    oq=0.75, noise=0.6, attack=0.01, decay_from=0.5, tau=0.03)
        ex = ex / np.max(np.abs(ex)) + 0.25 * hah / (np.max(np.abs(hah)) + 1e-9)
        ex *= np.sin(np.pi * te / te[-1]) ** 1.5 * a
        ti = T(0.06)
        inh = bp(rng.standard_normal(len(ti)), 1400, 5000) * np.sin(np.pi * ti / ti[-1]) ** 2 * 0.45 * a
        parts += [(st, ex), (st + 0.095, inh)]
    x = mix(cycles * period, parts)
    return finish(x, -26, loop=True)                         # no reverb tail, so it loops cleanly


def s_growl(seed):
    """playful growl: low, pulsing, rough, a little rise at the end"""
    rng = np.random.default_rng(seed)
    dur = 0.9
    x = voice(dur, [(0, 95), (0.7, 105), (1, 125)], rng, [(0, 0.35), (0.5, 0.45), (1, 0.5)],
              F=(430, 200, 1050, 250, 2350, 150, 3500), bw=(220, 280, 380, 500), oq=0.6, jitter=0.06, shimmer=0.25,
              sub=0.45, noise=0.55, attack=0.15, decay_from=0.78, tau=0.08, lowpass_hz=5000)
    t = T(dur)
    x *= 0.75 + 0.25 * np.sin(2 * np.pi * 27 * t)              # pulsing
    return finish(room(x, rng, mix=0.12), -22)


def s_snore(seed, dur=3.2):
    """sleep loop: soft fluttering breath in, gentle breath out, silent at both ends"""
    rng = np.random.default_rng(seed)
    t = T(dur)
    x = np.zeros(len(t))
    ti = T(1.15)
    inn = bp(rng.standard_normal(len(ti)), 220, 1400) * (0.55 + 0.45 * np.sin(2 * np.pi * 31 * ti))
    inn += 0.4 * np.sin(2 * np.pi * 62 * ti) * (0.5 + 0.5 * np.sin(2 * np.pi * 31 * ti)) * 0.2
    inn *= np.sin(np.pi * ti / ti[-1]) ** 1.6
    te = T(0.95)
    out = bp(rng.standard_normal(len(te)), 400, 2000) * np.sin(np.pi * te / te[-1]) ** 2 * 0.35
    x = mix(dur, [(0.1, inn / np.max(np.abs(inn))), (1.55, out / np.max(np.abs(inn)))])
    return finish(x, -33, fade=0.05, loop=True)


# ------------------------------------------------------------------ effects
def claw(rng, amp=1.0):
    t = T(0.02)
    f = 2400 + 1900 * rng.random()
    click = rng.standard_normal(len(t)) * np.exp(-t / 0.0006)
    ring = np.sin(2 * np.pi * f * t + rng.random() * 6) * np.exp(-t / 0.005) * 0.5
    return hp(click + ring, 1500) * amp


def pad(rng, amp=1.0):
    t = T(0.04)
    return lp(rng.standard_normal(len(t)), 500) * np.exp(-t / 0.009) * amp * 2.5


def paw(rng, amp=1.0):
    """one paw on a desk: soft pad, then a claw click or two"""
    parts = [(0.0, pad(rng, amp)), (0.002 + 0.004 * rng.random(), claw(rng, 0.5 * amp))]
    if rng.random() < 0.6:
        parts.append((0.008 + 0.006 * rng.random(), claw(rng, 0.35 * amp)))
    return mix(0.05, parts)


def s_step(seed):
    """a diagonal pair of paws landing (trot): two paws 10-20 ms apart"""
    rng = np.random.default_rng(seed)
    x = mix(0.08, [(0.0, paw(rng, 1.0)), (0.01 + 0.01 * rng.random(), paw(rng, 0.75))])
    return finish(room(x, rng, rt=0.12, mix=0.06), -32)


def thud(rng, amp=1.0):
    t = T(0.25)
    f = interp(t, [0, 0.05, 0.25], [125, 68, 52])
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.06)
    knock = lp(rng.standard_normal(len(t)), 1300) * np.exp(-t / 0.014) * 0.7
    floor = np.sin(2 * np.pi * 185 * t) * np.exp(-t / 0.035) * 0.3
    return (body + knock + floor) * amp


def huff(rng, amp=1.0, dur=0.15):
    t = T(dur)
    return bp(rng.standard_normal(len(t)), 380, 1500) * np.sin(np.pi * t / t[-1]) ** 1.5 * amp


def s_land(seed):
    """timed to the land clip at 8 fps: hind paws (frame 1), front paws + body (frame 2), squash huff (frame 3)"""
    rng = np.random.default_rng(seed)
    x = mix(0.5, [(0.0, paw(rng, 0.6)), (0.012, paw(rng, 0.5)),
                  (0.125, thud(rng, 1.0)), (0.127, paw(rng, 0.8)), (0.137, paw(rng, 0.6)),
                  (0.25, huff(rng, 0.22))])
    return finish(room(x, rng, rt=0.16, mix=0.08), -21)


def s_whoosh(seed):
    rng = np.random.default_rng(seed)
    dur = 0.42
    t = T(dur)
    n = rng.standard_normal(len(t))
    out = np.zeros(len(t))
    blk = 256
    centres = interp(t, [0, 0.15, 0.42], [450, 1500, 650])
    zi = None
    for s in range(0, len(t), blk):
        e = min(len(t), s + blk)
        c = centres[s]
        b, a = signal.butter(2, [c * 0.6 / (SR / 2), c * 1.6 / (SR / 2)], btype='band')
        if zi is None:
            zi = signal.lfilter_zi(b, a) * 0
        out[s:e], zi = signal.lfilter(b, a, n[s:e], zi=zi)
    out *= np.sin(np.pi * t / dur) ** 2
    fur = hp(rng.standard_normal(len(t)), 3500) * (rng.random(len(t)) < 0.02) * 0.6 * np.sin(np.pi * t / dur)
    return finish(out + fur, -29)


def flap(rng, amp=1.0):
    t = T(0.035)
    x = lp(rng.standard_normal(len(t)), 1500) * np.exp(-t / 0.008)
    x += np.sin(2 * np.pi * (120 + 40 * rng.random()) * t) * np.exp(-t / 0.01) * 0.8
    return x * amp


def s_ear_flap(seed, flaps=5):
    """head shake: ears flapping about 14 times a second"""
    rng = np.random.default_rng(seed)
    x = mix(0.07 * flaps + 0.06, [(i * 0.07 + 0.006 * rng.standard_normal(), flap(rng, 0.85 ** i)) for i in range(flaps)])
    return finish(room(x, rng, rt=0.12, mix=0.06), -27)


def s_ear_flick(seed):
    rng = np.random.default_rng(seed)
    x = mix(0.12, [(0.0, flap(rng, 1.0)), (0.06, flap(rng, 0.55))])
    return finish(x, -31)


def s_bowl(seed):
    """small steel bowl set down: inharmonic ring with a slow beat, a click and a little kibble rattle"""
    rng = np.random.default_rng(seed)
    dur = 1.1
    t = T(dur)
    parts = [(1180, 1.0, 0.85), (1186.5, 0.7, 0.85), (2960, 0.55, 0.45), (4330, 0.35, 0.28), (5880, 0.22, 0.16)]
    ring = sum(a * np.sin(2 * np.pi * f * t + rng.random() * 6) * np.exp(-t / d) for f, a, d in parts)
    tc = T(0.004)
    click = hp(rng.standard_normal(len(tc)), 2000)
    rattle = mix(0.2, [(0.01 + 0.15 * rng.random(), claw(rng, 0.25)) for _ in range(6)])
    x = mix(dur, [(0, ring * 0.5), (0, click), (0, rattle)])
    return finish(room(x, rng, rt=0.25, mix=0.1), -23)


def s_crunch(seed):
    """one chew of kibble: a jaw thud and a burst of tiny cracks"""
    rng = np.random.default_rng(seed)
    parts = [(0.0, lp(rng.standard_normal(int(0.03 * SR)), 300) * np.exp(-T(0.03) / 0.008) * 0.8)]
    for _ in range(rng.integers(5, 10)):
        tl = T(0.004)
        crack = bp(rng.standard_normal(len(tl)), 900, 6500) * np.exp(-tl / (0.0005 + 0.001 * rng.random()))
        parts.append((0.005 + 0.13 * rng.random() ** 1.5, crack * (0.4 + rng.random())))
    return finish(room(mix(0.2, parts), rng, rt=0.1, mix=0.06), -25)


def s_squeak(seed, up=True):
    """rubber squeaky ball: a reedy tone sliding in pitch, with a little air"""
    rng = np.random.default_rng(seed)
    dur = 0.24
    pts = [(0, 1650), (0.35, 2900), (1, 2450)] if up else [(0, 2600), (0.4, 2100), (1, 1500)]
    t = T(dur)
    f0 = interp(t / dur, *zip(*pts))
    flow = glottal_flow(f0, rng, oq=0.45, jitter=0.008, shimmer=0.05)
    x = np.diff(flow, prepend=0.0)
    x = formants(x, [(3000, 700), (6100, 1200)])
    x = x / np.max(np.abs(x)) + hp(rng.standard_normal(len(t)), 2500) * 0.08
    x *= np.clip(t / 0.015, 0, 1) * np.clip((dur - t) / 0.03, 0, 1)
    return finish(room(x, rng, rt=0.15, mix=0.08), -21)


def s_bounce(seed):
    rng = np.random.default_rng(seed)
    t = T(0.18)
    x = np.sin(2 * np.pi * 95 * t) * np.exp(-t / 0.035)
    x += np.sin(2 * np.pi * 430 * t) * np.exp(-t / 0.05) * 0.5 + np.sin(2 * np.pi * 1180 * t) * np.exp(-t / 0.025) * 0.25
    x += hp(rng.standard_normal(len(t)), 2000) * np.exp(-t / 0.002) * 0.8
    return finish(room(x, rng, rt=0.15, mix=0.08), -22)


# name -> list of (generator, args) variants
SET = {
    'bark':       [(s_bark, (11, 480)), (s_bark, (12, 455)), (s_bark, (13, 505))],
    'happy_bark': [(s_happy_bark, (21, 620)), (s_happy_bark, (22, 590))],
    'yip':        [(s_yip, (31, 1150)), (s_yip, (32, 1080)), (s_yip, (33, 1220))],
    'boof':       [(s_boof, (41, 300)), (s_boof, (42, 280))],
    'whine':      [(s_whine, (51,)), (s_whine, (52,))],
    'hm':         [(s_hm, (61,)), (s_hm, (62,))],
    'yawn':       [(s_yawn, (71,)), (s_yawn, (72,))],
    'sigh':       [(s_sigh, (81,)), (s_sigh, (82,))],
    'sniff':      [(s_sniff, (91,)), (s_sniff, (92, ((0, 1), (0.08, 0.75), (0.16, 0.6), (0.25, 0.9))))],
    'pant':       [(s_pant, (101,))],
    'growl':      [(s_growl, (111,)), (s_growl, (112,))],
    'snore':      [(s_snore, (121,))],
    'step':       [(s_step, (131 + i,)) for i in range(4)],
    'land':       [(s_land, (141,)), (s_land, (142,))],
    'whoosh':     [(s_whoosh, (151,)), (s_whoosh, (152,))],
    'ear_flap':   [(s_ear_flap, (161,)), (s_ear_flap, (162, 4))],
    'ear_flick':  [(s_ear_flick, (171,)), (s_ear_flick, (172,))],
    'bowl':       [(s_bowl, (181,))],
    'crunch':     [(s_crunch, (191 + i,)) for i in range(3)],
    'squeak':     [(s_squeak, (201, True)), (s_squeak, (202, False))],
    'bounce':     [(s_bounce, (211,)), (s_bounce, (212,))],
}
LOOPS = {'pant', 'snore'}


def build(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    files = {}
    for name, variants in SET.items():
        files[name] = []
        for i, (fn, args) in enumerate(variants, 1):
            x = fn(*args)
            fname = f'{name}_{i}.wav'
            wavfile.write(f'{out_dir}/{fname}', SR, (np.clip(x, -1, 1) * 32767).astype(np.int16))
            files[name].append(fname)
            print(f'{fname:16s} {len(x) / SR:5.2f}s  peak {20 * np.log10(np.max(np.abs(x)) + 1e-12):6.1f}  rms {20 * np.log10(rms(x)):6.1f} dBFS')
    return files


if __name__ == '__main__':
    build(sys.argv[1] if len(sys.argv) > 1 else HERE + '/sfx_out')
