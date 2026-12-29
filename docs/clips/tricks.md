# Clips: tricks

Shared format and art rules: `docs/sprite-spec.md`. 16 fps (32: `trick_roll`, `trick_flip`, the spins, `paw_up`, `paw_down`, `high_five_start`, `high_five_end`), on the spot, ending on the idle rest frame, unless it says otherwise. How the app plays them: `docs/features/tricks.md`.

- Built by `tricks.py`, exported by `export_tricks.py`.
- `trick_paw` (40): gives his paw; not played any more, the paw shake replaced it.
- `trick_roll` (56): rolls over, the belly rub's roll without the hand.
- Spin is `happy_spin`.
- **Paw shake (`paw_shake.py`, exported by `export_paw_shake.py`):** `paw_up` (22, once), `paw_offer_loop` (32, loops), `paw_hold_0..16` (6 each, loop: the paw from highest to lowest, 6 = level with the offer), `paw_down` (22, once, ends on the idle rest frame). `pawX`/`pawY` on the offer and hold clips give the middle of his paw; facing right, x = 96 − pawX. Props at 2x: `props/hand_open.png` (24x13) and `props/hand_hold.png` (20x14), pixel (14, 7) goes on the cursor or his paw.
- **High five:** `high_five_start` (24), `high_five_loop` (24, loops, both paws up, waiting for the clap), `high_five_hit` (16, ends on the loop's pose), `high_five_end` (20, ends on the idle rest frame). His pads are at (4, 44). Cue: pat on hit 1.
- **Backflip (`flip.py`, exported by `export_flip.py`):** `trick_flip` (74, once, ends on the idle rest frame): he runs up the side of the screen and flips over backwards. The one trick that moves: `movePxPerFrame` is toward the wall (minus = away), and `moveUpPxPerFrame` is how far his window goes up as each frame ends (sums to 0). It starts 126 px from the wall, reaches 15 px past the edge and 53 px up.
- **Kiss (`kiss.py`, exported by `export_kiss_menu.py` and `clothes/export_kiss.py`):** `kiss_turn` (16) and `kiss_wag` (68), once each. The full-screen show between and over them is `Sprites/kiss/kiss.json` with its pictures (170 frames, 16 fps, clothes included); its format is in `docs/features/tricks.md`.
- **Tricks that go wrong, and the signs after a try:** `trick-signs.md`.
