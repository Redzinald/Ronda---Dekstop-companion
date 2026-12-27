# Sprite spec

The format and art rules every clip shares. The clips themselves (frames, moves, props), one file per group in `docs/clips/`: `idle-and-walk`, `feeding`, `happy-and-bark` (also jump forward), `ball-and-fetch`, `petting`, `tricks`, `rest`, `bone-fetch`, `snacks`, `bowl-fetch`, `rope`, `duck`, `window-grab`.

## Format

- 96x96 px frames side by side in one transparent PNG strip per clip, facing left (mirror for right). Near paws on row 92. Shown at 2x, nearest neighbour.
- `ronda_anim.json` holds each clip's frame count, loop flag, `movePxPerFrame`, its own `fps` if it isn't 8, and per-frame anchors, `lowestRow` and prop positions. Facing right, a prop at x goes to 96 − x (minus its width if x is its left edge).
- Props are separate sprites in `props/`: `ball_tennis.png` 9x9 (8 roll pictures side by side, each an eighth of a turn clockwise), the food bowl 24x17, the empty bowl 25x89, the biscuit 24x20. Emotes are 20x20 icons drawn above his head.
- **8 fps** (125 ms a frame) for a classic pixel-art feel; moving clips (walk, tug, petting) **16 fps**; the fastest (run, catches, jump, spins, flips and the others in `ClaudeDrawItems/new_look/sel.py`) **32 fps**. Why: a paw that jumps more than about 5 px a frame reads as flickering legs. In a 32 fps clip every second frame is a pose halfway between its neighbours, really drawn, never two pictures blended.
- Switch clips only at the end of a loop cycle. Every one-shot starts and ends on a rest pose.
- Constants the app keeps (`Core/Animation/SpriteFacts`): frame size 96 and the standing paws' bottom edge, row 93 (a test checks it against the JSON's `groundY`). Hanging, the bottom edge is row 95 and the scruff is at (47, 28).

## How he's drawn

- **Source:** photos of the user's own blue heeler, on the poses drawn first from his reference pixel art. The head keeps the reference's shape, ears and markings, with finer hair (he turned down every head with those changed).
- **Coat:** drawn hair by hair, dark blue-grey with silver hairs. A black chest band fading into the shoulder, rust on the chest and upper legs, cream legs, white tail tip. From the front: the band with rust under it, and dark ears from behind.
- **Body:** a thick neck, deep chest, clear thigh and hock; in every pose, bows too, his chest and waist are as deep as when he stands. Paws small and round, the foot only 2 px longer than the ankle.
- **Proportions (sprite px):** withers 44; point of chest to buttock 49; chest depth 24, down to the elbow; front legs 20 from elbow to ground, 7–8 wide; level back, short loin, sloping croup, moderate tuck-up. A relaxed tail hangs to the hock, raised only for walk, bark, happy and play. Far-side legs darker and offset, so all four read.
- **Front face:** a region map (mask, blaze, tan, muzzle, muzzle shade), each filled with the reference face's own speckle. Long muzzle, a big black nose (7 px wide) low on it, a philtrum and lip lines sloping to the corners. No "w" mouth and no flat fills: they read as a cat or a cartoon.
- **Walk:** diagonal pairs. On the hind leg pushing back, the paw is behind the hock; on the reaching one, in front of it. Never the reverse, or the knees look backwards.
- **Lying:** never a high dome, that reads as fat. Resting and sleeping, his back is level with his neck (the user's call; `docs/clips/rest.md`).
- **No flicker:** pin textures to the body part, not to the canvas.

## Poses for states that aren't built

sit_focus (sitting, timer emote) · think (sitting, head and eyes up, think emote) · look_camera (sitting, face to the viewer) · happy (the play bow, heart) · bark (braced, head up, mouth open, alert) · ball_bow (play bow, ball on the floor) · ball_carry (standing, ball in mouth, tail up) · tired (sitting, yawning, sweat).

## After changing a clip

1. **Clothes:** rebuild them (`ClaudeDrawItems/clothes/README.md`), or he shows undressed in it and `ClothesOverlaysTests` fails. In the new look: `ClaudeDrawItems/new_look/README.md`. They may stick out of his frame by up to 16 px.
2. **Black coat (`Coat.Silver`, `strips_silver/`, `kiss/dog_silver.png`):** `ClaudeDrawItems/black/make.py` draws every clip and the kiss close-up again, 15 to 20 minutes. Same names, frame counts and outline as `strips/` (it checks every frame), so clothes and JSON hold for both; a clip missing there shows its blue strip. Near black with fine silver hairs, black and silver speckled face, silver muzzle, dark brown eyes, dark legs with silver-white socks, white tail tip. `ClaudeDrawItems/silver/` draws the old silver coat, now only for the two puppy strips: don't run it for grown clips. Only in builds with `src/App/owner.txt` (`docs/features/clothes.md`).
3. **Sounds:** which sound plays on which frame is in `sounds.json` (`docs/features/sound.md`).

## The scripts (`ClaudeDrawItems/`)

**`new_look/`** draws what's in the app: it hooks the scripts below and gives their poses the new coat, body and paws, the clothes and the 32 fps frames (`new_look/README.md`). Run alone, the scripts below draw the old look, so don't export a clip with them.

`dog.py` is the renderer; `poses3.py` and `poses5.py` the pose landmarks; `front_head2.py` the front face; `heads3d.py` and `turn3d.py` turning; `anim.py` idle; `walk.py`, `run.py`, `sleep.py` and so on the clips; `export_<group>.py` writes a group's strips, JSON entries and cues into the app.
