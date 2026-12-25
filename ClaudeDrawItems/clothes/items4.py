"""Ronda's fourth set of clothes: full-body suits. Unlike the jackets they cover him from the collar to all four ankles:
a moon suit (with a bubble helmet and moon boots), a classic two-piece suit and a tracksuit. Painted like items.py to items3.py."""
import math, numpy as np
import dress as DR
from items import *
from items2 import *
from items3 import swaps, stiff, Shoe, Item

def polyline(X, Y, Q):
    """for every pixel: signed distance to the line Q and how far along it the nearest point lies"""
    best = np.full(X.shape, 1e9); sg = np.ones(X.shape); al = np.zeros(X.shape); s = 0.0
    for (x0, y0), (x1, y1) in zip(Q[:-1], Q[1:]):
        dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy)
        if L < 1e-6: continue
        t = ((X - x0) * dx + (Y - y0) * dy) / L / L; tc = np.clip(t, 0, 1); ex, ey = X - x0 - tc * dx, Y - y0 - tc * dy; d = np.hypot(ex, ey); m = d < best
        best = np.where(m, d, best); sg = np.where(m, np.sign(dx * ey - dy * ex), sg); al = np.where(m, s + (t if s == 0 else tc) * L, al); s += L
    return best * sg, al

def smear(c, T, G, layer):
    """tones of the cloth pixels next to a rim pixel of the same layer"""
    o = np.full((H, W), -1)
    for ax, k in ((1, -1), (0, -1), (1, 1), (0, 1)):
        g = np.roll(G & (c.own == layer), k, ax); t = np.roll(T, k, ax); o = np.where((o < 0) & g, t, o)
    return o

class FullSuit(Item):
    """the part every full suit shares: which pixels are cloth, and his outline round them"""
    slot = 'body'; puffy = False; CUT = 3.2; FAR = {}; LEGTOP = 63.5
    F = [(43.6, 41.0), (42.0, 47.4), (37.6, 53.0), (31.0, 56.6), (22.4, 57.0)]
    R = staticmethod(region([*F, (18, 61), (20.0, 70), (28.0, 78), (50, 84), (80, 84), (90, 70), (90, 50), (78, 40), (66, 36), (54, 36)]))
    def body(self, U, V, t, ix, c): raise NotImplementedError
    def leg(self, q): raise NotImplementedError
    def paint(self, c):
        P = self.pal; names = list(P); ix = {n: i for i, n in enumerate(names)}; A = np.array([(*P[n], 255) for n in names], np.uint8); fx = {n: ix[self.FAR.get(n, n)] for n in names}
        U, V = np.nan_to_num(c.U, nan=0), np.nan_to_num(c.V, nan=0); G = np.zeros((H, W), bool); T = np.zeros((H, W), int); worn = {c.b}; self.line = c.ring.copy(); B = self.body(U, V, depth(U, V), ix, c)
        if c.spin:
            legs = np.isin(c.part, (1, 2, 3, 4)); m = (c.own == c.b) & ~c.ring & (((c.part == 0) & self.R(U, V)) | (legs & (V < 84.6))); G |= m; T[m] = B[m]
            l = m & legs & (V > self.LEGTOP); q = self.q(l, np.zeros((H, W)), 88 - V, np.nan_to_num(c.zb, nan=0) > -3, ix, fx); q.spin = True; q.part = c.part; self.leg(q); T[l] = q.T[l]
        else:
            m = (c.own == c.b) & ~c.ring & self.R(U, V); G |= m; T[m] = B[m]
            for i, L in enumerate(c.layers):
                if i == c.b or getattr(L, 'headp', None) or L.uvw is not None: continue
                if getattr(L, 'haunch', None) is not None:
                    m = (c.own == i) & ~c.ring & L.haunch; G |= m; T[m] = self.haunch(c, m, U, V, ix)[m]; worn.add(i); continue
                if not np.isin(L.kind, [DR.K_UP, DR.K_LOW, DR.K_THIGH, DR.K_HIND]).any(): continue
                for q in self.legs(c, L, i, ix, fx):
                    G |= q.m; worn.add(i); up = q.m & q.near & np.isin(L.kind, [DR.K_UP, DR.K_THIGH]) & self.R(U, V); self.leg(q); T[q.m] = q.T[q.m]
                    if not L.elbow: T[up] = B[up]                                  # an arm held up is all sleeve
        c.G, c.T = G, T; c.out[G] = A[T[G]]
        if c.spin: e = c.layers[c.b].edge; put(c, e & G, P['fold']); e[G] = False
        skin = (c.own == c.b) & ~c.ring & ~G & (c.out[..., 3] > 0) & ((c.part == 0) if c.spin else True); hem = G & n4(skin) & (c.own == c.b)
        if c.spin: hem &= c.part == 0
        c.out[hem] = A[ix['hem']]
        grown = np.zeros((H, W), bool)
        for i in worn:                                                             # his outline: cloth-dark, softer where a leg crosses the cloth behind it
            r = self.line & (c.own == i) & n4(G & (c.own == i)); inner = r & ~n4((c.own < 0) | ((c.own >= 0) & ~G & ~self.line))
            put(c, r, P['out']); put(c, inner, P['fold'])
            if c.spin: continue
            if self.puffy:
                g = r & ~inner & n4(c.own < 0) & self.room(c); t = smear(c, T, G, i); s = g & (t >= 0); c.out[s] = A[t[s]]; grown |= s
        if c.spin and self.puffy:
            g = c.ring & (c.own == c.b) & n4(G) & n4(c.own < 0); t = smear(c, T, G, c.b); s = g & (t >= 0); c.out[s] = A[t[s]]; grown |= s
        if self.puffy:
            lt = grown & (np.roll(G, -1, 1) | np.roll(G, -1, 0)); self.edge(c, grown, lt); put(c, n4(grown) & (c.own < 0) & above_floor(c, DR.YY), P['out'])
        self.extras(c)
    def room(self, c): return above_floor(c, DR.YY)
    def edge(self, c, grown, light): pass
    def extras(self, c): pass
    def haunch(self, c, m, U, V, ix): return np.full((H, W), ix['a'])
    def q(self, m, off, al, near, ix, fx):
        q = type('Q', (), {})(); near = np.broadcast_to(near, (H, W)); q.m, q.off, q.al, q.near, q.spin, q.T, q.part = m, off, al, near, False, np.full((H, W), 0), None
        q.k = lambda n: np.where(near, ix[n], fx[n]); q.l = m & ~np.roll(m, 1, 1); q.r = m & ~np.roll(m, -1, 1); return q
    def legs(self, c, L, i, ix, fx):
        """every leg in this layer with its own coordinates: al = px up from the ankle, off = across it"""
        near = i > c.b; X, Y = DR.XX + .5, DR.YY + .5; seg = {k: [p for s_, p in L.segs if s_ == k] for k in range(1, 6)}; out = []; FR = [p for p in L.pastes if p['name'][0] == 'F']; HI = [p for p in L.pastes if p['name'] in ('HLOW', 'HMETA')]
        for k, p in enumerate(FR):
            x, y = DR.paw_local(p); a = 4.6; y = y + (p['name'] == 'FPAW_SM'); a = 4.0 if p['name'] == 'FPAW_SM' else 4.6; j = np.argmin((x - (a + 3.2)) ** 2 + (y - 2) ** 2)
            Q = [(j % W + .5, j // W + .5)] + [seg[n][k] for n in (2, 1, 3) if k < len(seg[n])]
            if len(Q) > 1: off, al = polyline(X, Y, Q); out.append((False, off, al, np.isin(L.kind, [DR.K_UP, DR.K_LOW]), Q))
        for k, p in enumerate(HI):
            x, y = DR.paw_local(p); j = np.argmin((x - 6.5) ** 2 + (y - .5) ** 2); Q = [(j % W + .5, j // W + .5)] + [seg[n][k] for n in (5, 4) if k < len(seg[n])]; h = L.kind == DR.K_HIND
            if len(Q) < 2: off, al = x - 7.5, 9 - y
            else: off, al = polyline(X, Y, Q); off, al = np.where(h, x - 7.5, off), np.where(h, 9 - y, np.maximum(al, 0) + 9)
            out.append((True, off, al, h | (L.kind == DR.K_THIGH) | (L.kind == DR.K_LOW), Q))
        res = []; own = (c.own == i) & ~c.ring; D_ = np.stack([np.abs(polyline(X, Y, o[4])[0]) if len(o[4]) > 1 else np.hypot(X - o[4][0][0], Y - o[4][0][1]) for o in out]) if out else None
        for k, (hind, off, al, kinds, Q) in enumerate(out):
            m = own & kinds & (al >= self.CUT); ln = m & L.fixed & n4(~L.mask) & (L.rgba[..., :3].astype(int).sum(-1) < 90); self.line |= ln; m &= ~ln
            if len(out) > 1: m &= np.where(np.stack([o[3] for o in out]), D_, 1e9).argmin(0) == k
            q = self.q(m, off, al, near, ix, fx); q.L, q.hind = L, hind; res.append(q)
        return res

# ================================================================ moon suit
MOON_ROWS = [['f6f8fb', 'dfe4ec', 'c0c8d4', '97a1b1', '4b5463', '1c212b', 'e5483b', 'a52a23', 'ffffff'],
             ['ff9a3c', 'f07d1c', 'cf5f0c', '9c4306', '5a2503', '220d01', 'f4f6f9', 'bcc3ce', 'ffc27f'],
             ['4d6fb0', '37568f', '27406f', '1a2d52', '101c36', '050a16', 'ffb42e', 'c07c0c', '88a4d8']]
MOON_V = swaps(*MOON_ROWS)('White', 'Orange', 'Navy')
MPAL = {k: hx(v) for k, v in zip(('hi', 'a', 'b', 'fold', 'hem', 'out', 'st', 'st2', 'w'), MOON_ROWS[0])}
class MoonSuit(FullSuit):
    """padded space suit: jointed legs with a stripe, a chest panel with blinking lights, a moon patch and a life-support pack on his back"""
    key, name = 'moonsuit', 'Moon suit'; puffy = True
    pal = {**MPAL, 'g1': hx('d3d8e0'), 'g2': hx('a9b1bf'), 'g3': hx('7c8697'), 'g4': hx('535c6b'), 'k': hx('262c38'), 'rd': hx('ff4a3d'), 'gr': hx('3fe07a'), 'bl': hx('35b6ff'), 'of': hx('3c4452'), 'n1': hx('1d3f8c'), 'n2': hx('122a63'), 'mo': hx('ffe9a3'), 'mo2': hx('e2bd5e')}
    variants = MOON_V; FAR = {'hi': 'b', 'a': 'b', 'b': 'fold', 'w': 'a', 'st': 'st2'}
    F = [(41.8, 41.0), (39.8, 46.0), (35.6, 51.0), (30.4, 54.0), (22.4, 54.6)]
    R = staticmethod(region([*F, (18, 58), (20.0, 70), (28.0, 78), (50, 84), (80, 84), (90, 70), (90, 50), (78, 40), (66, 36), (54, 36)]))
    PATCH = ["..nnnnn..", ".nmmnnsn.", "nmMnnnnnn", "nmMnnnnsn", "nmmMnnnnn", ".nmmmmmn.", "..ddddd.."]
    def body(self, U, V, t, ix, c):
        T = np.full(U.shape, ix['a']); T[t < .30] = ix['hi']; T[t > .66] = ix['b']; T[(t > .05) & (t < .14)] = ix['w']
        for p in ([(46.8, 50), (45.6, 56), (46.8, 64)], [(63.8, 50), (64.6, 56), (63.4, 63)]): d = seg_dist(U, V, p); T[np.abs(d) < .55] = ix['fold']; T[(np.abs(d) >= .55) & (np.abs(d) < 1.5) & (d < 0) & (t < .7)] = ix['hi']      # padded sections
        T[(np.abs(V - 63.4 + (U - 55) * .05) < .5) & (U > 47) & (U < 63)] = ix['fold']
        i, j = np.floor(V - 52.6).astype(int), np.floor(U - 50.8).astype(int); cols = {'n': 'n1', 'd': 'n2', 'm': 'mo', 'M': 'mo2', 's': 'w'}
        for r, row in enumerate(self.PATCH):
            for k, ch in enumerate(row):
                if ch != '.': T[(i == r) & (j == k)] = ix[cols[ch]]
        return T
    def leg(self, q):
        T, k = q.T, q.k; T[:] = k('a'); T[q.l] = k('hi')[q.l]; T[q.r] = k('b')[q.r]
        r = np.floor(q.al).astype(int); j = (r >= (9 if q.spin or not q.hind else 99)) & (np.mod(r, 3) == 0); T[j] = k('fold')[j] if not q.spin else k('b')[j]                       # bellows
        s = ((r == 5) | (r == 6)) & (np.abs(q.off) < 4.2); T[s] = k('st')[s]; T[s & q.r] = k('st2')[s & q.r]
        e = r == int(self.CUT); T[e] = k('b')[e]
    def haunch(self, c, m, U, V, ix):
        T = np.full((H, W), ix['a']); y = np.nonzero(m.any(1))[0]
        if len(y): f = (DR.YY - y.min()) / max(1, y.max() - y.min()); T[f < .4] = ix['hi']; T[f > .75] = ix['b']; T[(np.floor(DR.YY) == y.min() + 6)] = ix['b']
        return T
    def edge(self, c, g, l): pass
    def extras(self, c):
        P = self.pal; bl = c.f / max(c.fps, 1); on = [(bl * 1.0 + .0) % 1 < .5, (bl * .5 + .3) % 1 < .5]
        if c.spin: return self.spin3(c, on)
        free = (c.own <= c.b); room = free & above_floor(c, DR.YY)
        # chest panel
        x, y = c.fwd([(28.6, 62.4)])[0]; was = c.out.copy(); stamp(c, ["kkkkk", "krkgk", "kkkkk", "kbbwk"], {'k': P['g4'], 'r': P['rd' if on[0] else 'of'], 'g': P['gr' if on[1] else 'of'], 'b': P['bl'], 'w': P['g1']}, int(round(x)) - 2, int(round(y)) - 2)
        off = (c.out != was).any(-1) & ~(c.G & (c.own == c.b) & (getattr(c.layers[c.b], 'lower', 0) < .35)); c.out[off] = was[off]                 # only where his chest shows
        # life-support pack, stiff on his back
        if c.grav > 0:
            X, Y = stiff(c, (49, 49), (62, 49)); x, y = X - 55.8, Y - 42.6; w, h = 8.6, 7.2
            box = (np.abs(x) / w) ** 6 + (np.abs(y) / h) ** 6 < 1; T = np.full(X.shape, 0); names = ['g1', 'g2', 'g3', 'g4', 'w', 'st', 'k']; ix = {n: i for i, n in enumerate(names)}
            T[:] = ix['g2']; T[y < -h + 2.6] = ix['g1']; T[y < -h + 1.2] = ix['w']; T[(y > h - 2.4) | (x > w - 1.8)] = ix['g3']
            T[(np.abs(y + 1.6) < .55)] = ix['g4']; T[(np.abs(x + 4.6) < 1.05) & (y > -.2) & (y < 4.2)] = ix['st']; T[(x > -1.2) & (x < 5.4) & (y > .2) & (y < 4.2) & (np.mod(np.floor(y + 20), 2) == 0)] = ix['g4']
            m = box & room; A = np.array([(*P[n], 255) for n in names], np.uint8); put(c, n4(m) & ~m & room, P['out']); c.out[m] = A[T[m]]
            # hose from the pack to the neck ring
            Q = c.fwd([(48.2, 46.0), (45.4, 50.4), (42.4, 52.4), (39.4, 52.6)]); d, _ = polyline(DR.XX + .5, DR.YY + .5, curve([tuple(q) for q in Q])); hs = (c.own == c.b) & ~c.ring & ~m & c.G; put(c, hs & (np.abs(d) < 1.6), P['g4']); put(c, hs & (np.abs(d) < .75), P['bl'])
    def spin3(self, c, on):
        names = list(self.pal); ix = {n: i for i, n in enumerate(names)}; Pt, T = [], []; s = np.arange(-1, 1.001, .045); a, b = np.meshgrid(s, s); a, b = a.ravel(), b.ravel(); o = np.ones_like(a); cx, cy, wx, wy, wz = 55.8, 43.0, 8.4, 6.8, 7.0
        def face(x, y, z, t): Pt.append(np.stack([cx + wx * x, cy + wy * y, wz * z], 1)); T.append(t)
        for z in (1, -1):
            t = np.full(a.shape, ix['g2']); t[b < -.7] = ix['g1']; t[b > .75] = ix['g3']; t[np.abs(b + .25) < .09] = ix['g4']; t[(np.abs(a + .5) < .14) & (b > 0) & (b < .6)] = ix['st']; face(a, b, o * z, t)
        for x in (1, -1): t = np.full(a.shape, ix['g2' if x < 0 else 'g1']); t[a > .75] = ix['g3']; t[np.abs(a + .25) < .09] = ix['g4']; t[(np.abs(b) < .6) & (a > .05) & (a < .6)] = ix['g3']; face(o * x, a, b, t)
        face(a, -o, b, np.full(a.shape, ix['w'])); cloud(c, np.concatenate(Pt), np.concatenate(T), self.pal, self.pal['out'], bias=2.0)
        Pt, T = [], []; u, v = np.meshgrid(np.arange(-3.4, 3.41, .25), np.arange(0, 4.6, .25)); u, v = u.ravel(), v.ravel()
        t = np.full(u.shape, ix['g4']); t[(np.abs(v - 1.4) < .6) & (np.abs(u + 1.6) < .7)] = ix['rd' if on[0] else 'of']; t[(np.abs(v - 1.4) < .6) & (np.abs(u - 1.6) < .7)] = ix['gr' if on[1] else 'of']; t[(v > 2.7) & (v < 3.8) & (np.abs(u) < 2.4)] = ix['bl']
        cloud(c, np.stack([np.full(u.shape, 24.4), 60.4 + v, u], 1), t, self.pal, self.pal['fold'], bias=3.0)

class MoonHelmet(Item):
    """clear bubble helmet on a metal neck ring, its gold sun visor pushed up"""
    slot, key, name = 'head', 'moonhelmet', 'Moon helmet'
    pal = dict(gl=glass((196, 226, 246, 34)), gl2=glass((168, 206, 234, 62)), li=glass((255, 255, 255, 215)), li2=glass((255, 255, 255, 110)), rim=glass((226, 240, 250, 205)), ed=glass((62, 84, 108, 235)),
               au=glass((255, 190, 58, 178)), au2=glass((222, 136, 22, 190)), au3=glass((255, 236, 160, 225)), r1=hx('eef1f6'), r2=hx('b4bcc9'), r3=hx('79839a'), r4=hx('eb5140'), ro=hx('232936'))
    G = {'side': (16.4, 30.4, 19.4), 'front': (17.5, 15.6, 19.4), 'rear': (10.0, 14.6, 18.6)}
    def paint(self, c):
        h = c.head; cx, cy, r = self.G[h.fam]; X, Y = h.X - cx, h.Y - cy; room = hroom(c); P = self.pal; YP, XP = np.mgrid[-PAD:H + PAD, -PAD:W + PAD] + .5
        q = np.hypot(X, Y) / r; ring = np.zeros_like(room)
        if c.spin:
            U, V = np.nan_to_num(c.U, nan=99), np.nan_to_num(c.V, nan=99); d = ((U - 24.5) * 8.6 + (V - 53.2) * 15) / 17.3; bd = (c.own == c.b) & ~c.ring & (c.part == 0) & (U < 46) & (V < 62)
            ring = padm(bd & (np.abs(d - .6) < 1.9)); D_ = padm(np.where(bd, d - .6, 99), 99.0); cut = padm((c.own == c.b) & ~(bd & (d < .6))); rr = padm(c.ring & (c.own == c.b)) & n4(ring)
            top = room; room = top | ((padm(bd & (d < .6)) | ring | rr) & (padm(c.own == c.b)))              # his neck is inside the glass, the ring round it
            c.layers[c.b].edge[(ring | rr)[PAD:-PAD, PAD:-PAD]] = False
        else:
            L = [np.array(p) for p in neck_pts(c)]; a, b = L[0], L[-1]; e0, e1 = L[0] - L[4], L[-1] - L[-5]; e0, e1 = e0 / (np.hypot(*e0) or 1), e1 / (np.hypot(*e1) or 1)
            Q = [tuple(a + e0 * 60), tuple(a + e0 * 2.6)] + [tuple(p) for p in L] + [tuple(b + e1 * 2.6), tuple(b + e1 * 60)]
            D_ = seg_dist(XP, YP, Q[1:-1]) - .4; mid = (a + b) / 2; N = np.hypot(*(b - a)) / 2 + 3.0; near = np.hypot(XP - mid[0], YP - mid[1])
            t = ((XP - a[0]) * (b - a)[0] + (YP - a[1]) * (b - a)[1]) / max((b - a) @ (b - a), 1); far_ = D_ > 0
            ring = (np.abs(D_) < 1.9) & (near < N) & padm(((c.own == c.b)) | (c.near & (c.kind == DR.K_UP)) | (c.own < c.b), True) & above_floor(c, PY)
            S = seg_dist(XP, YP, [Q[0], Q[-1]] if False else Q); cut = (S > .4) & (near < N + 26) & padm(c.own >= 0); rr = np.zeros_like(ring)
        in_ = (q < 1) & ~cut & ~ring & room; W_ = lambda m, n: hput(c, m, P[n])
        W_(in_, 'gl'); W_(in_ & (np.hypot(X + 2.5, Y + 3) / r > .93), 'gl2')
        side = h.fam == 'side'; f = X if h.fam != 'rear' else X
        # the gold visor, pushed up over his crown
        yv = Y - (X * .10 if side else 0) - (X / r) ** 2 * 2.4; v = in_ & (yv < -12.6); W_(v, 'au'); W_(v & (X > 4), 'au2'); W_(v & (yv > -13.8), 'au2'); W_(v & (np.abs(q - .80) < .045) & (X < 0) & (X > -9), 'au3')
        # shine
        an = np.degrees(np.arctan2(-Y, X)); W_(in_ & ~v & (np.abs(q - .83) < .055) & (an > 152) & (an < 180), 'li'); W_(in_ & ~v & (np.abs(q - .83) < .05) & (an > -178) & (an < -168), 'li'); W_(in_ & ~v & (np.abs(q - .84) < .03) & (an > -40) & (an < -8), 'li2')
        W_(in_ & (q > 1 - 1.05 / r) & (Y < 6), 'rim'); out = n4(in_) & ~in_ & (q >= .98) & ~cut & ~ring & room; W_(out, 'ed')
        W_(ring & room, 'r2'); W_(ring & room & (D_ < -.6), 'r1'); W_(ring & room & (D_ > .7), 'r3')
        if not c.spin: k = np.floor(t * 12).astype(int); W_(ring & room & (np.abs(D_) < 1.2) & (k == 5), 'r4')
        ro = n4(ring) & ~ring & room & (padm(c.own <= c.b, True)) & ~in_; W_((ro & ~padm(c.own == c.b)) | (ro & (D_ > 0)) | rr, 'ro')

class MoonBoots(Shoe):
    """big padded moon boots with a ribbed rubber sole and a strap"""
    slot, key, name = 'paws', 'moonboots', 'Moon boots'
    pal = {'k': MPAL['out'], 'h': MPAL['hi'], 'a': MPAL['a'], 'r': MPAL['b'], 'd': MPAL['fold'], 's1': hx('6fa4e6'), 's2': hx('3f73bd'), 's3': hx('274c86'), 'st': hx('6a7384'), 'st2': hx('4a5262'), 'w': MPAL['w']}
    variants = {k: (l, {a: b for a, b in m.items() if a not in (MOON_ROWS[0][4], MOON_ROWS[0][6], MOON_ROWS[0][7])}) for k, (l, m) in MOON_V.items()}
    for _k, _s in (('orange', ('8d95a3', '626b7b', '404857')), ('navy', ('ffd07a', 'e79a1e', 'a4660a'))): variants[_k][1].update(zip(('6fa4e6', '3f73bd', '274c86'), _s))
    FAR = {'w': 'a', 'h': 'a', 'a': 'r', 'r': 'd', 's1': 's2', 's2': 's3', 'st': 'st2'}; TOP = -4; SIDE = 6.5; BACK = 3.2; TOPV = 81.0
    def style(q, s):
        c, k, rows, x = s.c, s.k, s.rows, s.x; free = s.free & ~s.floor
        big = s.m | (n4(s.m) & free & (rows >= q.TOP)); big |= n4(big) & free & (rows >= 1) & (rows <= 6) & s.foot & (x < s.toe + 3)
        line = n4(big) & free & ~big; l, r = big & ~np.roll(big, 1, 1), big & ~np.roll(big, -1, 1)
        put(c, big, k('a')); put(c, l | (np.roll(l, 1, 1) & big), k('h')); put(c, r, k('r')); put(c, big & (rows == 2) & (x < s.toe + 4), k('w'))
        put(c, big & (rows == 4), k('r')); put(c, big & (rows == 0), k('st')); put(c, big & (rows == -3), k('d'))
        so = big & (rows >= 5); put(c, so, k('s2')); put(c, so & (rows == 5), k('s1')); put(c, so & (rows >= 6) & (np.mod(np.floor(x + 40), 3) == 0), k('s3')); put(c, line, k('k'))
        put(c, s.m & s.line & (rows >= 8), k('k'))
    def turn(q, s):
        c, P, v = s.c, q.pal, s.v; free = c.own < 0; m = s.m; g = c.ring & (c.own == c.b) & n4(m); g[c.floor + 1:] = False; big = m | g; vv = np.where(m, v, DR.YY)
        put(c, big, P['r']); put(c, big & s.near, P['a']); put(c, big & ~np.roll(big, 1, 1) & s.near, P['h']); put(c, big & ~np.roll(big, -1, 1), P['d'])
        put(c, m & (np.floor(v) == 85), P['st']); put(c, m & (np.floor(v) == 82), P['d']); put(c, m & (v > 88.6), P['s1']); put(c, m & (v > 89.8), P['s2']); l = n4(big) & free; l[c.floor + 1:] = False; put(c, l, P['k'])

# ================================================================ classic suit
CLS_ROWS = [['4b6cac', '33508a', '253c6c', '17284d', '081026', '6585c8', '192a50'],
            ['5a6074', '434859', '313543', '20232d', '0d0f17', '7d849b', '23262f'],
            ['f0dfba', 'dcc59a', 'bfa577', '8d7549', '3a2d14', 'f8ebcd', 'a88e60']]
class ClassicSuit(FullSuit):
    """plain two-piece suit: jacket with lapels and two buttons, white shirt, pocket square, creased trousers"""
    key, name = 'classicsuit', 'Classic suit'
    pal = {**{k: hx(v) for k, v in zip(('hi', 'a', 'b', 'fold', 'out', 'lap', 'lap2'), CLS_ROWS[0])}, 'w1': hx('fcfcf9'), 'w2': hx('dadde6'), 'w3': hx('a8acba'), 'hem': hx('d9dce5'), 'bt': hx('0f1118')}
    variants = swaps(*CLS_ROWS)('Navy', 'Charcoal', 'Beige'); FAR = {'hi': 'b', 'a': 'b', 'b': 'fold', 'w1': 'w2', 'w2': 'w3', 'lap': 'b'}
    F = [(41.6, 41.0), (39.6, 46.0), (35.4, 50.9), (30.2, 53.8), (22.4, 54.4)]; LAP = [(35.8, 53.0), (32.6, 58.6), (28.6, 68.0)]
    R = staticmethod(region([*F, (18, 58), (20.0, 70), (28.0, 78), (50, 84), (80, 84), (90, 70), (90, 50), (78, 40), (66, 36), (54, 36)]))
    def body(self, U, V, t, ix, c):
        F, LAP = curve(self.F)[::-1], curve(self.LAP); T = np.full(U.shape, ix['a']); T[t < .16] = ix['hi']; T[t > .74] = ix['b']
        r = 69.0 - np.maximum(V - 54, 0) * .22 - U; T[(r < 1) & (r >= 0)] = ix['lap2']; T[(r < 0) & (r > -1.1)] = ix['fold']; T[(r < -1.1) & (t > .6)] = ix['b']                 # the jacket ends over the trousers
        T[np.abs(seg_dist(U, V, [(48.4, 50), (47.2, 56), (48.4, 64)])) < .5] = ix['fold']
        T[np.abs(seg_dist(U, V, [(55.4, 60.0), (63.0, 59.2)])) < 1.0] = ix['fold']; T[np.abs(seg_dist(U, V, [(55.4, 59.0), (63.0, 58.2)])) < .5] = ix['hi']
        L = seg_dist(U, V, LAP)
        if c.spin: L = np.where(U < 40, 4.8 - np.maximum(V - 56, 0) * .42 - np.abs(np.nan_to_num(c.Z)), -9)
        front = L > 0; lap = (L <= 0) & (L > -3.8); T[lap] = ix['lap']; T[(L <= -3.8) & (L > -4.8)] = ix['lap2']; T[lap & (L < -2.9)] = ix['hi']; T[lap & (np.abs(V - 60.2) < .6)] = ix['lap2']
        T[front] = ix['w1']; T[front & ((t > .8) | (L < .9))] = ix['w2']; T[front & (np.mod(np.floor(V), 3) == 1) & (np.abs(U - 26.4) < .8)] = ix['w3']
        x0, y0 = 40.8, 56.6; T[(U >= x0) & (U < x0 + 5.4) & (np.abs(V - y0 - .5) < .5)] = ix['lap2']; T[(U >= x0) & (U < x0 + 5.4) & (V < y0) & (V >= y0 - 1.1)] = ix['w1']                # a flat square in the pocket
        d = np.abs(seg_dist(U, V, F)); T[d < 3.6] = ix['w1']; T[(d >= 2.6) & (d < 3.6)] = ix['w2']; T[(d >= 3.6) & (d < 6.6) & ~front] = ix['lap']; T[(d >= 6.6) & (d < 7.5) & ~front & (U > 36)] = ix['lap2']; T[(d >= 3.6) & (d < 4.4) & ~front] = ix['fold']
        return T
    def leg(self, q):
        T, k = q.T, q.k; T[:] = k('a'); T[q.r] = k('b')[q.r]; T[q.l] = k('hi')[q.l]; r = np.floor(q.al).astype(int)
        if q.spin: return
        if q.hind: m = np.abs(q.off + .2) < .6; T[m & ~q.r & ~q.l] = k('hi')[m & ~q.r & ~q.l]; e = r == 3; T[e] = k('fold')[e]                                                            # crease, trouser hem
        else: e = (r >= 3) & (r <= 4); T[e] = k('w1')[e]; T[e & q.r] = k('w2')[e & q.r]; e = r == 5; T[e] = k('fold')[e]                                                              # shirt cuff
    def haunch(self, c, m, U, V, ix):
        T = np.full((H, W), ix['a']); y = np.nonzero(m.any(1))[0]
        if len(y): f = (DR.YY - y.min()) / max(1, y.max() - y.min()); T[f < .22] = ix['hi']; T[f > .72] = ix['b']
        return T
    def extras(self, c):
        if c.spin: return
        for p in ((32.4, 64.4), (31.0, 68.2)):                                      # two buttons where the lapels meet
            x, y = c.fwd([p])[0]; x, y = int(x), int(y)
            if 0 <= x < W and 0 <= y < H and c.own[y, x] == c.b and c.G[y, x]: c.out[y, x] = (*self.pal['bt'], 255)

# ================================================================ tracksuit
TRK_ROWS = [['5aa0ff', '2b74e8', '1c55b8', '133c86', '081c42', '0e2c66'],
            ['5a5d6c', '363945', '262832', '181a21', '08090c', '111218'],
            ['ff7468', 'e0342f', 'ae1f22', '7a1118', '30040a', '5a0b12']]
class Tracksuit(FullSuit):
    """tracksuit: zip-up top with a stand-up collar, a white stripe down his side and every leg, ribbed cuffs, a bone on the chest"""
    key, name = 'tracksuit', 'Tracksuit'
    pal = {**{k: hx(v) for k, v in zip(('hi', 'a', 'b', 'fold', 'out', 'rb'), TRK_ROWS[0])}, 'w1': hx('fdfdff'), 'w2': hx('ccd2e2'), 'w3': hx('9199b0'), 'hem': hx('f2f4fb'), 'z': hx('dfe3ea')}
    variants = swaps(*TRK_ROWS)('Blue', 'Black', 'Red'); FAR = {'hi': 'b', 'a': 'b', 'b': 'fold', 'w1': 'w2', 'w2': 'w3'}
    LINE = curve([(41, 58.6), (47, 57.0), (55, 56.0), (62, 55.8), (67.6, 57.0), (70.6, 60.6), (71.4, 66), (71.6, 71), (73.4, 78)])
    BONE = ["#...#", "#####", "#...#"]
    def body(self, U, V, t, ix, c):
        F = curve(self.F)[::-1]; T = np.full(U.shape, ix['a']); T[t < .2] = ix['hi']; T[t > .72] = ix['b']
        T[np.abs(seg_dist(U, V, [(46.8, 50), (45.6, 56), (46.8, 64)])) < .5] = ix['fold']
        r = 66.6 - np.maximum(V - 54, 0) * .22 - U; w = (r < 1.6) & (r > -1.4); T[w] = ix['rb']; T[w & (np.mod(np.floor(V), 2) == 0)] = ix['b']
        d = seg_dist(U, V, self.LINE); m = (np.abs(d) < 1.05) & ~w & (U > 41); T[m] = ix['w1']; T[m & (d > .3)] = ix['w2']
        z = (np.abs(np.nan_to_num(c.Z)) < .8) & (U < 40) if c.spin else np.abs(seg_dist(U, V, curve([(30.6, 56.0), (28.6, 62), (28.4, 71)]))) < .6
        T[z] = ix['z']; T[z & (np.mod(np.floor(V), 2) == 0)] = ix['w3']
        d = np.abs(seg_dist(U, V, F)); e = d < 3.8; T[e] = ix['a']; T[e & (d > 2.6)] = ix['b']; T[d < 1.0] = ix['w1']; T[(d >= 3.8) & (d < 4.7)] = ix['fold']
        i, j = np.floor(V - 57.2).astype(int), np.floor(U - 34.4).astype(int)
        for a, row in enumerate(self.BONE):
            for k, ch in enumerate(row):
                if ch == '#': T[(i == a) & (j == k)] = ix['w1']
        return T
    def leg(self, q):
        T, k = q.T, q.k; T[:] = k('a'); T[q.r] = k('b')[q.r]; T[q.l] = k('hi')[q.l]; r = np.floor(q.al).astype(int)
        if not q.spin and q.near.all(): m = (np.abs(q.off) < 1.0); T[m] = k('w1')[m]; T[m & np.roll(~m, -1, 1)] = k('w2')[m & np.roll(~m, -1, 1)]
        e = (r <= 5) if not q.spin else (r <= 5); T[e] = k('rb')[e]; e &= np.mod(np.floor(DR.XX), 2) == 0; T[e] = k('b')[e]
    def haunch(self, c, m, U, V, ix):
        T = np.full((H, W), ix['a']); y, x = np.nonzero(m)
        if len(y):
            f = (DR.YY - y.min()) / max(1, y.max() - y.min()); T[f < .24] = ix['hi']; T[f > .74] = ix['b']; d = np.hypot((DR.XX - x.min() - 11) / 1.1, DR.YY - y.min() - 13) - 7.6; s = (np.abs(d) < 1.0) & (DR.YY < y.min() + 13); T[s] = ix['w1']; T[s & (d < -.2)] = ix['w2']
        return T

FOURTH = [MoonSuit(), MoonHelmet(), MoonBoots(), ClassicSuit(), Tracksuit()]
BYKEY.update({i.key: i for i in FOURTH}); ITEMS.extend(FOURTH)
SET4 = dict(moon=['moonboots', 'moonsuit', 'moonhelmet'], classic=['classicsuit'], track=['tracksuit'])
