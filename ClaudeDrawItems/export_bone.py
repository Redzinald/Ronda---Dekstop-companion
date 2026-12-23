"""Rebuild the bone clips (going off the screen for it, coming back with it, playing with it) into the app.

    python ClaudeDrawItems/export_bone.py

Writes the bone_ clips to src/App/Assets/Sprites/strips/, puts (or replaces) their entries in ronda_anim.json and their
sound cues in sounds.json's clipEvents (both files keep their formatting and every other entry), and draws GIF previews
into ClaudeDrawItems/previews/. The bone is drawn into the strips."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import anim as A
import bone as B

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
PREVIEWS = os.path.join(HERE, 'previews')
BG = (162, 204, 130, 255)


def check(name, fr, clips):
    hold, chew = clips['bone_hold_loop'][0][0], clips['bone_chew_loop'][0][0]
    for k, f in enumerate(fr):
        ys, xs = np.nonzero(f[..., 3])
        assert ys.max() <= 92 and ys.min() >= 0 and xs.min() >= 1 and xs.max() <= 94, \
            f'{name} frame {k} leaves the frame: x {xs.min()}-{xs.max()}, y {ys.min()}-{ys.max()}'
    if name in ('bone_trot_stop', 'bone_toss', 'bone_get_up'):
        assert np.array_equal(fr[-1], hold), f'{name} does not end on the hold pose'
    if name == 'bone_play_loop':
        assert np.array_equal(fr[0], chew), 'bone_play_loop does not start like bone_chew_loop'
    if name in ('bone_taken', 'bone_taken_lying'):
        assert np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'
    where = [B.bone_at(f) for f in fr]
    without = name in ('bone_idea', 'bone_taken', 'bone_taken_lying')
    assert all((w is None) == without for w in where), f'{name}: the bone should {"not " if without else ""}be there'
    if name in ('bone_toss', 'bone_lie_down'):
        assert np.array_equal(fr[0], hold), f'{name} does not start on the hold pose'


def play(order, clips, x, right=False):
    """[(clip, times)] -> [(picture, his frame's left x, ms)], moving him as the app does"""
    out = []
    for name, times in order:
        fr, fps, _, mv = clips[name]
        for _ in range(times):
            for f, m in zip(fr, mv):
                out.append((f[:, ::-1] if right else f, x, 125 if fps == 8 else 60))
                x += m if right else -m
    return out


def gif(frames, path, width, S=3, top=2, bottom=95):
    """the left edge of the picture is the edge of the screen"""
    ims, ms = [], []
    for img, x, t in frames:
        cv = Image.new('RGBA', (width, bottom - top), BG)
        if img is not None:
            big = Image.new('RGBA', (width + 400, bottom - top), (0, 0, 0, 0))
            big.paste(Image.fromarray(np.ascontiguousarray(img[top:bottom])), (int(round(x)) + 200, 0))
            cv.alpha_composite(big.crop((200, 0, 200 + width, bottom - top)))
        ims.append(cv.convert('RGB').resize((width * S, (bottom - top) * S), Image.NEAREST).convert('P', palette=Image.ADAPTIVE, colors=128))
        ms.append(t)
    ims[0].save(path, save_all=True, append_images=ims[1:], duration=ms, loop=0, disposal=1)


def previews(clips):
    strips = dict(clips)
    anim = json.load(open(ANIM, encoding='utf-8'))
    for n in ('idle_loop', 'start_run', 'run_loop'):                 # the clips he already has
        c = anim['clips'][n]
        im = np.asarray(Image.open(os.path.join(ASSETS, 'Sprites', c['file'])).convert('RGBA'))
        strips[n] = ([im[:, i * 96:i * 96 + 96] for i in range(c['frames'])], c.get('fps', 8), c['loop'], c.get('movePxPerFrame') or [0] * c['frames'])
    W, X = 176, 74
    gone = [(None, 0, 700)]
    leave = play([('idle_loop', 1), ('bone_idea', 1), ('start_run', 1), ('run_loop', 2)], strips, X)
    leave = [f for f in leave if f[1] > -96]                         # until he's off the screen
    loops = 4
    travel = 6 * 6 * loops + sum(strips['bone_trot_stop'][3])
    back = play([('bone_trot_loop', loops), ('bone_trot_stop', 1), ('bone_hold_loop', 2)], strips, X - 5 - travel, right=True)
    fun = [('bone_hold_loop', 1), ('bone_toss', 1), ('bone_hold_loop', 1), ('bone_lie_down', 1), ('bone_play_loop', 1), ('bone_chew_loop', 1), ('bone_get_up', 1)]
    playing = play(fun, strips, 8)
    away = [f for f in play([('bone_hold_loop', 1), ('bone_trot_start', 1), ('bone_trot_loop', 5)], strips, X) if f[1] > -96]
    gif(leave + gone, os.path.join(PREVIEWS, 'bone_1_leaves.gif'), W)
    gif(back, os.path.join(PREVIEWS, 'bone_2_comes_back.gif'), W)
    gif(playing, os.path.join(PREVIEWS, 'bone_3_plays.gif'), 112, S=5)
    gif(play([('bone_play_loop', 1)], strips, 6), os.path.join(PREVIEWS, 'bone_4_lying_play_loop.gif'), 108, S=6, top=8)
    hold1 = ('bone_hold_loop', 1)
    gif(play([hold1, ('bone_taken', 1), ('idle_loop', 1)], strips, 6), os.path.join(PREVIEWS, 'bone_5_taken.gif'), 108, S=5)
    gif(play([('bone_chew_loop', 1), ('bone_taken_lying', 1), ('idle_loop', 1)], strips, 6), os.path.join(PREVIEWS, 'bone_6_taken_lying.gif'), 108, S=5)
    whole = play(fun, strips, X - 5, right=True)
    gif(leave + gone + back + whole + away + gone, os.path.join(PREVIEWS, 'bone_whole.gif'), W)
    return {'leaves': len(leave), 'comes back': len(back), 'plays': len(playing)}


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    clips = B.clips()
    for name, (fr, fps, loop, move) in clips.items():
        check(name, fr, clips)
        assert len(move) == len(fr), name
        Image.fromarray(np.concatenate(fr, 1), 'RGBA').save(os.path.join(STRIPS, f'{name}.png'))
        entry = {'file': f'strips/{name}.png', 'frames': len(fr)}
        if fps != 8:
            entry['fps'] = fps
        entry['loop'] = loop
        entry['movePxPerFrame'] = move
        where = [B.bone_at(f) for f in fr]
        if where[0]:                                                 # the bone's centre in his frame, to click it
            entry['boneX'], entry['boneY'] = [w[0] for w in where], [w[1] for w in where]
        anim['clips'][name] = entry
        if name in B.SOUNDS:
            assert max(c['frame'] for c in B.SOUNDS[name]) < len(fr), name
            sounds['clipEvents'][name] = B.SOUNDS[name]
        else:
            sounds['clipEvents'].pop(name, None)
        print(f'{name}: {len(fr)} frames at {fps} fps, moves {sum(move)} px')
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')
    os.makedirs(PREVIEWS, exist_ok=True)
    print(previews(clips))


if __name__ == '__main__':
    main()
