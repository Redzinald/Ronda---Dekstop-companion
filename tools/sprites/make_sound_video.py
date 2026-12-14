"""Short MP4 with sound: idle, a sniff, a walk with paw steps, an ear flick, picked up (yip), carried, dropped (whoosh),
caught mid-air (yip), dropped again, lands (thump, huff, head shake), then a yawn. Uses the app simulator so the timing
of every sound matches the frames."""
import sys, os, glob, shutil, subprocess, random
sys.path.insert(0, '/home/claude/v3'); sys.path.insert(0, '/home/claude/v2')
import numpy as np
from scipy.io import wavfile
import sim, sfx_map

OUT = sys.argv[1] if len(sys.argv) > 1 else '/home/claude/v3/ronda_sounds_demo.mp4'
SFX = '/home/claude/v3/sfx_out'
W, H, S = 720, 780, 3
FLOOR = H - 52
X0 = W - 96 * S - 30

script = [
    (0.0, 'end', None),
    (1.0, 'fidget', 'sniff'),
    (2.5, 'walk', 2),
    (5.6, 'fidget', 'ear_flick'),
    (6.3, 'move', ((W - 40, 110), 0)),
    (6.35, 'move', ('scruff', 0.75)),
    (7.2, 'press', 'scruff'),
    (7.35, 'move', ((int(W * 0.42), 190), 1.0)),
    (8.5, 'move', ((int(W * 0.58), 160), 0.8)),
    (9.5, 'release', None),
    (9.76, 'press', 'scruff'),
    (9.85, 'move', ((int(W * 0.5), 240), 0.6)),
    (11.0, 'release', None),
    (11.3, 'move', ((W + 60, 60), 0.7)),
    (12.9, 'fidget', 'yawn'),
    (14.8, 'end', None),
]

frames, s = sim.run(script, W=W, H=H, S=S, floor=FLOOR, x0=X0, cursor_start=None)
dur = len(frames) * 0.04

# ---- audio: every recorded frame event, with cooldowns and no repeated version
SR = 44100
files = {}
for p in sorted(glob.glob(f'{SFX}/*.wav')):
    name = os.path.basename(p).rsplit('_', 1)[0]
    sr, x = wavfile.read(p)
    files.setdefault(name, []).append(x.astype(np.float32) / 32768)
track = np.zeros(int((dur + 1.0) * SR), np.float32)
rng = random.Random(5)
last_t, last_v, played = {}, {}, []
for t, snd in s.events:
    cd = sfx_map.COOLDOWN.get(snd, 0)
    if snd in last_t and t - last_t[snd] < cd:
        continue
    vs = list(range(len(files[snd])))
    if len(vs) > 1 and last_v.get(snd) in vs:
        vs.remove(last_v[snd])
    v = rng.choice(vs)
    last_t[snd], last_v[snd] = t, v
    x = files[snd][v]
    i = int(t * SR)
    track[i:i + len(x)] += x[:len(track) - i]
    played.append((round(t, 2), snd))
pk = np.max(np.abs(track))
if pk > 0.89:
    track *= 0.89 / pk
tmp = '/tmp/ronda_vid'
shutil.rmtree(tmp, ignore_errors=True); os.makedirs(tmp)
wavfile.write(f'{tmp}/audio.wav', SR, (track * 32767).astype(np.int16))
for k, im in enumerate(frames):
    im.save(f'{tmp}/f_{k:04d}.png')
subprocess.run(['ffmpeg', '-v', 'error', '-y', '-framerate', '25', '-i', f'{tmp}/f_%04d.png', '-i', f'{tmp}/audio.wav',
                '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '18', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k',
                '-shortest', '-movflags', '+faststart', OUT], check=True)
print('video', OUT, f'{dur:.1f}s', len(frames), 'frames')
print('sounds:', played)
