# Clips: the rulebook

A book window, "How to raise a cattle dog": it drops from the sky, opens, its pages turn, and in the end it gets eaten. Not a dog clip: nothing of it is in `ronda_anim.json`. The movement is written out in `ClaudeDrawItems/book/preview/book.js` (plain canvas code, all timings in `T`); that file is the reference, this one says what's what.

- **Pace:** 32 frames a second (31.25 ms). Art at 2 screen px, already doubled in the pictures: draw them 1:1.
- **Stage:** 960 x 820. The open book is 760 x 468 at (128, 150), the closed one 392 x 468 at (296, 150). The dust is 1440 x 1100 with the stage at (240, 164) in it, so the window is 1440 x 1100.

## Pictures (`src/App/Assets/Book/`)

- `p0.png` to `p9.png` (760 x 468): the open book with its texts, without the collar. 0 contents, 1 About, 2 Grow, 3 Feed, 4 Energy, 5 Mood, 6 Bond, 7 Tricks, 8 Clothing, 9 Shop. `p0n.png`: the contents without tabs, for when the lid opens.
- **Places to click**, in the open book: the nine tabs at 680, 38 + 42 x i (66 x 36), the contents list at 404, 43 + 38 x i (262 x 36).
- `cover.png` (392 x 468): closed. `front.png`: the lid alone.
- `strap.png` (22 x 128) and `tag.png` (56 x 64): his collar, the bookmark, drawn over the open book.
- `mask.png` (760 x 468): where there's paper; cuts the turning sheet out of a page.
- `eaten.png`: 12 frames of 392 x 468, 4 in a row, the closed book after each bite (the last one is empty).
- `dust.webp`: 20 frames of 720 x 550, 5 in a row, drawn at 2x **under** the book. No dust ever lies on the book.
- `src/App/Assets/Menu/ask_button_day_2f.png` and `_night_2f.png` (18 x 38): the carved ? button, normal and lit. Lit fades in over 4 frames and out the same way. Its place: left of the gear, 300, 12.

## Parts, in frames

| part | frames | what happens |
|---|---|---|
| drop | 15 fall, 12 settle, 7 wait | seen from straight above: big and close, smaller and faster, slaps down flat, a small hop; the dust shoots out on the slap |
| open | 22, then 9 | the lid swings open while the book slides to the middle, the tabs slide out, the collar drops in |
| turn | 15 | the sheet bends; a jump turns at most 3 pages, each 4 frames later than the one before. A click during a turn is remembered |
| close | 5, 18, 5 | the collar goes, the lid falls shut |
| eaten | 13 wait, 12 bites | from bite to bite 10, 9, 9, 9, 9, 10, 12, 9, 9, 8, 9 frames; paper scraps fly out; the tag is left over, lies there and fades out by frame 18 |

## Sounds (`src/App/Assets/Sounds/book_*.wav`)

Frames count from the start of each part. "Moment": the sound has a run-up and its thump has to land on that frame.

| sound | versions | when |
|---|---|---|
| book_button | 1 | the ? is pressed |
| book_fall | 2 | drop, 0 |
| book_drop | 1 | drop, 15: the slap |
| book_open | 2 | moment: open, 20. Run-up 0.642 s and 0.523 s |
| book_tag | 3 | open, 26; close, 0 at 0.6 loudness |
| book_page | 7 | turn, 0; a jump plays it for each page at 0.75 |
| book_close | 2 | moment: close, 22. Run-up 0.49 s and 0.518 s |
| book_bite | 12, in order | each exactly on its bite, always the same version and pitch |

Real recordings from Freesound, public domain (CC0): free in a game that's sold, no credit needed. The numbers are in `SOURCES` in `book_sounds.py`.

Drawn by `ClaudeDrawItems/book/` (its README says how).
