"""Rebuild the resting and sleeping clips into the app.

    python ClaudeDrawItems/export_sleep.py

Writes lie_down, rest_loop, doze_off, sleep_loop, sleep_dream (and the _zzz versions of those two, with Z's
floating up), wake_up and get_up to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in ronda_anim.json and their sound cues in
sounds.json's clipEvents (both files keep their formatting and every other entry), and draws GIF previews into
ClaudeDrawItems/previews/."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import sleep as S

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
PREVIEWS = os.path.join(HERE, 'previews')
BG = (162, 204, 130, 255)


def check(name, fr, clips):
    for k, f in enumerate(fr):
        ys, xs = np.nonzero(f[..., 3])
        assert ys.max() <= 92 and xs.min() >= 0 and xs.max() <= 95, f'{name} frame {k} leaves the frame'
    if name in ('wake_up', 'get_up'):
        assert np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'
    if name in ('lie_down',):
        assert np.array_equal(fr[-1], clips['rest_loop'][0][0]), 'lie_down does not end on rest_loop frame 0'
    if name in ('doze_off', 'sleep_dream', 'sleep_dream_zzz'):
        assert np.array_equal(fr[-1], clips['sleep_loop'][0][0]), f'{name} does not end on sleep_loop frame 0'
    if name.endswith('_zzz'):
        assert np.array_equal(fr[0], clips[name[:-4]][0][0]), f'{name} does not start like {name[:-4]}'


def gif(frames, path, S_=3, box=(0, 0, 96, 96)):
    x0, y0, x1, y1 = box
    ims = []
    for im, ms in frames:
        cv = Image.new('RGBA', (x1 - x0, y1 - y0), BG)
        cv.alpha_composite(Image.fromarray(np.ascontiguousarray(im[y0:y1, x0:x1])))
        ims.append(cv.convert('RGB').resize(((x1 - x0) * S_, (y1 - y0) * S_), Image.NEAREST).convert('P', palette=Image.ADAPTIVE, colors=255))
    ims[0].save(path, save_all=True, append_images=ims[1:], duration=[m for _, m in frames], loop=0, disposal=2)


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    clips = S.clips()
    for name, (fr, fps, loop) in clips.items():
        check(name, fr, clips)
        Image.fromarray(np.concatenate(fr, 1), 'RGBA').save(os.path.join(STRIPS, f'{name}.png'))
        entry = {'file': f'strips/{name}.png', 'frames': len(fr)}
        if fps != 8:
            entry['fps'] = fps
        entry['loop'] = loop
        entry['movePxPerFrame'] = [0] * len(fr)
        anim['clips'][name] = entry
        if name in S.SOUNDS:
            sounds['clipEvents'][name] = S.SOUNDS[name]
        else:
            sounds['clipEvents'].pop(name, None)            # a clip that lost its cues loses its entry
        print(f'{name}: {len(fr)} frames at {fps} fps')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')
    os.makedirs(PREVIEWS, exist_ok=True)
    ms = lambda n: 1000 // clips[n][1] - (2 if clips[n][1] == 16 else 0)
    seq = lambda n: [(f, ms(n)) for f in clips[n][0]]
    idle = A.idle_frame()
    gif([(idle, 125)] * 6 + seq('lie_down') + seq('rest_loop') + seq('get_up') + [(idle, 125)] * 6,
        os.path.join(PREVIEWS, 'bedtime.gif'), S_=3, box=(0, 16, 96, 94))
    for z in ('_zzz', ''):
        nap = (seq('rest_loop') + seq('doze_off') + seq('sleep_loop' + z) * 2 + seq('sleep_dream' + z) +
               seq('sleep_loop' + z) + seq('wake_up') + [(idle, 125)] * 8)
        gif(nap, os.path.join(PREVIEWS, f'sleep{z}.gif'), S_=3, box=(0, 16, 96, 94))
    gif(seq('sleep_loop_zzz') + seq('sleep_dream_zzz') + seq('sleep_loop_zzz'), os.path.join(PREVIEWS, 'sleep_close.gif'),
        S_=5, box=(4, 30, 86, 94))


if __name__ == '__main__':
    main()
