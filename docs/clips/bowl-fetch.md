# Clips: the empty bowl

Shared format and art rules: `docs/sprite-spec.md`. 16 fps, each plays once except `bowl_walk_loop`. How the app plays them: `docs/features/bowl-fetch.md`.

- Ronda only; the bowl is a separate prop. Built by `ClaudeDrawItems/bowl_fetch.py` and `bowl_turn.py`, exported by `export_bowl_fetch.py`.
- **The clips.** `bowl_hungry` (40, no bowl yet), `bowl_walk_start` (6), `bowl_walk_loop` (16, loops), `bowl_walk_stop` (8), `bowl_put_down` (46), `bowl_ask_look` (57), `bowl_ask_paw` (78), `bowl_pick_up` (32), `bowl_fill` (32, ends on the full bowl of `eat_start`). The walk clips cover the same distances as `start_walk`, `walk_loop` and `stop_walk`.
- **The bowl** (`props/empty_bowl_back.png`, `props/empty_bowl_front.png`, `emptyBowl` in `ronda_anim.json`): 82 pictures side by side, 25x89, drawn at 2x behind and in front of him.
- **Where:** per frame, `bowlX` and `bowlY` as in the meal, and `bowlPicture` (which of the 82; null = no bowl). Facing right it's mirrored, at x = 96 − bowlX − 25.
