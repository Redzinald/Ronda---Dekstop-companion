"""Ronda's high five. The user's hand cursor comes up in front of him, he sits, lifts his near paw up high with the pads to the
hand, holds it there, and claps it when the cursor touches it. No hand is drawn: the cursor is the hand.
96x96, facing left, paws on row 92, 16 fps, on the spot. From the idle rest frame, and back to it.

    high_five_start  12  sits and swings his paw up
    high_five_loop   24  loops: paw up, waiting for your hand
    high_five_hit    16  the clap on frame HIT, a heart; ends on the loop's pose
    high_five_end    10  paw down, gets up

    python ClaudeDrawItems/high_five.py          writes the strips, and their entries in ronda_anim.json and sounds.json

Clothes on the clips: clothes/README.md, Rebuilding."""
import os, sys, json, math
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import numpy as np
import anim as A
import poses3 as P
import pet2 as Q
import snack as SN
from base import stand_frame
from rig import C, rotsprite
from dog import Layer, compose, spline, ell, capsule, rot, HPAW, HPAW_PIV

# his paw held up, seen from the side: toes up, the pads (dark) to the left, toward the hand. Hand-placed pixels
PAW_ROWS = {
    'up': ["....aaa...",
           "...aCBya..",
           ".aaayCyBa.",
           ".aloaByCva",
           ".aleaCyBva",
           "..aabByCva",
           "...ayCyyva",
           ".aaaByvya.",
           "alnlaCyva.",
           "aleeayvya.",
           ".aeeayyva.",
           "..aaayvpa.",
           "....ayvpa."],
    # pushed flat against the hand: toes spread back, pads squashed
    'flat': [".....aaaa.",
             "...aaCBBya",
             "..aloaCyBa",
             "..aleaByva",
             "..aleaCyva",
             "..aeabByva",
             "...aayCyva",
             "..alaByvya",
             "..anlaCyva",
             "..alelyvya",
             "..aeeayyva",
             "...aaayvpa",
             "....ayvpa."]}
PAW_PIV = (6, 12)                                        # the middle of his wrist, at the paw's lower end


def paw_img(kind):
    rows = PAW_ROWS[kind]
    a = np.zeros((len(rows), len(rows[0]), 4), np.uint8)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != '.':
                a[y, x] = C[ch]
    return a


PAW = {k: paw_img(k) for k in PAW_ROWS}


def raised(L, elbow, wrist, ang, kind='up'):
    """upper arm, forearm up to the wrist, the paw standing on it"""
    up = (elbow[0] + 4, elbow[1] - 6)
    L.shape(capsule(elbow, 3.5, wrist, 2.6), 'tan', 1)
    L.shape(capsule(up, 4.8, elbow, 3.6), 'coat', 3)
    before = L.mask & L.fixed
    L.paste(PAW[kind], PAW_PIV, wrist, ang)
    if hasattr(L, 'held_up'):                            # clothes/dress.py is drawing him dressed
        L.held_up(before, rot((wrist[0] - 5, wrist[1] + 1.5), wrist, ang), ang, elbow, wrist)


def sit(a=0.0, eyes='open', mouth='closed', ear=0.0, far=0.0, head=(0, 0), tail=(0.0, 0.0), breath=0, arm=None, fold=None, front=False):
    """snack.py's sit with his near foreleg free. arm: (elbow, wrist, paw angle, paw kind); fold: tricks.py's folded paw
    (elbow, wrist, heel, angle); neither = paw on the floor. front: the paw is in front of his face"""
    import tricks as TR
    ear += -4 - max(0.0, a) * .38
    nx, ny = SN.neck(a)
    nx, ny = nx + head[0], ny + head[1]
    farl = Layer(sep=True, side=True)
    SN.front_paw(farl, False, 0)
    body = Layer(sep=True)
    body.shape(spline(SN.sit_sil(a, nx * .8 if nx > 0 else nx, ny, breath)), 'coat', 7)
    body.shape(spline([(46, 51.5), (51, 55), (57, 61), (62.5, 67.5), (67.5, 74.5), (71.5, 81.5), (72, 86), (68, 82),
                       (63, 75), (57.5, 68), (51.5, 61.5), (46.5, 56)]), 'saddle', 8)
    nape = [(37.5, 40), (40.5, 44), (43.5, 49.5), (41, 51.5), (37.5, 48), (35.6, 43)]
    body.shape(spline([(x + nx * .8 * k, y + ny * k) for (x, y), k in zip(nape, (1, .7, .2, .1, .4, .9))]), 'saddle_dk', 11)
    chest = [(28.6, 54), (31, 50), (32, 56), (31.4, 63.5), (29.8, 66), (28.2, 61.5), (27.8, 57)]
    body.shape(spline([(x + min(0, nx) * k, y + ny * k) for (x, y), k in zip(chest, (.3, .6, .2, 0, 0, 0, .1))]), 'chest', 9)
    haunch = Layer(sep=True)
    haunch.shape(ell(61.5, 81.5, 11.6, 9.8), 'coat', 13)
    haunch.merge_poly([(65, 68), (76, 72), (76, 93), (63, 93)])
    tl = SN.tail_layer(*tail)
    hind = Layer(sep=True, side=True)
    hind.paste(HPAW, HPAW_PIV, (55, 92))
    near = Layer(sep=True, side=True)
    if arm:
        raised(near, *arm)
    elif fold:
        TR.raised_leg(near, *fold)
    else:
        SN.front_paw(near, True, 0)
    near.merge_poly([(31, 50), (48, 52), (48, 70.2), (35, 70.2)])
    hd = A.head_layer(SN.head_img(eyes, mouth, ear, far), (SN.SIT_AT[0] + nx, SN.SIT_AT[1] + ny), a)
    return compose([tl, farl, body, haunch, hind] + ([hd, near] if front else [near, hd]))


# ---------------------------------------------------------------- the clips
ELBOW, WRIST = (28.5, 61), (10.5, 51)                    # his paw held up; the pads are at PADS
PADS = (4, 44)
LEAN = (6, 0)                                            # his head leans back out of the paw's way
WAG = SN.SWEEP16                                         # two sweeps a second


def up(dx=0.0, dy=0.0, ang=0.0, kind='up', a=12, head=LEAN, tail=0, mouth='tongue', **kw):
    return sit(a, head=head, mouth=mouth, tail=WAG[tail % 8], front=True,
               arm=((ELBOW[0] + dx * .25, ELBOW[1] + dy * .4), (WRIST[0] + dx, WRIST[1] + dy), ang, kind), **kw)


def lift(i, **kw):
    """his paw on its way up, 0-3: off the floor, folded under the elbow, swinging forward, nearly up"""
    if i < 2:
        fold = [((38, 68), (35.5, 78), (38, 87.5), -18), ((36, 66.5), (28.5, 72), (27, 80.5), -36)][i]
        return sit(4 + 2 * i, head=(1 + i, 0), fold=fold, **kw)
    if i == 2:
        return sit(9, head=(3, 0), arm=((32, 64.5), (18.5, 65), -52, 'up'), front=True, **kw)
    return sit(11, head=(5, 0), arm=((30, 62), (13, 56), -22, 'up'), front=True, **kw)


def start():
    st = lambda **kw: stand_frame(**dict(dict(ear=-6), **kw))
    down = [dict(d, tail=t) for d, t in zip(SN.FOLD, (-52, -46, -34))]
    out = [st(tail=('hang', -34)), st(eyes='up', head_dy=-1, tilt=5, tail=('hang', -48))]          # sees the hand (0-1)
    out += [Q.step(d, ear=-4, head_up=4) for d in down]                                          # sits (2-4)
    out += [sit(4, head=(0, 2), tail=WAG[1])]                                                      # (5)
    out += [lift(i, tail=WAG[2 + i], eyes='open') for i in range(4)]                               # paw up (6-9)
    out += [up(0, -2, 8, tail=6, a=14, mouth='closed'), up(0, -1, 4, tail=7, a=13)]                # a little too far, settles (10-11)
    return out


BOB = [0, 0, 0, -1, -1, -1, -1, 0, 0, 0, 0, 0, 0, 0, 0, -1, -1, 0, 0, -1, -1, 0, 0, 0]              # "come on!": two little taps at the air
PUSH = [0] * 14 + [-1, -1.5, -1, 0, -1, -1.5, -1, 0, 0, 0]


def loop():
    out = []
    for f in range(24):
        j = f // 2 % 12
        out.append(up(PUSH[f], BOB[f], tail=f, breath=A.BREATH[j], head=(LEAN[0], LEAN[1] - A.HEADUP[j]),
                      eyes={9: 'half', 10: 'closed', 11: 'half'}.get(f, 'open')))
    return out


SPARK = {'O': (59, 40, 8, 255), 'w': (255, 250, 224, 255), 'y': (255, 214, 92, 255)}


def spark(im, age):
    """short rays off the paw as it meets the hand; age 0-1"""
    out, pts = im.copy(), {}
    r0, r1 = [(8.5, 10), (10, 13.5)][age]
    cx, cy = PADS[0] + 2.0, PADS[1] + .5
    for deg in (44, 72, 100):
        c, s = math.cos(math.radians(deg)), -math.sin(math.radians(deg))
        for r in np.arange(r0, r1 + .1, .5):
            pts[int(round(cx + c * r)), int(round(cy + s * r))] = 'w' if r < r0 + 1.4 else 'y'
    free = lambda x, y: 0 <= x < 96 and 0 <= y < 96 and im[y, x, 3] == 0
    for x, y in pts:
        for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if q not in pts and free(*q):
                out[q[1], q[0]] = SPARK['O']
    for (x, y), ch in pts.items():
        if free(x, y):
            out[y, x] = SPARK[ch]
    return out


def heart(im, age, x=13, y=33):
    out = im.copy()
    if 0 <= age < SN.PT.LIFE:
        SN.PT.draw_heart(out, x + 1.2 * math.sin(age * .75), y - 1.7 * age + .04 * age * age, SN.PT.SIZE_BY_AGE[age])
    return out


HIT = 1                                                  # the frame his paw meets the hand


def hit():
    k = dict(ear=14)
    out = [up(-1.5, 0, -4, tail=0),                                                                # pushes forward (0)
           spark(up(-2.5, 0, 0, 'flat', tail=1, eyes='half', a=14, **k), 0),                       # clap (1)
           spark(up(-2.5, 0, 0, 'flat', tail=2, eyes='closed', a=15, **k), 1),
           up(1, 1, 8, tail=3, eyes='closed', a=16, **k),                                          # bounces back (3-5)
           up(1.5, 1, 10, tail=4, eyes='closed', a=17, **k), up(1, 1, 6, tail=5, eyes='closed', a=17, **k)]
    for i, (a, dy) in enumerate([(17, -1), (16, -1), (16, 0), (15, 0), (15, -1), (14, -1), (14, 0), (13, 0), (12, 0), (12, 0)]):
        out.append(up(0, 0, 4 if i < 1 else 0, tail=6 + i, a=a, head=(LEAN[0], dy),                 # pleased with himself (6-15)
                      eyes='closed' if i < 3 else 'half' if i < 4 else 'open', ear=[14, 14, 12, 9, 6, 4, 2, 0, 0, 0][i]))
    return [heart(f, i - 3) for i, f in enumerate(out)]


def end():
    out = [lift(i, tail=WAG[t], mouth='tongue' if i > 1 else 'closed') for i, t in ((3, 0), (2, 1), (1, 2), (0, 3))]
    out += [sit(2, tail=WAG[4]), sit(0, head=(0, 1), tail=WAG[5])]
    return out + [Q.step(d, ear=4) for d in Q.UP] + [A.idle_frame()]


CLIPS = dict(high_five_start=start, high_five_loop=loop, high_five_hit=hit, high_five_end=end)
FPS = 16
SOUNDS = {'high_five_hit': [{'frame': HIT, 'sound': 'pat'}]}


def main():
    from PIL import Image
    assets = os.path.join(HERE, '..', 'src', 'App', 'Assets')
    anim_at, sounds_at = os.path.join(assets, 'Sprites', 'ronda_anim.json'), os.path.join(assets, 'Sounds', 'sounds.json')
    anim, sounds = json.load(open(anim_at, encoding='utf-8')), json.load(open(sounds_at, encoding='utf-8'))
    for name, draw in CLIPS.items():
        fr = draw()
        Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(assets, 'Sprites', 'strips', f'{name}.png'))
        anim['clips'][name] = {'file': f'strips/{name}.png', 'frames': len(fr), 'fps': FPS, 'loop': name == 'high_five_loop', 'movePxPerFrame': [0] * len(fr)}
        print(f'{name}: {len(fr)} frames at {FPS} fps')
    sounds['clipEvents'].update(SOUNDS)
    open(anim_at, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(sounds_at, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')


if __name__ == '__main__':
    main()
