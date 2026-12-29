# Clips: no gravity

He floats, is thrown and bounces off the sides of the screen, in the white Astronaut costume.

- Drawn and packed by `ClaudeDrawItems/no_gravity.py`. `ClaudeDrawItems/no_gravity_sim.js` has the behaviour and every number (`SET` at the top): how he swings in your hand, flies, turns, bounces and paddles.
- **Not in `ronda_anim.json` or `wear.json`:** `Sprites/no_gravity.json` + `Sprites/no_gravity/<clip>.png`. The costume is drawn into the pictures, on the blue coat. Why: every clip has 15 angles, so separate clothes would be far bigger.
- **Memory:** about 60 MB with all 13 open. Open while he wears the costume (`docs/features/no-gravity.md`).

## Format

- `clips.<name>.pictures[angle][frame]` = `x, y, left, top, right, bottom, touchLeftY, touchTopX, touchRightY, touchBottomX`.
  - `x, y`: where the picture is in the PNG; its size is `right - left` by `bottom - top`.
  - `left` to `bottom`: his edges, in sprite px from his body's middle. Draw the picture there, at 2x. The middle never moves in a clip, so it's his position.
  - `touch…`: where along each edge he touches, from the middle too. A bounce off his middle makes him turn.
- **Angles:** row = 0° to 84° nose up, in steps of 6° (`angleStep`), facing left. Every other angle is the same picture turned by 90°, 180° or 270°, which blurs nothing. Facing right: mirrored, and the angle flips. `pick`, `edges` and `draw` in the sim show it.
- All angles fit in 144x144 sprite px round his middle.
- Standing, his middle is at (52,57) of his 96 px frame, 36 px above the floor. His scruff is 12 px toward his nose and 15 px above the middle, turning with him.

## Clips

- **Floating.** `float` (16, 4 fps, loops), `blink` (1: shown for the first half of `float` frame 4). `paddle` (12, 17.4 fps, loops); `pad0` (12) is halfway to it, for the first 0.22 s and the last 0.25 s.
- **Thrown.** `fly` (8, 8.8 fps, loops), `mid` (8): halfway between `float` and `fly`, for a moment when he changes. These loops share one phase, so he can switch at any frame.
- **In your hand.** `float` when it's slow, `pull1` over 110 sprite px/s, `pull2` over 330 (8 each, loop).
- **Bounces,** 24 fps, by the part of him that meets the wall: `paws` (11), `back` (9), `nose` (10), `bum` (8). `touchFrame`: the first frame on the wall; `leaveFrame`: the first one off it. `paws` ends in `fly`, the others in `float`.
- **Taking off.** `lift` (31, one angle; drawn for 16 fps, the app plays it in 0.5 s): frame 0 is `idle_loop`'s first; ends in `float` frame 0, 44 px up.
- **Coming down:** the ordinary `fall_loop` and `land`, once he has turned upright.

## Sounds

All are in `sounds.json`: `yip` (picked up, and a hard nose bump), `whoosh` (thrown, and pushing off hard), `land` (every bounce, louder the faster), `clunk` (helmet, nose first).
