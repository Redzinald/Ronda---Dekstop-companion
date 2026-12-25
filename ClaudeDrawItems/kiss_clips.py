"""The two ordinary clips of the kiss trick, 96x96, facing left, no movement, 16 fps, played once (the close-up between them: kiss.py):

    kiss_turn (16)  from idle he turns to you and wags
    kiss_wag  (68)  back from the glass he wags at you, turns back, ends on the idle rest frame"""
import math
import numpy as np
import anim as A
import dog as D
import turn3d as T
import heads3d as HD


def turned(yaw, lead=0, tail=(1, 0), lift=None, eyes='open', mouth='tongue', head=True):
    """turn3d.py's turning dog, but the edge of his tail is not drawn over his face (spin_frame does that)"""
    L, edge = T.to_layer(*T.render_body(yaw, 0.0, 0.0, tail, lift, (0.0, 0.0)))
    if not head:
        im = D.compose([L])
    else:
        hl = HD.head_layer(yaw + lead, yaw, 0, 0, eyes, mouth)[0]
        im = D.compose([L, hl]); edge = edge & ~hl.mask
    im[edge & (im[..., 3] > 0)] = (22, 24, 30, 255)
    return im


def face(yaw, lead=0, eyes='open', mouth='tongue'):
    """only his head, where turned() draws it"""
    return HD.head_layer(yaw + lead, yaw, 0, 0, eyes, mouth)[0].rgba


def turn():
    out = [turned(y, 6, (1, math.sin(i * 1.6)), {'nf': -2} if i % 2 else {'ff': -2}, mouth='closed') for i, y in enumerate((18, 40, 64, 80))]
    return out + [turned(90, 0, (1, math.sin(i * 1.6)), mouth='tongue' if i > 3 else 'closed', eyes='closed' if i == 7 else 'open') for i in range(12)]


def wag():
    out = [turned(90, 0, (1, math.sin(i * 1.6)), eyes='closed' if i % 26 in (8, 9, 10) else 'open') for i in range(64)]
    return out + [turned(y, 4, (1, 0), mouth='closed') for y in (70, 46, 22)] + [A.idle_frame()]


CLIPS = dict(kiss_turn=turn, kiss_wag=wag)
