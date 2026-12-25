# Clips: fetching a bone

Shared format and art rules: `docs/sprite-spec.md`. How the app plays them: `docs/features/bone-fetch.md`.

- The bone is drawn into the strips. Built by `ClaudeDrawItems/bone.py`, exported by `export_bone.py`. Per frame, `boneX`/`boneY` in `ronda_anim.json` give the bone's centre in his 96 px frame; facing right, x = 96 − boneX. `bone_idea` and the two `bone_taken` clips have none.
- **The trip (16 fps).** `bone_idea` (24), then the normal `start_run` and `run_loop`. `bone_trot_loop` (6, 6 px a frame, 36 px a loop, loops), `bone_trot_stop` (6, 9 px). `bone_trot_start` (4) isn't used.
- **Standing with it.** `bone_hold_loop` (12, 8 fps, loops), `bone_toss` (62, 16 fps).
- **Lying with it.** `bone_lie_down` (30, 16 fps), `bone_chew_loop` (32, 8 fps, loops), `bone_play_loop` (84, 16 fps, loops), `bone_get_up` (9, 16 fps).
- **You take it (16 fps).** `bone_taken` (28) standing, `bone_taken_lying` (34) from the lying clips. Both end on idle. The bone that flies away: `docs/features/bone-collect.md`.
