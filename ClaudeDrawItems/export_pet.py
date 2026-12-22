"""Rebuild the petting clips into the app: the stroke (pet.py), head pats and the belly rub (pet2.py).

    python ClaudeDrawItems/export_pet.py

Writes pet_*, pet_cursor_*, pat_* and belly_* (start, loop, end) to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in
ronda_anim.json and their sound cues in sounds.json's clipEvents (both files keep their formatting and every other
entry), and draws GIF previews into ClaudeDrawItems/previews/. The mini hand and the hearts are drawn into the
strips, so the app plays them like any other clip."""
import os, sys, json, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import pet as P
import pet2 as Q

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
PREVIEWS = os.path.join(HERE, 'previews')
BG = (162, 204, 130, 255)


def check(name, fr):
    for k, f in enumerate(fr):
        ys, xs = np.nonzero(f[..., 3])
        assert ys.max() <= 92 and xs.min() >= 0 and xs.max() <= 95, f'{name} frame {k} leaves the frame'
    if name.endswith('_end'):
        assert np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'
    if name == 'pet_start':
        dog_only = P.dog()
        assert np.array_equal(dog_only, A.idle_frame())


def gif(frames, path, S=3, box=(0, 0, 96, 96)):
    x0, y0, x1, y1 = box
    ims = []
    for im in frames:
        cv = Image.new('RGBA', (x1 - x0, y1 - y0), BG)
        cv.alpha_composite(Image.fromarray(np.ascontiguousarray(im[y0:y1, x0:x1])))
        ims.append(cv.convert('RGB').resize(((x1 - x0) * S, (y1 - y0) * S), Image.NEAREST).convert('P', palette=Image.ADAPTIVE, colors=255))
    ims[0].save(path, save_all=True, append_images=ims[1:], duration=62, loop=0, disposal=2)


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    clips = dict(P.clips())
    clips.update(Q.clips())
    cues = {**P.SOUNDS, **Q.SOUNDS}
    for name, fr in clips.items():
        check(name, fr)
        Image.fromarray(np.concatenate(fr, 1), 'RGBA').save(os.path.join(STRIPS, f'{name}.png'))
        anim['clips'][name] = {'file': f'strips/{name}.png', 'frames': len(fr), 'fps': 16, 'loop': name == 'pet_loop',
                               'movePxPerFrame': [0] * len(fr)}
        if name in cues:
            sounds['clipEvents'][name] = cues[name]
        print(f'{name}: {len(fr)} frames at 16 fps')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')
    os.makedirs(PREVIEWS, exist_ok=True)
    idle = A.idle_frame()
    whole = [idle] * 8 + clips['pet_start'] + clips['pet_loop'] * 3 + clips['pet_end'] + [idle] * 10
    gif(whole, os.path.join(PREVIEWS, 'petting.gif'), S=3, box=(0, 0, 96, 96))
    gif(clips['pet_loop'], os.path.join(PREVIEWS, 'pet_loop_head.gif'), S=5, box=(0, 0, 72, 56))
    gif([idle] * 8 + clips['pat_start'] + clips['pat_loop'] * 3 + clips['pat_end'] + [idle] * 10,
        os.path.join(PREVIEWS, 'head_pats.gif'), S=3, box=(0, 0, 96, 96))
    gif([idle] * 8 + clips['belly_start'] + clips['belly_loop'] * 3 + clips['belly_end'] + [idle] * 10,
        os.path.join(PREVIEWS, 'belly_rub.gif'), S=3, box=(0, 0, 96, 96))
    gif(clips['belly_loop'], os.path.join(PREVIEWS, 'belly_loop_close.gif'), S=5, box=(0, 36, 96, 94))
    # petting with the cursor: the strips have no hand; the preview draws a small hand where your cursor rubs
    seq = [idle] * 8 + clips['pet_cursor_start'] + clips['pet_cursor_loop'] * 3 + clips['pet_cursor_end'] + [idle] * 10
    rub_from, rub_to = 8, 8 + len(clips['pet_cursor_start']) + 3 * 24
    shown = []
    for k, im in enumerate(seq):
        im = im.copy()
        if 5 <= k < rub_to + 2:
            t = k - rub_from
            cx = 24 + 7 * math.sin(t * 2 * math.pi / 12) if t >= 0 else 24 + (rub_from - k) * 4
            cy = 28 - (3 if k >= rub_to else 0) - (rub_from - k) * 3 * (k < rub_from)
            im = P.hand_free(im, cx, cy, 0)
        shown.append(im)
    gif(shown, os.path.join(PREVIEWS, 'cursor_petting.gif'), S=3, box=(0, 0, 96, 96))


if __name__ == '__main__':
    main()
