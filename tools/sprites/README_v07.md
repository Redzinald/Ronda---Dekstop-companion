# Ronda v0.7: all states + idle, walk, and the full grab-and-drop set

**Static states** (`states/`, 96x96, transparent, facing left; `states@2x/` copies):
idle, walk, sit_focus, think, look_camera (+ look_camera_tongue), happy, bark, eating, ball_bow,
ball_carry, bored, tired, sleep, dragged, falling, landed.

**New in v0.7 (grab and drop):**
- `pick_up` (3 frames): idle → held. The scruff is pulled up, his front paws leave the floor, and his body swings under your hand.
- `dragged_loop` (8 frames, loops): held. He swings gently from the scruff while his paws and tail trail the swing. `dragged_blink` is the same loop with a blink; swap it in every 3–6 swings.
- `regrab` (2 frames): caught mid-air → held. His body swings back under your hand with his legs still kicking.
- The 1-frame `dragged` clip is gone: `dragged_loop` replaces it. `states/dragged.png` stays as the static picture.

**The whole flow:**
idle_loop → (grab) pick_up → dragged_loop → (let go) fall_start → fall_loop … → (paws reach the floor) land → idle_loop.
Grabbed again while falling: fall_start / fall_loop → regrab → dragged_loop.

**Animations** (`anim/strips/*.png`, frames left to right; everything in `anim/ronda_anim.json`, 8 fps):
- Idle: `idle_loop`, `idle_blink`, plus the fidgets `ear_flick`, `glance`, `head_tilt`, `sniff` and `yawn`.
- Walk: `start_walk` (3), `walk_loop` (8) repeated, `stop_walk` (4). Move him by `movePxPerFrame` (4 px a frame while trotting).
- Grab and drop: `pick_up` (3), `dragged_loop` (8), `dragged_blink` (8), `regrab` (2), `fall_start` (2), `fall_loop` (4), `land` (9).

**How the app moves him while you drag** (details under `behavior.dragAndDrop` in the JSON):
- Each grab-clip frame lists an `anchor`, the scruff pixel. Keep anchor + offset under the cursor. Set the offset at the press so he doesn't jump, then fade it (×e^(−dt/0.3 s)) so he slides into your hand.
- Each frame also lists `lowestRow`. Never let that row go below the floor while he's held.
- Let go: gravity of about 2200 screen px/s². Move the window at screen rate; the clips still step at 8 fps. When `lowestRow` reaches the floor, snap row 92 onto it and play `land`.

**Previews** (`anim/gifs/`):
- `idle.gif`, `grab.gif`, `falling.gif`: the three loops, in place.
- `idle_to_grab.gif`, `grab_to_fall_to_land.gif`, `falling_to_grab.gif`: each transition on a mini desktop, with the cursor.
- `full_cycle_demo.gif`: picked up, carried, dropped, caught mid-air, dropped again, lands, back to idle.
- `idle_demo.gif`, `walk_demo.gif`, `walk_loop_in_place.gif`: idle fidgets and walking, as before.

**State machine:** see the project doc `state-machine.md` and the whiteboard "Ronda state map".

`src/` holds the generator; run `export_v07.py` to rebuild everything. `sim.py` is a small copy of the app's drag logic that the previews use, and `build_player.py` rebuilds the player page.
Scale by whole numbers with nearest-neighbour filtering (Avalonia: `RenderOptions.BitmapInterpolationMode="None"`).
