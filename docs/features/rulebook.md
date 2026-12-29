# Rulebook

The ? button in the menu drops a book, "How to raise a cattle dog", on the screen. You read it, and when you close it, it gets eaten. Pictures, places and which sound comes when: `docs/clips/book.md`. Code: `Core/Rulebook/`, `App/Views/BookWindow`, `App/Services/BookPainter`.

## How it behaves

- **Opens** from the ? button left of the gear (`menu.md`). The menu closes, and the book drops in the middle of that monitor's work area and opens on the contents.
- **Parts, in order:** `Press` → `Drop` → `Open` → `Reading` ⇄ `Turn` → `Close` → `Eaten` → gone.
- **Turning pages:** the corners, the tabs, the list on the contents page, his tag (back to the contents) and the left and right arrow keys. A jump turns at most 3 pages (`BookTurnsAtMost`).
- **Closing:** the X, Esc, Alt+F4, or next on page 9.
- **Dragging:** hold the open book anywhere that isn't a button and move it, also to another monitor. It closes and gets eaten where you left it; the next book drops in the middle again.
- **A click during a turn** is remembered and done after it; only the last one counts. Clicks while it drops, opens, closes or gets eaten do nothing.
- **One book at a time:** ? while it's open only closes the menu.
- **Clicks** land on the open book only. Everywhere else, and while it drops or gets eaten, they go through.
- **Sound** follows volume, mute and the quiet times (`sound.md`).

## Timings (`RondaSettings`, in frames of `TickInterval`)

| part | settings |
|---|---|
| Press | `BookPressFrames` 5, or longer until the pictures are loaded |
| Drop | `BookFallFrames` 15, `BookSettleFrames` 12, `BookWaitFrames` 7; the dust `BookDustFrames` 20 |
| Open | `BookOpenFrames` 22, `BookCollarFrames` 9 |
| Turn | `BookTurnFrames` 15, `BookTurnStaggerFrames` 4 for each page more |
| Close | `BookCollarGoesFrames` 5, `BookCloseFrames` 18, `BookClosedFrames` 5 |
| Eaten | `BookHoldFrames` 13, `BookBiteFrames` from bite to bite, `BookTagFrames` 18; it ends when the last scrap is gone too |

## How it's built

- `BookShow` decides: the part, frame and page, what a click does, and the sounds (`Sounded` → `FrameSounds` → `SoundChooser.ForBook`). `Look` is everything the painter needs.
- **Pace:** `Advance` is called on each screen refresh and takes whole ticks from `TimeProvider`. After a hiccup it catches up at most `BookCatchUpAtMost` (200 ms), so no bite loses its sound. While you read, nothing runs.
- **Run-ups:** book_open and book_close start early, so their thump lands on its frame (`BookOpenRunUps`, `BookCloseRunUps`, one per version). To the nearest frame, so up to 16 ms off.
- **No random pitch** for book_open, book_close and book_bite. Why: a changed pitch would move the thump, and each bite has its own sound.
- `BookLayout`: the window's place, the click places and where the bites land. `BookScraps`: the flying paper.
- `BookPainter` and `BookSheetPainter` draw a `BookLook` with Skia, ported from `ClaudeDrawItems/book/preview/book.js`. Why Skia: a bent page is about 160 strips, each with its own shade. `BookView` hands it over as a custom draw operation, on the render thread.
- `BookPictures`: loaded each time the book opens, decoded in the background, freed after. A lock keeps them from being freed while they're drawn. The dust is cut into single frames, so no single frame has to send all of it to the graphics card.
- **Dragging** moves the window by hand (`WindowCornerWhenHeld`), not with Windows' own window move. Why: that one pushes a window back when its top is above the screen, and the empty space over the book would be.
- `BookWindow`: 1440 x 1100, the stage at (240, 164), rendered once off the screen at launch like the menu. `WindowLayer.Book` is the last value, so it's above everything.
