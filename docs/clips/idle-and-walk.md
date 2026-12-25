# Clips: idle, walk, looking at you

Shared format and art rules: `docs/sprite-spec.md`.

## Idle (8 fps)

- `idle_loop`: 12 frames (1.5 s), seamless. The back rises 1 px, the head follows a frame later, and the hanging tail sways ±2 px at the tip.
- `idle_blink`: the same loop with a blink on frames 5–6. Play it in place of one loop cycle every 3–6 s.
- Fidgets: one at random every 8–20 s, then back to `idle_loop`. Weights: ear_flick (4 frames) 3, glance (8) 3, head_tilt (8) 2, sniff (8) 2, yawn (10) 1.
- Rule: switch clips only at the end of a loop cycle. Every fidget starts and ends on the rest pose.

## Walk (16 fps)

- `start_walk` (6 frames): the near front leads, the tail rises through horizontal, the mouth opens. The app moves him 0.5, 0.5, 1, 1, 1.5, 1.5 px (half a sprite px is 1 screen px at 2x).
- `walk_loop` (16 frames = 1 s): trot with diagonal pairs. Planted paws slide back exactly 2 px a frame, so the app moves him 2 px a frame and his feet never skate. Swinging paws lift up to 3.5 px with the toes drooping. The body bobs 1 px at mid-stride, with the head 1/8 s later; the tail swings ±5°.
- Ground contact (`clear_ground` in `walk.py`): a planted paw rests on its toes no lower than when standing (the heel lifts), and a swinging paw stays at least 1 px off the floor. A tilted paw turns around its heel, so without this a pushed-back hind paw sinks below the floor and a front toe drags.
- No flicker: pin textures to the body part, not the 96x96 canvas, or anything that moves within the frame gets new speckles every frame. In the walk the body and upper legs pin their texture to the body (`tex_at`), the front forearm and pastern to the paw, and the hind lower leg leans by sliding whole pixel rows (`Layer.paste_leaning`) instead of being rotated.
- `stop_walk` (8 frames): the back pair steps up under the body, the tail lowers to hanging, the mouth closes; moves 1.5, 1.5, 1, 1, 0.5, 0.5, 0, 0 px and ends on the idle rest frame.

## Looking at you (standing, 8 fps)

- `look_turn` (6 frames): the head lifts 1 px as he notices, then turns to face you. `look_loop` (12 frames, the idle breathing rhythm) and `look_blink` (same, blink on frames 6–7). `look_back` (6 frames): the same views the other way, ending on the exact idle rest frame. The face-on head is `front_head2`'s face at 86% width, one pixel higher, so it fits the standing body. In-betweens near the side are the side head with its muzzle foreshortened (`side_turn.py`); near the front they're the face turned 20 and 9 degrees in 3D (`head_turn.py`), so neither end pops (a 30-degree face looks like a ball). Built by `look.py`.
