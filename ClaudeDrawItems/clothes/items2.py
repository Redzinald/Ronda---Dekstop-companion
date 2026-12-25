"""Ronda's second set of clothes: 5 funny, 5 cool, 2 New Year's sets, and a Santa outfit. Head and face items are painted in the head
picture's own coordinates (dress.Head), body items in standing coordinates like items.py."""
import math, numpy as np
import dress as DR
from items import *
from items import _sp
PAD, HP = DR.PAD, 96 + 2 * DR.PAD
padm = lambda m, v=False: np.pad(m, PAD, constant_values=v)

# see-through colours: painted as these stand-in colours, turned into the real RGBA when the layer is saved
KEYS = {}
def glass(rgba):
    k = (3, 233 + len(KEYS) % 20, 7 + len(KEYS) // 20); KEYS[k] = rgba; return k

def hput(c, m, col):
    """paint on the padded canvas: inside the frame on him, outside it as extra pixels"""
    if not m.any(): return
    i = m[PAD:-PAD, PAD:-PAD]; c.out[i] = (*col, 255)
    e = m.copy(); e[PAD:-PAD, PAD:-PAD] = False; c.extra[e] = (*col, 255)

def above_floor(c, y):
    """nothing goes through the floor (row 92, lower while the app lifts him; on his back the drawing is flipped, so it's row 43 from the other side)"""
    return y <= c.floor if c.grav > 0 else y >= 43
PY = np.mgrid[-PAD:H + PAD, -PAD:W + PAD][0]
def hroom(c):
    """where something on his head may be painted: everywhere, except over his body when that hides his head"""
    if c.head.i > c.b:
        held = np.isin(c.own, [i for i, L in enumerate(c.layers) if i > c.head.i and L.elbow])                  # his paw held up in front of his face
        return above_floor(c, PY) & ~padm(held)
    return padm((c.own <= c.head.i), True) & above_floor(c, PY)

EARS = {'side': [[(5, 17), (9.2, 17.2), (12.2, 20), (14.6, 22.6), (13.4, 24.6), (10.6, 26.4), (7.6, 26.4), (5.2, 21)],
                 [(23.6, 16), (29, 16), (29, 27), (27, 30), (24.4, 29.8), (22.6, 25.6), (20.4, 25), (19.6, 22.6), (21.2, 20.6)]],
        'front': [[(6, -1), (14, -1), (17, 5), (14, 8), (6.5, 9.5)], [(28.5, -1), (21, -1), (18, 5), (21, 8), (28.5, 9.5)]],
        'rear': [[(-1, -1), (4, -1), (6.5, 6), (3, 8), (-1, 8)], [(21, -1), (16, -1), (13.5, 6), (17, 8), (21, 8)]]}
_ear = {k: [region([(x + 20, y + 20) for x, y in p], smooth=False) for p in v] for k, v in EARS.items()}
def ears(h, which=(0, 1)):
    m = np.zeros((HP, HP), bool)
    for w in which: m |= _ear[h.fam][w](h.X + 20, h.Y + 20)
    return m & h.mask

BASE = {'side': (17.0, 24.6), 'front': (17.5, 9.8), 'rear': (10.0, 7.8)}      # where a hat stands on his skull

def hdraw(c, fill, tone, pal, out, room=None, line=True):
    """fill the mask with palette names from the tone array, then a dark outline round it"""
    r = hroom(c) if room is None else room; m = fill & r
    names = list(pal)
    for i, n in enumerate(names): hput(c, m & (tone == i), pal[n])
    if line: hput(c, n4(m) & ~m & r, out)
    return m

# ================================================================ funny
class RainBoots(Boots):
    """oversized yellow rain boots"""
    slot, key, name = 'paws', 'rainboots', 'Rain boots'
    pal = {'k': hx('3b2703'), 's': hx('8a5a08'), 'd': hx('b97f0a'), 'r': hx('e6ab12'), 'a': hx('ffd326'), 'h': hx('fff08c'), 'w': hx('fffbe0')}
    def one(self, c, L, i, p):
        x, y = DR.paw_local(p); nm, near = p['name'], i > c.b
        if nm == 'FPAW_BIG': toe, heel, ank = 0.0, 12.4, 4.6
        elif nm == 'FPAW_SM': y = y + 1; toe, heel, ank = 0.0, 11.8, 4.0
        else: y = y - 7 + (9 if nm == 'HPAW' else 0); toe, heel, ank = 0.0, 11.0, 2.2
        rows = np.floor(y).astype(int); leg = None
        if nm.startswith('FPAW') and getattr(L, 'shin', None) is not None:
            k0 = np.argmin((x - (ank + 3.2)) ** 2 + (y - 2) ** 2); a0 = np.array([k0 % W + .5, k0 // W + .5])
            d = L.shin - a0; d = d / (np.hypot(*d) or 1); al = (DR.XX + .5 - a0[0]) * d[0] + (DR.YY + .5 - a0[1]) * d[1]
            leg = ~(L.fixed & (L.kind == DR.K_PAW)) & (al > 0)
            rows = np.where(leg, np.floor(2 - al).astype(int), rows)
            side = np.abs((DR.XX + .5 - a0[0]) * d[1] - (DR.YY + .5 - a0[1]) * d[0]) < 6.5
        full = L.mask | (c.ring & (c.own == i))
        area = (rows >= -5) & (rows <= 9) & (x > toe - 3) & (x < heel + 2.6)
        if nm != 'HMETA': area &= (rows >= 2) | (x > ank - 3.2) | bool(L.elbow)
        else: area &= rows <= 3
        if leg is not None: area = np.where(leg, (rows >= -5) & side, area)
        foot = area & full & (c.own == i)
        free = (c.own < 0) | ((c.own < i) & (c.own <= c.b)) if near else (c.own < 0)
        floor = np.zeros_like(foot); floor[c.floor + 1:] = True
        g1 = n4(foot) & free & ~foot & ~floor & (rows >= -5)                 # a pixel bigger all round
        toes = (x > toe - 2.6) & (x < toe + 2.5) & (rows >= 3 - (x > toe - 1.4)) & (rows <= 6) & (nm != 'HMETA') & free & ~floor     # a big round toe
        big = foot | g1 | toes
        line = n4(big) & free & ~big & ~floor
        k = (lambda n: self.pal[n]) if near else (lambda n: self.pal[{'w': 'h', 'h': 'a', 'a': 'r', 'r': 'd', 'd': 's'}.get(n, n)])
        put(c, big, k('a'))
        lft, rgt = big & ~np.roll(big, 1, 1), big & ~np.roll(big, -1, 1)
        put(c, np.roll(lft, 1, 1) & big, k('h')); put(c, rgt | (np.roll(rgt, -1, 1) & big), k('r'))
        put(c, big & (rows == 5), k('r'))
        put(c, big & (rows <= -4), k('r')); put(c, big & (rows == -4) & ~rgt, k('h'))              # rolled top edge
        put(c, big & (rows >= 6), k('d')); put(c, big & (rows >= 7), k('s'))                       # sole
        put(c, big & (rows == 2) & (x > toe + 1.4) & (x < toe + 3.6), k('w'))                       # shine on the toe
        put(c, line, k('k'))
        bot = big & ~np.roll(big, -1, 0); put(c, bot & (rows >= 6), k('k'))
    def spin(self, c):
        v = np.nan_to_num(c.V, nan=0); m = (c.own == c.b) & (c.part >= 1) & (c.part <= 4) & (v > 80.5) & ~c.ring
        near = np.nan_to_num(c.zb, nan=0) > -3; free = c.own < 0; P = self.pal
        g = c.ring & (c.own == c.b) & n4(m); g[c.floor + 1:] = False
        big = m | g
        put(c, big, P['r']); put(c, big & near, P['a'])
        put(c, big & near & ~np.roll(big, 1, 1), P['h']); put(c, big & ~np.roll(big, -1, 1), P['r'])
        put(c, m & (v < 82), P['h']); put(c, m & (v > 89.5), P['d']); put(c, m & (v > 91), P['s'])
        l = n4(big) & free; l[c.floor + 1:] = False; put(c, l, P['k'])

def frame_of(c, a, b, t, u):
    """a stiff frame laid on his body: local x runs from rest point a to b, local y from t (top) to u (bottom)"""
    A, B, T, U = c.fwd([a, b, t, u]); ex = B - A; L = np.hypot(*ex); ex = ex / L
    if len(c.layers[c.b].pts) == 29: P = c.layers[c.b].pts; d = np.array(P[11]) - np.array(P[5]); d = d / np.hypot(*d); ex = d * .8 + ex * .2; ex = ex / np.hypot(*ex)      # the gallop: along his back
    ey = np.array([-ex[1], ex[0]])
    if np.dot(U - T, ey) < 0: ey = -ey
    sx = L / math.hypot(b[0] - a[0], b[1] - a[1]); sy = abs(np.dot(U - T, ey)) / math.hypot(u[0] - t[0], u[1] - t[1])
    return (A + B) / 2, ex, ey, min(1.06, max(.92, sx)), min(1.04, max(.74, sy))

def cloud(c, pts, tone, pal, out, bias=0.0):
    """3-D points (rest x, y, z) for the spinning frames, with their own depth, in front of or behind his body"""
    import turn3d as T
    yaw, curl, dy = c.yaw
    q = np.concatenate([pts, np.zeros((len(pts), 2))], 1); u, v, d = T.project(q, yaw, curl, dy)
    x, y = np.floor(np.round(u, 4)).astype(int), np.floor(np.round(v, 4)).astype(int)
    ok = (x >= 0) & (x < W) & (y >= 0) & (y < min(H, c.floor + 1)); x, y, d, tone = x[ok], y[ok], d[ok], tone[ok]
    o = np.argsort(np.round(d, 4), kind='stable'); zb = np.full((H, W), -1e9); tn = np.full((H, W), -1)
    zb[y[o], x[o]] = d[o]; tn[y[o], x[o]] = tone[o]
    head = c.head.i if c.head else -9
    room = (c.own < 0) | (c.own == c.b) | ((c.own == head) & (head < c.b))
    bz = np.where((c.own == c.b) & ~c.ring, c.zb, -1e9)
    m = (tn >= 0) & room & (zb + bias >= bz)
    names = list(pal); P = np.array([(*pal[n], 255) for n in names], np.uint8); c.out[m] = P[tn[m]]; c.layers[c.b].edge[m] = False      # his own edge lines stay under it
    e = n4(m) & ~m & room & ((c.own < 0) | c.ring); c.out[e] = (*out, 255)
    return m, tn

class Box(Item):
    """cardboard box armour: a stiff box with tape, this-way-up arrows, flaps and leg cut-outs"""
    slot, key, name = 'body', 'box', 'Cardboard box'
    pal = dict(hi=hx('e3b981'), a=hx('c9965a'), b=hx('b07f46'), d=hx('8d6232'), ln=hx('6b4722'), out=hx('2f1c0a'), tp=hx('ecd9ae'), tp2=hx('d8bf8a'), ink=hx('5a3a1c'), fl=hx('d6a86c'))
    X0, X1, Y0, Y1 = -20.5, 20.5, -14.2, 11.6                                 # round the point (50.5, 56.5)
    ARROW = ["..#..", ".###.", "#####", "..#..", "..#..", "..#.."]
    def face(self, bx, by):
        """palette name index of a point on the near side"""
        ix = {n: i for i, n in enumerate(self.pal)}; T = np.full(bx.shape, ix['a'])
        T[by > 6.5] = ix['b']; T[by < self.Y0 + 2.2] = ix['hi']; T[bx > 18.4] = ix['b']
        T[np.abs(bx - 0.5) < 2.1] = ix['tp']; T[(np.abs(bx - 0.5) < 2.1) & (np.mod(by, 5) < 1)] = ix['tp2']
        T[(np.mod(bx * 1.0 + 40, 9) < .8) & (by > 2) & (np.abs(bx - .5) > 3)] = ix['b']                      # corrugation
        for ox in (-12.6, 7.2):
            i, j = np.floor(by + 9).astype(int), np.floor(bx - ox).astype(int)
            for r, row in enumerate(self.ARROW):
                for k, ch in enumerate(row):
                    if ch == '#': T[(i == r) & (j == k)] = ix['ink']
        i = np.floor(by + 1.6).astype(int)
        for ox in (-13, 6.8): T[(i == 0) & (bx > ox) & (bx < ox + 6)] = ix['ink']
        return T
    def paint(self, c):
        if c.spin: return self.spin(c)
        C, ex, ey, sx, sy = frame_of(c, (38, 56.5), (63, 56.5), (50, 48), (50, 65))
        dx, dy = DR.XX + .5 - C[0], DR.YY + .5 - C[1]
        bx, by = (dx * ex[0] + dy * ex[1]) / sx, (dx * ey[0] + dy * ey[1]) / sy
        head = c.head.i if c.head else 99
        back = (c.own == c.b) & (np.abs(bx) < 15)
        if DR.GRAV > 0 and back.any(): by = by + max(0, self.Y0 + .4 - by[back].min())      # the box rides up on his back
        legs = np.isin(c.kind, [DR.K_LOW, DR.K_PAW, DR.K_HIND]) & c.near
        room = (c.own != head) & ~legs & above_floor(c, DR.YY)
        cut = (((bx + 11.6) / 5.8) ** 2 + ((by - 13) / 8.4) ** 2 < 1) | (((bx - 18.6) / 6.2) ** 2 + ((by - 13.4) / 9.4) ** 2 < 1)
        m = room & (bx >= self.X0) & (bx <= self.X1) & (by >= self.Y0) & (by <= self.Y1) & ~cut
        P = np.array([(*v, 255) for v in self.pal.values()], np.uint8)
        # two open flaps on top
        t = self.Y0 - by
        fa = room & (t > 0) & (t < 4.4) & (np.abs(bx + 20.5 + t * .9) < 1.25); fb = room & (t > 0) & (t < 4.4) & (np.abs(bx - 20.0 - t * .9) < 1.25)
        c.out[m] = P[self.face(bx, by)[m]]
        put(c, fa | fb, self.pal['fl'])
        al = m | fa | fb; e = n4(al) & ~al & room; put(c, e & ~cut, self.pal['out'])
        put(c, m & n4(cut & ~al & room), self.pal['ln'])
    def spin(self, c):
        ix = {n: i for i, n in enumerate(self.pal)}; g = np.arange
        cx, cy, zw = 50.5, 56.5, 10.5; s = .3; P, T = [], []
        def add(x, y, z, t):
            x, y, z, t = np.broadcast_arrays(x, y, z, t); P.append(np.stack([x.ravel() + cx, y.ravel() + cy, z.ravel()], 1)); T.append(t.ravel())
        bx, by = np.meshgrid(g(self.X0, self.X1, s), g(self.Y0, self.Y1, s)); f = self.face(bx, by)
        cut = (((bx + 11.6) / 5.8) ** 2 + ((by - 13) / 8.4) ** 2 < 1) | (((bx - 18.6) / 6.2) ** 2 + ((by - 13.4) / 9.4) ** 2 < 1)
        for z in (zw, -zw): add(bx[~cut], by[~cut], z, f[~cut])
        z, by = np.meshgrid(g(-zw, zw, s), g(self.Y0, self.Y1, s))
        hole = (z / 6.5) ** 2 + ((by + 9) / 7) ** 2 < 1
        for x in (self.X0, self.X1):
            t = np.where(np.abs(z) < 1.8, ix['tp'], np.where(by > 5, ix['d'], ix['b'])); k = ~hole; add(np.full(k.sum(), x), by[k], z[k], t[k])
        bx, z = np.meshgrid(g(self.X0 + 9, self.X1, s), g(-zw, zw, s)); add(bx, self.Y0, z, np.where(np.abs(z) < 2, ix['tp'], ix['hi']))
        for x in (self.X0, self.X1):
            for zz in (-zw, zw):
                y = g(self.Y0, self.Y1, s); add(x, y, zz, ix['ln'])
        cloud(c, np.concatenate(P), np.concatenate(T), self.pal, self.pal['out'], bias=2.0)

class Cone(Item):
    """cone of shame: a see-through plastic cone that wobbles when he moves his head"""
    slot, key, name = 'head', 'cone', 'Cone of shame'
    pal = dict(wall=glass((228, 238, 246, 84)), inn=glass((206, 221, 233, 120)), lite=glass((255, 255, 255, 165)), rim=glass((250, 253, 255, 240)),
               edge=glass((138, 158, 174, 235)), snap=glass((86, 124, 160, 240)))
    def paint(self, c):
        h = c.head; psi = math.radians({'side': 13.0, 'back': -35.0}.get(h.kind, h.psi))
        if h.kind == 'st': psi = math.radians(13 + 70 * h.k)
        N = {'side': (26.0, 35.0), 'front': (17.5 + 10 * math.cos(psi), 18.5), 'rear': (10.0, 14.0)}[h.fam]
        fid = c.name in ('ear_flick', 'glance', 'head_tilt', 'yawn', 'sniff')
        a = max(-.13, min(.13, c.sw * (.34 if fid else .16)))
        if c.name == 'ear_flick': a = [0, .09, -.07, 0][c.f % 4]
        elif fid: a = max(-.13, min(.13, a + .075 * math.sin(c.f * math.pi * .9) * (0 < c.f < c.n - 1)))    # it knocks about in a fidget
        X, Y = h.X - N[0], h.Y - N[1]; X, Y = X * math.cos(a) + Y * math.sin(a), -X * math.sin(a) + Y * math.cos(a)
        L, r0, r1 = 25.0, 9.0, 18.0; cs, sn = math.cos(psi), abs(math.sin(psi)); face = psi > 0
        cx = -L * cs                                                           # rim centre
        w0, w1 = max(r0 * sn, .6), max(r1 * sn, .6)
        rim = (((X - cx) / w1) ** 2 + (Y / r1) ** 2) < 1
        nk = ((X / w0) ** 2 + (Y / r0) ** 2) < 1
        t = np.clip(-X / max(L * cs, 1e-3), 0, 1); half = r0 + (r1 - r0) * t
        body = (np.abs(Y) < half) & (X <= 0) & (X >= cx) if cs > .1 else np.zeros_like(rim)
        hull = rim | nk | body
        room = hroom(c); dog = h.mask
        if not face: near = hull                                              # from behind: all wall
        else: near = hull & ~rim
        ins = rim & face & ~dog
        fur = padm((c.own >= 0) & (c.own != h.i) & (c.own > c.b), False)       # a front leg in front of it stays clear
        ok = room & ~fur
        put_ = lambda m, n: hput(c, m & ok, self.pal[n])
        put_(near, 'wall'); put_(ins, 'inn')
        if cs > .1:
            for q, n in ((-.52, 'lite'), (.62, 'snap')):                      # a shine line, and the snaps along the seam
                ln = near & (np.abs(Y - q * half) < .55) & (t > .12) & (t < .92)
                put_(ln if n == 'lite' else ln & (np.mod(X, 6) < 1.6), n)
        ed = n4(~hull) & hull; put_(ed, 'edge')
        rl = rim & n4(~rim); put_(rl, 'rim')

class Hotdog(Item):
    """hot dog costume: a sausage along his back in a bun, with a line of mustard"""
    slot, key, name = 'body', 'hotdog', 'Hot dog'
    pal = dict(bh=hx('f8d79a'), b1=hx('e6ab58'), b2=hx('cd8936'), b3=hx('a4631f'), cr=hx('fdeecb'), sh=hx('e8805c'), s1=hx('c24a2c'), s2=hx('96311d'), s3=hx('6d1f14'),
               m1=hx('ffd91e'), m2=hx('e0a400'), out=hx('35130a'))
    AX = curve([(36.6, 44.6), (43, 45.9), (52, 45.7), (62, 46.0), (70, 48.6), (77.4, 54.0)], 10)
    BN = curve([(35.0, 55.6), (43, 57.2), (54, 57.4), (64, 57.3), (71.4, 57.6)], 10)
    def paint(self, c):
        if c.spin: return self.spin(c)
        ix = {n: i for i, n in enumerate(self.pal)}; U, V = c.U, c.V
        room = (c.own <= c.b) | (c.near & (np.isin(c.kind, [DR.K_UP, DR.K_THIGH]) | (c.ring & (V < 64.5))))
        room &= above_floor(c, DR.YY)
        d = seg_dist(U, V, self.AX); e = seg_dist(U, V, self.BN)
        near = np.hypot(U - 55, V - 53) < 34                                  # no far-off echoes of the warp
        far = room & near & (np.abs(seg_dist(U, V + 3.4, self.AX)) < 4.0) & (U > 39) & (U < 72)       # the bun half behind
        sau = room & near & (np.abs(d) < 4.5); bun = room & near & (np.abs(e) < 7.0)
        T = np.full(U.shape, -1); T[far] = ix['b2']; T[far & (np.abs(seg_dist(U, V + 3.4, self.AX)) > 2.4)] = ix['bh']
        T[sau] = ix['s1']; T[sau & (d < -2.0)] = ix['sh']; T[sau & (d > 1.6)] = ix['s2']
        along = U
        wave = 1.5 * np.sin(along * 2 * math.pi / 7.2)
        mu = sau & (np.abs(d + .6 - wave) < 1.0) & (U > 38.5) & (U < 74); T[mu] = ix['m1']; T[mu & (d + .6 - wave > .45)] = ix['m2']
        T[bun] = ix['b1']; T[bun & (e < -2.6)] = ix['bh']; T[bun & (e < -5.4)] = ix['cr']; T[bun & (e > 2.6)] = ix['b2']; T[bun & (e > 5.2)] = ix['b3']
        T[bun & (e > -2) & (e < 2.4) & (np.mod(np.floor(U) * 7 + np.floor(V) * 13, 23) == 0)] = ix['bh']                  # sesame
        m = T >= 0; P = np.array([(*v, 255) for v in self.pal.values()], np.uint8); c.out[m] = P[T[m]]
        put(c, sau & ~bun & n4(bun), self.pal['s3']); put(c, far & ~sau & n4(sau), self.pal['b3'])
        put(c, n4(m) & ~m & room, self.pal['out'])
    def spin(self, c):
        ix = {n: i for i, n in enumerate(self.pal)}; P, T = [], []
        a = np.linspace(0, 2 * math.pi, 90, endpoint=False)
        def tube(path, z0, ry, rz, tone):
            Q = np.array(path); s = np.r_[0, np.cumsum(np.hypot(*np.diff(Q, axis=0).T))]; q = np.arange(0, s[-1], .3)
            x, y = np.interp(q, s, Q[:, 0]), np.interp(q, s, Q[:, 1]); k = np.sqrt(np.clip(1 - np.maximum(0, 1 - np.minimum(q, s[-1] - q) / ry) ** 2, .02, 1))
            for A in a:
                P.append(np.stack([x, y - ry * k * math.cos(A), z0 + rz * k * math.sin(A)], 1)); T.append(tone(x, A))
        up = lambda A: math.cos(A)
        def saus(x, A):
            t = np.full(x.shape, ix['sh'] if up(A) > .75 else ix['s1'] if up(A) > -.1 else ix['s2'])
            ang = (A + math.pi) % (2 * math.pi) - math.pi; t[np.abs(ang - .5 * np.sin(x * 2 * math.pi / 7.2)) < .26] = ix['m1']; return t
        bun = lambda x, A: np.full(x.shape, ix['cr'] if up(A) > .86 else ix['bh'] if up(A) > .45 else ix['b1'] if up(A) > -.35 else ix['b2'] if up(A) > -.8 else ix['b3'])
        tube(self.AX, 0, 5.4, 9.0, saus)
        for z in (8.0, -8.0): tube(self.BN, z, 7.4, 6.4, bun)
        cloud(c, np.concatenate(P), np.concatenate(T), self.pal, self.pal['out'], bias=3.0)

HOT = {'pick_up', 'dragged_loop', 'dragged_blink', 'regrab', 'fall_start', 'fall_loop'}                                  # in the air: full speed
QUICK = {'start_run', 'run_loop', 'stop_run', 'catch_high', 'catch_mid', 'catch_low', 'jump_forward', 'happy_spin', 'happy_spin_bark', 'happy_spin_hop', 'land', 'trick_flip'}
# the wall backflip, frames 5-28: which way loose cloth trails (0 = down, + = toward his tail when he stands, 180 = up), from how his
# neck moves; its further parts follow a frame later each. Frames 0-4 are the gallop's
FLIP_WIND = [55, 35, 36, 40, 36, 18, 0, 4, -55, -65, -76, -106, 181, 113, 85, 95, 130, 155, 100, 35, -16, 12, -6, 3]
def flip_wind(f): return [62 if f - k < 5 else FLIP_WIND[f - k - 5] for k in range(3)] if f - 5 < len(FLIP_WIND) else None
SLOW = {'rest_loop', 'doze_off', 'sleep_loop', 'sleep_dream'}
class Propeller(Item):
    """a many-coloured beanie with a propeller: lazy when he stands, a blur when he's dragged"""
    slot, key, name = 'head', 'propeller', 'Propeller hat'
    pal = dict(r=hx('e5383b'), r2=hx('a51f2b'), y=hx('ffcf33'), y2=hx('d99b12'), b=hx('2f7de1'), b2=hx('1d4f9e'), g=hx('37b24d'), g2=hx('217a34'), hi=hx('fff3d1'),
               out=hx('1a1023'), st=hx('c7ccd4'), blur=glass((255, 244, 200, 170)))
    def paint(self, c):
        h = c.head; bx, by = BASE[h.fam]; X, Y = h.X - bx, h.Y - by; ix = {n: i for i, n in enumerate(self.pal)}
        rx, ry = 7.2, 7.6; q = (X / rx) ** 2 + (Y / ry) ** 2
        dome = (q < 1) & (Y < .6)
        turn = h.psi / 90.0
        s = X / np.maximum(rx * np.sqrt(np.clip(1 - (Y / ry) ** 2, .02, 1)), .5)                                          # -1..1 across the dome
        g = np.floor((np.arcsin(np.clip(s, -.999, .999)) / math.pi + .5) * 4 + turn * 2 + 8).astype(int) % 4
        T = np.choose(g, [ix['r'], ix['y'], ix['b'], ix['g']]); D = np.choose(g, [ix['r2'], ix['y2'], ix['b2'], ix['g2']])
        T = np.where((s > .55) | (Y > -1.2), D, T); T[(q > .3) & (q < .62) & (X < -1.5) & (Y < -3)] = ix['hi']
        brim = (Y > -1.4) & (Y < .9) & (X < -5.2) & (X > -10.4) if h.fam == 'side' and h.kind != 'back' else (Y > -.6) & (Y < 1.6) & (np.abs(X) < 6) & (h.fam == 'front')
        T[brim] = ix['b']; T[brim & (Y > .1)] = ix['b2']
        ear = ears(h, (1,) if h.fam == 'side' else (0, 1))
        room = hroom(c) & ~ear
        hdraw(c, dome | brim, T, self.pal, self.pal['out'], room)
        # propeller
        room = hroom(c); top = -ry - 2.4
        stem = (np.abs(X) < .8) & (Y > top) & (Y < -ry + .6)
        rate = 3.4 if c.name in HOT else 2.2 if c.name in QUICK else .25 if c.name in SLOW else 1.0 if 'walk' in c.name or 'carry' in c.name else .67
        turns = max(1, round(rate * c.n / c.fps)) if c.n > 6 or c.name in HOT else rate * c.n / c.fps
        ph = 2 * math.pi * turns * c.f / c.n + .35; w = math.cos(ph); half = 7.6; fast = c.name in HOT or (c.name in QUICK and c.name != 'land')
        if fast:
            bl = ((X / (half + .6)) ** 2 + ((Y - top) / 1.9) ** 2 < 1) & ~((np.abs(X) < 1)); hput(c, bl & room, self.pal['blur']); w = math.copysign(max(abs(w), .72), w)
        lw = half * abs(w)
        bl = (np.abs(Y - top - .1) < 1.05) & (np.abs(X) < max(lw, 1.0))
        a, b = ('r', 'y') if w > 0 else ('y', 'r'); T = np.where(X < 0, ix[a], ix[b])
        T = np.where((Y - top > .1), np.where(X < 0, ix[a + '2'], ix[b + '2']), T); T[np.abs(X) < 1] = ix['st']
        hdraw(c, bl | stem, np.where(stem & ~bl, ix['st'], T), self.pal, self.pal['out'], room, line=not fast)
        if fast: hput(c, n4(bl) & ~bl & room & (Y > top), self.pal['out'])

# ================================================================ cool
def neckband(c, half):
    """distance to the collar line (negative = toward his head) and a running number along it"""
    if c.spin:
        d = ((c.U - 24.5) * 8.6 + (c.V - 53.2) * 15) / 17.3
        ok = (c.part == 0) & (c.U < 46) & (c.V < 62) & (c.own == c.b) & ~c.ring
        return np.where(ok, d, 99), np.nan_to_num(c.Z) * 1.0 + np.nan_to_num(c.U)
    pts = neck_pts(c); X = seg_dist(DR.XX + .5, DR.YY + .5, pts); X = np.where(np.abs(X) < half + 4, X, 99)
    P = np.array(pts); s = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]
    k = ((DR.XX[..., None] + .5 - P[:, 0]) ** 2 + (DR.YY[..., None] + .5 - P[:, 1]) ** 2).argmin(-1)
    return X, s[k]

def soft(c, G, T, pal, out, puff=None, hem=None):
    """paint cloth pixels G (tone numbers T), his outline along them, and puff the outline out by a pixel"""
    P = np.array([(*v, 255) for v in pal.values()], np.uint8); c.out[G] = P[T[G]]
    if hem: put(c, G & n4((c.own >= c.b) & ~G & ~c.ring & (c.own != (c.head.i if c.head else -9))), pal[hem])
    rim = (c.own == c.b) & c.ring & n4(G); put(c, rim, pal[out])
    if puff is not None:
        pf = rim & puff; c.out[pf] = P[T[pf]]; put(c, n4(pf) & (c.own < c.b) & ~rim, pal[out])

NEAR_OK = lambda c: ((c.own == c.b) & ~c.ring & ((c.part == 0) if c.spin else True)) | (c.near & (c.kind == DR.K_UP))

class Bandana(Item):
    """red working-dog bandana with a little white print, knotted at the back"""
    slot, key, name = 'neck', 'bandana', 'Red bandana'
    pal = dict(hi=hx('f0524f'), a=hx('cf2027'), b=hx('a1141d'), hem=hx('6d0b14'), w=hx('fbeee6'), out=hx('32050a'))
    TRI = staticmethod(region([(22.6, 52.8), (27, 52.4), (33, 50.4), (39.6, 45.8), (37.6, 52.4), (33.6, 59.2), (29.4, 65.2), (26.2, 61.8), (23.4, 57.4)], smooth=False))
    KNOT = ["kk.kk", "kakak", ".kbk.", "kak..", "kk..."]
    def paint(self, c):
        ix = {n: i for i, n in enumerate(self.pal)}; X, s = neckband(c, 2)
        U, V = np.nan_to_num(c.U, nan=99), np.nan_to_num(c.V, nan=99)
        if c.spin:
            z = np.nan_to_num(c.Z); lat = np.where(U < 31, np.abs(z), np.abs(z) + (U - 31) * .9)
            tri = (X > -1.5) & (X < 11.5 - lat * 1.05) & (U < 40)
        elif len(c.layers[c.b].pts) == 25 and getattr(c.layers[c.b], 'lower', 0) < .3: tri = self.TRI(U, V)
        else:
            k = s / max(s[np.abs(X) < 3].max() if (np.abs(X) < 3).any() else 1, 1)                                            # stretched neck: hang it from the strap
            tri = (X > 0) & (X < 9.5 * (1 - np.abs(k - .42) / .5))
        G = NEAR_OK(c) & ((np.abs(X) <= 1.6) | tri); T = np.full(U.shape, ix['a'])
        T[(X > 3) & (np.mod(np.floor(s), 6) > 3)] = ix['b']; T[X < -.4] = ix['hi']; T[(X >= .9) & (X < 1.9)] = ix['b']
        A_ = np.nan_to_num(c.Z) if c.spin else U
        dots = (X > 2.4) & (np.mod(np.floor(A_) + 2 * np.floor(V), 5) == 0) & (np.mod(np.floor(V), 2) == 0); T[dots] = ix['w']
        soft(c, G, T, self.pal, 'out', hem='hem')
        put(c, G & (np.abs(X) <= 1.6) & (X < -.4), self.pal['hi'])
        if not c.spin and c.grav > 0:
            x, y = neck_pts(c)[-1]; stamp(c, self.KNOT, {'k': self.pal['out'], 'a': self.pal['a'], 'b': self.pal['b']}, int(round(x)) - 1, int(round(y)) - 2)

class Bomber(Item):
    """brown leather bomber: shearling collar and cuffs, ribbed waistband, sleeves on his forelegs"""
    slot, key, name = 'body', 'bomber', 'Bomber jacket'
    pal = dict(sh=hx('c98a55'), hi=hx('a5653a'), a=hx('83492a'), b=hx('67361e'), fold=hx('4a2413'), hem=hx('3a1b0e'), out=hx('200e06'),
               f1=hx('fbf2dc'), f2=hx('e6d3ae'), f3=hx('c3a87c'), rb=hx('3f2417'), rb2=hx('593524'), z=hx('d8c38a'))
    F = [(43.6, 41.0), (42.0, 47.4), (37.6, 53.0), (31.0, 56.6), (22.4, 57.0)]
    R = staticmethod(region([*F, (22, 61), (23.0, 67), (28.0, 70), (36, 72), (46, 71), (54, 69), (62, 67.6), (66.0, 62), (67.6, 54), (67.4, 47), (66.4, 42), (54, 40)]))
    def paint(self, c):
        F = curve(self.F)[::-1]
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0)
            T = np.full(U.shape, ix['a']); T[t < .26] = ix['hi']; T[(t > .07) & (t < .17) & (U > 47) & (U < 59)] = ix['sh']; T[t > .68] = ix['b']
            for p in ([(47.6, 50), (46.4, 56), (47.4, 63)], [(53.5, 57.6), (59.4, 54.6)]): T[np.abs(seg_dist(U, V, p)) < .62] = ix['fold']   # arm seam, slanted pocket
            T[np.abs(seg_dist(U, V, [(53.5, 58.7), (59.4, 55.7)])) < .5] = ix['z']
            r = 65.6 - np.maximum(V - 54, 0) * .22 - U; T[r < 3.4] = ix['rb']; T[(r < 3.4) & (np.mod(np.floor(V), 2) == 0)] = ix['rb2']
            d = seg_dist(U, V, F); d = np.abs(d); fl = d < 4.6; n = np.mod(np.floor(U) * 5 + np.floor(V) * 3, 7)
            T[fl] = ix['f1']; T[fl & (n < 2)] = ix['f2']; T[(d > 3.6) & fl] = ix['f2']; T[fl & (n == 3) & (d > 2)] = ix['f3']
            T[(d >= 4.6) & (d < 5.6)] = ix['fold']
            return T
        def puff(U, V): return np.abs(seg_dist(np.nan_to_num(U), np.nan_to_num(V), F)) < 4.4
        cloth(c, self.R, tones, self.pal, puff=puff)
        P = self.pal
        if c.spin:
            v = np.nan_to_num(c.V); m = (c.own == c.b) & ~c.ring & np.isin(c.part, self.front_parts(c)) & (v >= 62) & (v < 76)
            put(c, m, P['a']); put(c, m & ~np.roll(m, 1, 1), P['hi']); put(c, m & ~np.roll(m, -1, 1), P['b']); put(c, m & (v > 73.4), P['f1']); put(c, m & (v > 75), P['f2'])
            put(c, c.ring & (c.own == c.b) & n4(m), P['out']); return
        for i, L in enumerate(c.layers):
            if not any(p['name'].startswith('FPAW') for p in getattr(L, 'pastes', [])): continue
            near = i > c.b; E = c.fwd([(38.6, 67.0) if near else (34.0, 67.0)])[0]; d = np.hypot(DR.XX + .5 - E[0], DR.YY + .5 - E[1])
            if L.elbow: d = np.where(L.kind == DR.K_UP, 0, np.hypot(DR.XX + .5 - L.elbow[0], DR.YY + .5 - L.elbow[1]))      # his arm held up
            own = (c.own == i); m = own & ~c.ring & np.isin(L.kind, [DR.K_UP, DR.K_LOW]) & (d < 8.2)
            k = (lambda n: P[n]) if near else (lambda n: P[{'a': 'b', 'hi': 'b', 'b': 'fold', 'f1': 'f2', 'f2': 'f3'}.get(n, n)])
            put(c, m, k('a')); put(c, m & ~np.roll(m, 1, 1), k('hi')); put(c, m & ~np.roll(m, -1, 1), k('b'))
            cu = m & (d > 5.4) & (L.kind == DR.K_LOW); put(c, cu, k('f1')); put(c, cu & (np.mod(DR.XX + DR.YY, 3) == 0), k('f2')); put(c, m & n4(cu) & ~cu, k('fold'))
            put(c, own & c.ring & n4(m) & (d < 9.5), P['out'])
    @staticmethod
    def front_parts(c):
        """which 3-D leg numbers are the forelegs: the ones whose points stand under his chest"""
        r = []
        for p in range(1, 5):
            u = c.U[(c.part == p)]; u = u[~np.isnan(u)]
            if len(u) and np.median(u) < 50: r.append(p)
        return r

class Tactical(Item):
    """tactical harness: webbing, pouches, top handle, belly strap"""
    slot, key, name = 'body', 'tactical', 'Tactical harness'
    pal = dict(hi=hx('8a8f5e'), a=hx('656b40'), b=hx('4c5230'), web=hx('7b8152'), wd=hx('3b4025'), fold=hx('3b4025'), hem=hx('2a2e1a'), out=hx('14170c'), p1=hx('777d4d'), p2=hx('585e38'), bk=hx('1b1d20'), mt=hx('a7adb3'))
    variants = {'olive': ('Olive', {}), 'black': ('Black', {'8a8f5e': '6d737d', '656b40': '41464f', '4c5230': '2f333a', '7b8152': '596069', '3b4025': '23262c', '2a2e1a': '191b20', '14170c': '08090b', '777d4d': '525861', '585e38': '383d45', '1b1d20': '101114', 'a7adb3': 'b4bac0'})}
    R = staticmethod(region([(43.2, 43.0), (41.8, 48.6), (37.0, 54.2), (31.0, 57.6), (23.0, 58.2), (22.5, 61), (23.5, 65.2), (29.5, 65.6), (34.6, 63.2),
                             (39.4, 61.6), (45, 63.4), (52, 64.2), (59.0, 63.6), (62.6, 60), (63.6, 54), (63.4, 47.5), (62.8, 43), (54, 41)]))
    B = staticmethod(region([(46.4, 60), (51.8, 60), (51.8, 75), (46.4, 75)], smooth=False))
    H = staticmethod(region([(46.4, 47.6), (46.8, 44.0), (48.4, 42.9), (54.2, 42.9), (55.8, 44.0), (56.2, 47.6), (54.4, 47.6), (53.8, 44.9), (48.8, 44.9), (48.2, 47.6)], smooth=False))
    def paint(self, c):
        def strapt(U, V, t, ix):
            T = np.full(U.shape, ix['web']); T[(U < 47.4) | (U > 50.8)] = ix['hem']; T[(V > 63.8) & (V < 65.8) & (U > 47.4) & (U < 50.8)] = ix['bk']; return T
        cloth(c, self.B, strapt, self.pal, hem=None, out='out', fold='out')
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0); T = np.full(U.shape, ix['a']); T[t < .16] = ix['hi']; T[t > .7] = ix['b']
            for v0 in (50.6, 53.8):                                             # webbing rows with stitched loops
                w = (np.abs(V - v0) < .95) & (U > 44) & (U < 62.4); T[w] = ix['web']; T[w & (np.mod(U, 4.4) < 1)] = ix['wd']; T[(np.abs(V - v0 - 1.4) < .5) & (U > 44) & (U < 62.4)] = ix['wd']
            cb = np.abs(seg_dist(U, V, [(22, 61.6), (30, 61.6), (37, 58.4), (44, 56)])) < 1.25; T[cb] = ix['web']; T[cb & (V > 61.8)] = ix['wd']
            T[(np.abs(U - 34.6) < 1.3) & (np.abs(V - 59.6) < 1.6)] = ix['bk']; T[(np.abs(U - 34.4) < .6) & (np.abs(V - 59.4) < .8)] = ix['mt']   # side-release buckle
            for x0, x1 in ((45.0, 52.0), (53.4, 60.4)):                       # two pouches
                p = (U >= x0) & (U < x1) & (V >= 54.2) & (V < 62.4); T[p] = ix['p1']
                e = p & ((U < x0 + 1) | (U >= x1 - 1) | (V >= 61.4) | (V < 55.0)); T[p & (V > 58.2)] = ix['p2']; T[e] = ix['hem']
                T[p & ~e & (np.abs(V - 57.7) < .55)] = ix['hem']; T[p & ~e & (V < 56.1)] = ix['hi']; T[p & (np.abs(U - (x0 + x1) / 2) < .7) & (V > 57) & (V < 59.4)] = ix['bk']
            return T
        cloth(c, self.R, tones, self.pal)
        if not c.spin:
            dom = c.own <= c.b; m = dom & self.H(c.U, c.V) & (np.hypot(c.U - 51, c.V - 45) < 8); put(c, n4(m) & ~m & dom, self.pal['out']); put(c, m, self.pal['bk']); put(c, m & (c.V < 44.0), self.pal['web'])

KNIT = {'mustard': ('Mustard', {}), 'charcoal': ('Charcoal', {'ffdf7a': '8a9099', 'efb92f': '646a73', 'cf931a': '4b5058', '9c6a0e': '33373d', '3d2805': '101215'})}
KP = dict(hi=hx('ffdf7a'), a=hx('efb92f'), b=hx('cf931a'), d=hx('9c6a0e'), out=hx('3d2805'))
class Scarf(Item):
    """chunky knit scarf; its loose end follows the wind: it streams up when he's dropped, back when he runs"""
    slot, key, name = 'neck', 'scarf', 'Knit scarf'
    pal, variants = KP, KNIT
    def angles(self, c):
        """angle of the loose end's three parts: 0 = hanging down, + = back toward his tail, 180 = straight up"""
        n, f = c.name, c.f; wob = lambda k, a: a * math.sin(2 * math.pi * f / c.n * max(1, round(c.n / c.fps * 3)) - k * 1.1)
        fixed = {'fall_start': [55, 110], 'land': [135, 100, 35, -16, 12, -6, 3, 0, 0], 'regrab': [105, 35], 'pick_up': [-14, 16, 8]}
        if n == 'trick_flip' and f < 5: return [62 + 13 * math.sin(2 * math.pi * f / 8 * 1 - k * 1.1) for k in range(3)]
        if n == 'trick_flip' and flip_wind(f): return flip_wind(f)
        if n in SLOW: return [12, 58, 84]                                     # lying: it rests on the floor
        if n == 'fall_loop': return [138 + wob(k, 15) for k in range(3)]
        if n in fixed: q = fixed[n]; return [q[max(0, min(len(q) - 1, f))]] * 2 + [q[max(0, min(len(q) - 1, f - 1))]]
        if n in ('start_run', 'run_loop', 'stop_run', 'catch_high', 'catch_mid', 'catch_low', 'jump_forward'):
            s = {'start_run': min(1, .4 + .5 * f), 'stop_run': max(0, 1 - f * .33), 'catch_mid': .6, 'catch_low': .5}.get(n, 1 if n == 'run_loop' else max(0, 1 - f / (c.n * .8)))
            return [s * (62 + wob(k, 13)) for k in range(3)]
        if 'walk' in n or 'carry' in n: return [10 + wob(k, 9) for k in range(3)]
        a = math.degrees(c.sw) * .75; return [a * .6, a, a * 1.25]
    def paint(self, c):
        ix = {n: i for i, n in enumerate(self.pal)}; X, s = neckband(c, 3.4); lo, hi = -2.3, 3.0
        G = NEAR_OK(c) & (X > lo) & (X < hi)
        T = np.full(X.shape, ix['a']); k = np.mod(s + X * .8, 3.4); T[k < 1.1] = ix['b']; T[X < lo + 1.5] = ix['hi']; T[(X < lo + 1.5) & (k < 1.1)] = ix['a']; T[X > hi - 1.5] = ix['b']; T[(X > hi - 1.5) & (k < 1.1)] = ix['d']
        soft(c, G, T, self.pal, 'out', puff=(X > lo) & (X < hi))
        put(c, G & n4(NEAR_OK(c) & ~G & (X < 40)) & (X > 0), self.pal['d'])
        x, y, seen = neck_point(c, (33.6, 53.4) if not c.spin else (29.5, 54.6), 8.5)
        if getattr(c.layers[c.b], 'lower', 0) > 0: x, y = neck_pts(c)[len(NECK_LINE) // 3]; x, y, seen = x + 1.5, y + 1.5, True
        if not seen: return
        a = self.angles(c); g = c.grav; P = [(x, y - 1.5 * g)]
        sg = 4.8 if c.name in HOT or c.name in QUICK else 4.0
        for q in a: P.append((P[-1][0] + sg * math.sin(math.radians(q)), P[-1][1] + sg * math.cos(math.radians(q)) * g))
        e = seg_dist(DR.XX + .5, DR.YY + .5, P); D = np.abs(e); Q = np.array(P)
        dirn = Q[-1] - Q[-2]; dirn = dirn / np.hypot(*dirn); al = (DR.XX + .5 - Q[-1][0]) * dirn[0] + (DR.YY + .5 - Q[-1][1]) * dirn[1]       # past the end = fringe
        cr = (DR.XX + .5 - Q[-1][0]) * -dirn[1] + (DR.YY + .5 - Q[-1][1]) * dirn[0]
        start = (DR.XX + .5 - Q[0][0]) * (Q[1] - Q[0])[0] + (DR.YY + .5 - Q[0][1]) * (Q[1] - Q[0])[1] > -1
        head = c.head.i if c.head else -9
        room = ((c.own <= c.b) | (c.near & (c.kind == DR.K_UP)) | (c.near & c.ring)) & (c.own != head) & above_floor(c, DR.YY)
        m = room & (D < 2.4) & start & (al < .6); fr = room & (al >= .6) & (al < 2.8) & (np.abs(cr) < 2.4) & (np.mod(np.floor(cr + 20), 2) == 0)
        run = (DR.XX + .5) * dirn[0] + (DR.YY + .5) * dirn[1]
        put(c, n4(m | fr) & ~(m | fr) & room, self.pal['out']); put(c, m, self.pal['a']); put(c, m & (np.mod(np.floor(run), 3) == 0), self.pal['b']); put(c, m & (e * 1 > 1.2), self.pal['b']); put(c, m & (e < -1.2), self.pal['hi']); put(c, fr, self.pal['d'])

class Beanie(Item):
    """chunky knit beanie with a pom-pom and holes for his ears"""
    slot, key, name = 'head', 'beanie', 'Knit beanie'
    pal, variants = KP, KNIT
    G = {'side': (18.4, 27.6, 10.0, 10.0, .08), 'front': (17.5, 12.4, 11.8, 10.4, 0.0), 'rear': (10.0, 12.6, 9.8, 11.0, 0.0)}
    def paint(self, c):
        h = c.head; cx, cy, rx, ry, sl = self.G[h.fam]; X, Y = h.X - cx, h.Y - cy; Y = Y - X * sl; ix = {n: i for i, n in enumerate(self.pal)}
        q = np.abs(X / rx) ** 2.7 + np.abs(Y / ry) ** 2.7; dome = (q < 1) & (Y < -2.6); cuff = (Y >= -2.6) & (Y < .8) & (np.abs(X) < rx + .5)
        s = X / np.maximum(rx * np.clip(1 - np.abs(Y / ry) ** 2.7, .05, 1) ** .37, .5); T = np.full(X.shape, ix['a'])
        rib = np.mod(np.arcsin(np.clip(s, -.99, .99)) * 5.2 + 20, 1.0); T[rib < .36] = ix['b']; T[(np.mod(np.floor(Y), 3) == 0) & (rib >= .36)] = ix['hi']; T[(s > .6)] = ix['b']; T[(s > .6) & (rib < .36)] = ix['d']
        T[cuff] = ix['hi']; T[cuff & (np.mod(np.floor(X + 30), 3) == 0)] = ix['a']; T[cuff & (Y > -.4)] = ix['b']; T[(Y >= -3.2) & (Y < -2.6)] = ix['d']
        py = Y + ry + 1.9; pr = (X - .4) ** 2 + py ** 2; pom = pr < 2.9 ** 2; T[dome & (pr < 3.9 ** 2)] = ix['d']; T[pom] = ix['a']; T[pom & (X + py < -1.2)] = ix['hi']; T[pom & (X + py > 2.2)] = ix['b']; T[pom & (np.mod(np.floor(X) + 2 * np.floor(Y) + 60, 5) == 0)] = ix['b']
        hole = ears(h, (1,)) & (h.Y < 23.6) if h.fam == 'side' else ears(h) & (h.Y < (5.6 if h.fam == 'front' else 4.6))      # his ears poke out of the knit
        T[n4(hole) & dome] = ix['d']; room = hroom(c) & ~hole
        hdraw(c, dome | cuff | pom, T, self.pal, self.pal['out'], room)

class Visor(Item):
    """glowing cyan visor across his eyes, with a light running along it"""
    slot, key, name = 'face', 'visor', 'Cyber visor'
    pal = dict(w=hx('eaffff'), a=hx('5ff5f2'), b=hx('12cfe0'), d=hx('0a7f9c'), k=hx('0b0e16'), k2=hx('262c3a'), g1=glass((60, 240, 245, 105)), g2=glass((60, 240, 245, 48)))
    def paint(self, c):
        h = c.head; X, Y = h.X, h.Y; ix = {n: i for i, n in enumerate(self.pal)}; room = hroom(c)
        if h.kind == 'rear': st = (np.abs(Y - 10.4) < 1.1) & h.mask; hput(c, st & room, self.pal['k']); hput(c, st & room & (Y < 10.2), self.pal['k2']); return
        if h.kind == 'back': st = (np.abs(Y - 29.6) < 1.1) & h.mask & (X > 9) & ~ears(h, (1,)); hput(c, st & room, self.pal['k']); hput(c, st & room & (Y < 29.4), self.pal['k2']); return
        if h.fam == 'side': x0, x1, y0, arm = 7.8, 19.6, 30.2 , 27.6; Yc = y0 + (X - 14) * -.03
        else:
            t = h.psi; x0, x1, y0, arm = (6.4, 28.6, 14.0, 28.6) if t > 75 else (6.0, 22.4, 14.0, 28.6); Yc = y0 + ((X - 17.5) / 11) ** 2 * -.6
        dy = Y - Yc; lens = (X > x0) & (X < x1) & (np.abs(dy) < 2.0); fr = (X > x0 - 1) & (X < x1 + 1) & (np.abs(dy) < 3.0) & ~lens
        strap_ = (X >= x1 + 1) & (X < arm) & (np.abs(dy + .2) < 1.3) & h.mask & ~(ears(h, (1,)) if h.fam == 'side' else ears(h))
        halo = (X > x0 - 3) & (X < x1 + 2.4) & (np.abs(dy) < 5.0) & ~lens & ~fr; h1 = halo & (X > x0 - 2) & (X < x1 + 1.6) & (np.abs(dy) < 4.0)
        dogp = padm(c.own >= 0); hput(c, halo & room & dogp, self.pal['g2']); hput(c, h1 & room, self.pal['g1'])
        hput(c, strap_ & room, self.pal['k']); hput(c, strap_ & room & (dy < -.4), self.pal['k2']); hput(c, fr & room, self.pal['k'])
        T = np.full(X.shape, ix['a']); T[dy > .5] = ix['b']; T[dy > 1.3] = ix['d']; T[np.abs(dy + 1.2) < .55] = ix['w']
        cyc = max(1, round(c.n / c.fps * .6)); p = (c.f * cyc / c.n) % 1.0; sc = x0 - 2 + (x1 - x0 + 4) * p; T[np.abs(X - sc - dy * .6) < 1.1] = ix['w']
        hdraw(c, lens, T, self.pal, self.pal['k'], room, line=False)

# ================================================================ New Year's
class PartyHat(Item):
    """shiny striped cone hat; in an idle fidget a party blowout pops out of his mouth"""
    slot, key, name = 'head', 'partyhat', 'Party hat + blowout'
    pal = dict(w=hx('fffbe6'), hi=hx('ffe58a'), a=hx('f2bd2c'), b=hx('c98a10'), d=hx('8c5a06'), out=hx('3a2202'), s1=hx('e9eef4'), s2=hx('aab6c4'), p1=hx('ff5d8f'), p2=hx('b8275d'), p3=hx('ffd1e0'))
    variants = {'gold': ('Gold', {}), 'silver': ('Silver', {'ffe58a': 'f4f8fc', 'f2bd2c': 'c3ccd8', 'c98a10': '8e9aab', '8c5a06': '5d6878', '3a2202': '171c26', 'e9eef4': 'ffe27a', 'aab6c4': 'dba520'})}
    BLOW = {'ear_flick': [1, 2, 3, 1], 'glance': [0, 1, 2, 3, 3, 3, 2, 1], 'head_tilt': [1, 2, 3, 3, 3, 2, 1, 0]}
    def paint(self, c):
        h = c.head; bx, by = BASE[h.fam]; ix = {n: i for i, n in enumerate(self.pal)}
        a = (-1.15 if c.grav < 0 else .10) if h.fam == 'side' else 0; X, Y = h.X - bx, h.Y - by; X, Y = X * math.cos(a) - Y * -math.sin(a), Y * math.cos(a) - X * math.sin(a)
        Hh, R0 = 14.0, 5.6; t = -Y / Hh; half = R0 * (1 - t); m = (Y < .8 + .9 * np.sqrt(np.clip(1 - (X / R0) ** 2, 0, 1))) & (t < .97) & (np.abs(X) < np.maximum(half, .4) + .2)
        T = np.full(X.shape, ix['a']); s = X / np.maximum(half, .5); T[s < -.25] = ix['hi']; T[s > .45] = ix['b']
        st = np.mod(Y + X * .55 + 40, 5.2) < 1.9; T[st] = ix['s1']; T[st & (s > .3)] = ix['s2']; T[(Y > -.6)] = ix['b']; T[(Y > -.6) & (s < .2)] = ix['hi']
        gl = [(-2, -4), (1, -7), (-1, -10), (2, -2)][(c.f * 4 // max(c.n, 4) + c.f // 3) % 4]; T[(np.abs(X - gl[0]) < .8) & (np.abs(Y - gl[1]) < .8)] = ix['w']                                                                    # a moving glint
        pom = X ** 2 + (Y + Hh + .6) ** 2 < 2.5 ** 2; T[pom] = ix['p1']; T[pom & (X < -.6) & (Y < -Hh - .6)] = ix['p3']; T[pom & (X > .8)] = ix['p2']
        room = hroom(c) & ~ears(h, (1,) if h.fam == 'side' else (0, 1))
        hdraw(c, m | pom, T, self.pal, self.pal['out'], room)
        k = self.BLOW.get(c.name, [0])[c.f % len(self.BLOW.get(c.name, [0]))]
        if not k or h.fam != 'side': return
        X, Y = 9.6 - h.X, h.Y - 40.2                                             # out of the front of his mouth
        ln = {1: 2.4, 2: 8.0, 3: 15.5}[k]; r = {1: 2.9, 2: 2.5, 3: 1.7}[k]; droop = (X / 15) ** 2 * (1.6 if k == 3 else .4)
        tube = (X > -1) & (X < ln) & (np.abs(Y - droop) < 1.45); cy = Y + r - 1.4 - (ln / 15) ** 2 * (1.6 if k == 3 else .4); curl = (X - ln) ** 2 + cy ** 2 < (r + .3) ** 2
        T = np.where(np.mod(np.floor(X + 30), 4) < 2, ix['p1'], ix['hi']); T = np.where(Y - droop > .4, np.where(T == ix['p1'], ix['p2'], ix['a']), T)
        rr = np.hypot(X - ln, cy); T = np.where(curl & ~(tube & (X < ln - 1)), np.where((rr < 1.0), ix['p3'], np.where(rr < r - .7, ix['p2'], ix['p1'])), T)
        mouth = (X > -2.4) & (X <= -.4) & (np.abs(Y) < 1.1); T = np.where(mouth, ix['s1'], T)
        hdraw(c, tube | curl | mouth, T, self.pal, self.pal['out'], hroom(c))

class TuxBow(BowTie):
    """crisp black collar with a red bow tie"""
    slot, key, name = 'neck', 'tuxbow', 'Tuxedo bow tie'
    pal = dict(hi=hx('737a8a'), mid=hx('23252d'), lo=hx('0d0e12'), out=hx('050507'))
    vel = {'k': hx('2a0205'), 'd': hx('9c0f19'), 'm': hx('e01f2b'), 'h': hx('ff7a78')}
    variants = None
    BOW = ["kkk.....kkk", "khmkk.kkmhk", "kmmmkkkmmmk", "khmdmhmdmhk", "kmmmkkkmmmk", "kmdkk.kkdmk", "kkk.....kkk"]
    HALF = ["kk..kk", "khkkhk", "kmmhmk", "kmmmmk", "kdkkdk", "kk..kk"]

class Glasses(Item):
    """chunky gold 2027 glasses"""
    slot, key, name = 'face', 'glasses', '2027 glasses'
    pal = dict(w=hx('fffce8'), hi=hx('ffe98f'), a=hx('ffc72e'), b=hx('d8920f'), out=hx('2b1a02'))
    variants = {'gold': ('Gold', {}), 'silver': ('Silver', {'ffe98f': 'f3f7fb', 'ffc72e': 'c9d2dc', 'd8920f': '8f9bab', '2b1a02': '12161e'})}
    D4 = {'2': ["####", "..##", "####", "##..", "####"], '0': ["####", "#..#", "#..#", "#..#", "####"], '7': ["####", "..##", "..##", ".##.", ".##."]}
    D5 = {'2': ["#####", "...##", "#####", "##...", "#####"], '0': ["#####", "##.##", "##.##", "##.##", "#####"], '7': ["#####", "...##", "..##.", "..##.", "..##."]}
    rev = False                       # True: for a dog who faces right (the app mirrors the picture), so it still reads 2027
    def bitmap(self, D, gap=1):
        rows = [('.' * gap).join(D[ch][r] for ch in '2027') for r in range(5)]; return np.array([[c_ == '#' for c_ in r] for r in rows])
    def paint(self, c):
        h = c.head; room = hroom(c); ix = {n: i for i, n in enumerate(self.pal)}
        if h.kind in ('rear', 'back'):
            if h.kind == 'back': m = (np.abs(h.Y - 30) < .9) & (h.X > 10.5) & (h.X < 22) & h.mask & ~ears(h, (1,)); hput(c, m & room, self.pal['b'])
            return
        side = h.fam == 'side' or h.kind == 'ht' and h.k >= 15; B = self.bitmap(self.D4 if side else self.D5); hh, ww = B.shape
        x0, y0 = (7.4, 27.7) if h.fam == 'side' else (6.2, 11.7) if side else (17.5 - ww / 2, 11.7)
        X = h.X - x0; X = ww - X if h.flip ^ self.rev ^ (c.call in DR.MIRRORED) else X
        i, j = np.floor(h.Y - y0).astype(int), np.floor(X).astype(int); ok = (i >= 0) & (i < hh) & (j >= 0) & (j < ww); m = np.zeros(ok.shape, bool); m[ok] = B[i[ok], j[ok]]
        T = np.full(m.shape, ix['a']); T[i == 0] = ix['hi']; T[i >= 4] = ix['b']; T[np.mod(j * 3 + i * 5 + (c.f // 3) * 4, 17) == 0] = ix['w']
        arm = (h.X > x0 + ww) & (h.X < 28) & (np.abs(h.Y - y0 - 1.5) < .8) & h.mask & (h.fam == 'side'); hput(c, arm & room, self.pal['b'])
        hdraw(c, m, T, self.pal, self.pal['out'], room)

class GlassesR(Glasses):
    key, rev = 'glasses_r', True

# ================================================================ Christmas
class SantaHat(Item):
    """red velvet hat with a fur band; the soft end flops back over his ear and swings, the pompom at its tip"""
    slot, key, name = 'head', 'santahat', 'Santa hat'
    pal = dict(sh=hx('ff8a80'), hi=hx('e8413f'), a=hx('c9202e'), b=hx('9c1526'), d=hx('6c0d1c'), out=hx('2c050c'), f1=hx('fdfaf4'), f2=hx('dfe0e8'), f3=hx('b0b4c4'))
    CUFF = {'side': (17.8, 24.4, 9.0, .10), 'front': (17.5, 8.4, 9.8, 0.0), 'rear': (10.0, 10.8, 9.0, 0.0)}     # centre, half width, slope
    CROWN = {'side': (18.6, 15.8), 'front': (18.4, .2), 'rear': (10.2, 2.0)}
    RAD, LEN = (7.0, 5.6, 4.1, 3.0, 2.1), (4.6, 4.8, 4.4)
    def dirs(self, c, h, up, back):
        """directions of the three soft parts (canvas, facing left): bent over by their weight, or streaming in the wind"""
        n, f, g = c.name, c.f, c.grav; wob = lambda k, a: a * math.sin(2 * math.pi * f / c.n * max(1, round(c.n / c.fps * 3)) - k * 1.1)
        world = lambda q: np.array([math.sin(math.radians(q)), math.cos(math.radians(q)) * g])               # 0 = down, 90 = toward his tail, 180 = up
        if g < 0: return [world(q) for q in (-98, -92, -88)]                                                  # on his back: it lies on the floor behind his head
        fixed = {'fall_start': [(130, 95, 60), (160, 145, 135)], 'land': [(165, 150, 140), (150, 110, 70), (125, 50, 0), (120, 45, -14), (128, 72, 34), (126, 62, 10), (127, 68, 22), (127, 66, 17), (127, 66, 17)], 'regrab': [(140, 100, 70), (128, 72, 30)]}
        if n == 'fall_loop': return [world(172), world(165 + wob(1, 10)), world(160 + wob(2, 18))]
        if n in fixed: return [world(q) for q in fixed[n][min(f, len(fixed[n]) - 1)]]
        if n == 'trick_flip' and flip_wind(f):
            w = [world(q) for q in ((118, 98, 90) if f < 5 else flip_wind(f))]
            if f >= 5: w[0] = up * .75 + w[0] * .5; w[0] = w[0] / np.hypot(*w[0])
            return w
        dn = np.array([0.0, 1.0]); bx = {'front': .8, 'rear': .22}.get(h.fam, 1.0)
        d = [.55 * up + .75 * bx * back, .12 * up + .8 * bx * back + .48 * dn, .25 * bx * back + .95 * dn]
        if h.fam == 'rear': d = [.25 * up + .3 * back + .3 * dn, .1 * back + dn, .05 * back + dn]                 # seen from behind: it hangs down toward you
        s = {'start_run': min(1, .4 + .5 * f), 'run_loop': 1, 'stop_run': max(0, 1 - f * .33), 'catch_mid': .5, 'catch_low': .4, 'jump_forward': max(0, 1 - f / (c.n * .8)), 'catch_high': max(0, 1 - f / (c.n * .8))}.get(n, 0)
        w = [world(118 + wob(0, 5)), world(98 + wob(1, 10)), world(90 + wob(2, 16))]; o = []
        for k, v in enumerate(d):
            v = v / (np.hypot(*v) or 1) * (1 - s) + w[k] * s; v = v / (np.hypot(*v) or 1)
            a = c.sw * (.12, .45, .85)[k] * (1 - s); a += math.radians(wob(k, 5)) * (k > 0) if 'walk' in n or 'carry' in n else 0
            o.append(np.array([v[0] * math.cos(a) + v[1] * math.sin(a), v[1] * math.cos(a) - v[0] * math.sin(a)]))
        return o
    def paint(self, c):
        import turn3d as T3
        h = c.head; ix = {n: i for i, n in enumerate(self.pal)}; un = lambda p: np.array([2 * T3.CX - p[0] if h.flip else p[0], p[1]])
        q = np.mgrid[-PAD:H + PAD, -PAD:W + PAD] + .5; U, V = (2 * T3.CX - q[1] if h.flip else q[1]), q[0]
        cx, cy, rx, sl = self.CUFF[h.fam]; B = un(h.pt(cx, cy - .6)); C = un(h.pt(*self.CROWN[h.fam])); up = C - B; L0 = np.hypot(*up); up = up / L0
        back = un(h.pt(cx + 5, cy)) - un(h.pt(cx, cy)); back = back / np.hypot(*back)
        if c.grav < 0: up = np.array([-.86, .5 * -1]); C = B + up * L0
        P = [B, C]
        for d, l in zip(self.dirs(c, h, up, back), self.LEN): P.append(P[-1] + d * l * (.62 if c.grav < 0 else 1))
        # a tapering tube along the chain; the later part lies over the earlier one
        T = np.full(U.shape, ix['a']); red = np.zeros(U.shape, bool); crease = np.zeros(U.shape, bool)
        for k in range(4):
            e = P[k + 1] - P[k]; LL = e @ e; t0 = ((U - P[k][0]) * e[0] + (V - P[k][1]) * e[1]) / LL; t = np.clip(t0, 0, 1); r = self.RAD[k] + (self.RAD[k + 1] - self.RAD[k]) * t
            dx, dy = U - P[k][0] - t * e[0], V - P[k][1] - t * e[1]; m = (np.hypot(dx, dy) < r) & ((k > 0) | (t0 > -.12)); lum = (dx * -.45 + dy * -.89 * c.grav) / r
            if k > 0: crease |= n4(m) & red & ~m & (lum < -.1)
            T[m] = ix['a']; T[m & (lum > .42)] = ix['hi']; T[m & (lum < -.38)] = ix['b']; T[m & (lum < -.8)] = ix['d']
            if k in (0, 1): T[m & (lum > .5) & (lum < .82) & (t > .25) & (t < .8)] = ix['sh']
            crease &= ~m; red |= m
        T[crease] = ix['d']
        z = P[-1] + (P[-1] - P[-2]) / self.LEN[-1] * 1.7; dx, dy = U - z[0], V - z[1]; pom = np.hypot(dx, dy) < 3.0; n = np.mod(np.floor(U) * 5 + np.floor(V) * 3, 7)
        X, Y = h.X - cx, h.Y - cy - (h.X - cx) * sl; cuff = (np.abs(X) / rx) ** 4 + (np.abs(Y) / (2.5 + .35 * (n < 3))) ** 2 < 1
        ear = ears(h, (1,)) if h.fam == 'side' else ears(h); hr = hroom(c)
        hdraw(c, red, T, self.pal, self.pal['out'], hr & ~ear if h.fam != 'rear' else hr)
        F = np.full(U.shape, ix['f1']); F[(Y > .7) | (n == 2)] = ix['f2']; F[(Y > 1.6) | (X > rx - 1.6)] = ix['f3']; F[(Y > 1.6) & (n < 3) & (X < rx - 1.6)] = ix['f2']
        if h.fam == 'rear':                                                     # the band first, then the end that hangs over it
            hdraw(c, cuff, F, self.pal, self.pal['out'], hr & ~ear)
            tail = np.zeros_like(red)
            for k in (2, 3):
                e = P[k + 1] - P[k]; t = np.clip(((U - P[k][0]) * e[0] + (V - P[k][1]) * e[1]) / (e @ e), 0, 1); tail |= np.hypot(U - P[k][0] - t * e[0], V - P[k][1] - t * e[1]) < self.RAD[k] + (self.RAD[k + 1] - self.RAD[k]) * t
            hdraw(c, tail, T, self.pal, self.pal['out'], hr)
        else: hdraw(c, cuff, F, self.pal, self.pal['out'], hr & ~ear)
        G = np.full(U.shape, ix['f1']); G[(dx * .45 + dy * .89 * c.grav > .9) | (n == 2)] = ix['f2']; G[dx * .45 + dy * .89 * c.grav > 1.9] = ix['f3']
        hdraw(c, pom, G, self.pal, self.pal['out'], hr)

class SantaCoat(Item):
    """red coat with a fur collar and hem, black belt with a gold buckle; his legs stay free"""
    slot, key, name = 'body', 'santacoat', 'Santa coat'
    pal = dict(sh=hx('ff8a80'), hi=hx('e8413f'), a=hx('c9202e'), b=hx('9c1526'), fold=hx('6c0d1c'), hem=hx('4a0813'), out=hx('2c050c'),
               f1=hx('fdfaf4'), f2=hx('dfe0e8'), f3=hx('b0b4c4'), k1=hx('474452'), k2=hx('211f29'), k3=hx('121117'), g1=hx('ffe27a'), g2=hx('e9a820'), g3=hx('9a6208'))
    F = [(43.6, 41.0), (42.0, 47.4), (37.6, 53.0), (31.0, 56.6), (22.4, 57.0)]
    R = staticmethod(region([*F, (22, 61), (23.0, 67), (28.0, 70), (36, 72), (46, 71), (56, 69.4), (66, 67.4), (70.0, 62), (71.0, 54), (70.6, 47), (69.4, 42), (54, 40)]))
    BU = 55.6                                                                   # where the belt runs
    def paint(self, c):
        F = curve(self.F)[::-1]
        def hem(U, V): return 69.0 - np.maximum(V - 54, 0) * .20 - U
        def tones(U, V, t, ix):
            U, V = np.nan_to_num(U, nan=0), np.nan_to_num(V, nan=0); n = np.mod(np.floor(U) * 5 + np.floor(V) * 3, 7)
            T = np.full(U.shape, ix['a']); T[t < .24] = ix['hi']; T[(t > .07) & (t < .17) & (((U > 47) & (U < 52)) | ((U > 59.5) & (U < 63)))] = ix['sh']; T[t > .68] = ix['b']
            for p in ([(47.6, 50), (46.4, 56), (47.4, 63)], [(60.6, 50), (61.8, 57)]): T[np.abs(seg_dist(U, V, p)) < .55] = ix['b']      # soft folds
            b = U - self.BU + (V - 55) * .06; m = np.abs(b) < 2.1; T[m] = ix['k2']; T[m & (t < .2)] = ix['k1']; T[m & (b > 1)] = ix['k3']; T[(np.abs(b) >= 2.1) & (np.abs(b) < 2.9)] = ix['fold']   # belt
            q = (t - .47) * 21; bx, by = np.abs(b), np.abs(q); fr = (bx < 3.5) & (by < 3.5); T[fr] = ix['g2']; T[fr & ((b < -2) | (q < -2))] = ix['g1']; T[fr & ((b > 2.5) | (q > 2.5))] = ix['g3']; T[(bx < 1.9) & (by < 1.9)] = ix['k3']      # gold buckle
            r = hem(U, V); f = r < 4.0; T[f] = ix['f1']; T[f & ((n == 0) | (r < 1))] = ix['f2']; T[f & (t > .8)] = ix['f2']; T[f & (n == 3) & (t > .7)] = ix['f3']; T[(r >= 4.0) & (r < 5.0)] = ix['fold']
            d = np.abs(seg_dist(U, V, F)); fl = d < 4.6; T[fl] = ix['f1']; T[fl & (n == 0)] = ix['f2']; T[(d > 3.6) & fl] = ix['f2']; T[fl & (n == 3) & (d > 3)] = ix['f3']; T[(d >= 4.6) & (d < 5.6)] = ix['fold']
            return T
        def puff(U, V): U, V = np.nan_to_num(U), np.nan_to_num(V); return (np.abs(seg_dist(U, V, F)) < 4.4) | (hem(U, V) < 3.8)
        cloth(c, self.R, tones, self.pal, puff=puff)

class SantaBoots(Boots):
    """shiny black boots with a fur cuff"""
    slot, key, name = 'paws', 'santaboots', 'Santa boots'
    pal = {'k': hx('060509'), 's': hx('0f0e13'), 'd': hx('17161c'), 'r': hx('211f29'), 'a': hx('302e3a'), 'h': hx('5a5767'), 'w': hx('a9a7b8'), 'f1': hx('fdfaf4'), 'f2': hx('dfe0e8'), 'f3': hx('b0b4c4')}
    FAR = {'w': 'h', 'h': 'a', 'a': 'r', 'r': 'd', 'f1': 'f2', 'f2': 'f3'}
    def one(self, c, L, i, p):
        x, y = DR.paw_local(p); nm, near = p['name'], i > c.b
        if nm == 'FPAW_BIG': toe, heel, ank = 0.0, 12.4, 4.6
        elif nm == 'FPAW_SM': y = y + 1; toe, heel, ank = 0.0, 11.8, 4.0
        else: y = y - 7 + (9 if nm == 'HPAW' else 0); toe, heel, ank = 0.0, 11.0, 2.2
        rows = np.floor(y).astype(int); leg = None
        if nm.startswith('FPAW') and getattr(L, 'shin', None) is not None:
            k0 = np.argmin((x - (ank + 3.2)) ** 2 + (y - 2) ** 2); a0 = np.array([k0 % W + .5, k0 // W + .5])
            d = L.shin - a0; d = d / (np.hypot(*d) or 1); al = (DR.XX + .5 - a0[0]) * d[0] + (DR.YY + .5 - a0[1]) * d[1]
            leg = ~(L.fixed & (L.kind == DR.K_PAW)) & (al > 0); rows = np.where(leg, np.floor(2 - al).astype(int), rows)
            side = np.abs((DR.XX + .5 - a0[0]) * d[1] - (DR.YY + .5 - a0[1]) * d[0]) < 6.0
        full = L.mask | (c.ring & (c.own == i)); area = (rows >= -5) & (rows <= 9) & (x > toe - 3) & (x < heel + 2.6)
        if nm != 'HMETA': area &= (rows >= 2) | (x > ank - 3.0) | bool(L.elbow)
        else: area &= rows <= 3
        if leg is not None: area = np.where(leg, (rows >= -5) & side, area)
        m = area & full & (c.own == i); solid = L.mask & ~(L.fixed & n4(~L.mask) & (L.rgba[..., :3].astype(int).sum(-1) < 90))
        ins, line = m & solid, m & ~solid; k = (lambda n: self.pal[n]) if near else (lambda n: self.pal[self.FAR.get(n, n)])
        free = (c.own < 0) | ((c.own < i) & (c.own <= c.b)) if near else (c.own < 0); fl = np.zeros_like(m); fl[c.floor + 1:] = True
        put(c, ins, k('a')); put(c, ins & np.roll(line, 1, 1), k('h')); put(c, ins & np.roll(line, -1, 1), k('r'))
        put(c, ins & (rows == 3) & (x < heel - 4), k('h')); put(c, ins & (rows == 3) & (x > toe + 1.6) & (x < toe + 4), k('w')); put(c, ins & (rows == 5), k('r'))      # shine on the toe
        put(c, ins & (rows >= 6), k('s')); put(c, line, k('k'))
        fur = m & (rows <= -2); g = n4(fur) & free & ~m & ~fl & (rows >= -5) & (rows <= -2); fur |= g; n = np.mod(np.floor(DR.XX) * 5 + np.floor(DR.YY) * 3, 7)      # the cuff: a pixel wider than his leg
        put(c, fur, k('f1')); put(c, fur & (n < 2), k('f2')); put(c, fur & ((rows == -2) | ~np.roll(fur, -1, 1)), k('f2')); put(c, fur & (rows == -2) & (n < 3), k('f3'))
        put(c, n4(fur) & ~fur & (free | (m & (rows == -1) & False)) & ~fl & ~m, k('k'))
    def spin(self, c):
        v = np.nan_to_num(c.V, nan=0); m = (c.own == c.b) & (c.part >= 1) & (c.part <= 4) & (v > 80.0) & ~c.ring; near = np.nan_to_num(c.zb, nan=0) > -3; P = self.pal
        put(c, m, P['r']); put(c, m & near, P['a']); put(c, m & near & ~np.roll(m, 1, 1), P['h']); put(c, m & ~np.roll(m, -1, 1), P['d']); put(c, m & (v > 91), P['s'])
        l = c.ring & (c.own == c.b) & n4(m); put(c, l, P['k']); fur = m & (v < 83.6); g = n4(fur) & (l | (c.own < 0)); g[c.floor + 1:] = False
        put(c, fur | g, P['f2']); put(c, (fur | g) & near, P['f1']); put(c, fur & (v > 82.6), P['f3']); put(c, n4(fur | g) & ~fur & ~g & (c.own < 0), P['k'])

NEW = [RainBoots(), Box(), Cone(), Hotdog(), Propeller(), Bandana(), Bomber(), Tactical(), Scarf(), Beanie(), Visor(), PartyHat(), TuxBow(), Glasses(), SantaHat(), SantaCoat(), SantaBoots()]
BYKEY.update({i.key: i for i in NEW + [GlassesR()]}); ITEMS.extend(NEW)
def real(a):
    """the stand-in colours -> their see-through RGBA"""
    a = a.copy()
    for k, v in KEYS.items(): a[(a[..., :3] == k).all(-1) & (a[..., 3] > 0)] = v
    return a
