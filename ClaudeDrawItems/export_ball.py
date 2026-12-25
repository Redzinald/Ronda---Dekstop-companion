"""Rebuild the run, the ball-chase clips, the bring-it-back / offer clips and the waiting-for-the-throw clips
(ballwait.py) into the app.

    python ClaudeDrawItems/export_ball.py

Writes each clip's strip to src/App/Assets/Sprites/strips/<clip>.png, puts (or
replaces) each clip's entry in ronda_anim.json (with `ballX`/`ballY` per frame and `catchFrame` for the ball clips)
and its sound cues in sounds.json's clipEvents (both files keep their formatting and every other entry), and draws
GIF previews into ClaudeDrawItems/previews/. The strips are the dog only: the app draws the ball. The ball entry
points at props/ball_tennis.png, the 9x9 ball BallWindow throws (8 roll pictures, drawn by menu_toys.py); ballX/ballY are its centre in his 96 px frame."""
import os, sys, json, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import ballchase as B
import offer as O
import ballwait as W
import anim as A

ASSETS = os.path.join(HERE, '..', 'src', 'App', 'Assets')
ANIM = os.path.join(ASSETS, 'Sprites', 'ronda_anim.json')
SOUNDS = os.path.join(ASSETS, 'Sounds', 'sounds.json')
STRIPS = os.path.join(ASSETS, 'Sprites', 'strips')
PROPS = os.path.join(ASSETS, 'Sprites', 'props')
PREVIEWS = os.path.join(HERE, 'previews')
RUN_CUES = {'start_run': [{'frame': 1, 'sound': 'step'}],
            'run_loop': [{'frame': f, 'sound': 'step'} for f in (1, 2, 5, 6)],
            'stop_run': [{'frame': 1, 'sound': 'step'}, {'frame': 2, 'sound': 'step'}]}
G, FLOOR, BOUNCE, VX = 5.4, 88.5, 0.72, 3.0
CATCH_VY = {'catch_high': 0.8, 'catch_mid': 4.0, 'catch_low': -6.0}


def check(name, fr, c):
    for k, f in enumerate(fr):
        ys, xs = np.nonzero(f[..., 3])
        assert ys.max() <= 92 and ys.min() >= 1 and xs.min() >= 2 and xs.max() <= 93, f'{name} frame {k} leaves the frame'
    if name in ('stop_run', 'ball_drop', 'ball_give', 'ball_give_up', 'wait_feet_end', 'wait_bow_end'):
        assert np.array_equal(fr[-1], A.idle_frame()), f'{name} does not end on the idle rest frame'


def gif(frames, path, S=2):
    """frames: (dog img, dog frame left x, ball centre or None, ms) in world px"""
    xs = [x for _, x, _, _ in frames] + [b[0] for _, _, b, _ in frames if b]
    ys = [b[1] for _, _, b, _ in frames if b]
    lo, hi = int(min(xs)) - 8, int(max(xs)) + 96 + 8
    top = min(0, int(min(ys or [0])) - 8)
    ball = Image.fromarray(B.BALL)
    ims = []
    for img, x, b, ms in frames:
        c = Image.new('RGBA', (hi - lo, 96 - top), (162, 204, 130, 255))
        c.alpha_composite(Image.fromarray(img), (int(round(x - lo)), -top))
        if b:
            c.alpha_composite(ball, (int(round(b[0] - lo - 4.5)), int(round(b[1] - top - 4.5))))
        ims.append(c.convert('RGB').resize((c.width * S, c.height * S), Image.NEAREST).convert('P', palette=Image.ADAPTIVE, colors=255))
    ims[0].save(path, save_all=True, append_images=ims[1:], duration=[f[3] for f in frames], loop=0, disposal=2)


def chase_preview(name, strips, clips):
    """a ball bounces in, he runs (start_run, one stride), catches it, holds it, drops it"""
    order = [('start_run', 1), ('run_loop', 1), (name, 1), ('ball_hold_loop', 2), ('ball_drop', 1)]
    idle = A.idle_frame()
    seq = [(idle, None, 0, 125)] * 4
    for clip, reps in order:
        for _ in range(reps):
            ms = 1000 // clips[clip]['fps'] - (2 if clips[clip]['fps'] == 16 else 0)
            seq += [(strips[clip][f], clip, f, ms) for f in range(len(strips[clip]))]
    seq += [(idle, None, 0, 125)] * 6
    X, xs = 0.0, []
    for img, clip, f, ms in seq:
        xs.append(X)
        X -= clips[clip]['move'][f] if clip else 0
    cf = clips[name]['catch']
    k_catch = next(i for i, s in enumerate(seq) if s[1] == name and s[2] == cf)
    k_start = next(i for i, s in enumerate(seq) if s[1] == 'start_run')
    x, y = xs[k_catch] + clips[name]['ball'][cf][0], clips[name]['ball'][cf][1]
    vy, path = CATCH_VY[name], [(x, y)]
    for _ in range(k_catch - k_start):                          # the ball's flight, worked backwards from the catch
        x -= VX
        yp, vp = y - vy, vy - G
        if yp > FLOOR:
            yp, vp = FLOOR - (yp - FLOOR), -vp / BOUNCE
        y, vy = yp, vp
        path.append((x, y))
    path.reverse()
    frames, last = [], path[0]
    for i, (img, clip, f, ms) in enumerate(seq):
        b = clips[clip]['ball'][f] if clip and clips[clip]['ball'] else None
        if b is not None:
            b = (xs[i] + b[0], b[1])
        elif i < k_catch:
            b = path[max(0, i - k_start)]
        else:
            b = last
        frames.append((img, xs[i], b, ms)); last = b
    gif(frames, os.path.join(PREVIEWS, f'chase_{name[6:]}.gif'))


def offer_preview(path, up, strips, clips):
    """he trots the ball over, offers it (paws up and down), you take it: the ball goes with your cursor, up and away"""
    s = '_up' if up else ''
    order = [('carry_start', 1), ('carry_loop', 2), ('carry_stop', 1), (f'offer{s}_start', 1), (f'offer{s}_loop', 3), (f'ball_give{s}', 1)]
    idle = A.idle_frame()
    hold = strips['carry_start'][0]
    seq = [(hold, 'carry_start', 0, 125)] * 3
    for clip, reps in order:
        for _ in range(reps):
            seq += [(strips[clip][f], clip, f, 1000 // clips[clip]['fps'] - 2) for f in range(len(strips[clip]))]
    seq += [(idle, None, 0, 125)] * 6
    X, frames, last, away = 0.0, [], None, 0
    for img, clip, f, ms in seq:
        b = clips[clip]['ball'][f] if clip and clips[clip]['ball'] else None
        if b is not None:
            b = (X + b[0], b[1]); last = b
        elif last is not None:                                  # taken: it moves off with the cursor
            away += 1
            b = (last[0] - 3 * away, last[1] - (4 if up else 2) * away)
        frames.append((img, X, b, ms))
        X -= clips[clip]['move'][f] if clip else 0
    gif(frames, path)


def main():
    anim = json.load(open(ANIM, encoding='utf-8'))
    sounds = json.load(open(SOUNDS, encoding='utf-8'))
    clips = dict(B.clips())
    clips.update(O.clips())
    waits = {n: dict(c, move=[0] * len(c['seq']), ball=None) for n, c in W.clips().items()}
    clips.update(waits)
    render = {n: (O if n in O.clips() else B).render_one for n in clips}
    render.update({n: (lambda k, f, with_ball=False: W.render_one(k, f)) for n in waits})
    strips = {}
    for name, c in clips.items():
        fr = [render[name](k, f, with_ball=False) for k, f in c['seq']]
        check(name, fr, c)
        strips[name] = fr
        Image.fromarray(np.concatenate(fr, 1), 'RGBA').save(os.path.join(STRIPS, f'{name}.png'))
        entry = {'file': f'strips/{name}.png', 'frames': len(fr)}
        if c['fps'] != 8:
            entry['fps'] = c['fps']
        entry['loop'] = c['loop']
        entry['movePxPerFrame'] = c['move']
        if c['ball'] is not None:
            entry['ballX'] = [None if b is None else round(b[0], 1) for b in c['ball']]
            entry['ballY'] = [None if b is None else round(b[1], 1) for b in c['ball']]
        if 'catch' in c:
            entry['catchFrame'] = c['catch']
        anim['clips'][name] = entry
        cues = RUN_CUES.get(name) or B.SOUNDS.get(name) or O.SOUNDS.get(name) or W.SOUNDS.get(name)
        if cues:
            sounds['clipEvents'][name] = cues
        print(f'{name}: {len(fr)} frames at {c["fps"]} fps, moves {sum(c["move"])} px' + (f', catch on frame {c["catch"]}' if 'catch' in c else ''))
    assert Image.open(os.path.join(PROPS, 'ball_tennis.png')).size == (B.BALL.shape[1] * 8, B.BALL.shape[0]), 'ballX/ballY assume a 9x9 ball'
    anim.setdefault('ball', {'file': 'props/ball_tennis.png', 'frames': 8, 'size': [9, 9], 'restY': 88.5})
    open(ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(anim, indent=2))
    open(SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(sounds, indent=2) + '\n')
    # previews: the run on its own, and each catch with a ball bouncing in
    idle = A.idle_frame()
    seq, X = [(idle, 0.0, None, 125)] * 4, 0.0
    for clip, reps in (('start_run', 1), ('run_loop', 2), ('stop_run', 1)):
        for _ in range(reps):
            for f, img in enumerate(strips[clip]):
                seq.append((img, X, None, 60)); X -= clips[clip]['move'][f]
    seq += [(idle, X, None, 125)] * 6
    gif(seq, os.path.join(PREVIEWS, 'run.gif'))
    for name in ('catch_high', 'catch_mid', 'catch_low'):
        chase_preview(name, strips, clips)
    offer_preview(os.path.join(PREVIEWS, 'bring_offer.gif'), False, strips, clips)
    offer_preview(os.path.join(PREVIEWS, 'bring_offer_up.gif'), True, strips, clips)
    ms = 60
    held = lambda k: (20 + 5 * math.sin(k / 5), 12 + 2 * math.sin(k / 3))   # the ball in your hand, above his head
    seq = (['wait_feet_start'] + ['wait_feet_loop'] * 2 + ['wait_bow_start'] + ['wait_bow_loop'] * 2 + ['wait_bow_end'])
    fr, k = [], 0
    for name in seq:
        for f in range(len(strips[name])):
            fr.append((strips[name][f], 0.0, held(k) if name != 'wait_bow_end' or f < 2 else None, ms)); k += 1
    gif(fr, os.path.join(PREVIEWS, 'wait_for_throw.gif'))
    for name, gname in (('offer_loop', 'stamp_wait'), ('offer_up_loop', 'stamp_wait_up'),
                        ('offer_wait_loop', 'calm_wait'), ('offer_up_wait_loop', 'calm_wait_up')):
        ms = 1000 // clips[name]['fps'] - (2 if clips[name]['fps'] == 16 else 0)
        gif([(strips[name][f], 0.0, clips[name]['ball'][f], ms) for f in range(len(strips[name]))], os.path.join(PREVIEWS, f'{gname}.gif'))


if __name__ == '__main__':
    main()
