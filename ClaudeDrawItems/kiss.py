"""Ronda's kiss: runs to the middle, turns to you, comes right up to the glass, licks the whole screen (left, right, one big one up
the middle), backs off through his own slobber, and pixel hearts pop up around him. Default coat. Canvas = the whole screen in sprite px
(960x540 at 2x = 1920x1080), transparent, 16 fps. frames() yields RGBA uint8.
Pixel look: the closer he is, the bigger his pixels, up to G = 5 sprite px (10 on the screen); tongue, slobber and breath are always
on the G grid, hearts on the grid he has when they pop up. His face goes from the sprite's to the close-up's a little every frame."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, cv2
import kissface as KF
from kissface import C, K, X0, Y0, PINKS
import run as R, anim as A, kiss_clips as KC
import pet as PT
W, H, GY = 960, 540, 520
MX = W // 2
FPS = 16
G = 5
GW, GH = W // G, H // G
yy, xx = np.mgrid[0:GH, 0:GW].astype(np.float32) * G + G / 2          # screen place of each big pixel

# ------------------------------------------------------------ colours
FUR = np.array([v[:3] for k, v in C.items() if k.isalpha() and k not in 'PMmu'] + [(52, 28, 22)], np.float32)
PNK = np.array(PINKS + [C['a'][:3]], np.float32)


def lut(pal):
    g = (np.arange(64) * 4 + 2).astype(np.float32)
    q = np.stack(np.meshgrid(g, g, g, indexing='ij'), -1).reshape(-1, 1, 3)
    return pal[np.concatenate([((c - pal[None]) ** 2 * (.3, .5, .2)).sum(-1).argmin(1) for c in np.array_split(q, 32)])].astype(np.uint8).reshape(64, 64, 64, 3)


LUTS = {'fur': lut(FUR), 'pink': lut(PNK)}
PYR = {}
CUR = {}                                                                  # the layers of the frame being drawn, for export_kiss.py and the clothes


def master(key):
    """a picture from kissface.py, colours premultiplied, with its half sizes; painted the first time it's needed"""
    if key not in PYR:
        p = KF.get(*key).copy(); p[..., :3] = (p[..., :3].astype(np.uint16) * p[..., 3:] // 255).astype(np.uint8)
        lv = [p]
        while lv[-1].shape[1] > 60: lv.append(cv2.resize(lv[-1], None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA))
        PYR[key] = lv
    return PYR[key]


CROSS = cv2.getStructuringElement(cv2.MORPH_CROSS, (3, 3))


def place(name, at, s, b, ang=0.0, fish=0.0, pal='fur'):
    """master `name` with his nose (0, 22) on screen point `at`, s screen px a unit, on a grid of b px; fish: how much his nose
    swells toward the glass"""
    SS = 3; f = SS / b                                                    # samples per screen px
    lv = master(name); i = 0
    while i + 1 < len(lv) and s * f / (K / 2 ** (i + 1)) <= 1.05: i += 1
    src = lv[i]; k = src.shape[1] / (KF.X1 - X0)
    n = W // b * SS, H // b * SS
    a = math.radians(ang); c, q = math.cos(a), math.sin(a)
    X, Y = np.meshgrid((np.arange(n[0], dtype=np.float32) + .5) / f - at[0], (np.arange(n[1], dtype=np.float32) + .5) / f - at[1])
    u, v = (c * X + q * Y) / s, (-q * X + c * Y) / s
    if fish:
        g = 1 - fish * np.exp(-(u * u + v * v) / 22.); u, v = u * g, v * g
    big = cv2.remap(src, (u - X0) * k - .5, (v + 22 - Y0) * k - .5, cv2.INTER_LINEAR, borderValue=(0, 0, 0, 0))
    sm = cv2.resize(big, (W // b, H // b), interpolation=cv2.INTER_AREA)
    al = sm[..., 3].astype(np.float32); m = al > 127
    out = np.zeros(sm.shape, np.uint8)
    j = np.clip(sm[m][:, :3] * (255. / al[m])[:, None], 0, 255).astype(np.uint8) >> 2
    out[m, :3] = LUTS[pal][j[:, 0], j[:, 1], j[:, 2]]; out[m, 3] = 255
    if pal == 'fur':
        out[(cv2.dilate((~m).astype(np.uint8), CROSS, borderValue=0) > 0) & m] = C['a']
    return out


def over(dst, src):
    m = src[..., 3] > 0; dst[m] = src[m]


def up(im, b):
    return im if b == 1 else im.repeat(b, 0).repeat(b, 1)


NEAR, NY = 21, 300                                                       # his size at the glass (screen px a unit) and where his nose is
LN = math.log(NEAR)


def block(s):
    """how big his pixels are at size s: he stays coarse while he's small and gets finer only as he fills the screen"""
    d = 1 + 3.2 * (math.log(max(1, s)) / LN) ** 2.4
    return int(max(1, min(G, round(s / d))))


def face(s):
    """0 = the sprite's face, 1 = the close-up's, in 24 steps"""
    return round(float(smooth(.12, .92, math.log(max(1, s)) / LN)) * 24) / 24


def dog(nose, s, tilt=0.0, mouth='smile', eyes='open', ear='up', fish=0.0, legs=(0, 0), body=(0, 0), b=None, o=None):
    """him facing you: nose = where his nose is on the screen, s = screen px a unit; o = how far his mouth is open (goes with his
    size if not given); legs = forelegs raised, units. Returns the picture on his own pixel grid"""
    b = b or block(s); t = face(s)
    o = t if o is None else o
    snap = lambda v: round(v / b) * b                                     # whole pixels only, so his fur doesn't shimmer
    nose = snap(nose[0]), snap(nose[1])
    im = np.zeros((H // b, W // b, 4), np.uint8)
    p = snap(nose[0] + body[0] * s), snap(nose[1] + body[1] * s); lift = tuple(2 * round(v / 2) for v in legs)
    over(im, place(('body', *lift), p, s, b)); CUR.update(b=b, body=im.copy(), under=(lift, p, s, b)); im[:] = 0
    k = (mouth, eyes, ear, t, o)
    over(im, place(('head',) + k, nose, s, b, tilt, fish)); over(im, place(('pink',) + k, nose, s, b, tilt, fish, pal='pink'))
    if s / b < 2.3 and eyes == 'open':                                    # too small for painted eyes: set the pixels by hand, as in the sprite
        a = math.radians(tilt); c, q = math.cos(a), math.sin(a)
        for e in (-1, 1):
            u, v = e * (4.5 + .75 * t) , -7.4 - .1 * t
            X, Y = int((nose[0] + (c * u - q * v) * s) // b), int((nose[1] + (q * u + c * v) * s) // b)
            for dx, dy, ch in ((-1, -1, 'a'), (0, -1, 'a'), (1, -1, 'a'), (-1, 0, 'D'), (0, 0, 'a'), (1, 0, 'i'), (0, 1, 'a')):
                if 0 <= Y + dy < H // b and 0 <= X + dx < W // b: im[Y + dy, X + dx] = C[ch]
    CUR.update(head=im.copy(), over=(k, nose, s, b, tilt, fish))
    out = CUR['body'].copy(); over(out, im); return out


# ------------------------------------------------------------ the tongue, on the G grid
PK = np.array(PINKS, np.uint8)
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def soft(sig, seed):
    n = cv2.GaussianBlur(np.random.default_rng(seed).random((GH, GW)).astype(np.float32), (0, 0), sig / G, borderType=cv2.BORDER_REFLECT)
    return (n - n.min()) / (n.max() - n.min())


def tongue(im, root, tip, wr, wt, bend=0.0):
    """from inside his mouth (root) to the tip; wr, wt: half widths there. Returns its mask"""
    L = abs(tip[1] - root[1]) + 1e-3
    wt = min(wt, max(wr, L * .62)); cap = min(.62, wt * .95 / L)
    u = (yy - root[1]) / (tip[1] - root[1] + 1e-6)
    cx = root[0] + (tip[0] - root[0]) * smooth(0, 1, u) + bend * np.sin(np.clip(u, 0, 1) * math.pi)
    hw = wr + (wt - wr) * smooth(0, max(.4, 1 - cap), u)
    hw = hw * np.sqrt(np.clip(1 - (np.clip(u - (1 - cap), 0, None) / cap) ** 2.2, 0, 1)) * np.sqrt(np.clip(1 - (np.clip(.1 - u, 0, None) / .1) ** 2, 0, 1))
    d = xx - cx; v = d / np.maximum(hw, 1)
    m = (u >= 0) & (u <= 1) & (np.abs(v) < 1)
    e = hw - np.abs(d)                                                    # px from its side edge
    e = np.minimum(e, np.abs(tip[1] - yy) * 1.2)
    t = np.where(e < 16, 4, 5)                                            # rim a shade darker, like in the photo
    t = np.where(u < .16, 3, np.where((u < .24) & (e >= 16), 4, t))       # shadow where it leaves his mouth
    gr = (np.abs(d) < G * .9) & (u < .86) & (u > .06); t = np.where(gr, 2 if wt > 150 else 3, t)
    t = np.where((np.abs(d - G * 1.6) < G * .5) & (u < .8) & (u > .25), 6, t)
    col, row = np.floor(d / G).astype(int), np.floor((yy - tip[1]) / G).astype(int)      # soft bumps, travelling with it
    t = np.where((e > 24) & (np.abs(d) > 16) & (u > .24) & (((col * 92837111) ^ (row * 689287499)) % 97 % 19 == 0), t + 1, t)
    t = np.where((np.abs(v + .56) < .07) & (u > .38) & (u < .84), 7, t)   # wet shine
    t = np.where((np.abs(v + .42) < .03) & (u > .46) & (u < .7), 6, t)
    t = np.where((np.abs(v - .62) < .035) & (u > .55) & (u < .8), 7, t)
    im[m, :3] = PK[np.clip(t, 1, 7)][m]; im[m, 3] = 255
    im[(cv2.dilate((~m).astype(np.uint8), CROSS, borderValue=0) > 0) & m] = (*PINKS[0], 255)
    return m


# ------------------------------------------------------------ slobber on the glass, on the G grid
class Wet:
    """what his tongue leaves: smeared streaks, a bright rim, a few bubbles and slow drips; dries in patches"""
    def __init__(s):
        s.id = np.zeros((GH, GW), np.uint8); s.n = 0
        s.patch = soft(26, 21) * .8 + soft(8, 22) * .2
        r = np.random.default_rng(5)
        s.col = np.zeros((4, GW * 2), int)                                # 0 thin film, 1 streak, 2 shine
        for k in range(4):
            i = 0
            while i < GW * 2:
                i += int(r.integers(3, 9)); w = int(r.integers(1, 4)); s.col[k, i:i + w] = 1
                if r.random() < .3: s.col[k, i:i + 1] = 2
                i += w
        s.wob = np.round((soft(90, 23) - .5) * 10)
        s.gap = soft(30, 24)                                              # streaks break off here and there
        s.bub = [(int(r.integers(2, GW - 2)), int(r.integers(2, GH - 2)), r.random() < .35) for _ in range(46)]
        s.dr = [(int(x), int(r.integers(10, 78)), r.uniform(.3, .9), int(r.integers(0, 24))) for x in np.linspace(5, GW - 6, 17) + r.uniform(-3, 3, 17)]

    def add(s, m):
        s.id[m] = s.n + 1

    def layer(s, dry=0.0, t=0):
        w = (s.id > 0) & (s.patch > dry * 1.08 - .04)
        lean = np.where(s.id == 2, .1, np.where(s.id == 3, -.1, 0)) * yy / G
        k = s.col[np.minimum(s.id, 3), (xx / G + s.wob + lean).astype(int) % (GW * 2)]
        k = np.where(s.gap < .3, 0, k)
        a = np.array([42, 88, 165.])[k]; c = np.full((GH, GW, 3), (222, 238, 250), np.float32); c[k == 2] = 255
        rim = (cv2.dilate((~w).astype(np.uint8), CROSS, borderValue=0) > 0) & w
        a[rim] = 120; c[rim] = 250
        a = a * w
        for x, y, big in s.bub:
            if w[y, x]:
                if big:
                    for dx, dy in ((0, -1), (1, 0), (0, 1), (-1, 0)): a[y + dy, x + dx] = 190; c[y + dy, x + dx] = 255
                    a[y, x] = 70
                else: a[y, x] = 200; c[y, x] = 255
        for x, y, sp, t0 in s.dr:                                         # drips: a thin trail and a fat drop
            if t > t0 and s.id[y, x]:
                y1 = int(y + sp * (t - t0))
                for q in range(max(y, y1 - 16), min(GH, y1)): a[q, x] = 105; c[q, x] = (232, 244, 252)
                for dx, dy, al, cl in ((0, 0, 200, 255), (-1, 1, 170, (214, 232, 244)), (0, 1, 190, (226, 240, 250)), (1, 1, 170, (190, 212, 228)), (0, 2, 170, (170, 196, 216))):
                    if y1 + dy < GH: a[y1 + dy, x + dx] = al; c[y1 + dy, x + dx] = cl
        return c, a * float(1 - smooth(.6, 1, np.float32(dry)))


def blend(im, c, a):
    """colour c with alpha a (0-255) over a straight-alpha picture of the same size"""
    a1 = (a / 255.)[..., None]; a0 = im[..., 3:].astype(np.float32) / 255
    ao = a1 + a0 * (1 - a1)
    o = (c * a1 + im[..., :3] * a0 * (1 - a1)) / np.maximum(ao, 1e-4)
    m = a > 0
    im[m, :3] = np.clip(o[m] + .5, 0, 255).astype(np.uint8); im[m, 3] = np.clip(ao[m][:, 0] * 255 + .5, 0, 255).astype(np.uint8)


def fog(im, nose, k, r):
    """his breath on the glass, two puffs from his nostrils"""
    d = np.minimum(np.hypot((xx - nose[0] + 150) / 1.35, yy - nose[1] - 52), np.hypot((xx - nose[0] - 150) / 1.35, yy - nose[1] - 52))
    d = np.where(np.hypot((xx - nose[0]) / 1.15, yy - nose[1]) < 92, 999, d)                      # his nose is on the glass itself
    a = np.clip(1.2 - d / r + (soft(14, 41) - .5) * .5, 0, 1) * k
    blend(im, np.full((GH, GW, 3), (238, 245, 250), np.float32), np.ceil(a * 4) / 4 * 165 * (a > .12))


# ------------------------------------------------------------ hearts: the petting hearts' style, in big pixels
ROWS = {5: PT.HEARTS['mid'], 7: PT.HEARTS['full'],
        9: ["..OO.OO..", ".OlmOmmO.", "OlhmmmmmO", "OlmmmmmdO", "OmmmmmmdO", ".OmmmmdO.", "..OmmdO..", "...OdO...", "....O...."],
        11: ["..OO...OO..", ".OllO.OmmO.", "OlhhmOmmmmO", "OlhmmmmmmdO", "OlmmmmmmmdO", "OmmmmmmmddO", ".OmmmmmddO.", "..OmmmddO..",
             "...OmddO...", "....OdO....", ".....O....."],
        13: ["..OOO...OOO..", ".OlllO.OmmmO.", "OllhhmOmmmmmO", "OlhhmmmmmmmdO", "OlhmmmmmmmmdO", "OlmmmmmmmmmdO", "OmmmmmmmmmddO",
             ".OmmmmmmmddO.", "..OmmmmmddO..", "...OmmmddO...", "....OmddO....", ".....OdO.....", "......O......"]}
SIZES = (5, 7, 9, 11, 13)
_hearts = {}


def heart_img(n, b):
    if (n, b) not in _hearts:
        g = np.zeros((len(ROWS[n]), n, 4), np.uint8)
        for y, r in enumerate(ROWS[n]):
            for x, ch in enumerate(r):
                if ch in PT.HC: g[y, x] = PT.HC[ch]
        _hearts[n, b] = up(g, b)
    return _hearts[n, b]


class Hearts:
    """hearts that pop up around his head and shoulders, float up a little and are gone. They belong to him: as he gets smaller they
    get smaller and stay close"""
    def __init__(s):
        s.all, s.i, s.r = [], 0, np.random.default_rng(8)

    def pop(s, small=False):
        s.i += 1
        side = -1 if s.i % 2 else 1                                       # left, right, left, right; lowest beside his chest, highest over his ears
        a = math.radians([12, 60, -10, 40, 80, 4, 50, 26, 70, -4][s.i // 2 % 10] + s.r.uniform(-5, 5))
        far = [1, 1.35, 1.15, .95, 1.25, 1.45, 1.05][s.i % 7]             # some close, some a bit further out
        s.all.append([0, side * math.cos(a) * far, math.sin(a) * far, int(s.r.choice([2, 3, 3, 4, 1] if small else [3, 4, 4, 2])), s.r.uniform(.85, 1.25), s.r.uniform(0, 6), int(s.r.integers(17, 23))])

    def draw(s, im, nose, size):
        b = 4 if size > 7 else 3 if size > 3 else 2; s.now = []
        for h in s.all:
            a, u, v, k, sp, ph, life = h; h[0] += 1
            if a >= life: continue
            X = nose[0] + u * (16 * size + 16) + (1.5 + .5 * size) * math.sin(a * .32 + ph)
            Y = nose[1] - 2 * size - v * (24 * size + 12) - sp * (1.3 + .16 * size) * a
            n = SIZES[max(0, k - (2 if a == 0 or a == life - 1 else 1 if a in (1, life - 2, life - 3) else -1 if a == 3 and k < 4 else 0))]
            g = heart_img(n, b); hh, w = g.shape[:2]
            ox, oy = round((X - w / 2) / b) * b, round((Y - hh / 2) / b) * b
            s.now.append((n, b, ox, oy))
            x0, y0, x1, y1 = max(0, ox), max(0, oy), min(W, ox + w), min(H, oy + hh)
            if x1 > x0 and y1 > y0:
                q = g[y0 - oy:y1 - oy, x0 - ox:x1 - ox]; mm = q[..., 3] > 0; im[y0:y1, x0:x1][mm] = q[mm]

    def tell(s):
        CUR['hearts'] = s.now                                             # (width, pixel size, left, top) of each


# ------------------------------------------------------------ the scene
def small(fr, x):
    im = np.zeros((H, W, 4), np.uint8); x = int(round(x)); y = GY - 93
    x0, x1 = max(0, x), min(W, x + 96)
    if x1 > x0: im[y:y + 96, x0:x1] = fr[:, x0 - x:x1 - x]
    return im


def grown(s, nose, eyes='open', legs=(0, 0)):
    """the small sprite itself, a little bigger: his first steps toward you and his last steps back"""
    lay = []
    for fr in (KC.turned(90, lift={'ff': -legs[0], 'nf': -legs[1]}, head=False), KC.face(90, eyes=eyes)):
        im = np.zeros((H, W, 4), np.uint8); w = round(96 * s); g = cv2.resize(fr, (w, w), interpolation=cv2.INTER_NEAREST)
        x, y = round(nose[0] - 51 * s), round(nose[1] - 46 * s); y1 = min(H, y + w); im[y:y1, x:x + w] = g[:y1 - y]; lay.append(im)
    CUR.update(b=1, body=lay[0], head=lay[1], grown=(s, nose, legs))
    im = lay[0].copy(); over(im, lay[1]); return im


def way(p):
    """0 = on the taskbar, 1 = at the glass: scale and nose y"""
    return math.exp(p * LN), (GY - 46) + (NY - (GY - 46)) * p ** 1.25


CUES, MARK = [], {}                                                      # (frame, sound); part -> first frame


def frames():
    CUES.clear(); f = 0; TURN, WAG = KC.turn(), KC.wag()
    def cue(n, d=0): CUES.append((f + d, n))
    # runs in from the right
    RL, ST = R.render('run_loop'), R.render('stop_run')
    seq = [(RL[i % 8], 14) for i in range(32)] + [(ST[i], (list(R.STOP_MOVE) + [0] * 9)[i]) for i in range(len(ST))]
    x = MX - 51 + sum(m for _, m in seq)
    MARK['run'] = 0
    for i, (fr, m) in enumerate(seq):
        x -= m
        if i < 32 and i % 4 == 0: cue('step')
        yield small(fr, x); f += 1
    for _ in range(2): yield small(A.idle_frame(), x); f += 1
    # turns to you, sees you, wags
    MARK['turn'] = f
    for i, y in enumerate((18, 40, 64, 80)):
        yield small(TURN[i], x); f += 1
    for i in range(12):
        yield small(TURN[4 + i], x); f += 1
    # comes up to the glass in five bounds, his mouth opening into a smile
    MARK['come'] = f; N = 22
    for i in range(1, N + 1):
        p = (i / N) ** .95; s, ny = way(p)
        b = i / N * 5; hop = abs(math.sin(b * math.pi)); sd = 1 if int(b) % 2 else -1
        if i % 4 == 1: cue('step')
        at, legs = (MX + sd * hop * 1.1 * s * (1 - p), ny - hop * 3 * s * (1 - p * .8)), (4 * hop if sd > 0 else 0, 4 * hop if sd < 0 else 0)
        if s < 1.7: yield grown(s, at, legs=legs)
        elif i == N: yield up(dog(at, s, 0, 'closed', b=G, fish=.1), G)
        else: yield up(dog(at, s, sd * hop * 5, fish=.1 * p, legs=legs, body=(0, .4 * hop), o=.4 if i == N - 1 else None), block(s))
        f += 1
    # nose on the glass, a sniff, his breath
    MARK['boop'] = f; cue('pat'); cue('sniff', 3)
    BO = [(22, .2, 0, 'open'), (23, .34, .5, 'happy'), (23, .30, 1, 'happy'), (22.5, .27, 1, 'open'), (22.5, .3, .9, 'open'), (22.5, .27, .8, 'open'),
          (22, .22, .7, 'open'), (21.5, .16, .5, 'open'), (NEAR, .1, .3, 'open')]
    for i, (s, fi, k, ey) in enumerate(BO):
        im = dog((MX, NY + (5 if i in (1, 2) else 0)), s, 0, 'closed', ey, 'back' if i > 6 else 'up', fi, b=G)
        if k: fog(im, (MX, NY), k, 74 + i * 4); g = np.zeros_like(im); fog(g, (MX, NY), k, 74 + i * 4); CUR['glass'] = g
        yield up(im, G); f += 1
    # the licks
    wet = Wet(); t = 0

    def lick(cxs, tipx, tilt, wt, n, prev):
        """one lick: his head goes down, then up with the tongue flat on the glass; prev, cxs: his nose x before and during"""
        nonlocal f, t
        wet.n += 1
        full = np.zeros((GH, GW), bool)
        TIP = np.linspace(330, -200, n); N = n + 3
        for i in range(N + 4):
            q = i / (N - 1); m = np.zeros((GH, GW), bool)
            if i < N:
                e = float(smooth(0, .3, q)); nx = prev + (cxs - prev) * e; tl = tilt * e
                ny = NY + 26 * math.sin(min(1, q / .35) * math.pi) - 72 * float(smooth(.15, 1, q))
                im = dog((nx, ny), NEAR, tl, 'lick', 'happy' if i > 0 else 'open', 'back', .1, body=((MX - nx) / NEAR * .4, (NY - ny) / NEAR * .4), b=G)
                a = math.radians(tl); rx, ry = nx - math.sin(a) * 7.6 * NEAR, ny + 8.2 * NEAR
                if i == 0: m = tongue(im, (rx, ry - 60), (rx, ry + 35), 52, 60)
                elif i == 1: m = tongue(im, (rx, ry - 60), (rx + (tipx - rx) * .2, ry + 110), 58, 88)
                elif i == 2: m = tongue(im, (rx, ry + 8), (rx + (tipx - rx) * .5, ry - 130), 60, wt * .7); cue('lick')
                else:
                    m = tongue(im, (rx, ry), (tipx, TIP[i - 3]), 62, wt * (1 + .03 * math.sin(i)), (tipx - rx) * .2)
                    # everything the flat of his tongue passed over is wet
                    full |= cv2.dilate(m.astype(np.uint8), np.ones((GH, 1), np.uint8), anchor=(0, GH - 1), borderValue=0) > 0
                    wet.add(full & ~m)
            else:                                                        # the tongue slips back in
                j = i - N; wet.add(full)
                nx, ny = cxs, float(NY - 72 + 72 * smooth(0, 4, j + 1))
                im = dog((nx, ny), NEAR, tilt * (1 - j / 5), 'lick' if j < 2 else 'smile', 'happy', 'back', .1, body=((MX - nx) / NEAR * .4, (NY - ny) / NEAR * .4), b=G)
                if j < 2:
                    ry = ny + 8.2 * NEAR; m = tongue(im, (nx, ry), (nx + (tipx - nx) * (.4 - j * .2), ry - (240 - j * 110)), 58, 96 - j * 22)
            keep = im[m]; blend(im, *wet.layer(0, t)); im[m] = keep       # the wet part never covers the tongue itself
            g = np.zeros_like(im); g[m] = keep; CUR['front'] = g; g = np.zeros_like(im); blend(g, *wet.layer(0, t)); g[m] = 0; CUR['glass'] = g
            t += 1; yield up(im, G); f += 1
    MARK['lick'] = f
    yield from lick(MX - 150, 168, 7, 195, 7, MX)
    yield from lick(MX + 150, 792, -7, 195, 7, MX - 150)
    yield from lick(MX, MX, 0, 262, 11, MX + 150)
    # looks at you through it with his head tilted, very pleased
    MARK['look'] = f; cue('pant', 0)
    for i in range(9):
        im = dog((MX, NY + [0, 0, 5, 5, 0, 0, 5, 5, 0][i]), NEAR, [0, 3, 6, 9, 9, 9, 9, 9, 7][i], 'smile', 'happy' if i < 3 else 'open', 'back' if i < 2 else 'up', .1, b=G)
        blend(im, *wet.layer(0, t)); g = np.zeros_like(im); blend(g, *wet.layer(0, t)); CUR['glass'] = g; t += 1; yield up(im, G); f += 1
    # backs off, and hearts start popping up around him
    MARK['back'] = f; N = 22; hs = Hearts()

    def glass(im, dry):
        c, a = wet.layer(dry, t); blend(im, up(c, G), up(a, G)); g = np.zeros((GH, GW, 4), np.uint8); blend(g, c, a); CUR['glass'] = g
    for i in range(1, N + 1):
        p = (1 - i / N) ** 1.05; s, ny = way(p * .985)
        st = math.sin(i * math.pi / 2.5); hop = abs(st)
        if i % 5 == 0: cue('step')
        at, legs = (MX + st * .8 * s * (1 - p * .7), ny - hop * .9 * s * (1 - p * .6)), (3 * hop if st > 0 else 0, 3 * hop if st < 0 else 0)
        if s < 1.7: im = grown(s, at, legs=legs)
        else: im = up(dog(at, s, 7 * p * (1 if i < 6 else math.cos(i * .8)), eyes='happy' if i in (9, 10) else 'open', fish=.1 * p, legs=legs), block(s)).copy()
        glass(im, max(0, (i - 2) / 34)); t += 1
        if i > 4 and i % 2: hs.pop(i > 15)
        hs.draw(im, (MX, ny), s); hs.tell(); yield im; f += 1
        if i == 5: cue('happy_bark', 18)
    # small again, wagging in the middle of his hearts while the glass dries
    MARK['wag'] = f; dry0 = 20 / 34
    for i in range(64):
        im = small(WAG[i], x)
        if i < 18: glass(im, min(1.05, dry0 + (1 - dry0) * (i + 1) / 18)); t += 1
        if i % 3 == 0 and i < 43: hs.pop(True)
        hs.draw(im, (MX, GY - 46), 1); hs.tell(); yield im; f += 1
    for i in (64, 65, 66): yield small(WAG[i], x); f += 1
    for _ in range(12): yield small(A.idle_frame(), x); f += 1
    MARK['end'] = f
