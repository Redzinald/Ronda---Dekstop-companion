"""Rebuild the window clips (grabbing an app's window and walking around with it) into the app.

    python ClaudeDrawItems/export_window_grab.py

Writes the window_ clips to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in ronda_anim.json and their
sound cues in sounds.json's clipEvents (every other entry stays). teethX/teethY: where his teeth are in his frame, on the
frames where his jaws are on the window. After it: the clothes (clothes/README.md) and silver/export.py."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import window_grab as G

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')


def main():
    anim, sounds = (json.load(open(p, encoding='utf-8')) for p in (ANIM, SOUNDS))
    hold = G.hold(); _, jump_moves, up = G.jump(); up = up + [0]
    for name, draw in G.CLIPS.items():
        fr, teeth = draw(), G.teeth(name); n = len(fr)
        for k, f in enumerate(fr):
            ys, xs = np.nonzero(f[..., 3])
            assert ys.max() <= 93 and xs.min() >= 1 and xs.max() <= 94, f'{name} frame {k} leaves the frame'
        if name in ('window_bite', 'window_rear_low', 'window_rear', 'window_jump', 'window_shake', 'window_walk_stop', 'window_back_stop'):
            assert np.array_equal(fr[-1], hold), f'{name} does not end on the hold pose'
        if name == 'window_let_go': assert np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'
        moves = jump_moves if name == 'window_jump' else G.MOVES.get(name, [0] * n); assert len(moves) == n, name
        Image.fromarray(np.concatenate(fr, 1), 'RGBA').save(os.path.join(ASSETS, 'Sprites', 'strips', f'{name}.png'))
        entry = {'file': f'strips/{name}.png', 'frames': n}
        if name != 'window_hold_loop': entry['fps'] = 16
        entry['loop'] = name in G.LOOPS; entry['movePxPerFrame'] = list(moves)
        if name == 'window_jump': entry['moveUpPxPerFrame'] = [up[i + 1] - up[i] for i in range(n)]
        if any(teeth): entry['teethX'], entry['teethY'] = ([None if p is None else round(float(p[i]), 1) for p in teeth] for i in (0, 1))
        if name in G.CATCH: entry['catchFrame'] = G.CATCH[name]; assert teeth[G.CATCH[name]] and not teeth[G.CATCH[name] - 1], name
        anim['clips'][name] = entry
        cues = [dict(frame=c[0], sound=c[1], **({'chance': c[2]} if len(c) > 2 else {})) for c in G.SOUNDS.get(name, [])]
        assert all(c['frame'] < n and c['sound'] in sounds['files'] for c in cues), name
        if cues: sounds['clipEvents'][name] = cues
        else: sounds['clipEvents'].pop(name, None)
        print(f'{name}: {n} frames, moves {sum(moves)} px')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')


if __name__ == '__main__':
    main()
