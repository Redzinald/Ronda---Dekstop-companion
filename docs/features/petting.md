# Petting

Four kinds: three from the menu's "Pet" (a drawn hand), one from rubbing the real cursor over his head. Code: `Core/Petting/` (`Stroking`, `CursorPetting`, `CursorRub`, `PetKind`, `PetClips`, `RubArea`), `App/Services/PettingWatcher`. Clips: `docs/sprite-spec.md`, Petting.

## The kinds

Every kind is `<kind>_start` → `<kind>_loop` (repeated) → `<kind>_end`, 16 fps, no movement; each starts on the idle rest frame and its end finishes on it.

| kind (`PetKind`) | clips (frames) | how |
|---|---|---|
| Strokes | `pet_start` (10), `pet_loop` (24), `pet_end` (10) | menu |
| Pats | `pat_start` (10), `pat_loop` (24), `pat_end` (10) | menu |
| Belly | `belly_start` (24, lies down and rolls onto his back), `belly_loop` (24), `belly_end` (18, rolls back and gets up) | menu |
| Cursor | `pet_cursor_start` (8), `pet_cursor_loop` (24), `pet_cursor_end` (10), no hand drawn | rubbing |

## How he behaves

- **State `BeingPetted`** for every kind (events `PettingStarted`, `PettingDone`): from the start until the end clip's last frame starts, then idle. Meanwhile he doesn't wander, eat, fetch or turn to look at you; a ball thrown meanwhile is fetched after.
- **Starting:** at the next clean moment (the current idle cycle or fidget ends; `look_back` first if he was looking at you), where he stands, facing the way he already faces.
- **Never switches kinds mid-way.** Whether to play the loop again or the end is decided as each loop's last frame starts.
- **A grab** stops any kind at once (`pick_up`). A click opens the menu and the petting goes on; if the menu is still open when it ends, he turns to you.

### "Pet" in the menu

- Asks for it (`Stroking.Request`) and closes the menu. Ignored while he's held or falls. If he's busy (walking, eating, fetching), he's petted once he's idle again; a grab before then forgets it.
- **The kind** is picked at random when he starts, by `PetKindWeights` (Strokes 1, Pats 1, Belly 1), then its loop × **3** (`PetLoops`): Strokes and Pats about 5.75 s, Belly about 7.1 s.
- **No belly rub when he can't stay put:** while a ball needs him (a throw he hasn't chased yet, a ball in the air or rolling, or one in your hand), Belly is left out of the pick. Why: it's the long one, and he'd lie on his back while the ball waits.
- **Pressed again** while he's being petted (any kind, before its end): the same kind goes on, at least **3** more loops counting the one playing. Pressed during the end: a new round, picked again, starts straight after.

### Rubbing his head with the cursor

- **A rub:** the cursor inside his head area, x **6–46**, rows **14–50** of his frame (`RubArea`, sprite px as he faces left, mirrored when he faces right), travelling **40** sprite px sideways (`RubDistance`) within **1.2 s** (`RubWithin`) with at least **1** change of direction (`RubTurns`). Leaving the area starts the count over. No click; the cursor itself isn't changed.
- **Starts** only while he's idle (or in a fidget), the menu is closed, he isn't pressed and he isn't hidden in fullscreen; not while a menu Pet is waiting.
- **How long:** at least **1** loop (`CursorPetLoops`), and he goes on until **1.2 s** after the rub was found (`CursorPetFirstFor`); every reading that still counts as a rub keeps it going until **0.8 s** later (`RubKeepsPettingFor`). So he loops while you rub and ends about a loop after you stop.
- Rubbing during his end clip, or during a menu kind, changes nothing. "Pet" in the menu during cursor petting makes it longer, like any kind.

### Sounds (`sounds.json`, `sound.md`)

- grumble on frame 20 of `pet_loop`, `pat_loop`, `belly_loop` and `pet_cursor_loop`, at most every 10 s; sigh on `pet_end`, `pat_end` and `pet_cursor_end` 6; belly: land on `belly_start` 10 (the roll), ear_flap on `belly_end` 14 (the head shake).

- **His meters:** a finished petting of any kind cheers him up (`stats.md`); one cut short by a grab doesn't.

## How it's built

- The hand and the hearts are drawn into the strips, so the app plays them like any other clip: no prop or extra window.
- `Stroking.Step` runs each frame in `Core/Pet/FrameSteps` and queues `[look_back,] start, loop, end` with `ClipPlayer.ReplaceNext`, then `IdleLoop`. On each loop's last frame (`ClipPlayer.FrameStarted`) it puts `loop, end` back in the queue or leaves the end; `PettingDone` also comes from `FrameStarted`, so no frame is missed.
- **The cursor:** `PettingWatcher` reads it every **30 ms** (`CursorCheckInterval`, the same as click-through) and hands it to `CursorPetting.CursorAt` with his position and size. Why a timer and not pointer events: the window lets the mouse through everywhere but his body, and the head area includes the air around his head.
- `CursorRub` keeps the cursor's x for the last 1.2 s and adds up the travel and the turns, in sprite px (`DogWindowDimensions.Scale`), so it works at any display scale.
