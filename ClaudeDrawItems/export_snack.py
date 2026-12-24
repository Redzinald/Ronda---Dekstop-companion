"""Rebuild the snack (he waits for the biscuit in your hand, takes it, crunches it) and its menu button into the app.

    python ClaudeDrawItems/export_snack.py

Writes the snack_ strips to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in ronda_anim.json and their sound
cues in sounds.json's clipEvents (both files keep their formatting and every other entry), and draws:
    Sprites/props/snack.png     24 x 20, shown at 2x: the biscuit in your hand; the cursor is at its middle, (12, 10)
    Menu/icon_snacks.png        176 x 100, the Snacks button's picture (snack_bone.py)
snack_take_ clips also have takenFrame (the first frame with the biscuit in his mouth) and snackX / snackY (the biscuit's
middle in his 96 px frame, null before it).
Clothes on the clips: clothes/README.md, Rebuilding."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import biscuit as B
import snack as K
import snack_bone

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
LOOKS, TAKES = ([f'snack_{kind}_{i}' for i in range(len(K.ANGLES))] for kind in ('look', 'take'))
ORDER = ['snack_sit', *LOOKS, 'snack_turn', *TAKES, 'snack_crunch', 'snack_crumbs', 'snack_up']
ENDS_ON_IDLE = ('snack_crumbs', 'snack_up')


def entry(name, frames):
    e = {'file': f'strips/{name}.png', 'frames': frames, 'fps': K.FPS[name], 'loop': name in LOOKS, 'movePxPerFrame': [0] * frames}
    if name == 'snack_turn':
        e['flipFacingAtEnd'] = True
    if name in TAKES:
        spec = K.take_spec(K.ANGLES[TAKES.index(name)])
        at = [K.mouth_at(s['a'], reach=s.get('reach', 0), q=K.BISCUIT_IN_HEAD) if i >= K.TAKEN else None for i, s in enumerate(spec)]
        e['takenFrame'] = K.TAKEN
        e['snackX'] = [p and round(p[0], 1) for p in at]
        e['snackY'] = [p and round(p[1], 1) for p in at]
    return e


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    for name in ORDER:
        fr = K.CLIPS[name]()
        for k, f in enumerate(fr):
            ys, xs = np.nonzero(f[..., 3])
            assert ys.max() <= 92 and xs.min() > 0 and xs.max() < 95, f'{name} frame {k} leaves the frame'
        assert name not in ENDS_ON_IDLE or np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'
        Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(ASSETS, 'Sprites', 'strips', f'{name}.png'))
        anim['clips'][name] = entry(name, len(fr))
        if name in K.SOUNDS:
            sounds['clipEvents'][name] = K.SOUNDS[name]
        print(f'{name}: {len(fr)} frames at {K.FPS[name]} fps')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')
    Image.fromarray(B.cursor_img()).save(os.path.join(ASSETS, 'Sprites', 'props', 'snack.png'))
    icon = Image.fromarray(snack_bone.draw())
    icon.resize((icon.width * 2, icon.height * 2), 0).save(os.path.join(ASSETS, 'Menu', 'icon_snacks.png'))


if __name__ == '__main__':
    main()
