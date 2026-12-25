"""Rebuild the wall backflip into the app.

    python ClaudeDrawItems/export_flip.py

Writes trick_flip (flip.py) to src/App/Assets/Sprites/strips/ and puts (or replaces) its entry in ronda_anim.json and its
sound cues in sounds.json's clipEvents; both files keep their formatting and every other entry.
Clothes on the clip: clothes/README.md, Rebuilding."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import flip as T

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    drawn = T.frames()
    fr = [f[0] for f in drawn]
    right, up = T.moves(drawn)
    for k, (f, _, top) in enumerate(drawn):
        ys, xs = np.nonzero(f[..., 3])
        assert ys.max() <= top - 1 and ys.max() < 95 and xs.min() > 0 and xs.max() < 95 or k < 5, f'frame {k} leaves the frame'
    assert np.array_equal(fr[-1], A.idle_frame()), 'it does not end on the idle rest frame'
    assert sum(up) == 0, 'it does not end on the floor'
    Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(ASSETS, 'Sprites', 'strips', 'trick_flip.png'))
    anim['clips']['trick_flip'] = {'file': 'strips/trick_flip.png', 'frames': len(fr), 'fps': T.FPS, 'loop': False,
                                   'movePxPerFrame': right, 'moveUpPxPerFrame': up}
    sounds['clipEvents']['trick_flip'] = T.SOUNDS['trick_flip']
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')
    print(f'trick_flip: {len(fr)} frames at {T.FPS} fps, starts {drawn[0][1]} px from the edge, ends {drawn[-1][1]} px from it')


if __name__ == '__main__':
    main()
