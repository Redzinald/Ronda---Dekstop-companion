"""Preview GIFs for the grab / drop set: loops in place (3x, green) and transitions through the app simulator (2x, desktop)."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys, os
sys.path.insert(0, HERE)
from PIL import Image
import sim, anim, fall, grab

OUT = sys.argv[1] if len(sys.argv) > 1 else HERE + '/gifs'
os.makedirs(OUT, exist_ok=True)


def to_p(frames):
    cols = sorted({c for im in frames for _, c in im.getcolors(1 << 18)})
    assert len(cols) <= 256, len(cols)
    pal = Image.new('P', (1, 1)); flat = [v for c in cols for v in c]; pal.putpalette(flat + [0] * (768 - len(flat)))
    return [im.quantize(palette=pal, dither=Image.Dither.NONE) for im in frames]


def save(frames, name, durs):
    ps = to_p(frames)
    ps[0].save(f'{OUT}/{name}', save_all=True, append_images=ps[1:], duration=durs, loop=0, disposal=1, optimize=False)


def in_place(seq, name, S=3, BG=(162, 204, 130)):
    rgb = []
    for f in seq:
        can = Image.new('RGBA', (96, 96), BG + (255,)); can.alpha_composite(Image.fromarray(f, 'RGBA'))
        rgb.append(can.convert('RGB').resize((96 * S, 96 * S), Image.NEAREST))
    save(rgb, name, [120 if i % 2 else 130 for i in range(len(rgb))])


# ---------- loops, in place
L, B = anim.render('idle_loop'), anim.render('idle_blink')
in_place(L + L + B, 'idle.gif')
D, DB = grab.render('dragged_loop'), grab.render('dragged_blink')
in_place(D + D + DB, 'grab.gif')
in_place(fall.render('fall_loop') * 4, 'falling.gif')

# ---------- transitions, through the simulator
W, H = 360, 560
cx = W // 2
def sim_gif(script, name, start=0.0, **kw):
    frames, s = sim.run(script, W=W, H=H, **kw)
    k = int(round(start / 0.04))
    frames = frames[k:]
    save(frames, name, [40] * (len(frames) - 1) + [700])
    return len(frames)

# A. idle -> grab: the cursor comes in, grabs the scruff and lifts him
n = sim_gif([(0.0, 'move', ((W - 30, 150), 0)), (0.1, 'move', ('scruff', 0.8)), (1.1, 'press', 'scruff'),
             (1.25, 'move', ((cx + 6, 230), 0.9)), (2.3, 'move', ((cx - 10, 215), 0.9)), (3.4, 'move', ((cx + 4, 225), 0.8)),
             (4.4, 'release_none', None)], 'idle_to_grab.gif', cursor_start=(W - 30, 150))
print('A', n)

# B. held -> let go -> falls -> lands -> idle
n = sim_gif([(0.0, 'press', 'scruff'), (0.0, 'move', ((cx, 150), 0.0)), (0.9, 'move', ((cx + 8, 140), 0.5)),
             (1.6, 'release', None), (4.2, 'end', None)], 'grab_to_fall_to_land.gif', start=0.7)
print('B', n)

# C. held high -> let go -> caught mid-air -> held
class Catch:            # press at the dog's scruff 0.25 s after the release
    pass
script_c = [(0.0, 'press', 'scruff'), (0.0, 'move', ((cx, 110), 0.0)), (1.4, 'release', None),
            (1.66, 'press', 'scruff'), (1.7, 'move', ((cx - 4, 190), 0.5)), (3.6, 'end', None)]
n = sim_gif(script_c, 'falling_to_grab.gif', start=0.7)
print('C', n)

# D. full cycle: idle -> grab -> carry -> drop -> catch -> drop -> land -> idle
script_d = [(0.0, 'move', ((W - 30, 140), 0)), (0.4, 'move', ('scruff', 0.7)), (1.2, 'press', 'scruff'),
            (1.35, 'move', ((cx + 20, 130), 0.9)), (2.4, 'move', ((cx - 25, 120), 0.9)), (3.4, 'release', None),
            (3.66, 'press', 'scruff'), (3.75, 'move', ((cx + 10, 170), 0.6)), (4.9, 'release', None), (7.6, 'end', None)]
n = sim_gif(script_d, 'full_cycle_demo.gif', cursor_start=(W - 30, 140))
print('D', n)
