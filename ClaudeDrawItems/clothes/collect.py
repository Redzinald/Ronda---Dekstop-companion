"""Clothing collected: the piece you get floats up to the middle of the screen, turning and shining, and "Clothing collected!"
pops up under it. The same show as bone_collect.py, with the light and stars of that script. Each piece is a small 3-D model
(collect3d.c, its colours and angle in collect_models.py), not the picture he wears.

  python ClaudeDrawItems/clothes/collect.py [items]     writes to src/App/Assets/Sprites/clothes_collect/, all of it in about 3 minutes
                                                        items: keys like beanie,suit, and back and front. Needs gcc

Every picture holds the same 88 frames, 8 in a row (show at 2x, nearest neighbour):
  0-47   the flight, spread over its time: a small piece pops out, grows and turns once
  48-87  16 fps, once, like bone_shine: 48-61 it arrives and the text pops in, 62-77 it hangs there, 78-87 it shrinks away
back.png     192x140 a frame: glow, rays, stars behind the piece
<Piece>.png  112x112 a frame: the piece, named like the app's ClothesPiece. Its middle (56, 56) goes on (96, 64) of the other two.
             The colour swaps in wear.json fit it
front.png    192x140 a frame: stars in front of it, the text
"""
import json, math, random, sys, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
from PIL import Image
HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
import bone_collect as B
import collect_models as M

W, H, CX, CY, COLS, CELL = 192, 140, 96, 64, 8, 112
FLY, START, HOLD, END = B.FLY, B.START, B.HOLD, B.END
ALL = FLY + START + HOLD + END
smooth = B.smooth

# the bone's script, on a wider frame and with the letters it doesn't have
B.W, B.H, B.CX, B.CY = W, H, CX, CY
B.yy, B.xx = np.mgrid[0:H, 0:W].astype(np.float32)
B.DITHER = np.tile(B.BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W]
B.GLYPHS.update({
    "C": "...######../..########./.####..####/.###....###/###......../###......../###......../###......../###......../###......../.###....###/.####..####/..########./...######..",
    "h": "###......./###......./###......./###......./###.####../#########./####..####/###....###/###....###/###....###/###....###/###....###/###....###/###....###",
    "i": "###/###/.../.../###/###/###/###/###/###/###/###/###/###",
    "g": "..####.###/.#########/####..####/###....###/###....###/###....###/###....###/####..####/.#########/..####.###/.......###/##....####/.########./..######..",
})
DROP = {"g": 4}          # how far a letter hangs under the line
LETTERS, _x = [], 0
for ch in "Clothing collected!":
    if ch == " ": _x += 6; continue
    g = np.array([[c == "#" for c in row] for row in B.GLYPHS[ch].split("/")])
    LETTERS.append((_x, g, DROP.get(ch, 0))); _x += g.shape[1] + 2
LEFT = CX - (_x - 2) // 2


def text(f, offset, alpha=1.0, gleam=None):
    """offset(i) = how far letter i sits below its place, or None while it isn't there yet"""
    face, row = np.zeros((H, W), bool), np.zeros((H, W), np.int32)
    for i, (x, g, drop) in enumerate(LETTERS):
        dy = offset(i)
        if dy is None: continue
        gh, gw = g.shape; top, left = B.TEXT_BASE - gh + drop + int(round(dy)), LEFT + x
        face[top:top + gh, left:left + gw] |= g
        row[top:top + gh, left:left + gw] = np.where(g, (np.arange(gh) + 14 - gh + drop)[:, None], row[top:top + gh, left:left + gw])
    if not face.any(): return
    p = np.pad(face, 2); around = np.zeros_like(p)
    for dy in (-1, 0, 1, 2):
        for dx in (-1, 0, 1): around |= np.roll(p, (dy, dx), (0, 1))
    layer = B.Frame()
    layer.over(around[2:-2, 2:-2].astype(np.float32), B.INK)
    layer.over((face & (row < 10)).astype(np.float32), B.CREAM)
    layer.over((face & (row >= 10)).astype(np.float32), B.SAND)
    if gleam is not None:
        d = B.xx - (B.yy - 108) * -0.6 - gleam
        layer.over((face & (d > -7) & (d < 7)).astype(np.float32), B.PALE)
        layer.over((face & (d > -4) & (d < 4)).astype(np.float32), B.GOLD)
    f.p = layer.p * alpha + f.p * (1 - layer.p[..., 3:] * alpha)


rng = random.Random(11)
dust = []
for t in range(2, FLY + 4):
    p = t / FLY; speed = math.sin(math.pi * min(1, max(.06, p))) ** .8; reach = 5 + 30 * smooth(p)
    for _ in range(2 if t % 2 else 1):
        dust.append((t, CX + rng.uniform(-reach, reach), CY + rng.uniform(-reach * .3, reach * .8), rng.uniform(-.45, .45),
                     .5 + rng.uniform(1.3, 2.6) * speed, rng.randint(9, 15), rng.choice((2, 3, 3, 4) if p > .35 else (1, 2, 2, 3))))
burst = [(math.tau * (i + rng.uniform(-.3, .3)) / 18, rng.uniform(5.6, 9.4), rng.randint(9, 14), rng.choice((2, 3, 3, 4))) for i in range(18)]
B.dust = dust


def back(n):
    f = B.Frame()
    if n < FLY:
        p = n / (FLY - 1)
        B.halo(f, 7 + 43 * smooth(p * 1.05) if n > 1 else 0, min(1, n / 6)); B.draw_dust(f, n); return f
    t = n - FLY; phase = t - START
    if t < START:
        grow = 1 + .16 * math.exp(-t / 5) * math.cos(t * .9) if t else 1
        B.rays(f, phase, min(64, 63 * grow) * smooth((t + 1) / 4)); B.halo(f, 50 + 6 * math.exp(-t / 3))
        if t < 6: B.ring(f, 18 + 9.5 * t, 4.2 - .5 * t, .95 - .12 * t, B.PALE if t < 3 else B.GOLD)
        B.draw_dust(f, FLY + t); B.twinkles(f, phase, min(1, max(0, (t - 5) / 6)))
        for a, v, life, size in burst:
            if t < life:
                go = v * (1 - .86 ** (t + 1)) / .14
                B.star(f, CX + 6 * math.cos(a) + go * math.cos(a) * 1.1, CY + go * math.sin(a) * .85 + .10 * t * t, max(1, math.ceil(size * (1 - t / life) * 1.4) if t > life * .4 else size))
        B.orbit(f, phase, False, smooth((t - 4) / 8))
    elif phase < HOLD:
        B.rays(f, phase, 63); B.halo(f, 50); B.twinkles(f, phase); B.orbit(f, phase, False)
    else:
        e = phase - HOLD; p = e / (END - 1)
        B.rays(f, phase, 63 * (1 - smooth(p * 1.25)), 1 - p * .6); B.halo(f, 50 * (1 - smooth(p)) + 3, 1 - p * .7)
        B.twinkles(f, phase, 1 - p, 1 - .5 * smooth(p)); B.orbit(f, phase, False, 1 - smooth(e / 5))
    return f


def front(n):
    f = B.Frame()
    if n < FLY:
        if 1 <= n <= 6:
            for i in range(8):
                a, r = math.tau * i / 8 + .39, 7 + n * 2.3; B.star(f, CX + r * math.cos(a), CY + r * math.sin(a), 2 if n < 5 else 1)
        return f
    t = n - FLY; phase = t - START
    if t < START:
        B.orbit(f, phase, True, smooth((t - 4) / 8)); pop = [7, 3, -2, -3, -1, 0]
        def offset(i):
            k = t - 3 - i * 7 // 17
            return None if k < 0 else pop[min(k, len(pop) - 1)]
        text(f, offset)
    elif phase < HOLD:
        B.orbit(f, phase, True)
        def offset(i):
            k = phase - 1 - i * 13 // 17
            return -[1, 2, 1][k] if 0 <= k < 3 else 0
        text(f, offset, gleam=LEFT - 12 + (phase - 1) * 14 if phase else None)
    else:
        e = phase - HOLD; B.orbit(f, phase, True, 1 - smooth(e / 5))
        if e >= 5:
            for i in range(10):
                a, r = math.tau * i / 10 + .2, 5 + (e - 4) * 5.2; B.star(f, CX + r * math.cos(a), CY + r * math.sin(a), max(1, 4 - (e - 5)))
        a = [1, 1, 1, .85, .7, .55, .4, .25, .12, 0][e]
        if a: text(f, lambda i: max(0, e - 2) * .7, a)
    return f


def piece(key, n):
    """one frame of the piece, on its own CELL x CELL"""
    c = CELL / 2; rad = math.radians
    def wobble(phase):
        s = math.sin(math.tau * phase / B.LOOP); return rad(3 * s), rad(17 * math.sin(math.tau * phase / B.LOOP + .9) - 17 * math.sin(.9)), -1.6 * s
    if n < FLY:
        p = n / (FLY - 1); pop = 1 + .42 * math.sin(math.pi * min(1, max(0, n - 1) / 6)) * (1 - p)
        k = (.17 + (.86 - .17) * smooth(p) ** 1.15) * pop
        return M.draw(key, CELL, CELL, c, c, k, dyaw=math.tau * smooth((p - .10) / .86), dpitch=.22 * (1 - smooth(p * 2)), droll=rad(9 * math.sin(math.tau * p) * (1 - p)), t=n - FLY)
    t = n - FLY; phase = t - START
    if t < START:
        k = [.90, 1.06, 1.13, 1.11, 1.04, .97, .96, .99, 1.01][t] if t < 9 else 1.0; b = smooth(t / (START - 1)); r, y, d = wobble(phase)
        return M.draw(key, CELL, CELL, c, c + d * b, k, dyaw=y * b, droll=r * b, t=t, white=[.75, .45, .2][t] if t < 3 else 0)
    if phase < HOLD:
        r, y, d = wobble(phase); return M.draw(key, CELL, CELL, c, c + d, 1, dyaw=y, droll=r, t=t)
    e = phase - HOLD
    if e >= 8: return np.zeros((CELL, CELL, 4), np.uint8)
    k = [1.04, 1.08, 1.06, .94, .74, .52, .32, .17][e]; r, y, d = wobble(HOLD)
    return M.draw(key, CELL, CELL, c, c + d - [1, 2, 3, 3, 3, 2, 1, 0][e], k, dyaw=y * (1 - smooth(e / 5)), droll=r - rad(1.2 * e * e), t=t, white=min(.8, max(0, (e - 3) * .2)))


def sheet(frames, w, h):
    s = Image.new("RGBA", (w * COLS, h * -(-len(frames) // COLS)))
    for i, f in enumerate(frames): s.paste(f if isinstance(f, Image.Image) else Image.fromarray(f), (i % COLS * w, i // COLS * h))
    return s


def small(im):
    """the same picture with a palette, when it has at most 256 colours"""
    a = np.asarray(im); a = np.where(a[..., 3:] > 0, a, 0).astype(np.uint8); u, idx = np.unique(a.reshape(-1, 4), axis=0, return_inverse=True)
    if len(u) > 256: return Image.fromarray(a)
    o = np.argsort(u[:, 3], kind="stable"); inv = np.argsort(o); p = Image.fromarray(inv[idx].reshape(a.shape[:2]).astype(np.uint8), "P")
    p.putpalette(u[o, :3].tobytes()); p.info["transparency"] = bytes(u[o, 3]); return p


if __name__ == "__main__":
    sprites = HERE.parent.parent / "src/App/Assets/Sprites"; out = sprites / "clothes_collect"; out.mkdir(exist_ok=True); t0 = time.time()
    names = {i["key"]: i["piece"] for i in json.loads((sprites / "wear.json").read_text(encoding="utf-8"))["items"]}
    keys = sys.argv[1].split(",") if len(sys.argv) > 1 else ["back", "front", *M.KEYS]; M.lib()
    with ThreadPoolExecutor(2) as ex:
        for k in keys:
            if k in ("back", "front"): s = sheet([(back if k == "back" else front)(n).image() for n in range(ALL)], W, H)
            else:
                fr = list(ex.map(lambda n: piece(k, n), range(ALL)))
                for n, a in enumerate(fr):
                    e = np.concatenate([a[0, :, 3], a[-1, :, 3], a[:, 0, 3], a[:, -1, 3]])
                    if e.any(): print("  touches the edge:", k, n)
                s = sheet(fr, CELL, CELL)
            file = out / f"{names.get(k, k)}.png"; p = small(s); p.save(file, **({"transparency": p.info["transparency"]} if p.mode == "P" else {}))
            assert np.array_equal(np.where(np.asarray(s)[..., 3:] > 0, np.asarray(s), 0), np.asarray(Image.open(file).convert("RGBA"))), k
            print(file.name, p.mode, s.size, file.stat().st_size, round(time.time() - t0, 1), "s", flush=True)
