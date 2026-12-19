"""Ronda looks at the camera (standing): turn the head to the viewer when clicked, hold the look (breathing loop
with a blink), turn back to the idle pose. Same canvas rules as the idle clips (96x96, facing left, paws on row 92)."""
import sys
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from dog import Layer, compose, spline
import poses3 as P
import anim as A
import front_head2 as FH


def body_layers(breath=0, neck_dx=0.0, neck_dy=0.0, tail=0):
    """the idle body without its head; the neck top and throat follow (neck_dx, neck_dy)"""
    far = Layer(sep=True, side=True)
    P.front_leg(far, (33, 67), (32, 80), (34.5, 91), dark=True, paw='small')
    P.hind_leg(far, (60, 69), (66, 78), (70, 91), (71, 61), dark=True)
    tl = P.tail_layer((75, 54 - breath), -24)
    A.shear_tail(tl, 58, tail)
    sil = []
    for x, y in P.STAND_SIL:
        if y <= 56:
            y -= breath
        if x < 41 and y < 52:
            k = 1.0 if y < 46 else 0.8
            x, y = x + neck_dx * k, y + neck_dy * k
        sil.append((x, y))
    body = Layer(sep=True)
    P.stand_body(body, sil=sil)
    nhl = Layer(sep=True, side=True)
    P.hind_leg(nhl, (64, 70), (71, 79), (75, 92), (76, 61))
    nhl.merge_poly([(62, 58), (79, 55), (79, 64), (70, 66.5), (63, 66.5)])
    nfl = Layer(sep=True, side=True)
    P.front_leg(nfl, (38.5, 68), (38.5, 81), (42, 92), paw='big')
    nfl.merge_poly([(28, 56), (46, 56), (46, 70.2), (28, 70.2)])
    return [tl, far, body, nhl, nfl]


import head_turn as HT
import side_turn as ST

CHIN = (28, 51)          # chin of the face-on head (its skull sits where the side head's skull was)
NECK = (-1, 1)           # the neck top and throat move with it
WIDTH = 0.86             # face-on head width vs front_head2: in proportion with the side head and the body
TURN = 24                # the in-between head: turned 24 degrees from facing the camera


def look_frame(head='front', breath=0, head_dy=0, eyes='open', mouth='closed', tail=0, ear=0.0, theta=TURN, k=0.0, head_dx=0):
    if head == 'side':
        # k > 0: the side head turned a little toward you (its muzzle foreshortened), head_dx slides it toward the neck
        layers = body_layers(breath, head_dx, head_dy, tail)
        img = ST.build(k, eyes, mouth, ear) if k else A.head_img(eyes, mouth, ear)
        hd = A.head_layer(img, (A.HEAD_AT[0] + head_dx, A.HEAD_AT[1] + head_dy), 0.0)
    else:
        img = HT.build(0 if head == 'front' else theta, mouth, eyes, WIDTH)
        layers = body_layers(breath, NECK[0], NECK[1] + head_dy, tail)
        hd = Layer(sep=False, rim=False)
        hd.paste(img, HT.ANCHOR, (CHIN[0], CHIN[1] + head_dy))
    return compose(layers + [hd])


def loop(blink=False):
    fr = []
    for i in range(12):
        f = dict(breath=A.BREATH[i], head_dy=-A.HEADUP[i], tail=A.TAILSW[i])
        if blink and i == 5: f['eyes'] = 'closed'
        if blink and i == 6: f['eyes'] = 'half'
        fr.append(f)
    return fr


SEQ = {
    # clicked: ears come up as he notices, the head swings round to face you
    #   the first in-betweens are the side head with its muzzle foreshortened (drawn like the side head), the last
    #   ones the face-on head turned 20 and 9 degrees (drawn like the face), so neither end of the turn pops
    'look_turn': [dict(head='side', head_dy=-1), dict(head='side', k=0.22, head_dx=1, head_dy=-1),
                  dict(head='side', k=0.42, head_dx=2, head_dy=-1), dict(head='turn', theta=20, head_dy=-1),
                  dict(head='turn', theta=9, head_dy=-1), dict(head='front', head_dy=-1)],
    # watching you: breathing, head a frame behind the chest, tail sway (the idle loop's rhythm)
    'look_loop': loop(False),
    'look_blink': loop(True),
    # back to the idle pose: one in-between, then the exact idle rest frame
    'look_back': [dict(head='turn', theta=9), dict(head='turn', theta=20), dict(head='side', k=0.42, head_dx=2, head_dy=-1),
                  dict(head='side', k=0.22, head_dx=1), dict(head='side', k=0.08), 'idle'],
}
LOOPING = {'look_loop', 'look_blink'}


def render(name):
    return [A.idle_frame() if f == 'idle' else look_frame(**f) for f in SEQ[name]]


if __name__ == '__main__':
    from PIL import Image, ImageDraw
    import numpy as np
    assert np.array_equal(look_frame('side'), A.idle_frame()), 'side head must match the idle rest frame'
    S = 3
    rows = [('idle', [A.idle_frame()]), ('look_turn', render('look_turn')), ('look_loop', render('look_loop')[:6]),
            ('look_blink', render('look_blink')[4:8]), ('look_back', render('look_back'))]
    fr = [(n + ' ' + str(i + 1), f) for n, fs in rows for i, f in enumerate(fs)]
    cols = 8
    out = Image.new('RGBA', (96 * S * cols, (96 * S + 14) * ((len(fr) + cols - 1) // cols)), (162, 204, 130, 255))
    d = ImageDraw.Draw(out)
    for k, (lab, f) in enumerate(fr):
        x, y = (k % cols) * 96 * S, (k // cols) * (96 * S + 14)
        out.alpha_composite(Image.fromarray(f).resize((96 * S, 96 * S), Image.NEAREST), (x, y))
        d.text((x + 4, y + 96 * S + 1), lab, fill=(0, 0, 0))
    out.save('/tmp/look_sheet.png')
    print('ok', len(fr))
