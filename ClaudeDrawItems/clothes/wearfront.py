"""every clothes piece on Ronda as he faces you (turn3d yaw 90), in two parts: under = what lies on his body, drawn whole even where
his head covers it; over = what lies in front of his head. 128 x 128, his 96 px frame starts at (16, 16)"""
import os, sys
CL = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.dirname(CL), CL): sys.path.insert(0, p)
import numpy as np
import dress as DR
import allclips; allclips.clip_groups(); DR.hook_modules()
import items as I, items2 as I2, items3, items4
import turn3d as T, heads3d as HD
P = DR.PAD
KEYS = [i.key for i in I.ITEMS]                                             # plus glasses_r and sixseven_r, for when he faces right


def shot(key, head, lift=None, tail=(1.0, 0.0), n=1, f=0):
    """frame with the piece on, and without"""
    def one(it):
        DR.ITEM = it; DR.CALL = f; DR.EXTRA.clear(); DR.CLIP = ('happy_spin', 64, 16); DR.SWING = {}
        try:
            h = HD.head_layer(90, 90, 0, 0, 'open', 'tongue')[:2] if head else None
            im = T.frame(90, 0, 0, tail, lift, head=h)
        finally: DR.ITEM = None
        return im, (DR.EXTRA[-1][0] if DR.EXTRA else None), (h[0].mask if h else None)
    d, ex, hm = one(I.BYKEY[key]); p, _, _ = one(None)
    m = (d != p).any(-1)
    big = np.zeros((96 + 2 * P,) * 2 + (4,), np.uint8)
    if ex is not None: big[:] = ex; big[93 + P:] = 0
    mid = big[P:-P, P:-P]; mid[(p[..., 3] > 0) | m] = 0; mid[m] = d[m]
    return I2.real(big), hm


def parts(key, lift=None, f=0):
    slot = I.BYKEY[key].slot
    full, hm = shot(key, True, lift, f=f)
    hm = np.pad(hm, P)
    if slot in ('head', 'face'): return np.zeros_like(full), full
    under, _ = shot(key, False, lift, f=f)
    over = full.copy(); over[~hm] = 0
    return under, over
