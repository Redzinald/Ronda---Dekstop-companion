import json, os, shutil, sys
sys.path.insert(0, '/home/claude/v3'); sys.path.insert(0, '/home/claude/v2')
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import poses3, poses5, anim, walk, fall, grab, sfx2, sfx_map
import subprocess
from props import BOWL_IMG, BALL_IMG
from emotes import EMOTES

FS = 96
OUT = '/home/claude/out10/ronda_v0.8'
shutil.rmtree('/home/claude/out10', ignore_errors=True)
for d in ('states', 'states@2x', 'props', 'emotes', 'anim/strips', 'anim/gifs', 'src'):
    os.makedirs(f'{OUT}/{d}', exist_ok=True)

# ---------------- static states (v0.4 set re-rendered + new ones)
STATES = {
    'idle':        (lambda: anim.idle_frame(),        None,    None,     'Default awake state'),
    'walk':        (lambda: walk.render('walk_loop')[0], None, None,     'Walking (loop frame 1)'),
    'sit_focus':   (poses3.POSES['sit_focus'],        'timer', (47, 11), 'Focus timer running'),
    'think':       (poses3.POSES['think'],            'think', (47, 5),  'Waiting for the AI reply'),
    'look_camera': (poses5.POSES['look_camera'],      None,    None,     'Chat open, looking at you'),
    'happy':       (poses3.POSES['happy'],            'heart', (42, 24), 'Petted, task or timer done'),
    'bark':        (poses3.POSES['bark'],             'alert', (44, 7),  'Reminder / gaming limit'),
    'eating':      (poses5.POSES['eating'],           None,    None,     'Fed from the menu'),
    'ball_bow':    (poses5.POSES['ball_bow'],         None,    None,     'Play: waits for a throw'),
    'ball_carry':  (poses5.POSES['ball_carry'],       None,    None,     'Play: fetch, ball in mouth'),
    'bored':       (poses3.POSES['bored'],            'sigh',  (40, 42), 'No input for 3 min'),
    'tired':       (poses3.POSES['tired'],            'sweat', (47, 13), 'Lots of focus, about to crash'),
    'sleep':       (poses3.POSES['sleep'],            'zzz',   (42, 42), 'Idle timeout or crash'),
    'dragged':     (poses3.POSES['dragged'],          None,    None,     'Picked up by the mouse'),
    'falling':     (lambda: fall.render('fall_loop')[0], None, None,  'Let go in mid-air'),
    'landed':      (lambda: fall.render('land')[2],   None,    None,     'Hits the floor (squash)'),
    'look_camera_tongue': (poses5.POSES['look_camera_tongue'], None, None, 'Looking at you, tongue out'),
}
frames = {n: Image.fromarray(f(), 'RGBA') for n, (f, *_rest) in STATES.items()}
emotes = {n: f() for n, f in EMOTES.items()}
for n, im in frames.items():
    im.save(f'{OUT}/states/{n}.png'); im.resize((FS * 2, FS * 2), Image.NEAREST).save(f'{OUT}/states@2x/{n}.png')
for n, im in emotes.items():
    im.save(f'{OUT}/emotes/{n}.png')
Image.fromarray(BOWL_IMG, 'RGBA').save(f'{OUT}/props/bowl.png')
Image.fromarray(BALL_IMG, 'RGBA').save(f'{OUT}/props/ball.png')

# ---------------- animation clips
clips = {n: anim.render(n) for n in anim.SEQ}
clips.update({n: walk.render(n) for n in walk.SEQ})
clips.update({n: fall.render(n) for n in fall.SEQ})
clips.update({n: grab.render(n) for n in grab.SEQ})
move = {n: [0] * len(v) for n, v in clips.items()}
move.update(walk.MOVE)
for n, fr in clips.items():
    s = np.concatenate(fr, axis=1)
    Image.fromarray(s, 'RGBA').save(f'{OUT}/anim/strips/{n}.png', optimize=True)
spec = {
    'fps': 8, 'frameSize': [FS, FS], 'facing': 'left', 'groundY': 92,
    'clips': {n: {'file': f'strips/{n}.png', 'frames': len(fr), **({'fps': walk.FPS} if n in walk.SEQ else {}),
                  'loop': n in ('idle_loop', 'idle_blink', 'walk_loop', 'fall_loop', 'dragged_loop', 'dragged_blink'),
                  'movePxPerFrame': move[n]} for n, fr in clips.items()},
    'behavior': {
        'idle': {'base': 'idle_loop', 'blinkEverySec': [3, 6], 'blinkClip': 'idle_blink', 'fidgetEverySec': [8, 20],
                 'fidgetWeights': {'ear_flick': 3, 'glance': 3, 'head_tilt': 2, 'sniff': 2, 'yawn': 1}},
        'walk': {'sequence': ['start_walk', 'walk_loop x N', 'stop_walk'], 'speedPxPerFrame': 2,
                 'note': 'walk clips play at 16 fps (their own "fps"), every other clip at the top-level fps; move the window by movePxPerFrame each frame in the facing direction; turn around only while idle'},
        'dragAndDrop': {
            'grab': 'on press over an opaque pixel: play pick_up (from idle, walk or land) or regrab (while falling), then dragged_loop; '
                    'swap in dragged_blink every 3-6 swings',
            'hold': 'every frame of pick_up, dragged_loop, dragged_blink and regrab has an anchor (the scruff). Keep anchor + offset '
                    'under the cursor, where offset is set at the press so he does not jump (window stays put) and fades out '
                    '(offset *= exp(-dt / 0.3 s)) so he slides into the hand. Never let lowestRow go below the floor.',
            'release': 'play fall_start, then fall_loop while gravity pulls the window down (about 2200 screen px/s2, window moved at '
                       'screen rate, clips still at 8 fps). Grabbed again while falling: regrab.',
            'land': 'when the frame lowestRow reaches the floor (work-area bottom), snap so row 92 sits on the floor and play land; '
                    'if that happens during fall_start, cut straight to land. land ends on the idle rest frame, then idle_loop.',
            'sequence': ['idle_loop', 'pick_up', 'dragged_loop (+ dragged_blink)', 'fall_start', 'fall_loop x N', 'land', 'idle_loop'],
            'midAirCatch': ['fall_start | fall_loop', 'regrab', 'dragged_loop'],
            'gravityScreenPxPerSec2': 2200, 'grabOffsetFadeSec': 0.3},
        'switchRule': 'switch clips only after a loop cycle or a clip ends; every clip starts and ends on a rest frame',
    },
}
for n in ('fall_start', 'fall_loop') + tuple(grab.SEQ):
    spec['clips'][n]['lowestRow'] = [fall.lowest_row(f) for f in clips[n]]
for n in grab.SEQ:
    spec['clips'][n]['anchor'] = [list(a) for a in grab.anchors(n)]
json.dump(spec, open(f'{OUT}/anim/ronda_anim.json', 'w'), indent=2)
subprocess.run([sys.executable, '/home/claude/v3/make_grab_gifs.py', f'{OUT}/anim/gifs'], check=True)
# ---------------- sounds: WAVs, the event map, and the demo video with sound
sfx_files = sfx2.build(f'{OUT}/sfx')
json.dump(sfx_map.as_json(sfx_files), open(f'{OUT}/sfx/sounds.json', 'w'), indent=2)
subprocess.run([sys.executable, '/home/claude/v3/make_sound_video.py', f'{OUT}/anim/ronda_sounds_demo.mp4'], check=True)

# ---------------- GIFs (exact palette, 8 fps, walk clips 16 fps)
BG = (162, 204, 130)
def gif(seq, path, S=3, width=FS, xs=None, fps=None):
    rgb = []
    for i, f in enumerate(seq):
        can = Image.new('RGBA', (width, FS), BG + (255,))
        x = 0 if xs is None else int(round(xs[i]))
        can.alpha_composite(Image.fromarray(f, 'RGBA'), (x, 0))
        rgb.append(can.convert('RGB').resize((width * S, FS * S), Image.NEAREST))
    cols = sorted({c for im in rgb for _, c in im.getcolors(1 << 16)})
    assert len(cols) <= 256, len(cols)
    pal = Image.new('P', (1, 1)); flat = [v for c in cols for v in c]; pal.putpalette(flat + [0] * (768 - len(flat)))
    ps = [im.quantize(palette=pal, dither=Image.Dither.NONE) for im in rgb]
    ends = np.round(np.cumsum([1000 / f for f in (fps or [8] * len(ps))]), -1)
    ps[0].save(path, save_all=True, append_images=ps[1:], duration=[int(d) for d in np.diff(ends, prepend=0)], loop=0, disposal=1)

L, B = clips['idle_loop'], clips['idle_blink']
idle_demo = L + B + clips['ear_flick'] + L + clips['glance'] + L + clips['head_tilt'] + B + clips['sniff'] + L + clips['yawn'] + L
gif(idle_demo, f'{OUT}/anim/gifs/idle_demo.gif')
# walk demo: idle -> start -> 3 loops -> stop -> idle, moving left across a wide strip
seq, mv, fps = [], [], []
for name, reps in [('idle_loop', 1), ('start_walk', 1), ('walk_loop', 3), ('stop_walk', 1), ('idle_blink', 1)]:
    for _ in range(reps):
        seq += clips[name]; mv += move[name]; fps += [walk.FPS if name in walk.SEQ else 8] * len(clips[name])
dist = sum(mv)
width = FS + dist + 16
xs, x = [], width - FS - 8.0
for m in mv:
    xs.append(x); x -= m
gif(seq, f'{OUT}/anim/gifs/walk_demo.gif', S=3, width=width, xs=xs, fps=fps)
gif(clips['walk_loop'] * 2, f'{OUT}/anim/gifs/walk_loop_in_place.gif', fps=[walk.FPS] * 2 * walk.N)
print('walk demo distance', dist, 'px; frames', len(seq))

for f in ('dog.py', 'poses3.py', 'poses5.py', 'front_head.py', 'front_head2.py', 'props.py', 'anim.py', 'walk.py', 'fall.py',
          'grab.py', 'sim.py', 'make_grab_gifs.py', 'build_player.py', 'player_template.html', 'sfx2.py', 'sfx_map.py',
          'make_sound_video.py', 'export_v08.py', 'README_v08.md'):
    shutil.copy(f'/home/claude/v3/{f}', f'{OUT}/src/{f}')
for f in ('parts.py', 'rig.py', 'heads.py', 'emotes.py', 'pix_emote.py', 'nat.png', 'pal30.npy'):
    shutil.copy(f'/home/claude/v2/{f}', f'{OUT}/src/{f}')

# ---------------- states board
S = 3
FB = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'; FR = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
f_title, f_name, f_trig = ImageFont.truetype(FB, 28), ImageFont.truetype(FB, 19), ImageFont.truetype(FR, 14)
names = [n for n in STATES if n != 'look_camera_tongue']
cols, pad = 8, 14
cw = FS * S; cellh = cw + 50
rows = (len(names) + cols - 1) // cols
Wb = cols * (cw + pad) + pad; Hb = 64 + rows * (cellh + pad) + 8
board = Image.new('RGBA', (Wb, Hb), (28, 31, 36, 255)); d = ImageDraw.Draw(board)
d.text((pad, 16), 'Ronda v0.8: all states (96x96, shown at 3x)', font=f_title, fill=(235, 238, 240))
for i, n in enumerate(names):
    cx, cy = pad + (i % cols) * (cw + pad), 64 + (i // cols) * (cellh + pad)
    d.rounded_rectangle([cx, cy, cx + cw, cy + cw], 8, fill=(162, 204, 130, 255))
    board.alpha_composite(frames[n].resize((cw, cw), Image.NEAREST), (cx, cy))
    em, pos = STATES[n][1], STATES[n][2]
    if em:
        board.alpha_composite(emotes[em].resize((20 * S, 20 * S), Image.NEAREST), (cx + pos[0] * S, cy + pos[1] * S))
    d.text((cx + 4, cy + cw + 6), n, font=f_name, fill=(235, 238, 240))
    d.text((cx + 4, cy + cw + 28), STATES[n][3], font=f_trig, fill=(160, 168, 176))
board.save('/home/claude/out10/ronda_states_v0.8.png'); print('board', board.size)
shutil.copy('/home/claude/v3/README_v08.md', f'{OUT}/README.md')
