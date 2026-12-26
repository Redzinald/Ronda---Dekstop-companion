"""The poses every toy shares (standing, trotting and offering with it in his mouth) and the ones the squeaky duck lies or bows in.
96x96, facing left, paws on row 92, 16 fps. squeaky.py adds the duck's own clips to C."""
import os, sys, math, copy, json
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import toykit as K
from toykit import BN, BC, O, HP, A, run as R, base, fall as F, sleep as S
from dog import Layer
st, dog, idle = base.stand_frame, BN.dog, A.idle_frame
WAG = [22, 40, 56, 40]
C = {}                                                          # name -> dict(frames, rec, fps, loop, move, cues, ...)

def add(name, fn, *a, fps=16, loop=False, move=None, cues=(), sub=None, swing=None, **extra):
    fr, rec = K.render(fn, *a, sub=sub, swing=swing)
    C[name] = dict(frames=fr, rec=rec, fps=fps, loop=loop, move=list(move or [0] * len(fr)), cues=[list(c) for c in cues], **extra)
    assert len(C[name]['move']) == len(fr), (name, len(fr), len(C[name]['move']))


def low(m, ddy=0, ddx=0, dt=0, tail=-36, **h):                    # standing with the toy, neck low and reaching (the bone's height)
    return dog(head=dict(BN.carry(ddx=ddx, ddy=ddy, dtilt=dt), mouth=m, **h), tail=('hang', tail))


def settle(m):                                                  # from the catches' last pose (head up) down to the carrying height
    return [low(m, -4, 1, 0, -40), low(m, -2, 1, 0, -44), low(m)]


def pose_seq(seq, m):
    """ballchase / offer poses with the toy where they hold the ball"""
    out = []
    for kind, f in seq:
        if kind == 'idle': out.append(idle()); continue
        f = copy.deepcopy(f)
        if kind == 'run':
            if f['ball']: f['spec']['head']['mouth'] = m
            out.append(R.frame(f['spec'])); continue
        ball = f.pop('ball', True); h = f['head'] if kind == 'hop' else f
        if h.get('mouth') == 'chew' and ball: h['mouth'] = m
        out.append(F.frame(**f) if kind == 'hop' else st(**f))
    return out


def shared(t, m=None):
    m = m or t; sub = {'bone': m}; T = O.T_MOVE; sw = lambda a, n, ph=0: (lambda i: a * math.sin(2 * math.pi * i / n + ph))
    add(f'{t}_hold_loop', BN.hold_loop, fps=8, loop=True, sub=sub, swing=sw(5, 12))
    add(f'{t}_trot_start', BN.trot_start, move=T['carry_start'], sub=sub, swing=sw(12, 6), cues=[(3, 'step')])
    add(f'{t}_trot_loop', BN.trot_loop, loop=True, move=T['carry_loop'], sub=sub, swing=sw(16, 6), cues=[(0, 'step'), (3, 'step')])
    add(f'{t}_trot_stop', BN.trot_stop, move=T['carry_stop'], sub=sub, swing=lambda i: [18, 22, 14, -8, -10, 0][i], cues=[(4, 'step')])
    def offers(up):
        u = '_up' if up else ''; e = dict(sub=None)
        rise = lambda: [low(m, -2, 0, 1, -40), low(m, -4, 1, 1, -44)] + pose_seq(O.offer_start(up), m)
        fall_ = lambda: pose_seq(O.offer_end(up), m)[:-1] + [low(m, -4, 1, 0, -40), low(m, -2, 1, 0, -44), low(m)]
        add(f'{t}_offer{u}_start', rise, swing=sw(5, 6))
        add(f'{t}_offer{u}_loop', lambda: pose_seq(O.offer_frames(up), m), loop=True, swing=sw(14, 8), cues=[(3, 'step', .5), (7, 'step', .5)])
        add(f'{t}_offer{u}_end', fall_, swing=sw(5, 6))
        add(f'{t}_give{u}', lambda: pose_seq(O.give(up), m), cues=[(1, {'duck': 'toy', 'disc': 'tooth'}.get(t, 'tooth'))])
    offers(False); offers(True)
    seq, mv = BC.catch_low()
    add(f'{t}_pick', lambda: pose_seq(seq, m) + settle(m), move=mv + [0] * 3, swing=lambda i: [0, 0, 0, 25, 12, -10, 6, -3, 0][i], catch=2,
        cues=[(2, {'duck': 'toy', 'disc': 'tooth'}.get(t, 'tooth'))])

FL = 92
duck_y = lambda ang=0, sq=0: FL - (int(np.nonzero(K.duck_img(ang, sq)[..., 3].any(1))[0].max()) - 13)

def duck_layer(x, y, ang=0.0, sq=0.0):
    L = Layer(sep=False, rim=False); K.paste_px(L, K.duck_img(ang, sq), x, y); L.tag = ('dk', x, y, ang, sq); return L


def pose(p):
    """a flat dict of numbers -> dog(): hips stay put when the front end goes down"""
    p = dict(p); pt = p.get('pitch', 0.0); dx, dy = HP._hip_fixed(pt); d = p.get('duck')
    if d: d = (d[0], duck_y(d[1], d[2]) - (d[3] if len(d) > 3 else 0), d[1], d[2])
    return dog(pitch=pt, dx=dx + p.get('dx', 0), dy=dy + p.get('dy', 0), nf=p['nf'], ff=p['ff'], nh=p['nh'], fh=p['fh'], breath=p.get('breath', 0),
               head=dict(mouth=p['mouth'], eyes=p['eyes'], ear=p['ear'], tilt=p['tilt'], dx=p['hdx'], dy=p['hdy']), tail=(p['tk'], p['tail']),
               bone=d, over=p.get('over', True))

REST = dict(mouth='closed', eyes='open', ear=0, tilt=0, hdx=0, hdy=0, pitch=0, dx=0, dy=0, nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((75, 92), 0),
            fh=((70, 91), 0), tk='hang', tail=-24, over=True)

def duck_lie(hdy=6.5, tilt=-6, mouth='duck', eyes='open', ear=2, tail=None, tin=0, nf=((21, 91), 0, 0), breath=0., hdx=0., bone=None, over=True):
    return BN.lie(hdy=hdy, hdx=hdx, tilt=tilt, mouth=mouth, eyes=eyes, ear=ear, bone=bone, nf=nf, tail=S.TAIL if tail is None else tail, breath=breath, over=over, tail_in=tin)


def duck_get_up():
    out = [duck_lie(7, -3, ear=6), duck_lie(7, -3, ear=6, nf=S.LYING['nf'])]
    for d, k, tail, soft, h in zip(S.Q.UP, (0.88, 0.96, 1.0), (-50, -42, -40), (0.6, 0.3, 0.0), (6, 5, 5)):
        out.append(dog(pitch=d['pitch'], dy=d['dy'], nf=d['nf'], ff=d['ff'], nh=d['nh'], fh=d['fh'], k=k, soft=soft, head=dict(BN.carry(ddy=h - 5, ear=4), mouth='duck'), tail=('hang', tail)))
    return out + [low('duck', -1, 0, 1, -48), low('duck', 0, 0, 0, -42), low('duck')]


def with_loose(fn):
    keep = BN.bone_layer; BN.bone_layer = duck_layer
    try: return fn()
    finally: BN.bone_layer = keep
