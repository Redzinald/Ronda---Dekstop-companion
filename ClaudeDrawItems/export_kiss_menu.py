"""The kiss trick outside the show: its clips' entries, its photo for the Tricks page, and its lick sound. Run after
export_tricks.py, which draws the page's other photos.

    python ClaudeDrawItems/export_kiss_menu.py

- strips/kiss_turn.png, kiss_wag.png and their entries in ronda_anim.json
- Menu/trick_photos.png: its photo, 84 x 56, after the five of export_tricks.py
- Sounds/lick_big_1-3.wav: lick_1-3 slower (0.72) and louder, and their entries in sounds.json"""
import json, math, os, sys, wave
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import export_tricks as X, kiss_clips as KC
OTHERS = 5                                                               # give paw, spin, roll over, high five, backflip


def clips():
    an = json.load(open(X.ANIM, encoding='utf-8'))
    for n, f in KC.CLIPS.items():
        fr = f(); Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(X.STRIPS, n + '.png'))
        an['clips'][n] = dict(file=f'strips/{n}.png', frames=len(fr), fps=16, loop=False, movePxPerFrame=[0] * len(fr))
    open(X.ANIM, 'w', encoding='utf-8', newline='\n').write(json.dumps(an, indent=2))


def photo():
    import cv2, kiss as Q
    a = X.backdrop(60); s = 1.95; at = (42, 31.5)
    k = ('smile', 'open', 'up', 1.0, 1.0); W, H = Q.W, Q.H
    for name, pal in ((('body', 0, 0), 'fur'), (('head',) + k, 'fur'), (('pink',) + k, 'pink')):
        im = Q.place(name, at, s, 1, 0 if name[0] == 'body' else -6, pal=pal)[:X.PH, :X.PW]; m = im[..., 3] > 0; a[m] = im[m]
    c, q = math.cos(math.radians(-6)), math.sin(math.radians(-6))
    for e in (-1, 1):                                                    # his eyes, set by hand at this size
        u, v = e * 5.25, -7.5; x, y = int(at[0] + (c * u - q * v) * s), int(at[1] + (q * u + c * v) * s)
        for dy, row in enumerate(('.aaa.', 'aDaia', 'aaaia', '.aaa.')):
            for dx, ch in enumerate(row):
                if ch != '.': a[y - 2 + dy, x - 2 + dx] = Q.C[ch]
    for n, x, y in ((11, 8, 9), (7, 66, 5), (9, 69, 30), (7, 6, 33)):
        h = Q.heart_img(n, 1); m = h[..., 3] > 0; a[y:y + h.shape[0], x:x + n][m] = h[m]
    p = os.path.join(X.MENU, 'trick_photos.png'); old = X.load(p)[:, :OTHERS * X.PW]
    Image.fromarray(np.concatenate([old, a], 1)).save(p)


def sound():
    d = os.path.dirname(X.SOUNDS); s = json.load(open(X.SOUNDS, encoding='utf-8'))
    for i in (1, 2, 3):
        w = wave.open(os.path.join(d, f'lick_{i}.wav')); par = w.getparams(); a = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float)
        a = np.clip(np.interp(np.arange(0, len(a) - 1, .72), np.arange(len(a)), a) * 1.5, -32767, 32767).astype(np.int16)
        o = wave.open(os.path.join(d, f'lick_big_{i}.wav'), 'w'); o.setparams(par._replace(nframes=0)); o.writeframes(a.tobytes()); o.close()
    s['files']['lick_big'] = [f'lick_big_{i}.wav' for i in (1, 2, 3)]
    s['labels']['lick_big'] = dict(label='Big lick', usedFor='licks your screen (kiss)')
    open(X.SOUNDS, 'w', encoding='utf-8', newline='\n').write(json.dumps(s, indent=2) + '\n')


if __name__ == '__main__':
    clips(); photo(); sound()
