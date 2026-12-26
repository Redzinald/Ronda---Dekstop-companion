# Clips: snacks

Shared format and art rules: `docs/sprite-spec.md`. On the spot. How the app plays them: `docs/features/snacks.md`.

- Built by `ClaudeDrawItems/snack.py` (with `biscuit.py`), exported by `export_snack.py`.
- **The clips.** `snack_sit` (14), `snack_turn` (13, ends mirrored: `flipFacingAtEnd`), `snack_take_0..8` (8 each), `snack_crunch` (72), `snack_crumbs` (37) and `snack_up` (6) play once at 16 fps; the last two end on the idle rest frame. `snack_look_0..8` (24 each, 8 fps, loops): one per head angle, 12 degrees apart from 36 down to 60 up, 3 = level, all in step.
- **Where:** `takenFrame` is the first frame of a `snack_take_` clip with the biscuit in his mouth; `snackX`/`snackY` give its middle (null before). Facing right, x = 96 − snackX.
- **The biscuit** (`props/snack.png`): 24x20 at 2x, the cursor's point is its middle (12, 10).
- **The hint after a trick** (`props/snack_hint.png`, `snack_hint.py`): 23 frames of 21x19 side by side, at 2x, on the cursor. 0–3 come in (16 fps; frame 0 is empty), 4–19 loop (8 fps), 20–22 go (16 fps; 22 is empty). 4 is the still frame, for when the cursor isn't on him. Its top left corner is 12 right of and 8 below the cursor's point (DIPs). Never mirrored: the lit button is the right one.
- **In the menu:** `icon_snacks.png` (176x100, `snack_bone.py`), `snacks_tag_day.png` and `snacks_tag_night.png` (34x19 at 2x, `snack_tag.py`).
