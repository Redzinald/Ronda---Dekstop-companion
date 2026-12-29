# Clips: tricks that go wrong, and the signs

What he does when a trick fails, the wooden sign that comes out of the ground after a try, and how he takes it. Shared format: `docs/sprite-spec.md`. Drawn by `ClaudeDrawItems/trick_signs/` (`build.py` says how); clothes and the black coat are done.

All clips: 32 fps, once, ending on the idle rest frame (`sign_glad` ends sitting, `sign_sad` with his head low: their `_over` clip takes it from there).

## A trick goes wrong

| trick | clip (frames) | what he does |
|---|---|---|
| Give paw | `fail_give_paw` (138) | lifts his paw, gets an itch and scratches instead |
| Spin | `fail_spin` (210) + `props/raven.png` | starts, a raven flies over, he follows it and forgets the trick |
| Roll over | `fail_roll_over` (178) | gets stuck on his back and flops back the way he came |
| High five | `fail_high_five` (190) | both paws up, wobbles, falls forward; moves 9 px forward |
| Backflip | `fail_backflip` (184) | slides down the wall and tips over onto his back |
| Kiss | `fail_kiss` (270) | turned to you, he lies down |

- Each replaces the whole trick, except: **the backflip** keeps its run-up and starts 126 px from the wall like `trick_flip`; **the kiss** keeps its run and `kiss_turn`, and plays instead of `kiss_show` and `kiss_wag`.
- **`fail_backflip` ends facing away from the wall:** its last frame is the idle rest frame mirrored. Turn his facing round as it ends, so idle and the sign clips are mirrored too. `moveUpPxPerFrame` sums to 0.
- **The raven:** 10 frames of 72 x 76 side by side, 32 fps, loops, flies right at 4.3 sprite px a frame, at 2x. Its middle is pixel (36, 40). On `fail_spin` frame 54 it's over him: with d = 4.3 x (frame - 54), its middle is at x = 50 + d, y = -19 + 9 x exp(-(d / 70)²) in his frame facing left. It can cross the whole monitor. Facing right: mirror the raven and its path.

## Under the sign

| clip | frames | plays |
|---|---|---|
| `sign_glad` | 154 | from the moment the rosette pops: feet pattering, looks at you, one big jump, sits down under it |
| `sign_glad_over` | 59 | as the learned sign drops: looks up, smiles, gets up |
| `sign_sad` | 160 | from the moment the failed sign is up: ears back, head and tail sink, a sigh, looks at you |
| `sign_sad_over` | 76 | as the failed sign drops: ears up, looks at you, shakes it off |

`idle_loop` while the sign comes up.

## Sounds

Cut from CC0 recordings by `ClaudeDrawItems/trick_signs/sfx_signs.py`.

- **His clips:** in `sounds.json` (`clipEvents`), with `raven`, `scratch` and `wall_claws`. `sign_glad` holds the happy bark for a learned trick.
- **The sign:** `sounds` in `trick_sign.json`. `frames` count from the first shake: `sign_shake` (2.35 s, runs on under the heaves), `sign_push` at each of the three heaves. `learnedMs` and `failedMs` count from the moment the sign is up: `sign_rosette`; `sign_nail`, whose nail hits the floor 0.73 s into it. `drop` plays as the sign starts to drop.

## The sign (`Sprites/trick_sign.json`, `trick_sign.png`)

It stands on his floor, in its own window behind him; clicks go through. Centred on his middle (48 in his frame), at least 4 sprite px from the screen's sides.

- **`pictures`**: name -> `[x, y, width, height]` in the PNG, in screen px, drawn 1:1. Names end in the trick (`Trick`'s names) and `Day` or `Night`: `learnedSpinDay`, `failedSpinDay`, `nameSpinDay`, `goodPhotoSpinDay`, `badPhotoSpin0Day` to `5`, `earthLearnedDay`, `heapFailedLeftDay`. Without a trick or time of day: `rosette0` to `7`, `nail0` to `3`.
- **Everything else** is in sprite px (x2 on screen), except `at`: screen px from the sign's left top corner to the name, the photo and the rosette.
- **The timeline**, 32 fps, from `leadFrames` before his trick's or fail's last frame:
  1. The ground shakes for `shakeFrames`. The strip of earth is `earthY` px below its full height, drawn in slices 4 px wide that tremble; clods fly (`clods`); he is shaken 1 to 2 px.
  2. The sign's top is `height` above the floor, plus `riseY` down, one value a frame. Everything below the floor is cut off.
  3. It stands for `stayMs`. Learned: after `rosetteAfterMs` the `rosette` pictures, `rosetteFrameMs` each, then `sign_glad`. Failed: `sign_sad`, and after `slipAfterMs` the photo goes through `badPhoto` 0 to 5, `slipFrameMs` each, while a nail falls and lies on the floor.
  4. It drops: `dropY`, one value a frame, with clods and the heaps of earth sinking.
- The exact drawing (slices, clods, nail, shake) is in `ClaudeDrawItems/trick_signs/trick_signs_sim.js`: `draw` and `react`.
