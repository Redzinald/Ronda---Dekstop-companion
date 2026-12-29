# The rulebook's scripts

- `python3 assets.py` draws every page, the cover and the bites into `src/App/Assets/Book/`, and runs `ask_button.py`. Needs Pillow, numpy, scipy, Playwright and Google Chrome (the texts are photographed with the app's Jersey fonts).
- `python3 dust.py` makes the dust (also needs opencv). `python3 book_sounds.py` cuts the sounds (needs curl and ffmpeg, fetches the recordings).
- `texts.py`: every sentence of the book (`CH`). Change one, run `assets.py`.
- `book.py` the cover and the user's pictures, `pages.py` paper, tabs, X and collar, `marks.py` bites and saliva, `art.py` helpers. `MARKS=0` draws the book without bites and saliva; `BARE` leaves parts out for the animation.
- `pictures/sheet.png` and `roll.png` are the user's own ten pictures. They go in unchanged.
- `pictures/hug.png` is his picture for the Bond page, made smaller by `cut_hug.py`: at 3 px like the others it wouldn't fit, so it's 2.
- `preview/`: the animation as a web page, without sound. Serve the repo's root (`python3 -m http.server`) and open `/ClaudeDrawItems/book/preview/`. `book.js` is the reference for the movement.
- Scratch files go to a temp folder (`RONDA_BOOK_WORK`), never into the repo.
