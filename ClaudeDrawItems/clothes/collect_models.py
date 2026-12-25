"""Ronda's clothes as 3-D models: which colours each part has, how big and which way each piece is shown.
The colours are the ones in wear.json, so its colour swaps work on these pictures too."""
import ctypes, os, subprocess, tempfile
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
KEYS = ('collar hivis raincoat puffer boots bowtie rainboots box cone hotdog propeller bandana bomber tactical scarf beanie visor '
        'partyhat tuxbow glasses santahat santacoat santaboots fieldjacket helmet dogtags combatboots suit fedora tie twotone banana '
        'plunger sixseven slides moonsuit moonhelmet moonboots classicsuit tracksuit').split()
GOODS = 'tennis disc rope duck biscuit bucket'.split()           # not clothes: what else the shop shows, for shop.py

FUR = 'b0b4c4 dfe0e8 fdfaf4'
CAMO = {7: '2a3218 3d4a24 58642f 74803f 8d9a55', 8: '4b341d 634628 634628 634628 918253', 9: '14190b 2e391b 2e391b 3d4a24 58642f', 10: '58642f 74803f 8d9a55 8d9a55 b6a56c'}
MUSTARD = '9c6a0e cf931a efb92f ffdf7a'
SILVER = '56606c 848f9b b9c3cc f2f6f9*'
BLACKCLOTH = '0b0b12 141420 1e1e2a 2a2a3a 3d3d52'

# size (px a unit), yaw, pitch, roll, up (px), outline, {part: colours dark to light; * = gleams}
M = {
 'collar': (74, -.45, .50, -.10, 0, '2a1208', {1: '4a2310 7f431f 7f431f b5713a', 2: 'b07d14 e8b72e e8b72e fff0a0*', 3: '8a6008 b07d14 e8b72e e8b72e fff0a0*', 4: '2a1208 4a2310 4a2310', 5: 'b5713a b5713a d9d9cf'}),
 'hivis': (86, -.34, .16, -.08, 0, '1c240a', {1: '2f3a12 b3d30f d8f51e d8f51e f4ff7a', 2: 'b9c2c6 b9c2c6 f2f5f6 f2f5f6', 3: '24282d', 6: '2f3a12 b3d30f b3d30f', 11: '1c240a 2f3a12 2f3a12'}),
 'raincoat': (76, -.34, .16, -.08, 0, '191f0c', {1: '38431e 4d5a2b 66753a 8b9a55 b9c28a*', 2: '38431e 4d5a2b 7a8a48 8b9a55', 3: '2b3416 38431e 4d5a2b 4d5a2b', 4: 'a9aeb0', 11: '191f0c 2b3416 38431e'}),
 'puffer': (82, -.34, .16, -.08, 0, '22040f', {1: '470d20 691831 862440 a93a58 d0708a', 2: '470d20 691831 862440 a93a58', 3: '22040f 470d20 470d20 691831', 4: '22040f 33081a 470d20', 11: '22040f 33081a 470d20'}),
 'boots': (72, +.34, .34, 0, 3, '050507', {1: '17191d 2a2c31 3d4148 5e646d', 2: '0e0f12 17191d 2a2c31', 3: '5e646d 8b939d c9cfd4', 4: '17191d 3d4148 5e646d'}),
 'bowtie': (68, -.22, .14, -.10, 0, '2b0612', {1: '4a2310 7f431f b5713a', 2: '6b1230 6b1230 a02446 a02446 d4587a', 3: '6b1230 a02446 a02446 d4587a'}),
 'rainboots': (70, +.34, .34, 0, 2, '3b2703', {1: '8a5a08 e6ab12 ffd326 ffd326 fff08c*', 2: '8a5a08 b97f0a b97f0a e6ab12', 3: 'b97f0a e6ab12 ffd326 fff08c'}),
 'box': (70, +.62, .36, -.03, 1, '2f1c0a', {1: '6b4722 b07f46 b07f46 c9965a e3b981', 2: '6b4722 b07f46 c9965a d6a86c e3b981', 3: 'd8bf8a d8bf8a ecd9ae', 4: '5a3a1c', 5: '5a3a1c 6b4722 b07f46'}),
 'cone': (70, .55, .16, .05, 0, '567ca0', {1: '8a9eae fafdff fafdff', 2: '567ca0'}),
 'hotdog': (68, -.36, .42, -.22, 0, '35130a', {1: '6d1f14 96311d c24a2c c24a2c e8805c*', 2: 'a4631f a4631f cd8936 e6ab58 e6ab58', 3: 'e0a400 ffd91e ffd91e', 4: 'e6ab58 f8d79a f8d79a fdeecb'}),
 'propeller': (72, -.40, .22, -.12, 2, '1a1023', {1: 'a51f2b e5383b e5383b', 2: '1d4f9e 1d4f9e 2f7de1 2f7de1', 3: 'd99b12 ffcf33 ffcf33', 4: 'd99b12 ffcf33 ffcf33 fff3d1*', 5: 'c7ccd4', 6: '1a1023 1d4f9e', 7: '217a34'}),
 'bandana': (72, -.30, .30, -.08, 4, '32050a', {1: '6d0b14 a1141d cf2027 f0524f', 2: '6d0b14 a1141d cf2027 cf2027 f0524f', 3: 'fbeee6'}),
 'bomber': (78, -.34, .16, -.08, -2, '200e06', {1: '4a2413 67361e 83492a a5653a c98a55*', 2: 'c3a87c e6d3ae fbf2dc', 3: '3a1b0e 3f2417 593524', 4: 'c3a87c d8c38a e6d3ae', 5: 'c3a87c e6d3ae', 11: '200e06 3a1b0e 4a2413'}),
 'tactical': (88, -.34, .16, -.08, 0, '14170c', {1: '2a2e1a 4c5230 656b40 7b8152 8a8f5e', 2: '1b1d20 2a2e1a 3b4025 3b4025', 3: '2a2e1a 4c5230 656b40 7b8152', 4: '14170c 1b1d20 3b4025', 6: 'a7adb3', 7: '4c5230 656b40 7b8152 8a8f5e', 11: '14170c 1b1d20 2a2e1a'}),
 'scarf': (70, -.26, .32, -.06, 5, '3d2805', {1: MUSTARD, 2: MUSTARD, 3: MUSTARD, 4: '9c6a0e 9c6a0e cf931a'}),
 'beanie': (72, -.40, .20, -.16, 4, '3d2805', {1: MUSTARD, 2: MUSTARD, 3: 'cf931a efb92f ffdf7a'}),
 'visor': (72, -.50, .22, -.10, 0, '0b0e16', {2: '0b0e16 262c3a 262c3a', 3: '12cfe0', 4: '5ff5f2', 5: 'eaffff', 6: '0a7f9c'}),
 'partyhat': (70, -.20, .16, -.22, 0, '3a2202', {1: 'c98a10 f2bd2c f2bd2c ffe58a', 2: 'aab6c4 e9eef4 e9eef4', 3: 'b8275d ff5d8f ff5d8f ffd1e0'}),
 'tuxbow': (68, -.22, .14, -.10, 0, '2a0205', {1: '0d0e12 23252d 737a8a*', 2: '9c0f19 9c0f19 e01f2b e01f2b ff7a78*', 3: '9c0f19 e01f2b e01f2b ff7a78*'}),
 'glasses': (74, -.26, .10, -.12, 0, '2b1a02', {1: 'd8920f d8920f ffc72e ffe98f ffe98f', 3: 'd8920f d8920f ffc72e'}),
 'santahat': (70, -.10, .16, -.04, 3, '2c050c', {1: '6c0d1c 9c1526 c9202e e8413f ff8a80*', 2: FUR}),
 'santacoat': (78, -.34, .16, -.08, 0, '2c050c', {1: '6c0d1c 9c1526 c9202e e8413f ff8a80*', 2: FUR, 3: '121117 211f29 474452*', 4: '9a6208 e9a820 ffe27a*', 11: '2c050c 4a0813 6c0d1c'}),
 'santaboots': (70, +.34, .34, 0, 3, '060509', {1: '0f0e13 211f29 302e3a 302e3a 5a5767*', 2: '060509 17161c 211f29', 3: FUR}),
 'fieldjacket': (76, -.34, .16, -.08, 0, '14190b', {**CAMO, 11: '14190b 2a3218 2e391b', 12: 'd9cf9f'}),
 'helmet': (70, -.40, .20, -.10, 4, '14190b', {**CAMO, 3: '14190b 2a3218 2e391b 3d4a24', 4: 'd9cf9f', 5: '2f6223 4b8a34 4b8a34', 6: '2f6223 2f6223 4b8a34'}),
 'dogtags': (70, -.22, .10, 0, 0, '23282f', {1: '848f9b b9c3cc f2f6f9', 2: SILVER, 3: '56606c 848f9b f2f6f9 f2f6f9'}),
 'combatboots': (68, +.34, .30, 0, 1, '07070a', {1: '1d1c22 2b2a31 3f3d46 56535f 6a6873*', 2: '07070a 131318 1d1c22', 3: 'd5cfb4', 4: '1d1c22 3f3d46 56535f'}),
 'suit': (76, -.34, .16, -.08, 0, '0b0b12', {1: '141420 1e1e2a 2a2a3a 2a2a3a 3d3d52', 2: 'a5a8b8 d6d7e0 fbfaf5 fbfaf5', 4: '74070f c4141f c4141f ff5a55', 5: '3d8a3a', 6: 'd6d7e0 fbfaf5', 7: '46465e 8f8fa6 8f8fa6', 8: '46465e 8f8fa6', 10: '46465e', 11: '0b0b12 0b0b12 141420'}),
 'fedora': (68, -.42, .26, -.12, -2, '0b0b12', {1: BLACKCLOTH, 2: BLACKCLOTH, 3: 'fbfaf5', 4: '8e0c16 d9202a d9202a', 5: '8e0c16'}),
 'tie': (70, -.24, .12, -.06, 0, '300307', {1: '3b3d48 dadbe4 fcfbf6 fcfbf6', 2: '6a0711 9d101c d3202b d3202b', 3: '6a0711 9d101c d3202b ff6a62*', 4: '9d101c d3202b ff6a62'}),
 'twotone': (76, +.34, .40, 0, 14, '08070b', {1: 'a4a7b7 d9dae4 fdfcf7 fdfcf7', 2: '08070b 17141a 221e28', 3: '17141a 221e28 35303e a4a7b7*', 4: '17141a 221e28 35303e', 5: '221e28'}),
 'banana': (66, .22, .16, .06, 0, '3a2502', {1: 'c08708 eab30f ffd92b ffd92b fff28a', 2: '8f6004 b9c23a b9c23a', 3: '49300f 6e4a1c 6e4a1c', 4: 'd9c07c f3e2ae fffbe3', 5: 'c08708 eab30f ffd92b fff28a', 6: '8f6004 d9c07c f3e2ae', 7: '2c6fe0', 8: 'f7fbff', 9: '8f6004 eab30f b9c23a fff28a'}),
 'plunger': (72, -.20, .20, -.26, 3, '2c0a05', {1: '77190d ad2f1a dd4a2c dd4a2c ff8d6b*', 2: 'ab7a37 dcae66 dcae66 f4d49a'}),
 'sixseven': (74, -.28, .10, -.10, 0, '1b0a26', {1: '6cc410 6cc410 a6f52c e9ff9a e9ff9a', 2: 'c81f8e c81f8e ff4fc0 ffb3e6 ffb3e6', 3: '4a2a63'}),
 'slides': (68, +.34, .32, 0, 1, '17131f', {1: 'a9afc0 dcdfe8 fdfdfb fdfdfb', 2: '1c50b0 1c50b0 2f7bf0 2f7bf0 7db4ff', 3: '1c50b0 2f7bf0 2f7bf0 7db4ff', 4: 'b01f33 f03a4e f03a4e', 5: '147a4c 22b573 22b573', 6: 'fdfdfb'}),
 'moonsuit': (90, -.34, .14, -.05, 0, '1c212b', {1: '97a1b1 c0c8d4 dfe4ec f6f8fb', 2: 'a52a23 e5483b e5483b', 3: '7c8697 a9b1bf d3d8e0 f2f6f9*', 4: '535c6b 7c8697 a9b1bf', 5: '3c4452 ff4a3d', 6: '3c4452 3fe07a', 7: '1d3f8c 35b6ff 35b6ff', 8: '535c6b 7c8697 a9b1bf d3d8e0', 9: '1d3f8c', 10: 'ffe9a3', 11: '1c212b 4b5463', 12: '4b5463 97a1b1', 13: 'd3d8e0', 14: '7c8697 a9b1bf d3d8e0'}),
 'moonhelmet': (82, -.42, .16, -.06, 2, '3e546c', {1: 'a4660a de8816 ffbe3a ffeca0', 2: '79839a b4bcc9 b4bcc9 eef1f6', 3: 'eb5140', 4: '232936 79839a'}),
 'moonboots': (68, +.34, .32, 0, 3, '1c212b', {1: '97a1b1 c0c8d4 dfe4ec f6f8fb', 2: '274c86 3f73bd 3f73bd 6fa4e6', 3: '4a5262 6a7384 6a7384', 4: 'c0c8d4 dfe4ec f6f8fb ffffff', 5: '6a7384 c0c8d4 f6f8fb'}),
 'classicsuit': (90, -.32, .14, -.05, 0, '081026', {1: '17284d 253c6c 33508a 33508a 4b6cac', 2: 'a8acba dadde6 fcfcf9 fcfcf9', 3: '253c6c 4b6cac 4b6cac 6585c8', 6: 'dadde6 fcfcf9', 7: '17284d 192a50', 8: '0f1118', 10: 'a8acba', 11: '081026 081026 17284d'}),
 'tracksuit': (90, -.36, .14, -.05, 0, '081c42', {1: '133c86 1c55b8 2b74e8 2b74e8 5aa0ff', 2: 'ccd2e2 fdfdff fdfdff', 3: '0e2c66 133c86 1c55b8', 4: '9199b0 dfe3ea', 5: '133c86 1c55b8 2b74e8 5aa0ff', 11: '081c42 081c42 0e2c66'}),
}
FLASH = (255, 250, 226)
M.update({
 'tennis': (76, .50, .35, -.25, 0, '26300a', {1: '8fa31c b6cf2a d6ea3e d6ea3e eef98c', 2: 'c9cfc0 fbfdf2 fbfdf2'}),
 'disc': (78, -.2, .95, -.18, 0, '0a1c3a', {1: '1b478f 2a68c4 3f8ae6 3f8ae6 9cc9ff*', 2: 'e8b12a ffd65a ffe89a'}),
 'rope': (76, -.25, .12, .34, 0, '2a1a2e', {1: 'a9a3b8 dedae6 fbf9ff fbf9ff', 2: '1b478f 2a68c4 3f8ae6 3f8ae6', 3: '8e1c24 b52a32 dc4448 dc4448'}),
 'duck': (78, -.50, .16, 0, 0, '3b2703', {1: 'b97f0a e6ab12 ffd326 ffd326 fff08c*', 2: 'b97f0a e6ab12 f4c01c ffd326', 3: 'a84a0c e2701a f58f2c ffb765', 4: '17141a', 5: 'fdfcf7'}),
 'biscuit': (76, -.25, .15, .5, 0, '2f1a0a', {1: 'a4682c c98a45 dda75c dda75c efc685', 2: 'c25a18 e07a2a e07a2a'}),
 'bucket': (76, 0, .32, 0, 0, '3a1410', {1: 'cdb88e efe0bd fdf4dc fdf4dc', 2: '9c2a26 c33a34 d84a42 d84a42', 3: 'a8652f', 4: 'fdf4dc', 5: 'cdb88e efe0bd fdf4dc fffdf3'}),
})
SEE_THROUGH = {'cone': (('fafdff', 70), ('fafdff', 170)), 'moonhelmet': (('c4e2f6', 80), ('ffffff', 215))}      # colour and alpha: the plastic, its shine
STEPS = {1: [], 2: [.46], 3: [.34, .66], 4: [.31, .52, .84], 5: [.27, .45, .66, .88]}

_lib = None
def lib():
    global _lib
    if _lib is None:
        src = HERE / 'collect3d.c'; so = Path(tempfile.gettempdir()) / ('ronda_collect3d.dll' if os.name == 'nt' else 'ronda_collect3d.so')
        if not so.exists() or so.stat().st_mtime < src.stat().st_mtime:
            subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-shared', '-fPIC', '-o', str(so), str(src), '-lm'], check=True)
        _lib = ctypes.CDLL(str(so))
    return _lib

rgb = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
def ramp(s): return [rgb(c) for c in s.replace('*', '').split()], s.endswith('*')

def raw(key, w, h, cx, cy, size, yaw, pitch, roll, t, aa=3, see=0):
    m = np.zeros((h, w), np.uint8); v, g, d = (np.zeros((h, w), np.float32) for _ in range(3))
    f = ctypes.c_float; P = lambda a: a.ctypes.data_as(ctypes.c_void_p)
    lib().render((KEYS + GOODS).index(key), w, h, f(cx), f(cy), f(size), f(yaw), f(pitch), f(roll), f(t), aa, see, P(m), P(v), P(g), P(d))
    return m, v, g, d

def draw(key, w, h, cx, cy, k=1.0, dyaw=0.0, dpitch=0.0, droll=0.0, t=0.0, white=0.0, aa=3):
    """the piece as RGBA (uint8), its middle at (cx, cy). k: 1 = full size. white: a flash"""
    size, yaw, pitch, roll, up, ink, parts = M[key]; size *= k; cy -= up * k
    a = (key, w, h, cx, cy, size, yaw + dyaw, pitch + dpitch, roll + droll, t, aa)
    m, v, g, d = raw(*a); out = np.zeros((h, w, 4), np.uint8); solid = m > 0
    # a dark line where one part passes in front of another
    p = np.pad(d, 1, constant_values=9.); near = np.minimum.reduce([p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
    edge = solid & (d - near > 7.5 / size) & (size > 34)
    for i, s in parts.items():
        c, gleams = ramp(s); n = len(c); band = np.digitize(v, STEPS[n])
        if gleams: band = np.where(g > .62, n - 1, np.minimum(band, max(n - 2, 0)) if n > 1 else band)
        if size < 30 and n > 2: band = np.clip(band, 1, n - 1)
        band = np.where(edge, 0, band); q = m == i
        if white: band = np.minimum(band + round(white * 2.4), n - 1)
        out[q, :3] = np.array(c, np.uint8)[band[q]]; out[q, 3] = 255
    assert set(np.unique(m)) <= {0, *parts}, (key, set(np.unique(m)) - {0, *parts})
    body = solid
    if key in SEE_THROUGH:                             # the plastic, under the rims
        cm, cv, _, _ = raw(*a, see=1); s = (cm > 0) & ~solid; streak = s & (cv > .5)
        plain, shine = SEE_THROUGH[key]; out[s] = (*rgb(plain[0]), plain[1]); out[streak] = (*rgb(shine[0]), shine[1]); body = solid | s
    q = np.pad(body, 1); ring = (q[:-2, 1:-1] | q[2:, 1:-1] | q[1:-1, :-2] | q[1:-1, 2:]) & ~body
    out[ring] = (*rgb(ink), 255 if key not in SEE_THROUGH else 200)
    if key == 'visor' and size > 34:                   # it glows, like on his face
        full = body | ring; r = full
        for alpha in (110, 60):
            q = np.pad(r, 1); g2 = q[:-2, 1:-1] | q[2:, 1:-1] | q[1:-1, :-2] | q[1:-1, 2:]; out[g2 & ~r] = (*rgb('5ff5f2'), alpha); r = g2 | r
    if white: out[solid & (v > 1.05 - white)] = (*FLASH, 255)
    return out

def swap(img, pairs):
    o = img.copy(); key = (img[..., 0].astype(int) << 16) | (img[..., 1].astype(int) << 8) | img[..., 2]
    for s, t in pairs: q = (key == s) & (img[..., 3] > 0); o[q, 0], o[q, 1], o[q, 2] = t >> 16, (t >> 8) & 255, t & 255
    return o
