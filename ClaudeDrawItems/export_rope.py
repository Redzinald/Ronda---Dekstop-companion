"""Rebuild the tug rope's clips (carrying it, offering it, tug of war) into the app.

    python ClaudeDrawItems/export_rope.py

Writes the rope_ and tug_ clips to src/App/Assets/Sprites/strips/ and puts (or replaces) their entries in ronda_anim.json and
their sound cues in sounds.json's clipEvents (both files keep their formatting and every other entry)."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import rope, anim as A

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')


def main():
    anim, sounds = (json.load(open(p, encoding='utf-8')) for p in (ANIM, SOUNDS))
    drawn = {n: c['draw']() for n, c in rope.C.items()}
    hold = drawn['rope_hold_loop'][0][0]
    for n in ('rope_trot_stop', 'rope_offer_end', 'rope_offer_up_end', 'rope_pick', 'tug_win'):
        assert np.array_equal(drawn[n][0][-1][..., 3].any(1), hold[..., 3].any(1)), f'{n} does not end on the hold pose'
    assert np.array_equal(drawn['tug_slip'][0][-1], A.idle_frame()), 'tug_slip does not end on the idle rest frame'
    for n, c in rope.C.items():
        fr, pts = drawn[n]; move = list(c['move'] or [0] * len(fr)); assert len(move) == len(fr), n
        Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(ASSETS, 'Sprites', 'strips', f'{n}.png'))
        e = dict(file=f'strips/{n}.png', frames=len(fr))
        if c['fps'] != 8: e['fps'] = c['fps']
        e.update(loop=c['loop'], movePxPerFrame=move, ropeX=[None if p is None else round(float(p[0]), 1) for p in pts],
                 ropeY=[None if p is None else round(float(p[1]), 1) for p in pts])
        if 'pull' in c: e['pull'] = c['pull']
        anim['clips'][n] = e
        if c['cues']: sounds['clipEvents'][n] = [dict(frame=q[0], sound=q[1], **({'chance': q[2]} if len(q) > 2 else {})) for q in c['cues']]
        print(f"{n}: {len(fr)} frames, {c['fps']} fps, moves {sum(move)}")
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')


if __name__ == '__main__':
    main()
