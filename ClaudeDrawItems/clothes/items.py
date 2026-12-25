"""Ronda's clothes, painted in rest coordinates (his standing sprite). One class per item."""
import math, numpy as np
from PIL import Image, ImageDraw
import dress as DR
H = W = 96
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))

# ---------------------------------------------------------------- helpers
def n4(m):
    o = np.zeros_like(m); o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]; return o

K = 10
def region(poly, smooth=True, holes=()):
    """a rest-space area as a fast lookup"""
    from dog import spline
    im = Image.new('L', (110 * K, 110 * K), 0); d = ImageDraw.Draw(im)
    d.polygon([(x * K, y * K) for x, y in (spline(poly) if smooth else poly)], fill=1)
    for h in holes: d.polygon([(x * K, y * K) for x, y in h], fill=0)
    a = np.asarray(im).astype(bool)
    def f(U, V):
        i = np.clip((np.nan_to_num(V, nan=-9) * K).astype(int), 0, 1099); j = np.clip((np.nan_to_num(U, nan=-9) * K).astype(int), 0, 1099)
        return a[i, j]
    return f

def seg_dist(U, V, pts):
    """signed distance to a polyline (+ = below/right of it as you go left to right) """
    best = np.full(U.shape, 1e9); sg = np.zeros(U.shape)
    for (x0, y0), (x1, y1) in zip(pts[:-1], pts[1:]):
        dx, dy = x1 - x0, y1 - y0; L2 = dx * dx + dy * dy
        if L2 < 1e-9: continue
        t = np.clip(((U - x0) * dx + (V - y0) * dy) / L2, 0, 1)
        ex, ey = U - (x0 + t * dx), V - (y0 + t * dy); d = np.hypot(ex, ey)
        m = d < best; best = np.where(m, d, best); sg = np.where(m, np.sign(dx * ey - dy * ex), sg)
    return best * sg

import poses3 as P3
from dog import spline as _sp
_S = np.array(_sp(P3.STAND_SIL, k=30))
def _profile():
    top, bot = np.zeros(110), np.zeros(110)
    for i in range(110):
        x = min(max(i, 26), 76.5); ys = []
        for (x0, y0), (x1, y1) in zip(_S, np.roll(_S, -1, 0)):
            if (x0 - x) * (x1 - x) <= 0 and x0 != x1: ys.append(y0 + (y1 - y0) * (x - x0) / (x1 - x0))
        top[i], bot[i] = min(ys), max(ys)
    return top, bot
TOP, BOT = _profile()
def depth(U, V):
    """0 at his topline, 1 at his underside"""
    u = np.nan_to_num(U, nan=50); g = np.arange(110)
    t, b = np.interp(u, g, TOP), np.interp(u, g, BOT)
    return (np.nan_to_num(V, nan=60) - t) / np.maximum(b - t, 1)

def put(c, m, col): c.out[m] = (*col, 255)

def cloth(c, reg, tones, pal, puff=None, hem='hem', out='out', fold='fold'):
    """tones(U, V, t) -> array of palette names; puff(U, V) -> bool: the outline moves 1 px out there"""
    U, V = c.U, c.V; R = reg(U, V)
    names = list(pal); idx = {n: i for i, n in enumerate(names)}; P = np.array([(*pal[n], 255) for n in names], np.uint8)
    if c.spin:
        ok = (c.own == c.b) & ~c.ring & ((c.part == 0) | ((c.part >= 1) & (c.part <= 4) & (V < 66)))
        leg_ring = np.zeros((H, W), bool)
    else:
        ok = ((c.own == c.b) & ~c.ring) | (c.near & np.isin(c.kind, [DR.K_UP, DR.K_THIGH]))
        leg_ring = c.near & c.ring
    G = ok & R
    T = np.array([[idx[n] for n in row] for row in tones(U, V, depth(U, V))]) if False else tones(U, V, depth(U, V), idx)
    lr = leg_ring & R & n4(G)
    c.out[G] = P[T[G]]
    c.out[lr] = P[idx[fold]]
    G2 = G | lr
    skin = (c.own >= c.b) & ~G2 & ~c.ring & (np.isin(c.kind, [1, 2, 3, 4]) | c.spin) & (c.out[..., 3] > 0)
    if c.spin: skin &= (c.own == c.b)
    e = G2 & n4(skin)
    if hem: c.out[e] = P[idx[hem]]
    # his outline along the cloth: the cloth's own dark, or (puffed) cloth, with a new outline one px further out
    rim = (c.own == c.b) & c.ring & n4(G2)
    if c.spin: rim = c.ring & (c.own == c.b) & n4(G2)
    c.out[rim] = P[idx[out]]
    if puff is not None:
        pf = rim & n4(G) & R & puff(U, V)
        c.out[pf] = P[T[pf]]
        free = (c.own < c.b)                       # nothing there, or his tail / far legs behind
        nr = n4(pf) & free & ~rim
        c.out[nr] = P[idx[out]]
        G2 = G2 | pf
    c.G = G2
    return G2

def curve(pts, n=8):
    return [tuple(p) for p in np.array(_sp(pts, closed=False, k=n))]

def stamp(c, rows, pal, x, y, over=()):
    """a little sprite with its top-left at (x, y); never over his head or a leg in front"""
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            X, Y = x + i, y + j
            if ch == '.' or not (0 <= X < W and 0 <= Y < H): continue
            o = c.own[Y, X]
            if o > c.b and not (c.near[Y, X] and (c.kind[Y, X] in (DR.K_UP,) or c.ring[Y, X])): continue
            c.out[Y, X] = (*pal[ch], 255)

# ---------------------------------------------------------------- neck
NECK_LINE = curve([(24.0, 52.9), (27, 53.6), (30.5, 52.9), (34, 50.6), (37.3, 47.4), (40.9, 43.2)])
def neck_pts(c):
    """the collar's line on this frame (canvas px): it stays mid-neck, so it slides toward his head as the neck
    stretches forward (running) or down (eating)"""
    P = c.layers[c.b].pts
    if len(P) == 29:                                    # the gallop rig: skull 0, back of head 1, neck top 2-4, throat 26-28
        lerp = lambda a, b, t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        top, thr = lerp(P[2], P[3], .8), lerp(P[27], P[26], .9)
        dx, dy = thr[0] - top[0], thr[1] - top[1]; L = math.hypot(dx, dy) or 1; nx, ny = -dy / L, dx / L
        if nx < 0: nx, ny = -nx, -ny
        at = lambda t, b: (top[0] + dx * t + nx * b, top[1] + dy * t + ny * b)
        return curve([at(1.12, -.4), at(1, .3), at(.72, 1.4), at(.4, 1.5), at(.12, .5), at(-.08, -.4)])
    L, s = [tuple(q) for q in c.fwd(NECK_LINE)], getattr(c.layers[c.b], 'lower', 0.0)
    if s > 0:                                           # head going down to the bowl: the line turns with his neck
        n = len(L); E_ = [EAT_LINE(k / (n - 1)) for k in range(n)]
        L = [(a[0] + (b[0] - a[0]) * s, a[1] + (b[1] - a[1]) * s) for a, b in zip(L, E_)]
    return L
_EL = curve([(39.6, 67.5), (39.4, 62.4), (37.4, 57.2), (33.9, 52.6)], 12)
def EAT_LINE(t): return _EL[min(len(_EL) - 1, int(round(t * (len(_EL) - 1))))]

def neck_point(c, p, z=3.0):
    """a rest point on his neck -> canvas, and whether it faces you"""
    if not c.spin:
        P = c.layers[c.b].pts
        if getattr(c.layers[c.b], 'lower', 0) > .5: return 0, 0, False          # head in the bowl: it hangs behind his head
        L = neck_pts(c)
        if getattr(c.layers[c.b], 'lower', 0) > 0: return L[1][0] + .5, L[1][1] + 1.6, True
        d0 = [math.hypot(x - p[0], y - p[1]) for x, y in NECK_LINE]; k = int(np.argmin(d0)); off = d0[k]
        if len(P) in (16, 29): k = int(len(L) * .42)          # stretched out or hanging: his jaw covers the front of the strap
        a, b = L[max(k - 1, 0)], L[min(k + 1, len(L) - 1)]; tx, ty = b[0] - a[0], b[1] - a[1]; n = math.hypot(tx, ty) or 1
        nx, ny = -ty / n, tx / n                        # below the strap (toward his chest)
        return L[k][0] + nx * off, L[k][1] + ny * off, True
    import turn3d as T
    yaw, curl, dy = c.yaw
    u, v, d = T.project(np.array([[p[0], p[1], z, 0, 0]], float), yaw, curl, dy)
    i, j = int(np.clip(v[0], 0, 95)), int(np.clip(u[0], 0, 95))
    zz = c.zb[i, j]
    return u[0], v[0], (zz < -1e8 or d[0] > zz - (2.5 if z < 5 else 4.5))

def strap(c, pal, half=1.5):
    """a collar round his neck: 3 px, light on top, dark underneath"""
    if c.spin:
        d = ((c.U - 24.5) * 8.6 + (c.V - 53.2) * 15) / 17.3
        ok = (c.part == 0) & (c.U < 43) & (c.V < 58) & (c.own == c.b) & ~c.ring
        X = np.where(ok, d, 99)
        rimok = c.ring & (c.own == c.b)
    else:
        pts = neck_pts(c)
        X = seg_dist(DR.XX + .5, DR.YY + .5, pts); X = np.where(np.abs(X) < 5, X, 99)
        ok = ((c.own == c.b) & ~c.ring) | (c.near & (c.kind == DR.K_UP)); rimok = (c.own == c.b) & c.ring

    m = ok & (np.abs(X) <= half)
    hi, mid, lo = m & (X < -half / 3), m & (np.abs(X) <= half / 3), m & (X > half / 3)
    put(c, hi, pal['hi']); put(c, mid, pal['mid']); put(c, lo, pal['lo'])
    r = rimok & n4(m) & (np.abs(X) <= half + .8 if not c.spin else True)
    put(c, r, pal['out'])
    return m

def head_at(c):
    m = c.layers[-1].mask if len(c.layers) > 1 else None
    if m is None or not m.any(): return 0.0, 0.0
    ys, xs = np.nonzero(m); return .5 * float(xs.min()), .6 * float(ys[xs == xs.min()].mean()) + .4 * float(ys.min())   # nose and ear tips

class Item:
    slot = 'neck'; name = ''; variants = None
    def start(self, clip): pass

class Collar(Item):
    """brown leather collar, brass tag that swings"""
    slot, key, name = 'neck', 'collar', 'Leather collar'
    pal = dict(hi=hx('b5713a'), mid=hx('7f431f'), lo=hx('4a2310'), out=hx('2a1208'))
    brass = {'o': hx('4a2c04'), 'g': hx('e8b72e'), 'h': hx('fff0a0'), 'd': hx('b07d14'), 'r': hx('d9d9cf')}
    TAG = [".oro.", "ohggo", "oggdo", ".ooo."]
    swing = None                      # angle (rad) per dressed frame, set by build.py's second pass
    log = None
    def paint(self, c):
        strap(c, self.pal)
        x, y, seen = neck_point(c, (27.8, 55.0) if not c.spin else (25.4, 54.8), 1.5)
        if self.log is not None: self.log.append((c.call, x, y, c.grav, *head_at(c)))
        if not seen: return
        a = self.swing.get(c.call, 0.0) if self.swing else 0.0
        self.tag(c, x, y, a)
    def tag(self, c, x, y, a):
        g = c.grav
        X, Y = int(math.floor(x)) - 2, int(math.floor(y))
        dx1, dx2 = int(round(math.sin(a) * 1.7)), int(round(math.sin(a) * 3.3))
        up = int(round((1 - math.cos(a)) * 3))
        rows = self.TAG if g > 0 else self.TAG[::-1]
        off = [0, dx1, dx1 if abs(dx2) < 2 else dx2, dx2]
        if g < 0: off = off[::-1]; Y -= 4
        pal = {**self.brass}
        for j, r in enumerate(rows): stamp(c, [r], pal, X + off[j], Y + j - (up if j else 0))

class BowTie(Item):
    """velvet bow tie clipped to the collar"""
    slot, key, name = 'neck', 'bowtie', 'Velvet bow tie'
    pal = Collar.pal
    vel = {'k': hx('2b0612'), 'd': hx('6b1230'), 'm': hx('a02446'), 'h': hx('d4587a')}
    variants = {'burgundy': ('Burgundy', {}), 'navy': ('Navy', {'2b0612': '070b24', '6b1230': '1a2a66', 'a02446': '31479c', 'd4587a': '6f88dc'})}
    BOW = [".kk.....kk.",
           "khmk...kmhk",
           "khmmkkkmmhk",
           "kmmdkhkdmmk",
           "kmddkmkddmk",
           "kmdk.k.kdmk",
           ".kk.....kk."]
    HALF = [".k..k.", "khkkhk", "kmdkmk", "kmdhmk", "kddkdk", ".k..k."]
    def paint(self, c):
        strap(c, self.pal)
        x, y, seen = neck_point(c, (29.2, 55.6) if not c.spin else (25.6, 54.6), 2.0)
        if not seen: return
        rows = self.BOW
        if c.spin:
            yaw = c.yaw[0] % 360; f = abs(math.sin(math.radians(yaw)))
            if f < .45 and not (yaw < 40 or yaw > 320 or 140 < yaw < 220): rows = self.HALF
        w = len(rows[0]); stamp(c, rows if c.grav > 0 else rows[::-1], self.vel, int(round(x - w / 2)), int(round(y - 3 if c.grav > 0 else y - 5)))

# ---------------------------------------------------------------- body
class Vest(Item):
    """high-vis working vest: neon panel, grey reflective strips, black binding and belly strap"""
    slot, key, name = 'body', 'hivis', 'High-vis vest'
    pal = dict(hi=hx('f4ff7a'), a=hx('d8f51e'), b=hx('b3d30f'), fold=hx('86a30c'), hem=hx('2f3a12'), out=hx('1c240a'),
               r1=hx('f2f5f6'), r2=hx('b9c2c6'), r3=hx('87929a'), s1=hx('3a3f45'), s2=hx('24282d'), clip=hx('6e7780'))
    variants = {'yellow': ('Yellow', {}), 'orange': ('Orange', {'f4ff7a': 'ffc08a', 'd8f51e': 'ff7a1a', 'b3d30f': 'e25a08', '86a30c': 'a83d04', '2f3a12': '4a1e08', '1c240a': '2e1204'})}
    R = staticmethod(region([(42.6, 43.0), (41.2, 48.5), (36.5, 53.8), (30.5, 57.0), (23.0, 57.6), (22.5, 61), (23.5, 65.6), (29.5, 66.0),
                             (35, 64.0), (40, 62.6), (47, 62.2), (54, 62.4), (60, 61.8), (65.0, 59.2), (67.0, 54), (67.2, 48.5), (66.6, 43), (54, 41)]))
    B = staticmethod(region([(46.0, 60), (51.0, 60), (51.0, 75), (46.0, 75)], smooth=False))
    HL = curve([(23, 61.6), (29.5, 61.6), (35, 59.6), (41, 58.1), (49, 57.8), (57, 57.6), (63, 55.9), (68, 53)])
    def paint(self, c):
        def strapt(U, V, t, ix):
            T = np.full(U.shape, ix['b']); T[(U < 47) | (U > 50)] = ix['hem']; T[(V > 63.6) & (V < 65.2)] = ix['s2']; return T
        cloth(c, self.B, strapt, self.pal, hem=None, out='out', fold='s2')
        def tones(U, V, t, ix):
            T = np.full(U.shape, ix['a']); T[t < .13] = ix['hi']; T[t > .62] = ix['b']
            T[(np.abs(seg_dist(U, V, [(44.5, 50), (42.8, 56)])) < .55)] = ix['b']
            d = seg_dist(U, V, self.HL); m = np.abs(d) < 1.35
            T[m] = ix['r1']; T[m & (d > .35)] = ix['r2']
            v = np.abs(U - 55.4 - (V - 47) * .06) < 1.45
            T[v] = ix['r1']; T[v & (U - 55.4 - (V - 47) * .06 > .4)] = ix['r2']; T[v & (t > .55)] = ix['r2']
            return T
        cloth(c, self.R, tones, self.pal)

class Raincoat(Item):
    """fitted raincoat: collar, sheen on the back, belly strap with velcro"""
    slot, key, name = 'body', 'raincoat', 'Raincoat'
    pal = dict(sh=hx('b9c28a'), hi=hx('8b9a55'), a=hx('66753a'), b=hx('4d5a2b'), fold=hx('38431e'), hem=hx('2b3416'), out=hx('191f0c'),
               c1=hx('7a8a48'), vel=hx('a9aeb0'), s1=hx('30343a'))
    variants = {'olive': ('Olive', {}),
                'navy': ('Navy', {'b9c28a': 'a5b8dc', '8b9a55': '5672a8', '66753a': '35508a', '4d5a2b': '273d6e', '38431e': '1b2c53', '2b3416': '142142', '191f0c': '0b1226', '7a8a48': '44609a'}),
                'yellow': ('Yellow', {'b9c28a': 'fff6bd', '8b9a55': 'ffe05a', '66753a': 'f7c325', '4d5a2b': 'dc9e14', '38431e': 'a86f0c', '2b3416': '7a4d08', '191f0c': '3b2404', '7a8a48': 'ffd03c'})}
    F = [(42.4, 42.0), (40.6, 47.8), (36.4, 52.8), (30.6, 56.2), (23.0, 57.0)]
    R = staticmethod(region([*F, (22.4, 61), (23.4, 66.6), (28.5, 68.8), (33.0, 67.4), (37.5, 65.2), (42.5, 63.8), (48, 62.6), (54, 62.2),
                             (61, 63.0), (69, 63.8), (76.2, 61.8), (79.5, 57), (76, 52.4), (74.6, 50.0), (70, 44), (56, 41)]))
    B = staticmethod(region([(48.4, 60), (54.4, 60), (54.4, 75), (48.4, 75)], smooth=False))
    def paint(self, c):
        def strapt(U, V, t, ix):
            T = np.full(U.shape, ix['b']); T[(U < 49.4) | (U > 53.4)] = ix['out']; T[(V > 63.2) & (V < 65.4) & (U > 49.4) & (U < 53.4)] = ix['vel']; return T
        cloth(c, self.B, strapt, self.pal, hem=None, out='out', fold='out')
        F = curve(self.F)[::-1]
        def tones(U, V, t, ix):
            T = np.full(U.shape, ix['a']); T[t < .2] = ix['hi']; T[t > .66] = ix['b']
            T[(t > .1) & (t < .19) & (np.mod(U * 1.0, 9) < 6.2)] = ix['sh']                         # wet sheen along the back
            for p in ([(45.8, 52), (44.4, 57), (45.2, 63)], [(60.5, 55), (62.5, 60), (62, 65)], [(68, 54), (70.4, 58.5), (70.4, 63)]):   # soft folds
                T[np.abs(seg_dist(U, V, p)) < .6] = ix['fold']
            d = np.abs(seg_dist(U, V, F))
            T[d < 3.1] = ix['c1']; T[(d >= 3.1) & (d < 4.2)] = ix['fold']                              # stand-up collar
            return T
        cloth(c, self.R, tones, self.pal, puff=lambda U, V: (U < 71))

class Puffer(Item):
    """down vest: quilted baffles round his body, puffed outline, arm holes that leave his legs free"""
    slot, key, name = 'body', 'puffer', 'Puffer vest'
    pal = dict(sh=hx('d0708a'), hi=hx('a93a58'), a=hx('862440'), b=hx('691831'), fold=hx('470d20'), hem=hx('33081a'), out=hx('22040f'), rib=hx('54112a'))
    variants = {'burgundy': ('Burgundy', {}),
                'forest': ('Forest green', {'d0708a': '7fb08a', 'a93a58': '45805a', '862440': '2c6142', '691831': '1f4a31', '470d20': '12301f', '33081a': '0c2316', '22040f': '06150c', '54112a': '17392a'})}
    F = [(43.0, 41.5), (41.4, 47.2), (37.4, 52.6), (31.0, 56.2), (22.6, 56.8)]
    HOLE = [(38.9 + 6.2 * math.cos(a), 70.5 + 9.3 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40)]
    R = staticmethod(region([*F, (22, 61), (23.0, 67), (28.0, 71), (36, 73), (44, 72), (52, 70), (59, 69), (62.6, 65), (64.6, 57), (65.4, 48), (65, 42), (54, 40)],
                            holes=[[(38.9 + 6.2 * math.cos(a), 70.5 + 9.3 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40)]]))
    def paint(self, c):
        F = curve(self.F)[::-1]
        fv = np.array([[41.5, 43.0], [47.2, 41.6], [52.6, 38.6], [57, 36.0], [64, 34.2], [75, 33.4]])
        front = c.spin and abs(math.sin(math.radians(c.yaw[0]))) > .45
        def phase(U, V):
            f = np.interp(V, fv[:, 0], fv[:, 1]); r = 65.3 - np.maximum(V - 52, 0) * .18
            s = (U - f) / np.maximum(r - f, 1)
            p = np.mod(s * 5 + .02, 1.0)
            if front: p = np.where((U < 30.5) & (V > 57), np.mod((V - 57.6) / 4.2 + .1, 1.0), p)
            return s, p
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0)
            s, p = phase(U, V)
            T = np.full(U.shape, ix['a']); T[p < .5] = ix['hi']; T[p > .72] = ix['b']
            T[t > .7] = ix['b']; T[(t > .7) & (p < .45)] = ix['a']
            T[(t > .06) & (t < .3) & (p > .14) & (p < .42)] = ix['sh']
            T[p > .87] = ix['fold']
            d = np.abs(seg_dist(U, V, F)); T[d < 2.2] = ix['hi']; T[(d < 2.2) & (np.mod(V + U, 4) < 1)] = ix['a']; T[(d >= 2.2) & (d < 3.2)] = ix['fold']
            return T
        def puff(U, V):
            s, p = phase(np.nan_to_num(U), np.nan_to_num(V)); return (p > .1) & (p < .84) & (s < .99)
        cloth(c, self.R, tones, self.pal, puff=puff)

# ---------------------------------------------------------------- paws
class Boots(Item):
    """neoprene trail boots: charcoal upper, velcro strap, black rubber sole"""
    slot, key, name = 'paws', 'boots', 'Trail boots'
    pal = {'k': hx('050507'), 's': hx('0e0f12'), 'r': hx('2a2c31'), 'a': hx('3d4148'), 'h': hx('5e646d'), 'l': hx('8b939d'), 'g': hx('c9cfd4'), 'd': hx('17191d')}
    def paint(self, c):
        if c.spin: return self.spin(c)
        for i, L in enumerate(c.layers):
            for p in getattr(L, 'pastes', []): self.one(c, L, i, p)
    def one(self, c, L, i, p):
        """rows: 7 = the sole's bottom row, -3 = the cuff; measured along the paw, so the boot turns with it"""
        x, y = DR.paw_local(p); nm, near = p['name'], i > c.b
        if nm == 'FPAW_BIG': toe, heel, ank = 0.0, 12.4, 4.6
        elif nm == 'FPAW_SM': y = y + 1; toe, heel, ank = 0.0, 11.8, 4.0
        else: y = y - 7 + (9 if nm == 'HPAW' else 0); toe, heel, ank = 0.0, 11.0, 2.2
        rows = np.floor(y).astype(int)
        shaft_ok = True
        if nm.startswith('FPAW') and getattr(L, 'shin', None) is not None:
            k0 = np.argmin((x - (ank + 3.2)) ** 2 + (y - 2) ** 2); a0 = np.array([k0 % W + .5, k0 // W + .5])
            d = L.shin - a0; d = d / (np.hypot(*d) or 1); al = (DR.XX + .5 - a0[0]) * d[0] + (DR.YY + .5 - a0[1]) * d[1]
            leg = ~(L.fixed & (L.kind == DR.K_PAW)) & (al > 0)
            rows = np.where(leg, np.floor(2 - al).astype(int), rows)
            shaft_ok = ~leg | (al < 5.01)
        full = L.mask | (c.ring & (c.own == i))
        area = (rows >= -3) & (rows <= 9) & (x > toe - 3) & (x < heel + 2.6)
        if nm != 'HMETA': area &= (rows >= 2) | (x > ank - 2.6) | bool(L.elbow)
        else: area &= rows <= 3
        if shaft_ok is not True: area = np.where(leg, shaft_ok & (np.abs((DR.XX + .5 - a0[0]) * d[1] - (DR.YY + .5 - a0[1]) * d[0]) < 5.5), area)
        m = area & full & (c.own == i)
        solid = L.mask & ~(L.fixed & n4(~L.mask) & (L.rgba[..., :3].astype(int).sum(-1) < 90))   # without the drawn outline
        ins, line = m & solid, m & ~solid
        pal = self.pal; k = (lambda n: pal[n]) if near else (lambda n: pal[{'h': 'a', 'a': 'r', 'r': 'd', 'g': 'l', 'l': 'h'}.get(n, n)])
        put(c, ins, k('a'))
        put(c, ins & np.roll(line, 1, 1), k('h')); put(c, ins & np.roll(line, -1, 1), k('r'))
        put(c, ins & (rows == 3) & (x < heel - 4), k('h'))                       # light on top of the toe cap
        put(c, ins & (rows == 5), k('r'))
        put(c, ins & (rows <= -2), k('h')); put(c, ins & (rows == -1), k('r'))    # knitted cuff
        put(c, ins & (rows == 1), k('g'))                                         # velcro strap
        put(c, ins & (rows >= 6), k('s')); put(c, line, k('k'))
        # the cuff and ankle are a pixel thicker than his leg
        fat = line & (rows >= -3) & (rows <= 1) & c.ring
        free = c.own < 0
        grow = fat & n4(free)
        put(c, grow, k('r')); put(c, grow & (rows <= -2), k('a')); put(c, grow & (rows == 1), k('l'))
        put(c, n4(grow) & free, k('k'))
    def spin(self, c):
        v = np.nan_to_num(c.V, nan=0); m = (c.own == c.b) & (c.part >= 1) & (c.part <= 4) & (v > 82.0) & ~c.ring
        line = np.zeros_like(m); near = np.nan_to_num(c.zb, nan=0) > -3
        pal = self.pal
        put(c, m, pal['r']); put(c, m & near, pal['a']); put(c, m & near & ~np.roll(m, 1, 1), pal['h']); put(c, m & near & ~np.roll(m, -1, 1), pal['r'])
        put(c, m & (v < 84), pal['a']); put(c, m & near & (v < 84), pal['h']); put(c, m & (np.floor(v) == 86), pal['l']); put(c, m & near & (np.floor(v) == 86), pal['g'])
        put(c, m & (v > 91.0), pal['s'])
        r = c.ring & (c.own == c.b) & n4(m); put(c, r, pal['k'])

ITEMS = [Collar(), Vest(), Raincoat(), Puffer(), Boots(), BowTie()]
BYKEY = {i.key: i for i in ITEMS}

def recolour(a, mp):
    a = a.copy(); key = (a[..., 0].astype(int) << 16) | (a[..., 1].astype(int) << 8) | a[..., 2]
    for f, t in mp.items(): a[(key == int(f, 16)) & (a[..., 3] > 0), :3] = hx(t)
    return a
