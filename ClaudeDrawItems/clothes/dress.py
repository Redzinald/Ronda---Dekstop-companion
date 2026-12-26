"""Dress Ronda: hooks into the repo's own renderer (dog.Layer / dog.compose), so clothes follow his body in every
clip. For each drawn frame it knows where every pixel sits on the standing dog ("rest" coordinates: his standing
sprite), however he is bent, pitched, flattened or turned; an item is painted in rest coordinates.
Import this before any of the clip modules."""
import sys, math
import os
GEN = os.environ.get('RONDA_GEN', os.path.dirname(os.path.dirname(os.path.abspath(__file__))))   # the repo's ClaudeDrawItems folder
if GEN not in sys.path: sys.path.insert(0, GEN)
import numpy as np
import dog as D

H = W = 96
PAD = 16                # hats, cones and a party blowout may stick out of his frame by this much
YY, XX = np.mgrid[0:H, 0:W].astype(float)
CXY = np.stack([XX.ravel() + .5, YY.ravel() + .5], 1)          # pixel centres

# ---------------------------------------------------------------- thin-plate warps
def _phi(d2): return np.where(d2 > 1e-12, d2 * np.log(np.maximum(d2, 1e-12)), 0.0)
class TPS:
    def __init__(self, src, dst, lam=0.5):
        s = np.asarray(src, float); t = np.asarray(dst, float); n = len(s)
        K = _phi(((s[:, None] - s[None]) ** 2).sum(-1)) + lam * np.eye(n)
        P = np.concatenate([np.ones((n, 1)), s], 1)
        A = np.zeros((n + 3, n + 3)); A[:n, :n] = K; A[:n, n:] = P; A[n:, :n] = P.T
        self.s = s; self.w = np.linalg.solve(A, np.concatenate([t, np.zeros((3, 2))]))
    def __call__(self, p):
        p = np.asarray(p, float).reshape(-1, 2)
        K = _phi(((p[:, None] - self.s[None]) ** 2).sum(-1))
        return K @ self.w[:-3] + np.concatenate([np.ones((len(p), 1)), p], 1) @ self.w[-3:]

DRAG_REST = [(36, 40), (40, 45), (45, 47.2), (52, 46.9), (62, 47.3), (71, 50.8), (76.5, 57.5), (77, 62), (74, 68), (67, 70.5),
             (60, 65.5), (49, 66.3), (36.5, 70.3), (27.5, 66.5), (25.4, 56), (28.5, 48.5)]
SIT_REST = [(36, 40), (39, 44), (42, 47.4), (47.3, 47), (54, 47), (61, 47.3), (68, 49), (73, 52.4), (76, 56.5), (77, 60.5), (76, 65), (67, 70.5),
            (60.5, 65.6), (52, 65.5), (41, 69.5), (33, 70.2), (27.2, 65.5), (25.5, 59), (26.6, 52), (29.5, 47), (32.5, 43.5)]     # poses3.SIT_SIL
TRUNK = [(31, 57), (30, 63), (36, 53), (36, 59), (34, 67), (38.6, 67), (43, 52), (43, 60), (50, 53), (50, 61), (58, 54), (66, 58),
         (45, 42), (51, 41), (58, 41.5)]                       # standing points inside his trunk, and just above his back (a handle)
_run_rest = None
def rest_points(n):
    global _run_rest
    import poses3 as P
    if n == 25: return P.STAND_SIL
    if n == 16: return DRAG_REST
    if n == 21: return SIT_REST
    if n == 29:
        if _run_rest is None:
            import run as R, anim as A
            grabbed = []
            orig = R.spline
            def sp(pts, *a, **k): grabbed.append(list(pts)); return orig(pts, *a, **k)
            R.spline = sp
            try: R.body_layer(R.Body(), A.HEAD_AT, 0.0)
            finally: R.spline = orig
            _run_rest = grabbed[0]
        return _run_rest
    raise ValueError(n)

# ---------------------------------------------------------------- recording layer
K_BODY, K_UP, K_LOW, K_THIGH, K_PAW, K_HIND, K_OTHER = 1, 2, 3, 4, 5, 6, 7
_Layer = D.Layer
class Layer(_Layer):
    def __init__(self, *a, **k):
        super().__init__(*a, **k)
        self.kind = np.zeros((H, W), np.uint8); self.pts = None; self.pastes = []; self.uvw = None; self.headp = None; self.segs = []; self.elbow = None
    def shape(self, poly, tex, salt=0, at=(0, 0)):
        m = D.rasterize(poly); super().fill(m, tex, salt, at)
        if salt in (1, 2, 3, 4, 5) and self.pts is None: self.segs.append((salt, tuple(np.mean(poly, 0))))       # the legs' bones: 1 forearm, 2 pastern, 3 upper arm, 4 thigh, 5 shin
        if tex == 'coat' and salt == 7:
            self.pts = [tuple(p) for p in poly[::8]]; self.kind[m] = K_BODY
        elif self.pts is not None: self.kind[m] = K_BODY
        elif salt in (1, 2, 5):
            self.kind[m] = K_LOW
            if salt == 2: self.shin = np.mean(poly, 0)
        elif salt == 3: self.kind[m] = K_UP
        elif salt == 4: self.kind[m] = K_THIGH
        else:
            self.kind[m] = K_OTHER
            if salt in (13, 14): self.haunch = self.mask.copy()                 # his folded hind leg when he sits: its own layer
    def _which(self, img):
        for name in ('FPAW_BIG', 'FPAW_SM', 'HLOW', 'HPAW'):
            if img is getattr(D, name): return name
        import poses3 as P
        return 'HMETA' if img is getattr(P, 'HMETA', None) else None
    def paste(self, img, pivot, target, ang=0.0, flipx=False, flipy=False, shade=1.0):
        before = self.mask.copy(); r0 = self.rgba.copy()
        super().paste(img, pivot, target, ang, flipx, flipy, shade)
        n = self._which(img)
        ch = self.fixed & ((self.rgba != r0).any(-1) | ~before)
        if n:
            self.kind[ch] = K_PAW if n.startswith('FPAW') else K_HIND
            self.pastes.append(dict(name=n, piv=pivot, at=target, ang=ang, dark=shade != 1.0, lean=False))
        else:
            self.kind[ch] = K_OTHER
            if not flipy and img is not D.TAIL and img.shape[0] > 15:
                global VIEW
                self.headp = dict(view=VIEW, piv=pivot, at=target, ang=ang, lean=False, flip=False); VIEW = ('side', 0.0)
    def paste_leaning(self, img, pivot, target, ang, shade=1.0):
        before = self.mask.copy(); r0 = self.rgba.copy()
        super().paste_leaning(img, pivot, target, ang, shade)
        n = self._which(img)
        ch = self.fixed & ((self.rgba != r0).any(-1) | ~before)
        self.kind[ch] = K_HIND
        if n: self.pastes.append(dict(name=n, piv=pivot, at=target, ang=ang, dark=shade != 1.0, lean=True))
    def held_up(self, before, at, ang, elbow, wrist):
        """high_five.py's paw, just pasted: footwear goes on it like on his own paw turned toes up, sleeves start at its elbow"""
        self.kind[self.mask & self.fixed & ~before] = K_PAW; self.elbow = elbow; self.shin = (np.array(elbow) + wrist) / 2
        self.pastes.append(dict(name='FPAW_BIG', piv=D.FPAW_BIG_PIV, at=at, ang=90 + ang, dark=False, lean=False))
D.Layer = Layer
VIEW = ('side', 0.0)     # which head drawing was made last: side / st (muzzle shortened k) / ht (turned from face-on, deg) / back / rear

def paw_local(p):
    """paw-image coordinates (continuous, pixel i covers i..i+1) of every canvas pixel for a paste"""
    px, py = p['piv']
    if p['lean']:
        lean = math.tan(math.radians(p['ang']))
        ox, oy = math.floor(p['at'][0] - px + .5), math.floor(p['at'][1] - py + .5)
        sy = YY - oy; dx = np.floor((py - sy) * lean + .5)
        return XX - ox - dx + .5, sy + .5
    if abs(p['ang']) < 1e-6:                                                 # same rounding as Layer.paste
        return XX - round(p['at'][0] - px) + .5, YY - round(p['at'][1] - py) + .5
    ax, ay = round(p['at'][0]), round(p['at'][1])                             # rotsprite turns it about a whole-pixel pivot
    a = math.radians(-p['ang']); X, Y = XX + .5 - ax, YY + .5 - ay
    return round(px) + X * math.cos(a) - Y * math.sin(a), round(py) + X * math.sin(a) + Y * math.cos(a)

# ---------------------------------------------------------------- compose, with clothes
ITEM = None            # the item being drawn (an object with .paint(ctx)); None = plain
GRAV = 1               # -1 while he lies on his back (that frame is drawn upright, then flipped)
CALL = 0               # counts dressed frames (for the tag's swing)
HANDS, HAND_I = [], 0
CLIP = ('idle_loop', 12, 8)      # name, frames, fps of the clip being drawn
SWING = {}             # how a loose thing on his collar swings, per dressed frame (rad)
LIFT = []              # how far the app has lifted his window on each frame of the clip (moveUpPxPerFrame): the floor is that much lower in it
FRAME = {}            # drawing -> animation frame, for clips that draw in another order than they play
MIRRORED = set()      # dressed frames that the clip mirrors afterwards (writing has to be drawn the other way)
EXTRA = []             # pixels outside the 96 px frame, per dressed frame
SPIN = None            # yaw, curl, dy of a 3-D frame
_compose = D.compose

def owners(layers):
    own = np.full((H, W), -1); ring_ = np.zeros((H, W), bool); occ = np.zeros((H, W), bool)
    for i, L in enumerate(layers):
        m = L.mask
        if not m.any(): continue
        lum = L.rgba[..., 0] * .3 + L.rgba[..., 1] * .59 + L.rgba[..., 2] * .11
        ring = D._dil(m & (~L.fixed | (lum > 30))) & ~m
        if not L.sep: ring &= ~occ
        ring &= ~L.merge
        own[ring] = i; ring_[ring] = True; occ |= ring
        own[m] = i; ring_[m] = False; occ |= m
    return own, ring_

class Ctx: pass
class Head:
    """his head on this frame: X, Y = head-picture coordinates of every canvas pixel; pt() goes the other way.
    psi = which way it faces: 0 side (left), 90 at you, -90 away; flip = mirrored (facing right)"""
    def __init__(h, L, i):
        p = h.p = L.headp; h.i = i; h.L = L; h.kind, h.k = p['view']; h.flip = p['flip']
        g = np.mgrid[-PAD:H + PAD, -PAD:W + PAD].astype(float) + .5
        h.X, h.Y = h.local(g[1], g[0])
        h.mask = np.pad(L.mask, PAD)
        h.psi = {'side': 0.0, 'st': 100.0 * h.k, 'ht': 90.0 - h.k, 'back': -35.0, 'rear': -90.0}[h.kind]
        h.fam = 'front' if h.kind == 'ht' else 'rear' if h.kind == 'rear' else 'side'
        h.ang = p['ang'] * (-1 if h.flip else 1)
    def local(h, u, v):
        p = h.p
        if h.flip:
            import turn3d as T
            u = 2 * T.CX - u
        if abs(p['ang']) < 1e-6: return u - round(p['at'][0] - p['piv'][0]), v - round(p['at'][1] - p['piv'][1])
        a = math.radians(-p['ang']); X, Y = u - round(p['at'][0]), v - round(p['at'][1])
        return round(p['piv'][0]) + X * math.cos(a) - Y * math.sin(a), round(p['piv'][1]) + X * math.sin(a) + Y * math.cos(a)
    def pt(h, x, y):
        """head-picture point -> canvas"""
        p = h.p
        if abs(p['ang']) < 1e-6: u, v = x + round(p['at'][0] - p['piv'][0]), y + round(p['at'][1] - p['piv'][1])
        else:
            a = math.radians(p['ang']); dx, dy = x - round(p['piv'][0]), y - round(p['piv'][1])
            u, v = round(p['at'][0]) + dx * math.cos(a) - dy * math.sin(a), round(p['at'][1]) + dx * math.sin(a) + dy * math.cos(a)
        if h.flip:
            import turn3d as T
            u = 2 * T.CX - u
        return u, v

def compose(layers):
    out = _compose(layers)
    if ITEM is None: return out
    b = next((i for i, L in enumerate(layers) if getattr(L, 'pts', None) is not None or getattr(L, 'uvw', None) is not None), None)
    if b is None: return out
    c = Ctx(); c.layers, c.b, c.out, c.plain = layers, b, out.copy(), out
    c.own, c.ring = owners(layers); c.grav = GRAV; c.call = CALL
    B = layers[b]; c.spin = B.uvw is not None
    if c.spin:
        c.U, c.V, c.Z, c.part, c.zb = B.uvw; c.yaw = SPIN
        c.fwd = None
    else:
        rest = rest_points(len(B.pts))
        src, rest = list(B.pts), list(rest)
        if getattr(B, 'rig', None) is not None:              # the gallop: his chest and back keep their shape however low his neck goes
            src += [B.rig.T(p) for p in TRUNK]; rest += TRUNK
        uv = TPS(src, rest)(CXY)
        c.U, c.V = uv[:, 0].reshape(H, W), uv[:, 1].reshape(H, W); c.Z = np.full((H, W), 8.0)
        c.fwd = TPS(rest, src)
    c.kind = np.zeros((H, W), np.uint8)
    for i, L in enumerate(layers):
        s = (c.own == i) & ~c.ring; c.kind[s] = L.kind[s]
    c.near = np.isin(c.own, [i for i, L in enumerate(layers) if i > b and (L.kind > 0).any() and L.side])
    hi = next((i for i, L in enumerate(layers) if getattr(L, 'headp', None)), None)
    c.head = Head(layers[hi], hi) if hi is not None else None
    c.extra = np.zeros((H + 2 * PAD, W + 2 * PAD, 4), np.uint8)
    c.name, c.n, c.fps = CLIP; c.f = FRAME.get(CALL, min(CALL, c.n - 1)); c.sw = SWING.get(CALL, 0.0)
    c.floor = 92 + (LIFT[c.f] if LIFT else 0)                 # the floor's row in this frame
    ITEM.paint(c)
    free = out[..., 3] == 0                                    # nothing sticks through the floor
    low = np.nonzero(~free)[0].max() if (~free).any() else 92
    under = (YY > max(c.floor, low)) if GRAV > 0 else (YY < 43)
    c.out[under & free] = 0
    full = c.extra.copy(); full[PAD:-PAD, PAD:-PAD] = np.where((c.out != out).any(-1)[..., None], c.out, 0)
    EXTRA.append((full if c.extra.any() else None, out, GRAV))
    globals()['CALL'] = CALL + 1
    return c.out
D.compose = compose

# ---------------------------------------------------------------- the 3-D spin: keep each pixel's rest x, y, z
def hook_modules():
    import turn3d as T, walk as WK, pet as P, pet2 as Q, feed as FD
    def render_body(yaw, curl=0.0, dy=0.0, tail=(1.0, 0.0), lift=None, neck=(0.0, 0.0)):
        pts = np.concatenate([T.body_points(neck), T.legs_points(lift), T.tail_points(*tail)])
        u, v, d = T.project(pts, yaw, curl, dy)
        px, py = np.floor(np.round(u, 4)).astype(int), np.floor(np.round(v, 4)).astype(int)
        ok = (px >= 0) & (px < W) & (py >= 0) & (py < H)
        px, py, d, q = px[ok], py[ok], d[ok], pts[ok]
        lab, part = q[:, 3].astype(int), q[:, 4].astype(int)
        order = np.lexsort((np.arange(len(d)), np.round(d, 4)))
        zb = np.full((H, W), -1e9); LB = np.zeros((H, W), int); PT = np.full((H, W), -1)
        U, V, Z = (np.full((H, W), np.nan) for _ in range(3))
        i, j = py[order], px[order]
        zb[i, j] = d[order]; LB[i, j] = lab[order]; PT[i, j] = part[order]
        U[i, j], V[i, j], Z[i, j] = q[order, 0], q[order, 1], q[order, 2]
        T._uvw = (U, V, Z, PT.copy(), zb.copy()); globals()['SPIN'] = (yaw, curl, dy)
        return zb, LB, PT
    T.render_body = render_body
    _tl = T.to_layer
    def to_layer(*a, **k):
        L, e = _tl(*a, **k); L.uvw = T._uvw; L.edge = e; return L, e
    T.to_layer = to_layer
    # which head drawing is used, so hats and glasses know the way he looks
    import side_turn as ST, head_turn as HT, heads3d as HD
    def tag(mod, name, view):
        f = getattr(mod, name)
        def g(*a, **k):
            global VIEW
            r = f(*a, **k); VIEW = view(*a, **k); return r
        setattr(mod, name, g)
    tag(ST, 'build', lambda k, *a, **q: ('st', float(k)))
    tag(HT, 'build', lambda theta=25.0, *a, **q: ('ht', float(theta)))
    tag(HD, 'back34_img', lambda *a, **q: ('back', 0.0))
    tag(HD, 'rear_img', lambda *a, **q: ('rear', 0.0))
    _fl = HD.flip_layer
    def flip_layer(L):
        o = _fl(L); o.kind = np.where(o.mask, K_OTHER, 0).astype(np.uint8)
        if L.headp: o.headp = dict(L.headp, flip=True)
        return o
    HD.flip_layer = flip_layer
    import run as RN
    _rb, _rf, on = RN.body_layer, RN.frame, []
    def run_body(body, *a):
        L = _rb(body, *a); L.rig = body if on else None; return L
    def run_frame(*a, **k):                                   # only the run and the catches: the flip and the window jump keep theirs
        on.append(1)
        try: return _rf(*a, **k)
        finally: on.pop()
    RN.body_layer, RN.frame = run_body, run_frame
    # leg heights are measured on the plain dog, so clothes never change a pose
    _lr = WK._lowest_row
    def lowest(*a):
        global ITEM
        keep, ITEM = ITEM, None
        try: return _lr(*a)
        finally: ITEM = keep
    WK._lowest_row = lowest
    _fb = FD.body_layer
    def body_layer(s, bob=0.0):
        L = _fb(s, bob); L.lower = s; return L
    FD.body_layer = body_layer
    # the petting hand: recorded on the plain dog, put back in the same place on the dressed one
    def handed(fn):
        def f(canvas, *a, **k):
            global HAND_I
            if ITEM is None:
                r = fn(canvas, *a, **k); out = r[0] if isinstance(r, tuple) else r
                m = (out != canvas).any(-1); HANDS.append((m, out[m].copy(), r[1] if isinstance(r, tuple) else None)); return r
            m, px, pt = HANDS[HAND_I]; HAND_I += 1
            out = canvas.copy(); out[m] = px
            return out if pt is None else (out, pt)
        return f
    P.hand_at = handed(P.hand_at); P.hand_free = handed(P.hand_free); Q.belly_hand = handed(Q.belly_hand)
    _bp = Q.back_pose
    def back_pose(*a, **k):
        global GRAV
        GRAV = -1
        try: return _bp(*a, **k)
        finally: GRAV = 1
    Q.back_pose = back_pose
