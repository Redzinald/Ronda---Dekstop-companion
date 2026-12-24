# Snacks

A biscuit on your cursor: he sits down, follows it with his head and takes it from your hand. Code: `Core/Snacks/` (`Snacking`, `SnackStock`, `Biscuit`, `SnackAim`, `SnackClips`), `App/Views/SnackWindow`. Clips: `docs/sprite-spec.md`, Snacks.

## The stock (`SnackStock`)

- You buy them ahead in the Shop, **3** for a bone (`SnacksPerBone`, `shop.md`). Starts at **0**, saved in `pet.json` (`PetMemory.Snacks`).
- One leaves when he has it in his mouth (`Snacking.Eaten`). Putting it back costs nothing.
- **None left:** the Snacks tile is grey, tooltip "No snacks left" (`MenuTiles.CanSnack`), and no treat comes after a trick. The trick still counts, with only its own +8 mood.
- The snacks sign in the menu shows how many (`menu.md`).

## How he behaves

- **Starting:** the Snacks tile (closes the menu), and by itself after **every finished trick**, while there are any. Both wait until he's idle, then `look_back` if he was looking at you, and `snack_sit`. One at a time; asked for before a trick ends, it becomes that trick's treat.
- **State `Snacking`** (events `SnackStarted`, `SnackDone`), until the last frame of `snack_crumbs` or `snack_up` starts.
- **The biscuit** is on your cursor from `snack_sit`'s first frame. He turns to face it on that frame.
- **He waits:** `snack_look_0..8` point his nose at it, 12 degrees apart, 3 = level. Every tick (`TickInterval`) his head goes one strip nearer, in the middle of the loop.
- **Behind him:** more than **60** px into his 96 px frame (`SnackTurnPast`) for **0.3 s** (`SnackTurnAfter`): `snack_turn`, then he faces the other way.
- **He takes it, no click needed,** when his head is at most one strip off and the biscuit is within **13** sprite px (`SnackReach`) of where that strip's mouth will be: `snack_take_N` → `snack_crunch` → `snack_crumbs`. The biscuit slides into his mouth; on `takenFrame` the normal cursor is back, the snack counts and leaves the stock.
- **You put it back** (nothing counts, the trick still does):
  - a click: a press that moves less than **10** screen px (`SnackClickMovesUnder`). Why: dragging the biscuit to him works too;
  - after **30 s** (`SnackWaitFor`);
  - a fullscreen app on his monitor, or under the cursor. While one is on, no snack starts.
  - The cursor is back at once; his head goes level first, then `snack_up`.
- **A grab** while he waits: the biscuit is gone at once. While he eats it only stops the clips; the snack counted already.
- **Tired or hungry** he still takes one. Crashed, or with no snacks left, the tile is grey; a trick that crashes him still gets its treat first.
- **With his empty bowl** (`bowl-fetch.md`) he puts it down for a snack you ask for.

## What it does (`Meters.EnjoySnack`, `stats.md`)

- **Food +10%** (`FoodFromSnack`): `Hunger.AddFood` makes him hungry 36 min later, from now if he's hungry already, never past full. The next meal doesn't move. Full, he eats it all the same.
- **After a trick:** mood **+12** (`MoodFromTreat`), weakened like that trick. With the trick's own +8 that's +20.
- **Without one:** mood **+5** (`MoodFromSnack`), half for each one before it within 30 min (`RepeatsWithin`). Treats after tricks don't count for that.
- No bond, no energy, and the Stats page's "Petted at 14:20" stays as it was.

## How it's built

- `SnackAim` is `aim()` from `ClaudeDrawItems/snack.py`: far away he looks from his eye, close by his mouth comes to it. It works in his frame facing left; `Snacking` mirrors the cursor.
- `ClipPlayer.SwapLoop` changes the loop and keeps the frame and its time (`LoopSwapped` redraws him). `ClipPlayer.Ticked` comes every tick, also between the frames of an 8 fps clip.
- `Biscuit` knows where it is, presses and the slide. `SnackWindow` (top `WindowLayer`) follows it on every screen refresh.
- **The window** is 240 x 240, see-through and catches the mouse, with no cursor over it and the biscuit in the middle. Why so big: a fast mouse never gets out and shows the arrow. The Windows cursor itself isn't changed.

## Not yet

- **In presents:** in the daily parcel, and 3 with the 15 bones of a bond present (`presents.md`).
