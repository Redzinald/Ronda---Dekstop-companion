"""Ronda's "silver blaze" coat, from the user's photo: black ears and mask down both cheeks, a wide silver-white blaze
running into a grizzled silver muzzle, amber eyes, dark throat, charcoal coat with silver hairs, no tan.

It isn't a colour swap: the markings differ. The repo's own generators draw every clip unchanged; each pixel they copy
carries a tag in its alpha channel saying which new colour it gets, so the coat follows him in every pose and the
drawing (outline, poses, timing) stays pixel for pixel the same. Import this before any clip module."""
import os, sys, math
GEN = os.environ.get('RONDA_GEN', os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
if GEN not in sys.path: sys.path.insert(0, GEN)
import numpy as np

# ---------------------------------------------------------------- the new colours (measured off the photo)
TONE = dict(
    ink=(3, 4, 5), k0=(13, 13, 16), k1=(22, 22, 26), k2=(31, 32, 37), k3=(42, 44, 51), k4=(56, 58, 67),      # black mask -> charcoal
    g1=(69, 74, 83), g2=(86, 92, 101), g3=(105, 112, 122), g4=(126, 133, 144), g5=(147, 155, 165),           # coat
    s1=(168, 175, 184), s2=(190, 197, 206), s3=(211, 218, 225), s4=(232, 237, 241),                          # silver, blaze
    w0=(33, 25, 24), w1=(50, 38, 34), w2=(64, 49, 43), w3=(96, 74, 62),                                      # warm hint: ears, jaw
    am=(186, 104, 44), amd=(112, 60, 30))                                                                    # the eyes
NAMES = list(TONE); IX = {n: i + 1 for i, n in enumerate(NAMES)}; PALN = np.array([TONE[n] for n in NAMES], float)
SHADEABLE = [i for i, n in enumerate(NAMES) if n not in ('am', 'amd', 'ink')]

# colours that aren't tagged (outlines, edits, rims, paws, tail) go by the colour they were drawn in
LET = dict(a='ink', b='k0', c='k0', d='k1', e='k2', f='k2', g='k3', h='k2', i='k2', j='k4', k='k4', l='g1', n='g2', o='g2',
           p='g2', q='g2', r='g3', s='g3', t='g4', v='g3', w='g4', x='g5', y='s1', z='s1', A='s1', B='s1', C='s2')      # m, u (tongue) and D (eye shine) stay

import parts
SRC = parts.SRC
import rig as R
INV = {R.C[c][:3]: c for c in R.L}
def key(a): return (a[..., 0].astype(np.uint32) << 16) | (a[..., 1].astype(np.uint32) << 8) | a[..., 2]

# ---------------------------------------------------------------- hair
def noise(x, y, s=0):
    h = (int(x) * 374761393 + int(y) * 668265263 + s * 982451653) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return ((h ^ (h >> 16)) & 0xffff) / 65536

N = 60
def hair(seed, base, strokes, blot=0.0):
    """a repeating tile of tone names: a dark undercoat with silver hairs laid over it in short strokes that lie the way his fur does"""
    r = np.random.default_rng(seed)
    f = r.random((N // 6, N // 6)); yy, xx = np.mgrid[0:N, 0:N] / 6.0
    def smooth(f):
        i, j = np.floor(yy).astype(int), np.floor(xx).astype(int); a, b = yy - i, xx - j; a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b); m = len(f)
        return (f[i % m, j % m] * (1 - a) + f[(i + 1) % m, j % m] * a) * (1 - b) + (f[i % m, (j + 1) % m] * (1 - a) + f[(i + 1) % m, (j + 1) % m] * a) * b
    B = smooth(f); t = np.empty((N, N), object)
    for y in range(N):
        for x in range(N): t[y, x] = base[min(len(base) - 1, int((B[y, x] * .75 + r.random() * .25) * len(base)))]
    for tones, n, shape, lo in strokes:
        k = 0
        while k < n:
            x, y = r.integers(N), r.integers(N)
            if r.random() > (B[y, x] - lo) * 2.2 + .5: continue                       # silver gathers in clumps, dark gaps between
            c = tones[r.integers(len(tones))]; sh = shape[r.integers(len(shape))]
            for dx, dy in sh: t[(y + dy) % N, (x + dx) % N] = c
            k += 1
    return np.array([[IX[c] for c in row] for row in t], np.uint8)
LAY = [((0, 0), (1, 0), (2, 1)), ((0, 0), (1, 1), (2, 1)), ((0, 0), (1, 0)), ((0, 0), (1, 1))]                  # along his side, back and down
DOWN = [((0, 0), (0, 1), (0, 2)), ((0, 0), (0, 1)), ((0, 0), (1, 1), (1, 2))]
TILE = {
    'coat': hair(3, ['k4', 'g1', 'g1', 'g2', 'g2'], [(['g3'], 330, LAY, .4), (['g4', 'g4', 'g5'], 330, LAY, .4), (['k2', 'k2', 'k3'], 260, LAY[2:], .25), (['s1', 's2'], 170, LAY[1:], .5)]),
    'saddle': hair(5, ['k2', 'k2', 'k3', 'k3', 'k4'], [(['k4', 'g1'], 260, LAY, .4), (['g2', 'g3'], 200, LAY, .45), (['g5', 's1'], 60, LAY[1:], .5)]),
    'chest': hair(7, ['k1', 'k2', 'k3', 'k4', 'g1'], [(['g1', 'g2'], 210, DOWN, .4), (['g4', 'g5'], 110, DOWN, .5), (['w1', 'w2'], 60, DOWN[1:2], .3)]),
    'tan': hair(9, ['g1', 'g2', 'g2', 'g3', 'g3'], [(['g4', 'g5'], 330, DOWN, .4), (['k4', 'k3'], 230, DOWN[1:2], .2), (['s1', 's2'], 200, DOWN, .45)]),
}
_shade = {}
def shaded(ix, f):
    if (ix, f) not in _shade:
        n = ix - 1
        _shade[ix, f] = ix if n not in SHADEABLE else SHADEABLE[int(((PALN[SHADEABLE] - PALN[n] * f) ** 2).sum(1).argmin())] + 1
    return _shade[ix, f]
DK = {'coat_dk': ('coat', .72), 'saddle_dk': ('coat', .6), 'tan_dk': ('tan', .62)}

# ---------------------------------------------------------------- the head, painted on the side view (reference coordinates)
def head_tone(x, y, ch):
    """ch: the letter drawn there. None = goes by its colour"""
    n = noise(x, y); lum = 0.3 * R.C[ch][0] + .59 * R.C[ch][1] + .11 * R.C[ch][2] if ch in R.C else 0
    if ch in 'aD': return None
    tan = ch in 'hijkpqvwy'
    # ears: black, a warm dark inside
    if y <= 27 and (x >= 21 or x <= 11) and (tan or y <= 23):
        if tan: return 'w2' if ch in 'vwpy' and n < .55 else 'w1' if ch not in 'hi' else 'w0'
        return 'k1' if ch in 'dgefl' and n < .5 else 'k0'
    if ch in 'bc': return 'k0'
    # the eyes
    if (x, y) in ((16, 30), (16, 31)): return 'am' if ch == 'i' else 'k1'
    if (x, y) == (17, 31): return 'amd'
    # far eye: a sliver of the black mask on that side, so the blaze runs between the eyes
    if y in (27, 28, 29, 30, 31) and x <= (10 if y in (28, 29, 30) else 9): return 'am' if (x, y) == (10, 30) else 'k1' if n < .7 else 'k3'
    # blaze: crown to muzzle; its back edge is grizzled into the mask
    edge = {24: 18.5, 25: 18.5, 26: 17.5, 27: 16, 28: 14.4, 29: 13.4, 30: 13.4, 31: 13.6, 32: 14.6, 33: 15.6, 34: 15.4, 35: 15.6, 36: 16, 37: 16.4, 38: 17, 39: 17, 40: 17.4, 41: 17, 42: 17}.get(y)
    if edge is not None and x <= edge and y >= 24:
        if y <= 25 and x <= 12 and ch in 'eh': return 'g2'
        if y >= 36 and ch in 'degfn' and x <= 9: return None                       # around the nose
        if edge - x < 1 and n < .55: return 'g2' if n < .3 else 'k4'
        if y < 32: return 's4' if n < .45 else 's3' if n < .75 else 's1' if n < .92 else 'g3'
        if ch in 'hi' and y >= 38: return 'k2'
        d = (y - 32) / 9 * .35                                                     # the muzzle: silver, greyer toward the lips
        return 's3' if n > .5 + d else 's2' if n > .25 + d else 's1' if n > .12 + d * .5 else 'g4'
    if y >= 41 and x >= 17 and ch in 'xBAz': return 'g3'
    # mask and cheek: black, with the soft sheen the photo has on the cheekbone, warm hairs at the jaw
    if y >= 39 or (x >= 24 and y >= 35):
        return ('w2' if n < .22 else 'w1' if n < .42 else 'k3' if n < .7 else 'k2') if tan else ('k4' if ch in 'xBArzC' else 'k2')
    q = ((x - 19.5) / 3.6) ** 2 + ((y - 35.5) / 2.8) ** 2
    if q < 1: return 'g1' if q < .22 else 'k4' if q < .6 and n < .85 else 'k3'
    if x >= 26 and not tan: return None
    if y in (24, 25, 26) and 18 <= x <= 20: return 'k3' if n < .5 else 'k2'
    return 'k1' if n < .5 else 'k2' if n < .93 else 'k3'

def paint(img, coords=lambda x, y: (x, y)):
    """tag a head picture in reference coordinates (only pixels that aren't tagged yet)"""
    for y, x in zip(*np.nonzero(img[..., 3] == 255)):
        ch = INV.get(tuple(int(v) for v in img[y, x, :3]))
        if ch is None or ch in 'mu': continue
        t = head_tone(x, y, ch)
        if t: img[y, x, 3] = IX[t]
_hm = parts.build()['head']; _h = SRC.copy(); _h[~_hm] = 0; paint(_h); SRC[_hm] = _h[_hm]
for k, im in R.PARTS.items():
    m = im[..., 3] > 0; im[m] = SRC[m]

# ---------------------------------------------------------------- the renderer keeps the tags
def opaque(p): return np.where(p & 255, p | 255, p)
def scale2x(p):
    """as rig.scale2x; colours are compared without their tags, so the drawing doesn't change"""
    P = np.pad(p, 1, mode='edge'); Q = opaque(P)
    s = lambda M: (M[:-2, 1:-1], M[1:-1, 2:], M[1:-1, :-2], M[2:, 1:-1], M[1:-1, 1:-1])
    A, B, Cc, D, E = s(P); a, b, c, d, e = s(Q)
    h, w = p.shape; o = np.empty((h * 2, w * 2), p.dtype)
    o[0::2, 0::2] = np.where((c == a) & (c != d) & (a != b), A, E); o[0::2, 1::2] = np.where((a == b) & (a != c) & (b != d), B, E)
    o[1::2, 0::2] = np.where((d == c) & (d != b) & (c != a), Cc, E); o[1::2, 1::2] = np.where((b == d) & (b != a) & (d != c), D, E)
    return o
R.scale2x = scale2x
_dk = R.darken
def darken(img, f=0.72):
    out = _dk(img, f); a = img[..., 3]
    t = a.copy()
    for v in np.unique(a):
        if 0 < v < 255: t[a == v] = shaded(int(v), f)
    plain = a == 255                                                     # not tagged: its own new tone, one step darker
    if plain.any():
        k = key(img)
        for c, n in LET.items():
            rgb = R.C[c]; m = plain & (k == ((rgb[0] << 16) | (rgb[1] << 8) | rgb[2]))
            if m.any(): t[m] = shaded(IX[n], f)
    out[..., 3] = t
    return out
R.darken = darken

import heads
_head = heads.head
def head(eyes='open', mouth='tongue'):
    img = _head(eyes, mouth).copy(); paint(img)
    L = lambda x, y: INV.get(tuple(int(v) for v in img[y, x, :3]))
    if eyes != 'open':
        img[30, 10, 3] = IX['k1']; img[31, 17, 3] = IX['k2']                # the far iris and the near eye's corner go with the eye
        if eyes == 'up': img[29, 10, 3] = img[29, 16, 3] = IX['am']; img[30, 9, 3] = IX['k0']; img[31, 16, 3] = IX['k2']
        else: img[30, 9, 3] = IX['g1']
    if eyes == 'half': img[30, 15, 3] = img[30, 16, 3] = IX['amd']
    if eyes in ('closed', 'half'):                                        # the lid line has to show on a black mask
        for y in (29, 30, 31):
            for x in range(13, 18):
                if L(x, y) == 'r': img[y, x, 3] = IX['g4']
    return img
heads.head = head

import dog as D
D.darken = darken
_tp = D.tex_px
def tex_px(name, x, y, salt=0):
    p = _tp(name, x, y, salt).copy()
    base, f = DK.get(name, (name, None))
    X, Y = int(x) + 17 * salt, int(y) + 23 * salt
    t = int(TILE[base][Y % N, X % N]); p[3] = t if f is None else shaded(t, f)
    return p
D.tex_px = tex_px

# ---------------------------------------------------------------- the face-on head: the same markings on its region map
import front_head2 as FH
class Letters(dict):
    """front_head2's letters, tagged: brown iris -> amber, tan cheek edge -> black"""
    def __init__(s, c): super().__init__(c); s['i'] = (*c['i'][:3], IX['am']); s['c'] = c['c']; s['p'] = (*c['p'][:3], IX['w1'])
FC = Letters(R.C); FH.C = FC
FRONT = {'#': [('k1', 45), ('k2', 40), ('k3', 15)], '%': [('k1', 38), ('k2', 36), ('k3', 20), ('w1', 6)],
         '+': [('s4', 46), ('s3', 34), ('s2', 14), ('g5', 6)], '=': [('s3', 42), ('s2', 34), ('s1', 18), ('g5', 6)], '-': [('s1', 40), ('g5', 36), ('g4', 24)]}
_pick = FH._pick
def pick(code, x, y):
    c = _pick(code, x, y); n = noise(x, y, ord(code)) * 100
    for t, w in FRONT[code]:
        if n < w: break
        n -= w
    return (*c[:3], IX[t])
FH._pick = pick
import head_turn as HT
HT.C = FC
FC['Q'] = (*R.C['a'][:3], IX['g2'])                                     # closed lids: a lighter line, so they show on the black mask
_cg = HT.code_grid
BLAZE = [(8, 9, 17), (9, 8, 18), (10, 9, 17), (11, 10, 16), (12, 10, 16), (13, 11, 15), (14, 11, 15)]     # wide on the forehead, as in the photo
def code_grid(mouth='closed', eyes='open'):
    g = _cg(mouth, eyes)
    for y, x0, x1 in BLAZE:
        for x in range(x0, x1 + 1):
            if g[y][x] == '#': g[y][x] = '+'
    if eyes == 'closed':
        for cols in HT.EYE_COLS:
            for x in cols:
                if g[14][x] == 'a': g[14][x] = 'Q'
    return g
HT.code_grid = code_grid

# ---------------------------------------------------------------- tags -> colours
LUTK = {(R.C[c][0] << 16) | (R.C[c][1] << 8) | R.C[c][2]: TONE[n] for c, n in LET.items()}
LUTK[(22 << 16) | (24 << 8) | 30] = TONE['k1']                         # inner contour of the 3-D turns
def finish(f):
    """a drawn frame -> (the blue coat as it was, this coat)"""
    blue = f.copy(); blue[..., 3] = np.where(f[..., 3] > 0, 255, 0)
    out = blue.copy(); t = f[..., 3]; k = key(f)
    for c, rgb in LUTK.items(): out[(t == 255) & (k == c), :3] = rgb
    m = (t > 0) & (t < 255); out[m, :3] = PALN[t[m] - 1].astype(np.uint8)
    return blue, out
