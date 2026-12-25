"""Ronda's third set of clothes: a military, a mafia and a brainrot outfit (12 pieces). Painted like items.py and items2.py:
head and face pieces in the head picture's coordinates, the rest in standing coordinates."""
import math, numpy as np
import dress as DR
from items import *
from items2 import *
from items2 import _ear

# ---------------------------------------------------------------- helpers
_rng = np.random.RandomState(11); _N1, _N2 = _rng.rand(24, 24), _rng.rand(24, 24)
def _noise(L, x, y):
    x, y = np.nan_to_num(x), np.nan_to_num(y); i, j = np.floor(y).astype(int), np.floor(x).astype(int); fy, fx = y - i, x - j
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx); g = lambda a, b: L[(i + a) % 24, (j + b) % 24]
    return (g(0, 0) * (1 - fx) + g(0, 1) * fx) * (1 - fy) + (g(1, 0) * (1 - fx) + g(1, 1) * fx) * fy
def camo(x, y):
    """0 base, 1 dark, 2 light, 3 brown: soft blobs, a bit wider than high"""
    a, b = _noise(_N1, x / 4.6 + 3, y / 3.3 + 5), _noise(_N2, x / 5.0 + 9, y / 3.6 + 2); T = np.zeros(a.shape, int)
    T[b > .60] = 2; T[a < .36] = 3; T[a > .62] = 1; return T
def swaps(*rows):
    """colour variants as one-for-one swaps: rows of hex colours, the first row is the picture as drawn"""
    base = rows[0]; return lambda *names: {n.lower(): (n, {a: b for a, b in zip(base, r) if a != b}) for n, r in zip(names, rows)}

def without(variants, *hexes):
    """the same variants without the swaps of colours this piece doesn't use"""
    return {k: (l, {a: b for a, b in m.items() if a not in hexes}) for k, (l, m) in variants.items()}

CAMO = dict(a='74803f', a2='58642f', d='3d4a24', d2='2e391b', l='b6a56c', l2='918253', n='634628', n2='4b341d')
CAMO_ROWS = [list(CAMO.values()) + ['2a3218', '14190b', '8d9a55', 'd9cf9f', '4b8a34', '2f6223'],                          # + fold, outline, light edge, badge, leaves
             ['d9bd88', 'b99c69', 'a67f4b', '876539', 'efdcb2', 'ccb588', '8b5f36', '6d4928', '5f4526', '2f2010', 'ecd5a3', '6b4a24', 'c9a24a', '94722c'],
             ['eaf0f5', 'c3cfd9', 'aebccb', '8fa0b1', 'fdfeff', 'd7e1ea', '7f8fa3', '69788b', '3f4955', '161b22', 'f1f5f8', '2f3842', 'e8f0f4', 'a3b2bd'],
             ['3f5f8f', '2f4a73', '213657', '182843', '86a3c7', '6785aa', '14203a', '0e172b', '101a2f', '060b16', '5a7dae', 'e6edf6', '5b8f9a', '3a6670']]
CAMO_V = swaps(*CAMO_ROWS)('Woodland', 'Desert', 'Arctic', 'Navy')
_ex = dict(zip(('fold', 'out', 'hi', 'badge', 'g1', 'g2'), CAMO_ROWS[0][8:]))
CPAL = {k: hx(v) for k, v in {**CAMO, **_ex}.items()}
def camo_tones(x, y, shade, ix):
    k = camo(x, y); A, B = np.array([ix[n] for n in 'adln']), np.array([ix[n + '2'] for n in 'adln']); return np.where(shade, B[k], A[k])

def stiff(c, a, b):
    """standing coordinates carried stiffly by his body between rest points a and b: for parts that stick out, so they turn but never stretch"""
    A, B_ = c.fwd([a, b]); t = math.atan2(B_[1] - A[1], B_[0] - A[0]) - math.atan2(b[1] - a[1], b[0] - a[0]); dx, dy = DR.XX + .5 - A[0], DR.YY + .5 - A[1]
    return a[0] + dx * math.cos(t) + dy * math.sin(t), a[1] - dx * math.sin(t) + dy * math.cos(t)

def sleeves(c, item, tone, spin_tone, reach=8.2, cuff=None, lo=62, hi=76):
    """sleeves on his forelegs, down to the wrist: tone(dx, dy, near) names the colour, cuff = (from px, light, shade)"""
    P = item.pal; names = list(P); ix = {n: i for i, n in enumerate(names)}; A = np.array([(*P[n], 255) for n in names], np.uint8)
    if c.spin:
        v = np.nan_to_num(c.V); m = (c.own == c.b) & ~c.ring & np.isin(c.part, Bomber.front_parts(c)) & (v >= lo) & (v < hi)
        T = spin_tone(np.nan_to_num(c.U), v, ix, ~np.roll(m, -1, 1)); c.out[m] = A[T[m]]
        if cuff: put(c, m & (v > hi - 2.6), P[cuff[1]]); put(c, m & (v > hi - 1), P[cuff[2]])
        put(c, c.ring & (c.own == c.b) & n4(m), P['out']); return
    for i, L in enumerate(c.layers):
        if not any(p['name'].startswith('FPAW') for p in getattr(L, 'pastes', [])): continue
        near = i > c.b; E = c.fwd([(38.6, 67.0) if near else (34.0, 67.0)])[0]; dx, dy = DR.XX + .5 - E[0], DR.YY + .5 - E[1]; d = np.hypot(dx, dy)
        if L.elbow: dx, dy = DR.XX + .5 - L.elbow[0], DR.YY + .5 - L.elbow[1]; d = np.where(L.kind == DR.K_UP, 0, np.hypot(dx, dy))      # his arm held up
        own = c.own == i; m = own & ~c.ring & np.isin(L.kind, [DR.K_UP, DR.K_LOW]) & (d < reach)
        T = tone(dx, dy, near, ix, ~np.roll(m, -1, 1)); c.out[m] = A[T[m]]
        if cuff: cu = m & (d > reach - 2.4) & (L.kind == DR.K_LOW); put(c, cu, P[cuff[1] if near else cuff[2]]); put(c, m & n4(cu) & ~cu, P['fold'])
        put(c, own & c.ring & n4(m) & (d < reach + 1.3), P['out'])

class Shoe(Boots):
    """shoes and boots: works out rows (7 = sole, negative = up the leg) and hands them to style()"""
    TOP, SIDE, BACK = -5, 6.0, 3.0; FAR = {}
    def one(self, c, L, i, p):
        x, y = DR.paw_local(p); nm, near = p['name'], i > c.b
        if nm == 'FPAW_BIG': toe, heel, ank = 0.0, 12.4, 4.6
        elif nm == 'FPAW_SM': y = y + 1; toe, heel, ank = 0.0, 11.8, 4.0
        else: y = y - 7 + (9 if nm == 'HPAW' else 0); toe, heel, ank = 0.0, 11.0, 2.2
        rows = np.floor(y).astype(int); leg = np.zeros((H, W), bool); side = leg; across = x - ank
        if nm.startswith('FPAW') and getattr(L, 'shin', None) is not None:
            k0 = np.argmin((x - (ank + 3.2)) ** 2 + (y - 2) ** 2); a0 = np.array([k0 % W + .5, k0 // W + .5])
            d = L.shin - a0; d = d / (np.hypot(*d) or 1); al = (DR.XX + .5 - a0[0]) * d[0] + (DR.YY + .5 - a0[1]) * d[1]
            leg = ~(L.fixed & (L.kind == DR.K_PAW)) & (al > 0); rows = np.where(leg, np.floor(2 - al).astype(int), rows)
            off = -(DR.XX + .5 - a0[0]) * d[1] + (DR.YY + .5 - a0[1]) * d[0]; side = np.abs(off) < self.SIDE; across = np.where(leg, off + 3.2, across)
        full = L.mask | (c.ring & (c.own == i)); area = (rows >= self.TOP) & (rows <= 9) & (x > toe - 3) & (x < heel + 2.6)
        if nm != 'HMETA': area &= (rows >= 2) | (x > ank - self.BACK) | bool(L.elbow)
        else: area &= rows <= 3
        area = np.where(leg, (rows >= self.TOP) & side, area)
        m = area & full & (c.own == i); solid = L.mask & ~(L.fixed & n4(~L.mask) & (L.rgba[..., :3].astype(int).sum(-1) < 90))
        s = type('S', (), {})(); s.c, s.m, s.ins, s.line, s.rows, s.x, s.toe, s.heel, s.near, s.hind = c, m, m & solid, m & ~solid, rows, x, toe, heel, near, nm.startswith('H')
        s.free = (c.own < 0) | ((c.own < i) & (c.own <= c.b)) if near else (c.own < 0); s.floor = np.zeros_like(m); s.floor[c.floor + 1:] = True
        s.left = s.ins & np.roll(s.line, 1, 1); s.right = s.ins & np.roll(s.line, -1, 1); s.foot = nm != 'HMETA'
        s.k = (lambda n: self.pal[n]) if near else (lambda n: self.pal[self.FAR.get(n, n)])
        self.style(s)
    TOPV = 80.0                                                                 # the shaft's top on the turning dog
    def spin(self, c):
        s = type('S', (), {})(); s.c, s.v = c, np.nan_to_num(c.V, nan=0); s.m = (c.own == c.b) & (c.part >= 1) & (c.part <= 4) & (s.v > self.TOPV) & ~c.ring
        s.near = np.nan_to_num(c.zb, nan=0) > -3; s.line = c.ring & (c.own == c.b) & n4(s.m); s.l, s.r = s.m & ~np.roll(s.m, 1, 1), s.m & ~np.roll(s.m, -1, 1)
        self.turn(s)

# ================================================================ military
class FieldJacket(Item):
    """camouflage field jacket: turned-down collar, cargo pocket with a bone badge, drawstring waist, sleeves"""
    slot, key, name = 'body', 'fieldjacket', 'Camo jacket'
    pal, variants = CPAL, without(CAMO_V, _ex['g1'], _ex['g2'])
    F = [(43.6, 41.0), (42.0, 47.4), (37.6, 53.0), (31.0, 56.6), (22.4, 57.0)]
    R = staticmethod(region([*F, (22, 61), (23.0, 67), (28.0, 70), (36, 72), (46, 71), (56, 69.4), (65, 67.6), (69.4, 62), (70.4, 54), (70.0, 47), (68.8, 42), (54, 40)]))
    BADGE = ["#...#", "#####", "#...#"]
    def paint(self, c):
        F = curve(self.F)[::-1]
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0); r = 68.4 - np.maximum(V - 54, 0) * .2 - U
            T = camo_tones(U, V, (t > .70) | (r < 1.2), ix)
            T[np.abs(seg_dist(U, V, [(46.6, 50), (45.6, 56), (46.6, 63)])) < .5] = ix['fold']                             # arm seam
            w = np.abs(U - 63.2 + (V - 55) * .05); T[w < .55] = ix['fold']; T[(w < .55) & (np.mod(np.floor(V), 3) == 0)] = ix['hi']      # drawstring
            x0, x1, y0, y1 = 50.0, 60.0, 52.0, 61.0; p = (U >= x0) & (U < x1) & (V >= y0) & (V < y1); e = p & ((U < x0 + 1) | (U >= x1 - 1) | (V >= y1 - 1))
            T[e] = ix['fold']; T[p & (V < y0 + 1)] = ix['hi']; T[p & (np.abs(V - y0 - 3.5) < .55)] = ix['fold']           # cargo pocket and its flap
            i, j = np.floor(V - 56.6).astype(int), np.floor(U - 52.5).astype(int)
            for r_, row in enumerate(self.BADGE):
                for k_, ch in enumerate(row):
                    if ch == '#': T[(i == r_) & (j == k_)] = ix['badge']
            d = np.abs(seg_dist(U, V, F)); k = camo_tones(U + 7, V + 4, d > 3.0, ix); T[d < 4.2] = k[d < 4.2]; T[d < 1.0] = ix['hi']; T[(d >= 4.2) & (d < 5.2)] = ix['fold']      # collar
            return T
        cloth(c, self.R, tones, self.pal, hem='fold', puff=lambda U, V: np.abs(seg_dist(np.nan_to_num(U), np.nan_to_num(V), F)) < 4.0)
        sleeves(c, self, lambda dx, dy, near, ix, r: camo_tones(dx + 30, dy + 20, (not near) | r, ix), lambda U, V, ix, r: camo_tones(U, V, r, ix), cuff=(0, 'hi', 'a2'))

class Helmet(Item):
    """camouflage helmet with a rim, a band, a chin strap and a sprig of leaves; his ears poke out"""
    slot, key, name = 'head', 'helmet', 'Camo helmet'
    pal, variants = CPAL, CAMO_V
    G = {'side': (17.6, 26.6, 11.0, 11.6, .07), 'front': (17.5, 11.2, 12.6, 11.6, 0.0), 'rear': (10.0, 11.4, 10.8, 12.0, 0.0)}
    LEAF = [((-.8, 0), (-6.0, -4.4), 1.9), ((0, 0), (-.6, -7.4), 1.9), ((.8, 0), (5.2, -5.0), 1.8)]
    def paint(self, c):
        h = c.head; cx, cy, rx, ry, sl = self.G[h.fam]; X, Y = h.X - cx, h.Y - cy; Y = Y - X * sl; ix = {n: i for i, n in enumerate(self.pal)}; room = hroom(c)
        hole = ears(h, (1,)) & (h.Y < 24.4) if h.fam == 'side' else ears(h) & (h.Y < (6.4 if h.fam == 'front' else 5.0))
        q = np.abs(X / rx) ** 2.3 + np.abs(Y / ry) ** 2.3; dome = (q < 1) & (Y < -.8); rim = (Y >= -.8) & (Y < .7) & (np.abs(X) < rx + .3)
        turn = h.psi / 90 * 9; T = camo_tones(X + 50 + turn, Y + 30, (X > rx * .55) | (Y > -2), ix)
        T[(q > .52) & (q < .80) & (X < -1) & (Y < -ry * .45)] = ix['hi']
        band = dome & (np.abs(Y + 3.2) < .95); T[band] = ix['fold']; T[band & (np.mod(np.floor(X + 40), 4) == 0)] = ix['d2']
        T[rim] = ix['d2']; T[rim & (X < -2)] = ix['d']; T[n4(hole) & dome] = ix['fold']
        # chin strap: down behind his cheek and under the jaw
        S = {'side': [[(24.6, 27), (24.2, 35.5), (20.4, 42.4)]], 'front': [[(7.6, 12), (9.6, 21), (13.4, 26.4)], [(27.4, 12), (25.4, 21), (21.6, 26.4)]], 'rear': []}[h.fam]
        if h.kind != 'back':
            for s in S:
                d = np.abs(seg_dist(h.X, h.Y, s)); m = (d < .95) & h.mask & (h.Y > cy); hput(c, m & room, self.pal['fold'])
                b = (np.abs(h.Y - (33.4 if h.fam == 'side' else 19)) < 1.0) & (d < 1.4) & h.mask; hput(c, b & room, self.pal['badge'])
        # the sprig, tucked into the band: it nods with him
        bx = {'side': -4.6, 'front': -5.2, 'rear': 5.0}[h.fam]; a = max(-.5, min(.5, c.sw * .7)); lf = np.zeros(X.shape, bool); L = np.full(X.shape, ix['g1'])
        px, py = X - bx, Y + ry * .80; px, py = px * math.cos(a) - py * math.sin(a), px * math.sin(a) + py * math.cos(a)
        for (x0, y0), (x1, y1), w in self.LEAF:
            ex, ey = x1 - x0, y1 - y0; n = math.hypot(ex, ey); t = ((px - x0) * ex + (py - y0) * ey) / n / n; d = ((px - x0) * -ey + (py - y0) * ex) / n
            m = (t > -.1) & (t < 1.08) & (np.abs(d) < w * np.sqrt(np.clip(np.sin(np.clip(t * .9 + .1, 0, 1) * math.pi), 0, 1)) + .25); lf |= m; L[m] = ix['g1']; L[m & (d > .2)] = ix['g2']
        hdraw(c, lf & ~hole, L, self.pal, self.pal['out'], room & ~hole)
        hdraw(c, dome | rim, T, self.pal, self.pal['out'], room & ~hole)

class DogTags(Item):
    """two steel tags on a ball chain; they swing like the collar's tag"""
    slot, key, name = 'neck', 'dogtags', 'Dog tags'
    pal = dict(a=hx('b9c3cc'), hi=hx('f2f6f9'), b=hx('848f9b'), d=hx('56606c'), k=hx('23282f'), out=hx('12151a'))
    variants = {'steel': ('Steel', {}), 'gold': ('Gold', {'b9c3cc': 'edbb35', 'f2f6f9': 'fff2ae', '848f9b': 'bd8416', '56606c': '7d530a', '23282f': '3f2a05', '12151a': '231602'})}
    TAG = [".kkk.", "khhak", "khbak", "kaabk", "kabbk", "kaabk", ".kkk."]
    def paint(self, c):
        P = self.pal; X, s = neckband(c, 1); ok = NEAR_OK(c); m = ok & (np.abs(X) <= .95); n = np.mod(np.floor(s), 2)
        if c.spin: n = np.mod(np.floor(np.nan_to_num(c.Z) + np.nan_to_num(c.V)), 2)
        put(c, m, P['k']); put(c, m & (n == 0), P['hi']); r = (c.own == c.b) & c.ring & n4(m) & ((np.abs(X) < 1.8) | c.spin); put(c, r, P['out'])
        x, y, seen = neck_point(c, (27.6, 54.4) if not c.spin else (23.9, 54.8), 0.0)
        if not seen: return
        for back, a in ((True, c.sw * .7 + .42), (False, c.sw * 1.1 - .10)):                                              # the hind tag peeks out behind
            self.tag(c, x, y, a, {'k': P['k'], 'h': P['b' if back else 'hi'], 'a': P['b' if back else 'a'], 'b': P['d' if back else 'b']}, back)
    def tag(self, c, x, y, a, pal, back):
        g = c.grav; X, Y = int(math.floor(x)) - 2, int(math.floor(y)) + 1; rows = self.TAG if g > 0 else self.TAG[::-1]
        up = int(round((1 - math.cos(a)) * 4)); Y = Y - up if g > 0 else Y - 7
        for j, r in enumerate(rows): stamp(c, [r], pal, X + int(round(math.sin(a) * (.6 * (j if g > 0 else 6 - j) + 1.4))), Y + j)

class CombatBoots(Shoe):
    """tall laced combat boots with a lugged sole"""
    slot, key, name = 'paws', 'combatboots', 'Combat boots'
    pal = {'k': hx('07070a'), 's': hx('131318'), 'd': hx('1d1c22'), 'r': hx('2b2a31'), 'a': hx('3f3d46'), 'h': hx('6a6873'), 'w': hx('a5a3b0'), 'l': hx('d5cfb4'), 'e': hx('56535f')}
    variants = {'black': ('Black', {}), 'tan': ('Desert tan', {'07070a': '2a1a0b', '131318': '4a3218', '1d1c22': '6b4a26', '2b2a31': '9a7243', '3f3d46': 'c69b62', '6a6873': 'e6c48e', 'a5a3b0': 'fbe8c4', 'd5cfb4': '5d4020', '56535f': 'b0854e'})}
    FAR = {'w': 'h', 'h': 'a', 'a': 'r', 'r': 'd', 'l': 'h', 'e': 'r'}; TOP = -6; TOPV = 79.0
    def style(q, s):
        c, k, rows, x, ins = s.c, s.k, s.rows, s.x, s.ins
        put(c, ins, k('a')); put(c, s.left, k('h')); put(c, s.right, k('r')); put(c, ins & (rows == 3) & (x < s.heel - 4), k('h')); put(c, ins & (rows == 3) & (x > s.toe + 1.6) & (x < s.toe + 3.4), k('w'))
        put(c, ins & (rows == 5), k('r')); put(c, ins & (rows <= -5), k('e'))
        lace = ins & (rows >= -4) & (rows <= 1) & (np.roll(s.line, 1, 1) | np.roll(s.line, 2, 1)) & s.foot; put(c, lace & (np.mod(rows, 2) == 0), k('l')); put(c, lace & (np.mod(rows, 2) == 1), k('d'))
        put(c, ins & (rows >= 6), k('s')); put(c, s.line, k('k'))
        fat = s.line & (rows <= -5); g = n4(ins & (rows <= -5)) & s.free & ~s.m & ~s.floor & (rows <= -5) & (rows >= q.TOP - 1); put(c, g | fat, k('e')); put(c, n4(g | fat) & s.free & ~s.m & ~g & ~s.floor, k('k'))      # padded top
    def turn(q, s):
        c, P, v = s.c, q.pal, s.v
        put(c, s.m, P['r']); put(c, s.m & s.near, P['a']); put(c, s.l & s.near, P['h']); put(c, s.r, P['d']); put(c, s.m & (v < 81), P['e']); put(c, s.m & s.near & ~s.l & ~s.r & (v > 81.5) & (v < 87) & (np.mod(np.floor(v), 2) == 0), P['l'])
        put(c, s.m & (v > 90.8), P['s']); put(c, s.line, P['k'])

# ================================================================ mafia
SUIT_ROWS = [['2a2a3a', '3d3d52', '1e1e2a', '141420', '0b0b12', '8f8fa6', '46465e', '12121b'],
             ['e9e2d0', 'fbf7ec', 'cfc5ad', '9c9179', '3a3326', '8b8068', 'fffdf6', 'b5aa91'],
             ['6b1626', '8a2438', '510e1b', '360811', '1c0307', 'c98a93', '9d3148', '2a060d']]
SUIT_V = swaps(*SUIT_ROWS)('Black', 'Cream', 'Burgundy')
SUIT = {k: hx(v) for k, v in zip(('a', 'hi', 'b', 'fold', 'out', 'pin', 'lap', 'lap2'), SUIT_ROWS[0])}
class Suit(Item):
    """pinstripe suit jacket: white shirt front, lapels with a red rose, pocket square, shirt cuffs"""
    slot, key, name = 'body', 'suit', 'Pinstripe suit'
    pal = {**SUIT, 'w1': hx('fbfaf5'), 'w2': hx('d6d7e0'), 'w3': hx('a5a8b8'), 'r1': hx('ff5a55'), 'r2': hx('c4141f'), 'r3': hx('74070f'), 'lf': hx('3d8a3a'), 'gd': hx('f0c23c')}
    variants = SUIT_V
    F = [(43.0, 41.0), (41.4, 47.2), (37.2, 52.6), (30.8, 56.0), (22.4, 56.4)]
    R = staticmethod(region([*F, (22, 61), (23.0, 67), (28.0, 70), (36, 72), (46, 71), (56, 69.8), (66, 68.4), (70.6, 63), (71.6, 54), (71.0, 47), (69.6, 42), (54, 40)]))
    LAP = [(35.4, 53.0), (31.8, 59.0), (29.2, 70.0)]                              # where the jacket opens on his chest
    ROSE = [".rrr.", "rRrdr", "rrdRr", "ldrrd", ".ll.."]
    def paint(self, c):
        F = curve(self.F)[::-1]; LAP = curve(self.LAP)
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0); T = np.full(U.shape, ix['a']); T[t < .12] = ix['hi']; T[t > .74] = ix['b']
            T[np.mod(np.floor(U - (V - 55) * .04), 4) == 0] = ix['pin']                                                  # pinstripes
            T[np.abs(seg_dist(U, V, [(48.0, 50), (47.0, 56), (48.0, 64)])) < .5] = ix['fold']; T[np.abs(seg_dist(U, V, [(55.6, 60.4), (63.4, 59.6)])) < .95] = ix['fold']      # arm seam, side pocket
            T[(np.abs(seg_dist(U, V, [(55.6, 59.6), (63.4, 58.8)])) < .5)] = ix['hi']
            L = seg_dist(U, V, LAP)
            if c.spin: L = np.where(U < 40, 4.6 - np.maximum(V - 56, 0) * .33 - np.abs(np.nan_to_num(c.Z)), -9)      # a V between the lapels
            front = L > 0; lap = (L <= 0) & (L > -3.6); T[lap] = ix['lap']; T[(L <= -3.6) & (L > -4.6)] = ix['lap2']; T[lap & (L < -2.6)] = ix['hi']
            T[lap & (np.abs(V - 59.8) < .6)] = ix['lap2']                                                                   # the notch
            T[front] = ix['w1']; T[front & ((t > .8) | (L < .9))] = ix['w2']; T[front & (np.mod(np.floor(V), 4) == 2) & (U < 27.4) & (U > 25.6)] = ix['w3']      # shirt and its buttons
            x0, y0 = 40.6, 57.0; p = (U >= x0) & (U < x0 + 6.4) & (V >= y0) & (V < y0 + 1.0); T[p] = ix['lap2']                    # breast pocket with a square
            h_ = V - (y0 - 4.4); s = (V < y0) & (U >= x0 + .2) & (U < x0 + 6.2) & ((np.abs(U - x0 - 1.8) < h_ * .75) | (np.abs(U - x0 - 4.4) < (h_ - 1) * .75)); T[s] = ix['w1']; T[s & (np.abs(U - x0 - 3.1) < .6)] = ix['w3']; T[s & (V > y0 - 1.1)] = ix['w2']
            d = np.abs(seg_dist(U, V, F)); T[d < 2.4] = ix['w1']; T[(d >= 1.4) & (d < 2.4)] = ix['w2']; T[(d >= 2.4) & (d < 5.2) & ~front] = ix['lap']; T[(d >= 5.2) & (d < 6.0) & ~front & (U > 36)] = ix['lap2']; T[(d >= 2.4) & (d < 3.2)] = ix['fold']
            r = 70.0 - np.maximum(V - 54, 0) * .2 - U; T[(r < 1.1)] = ix['b']
            return T
        cloth(c, self.R, tones, self.pal, hem='fold', puff=lambda U, V: np.abs(seg_dist(np.nan_to_num(U), np.nan_to_num(V), F)) < 1.6)
        def arm(dx, dy, near, ix, r): return np.where(r, ix['b'], np.where(np.mod(np.floor(dx + 40), 4) == 1, ix['pin'], ix['a'] if near else ix['b']))
        def armT(U, V, ix, r): return np.where(r, ix['b'], np.where(np.mod(np.floor(U), 4) == 0, ix['pin'], ix['a']))
        sleeves(c, self, arm, armT, cuff=(0, 'w1', 'w2'))
        if not c.spin and c.grav > 0:                                              # the rose in his buttonhole
            x, y = c.fwd([(34.4, 58.2)])[0]; P = self.pal; stamp(c, self.ROSE, {'r': P['r2'], 'R': P['r1'], 'd': P['r3'], 'l': P['lf']}, int(round(x)) - 2, int(round(y)) - 2)

class Fedora(Item):
    """felt fedora: pinched crown, silk band, brim dipped over his eyes"""
    slot, key, name = 'head', 'fedora', 'Fedora'
    pal = {**SUIT, 'w1': hx('fbfaf5'), 'w2': hx('c9cbd8'), 'fe': hx('d9202a'), 'fe2': hx('8e0c16')}
    variants = {k: (l, {**m, **({'fbfaf5': '3a2a20', 'c9cbd8': '20150e'} if k == 'cream' else {})}) for k, (l, m) in without(SUIT_V, *SUIT_ROWS[0][5:]).items()}
    G = {'side': (16.8, 25.0, 12.6, -.10), 'front': (17.5, 9.6, 14.4, 0.0), 'rear': (10.0, 8.2, 12.8, 0.0)}
    def paint(self, c):
        h = c.head; cx, cy, bw, sl = self.G[h.fam]; X, Y = h.X - cx, h.Y - cy; Y = Y - X * sl; ix = {n: i for i, n in enumerate(self.pal)}; room = hroom(c)
        # brim: a flat ellipse, turned up a little at the back
        lift = np.where(X > 0, (X / bw) ** 2 * 1.5, -(X / bw) ** 2 * .7) if h.fam == 'side' else (X / bw) ** 2 * 1.2; yb = Y + lift
        brim = (X / bw) ** 2 + (yb / 1.75) ** 2 < 1; hw = 7.4 if h.fam == 'side' else 7.0
        ht = 10.4; f = -Y / ht; half = hw - 1.5 * np.clip(f, 0, 1) ** 1.6
        dent = 1.9 * np.exp(-((X - (.8 if h.fam == 'side' else 0)) / 2.3) ** 2); crown = (Y < 0) & (Y > -ht + dent + .5 * (np.abs(X) / hw) ** 4 * 2) & (np.abs(X) < half)
        hole = (ears(h, (1,)) if h.fam == 'side' else ears(h)) & (yb < -1.2) & (~crown | (h.fam == 'side') & (X > hw - 2.2))
        T = np.full(X.shape, ix['a']); T[X < -half * .35] = ix['hi']; T[X > half * .5] = ix['b']
        T[crown & (np.abs(X - (.8 if h.fam == 'side' else 0)) < 1.0) & (Y < -ht + 4.6)] = ix['b']; T[crown & (np.abs(X + 3.6) < .7) & (Y < -ht + 5.4) & (Y > -ht + 2.4) & (h.fam != 'rear')] = ix['b']      # the pinch
        band = crown & (Y > -4.0) & (Y < -1.0); T[band] = ix['w1']; T[band & ((Y > -2.0) | (X > half * .55))] = ix['w2']
        hdraw(c, crown, T, self.pal, self.pal['out'], room & ~hole)
        if h.fam != 'rear':                                                       # a red feather in the band
            fx, a = (4.6, .5) if h.fam == 'side' else (4.4, .42); px, py = X - fx, Y + 2.6; px, py = px * math.cos(a) + py * math.sin(a), -px * math.sin(a) + py * math.cos(a)
            t = -py / 8.6; fe = (t > 0) & (t < 1) & (np.abs(px) < 1.35 * np.sqrt(np.clip(np.sin(t * math.pi * .86 + .3), 0, 1))); fr = room & ~hole if h.fam == 'side' else room; hdraw(c, fe, np.where(px > .2, ix['fe2'], ix['fe']), self.pal, self.pal['out'], fr)
        B = np.full(X.shape, ix['a']); B[yb < -.4] = ix['hi']; B[yb > .7] = ix['b']; B[(np.abs(X) < hw - .5) & (yb < -.3)] = ix['fold']
        hdraw(c, brim & ~hole, B, self.pal, self.pal['out'], room & ~hole)

class Tie(Scarf):
    """white shirt collar and a long silk tie that flies in the wind"""
    slot, key, name = 'neck', 'tie', 'Silk tie'
    pal = dict(hi=hx('ff6a62'), a=hx('d3202b'), b=hx('9d101c'), d=hx('6a0711'), out=hx('300307'), w1=hx('fcfbf6'), w2=hx('dadbe4'), w3=hx('a9acbb'), wo=hx('3b3d48'))
    variants = {'red': ('Red', {}), 'black': ('Black', {'ff6a62': '7b7b8c', 'd3202b': '33333f', '9d101c': '23232c', '6a0711': '17171e', '300307': '08080c'}),
                'gold': ('Gold', {'ff6a62': 'fff0a6', 'd3202b': 'ecbb3a', '9d101c': 'c08a1a', '6a0711': '855a0b', '300307': '3a2503'})}
    def paint(self, c):
        P = self.pal; strap(c, dict(hi=P['w1'], mid=P['w1'], lo=P['w2'], out=P['wo']))
        x, y, seen = neck_point(c, (27.4, 55.0) if not c.spin else (23.9, 54.8), 0.0)
        if not seen: return
        a = self.angles(c); g = c.grav; Q = [(x, y - .5 * g)]
        if c.name == 'fall_loop': a = [92 + 8 * math.sin(math.pi * c.f / 2 - k) + k * 12 for k in range(3)]                 # falling: it flies up over his shoulder
        if c.name == 'fall_start': a = [[40, 60, 70], [80, 100, 110]][min(c.f, 1)]
        if c.spin: a = [max(-26, min(26, q)) for q in a]
        for q, l in zip([a[0] * .6, a[1], a[2]], (4.6, 5.0, 4.6)): Q.append((Q[-1][0] + l * math.sin(math.radians(q)), Q[-1][1] + l * math.cos(math.radians(q)) * g))
        XX, YY = DR.XX + .5, DR.YY + .5; e = seg_dist(XX, YY, Q); D = np.abs(e); q = np.array(Q); dl = np.hypot(*np.diff(q, axis=0).T); s0 = np.r_[0, np.cumsum(dl)]
        al = np.full(e.shape, -9.0); best = np.full(e.shape, 1e9)
        for k in range(3):                                                         # how far along the tie each pixel lies
            v = q[k + 1] - q[k]; t = ((XX - q[k][0]) * v[0] + (YY - q[k][1]) * v[1]) / dl[k] ** 2; tc = np.clip(t, 0, 1); dd = np.hypot(XX - q[k][0] - tc * v[0], YY - q[k][1] - tc * v[1])
            m = dd < best - 1e-6; best = np.where(m, dd, best); al = np.where(m, s0[k] + (t if k == 2 else tc) * dl[k], al)
        L = s0[-1]; w = np.where(al < 2.4, 1.7, 1.2 + 1.2 * np.clip((al - 2.4) / (L - 5), 0, 1)); w = np.where(al > L - 2.4, 2.4 * (L + .3 - al) / 2.7, w)
        head = c.head.i if c.head else -9; room = ((c.own <= c.b) | (c.near & (c.kind == DR.K_UP)) | (c.near & c.ring)) & (c.own != head) & above_floor(c, DR.YY)
        m = room & (D < w) & (al > -.6) & (al < L + .3); put(c, n4(m) & ~m & room, P['out']); put(c, m, P['a'])
        st = m & (al > 3) & (np.mod(al + e * .9, 4.0) < 1.25); put(c, st, P['hi']); put(c, m & (e * g > .9), P['b']); put(c, st & (e * g > .9), P['a'])
        kn = m & (al < 2.0); put(c, kn, P['a']); put(c, m & (al >= 2.0) & (al < 3.0), P['d']); put(c, kn & (al < .8), P['hi'])

class TwoTone(Shoe):
    """polished two-tone shoes: dark toe and heel, white in the middle, thin laces"""
    slot, key, name = 'paws', 'twotone', 'Two-tone shoes'
    pal = {'k': hx('08070b'), 's': hx('17141a'), 'r': hx('221e28'), 'a': hx('35303e'), 'h': hx('77708a'), 'w1': hx('fdfcf7'), 'w2': hx('d9dae4'), 'w3': hx('a4a7b7'), 'sh': hx('e9e6f5')}
    variants = {'black': ('Black & white', {}), 'brown': ('Brown & cream', {'08070b': '1f0f05', '17141a': '3a1f0c', '221e28': '532d13', '35303e': '7a451f', '77708a': 'c28448', 'fdfcf7': 'fdf3da', 'd9dae4': 'e4d3ab', 'a4a7b7': 'b39f74', 'e9e6f5': 'ffd9a3'})}
    FAR = {'sh': 'h', 'h': 'a', 'a': 'r', 'r': 's', 'w1': 'w2', 'w2': 'w3'}; TOP = -1; TOPV = 84.0
    def style(q, s):
        c, k, rows, x, ins = s.c, s.k, s.rows, s.x, s.ins
        put(c, ins, k('w1')); put(c, s.right, k('w2')); put(c, ins & (rows == 5), k('w2'))
        toe = ins & (x < s.toe + 4.4 - np.maximum(4 - rows, 0) * .5) & (rows >= 2); heel = ins & (x > s.heel - 3.4) & (rows >= 1); put(c, toe | heel, k('a')); put(c, (toe | heel) & (rows == 5), k('r'))
        put(c, toe & (rows == 3), k('h')); put(c, toe & (rows == 3) & (x > s.toe + 1.2) & (x < s.toe + 2.6), k('sh'))
        mid = ins & ~toe & ~heel & (rows >= 1); put(c, mid & (n4(toe) | n4(heel)), k('w3')); put(c, ins & (rows == q.TOP), k('a')); put(c, mid & (rows <= 3) & (rows >= 1) & (np.mod(rows, 2) == 1) & (x < s.toe + 7.4) & (x > s.toe + 5.2), k('r'))
        put(c, ins & (rows >= 6), k('s')); put(c, s.line, k('k'))
    def turn(q, s):
        c, P, v = s.c, q.pal, s.v
        put(c, s.m, P['w2']); put(c, s.m & s.near, P['w1']); put(c, s.r, P['w3']); put(c, s.m & (v < 85), P['a']); put(c, s.m & (v > 88), P['r']); put(c, s.m & s.near & (v > 88), P['a']); put(c, s.l & s.near & (v > 88), P['h']); put(c, s.m & (v > 91), P['s']); put(c, s.line, P['k'])

# ================================================================ brainrot
class Banana(Item):
    """he is the banana: a peel suit, opened at his neck with the flaps folded back, a stem over his tail and a fruit sticker"""
    slot, key, name = 'body', 'banana', 'Banana peel'
    pal = dict(hi=hx('fff28a'), a=hx('ffd92b'), b=hx('eab30f'), d=hx('c08708'), fold=hx('8f6004'), out=hx('3a2502'), c1=hx('fffbe3'), c2=hx('f3e2ae'), c3=hx('d9c07c'), br=hx('6e4a1c'), br2=hx('49300f'), gn=hx('b9c23a'), s1=hx('2c6fe0'), s2=hx('174a9e'), sw=hx('f7fbff'))
    F = [(43.6, 41.0), (42.0, 47.4), (37.6, 53.0), (31.0, 56.6), (22.4, 57.0)]
    R = staticmethod(region([*F, (22, 61), (23.0, 67), (28.0, 70), (36, 72), (46, 71), (56, 69.6), (66, 68.4), (73, 67.0), (78.6, 62), (79, 56), (76, 51.4), (72, 47), (68.8, 42), (54, 40)]))
    FLAPS = [[(41.5, 47.4), (46.0, 42.6), (52.0, 39.6), (59.6, 39.8), (55.4, 43.8), (50.4, 47.4), (45.0, 50.6)],                      # up over his back
             [(41.6, 47.0), (46.0, 50.4), (53.0, 52.2), (61.4, 57.4), (53.0, 59.4), (45.0, 58.6), (37.6, 53.6)],                      # along his side
             [(38.2, 52.6), (43.4, 58.2), (47.4, 64.4), (48.6, 73.4), (41.6, 69.4), (35.0, 63.4), (30.6, 57.0)],
             [(30.4, 57.0), (24.6, 56.8), (20.2, 61.0), (18.8, 69.6), (23.6, 67.4), (28.4, 62.6)]]                     # down over his leg
    _f = [region(p) for p in FLAPS]
    STEM = staticmethod(region([(70.4, 50.2), (73.0, 46.2), (75.4, 40.6), (79.8, 41.8), (78.0, 47.6), (77.4, 53.6)]))
    LABEL = [".bbbb.", "bwbbwb", "bwwwwb", "bwbbwb", ".dddd."]
    def base(self, F):
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0); T = np.full(U.shape, ix['a']); T[t < .2] = ix['hi']; T[t > .66] = ix['b']; T[t > .88] = ix['d']
            for q in (.30, .64): T[np.abs(t - q - .03 * np.sin(U * .2)) < .035] = ix['b' if q < .5 else 'd']                          # the ridges along a banana
            sp = np.mod(np.floor(U) * 7 + np.floor(V) * 11 + np.floor(U / 5) * 3, 41); T[(sp == 0) & (U > 52)] = ix['br']; T[(sp == 7) & (U > 60)] = ix['d']      # freckles
            T[U > 72.6] = ix['gn']; T[(U > 72.6) & (t > .5)] = ix['b']
            i, j = np.floor(V - 57.2).astype(int), np.floor(U - 63.4).astype(int)
            for r, row in enumerate(self.LABEL):
                for k, ch in enumerate(row):
                    if ch != '.': T[(i == r) & (j == k)] = ix[{'b': 's1', 'w': 'sw', 'd': 's2'}[ch]]
            d = np.abs(seg_dist(U, V, F)); T[d < 3.0] = ix['c1']; T[(d < 3.0) & (np.mod(np.floor(U + V), 4) == 0)] = ix['c2']; T[(d >= 3.0) & (d < 4.0)] = ix['c3']      # the fruit at his neck
            return T
        return tones
    def paint(self, c):
        F = curve(self.F)[::-1]; cloth(c, self.R, self.base(F), self.pal, hem='fold', puff=lambda U, V: np.nan_to_num(U) < 72)
        if c.spin: return self.spin3(c)
        P = self.pal; near = np.hypot(c.U - 52, c.V - 55) < 39; own = {0: stiff(c, (45, 50), (59, 50)), 3: stiff(c, (28, 60), (38, 59))}
        room = ((c.own <= c.b) | (c.near & (np.isin(c.kind, [DR.K_UP, DR.K_THIGH, DR.K_LOW]) | c.ring))) & above_floor(c, DR.YY) & (c.own != (c.head.i if c.head else -9))
        U, V = stiff(c, (66, 54), (74.5, 55)); st = room & self.STEM(U, V) & (c.own <= c.b); put(c, n4(st) & ~st & room & (c.own <= c.b), P['out']); put(c, st, P['gn']); put(c, st & (U > 77), P['b']); put(c, st & (V < 44.6), P['br']); put(c, st & (V < 42.6), P['br2'])
        mid = [[(43.4, 47.4), (50.4, 44.0), (58.6, 40.4)], [(40.6, 50.8), (48.0, 54.8), (60.4, 57.2)], [(35.4, 55.6), (41.8, 63.6), (47.8, 72.2)], [(28.4, 58.0), (23.0, 62.4), (19.4, 69.0)]]
        chest = (c.own == c.b) & (U < 40)
        close = (c.own == c.b) | (c.near & (c.kind > 0))
        for _ in range(4): close |= n4(close)
        for _ in range(7): chest |= n4(chest)                                       # the flap down his chest stays at his chest
        for k in (0, 3, 2, 1):
            if k == 3 and (c.grav < 0 or len(c.layers[c.b].pts) == 16 or getattr(c.layers[c.b], 'lower', 0) > .55): continue
            U, V = own.get(k, (c.U, c.V)); m = room & self._f[k](U, V) & (chest if k == 3 else True if k == 0 else near & close); e = n4(m) & ~m & room; put(c, e, P['fold'] if k else P['out']); put(c, e & (c.own < c.b), P['out'])
            d = seg_dist(U, V, mid[k]); put(c, m, P['c1']); put(c, m & (d > .9), P['c2']); put(c, m & (np.abs(d) < .5), P['c3'])
            ed = m & n4(e); put(c, ed, P['a']); put(c, ed & (d > 0), P['b'])                                              # the peel's yellow edge
    def spin3(self, c):
        ix = {n: i for i, n in enumerate(self.pal)}; Pt, T = [], []; a, b = np.meshgrid(np.arange(0, 1.0001, .02), np.arange(-1, 1.0001, .05))
        def flap(root, tip, half, out_):
            """a pointed flap from root to tip (x, y, z), lifting off his body by out_ in the middle"""
            root, tip = np.array(root, float), np.array(tip, float); w = half * np.sqrt(np.clip(1 - a, 0, 1)) * (1 - .15 * a); c0 = root + (tip - root) * a[..., None]; lift = np.array(out_[1], float) * np.sin(a * math.pi * .75)[..., None] * out_[0]
            p = c0 + lift + np.array(out_[2], float) * (b * w)[..., None]; t = np.full(a.shape, ix['c1']); t[b > .3] = ix['c2']; t[np.abs(b) < .09] = ix['c3']; t[(np.abs(b) > .8) | (a > .93)] = ix['a']; Pt.append(p.reshape(-1, 3)); T.append(t.ravel())
        flap((42.5, 46.0, 0), (58, 41.0, 0), 5.0, (2.6, (0, -1, 0), (0, 0, 1)))
        flap((26.6, 57.4, 0), (19.6, 71, 0), 4.4, (1.8, (-1, 0, 0), (0, 0, 1)))
        for s in (1, -1): flap((40.5, 53, 8.2 * s), (60, 57, 9.6 * s), 4.2, (1.6, (0, 0, s), (-.25, 1, 0))); flap((35.0, 58, 7.6 * s), (47, 72, 9.4 * s), 4.2, (1.4, (0, 0, s), (-.8, .6, 0)))
        r = np.linspace(0, 2 * math.pi, 24, endpoint=False)
        for q in np.arange(0, 1.001, .03):
            x, y, w = 74.4 + 3.4 * q, 51.6 - 10.6 * q, 2.5 - .7 * q; Pt.append(np.stack([x + w * np.cos(r), np.full(r.shape, y), w * np.sin(r)], 1)); T.append(np.full(r.shape, ix['br2'] if q > .92 else ix['br'] if q > .74 else ix['gn']))
        cloud(c, np.concatenate(Pt), np.concatenate(T), self.pal, self.pal['out'], bias=2.0)

class Plunger(Item):
    """a plunger stuck on his head; the stick wobbles whenever he moves"""
    slot, key, name = 'head', 'plunger', 'Plunger'
    pal = dict(hi=hx('ff8d6b'), a=hx('dd4a2c'), b=hx('ad2f1a'), d=hx('77190d'), out=hx('2c0a05'), w1=hx('f4d49a'), w2=hx('dcae66'), w3=hx('ab7a37'), sh=hx('ffd2bf'))
    def paint(self, c):
        h = c.head; bx, by = BASE[h.fam]; ix = {n: i for i, n in enumerate(self.pal)}; X, Y = h.X - bx, h.Y - by; n = max(c.n, 1); osc = math.sin(2 * math.pi * c.f / n * max(1, round(n / c.fps * 2.6)))
        a = max(-.24, min(.24, c.sw * .42)) + osc * (.13 if c.name in HOT else .10 if c.name in QUICK else 0 if c.name in SLOW else .045 if 'walk' in c.name or 'carry' in c.name or 'trot' in c.name else .02)
        lean = -.09 if h.fam == 'side' else .07; a = a + lean
        if c.grav < 0 and h.fam == 'side': a = -1.15
        if h.fam == 'rear': a = -a
        room = hroom(c) & ~ears(h, (1,) if h.fam == 'side' else (0, 1))
        x, y = X * math.cos(a * .45) - Y * math.sin(a * .45), X * math.sin(a * .45) + Y * math.cos(a * .45)                    # the rubber gives less than the stick
        bend = a + (-Y - 6) * a * .012; u, v = X * np.cos(bend) - Y * np.sin(bend), X * np.sin(bend) + Y * np.cos(bend)
        stick = ((np.abs(u) < 1.4) & (v < -5) & (v > -20.5)) | ((np.abs(u) < 1.9) & (v < -18.2) & (v > -20.8)); T = np.full(X.shape, ix['w2']); T[u < -.45] = ix['w1']; T[u > .55] = ix['w3']; T[v < -19.4] = ix['w1']; T[(v < -17.4) & (v > -18.4)] = ix['w3']; T[(v > -8.6) & (np.abs(u) < 1.4)] = ix['w3']
        r2 = hroom(c); hdraw(c, stick, T, self.pal, self.pal['out'], r2 if h.fam != 'side' else room | (r2 & (Y < -9)))
        t = np.clip(-y / 7.4, 0, 1); half = 2.4 + 5.0 * np.sqrt(np.clip(1 - t ** 1.7, 0, 1)); cup = (y <= 0) & (y > -7.6) & (np.abs(x) < half); lip = (y > -1.7) & (y < 1.0) & (np.abs(x) < 8.2 - .5 * (y > 0))
        T = np.full(X.shape, ix['a']); s = x / half; T[s < -.35] = ix['hi']; T[s > .42] = ix['b']; T[s > .8] = ix['d']; T[(s > -.78) & (s < -.48) & (t > .25) & (t < .75)] = ix['sh']; T[(y > -2.7) & (y < -1.7)] = ix['d']
        T[lip] = ix['a']; T[lip & (x < -3)] = ix['hi']; T[lip & (y > -.2)] = ix['b']; T[lip & (y > -.2) & (x > 2)] = ix['d']
        hdraw(c, cup | lip, T, self.pal, self.pal['out'], room)

class SixSeven(Item):
    """giant 6 7 glasses, one digit for each eye"""
    slot, key, name = 'face', 'sixseven', '6 7 glasses'
    pal = dict(l1=hx('e9ff9a'), l2=hx('a6f52c'), l3=hx('6cc410'), p1=hx('ffb3e6'), p2=hx('ff4fc0'), p3=hx('c81f8e'), w=hx('fdfffa'), out=hx('1b0a26'), arm=hx('4a2a63'))
    variants = {'lime': ('Lime & pink', {}), 'cyan': ('Cyan & orange', {'e9ff9a': 'c4fbff', 'a6f52c': '2fdcf5', '6cc410': '1199bd', 'ffb3e6': 'ffd9a8', 'ff4fc0': 'ff9326', 'c81f8e': 'cc5c08'})}
    SIX = [".######", "##.....", "##.....", "######.", "##...##", "##...##", ".#####."]
    SEV = ["#######", "#....##", "....##.", "...##..", "..##...", "..##...", "..##..."]
    rev = False
    def paint(self, c):
        h = c.head; room = hroom(c); ix = {n: i for i, n in enumerate(self.pal)}
        if h.kind == 'rear': return
        if h.kind == 'back': m = (np.abs(h.Y - 30) < .9) & (h.X > 10.5) & (h.X < 22) & h.mask & ~ears(h, (1,)); hput(c, m & room, self.pal['arm']); return
        flip = h.flip ^ self.rev ^ (c.call in DR.MIRRORED); gap = 1 if h.fam == 'side' else 2; A, B = [np.array([[q == '#' for q in r] for r in D]) for D in (self.SIX, self.SEV)]
        M = np.concatenate([np.where(A, 1, 0), np.zeros((7, gap), int), np.where(B, 2, 0)], 1); hh, ww = M.shape
        x0, y0 = (6.8, 27.2) if h.fam == 'side' else (17.5 - ww / 2, 12.2)
        X = h.X - x0; X = ww - X if flip else X; i, j = np.floor(h.Y - y0).astype(int), np.floor(X).astype(int); ok = (i >= 0) & (i < hh) & (j >= 0) & (j < ww); m = np.zeros(ok.shape, int); m[ok] = M[i[ok], j[ok]]
        br = (i == 2) & (np.abs(h.X - x0 - ww / 2) < gap / 2 + .6) & (m == 0); T = np.where(m == 1, ix['l2'], ix['p2']); T[i <= 0] = np.where(m == 1, ix['l1'], ix['p1'])[i <= 0]; T[i >= 5] = np.where(m == 1, ix['l3'], ix['p3'])[i >= 5]
        T[(m > 0) & (np.mod(j * 3 + i * 5 + (c.f // 3) * 4, 19) == 0)] = ix['w']; T[br] = ix['arm']
        arm = (h.X > x0 + ww) & (h.X < 28) & (np.abs(h.Y - y0 - 1.5) < .8) & h.mask & (h.fam == 'side'); hput(c, arm & room, self.pal['arm'])
        hdraw(c, (m > 0) | br, T, self.pal, self.pal['out'], room)
class SixSevenR(SixSeven):
    key, rev = 'sixseven_r', True

class SocksSlides(Shoe):
    """white tube socks with stripes, in chunky pool slides"""
    slot, key, name = 'paws', 'slides', 'Socks and slides'
    pal = {'k': hx('17131f'), 'w1': hx('fdfdfb'), 'w2': hx('dcdfe8'), 'w3': hx('a9afc0'), 'r': hx('f03a4e'), 'r2': hx('b01f33'), 'g': hx('22b573'), 'g2': hx('147a4c'), 's1': hx('7db4ff'), 's2': hx('2f7bf0'), 's3': hx('1c50b0'), 's4': hx('123572')}
    variants = {'blue': ('Blue', {}), 'pink': ('Pink', {'7db4ff': 'ffc2e4', '2f7bf0': 'ff62b8', '1c50b0': 'c9348a', '123572': '7f1a55'})}
    FAR = {'w1': 'w2', 'w2': 'w3', 'r': 'r2', 'g': 'g2', 's1': 's2', 's2': 's3', 's3': 's4'}; TOP = -7; SIDE, BACK = 6.0, 3.0; TOPV = 78.0
    def style(q, s):
        c, k, rows, x, ins = s.c, s.k, s.rows, s.x, s.ins
        put(c, ins, k('w1')); put(c, s.right, k('w2')); put(c, ins & (rows >= 4) & (rows < 6), k('w2')); put(c, s.line, k('k'))
        put(c, ins & (rows == -6), k('r')); put(c, ins & (rows == -4), k('g')); put(c, ins & (rows == 0) & (x > s.heel - 5), k('w2'))
        strap_ = (ins | (s.line & (rows <= 3))) & (rows >= 1) & (rows <= 5) & (x > s.toe + 2.8 + (rows < 3)) & (x < s.toe + 8.4) & s.foot; put(c, strap_, k('s2')); put(c, strap_ & (rows <= 2), k('s1')); put(c, strap_ & (rows == 5), k('s3')); put(c, strap_ & (np.abs(rows - 3) < 1) & (np.abs(x - s.toe - 5.6) < 1.0), k('w1'))
        sole = s.m & (rows >= 6); put(c, sole, k('s3')); put(c, sole & (rows == 6), k('s2')); put(c, sole & (rows >= 8), k('k'))
        g = n4(sole) & s.free & ~s.m & ~s.floor & (rows >= 6); put(c, g, k('s3')); put(c, n4(g) & s.free & ~s.m & ~g & ~s.floor & (rows >= 5), k('k'))                      # the slide is a bit bigger than his foot
    def turn(q, s):
        c, P, v = s.c, q.pal, s.v
        put(c, s.m, P['w2']); put(c, s.m & s.near, P['w1']); put(c, s.r, P['w3']); put(c, s.m & (np.floor(v) == 79), P['r']); put(c, s.m & (np.floor(v) == 81), P['g']); put(c, s.m & (v > 87) & (v < 90), P['s2']); put(c, s.m & (v > 87) & (v < 88), P['s1']); put(c, s.m & (v >= 90), P['s3']); put(c, s.m & (v > 91.5), P['s4']); put(c, s.line, P['k'])

THIRD = [FieldJacket(), Helmet(), DogTags(), CombatBoots(), Suit(), Fedora(), Tie(), TwoTone(), Banana(), Plunger(), SixSeven(), SocksSlides()]
BYKEY.update({i.key: i for i in THIRD + [SixSevenR()]}); ITEMS.extend(THIRD)
SET = dict(military=['combatboots', 'fieldjacket', 'dogtags', 'helmet'], mafia=['twotone', 'suit', 'tie', 'fedora'], brainrot=['slides', 'banana', 'sixseven', 'plunger'])
