# Feeding

"Feed" in his menu: a bowl drops in front of him, he eats, licks it and pushes it off the screen. One meal every 6 hours. Code: `Core/Feeding/` (`Feeding`, `Hunger`, `BowlLook`). Clips and the bowl's pictures: `docs/clips/feeding.md`.

## How he behaves

- **Asking:** "Feed" asks for a meal (`Feeding.Serve`) and closes the menu. Ignored while he eats or pushes the bowl, is held or falls, and for **6 h** after his last meal. If he's walking, the meal starts once he's idle again.
- **Eating, where he stands:** at the next clean moment (the current idle cycle or fidget ends; `look_back` first if he was looking at you) the bowl lands: `bowl_lands`, `eat_start`, `eat_loop` × **40** (`FeedBites`; one crumb a loop on `biteOnFrame`; 40 × 6 frames at 8 fps = **30 s**), `lick_bowl`.
- As the bowl lands he faces the **nearer** edge of his monitor's usable area, so the bowl is on that side.
- **With the bowl he brought** (`bowl-fetch.md`): `bowl_fill` instead of `bowl_lands`, he doesn't turn, and he pushes the bowl to the edge he faces.
- **Pushing:** then he pushes the bowl all the way to that edge: `push_loop` (2 px a frame, 16 sprite px/s) until his frame is **15 sprite px** or less from the edge (`PushEndWithin`, checked as each loop's last frame starts), then `push_end`: the bowl slides off the screen and he ends on the idle rest frame, idle again (`MealDone`). From the middle of a 1920 px screen at 2x: about 27 s of pushing.
- He moves by each frame's `movePxPerFrame` as that frame ends, like walking.
- **While eating** (state `Feeding`): grabbing him ends the meal at once and the bowl goes away; a click opens the menu.
- **While pushing** (state `Pushing`, event `PushStarted`): presses, drags and clicks on him are ignored until the bowl is gone (`PetStateMachine.IgnoresTouch`).
- While he eats or pushes he doesn't wander or turn to look at you. If the menu is still open when the meal ends, he turns to you again.
- **One meal every 6 h** (`MealEvery`, `Hunger`): the 6 h start with his 40th bite, so a meal cut short by a grab doesn't count. The time is saved in `%APPDATA%\Ronda\pet.json` (`PetMemory.LastMealAt`), so a restart doesn't reset it. A PC clock set back before that time makes him hungry again, and Feed is on.
- **He's hungry 8 h after a meal** (`FoodEmptyAfter`), 2 h after Feed unlocks, so he can be fed before that.
- **Catches and tricks make him hungry a little sooner** (`FoodUsedByCare`, amounts in `stats.md`, saved as `PetMemory.HungryAt`), but the next meal stays 6 h after the last. So a lot of play can make him hungry while Feed is still greyed out; snacks are for that.
- **The Feed tile** is greyed out until then (disabled, grey icon) and says "Feed in 5 h 42 min" (rounded up to the minute; "Feed in 42 min" under an hour), refreshed every **1 s** (`MetersCheckInterval`). Also greyed out while he sleeps off a crash (`rest.md`).
- **His meters:** the last bite counts as a finished meal for energy, mood and bond (`stats.md`).
- **Sounds:** clunk on `bowl_lands` frame 3; chew on every bite (`eat_loop` frame 2), quieter with each one, down to **0.45** (`LastBiteLoudness`, `sound.md`).
- **A snack** (`snacks.md`) makes him hungry 48 min later (`Hunger.AddFood`), also when he has never eaten; the next meal stays where it was.

## How it's built

- **The bowl** is two images, `BowlBack` behind him and `BowlFront` in front, placed and sized from `Feeding.Bowl` each frame, the empty bowl he brings too (prop frames cut by `SpriteLoader.PropFrameOf`; the back layer's frame is the bites eaten).
- **Room for the bowl:** the pet window is 352 × 224 DIP: 32 DIP above him for hats (`clothes.md`) and an 80 DIP (40 sprite px) transparent margin on each side of his 192 × 192 `Dog` image, because the bowl goes up to 38 sprite px past his frame. Core still works in his 192 px frame (`PetWindow.DogPosition` = window position + 80 DIP across and 32 DIP down in pixels, and `DogDimensions`). The window may stick out past the screen edge.
- **Backing up:** when he backs up behind his starting spot (`lick_bowl`'s last 6 frames, 12 sprite px), the window stays still and his picture moves inside the margin (`Feeding.Shift`) until his push brings him back. Why: Windows can show a moved window a few ms before its new picture, so anything that must stay still on screen while the window moves (the bowl, his planted paws) jumped and snapped back, which looked like shaking.

## Hungry

- **When:** his food is at 0% (`stats.md`), or he has never eaten.
- **Feed is unlocked too:** he brings out his empty bowl and follows your cursor with it until he's fed (`bowl-fetch.md`).
- **Before that, food below 20%** (`FoodLowBelow`): he won't play (the tile is grey, tooltip "Too hungry to play"; he ignores a ball you throw or hold), does and learns no tricks (`tricks.md`), goes on no bone trips and grabs no windows.
- **Food at 0%:** energy and mood drop faster too (`stats.md`).
- **A late meal**, counted from when he got hungry, cheers him up less (`stats.md`).
