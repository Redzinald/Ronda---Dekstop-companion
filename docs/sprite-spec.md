# Sprite spec

The format and art rules every clip shares. The clips themselves (frames, moves, props), one file per group in `docs/clips/`: `idle-and-walk`, `feeding`, `happy-and-bark` (also jump forward), `ball-and-fetch`, `petting`, `tricks`, `rest`, `bone-fetch`, `snacks`, `bowl-fetch`, `rope`, `window-grab`.

## Format

- 96x96 px frames side by side in one transparent PNG strip per clip, facing left (mirror for right). Near paws on row 92. Shown at 2x, nearest neighbour.
- `ronda_anim.json` holds each clip's frame count, loop flag, `movePxPerFrame`, its own `fps` if it isn't 8, and per-frame anchors, `lowestRow` and prop positions. Facing right, a prop at x goes to 96 − x (minus its width if x is its left edge).
- Props are separate sprites in `props/`: `ball_tennis.png` 9x9 (8 roll pictures side by side, each an eighth of a turn clockwise), the food bowl 24x17, the empty bowl 25x89, the biscuit 24x20. Emotes are 20x20 icons drawn above his head.
- **8 fps** (125 ms a frame) for a classic pixel-art feel; moving clips (walk, run, catches, jump) **16 fps**. Why: at 8 fps a swinging paw jumped 6.5–9.5 px a frame, wider than the leg, and read as flickering legs.
- Switch clips only at the end of a loop cycle. Every one-shot starts and ends on a rest pose.
- Constants the app keeps (`Core/Animation/SpriteFacts`): frame size 96 and the standing paws' bottom edge, row 93 (a test checks it against the JSON's `groundY`). Hanging, the bottom edge is row 95 and the scruff is at (47, 28).

## How he's drawn

- **Source:** the user's reference pixel art (a blue heeler in a play bow), cleaned to its true 84x67 grid and a 30-colour palette. Head, paws and tail are the reference's own pixels in every pose; bodies and legs are drawn to breed proportions and filled with patches of its coat.
- **Proportions (sprite px):** withers 44; point of chest to buttock 49; chest depth 24, down to the elbow; front legs 20 from elbow to ground, 7–8 wide; level back, short loin, sloping croup, moderate tuck-up. A relaxed tail hangs to the hock, raised only for walk, bark, happy and play. Far-side legs darker and offset, so all four read.
- **Front face:** a region map (mask, blaze, tan, muzzle, muzzle shade), each filled with the reference face's own speckle. Long muzzle, a big black nose (7 px wide) low on it, a philtrum and lip lines sloping to the corners. No "w" mouth and no flat fills: they read as a cat or a cartoon.
- **Walk:** diagonal pairs. On the hind leg pushing back, the paw is behind the hock; on the reaching one, in front of it. Never the reverse, or the knees look backwards.
- **Lying:** never a high dome, that reads as fat. Resting and sleeping, his back is level with his neck (the user's call; `docs/clips/rest.md`).
- **No flicker:** pin textures to the body part, not to the canvas.

## Poses for states that aren't built

sit_focus (sitting, timer emote) · think (sitting, head and eyes up, think emote) · look_camera (sitting, face to the viewer) · happy (the play bow, heart) · bark (braced, head up, mouth open, alert) · ball_bow (play bow, ball on the floor) · ball_carry (standing, ball in mouth, tail up) · tired (sitting, yawning, sweat).

## After changing a clip

1. **Clothes:** rebuild them (`ClaudeDrawItems/clothes/README.md`), or he shows undressed in it and `ClothesOverlaysTests` fails. They may stick out of his frame by up to 16 px.
2. **Silver coat:** `ClaudeDrawItems/silver/export.py`; after the kiss close-up, `silver/kiss_close.py`. `strips_silver/` has the same names, frames and outline as `strips/`; a clip missing there shows its blue strip. Only in builds with `src/App/owner.txt` (`docs/features/clothes.md`).
3. **Sounds:** which sound plays on which frame is in `sounds.json` (`docs/features/sound.md`).

## The scripts (`ClaudeDrawItems/`)

`dog.py` is the renderer; `poses3.py` and `poses5.py` the pose landmarks; `front_head2.py` the front face; `heads3d.py` and `turn3d.py` turning; `anim.py` idle; `walk.py`, `run.py`, `sleep.py` and so on the clips; `export_<group>.py` writes a group's strips, JSON entries and cues into the app.
