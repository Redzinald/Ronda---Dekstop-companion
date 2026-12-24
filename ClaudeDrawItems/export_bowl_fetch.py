"""Rebuild the empty bowl clips (he fetches it, carries it, waits at it, it's filled) into the app.

    python ClaudeDrawItems/export_bowl_fetch.py

Writes the bowl_ clips of bowl_fetch.py to src/App/Assets/Sprites/strips/, the empty bowl's pictures to
props/empty_bowl_back.png and empty_bowl_front.png, puts (or replaces) the clips and "emptyBowl" in ronda_anim.json and the
sound cues in sounds.json's clipEvents (both files keep their formatting and every other entry). bowl_lands, eat_start,
lick_bowl and the rest of the meal are feed.py's.
Clothes on the clips: clothes/README.md, Rebuilding."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import bowl as B
import bowl_fetch as K

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
PROPS = os.path.join(ASSETS, 'Sprites', 'props')
TOP = K.FLOOR - (B.H - 1)                                        # bowlY counts from here, as in the meal ("bowl".top)


def cut(layers, x, y):
    """the two layers without empty rows and columns and without what's under the floor -> (back, front), x, y"""
    back, front = (p.copy() for p in layers)
    rows = np.arange(len(back)) + y
    for p in (back, front):
        p[rows > K.FLOOR] = 0
        p[p[..., 3] == 0] = 0
    ys, xs = np.nonzero((back[..., 3] > 0) | (front[..., 3] > 0))
    box = slice(ys.min(), ys.max() + 1), slice(xs.min(), xs.max() + 1)
    return (back[box], front[box]), x + int(xs.min()), y + int(ys.min())


def check(clips):
    rest = A.idle_frame()
    same = lambda a, b: np.array_equal(a[0], b[0]) and (a[1] is None) == (b[1] is None) and (
        a[1] is None or (a[1][1:] == b[1][1:] and all(np.array_equal(p, q) for p, q in zip(a[1][0], b[1][0]))))
    for name, fr in clips.items():
        for k, (img, bowl, _) in enumerate(fr):
            ys, xs = np.nonzero(img[..., 3])
            assert ys.max() <= 92 and ys.min() >= 0 and xs.min() >= 1 and xs.max() <= 94, f'{name} frame {k} leaves the frame'
    for name in ('bowl_hungry', 'bowl_ask_look', 'bowl_ask_paw', 'bowl_pick_up', 'bowl_fill'):
        assert np.array_equal(clips[name][0][0], rest), f'{name} does not start on the idle rest frame'
    for name in ('bowl_hungry', 'bowl_put_down', 'bowl_ask_look', 'bowl_ask_paw', 'bowl_fill'):
        assert np.array_equal(clips[name][-1][0], rest), f'{name} does not end on the idle rest frame'
    standing = clips['bowl_put_down'][-1]
    for f in (clips['bowl_ask_look'][0], clips['bowl_ask_look'][-1], clips['bowl_ask_paw'][0], clips['bowl_ask_paw'][-1], clips['bowl_pick_up'][0]):
        assert same(f, standing), 'the standing bowl is not in the same place'
    (back, front), x, y = cut(*clips['bowl_fill'][-1][1])
    full, fx, fy = cut((B.back_img(B.FOOD), B.front_img()), K.BOWL_X, TOP)
    assert (x, y) == (fx, fy) and np.array_equal(back, full[0]) and np.array_equal(front, full[1]), 'bowl_fill does not end on the full bowl'


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    clips = K.clips()
    check(clips)
    pictures, index, spots = [], {}, {}
    for name, fr in clips.items():
        spots[name] = []
        for _, bowl, _ in fr:
            if bowl is None:
                spots[name].append((None, 0, None))
                continue
            pair, x, y = cut(*bowl)
            key = (pair[0].shape, pair[0].tobytes(), pair[1].tobytes())
            if key not in index:
                index[key] = len(pictures)
                pictures.append(pair)
            spots[name].append((x, y - TOP, index[key]))
    w, h = max(p[0].shape[1] for p in pictures), max(p[0].shape[0] for p in pictures)
    for side, file in enumerate(('empty_bowl_back.png', 'empty_bowl_front.png')):
        sheet = np.zeros((h, w * len(pictures), 4), np.uint8)
        for i, p in enumerate(pictures):
            ph, pw = p[side].shape[:2]
            sheet[:ph, i * w:i * w + pw] = p[side]
        Image.fromarray(sheet).save(os.path.join(PROPS, file))
    anim['emptyBowl'] = {
        'back': 'props/empty_bowl_back.png', 'front': 'props/empty_bowl_front.png', 'width': w, 'height': h, 'pictures': len(pictures), 'top': TOP,
        'draw': 'the bowl of the bowl_ clips, at 2x: back, then Ronda and his clothes, then front, both with picture bowlPicture (side by side, '
                'width px each). Its left edge = bowlX in his 96 px frame, its top edge = top + bowlY. Facing right: mirror it too, '
                'x = 96 - bowlX - width. bowlPicture null: no bowl. bowl_fill ends on the same picture as food state 0 of "bowl".'}
    for name, fr in clips.items():
        Image.fromarray(np.concatenate([f[0] for f in fr], 1)).save(os.path.join(STRIPS, f'{name}.png'))
        entry = {'file': f'strips/{name}.png', 'frames': len(fr), 'fps': K.FPS, 'loop': name in K.LOOPING, 'movePxPerFrame': [f[2] for f in fr]}
        if any(s[2] is not None for s in spots[name]):
            entry['bowlX'], entry['bowlY'], entry['bowlPicture'] = ([s[i] for s in spots[name]] for i in range(3))
        anim['clips'][name] = entry
        if name in K.SOUNDS:
            assert max(c['frame'] for c in K.SOUNDS[name]) < len(fr), name
            sounds['clipEvents'][name] = K.SOUNDS[name]
        print(f'{name}: {len(fr)} frames, moves {sum(entry["movePxPerFrame"])} px')
    print(len(pictures), 'bowl pictures of', w, 'x', h)
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')


if __name__ == '__main__':
    main()
