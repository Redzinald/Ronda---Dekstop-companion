"""Rebuild the bark, the happy pack and the forward jump into the app.

    python ClaudeDrawItems/export_happy.py

Writes each clip's strip to src/App/Assets/Sprites/strips/<clip>.png, puts (or replaces) its entry in
ronda_anim.json and its sound cues in sounds.json's clipEvents (both files keep their formatting and every other
entry), and draws GIF previews into ClaudeDrawItems/previews/. Every clip starts from the idle pose and ends on the
exact idle rest frame (happy_turn on it mirrored: flip his facing when it ends)."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import bark as BK
import happy as HP
import packet as PK
import jump as JP
import anim as A

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
PREVIEWS = os.path.join(HERE, 'previews')

ORDER = ['bark_start', 'bark_loop', 'bark_end', 'happy_turn', 'happy_bark', 'happy_bark_once', 'happy_spin',
         'happy_spin_bark', 'happy_spin_hop', 'happy_bow', 'happy_feet', 'jump_forward']
CUES = {'bark_loop': [{'frame': 0, 'sound': 'bark'}],                    # the double woof: mouth open on frames 1 and 3
        'happy_spin_hop': HP.sound_frames('happy_spin_hop'),
        'happy_bark': PK.SOUNDS['happy_bark'],
        'happy_bark_once': PK.SOUNDS['happy_bark_once'],
        'happy_spin_bark': PK.SOUNDS['happy_spin_bark'],
        'happy_feet': [dict(c, chance=0.6) for c in PK.SOUNDS['happy_feet']],
        'jump_forward': JP.SOUNDS['jump_forward']}


def render(name):
    if name in BK.SEQ:
        return BK.render(name), 8, [0] * len(BK.SEQ[name])
    if name in HP.SEQ:
        return HP.render(name), 16, None
    if name in PK.SEQ:
        return PK.render(name), 16, None
    return JP.render(name), 16, JP.MOVE


def check(name, fr):
    rest = A.idle_frame()
    end = rest[:, ::-1] if name == 'happy_turn' else rest
    if name not in ('bark_start', 'bark_loop'):                 # these two lead into the loop / the next pass
        assert np.array_equal(fr[-1], end), f'{name} does not end on the rest frame'
    for k, f in enumerate(fr):
        ys, xs = np.nonzero(f[..., 3])
        assert ys.max() <= 92, f'{name} frame {k} goes below the floor'
        assert xs.max() <= 93 and xs.min() >= 2, f'{name} frame {k} touches the frame edge'


BG, BEZEL = (162, 204, 130), (44, 51, 61)


def gif(seq, path, width=96, S=3, bezel=None):
    ims = []
    for f, ms, x in seq:
        im = Image.new('RGB', (width * S, 96 * S), BG)
        if bezel is not None:
            im.paste(BEZEL, (bezel * S, 0, (bezel + 4) * S, 96 * S))
        fi = Image.fromarray(f).resize((96 * S, 96 * S), Image.NEAREST)
        im.paste(fi, (x * S, 0), fi)
        ims.append(im.convert('P', palette=Image.ADAPTIVE, colors=255))
    ims[0].save(path, save_all=True, append_images=ims[1:], duration=[ms for _, ms, _ in seq], loop=0, disposal=2)


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    rendered = {}
    for name in ORDER:
        fr, fps, move = render(name)
        check(name, fr)
        rendered[name] = fr
        Image.fromarray(np.concatenate(fr, 1), 'RGBA').save(os.path.join(STRIPS, f'{name}.png'))
        entry = {'file': f'strips/{name}.png', 'frames': len(fr)}
        if fps != 8:
            entry['fps'] = fps
        entry['loop'] = name in BK.LOOPING
        entry['movePxPerFrame'] = move or [0] * len(fr)
        if name == 'happy_turn':
            entry['flipFacingAtEnd'] = True
        anim['clips'][name] = entry
        if name in CUES:
            sounds['clipEvents'][name] = CUES[name]
        print(f'{name}: {len(fr)} frames at {fps} fps, moves {sum(entry["movePxPerFrame"])} px')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')

    idle = A.idle_frame()
    gif([(idle, 125, 0)] * 4 + [(f, 125, 0) for f in rendered['bark_start'] + rendered['bark_loop'] * 3 + rendered['bark_end']]
        + [(idle, 125, 0)] * 4, os.path.join(PREVIEWS, 'bark.gif'))
    for name in ORDER[3:-1]:
        end = idle[:, ::-1] if name == 'happy_turn' else idle
        gif([(idle, 125, 0)] * 6 + [(f, 62, 0) for f in rendered[name]] + [(end, 125, 0)] * 6, os.path.join(PREVIEWS, f'{name}.gif'))
    # the jump, from one screen onto the next (the dark strip is the gap between the monitors)
    d = sum(JP.MOVE); x = d + 10; seq = [(idle, 750, x)]
    for k, f in enumerate(rendered['jump_forward']):
        seq.append((f, 62, x)); x -= JP.MOVE[k]
    seq.append((idle, 1000, x))
    gif(seq, os.path.join(PREVIEWS, 'jump_forward.gif'), width=96 + d + 16, bezel=d + 36)


if __name__ == '__main__':
    main()
