# Ronda v0.8: all states, all animations, and sounds

**New in v0.8: sounds** (`sfx/`, 44 WAV files: 44.1 kHz, 16-bit, mono, already levelled against each other).
Every sound is made in code (`src/sfx2.py`), aiming for a real dog rather than a retro game. The voice is modelled on how a dog vocalises: breath pulses with natural roughness, mouth and throat resonances that move as the jaw opens and closes, and a little room echo. Each sound has 1–4 versions so it doesn't repeat.

| sound | versions | plays on |
|---|---|---|
| bark | 3 | bark state (reminder, gaming limit) |
| happy_bark | 2 | happy (task done, petted) |
| yip | 3 | pick_up and regrab, frame 1 |
| boof | 2 | look_camera (chat opens) |
| whine | 2 | held for more than 6 s (once per hold) |
| hm | 2 | head_tilt, frame 2 (half the time) |
| yawn | 2 | yawn fidget frame 2; tired |
| sigh | 2 | bored |
| sniff | 2 | sniff fidget, frame 2 |
| pant | 1 (loop) | happy |
| growl | 2 | ball_bow (playful, 60% of the time) |
| snore | 1 (loop) | sleep (off by default) |
| step | 4 | walk_loop frames 1 and 9, stop_walk frame 5 (walk clips at 16 fps) |
| land | 2 | land frame 1 (timed: paws, thump, huff on frames 1–3) |
| whoosh | 2 | fall_start, frame 1 |
| ear_flap | 2 | land frame 6 (head shake) |
| ear_flick | 2 | ear_flick fidget, frame 1 |
| bowl | 1 | eating starts |
| crunch | 3 | while eating, every 0.35–0.6 s |
| squeak | 2 | ball_carry (bites the ball) |
| bounce | 2 | a thrown ball lands |

`sfx/sounds.json` holds the same map for code: `clipEvents` (clip → frame → sound, frames counted from 0), `stateEvents`, `cooldownSec` and `rules`.
- **Pick a version:** random, never the same one twice in a row, with a ±5% random pitch.
- **Cooldowns:** keep repeats from stacking. Grabbing him five times quickly yips once.
- **Volume:** default 50%, with mute and volume in the tray.
- **Auto-mute:** during fullscreen games and calls, except the gaming-limit bark.
- **Loops:** stay quiet. Snoring is off by default.

**Preview with sound:** `anim/ronda_sounds_demo.mp4` shows idle, a sniff, a walk with paw steps, an ear flick, a pick-up, a drop, a mid-air catch, a landing with a head shake, and a yawn. The Ronda Idle Player plays the same sounds live, and has a list where you can click each one.

**Everything else (as in v0.7):**
- `states/`, `states@2x/`: 16 static states, transparent.
- `anim/strips/` + `anim/ronda_anim.json`: idle, fidgets, walk, and the grab-and-drop set (pick_up, dragged_loop, dragged_blink, regrab, fall_start, fall_loop, land) with per-frame anchors and lowest rows.
- `anim/gifs/`: loop and transition previews.
- `props/`, `emotes/`.

`src/` holds the generator; run `export_v08.py` to rebuild everything. Scale sprites by whole numbers with nearest-neighbour filtering (Avalonia: `RenderOptions.BitmapInterpolationMode="None"`).
