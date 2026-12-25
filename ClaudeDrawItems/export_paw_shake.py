"""Rebuild give paw with your own hand (paw_shake.py) into the app.

    python ClaudeDrawItems/export_paw_shake.py

Writes the paw_ strips to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in ronda_anim.json (the file keeps
its formatting and every other entry) and draws the two hands into Sprites/props/, both shown at 2x:
    hand_open.png   24 x 13: near his paw, the pixel (14, 7) is at the cursor
    hand_hold.png   20 x 14: holding it, the pixel (14, 7) is on the middle of his paw
paw_offer_loop and paw_hold_ clips have pawX / pawY: the middle of his paw in his 96 px frame, on every frame.
Clothes on the clips: clothes/README.md, Rebuilding."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import paw_shake as W

SPRITES = os.path.join(HERE, '..', 'src', 'App', 'Assets', 'Sprites')
ANIM = os.path.join(SPRITES, 'ronda_anim.json')


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    for name, draw in W.CLIPS.items():
        fr = draw()
        for k, f in enumerate(fr):
            ys, xs = np.nonzero(f[..., 3])
            assert ys.max() <= 92 and xs.min() >= 0 and xs.max() <= 95, f'{name} frame {k} leaves the frame'
        Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(SPRITES, 'strips', f'{name}.png'))
        e = {'file': f'strips/{name}.png', 'frames': len(fr), 'fps': W.FPS, 'loop': name in W.HELD_AT, 'movePxPerFrame': [0] * len(fr)}
        if name in W.HELD_AT:
            at = [W.paw_middle(d) for d in W.HELD_AT[name]]
            e['pawX'], e['pawY'] = [round(x) for x, _ in at], [round(y) for _, y in at]
        anim['clips'][name] = e
        print(f'{name}: {len(fr)} frames at {W.FPS} fps')
    assert np.array_equal(fr[-1], A.idle_frame()), 'paw_down does not end on the idle rest frame'
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    for name, rows in (('hand_open', W.OPEN), ('hand_hold', W.HOLD)):
        Image.fromarray(W.picture(rows)).save(os.path.join(SPRITES, 'props', f'{name}.png'))


if __name__ == '__main__':
    main()
