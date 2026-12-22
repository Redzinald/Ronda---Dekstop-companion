"""Ronda barks (standing, from the idle pose). 96x96 frames, facing left, paws on row 92, 8 fps.

A real dog's alert bark: he notices something, ears and head come up, the tail rises stiff and level-high,
he draws a breath, then each "woof" is a quick shove of the head forward and up with the mouth wide open, the
chest jolting as the air goes out. The bark sound (bark_1..3.wav) is a double woof: the 2nd woof starts
0.25-0.28 s after the 1st, so at 8 fps the mouth is open on loop frames 0 and 2 and the sound fires on frame 0.

bark_start  3 frames  idle -> alert (head up, tail up, breath in)
bark_loop   8 frames  woof, woof, then a beat (1 s; play it 3 times for the 3 s bark)
bark_end    4 frames  settles back; the last frame is the exact idle rest frame
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import stand_frame, A, np

ALERT_TAIL = [('up', 52), ('up', 58)]          # stiff, high tail with a small flick


def F(**k):
    return k


SEQ = {
    'bark_start': [F(head_dy=-1, tilt=3, eyes='open', tail=('hang', -42)),
                   F(head_dy=-2, tilt=6, tail=('up', 86), breath=1),
                   F(head_dy=-2, tilt=5, tail=('up', 62), breath=1)],
    'bark_loop': [
        F(head_dx=-2, head_dy=-4, tilt=17, mouth='yawn', tail=('up', 52)),            # WOOF 1 (sound here)
        F(head_dx=-1, head_dy=-2, tilt=9, mouth='chew', tail=('up', 58), breath=1),
        F(head_dx=-2, head_dy=-4, tilt=17, mouth='yawn', tail=('up', 52)),            # WOOF 2
        F(head_dx=-1, head_dy=-3, tilt=12, mouth='bark', tail=('up', 58)),
        F(head_dy=-2, tilt=7, mouth='chew', tail=('up', 54), breath=1),
        F(head_dy=-2, tilt=5, tail=('up', 58), breath=1),
        F(head_dy=-2, tilt=5, tail=('up', 54), breath=1),
        F(head_dy=-2, tilt=5, tail=('up', 60), breath=1),
    ],
    'bark_end': [F(head_dy=-2, tilt=4, tail=('up', 70)),
                 F(head_dy=-1, tilt=2, tail=('hang', -44)),
                 F(head_dy=-1, tilt=1, tail=('hang', -33), eyes='half'),
                 'idle'],
}
LOOPING = {'bark_loop'}
SOUND = {'bark_loop': [{'frame': 0, 'sound': 'bark'}]}


def render(name):
    return [A.idle_frame() if f == 'idle' else stand_frame(**f) for f in SEQ[name]]


if __name__ == '__main__':
    import tempfile
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from sheet import sheet
    fr, lab = [A.idle_frame()], ['idle']
    for n in ('bark_start', 'bark_loop', 'bark_end'):
        f = render(n); fr += f; lab += [f'{n} {i}' for i in range(len(f))]
    sheet(fr, os.path.join(tempfile.gettempdir(), 'bark_sheet.png'), S=3, cols=8, labels=lab)
    print(len(fr))
