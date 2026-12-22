"""Ronda gets happy (random idle event). 96x96 frames, facing left, paws on row 92, in place (no moves).

happy_spin_hop  16 fps  he perks up, spins round twice after his tail (head leading, body curled), then two
                        bouncy hops with a happy bark on each, pants and settles back to the exact idle frame.
happy_bow       16 fps  play bow with his tail going, a pounce feint, springs up, tippy taps (no barking).
packet.py builds the rest of the happy pack from the pieces here (START, spin, SETTLE, ...).
The spin frames come from turn3d (the body turned in 3-D, drawn with the sprite textures); the rest are the
standing and hop rigs (base.stand_frame, fall.frame)."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import stand_frame, A, np
import fall as F
import turn3d as T

REST = dict(nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((75, 92), 0), fh=((70, 91), 0))


def hop(yip=True):
    m1, m2 = ('bark', 'bark') if yip else ('tongue', 'tongue')
    return [
        ('hop', dict(pitch=-2, dy=3, nf=((40.5, 92), 0, 1.6), ff=((34, 91), 0, 1.3), nh=((75.5, 92), 10), fh=((70.5, 91), 10),
                     head=dict(mouth='tongue', tilt=-4, dy=1), tail=('up', 50))),
        ('hop', dict(pitch=11, dy=-4, nf=((37, 85), -28, 0), ff=((33, 84), -24, 0), nh=((79.5, 90), -20), fh=((74.5, 89.5), -18),
                     head=dict(mouth=m1, tilt=8, dy=-1), tail=('up', 38))),
        ('hop', dict(pitch=7, dy=-11, nf=((34, 78), -40, 0), ff=((31, 77), -36, 0), nh=((78, 84), -24), fh=((73, 83.5), -20),
                     head=dict(mouth='chew', tilt=5, dy=-1), tail=('up', 46))),
        ('hop', dict(pitch=1, dy=-13, nf=((35, 77), -30, 0), ff=((31.5, 76), -26, 0), nh=((76, 81), -10), fh=((71, 80.5), -8),
                     head=dict(mouth=m2, tilt=8, dy=-1), tail=('up', 36))),
        ('hop', dict(pitch=-4, dy=-8, nf=((38, 83.5), -8, 0), ff=((33, 83), -6, 0), nh=((75, 83), -4), fh=((70, 82.5), -2),
                     head=dict(mouth='tongue', tilt=0), tail=('up', 46))),
        ('hop', dict(pitch=-3, dy=-1, nf=((40, 92), 0, 0.6), ff=((34, 91), 0, 0.5), nh=((75, 89), 0), fh=((70, 88.5), 0),
                     head=dict(mouth='tongue', tilt=-3, dy=1), tail=('up', 40))),
        ('hop', dict(pitch=-1, dy=2, nf=((40.5, 92), 0, 1.3), ff=((34, 91), 0, 1.0), nh=((75.5, 92), 8), fh=((70.5, 91), 8),
                     head=dict(mouth='tongue', tilt=-3, dy=1), tail=('up', 52))),
        ('hop', dict(pitch=0, dy=0, **REST, head=dict(mouth='tongue', tilt=1), tail=('up', 42))),
    ]


def spin(revs=2, step=30):
    """yaw 0 -> 360*revs; curl and head lead ramp in and out; feet step in diagonal pairs; tail wags"""
    out = []
    n = int(360 * revs / step)
    for i in range(1, n):
        yaw = i * step
        ramp = min(1.0, i / 3.0, (n - i) / 3.0)
        lift = {'nf': -3, 'fh': -3} if i % 2 else {'nh': -3, 'ff': -3}
        out.append(('spin', dict(yaw=yaw, curl=38 * ramp, head_lead=12 * ramp,
                                 tail=(1.0, math.sin(i * 2.2)), lift=lift, mouth='tongue')))
    return out


START = [('stand', dict(head_dy=-1, tilt=4, tail=('hang', -42), mouth='tongue')),
         ('stand', dict(head_dy=-2, tilt=6, tail=('up', 70), mouth='tongue', breath=1)),
         ('hop', dict(pitch=-3, dy=2, nf=((41, 92), 0, 1.2), ff=((34.5, 91), 0, 1.0), nh=((75.5, 92), 6), fh=((70.5, 91), 6),
                      head=dict(mouth='tongue', tilt=-2, dx=-1), tail=('up', 46)))]
SETTLE = [('stand', dict(head_dy=-1, tilt=2, tail=('up', 52), mouth='tongue')),
          ('stand', dict(head_dy=-1, tilt=2, tail=('up', 44), mouth='tongue', breath=1)),
          ('stand', dict(head_dy=-1, tilt=1, tail=('up', 60), mouth='tongue', breath=1)),
          ('stand', dict(head_dy=0, tilt=1, tail=('hang', -44), mouth='tongue')),
          ('stand', dict(tilt=0, tail=('hang', -40), eyes='half')),
          ('stand', dict(tail=('hang', -30))),
          ('idle', None)]

# ------------------------------------------------------------------ happy_bow (quiet: no barking)
from dog import rot


def _hip_fixed(pitch):
    """dx, dy that keep the hip where it is while the body pitches (front down for pitch < 0)"""
    v = (F.PIVOT[0] - 70.0, F.PIVOT[1] - 60.0)
    r = rot(v, (0, 0), pitch)
    return r[0] - v[0], r[1] - v[1]


def bow(pitch, heel_x, bend=0.0, wag=40, tilt=6, eyes='open', mouth='tongue', hdy=0, lift=0.0):
    dx, dy = _hip_fixed(pitch)
    return ('hop', dict(pitch=pitch, dx=dx, dy=dy, nf=((heel_x, 92 - lift), 0, bend), ff=((heel_x - 4.5, 91 - lift), 0, bend * 0.8),
                        nh=((75, 92), 0), fh=((70, 91), 0), head=dict(eyes=eyes, mouth=mouth, tilt=tilt, dy=hdy), tail=('up', wag)))


WAG = [22, 40, 56, 40]                      # a fast wag: one sweep every 4 frames at 16 fps


def tap(i, which):
    """tippy taps: one front paw up, the body bobbing with it"""
    nf, ff = ((42, 92), 0, 0), ((34.5, 91), 0, 0)
    if which == 'n':
        nf = ((40.5, 87.5), -12, 2.4)
    elif which == 'f':
        ff = ((33, 86.5), -12, 2.0)
    up = which in 'nf'
    return ('hop', dict(pitch=1 if up else 0, dy=-1 if up else 0, nf=nf, ff=ff, nh=((75, 92), 0), fh=((70, 91), 0),
                        head=dict(mouth='tongue', tilt=3 + (i % 2) * 3, dy=-1), tail=('up', WAG[i % 4])))


BOW_DOWN = [bow(-8, 40, 1.5, 44, 4), bow(-16, 34, 1.0, 24, 5), bow(-22, 29, 0.0, 50, 6), bow(-25, 27, 0.0, 22, 6)]
BOW_HOLD = []
for i in range(14):
    pounce = {6: (-19, 28, 0.0, 1.5), 7: (-15, 29, 0.0, 3.0), 8: (-23, 27, 0.0, 0.0)}.get(i)
    p, x, b, lift = pounce or ((-25 if i % 4 < 2 else -23.5), 27, 0.0, 0.0)
    BOW_HOLD.append(bow(p, x, b, WAG[i % 4], tilt=[6, 8, 11, 11, 9, 6, 4, 4, 6, 8, 11, 12, 10, 7][i],
                        eyes='half' if i in (3, 4, 11) else 'open'))
POP_UP = [bow(-14, 33, 0.0, 30, 6, lift=2.0),
          ('hop', dict(pitch=6, dy=-4, nf=((38, 86), -20, 1.0), ff=((33, 85), -18, 0.8), nh=((76, 91.3), -6), fh=((71, 90.3), -6),
                       head=dict(mouth='tongue', tilt=6, dy=-1), tail=('up', 50))),
          ('hop', dict(pitch=0, dy=1, nf=((41, 92), 0, 1.0), ff=((34.5, 91), 0, 0.8), nh=((75.5, 92), 5), fh=((70.5, 91), 5),
                       head=dict(mouth='tongue', tilt=2), tail=('up', 26)))]
TAPS = [tap(i, w) for i, w in enumerate('n.f.n.f.n.f.')]
SETTLE_B = [('stand', dict(head_dy=-1, tilt=3, tail=('up', 46), mouth='tongue')),
            ('stand', dict(head_dy=-1, tilt=2, tail=('up', 60), mouth='tongue', breath=1)),
            ('stand', dict(head_dy=-1, tilt=1, tail=('hang', -44), mouth='tongue', breath=1)),
            ('stand', dict(tilt=1, tail=('hang', -44), mouth='closed', eyes='half')),
            ('stand', dict(tail=('hang', -30))),
            ('idle', None)]

SEQ = {'happy_spin_hop': START + spin(2) + hop(True) + hop(True) + SETTLE,
       'happy_bow': START[:2] + BOW_DOWN + BOW_HOLD + POP_UP + TAPS + SETTLE_B}
FPS = {'happy_spin_hop': 16, 'happy_bow': 16}



def sound_frames(name):
    """the happy bark on each hop's take-off (its 2nd yip lands 2 frames later, on the open mouth)"""
    seq = SEQ[name]
    return [{'frame': i, 'sound': 'happy_bark'} for i, (k, f) in enumerate(seq)
            if k == 'hop' and f['head'].get('mouth') == 'bark' and seq[i - 1][1]['head'].get('mouth') == 'tongue'
            and f['pitch'] > 5]


def render_one(kind, f):
    if kind == 'idle':
        return A.idle_frame()
    if kind == 'stand':
        return stand_frame(**f)
    if kind == 'hop':
        return F.frame(**f)
    return T.spin_frame(**f)[0]


def render(name):
    return [render_one(k, f) for k, f in SEQ[name]]


if __name__ == '__main__':
    import tempfile
    from sheet import sheet
    from gif import gif
    for n in sys.argv[1:] or SEQ:
        fr = render(n)
        print(n, len(fr), sound_frames(n))
        sheet(fr, os.path.join(tempfile.gettempdir(), f'{n}.png'), S=2, cols=10)
        gif([A.idle_frame()] * 6 + fr, os.path.join(tempfile.gettempdir(), f'{n}.gif'), S=3, ms=62)
