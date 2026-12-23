"""Bone collected: the bone you take from Ronda floats up to the middle of the screen, turning and shining,
and "Bone collected!" pops up under it.

Writes two strips of 168x140 frames, side by side, transparent (show at 2x, nearest neighbour):
  bone_fly.png    48  the flight: frame 0 is the shop's 11x7 bone, then it grows and turns once
  bone_shine.png  40  16 fps, once. 0-13 it arrives: flash, ring, stars, the text pops in letter by letter;
                      14-29 it hangs there for 1 s: rays turn, stars circle it, a gleam runs over the text;
                      30-39 it shrinks into sparkles, the text sinks and fades
The bone's centre is always at (84, 64) in the frame. 168 wide keeps the longest strip under 8192 px (a safe texture size).

  python bone_collect.py <shop bone.png> <output folder>
"""
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image

W, H = 168, 140
CX, CY = 84, 64
FLY, START, HOLD, END = 48, 14, 16, 10
LOOP = 32  # frames for one round of the rays, the circling stars and the wobble
FULL, TILT = 60.0, -20.0

INK = (0x3A, 0x21, 0x13)
RAMP = [(0x9C, 0x72, 0x45), (0xC6, 0xA0, 0x6C), (0xE2, 0xD0, 0xAB), (0xF6, 0xE9, 0xCD), (0xFF, 0xFA, 0xF0), (0xFF, 0xFF, 0xFF)]
STEPS = [0.27, 0.42, 0.60, 0.76, 0.965]
GOLD, AMBER, PALE = (0xFF, 0xC9, 0x3C), (0xE8, 0x97, 0x1C), (0xFF, 0xE9, 0x9A)
CREAM, SAND = (0xFF, 0xFA, 0xF0), (0xF2, 0xD3, 0x92)

yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)


def smooth(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


class Frame:
    """premultiplied RGBA"""

    def __init__(self):
        self.p = np.zeros((H, W, 4), np.float32)

    def over(self, alpha, colour):
        a = np.asarray(alpha, np.float32)[..., None]
        c = np.asarray(colour, np.float32) / 255
        c = np.broadcast_to(c, (H, W, 3))
        self.p = np.concatenate([c, np.ones((H, W, 1), np.float32)], 2) * a + self.p * (1 - a)

    def dot(self, x, y, colour, a=1.0):
        x, y = int(x), int(y)
        if 0 <= x < W and 0 <= y < H and a > 0:
            self.p[y, x] = np.array([*(v / 255 * a for v in colour), a], np.float32) + self.p[y, x] * (1 - a)

    def image(self):
        a = self.p[..., 3:]
        rgb = np.where(a > 0, self.p[..., :3] / np.maximum(a, 1e-6), 0)
        return Image.fromarray((np.concatenate([rgb, a], 2) * 255 + 0.5).astype(np.uint8), "RGBA")


# ---- the bone: four knobs and a shaft in 3-D, lit, then cut to a six-colour ramp with a 1 px ink outline ----

def bone_sdf(x, y, z):
    ax, ay = np.abs(x), np.abs(y)
    knob = np.sqrt((ax - 0.345) ** 2 + (ay - 0.128) ** 2 + z ** 2) - 0.155
    sx = np.maximum(ax - 0.33, 0)
    shaft = np.sqrt(sx ** 2 + y ** 2 + z ** 2) - (0.088 + 0.03 * np.minimum(ax / 0.33, 1) ** 2)
    k = 0.05
    h = np.clip(0.5 + 0.5 * (shaft - knob) / k, 0, 1)
    return shaft * (1 - h) + knob * h - k * h * (1 - h)


def draw_bone(f, size, roll, yaw, pitch, cx=CX, cy=CY, squash=1.0, white=0.0):
    r, w, t = (math.radians(v) for v in (roll, yaw, pitch))
    half = int(size * 0.62) + 3
    x0, x1, y0, y1 = max(0, int(cx) - half), min(W, int(cx) + half + 1), max(0, int(cy) - half), min(H, int(cy) + half + 1)
    px = (xx[y0:y1, x0:x1] - cx) / size / squash
    py = -(yy[y0:y1, x0:x1] - cy) / size * squash
    a, b = px * math.cos(r) + py * math.sin(r), -px * math.sin(r) + py * math.cos(r)

    def at(z):
        y2, z2 = b * math.cos(t) + z * math.sin(t), -b * math.sin(t) + z * math.cos(t)
        x3, z3 = a * math.cos(w) - z2 * math.sin(w), a * math.sin(w) + z2 * math.cos(w)
        return bone_sdf(x3, y2, z3)

    z = np.full(px.shape, 0.7, np.float32)
    for _ in range(40):
        z -= at(z) * 0.9
    hit = np.abs(at(z)) < 0.01
    e = 0.004
    dz = at(z + e) - at(z - e)
    a0, b0 = a, b
    grads = []
    for ox, oy in ((e, 0), (0, e)):
        vals = []
        for s in (1, -1):
            a = a0 + s * (ox * math.cos(r) + oy * math.sin(r))
            b = b0 + s * (-ox * math.sin(r) + oy * math.cos(r))
            vals.append(at(z))
        grads.append(vals[0] - vals[1])
    a, b = a0, b0
    n = np.stack([grads[0], grads[1], dz], 2)
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
    light = np.array([-0.42, 0.68, 0.60])
    v = 0.5 + 0.5 * (n @ (light / np.linalg.norm(light)))
    band = np.digitize(v, STEPS)
    if size < 26:
        band = np.clip(band, 2, 4)
    rgb = np.array(RAMP, np.float32)[band] / 255
    rgb = rgb + (1 - rgb) * white

    pad = np.pad(hit, 1)
    near = pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]
    edge = near & ~hit
    out = f.p[y0:y1, x0:x1]
    out[hit] = np.concatenate([rgb[hit], np.ones((int(hit.sum()), 1), np.float32)], 1)
    ink = np.array(INK, np.float32) / 255
    out[edge] = [*(ink + (np.array(AMBER) / 255 - ink) * white), 1]


# ---- light ----

def bands(v, levels):
    out = np.zeros_like(v)
    for at_least, alpha in levels:
        out[v >= at_least] = alpha
    return out


BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], np.float32) / 16 - 0.47
DITHER = np.tile(BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W]


def halo(f, radius, power=1.0):
    """a soft round glow; its bands melt into each other with a dither, like the menu's sun"""
    if radius < 2:
        return
    d = 1 - np.hypot(xx - CX, yy - CY) / radius
    d = d + DITHER * min(0.13, 5 / radius)
    f.over(bands(d, [(0.0, 0.10), (0.18, 0.20), (0.36, 0.32), (0.54, 0.46)]) * power, GOLD)
    f.over(bands(d, [(0.50, 0.30), (0.68, 0.45)]) * power, PALE)


def rays(f, phase, reach, power=1.0):
    """two fans of eight, turning opposite ways; both come round to the same picture after one loop"""
    if reach < 4:
        return
    d = np.hypot(xx - CX, yy - CY)
    ang = np.arctan2(yy - CY, xx - CX)
    for turn, length, half, colour, top in ((-1, 0.74, 0.17, GOLD, 0.34), (1, 1.0, 0.105, PALE, 0.62)):
        a = (ang - turn * math.tau / 8 * phase / LOOP) % (math.tau / 8) - math.tau / 16
        r = d / (reach * length)
        inside = (np.abs(a) < half) & (r < 1) & (d > 8)
        fade = bands(1 - r, [(0.0, 0.12), (0.10, 0.26), (0.22, 0.46), (0.36, 0.70), (0.52, 1.0)])
        f.over(np.where(inside, fade * top * power, 0), colour)


STAR = {1: [(0, 0, 0)],
        2: [(0, 0, 0), (1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1)],
        3: [(0, 0, 0), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (2, 0, 1), (-2, 0, 1), (0, 2, 1), (0, -2, 1),
            (1, 1, 2), (-1, 1, 2), (1, -1, 2), (-1, -1, 2)],
        4: [(0, 0, 0), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (2, 0, 0), (-2, 0, 0), (0, 2, 0), (0, -2, 0),
            (1, 1, 1), (-1, 1, 1), (1, -1, 1), (-1, -1, 1), (3, 0, 1), (-3, 0, 1), (0, 3, 1), (0, -3, 1),
            (4, 0, 2), (-4, 0, 2), (0, 4, 2), (0, -4, 2), (2, 1, 2), (-2, 1, 2), (2, -1, 2), (-2, -1, 2),
            (1, 2, 2), (-1, 2, 2), (1, -2, 2), (-1, -2, 2)]}
STAR[5] = STAR[4] + [(x, y, 1) for x, y in ((4, 0), (-4, 0), (0, 4), (0, -4))] + [(x, y, 2) for x, y in (
    (5, 0), (-5, 0), (0, 5), (0, -5), (3, 1), (-3, 1), (3, -1), (-3, -1), (1, 3), (-1, 3), (1, -3), (-1, -3))]


def star(f, x, y, size, a=1.0):
    for dx, dy, c in STAR.get(size, []):
        f.dot(round(x) + dx, round(y) + dy, (CREAM, GOLD, AMBER)[c if size > 1 else 1], a)


TWINKLES = [(-52, -30, 0, 5), (47, -34, 9, 5), (-43, 24, 18, 4), (58, 14, 24, 5), (-70, -4, 13, 4), (15, -48, 28, 4), (-20, -46, 5, 4), (72, -14, 3, 3), (34, 30, 14, 4), (-62, 20, 27, 3)]


def twinkles(f, phase, power=1.0, pull=1.0):
    """each one opens and shuts once a loop, 12 frames long"""
    shape = [1, 2, 3, 4, 5, 5, 4, 5, 4, 3, 2, 1]
    for dx, dy, at, biggest in TWINKLES:
        i = (phase - at) % LOOP
        if i < len(shape):
            star(f, CX + dx * pull, CY + dy * pull, min(biggest, shape[i], round(5 * power)))


def orbit(f, phase, front, power=1.0):
    """three stars circling the bone on a tilted ring, one turn a loop, each with a tail; drawn behind it, then in front"""
    if power <= 0:
        return
    c, s = math.cos(math.radians(24)), math.sin(math.radians(24))
    for i in range(3):
        for back in range(6, -1, -1):
            a = math.tau * (i / 3 + (phase - back * 0.62) / LOOP)
            if (math.sin(a) > 0) != front:
                continue
            u, v = 49 * math.cos(a) * power, 17 * math.sin(a) * power
            star(f, CX + u * c - v * s, CY - u * s + v * c, (5 if front else 3) if back == 0 else 2 if back < 3 else 1)


def ring(f, radius, thick, alpha, colour):
    d = np.hypot(xx - CX, yy - CY)
    f.over(np.where(np.abs(d - radius) < thick / 2, alpha, 0), colour)


# ---- the text: hand-set letters, 14 px tall ----

GLYPHS = {
    "B": "#########../##########./###....####/###.....###/###.....###/###....####/#########../##########./###....####/###.....###/###.....###/###....####/##########./#########..",
    "o": "..######../.########./####..####/###....###/###....###/###....###/###....###/####..####/.########./..######..",
    "n": "###.####../#########./####..####/###....###/###....###/###....###/###....###/###....###/###....###/###....###",
    "e": "..######../.########./####..####/###....###/##########/##########/###......./####...##./.########./..######..",
    "c": "..######./.########/####..###/###....../###....../###....../###....../####..###/.########/..######.",
    "l": "/".join(["###"] * 14),
    "t": ".###.../.###.../.###.../#######/#######/.###.../.###.../.###.../.###.../.###.../.###.##/.######/..####.",
    "d": ".......###/.......###/.......###/.......###/..####.###/.#########/####..####/###....###/###....###/###....###/###....###/####..####/.#########/..####.###",
    "!": "###/###/###/###/###/###/###/###/.#./.../.../###/###/###",
}
TEXT = "Bone collected!"
TEXT_BASE = 122
letters = []
_x = 0
for _ch in TEXT:
    if _ch == " ":
        _x += 6
        continue
    _g = np.array([[c == "#" for c in row] for row in GLYPHS[_ch].split("/")])
    letters.append((_x, _g))
    _x += _g.shape[1] + 2
TEXT_LEFT = CX - (_x - 2) // 2


def text(f, offset, alpha=1.0, gleam=None):
    """offset(i) = how far letter i sits below its place, or None while it isn't there yet"""
    face = np.zeros((H, W), bool)
    row = np.zeros((H, W), np.int32)
    for i, (x, g) in enumerate(letters):
        dy = offset(i)
        if dy is None:
            continue
        gh, gw = g.shape
        top, left = TEXT_BASE - gh + int(round(dy)), TEXT_LEFT + x
        face[top:top + gh, left:left + gw] |= g
        row[top:top + gh, left:left + gw] = np.where(g, (np.arange(gh) + 14 - gh)[:, None], row[top:top + gh, left:left + gw])
    if not face.any():
        return
    p = np.pad(face, 2)
    around = np.zeros_like(p)
    for dy in (-1, 0, 1, 2):
        for dx in (-1, 0, 1):
            around |= np.roll(p, (dy, dx), (0, 1))
    around = around[2:-2, 2:-2]
    layer = Frame()
    layer.over(around.astype(np.float32), INK)
    layer.over((face & (row < 10)).astype(np.float32), CREAM)
    layer.over((face & (row >= 10)).astype(np.float32), SAND)
    if gleam is not None:
        d = xx - (yy - 108) * -0.6 - gleam
        layer.over((face & (d > -7) & (d < 7)).astype(np.float32), PALE)
        layer.over((face & (d > -4) & (d < 4)).astype(np.float32), GOLD)
    f.p = layer.p * alpha + f.p * (1 - layer.p[..., 3:] * alpha)


# ---- the strips ----

rng = random.Random(7)
dust = []
for t in range(2, FLY + 4):
    p = t / FLY
    speed = math.sin(math.pi * min(1, max(0.06, p))) ** 0.8
    for _ in range(2 if t % 2 else 1):
        reach = 5 + 22 * smooth(p)
        dust.append((t, CX + rng.uniform(-reach, reach), CY + rng.uniform(-reach * 0.4, reach * 0.55),
                     rng.uniform(-0.45, 0.45), 0.5 + rng.uniform(1.3, 2.6) * speed, rng.randint(9, 15), rng.choice((2, 3, 3, 4) if p > 0.35 else (1, 2, 2, 3))))
burst = [(math.tau * (i + rng.uniform(-0.3, 0.3)) / 16, rng.uniform(4.6, 8.4), rng.randint(9, 14), rng.choice((2, 3, 3, 4))) for i in range(16)]


def draw_dust(f, t):
    for born, x, y, vx, vy, life, size in dust:
        age = t - born
        if 0 <= age < life:
            left = 1 - age / life
            star(f, x + vx * age, y + vy * age, max(1, math.ceil(size * min(1, left * 1.5))))


def wobble(phase):
    s = math.sin(math.tau * phase / LOOP)
    return TILT + 3 * s, 16 * math.sin(math.tau * phase / LOOP + 0.9) - 16 * math.sin(0.9), 14, CY - 1.6 * s


def fly(t, ref):
    f = Frame()
    p = t / (FLY - 1)
    halo(f, 7 + 39 * smooth(p * 1.05) if t > 1 else 0, min(1, t / 6))
    draw_dust(f, t)
    if t < 2:
        f.p[CY - 3:CY + 4, CX - 5:CX + 6] = ref
    else:
        pop = 1 + 0.42 * math.sin(math.pi * min(1, (t - 1) / 6)) * (1 - p)
        size = (9.4 + (FULL * 0.86 - 9.4) * smooth(p) ** 1.15) * pop
        turn = smooth((p - 0.10) / 0.86)
        draw_bone(f, size, TILT * smooth(p * 1.3) + 7 * math.sin(math.tau * p) * (1 - p), 360 * turn, 14 * smooth(p * 2))
    if 1 <= t <= 6:
        for i in range(8):
            a, r = math.tau * i / 8 + 0.39, 6 + t * 2.1
            star(f, CX + r * math.cos(a), CY + r * math.sin(a), 2 if t < 5 else 1)
    return f


def shine_start(t):
    f = Frame()
    phase = t - START
    grow = 1 + 0.16 * math.exp(-t / 5) * math.cos(t * 0.9) if t else 1
    rays(f, phase, min(63, 62 * grow) * smooth((t + 1) / 4))
    halo(f, 46 + 6 * math.exp(-t / 3))
    if t < 6:
        ring(f, 16 + 9.5 * t, 4.2 - 0.5 * t, 0.95 - 0.12 * t, PALE if t < 3 else GOLD)
    draw_dust(f, FLY + t)
    twinkles(f, phase, min(1, max(0, (t - 5) / 6)))
    for a, v, life, size in burst:
        if t < life:
            go = v * (1 - 0.86 ** (t + 1)) / 0.14
            star(f, CX + 6 * math.cos(a) + go * math.cos(a) * 1.05, CY + go * math.sin(a) * 0.85 + 0.10 * t * t, max(1, math.ceil(size * (1 - t / life) * 1.4) if t > life * 0.4 else size))
    size = [0.90, 1.08, 1.17, 1.14, 1.05, 0.97, 0.96, 0.99, 1.01][t] if t < 9 else 1.0
    circling = smooth((t - 4) / 8)
    orbit(f, phase, False, circling)
    roll, yaw, pitch, cy = wobble(phase)
    b = smooth(t / (START - 1))
    draw_bone(f, FULL * size, TILT + (roll - TILT) * b, yaw * b, pitch, cy=CY + (cy - CY) * b, white=[0.75, 0.45, 0.15][t] if t < 3 else 0)
    orbit(f, phase, True, circling)
    pop = [7, 3, -2, -3, -1, 0]

    def offset(i):
        k = t - 3 - i // 2
        return None if k < 0 else pop[min(k, len(pop) - 1)]
    text(f, offset)
    return f


def shine_hold(phase):
    f = Frame()
    rays(f, phase, 62)
    halo(f, 46)
    twinkles(f, phase)
    roll, yaw, pitch, cy = wobble(phase)
    orbit(f, phase, False)
    draw_bone(f, FULL, roll, yaw, pitch, cy=cy)
    orbit(f, phase, True)

    def offset(i):
        k = phase - 1 - i
        return -[1, 2, 1][k] if 0 <= k < 3 else 0
    text(f, offset, gleam=TEXT_LEFT - 12 + (phase - 1) * 12 if phase else None)
    return f


def shine_end(t):
    f = Frame()
    p = t / (END - 1)
    phase = HOLD + t
    rays(f, phase, 62 * (1 - smooth(p * 1.25)), 1 - p * 0.6)
    halo(f, 46 * (1 - smooth(p)) + 3, 1 - p * 0.7)
    twinkles(f, phase, 1 - p, 1 - 0.5 * smooth(p))
    size = [1.05, 1.10, 1.08, 0.94, 0.74, 0.52, 0.32, 0.17][t] if t < 8 else 0
    circling = 1 - smooth(t / 5)
    orbit(f, phase, False, circling)
    if size:
        draw_bone(f, FULL * size, TILT - 2 * t * t * 0.6, wobble(HOLD)[1] * (1 - smooth(t / 5)), 14, cy=CY - [1, 2, 3, 3, 3, 2, 1, 0][t], white=min(0.8, max(0, (t - 3) * 0.2)))
    orbit(f, phase, True, circling)
    if t >= 5:
        for i in range(10):
            a, r = math.tau * i / 10 + 0.2, 5 + (t - 4) * 5.2
            star(f, CX + r * math.cos(a), CY + r * math.sin(a), max(1, 4 - (t - 5)))
    a = [1, 1, 1, 0.85, 0.7, 0.55, 0.4, 0.25, 0.12, 0][t]
    if a:
        text(f, lambda i: max(0, t - 2) * 0.7, a)
    return f


def build(ref_path):
    ref = np.asarray(Image.open(ref_path).convert("RGBA"), np.float32) / 255
    ref = np.concatenate([ref[..., :3] * ref[..., 3:], ref[..., 3:]], 2)
    return {"bone_fly": [fly(t, ref).image() for t in range(FLY)],
            "bone_shine": [f.image() for f in [*map(shine_start, range(START)), *map(shine_hold, range(HOLD)), *map(shine_end, range(END))]]}


if __name__ == "__main__":
    out = Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    for name, frames in build(sys.argv[1]).items():
        strip = Image.new("RGBA", (W * len(frames), H))
        for i, im in enumerate(frames):
            strip.paste(im, (i * W, 0))
        strip.save(out / f"{name}.png")
        print(name, strip.size, (out / f"{name}.png").stat().st_size)
