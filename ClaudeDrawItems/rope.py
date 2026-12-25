"""Ronda and the tug rope: he carries it, offers you an end and fights you for it. 96x96, facing left, paws on row 92, 16 fps
(rope_hold_loop 8). The rope is drawn into the rope_ clips, both ends hanging from his jaws. In the tug_ clips only the bit
between his teeth is: the app draws the rest, from ropeX/ropeY to your cursor (rope_sim.js shows how, with the numbers).

Carrying: rope_hold_loop 12, rope_trot_start / _loop / _stop 4 / 6 / 6, rope_pick 9 (off the floor, out of the gallop, in his jaws from 2)
Offering: rope_offer_start / _loop / _end 4 / 8 / 4, rope_offer_up_* 5 / 8 / 5 (your cursor is above him)
Tug:      tug_start 4 (from the hold pose), tug_loop and tug_up_loop 16 (heaves back twice), tug_shake and tug_up_shake 12,
          tug_back_loop 8 (winning: steps back 2 px a frame), tug_slide_loop 4 (you drag him, legs locked)
Lifted:   tug_rear_start 3, tug_rear_loop 8 (on his hind legs), tug_hang_loop 4 (off the floor)
The end:  tug_slip 12 (you win, ends on the idle rest frame), tug_win 22 (you let go: he shakes it, ends on the hold pose)

The rope's colours are nobody else's, so the coats and the clothes' colour swaps leave it alone."""
import os, sys, math, copy
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
import heads, feed, anim as A, base, walk, fall as F, run as R, sleep, bone as BN, offer as O, ballchase as BC, happy as HP
from dog import Layer

hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
ROPE_INK, SUB = hx('2a1a2e'), 5


def grid(n):
    N = n * SUB; yy, xx = np.mgrid[0:N, 0:N]
    return (xx + .5) / SUB - .5 - n // 2, (yy + .5) / SUB - .5 - n // 2


def finish(idx, cols, ink, n, need=.5):
    """supersampled colour indices (-1 empty) -> pixels: the most common colour of each cell, a 1 px ink ring round it"""
    k = len(cols); cells = np.stack([(idx == i).reshape(n, SUB, n, SUB).sum((1, 3)) for i in range(k)], -1)
    body = cells.sum(-1) >= SUB * SUB * need; img = np.zeros((n, n, 4), np.uint8); best = cells.argmax(-1)
    for y, x in zip(*np.nonzero(body)): img[y, x] = (*cols[best[y, x]], 255)
    r = np.zeros_like(body); r[1:] |= body[:-1]; r[:-1] |= body[1:]; r[:, 1:] |= body[:, :-1]; r[:, :-1] |= body[:, 1:]
    img[r & ~body] = (*ink, 255); return img


# ---------------------------------------------------------------- the rope
ROPE_C = [hx(c) for c in ('a9a3b8', 'dedae6', 'fbf9ff', '2a68c4', '3f8ae6', 'b52a32', 'dc4448')]


def rope_path(pts, knots=(True, True), n=96, off=0.0):
    """a twisted cotton rope along pts (canvas px), a knot with a frayed end at each end wanted. -> RGBA n x n"""
    P = np.array(pts, float); N = n * SUB; idx = np.full((N, N), -1)
    seg = np.hypot(*np.diff(P, axis=0).T); L = np.concatenate([[0], np.cumsum(seg)])
    x0, y0, x1, y1 = [int(v) for v in (max(0, P[:, 0].min() - 9), max(0, P[:, 1].min() - 9), min(n, P[:, 0].max() + 10), min(n, P[:, 1].max() + 10))]
    if x1 <= x0 or y1 <= y0: return np.zeros((n, n, 4), np.uint8)
    yy, xx = np.mgrid[y0 * SUB:y1 * SUB, x0 * SUB:x1 * SUB]; x, y = (xx + .5) / SUB - .5, (yy + .5) / SUB - .5
    best, al, ac = np.full(x.shape, 1e9), np.zeros(x.shape), np.zeros(x.shape)
    for i in range(len(P) - 1):
        if seg[i] < 1e-6: continue
        d = (P[i + 1] - P[i]) / seg[i]; t = np.clip((x - P[i, 0]) * d[0] + (y - P[i, 1]) * d[1], 0, seg[i])
        dx, dy = x - P[i, 0] - d[0] * t, y - P[i, 1] - d[1] * t; q = np.hypot(dx, dy); m = q < best
        best[m] = q[m]; al[m] = (L[i] + t)[m]; ac[m] = (dx * -d[1] + dy * d[0])[m]
    sub = idx[y0 * SUB:y1 * SUB, x0 * SUB:x1 * SUB]
    ph = ((al + ac * 1.1 + off) / 6.0) % 1.0; on = best < 1.25
    sub[on] = np.where(ph < .2, 4, np.where((ph > .5) & (ph < .7), 6, np.where(ac > .4, 1, 2)))[on]
    for want, e, f in ((knots[0], 0, 1), (knots[1], -1, -2)):
        if not want: continue
        d = P[e] - P[f]; d = d / (np.hypot(*d) or 1); u, v = (x - P[e, 0]) * d[0] + (y - P[e, 1]) * d[1], -(x - P[e, 0]) * d[1] + (y - P[e, 1]) * d[0]
        fray = (u > 0) & (u < 5.6 - .5 * np.abs(v)) & (np.abs(v) < 1.1 + .26 * u); sub[fray] = np.where(np.floor(v * .9 + 9) % 3 == 0, 4, np.where(np.floor(v * .9 + 9) % 3 == 1, 2, 1))[fray]
        k = (u / 2.4) ** 2 + (v / 2.9) ** 2 < 1; sub[k] = np.where(v + u * .6 < -1.0, 2, np.where(np.abs(v - u * .5) < .55, 6, np.where(v > 1.2, 0, 1)))[k]
    return finish(idx, ROPE_C, ROPE_INK, n)


# ---------------------------------------------------------------- in his jaws
CLAMP = (7, 39, ["......ahi", ".MMMMMMMh", ".MMMMMMMh", ".MMMMMMhc", "..azBzphc", "..aaBzBpc", "..._aaaaac"])
MOUTHM = np.array([58, 20, 32])                          # the inside of his mouth
heads.MOUTH['rope'] = heads.MOUTH['tug'] = CLAMP
HOLD_PT = (11.5, 41.5)                                   # where the rope lies in his jaws, in the head picture
STATE = dict(mouth=None, head=None, n=0, by=[], sub={}, swing=None)


def hang(p, ang, length, n=6, curl=0.0):
    out = [p]; a = math.radians(ang); s = length / n
    for i in range(n):
        x, y = out[-1][0] - math.sin(a) * s, out[-1][1] + math.cos(a) * s
        if y > 87: x, y = out[-1][0] - s * (1 if ang > 20 else -1) * .9, 87      # the floor
        out.append((x, y)); a *= (1 - .12); a += math.radians(curl)
    return out


def swing_now():
    """how far the rope's ends swing on this frame: degrees from hanging straight down"""
    try: return STATE['swing'](STATE['n']) if STATE['swing'] else 0.0
    except IndexError: return 0.0


def put(L, img, keep=None):
    m = img[..., 3] > 0
    if keep is not None: m &= keep
    L.rgba[m] = img[m]; L.mask[m] = L.fixed[m] = True


def held(hl, mouth, at, tilt):
    """the rope in his jaws -> (a layer behind his head or None, a layer over it, its point). It shows outside the head's
    outline and in the open mouth, so his near lip stays in front of it"""
    T = Layer(sep=False, rim=False); q = R.head_map(at, tilt)
    if mouth == 'tug':
        room = ~hl.mask | (np.abs(hl.rgba[..., :3].astype(int) - MOUTHM).sum(-1) == 0)
        put(T, rope_path([q((7.5, 41.8)), q((13, 41.8))], (False, False)), room); return None, T, (*q((8.0, 41.8)), tilt)
    s, p, back = swing_now(), q(HOLD_PT), Layer(sep=False, rim=False)
    put(back, rope_path(hang((p[0] - 2, p[1] - .5), s * .8 + 34, 12), (False, True)))
    put(T, rope_path([(p[0] + .5, p[1] - .5)] + hang((p[0] + 1.5, p[1] + .5), s - 4, 14), (False, True), off=3)); return back, T, (*p, s)


MODULES = (A, base, walk, F, R, sleep, BN)


def render(fn, *a, sub=None, swing=None):
    """-> (frames, the rope's point per frame or None). While it draws, his head picture gets the rope: every other clip stays
    as it is. sub: mouths to swap ({'bone': 'rope'} turns the bone's clips into the rope's)"""
    hi, hl, co = A.head_img, A.head_layer, [m.compose for m in MODULES]

    def head_img(eyes='open', mouth='closed', ear=0.0):
        STATE['mouth'] = STATE['sub'].get(mouth, mouth); return hi(eyes, STATE['mouth'], ear)

    def head_layer(img, at, tilt=0.0, pivot='center'):
        L = hl(img, at, tilt, pivot); STATE['head'] = (L, STATE['mouth'], at, tilt); return L

    def composer(draw):
        def compose(layers):
            h, p = STATE['head'], None
            i = next((i for i, l in enumerate(layers) if h and l is h[0]), None) if h and h[1] in ('rope', 'tug') else None
            if i is not None:
                back, top, p = held(*h); layers = layers[:i] + ([back] if back else []) + [h[0], top] + layers[i + 1:]
            STATE['n'] += 1; STATE['head'] = None; out = draw(layers); STATE['by'].append((out, p)); return out
        return compose

    STATE.update(n=0, by=[], sub=sub or {}, swing=swing)
    A.head_img, A.head_layer = head_img, head_layer
    for m, c in zip(MODULES, co): m.compose = composer(c)
    try: fr = fn(*a)
    finally:
        A.head_img, A.head_layer = hi, hl
        for m, c in zip(MODULES, co): m.compose = c
    at = {id(o): p for o, p in STATE['by']}; pts = [at.get(id(f)) for f in fr]; STATE['by'] = []; return fr, pts


# ---------------------------------------------------------------- carrying it and offering it
st, dog = base.stand_frame, BN.dog
idle = lambda: A.idle_frame()


def low(m, ddy=0, ddx=0, dt=0, tail=-36, **h):
    """standing with it, his neck low and reaching (the bone's height)"""
    return dog(head=dict(BN.carry(ddx=ddx, ddy=ddy, dtilt=dt), mouth=m, **h), tail=('hang', tail))


def down():
    """from the ball's hold pose (head up) to the carrying height"""
    return [low('rope', -4, 1, 0, -40), low('rope', -2, 1, 0, -44), low('rope')]


def with_rope(seq):
    """ballchase / offer poses with the rope where they hold the ball"""
    out = []
    for kind, f in seq:
        f = copy.deepcopy(f)
        if kind == 'run':
            if f['ball']: f['spec']['head']['mouth'] = 'rope'
            out.append(R.frame(f['spec'])); continue
        h = f['head'] if kind == 'hop' else f
        if h.get('mouth') == 'chew': h['mouth'] = 'rope'
        out.append(F.frame(**f) if kind == 'hop' else st(**f))
    return out


# ---------------------------------------------------------------- tug of war
def brace(b=0., tilt=0., ear=-8, hdy=0., hdx=0., eyes='open', wag=60, step=0., mouth='tug', up=0., **k):
    """leaning back on the rope: rump low, front legs braced ahead of him, neck stretched along the rope. b: how hard, 0 to 1.
    up: 0 to 1, the rope goes up to your hand"""
    f = dict(pitch=5 + 2 * up + 4 * b, dx=2.5 + 2.4 * b, dy=5.5 + 2 * b, nf=((35, 92), 0, 0), ff=((27.5, 91), 0, 0), nh=((77, 92), 15 + 7 * b), fh=((71.5, 91), 15 + 7 * b), tail_in=3,
             head=dict(mouth=mouth, eyes=eyes, ear=ear, tilt=-3 + 20 * up + tilt, dx=-5 - 1.5 * b + hdx, dy=9 + 1.5 * b - 7 * up + hdy), tail=('up', wag - 14))
    f.update(k); return dog(**f)


HEAVE = [0, .35, .8, 1, .9, .7, .5, .25]


def tug_loop(up=0.):
    return [brace(HEAVE[i % 8], tilt=[0, 2, 4, 3, 0, -2, -2, -1][i % 8] * (1 if i < 8 else -1), ear=-8 - 6 * HEAVE[i % 8], eyes='half' if i % 8 in (2, 3, 4) else 'open',
                  wag=[60, 52, 44, 52][i % 4], up=up) for i in range(16)]


def tug_shake(up=0.):                                           # shakes his head hard, ears flying
    q = [(8, -16, 0), (13, -22, 1), (0, 4, 0), (-13, 16, -1)]
    return [brace(.8, tilt=q[i % 4][0], ear=q[i % 4][1], hdx=q[i % 4][2], eyes='closed' if i % 2 else 'half', wag=[60, 48, 36, 48][i % 4], up=up) for i in range(12)]


def tug_back():                                                 # winning: steps back, 2 px a frame, diagonal pairs
    out = []
    for i in range(8):
        def leg(x, y, ph, lift):
            u = ((i / 8) + ph) % 1.0
            if u < .5: return x + 4 - 16 * u, y, 0.
            s = (u - .5) * 2; return x - 4 + 8 * (s * s * (3 - 2 * s)), y - lift * math.sin(math.pi * s), -10 * math.sin(math.pi * s)
        a, b, c, d = leg(35, 92, 0, 4), leg(27.5, 91, .5, 3.5), leg(78, 92, .5, 3), leg(72.5, 91, 0, 3)
        out.append(brace(.7 + .2 * math.sin(math.pi * i / 2), tilt=[0, 2, 3, 2, 0, -2, -3, -2][i], nf=((a[0], a[1]), a[2], .6 if a[1] < 91 else 0), ff=((b[0], b[1]), b[2], .5 if b[1] < 90 else 0),
                         nh=((c[0], c[1]), 13), fh=((d[0], d[1]), 13), wag=[60, 50, 42, 50][i % 4]))
    return out


def tug_slide():                                                # you're dragging him: legs locked straight ahead, skidding
    return [brace(1.0, tilt=[1, 3, 0, -2][i], ear=-16, eyes='half' if i % 2 else 'open', pitch=11, dx=5, dy=[8, 8.5, 8, 7.5][i], hdx=[-1, -2, -1, -1][i], nf=((31 + [0, .6, 0, -.6][i], 92), 6, 0),
                  ff=((24, 91), 6, 0), nh=((74.5 + [0, 0, .8, .8][i], 92), 24), fh=((69, 91), 24), wag=[72, 66, 72, 78][i]) for i in range(4)]


def rear(a, i=0, eyes='open'):                                  # pulled up onto his hind legs, still hanging on
    pt = 34 * a; dx, dy = HP._hip_fixed(pt); w = math.sin(2 * math.pi * i / 8)
    return dog(pitch=pt, dx=dx + 1, dy=dy - 2 * a, nf=((42 - 12 * a, 92 - 26 * a + 2 * w), -34 * a, 1.6 * a), ff=((34.5 - 6 * a, 91 - 25 * a - 2 * w), -30 * a, 1.4 * a), nh=((75, 92), 2), fh=((70, 91), 2),
               head=dict(mouth='tug', eyes=eyes, ear=-10, tilt=34 * a + 2 * w, dx=-1, dy=1), tail=('hang', -30 - 8 * abs(w)))


def hanging(i):                                                 # off the floor: all four legs in the air, only his jaws hold him
    w = math.sin(2 * math.pi * i / 4); v = math.cos(2 * math.pi * i / 4)
    return dog(pitch=56, dx=-9, dy=-4, nf=((20 + 2 * w, 65 + v), -40 + 6 * w, 0), ff=((24 - 2 * w, 63 - v), -34 - 6 * w, 0), nh=((48 + 1.5 * v, 92 - 2), -12 + 6 * w), fh=((43 - 1.5 * v, 91 - 2.5), -8 - 6 * w),
               head=dict(mouth='tug', eyes='open', ear=6 + 6 * w, tilt=40, dx=0, dy=1), tail=('hang', 14 + 6 * w))


def tug_slip():
    """your pull wins: the rope slides out of his teeth, he rocks back, gives his head a shake and looks up at it: again!"""
    out = [brace(.9, tilt=6, mouth='bark', ear=6, hdx=2), brace(.9, tilt=8, mouth='bark', ear=10, hdx=4, pitch=4, wag=50),
           dog(pitch=2, dx=2, dy=2, nf=((38, 90), -8, .8), ff=((31, 91), 0, 0), nh=((78, 92), 8), fh=((72.5, 91), 8), head=dict(mouth='chew', tilt=6, dx=0, dy=1, ear=12), tail=('up', 60))]
    return out + [st(ear=18, tilt=9, eyes='half', tail=('hang', -44)), st(ear=-6, tilt=-8, eyes='half', tail=('hang', -40)), st(ear=8, tilt=5, tail=('hang', -44)), st(head_dy=-1, tilt=9, tail=('hang', -48), mouth='tongue'),
                  st(head_dy=-1, tilt=12, tail=('hang', -42), mouth='tongue'), st(head_dy=-1, tilt=12, tail=('hang', -36), mouth='tongue'), st(head_dy=-1, tilt=8, tail=('hang', -42), mouth='tongue'), st(tilt=3, tail=('hang', -34)), idle()]


def tug_win():
    """you let go: he sits back with a jolt, catches himself, then shakes his prize and stands there proudly with it"""
    out = [brace(1., tilt=8, mouth='rope', ear=8, hdx=2, eyes='open'),
           dog(pitch=7, dx=5, dy=6, nf=((31, 88), -14, .6), ff=((24.5, 87), -12, .5), nh=((76, 92), 16), fh=((70.5, 91), 16), head=dict(mouth='rope', tilt=10, dx=0, dy=3, ear=12), tail=('up', 66)),
           dog(pitch=5, dx=3, dy=5, nf=((35, 91), -6, .8), ff=((28, 90), -5, .6), nh=((76, 92), 13), fh=((70.5, 91), 13), head=dict(mouth='rope', tilt=6, dx=-1, dy=3, ear=6), tail=('up', 58)),
           dog(pitch=1, dx=1, dy=2, nf=((40, 92), 0, .8), ff=((33, 91), 0, .6), nh=((75.5, 92), 6), fh=((70.5, 91), 6), head=dict(mouth='rope', tilt=2, dx=-2, dy=4), tail=('up', 50))]
    q = [(9, -12), (13, -18), (0, 6), (-12, 16)]
    out += [low('rope', 0, [0, 1, 0, -1][i % 4], q[i % 4][0], [-40, -48, -54, -48][i % 4], ear=q[i % 4][1], eyes='closed' if i % 2 else 'half') for i in range(12)]
    return out + [low('rope', -2, 0, 3, -48), low('rope', -3, 0, 5, -54, ear=6), low('rope', -3, 0, 5, -48), low('rope', -2, 0, 3, -42), low('rope', -1, 0, 1, -40), low('rope')]


# ---------------------------------------------------------------- all clips
C = {}                                                          # name -> how it's drawn, fps, loop, moves, sound cues, pull


def add(name, fn, *a, fps=16, loop=False, move=None, cues=(), sub=None, swing=None, **extra):
    C[name] = dict(draw=lambda: render(fn, *a, sub=sub, swing=swing), fps=fps, loop=loop, move=move, cues=cues, **extra)


def _all():
    T, sub = O.T_MOVE, {'bone': 'rope'}; sw = lambda a, n: (lambda i: a * math.sin(2 * math.pi * i / n))
    add('rope_hold_loop', BN.hold_loop, fps=8, loop=True, sub=sub, swing=sw(5, 12))
    add('rope_trot_start', BN.trot_start, move=T['carry_start'], sub=sub, swing=sw(12, 6), cues=[(3, 'step')])
    add('rope_trot_loop', BN.trot_loop, loop=True, move=T['carry_loop'], sub=sub, swing=sw(16, 6), cues=[(0, 'step'), (3, 'step')])
    add('rope_trot_stop', BN.trot_stop, move=T['carry_stop'], sub=sub, swing=lambda i: [18, 22, 14, -8, -10, 0][i], cues=[(4, 'step')])
    for u, up in (('', False), ('_up', True)):
        add(f'rope_offer{u}_start', lambda up=up: [low('rope', -2, 0, 1, -40), low('rope', -4, 1, 1, -44)] + with_rope(O.offer_start(up)), swing=sw(5, 6))
        add(f'rope_offer{u}_loop', lambda up=up: with_rope(O.offer_frames(up)), loop=True, swing=sw(14, 8), cues=[(3, 'step', .5), (7, 'step', .5)])
        add(f'rope_offer{u}_end', lambda up=up: with_rope(O.offer_end(up))[:-1] + down(), swing=sw(5, 6))
    seq, mv = BC.catch_low()
    add('rope_pick', lambda: with_rope(seq) + down(), move=mv + [0] * 3, swing=lambda i: [0, 0, 0, 25, 12, -10, 6, -3, 0][i], cues=[(2, 'tooth')])
    add('tug_start', lambda: [low('tug', 0, -1, 0, -44), low('tug', 1, -2, -2, -50), brace(0, dx=1, dy=2, nf=((38, 90), -8, .6), ff=((31.5, 91), 0, 0), nh=((76.5, 92), 6), fh=((71, 91), 6), wag=70), brace(0, dx=2.5, dy=4)], cues=[(0, 'tooth')])
    add('tug_loop', tug_loop, loop=True, cues=[(1, 'growl', .5)], pull=[HEAVE[i % 8] for i in range(16)])
    add('tug_up_loop', tug_loop, 1., loop=True, cues=[(1, 'growl', .5)], pull=[HEAVE[i % 8] for i in range(16)])
    add('tug_shake', tug_shake, cues=[(0, 'growl')], pull=[.8] * 12)
    add('tug_up_shake', tug_shake, 1., cues=[(0, 'growl')], pull=[.8] * 12)
    add('tug_back_loop', tug_back, loop=True, move=[-2] * 8, cues=[(0, 'step'), (4, 'step')])
    add('tug_slide_loop', tug_slide, loop=True, cues=[(0, 'scrape', .3)])
    add('tug_rear_start', lambda: [rear(.25), rear(.6), rear(.9)], cues=[(0, 'growl', .5)])
    add('tug_rear_loop', lambda: [rear(1, i, 'half' if i in (3, 4) else 'open') for i in range(8)], loop=True)
    add('tug_hang_loop', lambda: [hanging(i) for i in range(4)], loop=True)
    add('tug_slip', tug_slip, move=[0, -4, -4, -2] + [0] * 8, cues=[(0, 'tooth'), (3, 'ear_flap')])
    sw = lambda i: [30, 40, 20, -10][i] if i < 4 else [28, 0, -46, 0][i % 4] if i < 16 else [30, -20, 12, -8, 4, 0][i - 16]
    add('tug_win', tug_win, move=[-3, -4, -3, -1] + [0] * 18, swing=sw, cues=[(1, 'step'), (4, 'growl', .5), (6, 'ear_flap')])


_all()
CLIPS = {n: (lambda c=c: c['draw']()[0]) for n, c in C.items()}
