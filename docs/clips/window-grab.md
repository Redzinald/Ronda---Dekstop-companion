# Clips: grabbing a window

Shared format and art rules: `docs/sprite-spec.md`.

- He bites an app's window, walks off with it or pulls it backwards. Built by `ClaudeDrawItems/window_grab.py`, exported by `export_window_grab.py`. 16 fps, except `window_hold_loop` (8) and `window_rear_low`, `window_rear`, `window_jump` (32).
- **The window isn't drawn:** the gap between his jaws is see-through, so the real window behind him shows between his teeth. He has to be on top of it.
- `teethX`/`teethY` in `ronda_anim.json`: where his teeth are in his 96 px frame, on the frames where he holds it; facing right, x = 96 − teethX. `catchFrame`: the frame he bites on.
- **Before it.** `window_spot` (16): from idle, looks up at it.
- **Biting it,** by the row of the window's bottom edge in his frame: `window_bite` (10, catch 6, row 55), `window_rear_low` (28, catch 10, row 35), `window_rear` (28, catch 10, row 25), `window_jump` (50, catch 16, row −5; has `moveUpPxPerFrame`, ends 3 px back). All end on `window_hold_loop`'s first frame.
- **With it.** `window_hold_loop` (12, loops), `window_shake` (14), `window_heave` (22, it's heavy: strains twice before it comes loose).
- **Walking off.** `window_walk_start` (6, 8.5 px), `window_walk_loop` (16, 2 px a frame, 32 px a loop, loops), `window_walk_stop` (7, 6 px).
- **Backwards.** `window_back_start` (4, −4 px), `window_back_loop` (8, −2 px a frame, −16 px a loop, loops), `window_back_stop` (4, −4 px).
- **Letting go.** `window_let_go` (18): from any frame, ends on idle.

## Where the window goes

In sprite px, for him facing left; mirror it facing right.

- **Its bottom edge** is on `teethY` on every frame.
- **Walking off, shaking, holding:** its left edge is 8 px left of `teethX`, so the corner sticks out of his mouth and the rest hangs behind him.
- **Backwards:** its right edge is 4 px right of `teethX`.
- **On the catch frame** what's left between the window and his teeth fades by × 0.55 every 62.5 ms (`WindowGapKeptPerFrame` per `PaceFrame`, so its square root on a 32 fps clip), so it doesn't jump.
- **Bottom edge below row 66:** he bites the side edge instead (`window_bite`) and only pulls it backwards; the window keeps its height.
- **Bottom edge above row −10:** out of his reach.
