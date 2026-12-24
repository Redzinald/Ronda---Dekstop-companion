# Coming to you

When his mood is low he misses you: he follows your cursor and looks at you. Code: `Core/Attention/` (`ComingToYou`, `WalkToSpot`). What mood does and how it goes up: `stats.md`.

## How he behaves

- **When:** all the time while his mood is below **20** (`MoodLowBelow`), with no pause and no time limit (the user, 2026-12-24). He stops once something cheers him up to 20.
- **Only while** his energy is 20 or more, the menu is closed, he isn't hidden, you used the PC in the last 3 min (`PcInUseWithin`), Walks around is on, no ball is wanted or held, and he isn't busy (held, eating, being petted…). As soon as that's true again he comes back.
- **Walking:** an ordinary walk (`start_walk` → `walk_loop` × n → `stop_walk`) toward the cursor. At each `walk_loop`'s start he checks where the cursor is now and walks longer or shorter. If it isn't above him when he stops, he walks again, back if needed.
- **Under your cursor:** his middle within **20 sprite px** of it (`UnderCursorWithin`). Why not exact: he only stops after whole trot cycles of 32 px. There he looks at you: `look_turn` → `look_loop` / `look_blink`, for as long as the cursor stays.
- **The cursor moves away** by more than **48 sprite px** from his middle (`FollowsCursorPast`, past the edge of his picture): `look_back`, and he walks after it.
- **Cursor on another monitor:** he goes to the edge of his monitor nearest to it, as far as whole trot cycles fit, and looks from there. He doesn't jump across.
- He doesn't wander or fidget meanwhile.
- **No bone trips** below 20 mood either, also not from the tray's debug item.
- He never takes the focus: no window is opened or activated.

## How it's built

- `ComingToYou.Step` runs on every frame, right after `Wandering`. Why: his position then includes the frame that just started, so the cycles left are counted exactly.
- State map: he's in `Walk` or `Idle` meanwhile, no states of his own. Why: petting, feeding and the menu then work as always while he looks at you.
- `Wandering` does the walking (`WalkAlong`), and its wait starts again while he looks (`RestartWait`). `LookAtYou` does the looking, the same as with the menu open.
