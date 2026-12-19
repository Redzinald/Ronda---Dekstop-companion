"""Ronda falling + landing. 8 fps, 96x96, facing left, near paws' floor row = 92.

Body-attached points (silhouette, leg roots, tail base, head anchor) are rotated by the body pitch
around PIVOT (positive = clockwise = head up, rear down) and shifted; paws are placed in world space,
so legs can reach for the floor whatever the body does.

Clips:  fall_start (2)  dragged -> falling, body swings level, legs reach down
        fall_loop  (4)  falling, legs paddle, ears and tail blown up        (loops)
        land       (9)  hind paws touch, front paws, squash, rebound, head shake, idle rest frame
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys, math
sys.path.insert(0, HERE)
import numpy as np
from dog import Layer, compose, spline, capsule, rot
import poses3 as P
import anim as A

PIVOT = (52.0, 57.0)
SAD = [(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5), (56, 51.6), (50, 50.6)]
BELLY = [(40, 69.6), (50, 65.6), (57, 64.4), (60, 65.6), (52, 67.6), (44, 69.4)]
NAPE = [(33.5, 42.5), (36.5, 40.5), (39.5, 44.5), (41, 48.5), (38.5, 49.5), (35, 47.5)]
CHEST = [(26, 54), (28.4, 50.5), (29.4, 56), (29, 64), (27.6, 67), (25.8, 62), (25.4, 57)]
# leg roots = the idle pose's, so `land` hands over to idle without a jump
NF_ELBOW, FF_ELBOW = (38.5, 68.0), (33.0, 67.0)
NH_STIFLE, FH_STIFLE = (64.0, 70.0), (60.0, 69.0)
NH_BACK, FH_BACK = (76.0, 61.0), (71.0, 61.0)
NH_MERGE = [(62, 58), (79, 55), (79, 64), (70, 66.5), (63, 66.5)]
NF_MERGE = [(28, 56), (46, 56), (46, 70.2), (28, 70.2)]
TAIL_UP, TAIL_HANG = (71, 52), (75, 54)


class Pose:
    def __init__(self, pitch=0.0, dx=0.0, dy=0.0):
        self.pitch, self.dx, self.dy = pitch, dx, dy

    def T(self, p):
        x, y = rot(p, PIVOT, self.pitch)
        return (x + self.dx, y + self.dy)

    def off(self, p, v):
        """p (world) + body-space offset v rotated with the body"""
        r = rot(v, (0, 0), self.pitch)
        return (p[0] + r[0], p[1] + r[1])


def front_leg(L, pose, elbow0, heel, paw_ang=0.0, bend=0.0, dark=False, paw='big'):
    """elbow -> wrist -> pastern -> reference paw. bend pushes the wrist toward the back (carpus flex)."""
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    pimg, ppiv = (P.FPAW_BIG, P.FPAW_BIG_PIV) if paw == 'big' else (P.FPAW_SM, P.FPAW_SM_PIV)
    elbow = pose.T(elbow0)
    up = pose.T((elbow0[0] + 0.5, elbow0[1] - 6))
    pastern = rot((heel[0] - 2.6, heel[1] - 5.2), heel, paw_ang)
    vx, vy = pastern[0] - elbow[0], pastern[1] - elbow[1]
    n = math.hypot(vx, vy) or 1.0
    wr = (elbow[0] + vx * 0.62 + bend * vy / n, elbow[1] + vy * 0.62 - bend * vx / n)
    L.shape(capsule(elbow, 3.3, wr, 2.7), tan, 1)
    L.shape(capsule((wr[0] + 0.5, wr[1]), 2.9, pastern, 2.2), tan, 2)
    L.shape(capsule(up, 4.5, elbow, 3.3), coat, 3)
    L.paste(pimg, ppiv, heel, paw_ang, shade=0.72 if dark else 1.0)


def hind_leg(L, pose, stifle0, back0, heel, ang=0.0, dark=False):
    """thigh shape (rotates with the body) + the reference's exact hock->paw pixels rotated by ang
    (ang < 0: paw behind the hock, trailing; ang > 0: paw ahead of the hock, crouched/reaching)"""
    coat, tan = ('coat_dk', 'tan_dk') if dark else ('coat', 'tan')
    stifle, back_top = pose.T(stifle0), pose.T(back0)
    hk = rot((heel[0] - 2, heel[1] - 14), heel, ang)
    hock = (hk[0], hk[1] + 1.5)
    h = lambda v: (hock[0] + rot(v, (0, 0), ang)[0], hock[1] + rot(v, (0, 0), ang)[1])
    poly = [stifle, pose.off(stifle, (4, -5)), back_top, pose.off(back_top, (1, 7)),
            h((3.0, -1)), h((2.6, 2)), h((-2.4, 2)), h((-2.8, -2)), pose.off(stifle, (1, 3))]
    L.shape(spline(poly), coat, 4)
    L.shape(spline([pose.off(stifle, (1, 2)), h((-2.8, -2)), h((-2.4, 2)), h((2.6, 2)), h((3.2, -3)),
                    pose.off(stifle, (6, 0))]), tan, 5)
    L.paste(P.HLOW, P.HLOW_PIV, heel, ang, shade=0.72 if dark else 1.0)


def body_layer(pose, neck=(0.0, 0.0)):
    B = Layer(sep=True)
    pts = []
    for x, y in P.STAND_SIL:
        if x < 41 and y < 52:                        # neck / throat follow the head
            k = 1.0 if y < 46 else 0.8
            x, y = x + neck[0] * k, y + neck[1] * k
        pts.append(pose.T((x, y)))
    B.shape(spline(pts), 'coat', 7)
    B.shape(spline([pose.T(p) for p in SAD]), 'saddle', 8)
    B.shape(spline([pose.T(p) for p in BELLY]), 'coat_dk', 10)
    B.shape(spline([pose.T((x + neck[0] * (1.0 if y < 46 else 0.8), y + neck[1] * (1.0 if y < 46 else 0.8)))
                    for x, y in NAPE]), 'saddle_dk', 11)
    B.shape(spline([pose.T(p) for p in CHEST]), 'chest', 9)
    return B


def frame(pitch=0.0, dx=0.0, dy=0.0, nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0),
          nh=((75, 92), 0), fh=((70, 91), 0), head=None, tail=('hang', -24)):
    """nf/ff: (heel, paw_ang, bend)   nh/fh: (heel, ang)   head: eyes, mouth, ear, tilt, dx, dy   tail: (kind, world angle)"""
    hd = dict(eyes='open', mouth='closed', ear=0.0, tilt=0.0, dx=0.0, dy=0.0)
    hd.update(head or {})
    pose = Pose(pitch, dx, dy)
    far = Layer(sep=True, side=True)
    front_leg(far, pose, FF_ELBOW, ff[0], ff[1], ff[2], dark=True, paw='small')
    hind_leg(far, pose, FH_STIFLE, FH_BACK, fh[0], fh[1], dark=True)
    kind, tang = tail
    tl = P.tail_layer(pose.T(TAIL_UP if kind == 'up' else TAIL_HANG), tang, hang=(kind == 'hang'))
    body = body_layer(pose, (hd['dx'], hd['dy']))
    nhl = Layer(sep=True, side=True)
    hind_leg(nhl, pose, NH_STIFLE, NH_BACK, nh[0], nh[1])
    nhl.merge_poly([pose.T(p) for p in NH_MERGE])
    nfl = Layer(sep=True, side=True)
    front_leg(nfl, pose, NF_ELBOW, nf[0], nf[1], nf[2], paw='big')
    nfl.merge_poly([pose.T(p) for p in NF_MERGE])
    at = pose.T((A.HEAD_AT[0] + hd['dx'], A.HEAD_AT[1] + hd['dy']))
    hl = A.head_layer(A.head_img(hd['eyes'], hd['mouth'], hd['ear']), at, hd['tilt'])
    return compose([tl, far, body, nhl, nfl, hl])


# ------------------------------------------------------------------ falling
FALL_PITCH = 9.0
FALL_BASE = dict(nf=((26.0, 85.0), -32), ff=((31.0, 81.5), -24), nh=((79.0, 89.0), -22), fh=((73.5, 85.5), -14))
FALL_DY = -3


def fall_loop_frames(n=4):
    out = []
    ph = {'nf': 0.0, 'ff': math.pi, 'nh': math.pi / 2, 'fh': 3 * math.pi / 2}   # paddling, legs out of step
    for k in range(n):
        th = 2 * math.pi * k / n
        legs = {}
        for leg, base in FALL_BASE.items():
            (x, y), a = base
            legs[leg] = ((x + 1.3 * math.cos(th + ph[leg]), y + 1.3 * math.sin(th + ph[leg])), a + 4 * math.sin(th + ph[leg]))
        out.append(dict(pitch=FALL_PITCH, dy=FALL_DY,
                        nf=(legs['nf'][0], legs['nf'][1], 0), ff=(legs['ff'][0], legs['ff'][1], 0),
                        nh=legs['nh'], fh=legs['fh'],
                        head=dict(eyes='open', mouth='bark', ear=14 + 6 * math.sin(th), tilt=-4),
                        tail=('up', 14 + 7 * math.sin(th + math.pi / 2))))
    return out


def fall_start_frames():
    """from the dragged pose (hanging, head up) the body swings level while the legs reach down"""
    return [
        dict(pitch=52, dx=-12, dy=-7, nf=((15.5, 66), -38, 0), ff=((19.5, 63.5), -34, 0),
             nh=((37.5, 92), -10), fh=((33.5, 90), -6),
             head=dict(eyes='open', mouth='bark', ear=18, tilt=6), tail=('hang', 18)),
        dict(pitch=26, dx=-5, dy=-4, nf=((21.5, 78), -32, 0), ff=((25.5, 76), -28, 0),
             nh=((62, 92), -24), fh=((57.5, 90.5), -20),
             head=dict(eyes='open', mouth='bark', ear=16, tilt=2), tail=('up', 62)),
    ]


# ------------------------------------------------------------------ landing
def land_frames():
    return [
        # hind paws touch first, front still reaching
        dict(pitch=7, dy=0, nf=((32, 88.5), -18, 0), ff=((35.5, 87.5), -14, 0), nh=((76, 92), 2), fh=((71, 91), 2),
             head=dict(eyes='open', mouth='bark', ear=12, tilt=-4), tail=('up', 30)),
        # front paws land, body levels and starts to give
        dict(pitch=1, dy=2, nf=((38.5, 92), 0, 1.0), ff=((33.5, 91), 0, 0.8), nh=((75.5, 92), 6), fh=((70.5, 91), 6),
             head=dict(eyes='closed', mouth='closed', ear=-4, tilt=-6, dy=1), tail=('up', 62)),
        # squash: legs flexed, head dipped, ears flop forward
        dict(pitch=0, dy=4, nf=((40, 92), 0, 1.8), ff=((34.5, 91), 0, 1.5), nh=((75.5, 92), 11), fh=((70.5, 91), 11),
             head=dict(eyes='closed', mouth='closed', ear=-10, tilt=-9, dy=2), tail=('up', 96)),
        # rebound
        dict(pitch=0, dy=1, nf=((41, 92), 0, 0.6), ff=((34.5, 91), 0, 0.5), nh=((75, 92), 4), fh=((70, 91), 4),
             head=dict(eyes='open', mouth='closed', ear=6, tilt=-2), tail=('up', 70)),
        # stretch up a touch past rest
        dict(pitch=0, dy=-1, nf=((42, 92), 0, 0), ff=((34.5, 91), 0, 0), nh=((75, 92), 0), fh=((70, 91), 0),
             head=dict(eyes='open', mouth='closed', ear=2, tilt=1, dy=-1), tail=('hang', -52)),
        # head shake: one way, the other, settle
        dict(head=dict(eyes='half', ear=18, tilt=9), tail=('hang', -42)),
        dict(head=dict(eyes='half', ear=-6, tilt=-8), tail=('hang', -33)),
        dict(head=dict(eyes='open', ear=8, tilt=3), tail=('hang', -27)),
        None,                                      # exact idle rest frame
    ]


SEQ = {'fall_start': fall_start_frames(), 'fall_loop': fall_loop_frames(), 'land': land_frames()}
LOOPING = {'fall_loop'}


def render(name):
    return [A.idle_frame() if f is None else frame(**f) for f in SEQ[name]]


def lowest_row(img):
    return int(np.nonzero(img[..., 3].any(1))[0].max())


if __name__ == '__main__':
    from PIL import Image, ImageDraw
    S = 4
    seqs = [('dragged+fall_start', [P.dragged()] + render('fall_start')), ('fall_loop', render('fall_loop')),
            ('land', render('land'))]
    for name, fr in seqs:
        out = Image.new('RGBA', (len(fr) * 96 * S, 96 * S + 20), (162, 204, 130, 255))
        d = ImageDraw.Draw(out)
        for i, f in enumerate(fr):
            x = i * 96 * S
            d.line([(x, 93 * S), (x + 96 * S, 93 * S)], fill=(120, 150, 95))
            out.alpha_composite(Image.fromarray(f, 'RGBA').resize((96 * S, 96 * S), Image.NEAREST), (x, 0))
            d.rectangle([x, 0, x + 96 * S - 1, 96 * S - 1], outline=(140, 180, 110))
            d.text((x + 6, 96 * S + 4), f'{i}  low={lowest_row(f)}', fill=(0, 0, 0))
        out.save(f'{HERE}/cs_{name}.png')
        print(name, len(fr), [lowest_row(f) for f in fr])
