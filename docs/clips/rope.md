# Clips: the tug rope

Shared format and art rules: `docs/sprite-spec.md`. How he plays with it: `docs/features/rope.md`.

- Built by `ClaudeDrawItems/rope.py`, exported by `export_rope.py`. 16 fps, except `rope_hold_loop` (8) and these at 32: `rope_trot_start`/`loop`/`stop`, `rope_pick`, `rope_offer_loop`, `rope_offer_up_loop`, `tug_rear_start`, `tug_slip`, `tug_win`.
- The rope is drawn into the `rope_` clips. In `tug_win` too. In the other `tug_` clips only the bit between his teeth is: the app draws the rest, from his mouth to the hand. `ClaudeDrawItems/rope_sim.js` has the rope, its colours and every number of the tug.
- Per frame, `ropeX`/`ropeY` in `ronda_anim.json` give the rope's point in his mouth in his 96 px frame; facing right, x = 96 − ropeX. `null`: he hasn't got it. `pick_up`, `regrab`, `dragged_`, `fall_` and `land` have them too, read off the pictures: put them back if those clips are exported again.
- `pull` (tug_loop, tug_up_loop, tug_shake, tug_up_shake): how hard he pulls on each frame, 0 to 1.
- **Carrying it.** `rope_trot_start` (8, 9 px), `rope_trot_loop` (12, 3 px a frame, loops), `rope_trot_stop` (12, 9 px), `rope_hold_loop` (12, loops). `rope_pick` (18, 24 px): off the floor, straight out of `run_loop`; in his jaws from frame 4.
- **Offering you an end.** `rope_offer_start` (4), `rope_offer_loop` (16, loops), `rope_offer_end` (4). Your cursor above his head: `rope_offer_up_start` (5), `rope_offer_up_loop` (16), `rope_offer_up_end` (5).
- **Dropping it.** `ball_drop` (`docs/clips/ball-and-fetch.md`): no ball is drawn in it, and it starts at the mouth of `rope_offer_loop`.
- **Pulling.** `tug_start` (4, from the hold pose), `tug_loop` (16, loops: heaves back on 2 to 4 and 10 to 12), `tug_shake` (12). Your cursor above him: `tug_up_loop`, `tug_up_shake`. `tug_back_loop` (8, −2 px a frame, loops): he's winning. `tug_slide_loop` (4, loops): you drag him, the app moves him.
- **Lifted.** `tug_rear_start` (6), `tug_rear_loop` (8, loops) on his hind legs, `tug_hang_loop` (4, loops) off the floor. Then `fall_loop` and `land`.
- **The end.** `tug_slip` (24, −10 px): you win, ends on idle. `tug_win` (44, −11 px): you let go, he shakes it, ends on the hold pose.
- Negative moves go backwards. Your hand is `props/hand_hold.png` (20x14); the rope runs through it at (16, 7).
