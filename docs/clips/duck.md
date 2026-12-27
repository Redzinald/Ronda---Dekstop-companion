# Clips: the squeaky duck

Shared format and art rules: `docs/sprite-spec.md`. How he plays with it: `docs/features/duck.md`.

- Poses in `ClaudeDrawItems/squeaky.py`, exported by `new_look/duck32.py`, sounds by `sfx_duck.py`. `ClaudeDrawItems/duck_sim.js` has the bounce, the squeaks and every number of the game.
- The duck is drawn into every clip where he holds it. Until he catches it, and from `duckLeavesFrame` on, the app draws it from `props/duck.png` (972x243, cells of 27x27: 36 angles of 10°; rows: round, 4 squashed by the floor, 4 by a wall).
- Per frame, `duckX`/`duckY`/`duckAngle` in `ronda_anim.json` give the drawn duck's middle in his 96 px frame; facing right, x = 96 − duckX and the angle flips. `null`: he hasn't got it.
- `props/squeak_lines.png` (240x432, cells of 48x48, the duck's middle in the centre), by `ClaudeDrawItems/squeak_lines.py`: 5 frames at 16 fps; rows: up, in front, in front on the floor, each small, normal, long. Mirrored facing right.
- 32 fps, except where it says 16 (or 8).
- **Carrying it.** `duck_hold_loop` (12, 8 fps, loops), `duck_trot_start` (8, 9 px), `duck_trot_loop` (12, 36 px, loops), `duck_trot_stop` (12, 9 px). `duck_pick` (18, 24 px): straight out of `run_loop`, in his jaws from frame 4.
- **Offering it.** `duck_offer_start` (4, 16 fps), `duck_offer_loop` (16, loops), `duck_offer_end` (4, 16 fps), `duck_give` (8, 16 fps). Your cursor above his head: `duck_offer_up_start` (5, 16 fps), `duck_offer_up_loop` (16), `duck_offer_up_end` (5, 16 fps), `duck_give_up` (8, 16 fps).
- **Finding it.** `duck_sniff_start` (8, 16 fps), `duck_sniff_loop` (16, 16 fps, loops), `duck_nudge` (8, touches it at x 14 on frame 6), `duck_spook` (80, −22 px): it squeaked, he jumps back.
- **Hunting it.** `duck_stalk_start` (8, 16 fps), `duck_stalk_loop` (32, 24 px, 16 fps, loops), `duck_wiggle` (48), `duck_dive` (82, 34 px, `moveUpPxPerFrame`): on it at frame 14, x 17.5.
- **Playing with it.** `duck_pull` (178), `duck_roll` (132) then `duck_get_up` (16), `duck_put_down` (20) then `duck_dig` (136, the duck leaves on 54), `duck_sit_on` (324, 50.5 px, leaves on 280).
- **When you squeeze it.** `duck_wow` (10, 16 fps, hold 6 to 8), `duck_chomp` (12), `duck_proud` (32).
- **Listening to it.** `duck_sit` (13, 16 fps), `duck_sit_loop` (24, 16 fps, loops), `duck_sit_up` (10, 16 fps). `duck_tilt` (13): not played through; one picture per head angle, −24° to 24° in steps of 4, 6 is straight.
- Silver coat: not drawn; he shows the normal coat in these.
