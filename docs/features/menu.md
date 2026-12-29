# Menu

A click on him pops his menu in and out; while it's open he looks at you. How it looks (colours, fonts, places, pictures, tabs): `docs/menu/LOOK_SPEC.md`. Code: `Core/Menu/` (`PetMenu`, `MenuNavigation`, `MenuPlacement`, `MenuSpot`, `DayNightClock`, `LookAtYou`, `Scene/`), `App/Views/MenuWindow` and `MenuPages/`, `App/Controls/SceneView`, `App/ViewModels/OptionsViewModel`.

## How it behaves

- **Opening:** a click on him opens or closes it (press vs drag: `drag-and-drop.md`). Pops in over **0.32 s** and out over **0.18 s** (`MenuPopIn`, `MenuPopOut`).
- **Closing by itself:** starting a drag closes it (`CloseMenuOnDrag`); hiding in fullscreen closes it at once, without the pop-out; Feed, Snacks, Play ball, Play rope, Pet, Rest and asking for a trick he knows close it, teaching one doesn't, except the backflip and the kiss, because he runs off.
- **Walks:** while it's open he starts no walks and stops one he's on (`wandering.md`); the wait for the next walk restarts when it closes.
- **He looks at you** while it's open: `look_turn` → `look_loop` (with `look_blink` every 3–6 s) → `look_back` when it closes. `look_turn` may start at once from `idle_loop`/`idle_blink`, `look_back` at once from `look_loop`/`look_blink` (both start on the matching pose). Not while he eats or pushes the bowl; if the menu is still open when the meal ends, he turns to you then.
- **Night look** from **20:00 to 7:00** local time (`NightStarts`, `NightEnds`), checked every minute.
- **Tabs:** Care, Tricks (`tricks.md`), Shop (`shop.md`), Clothes (`clothes.md`), Stats (`stats.md`), and Options behind the gear in the corner. It always opens on Care; Shop always shows its front page, also when it's already open.
- **? button** left of the gear: closes the menu and opens the rulebook (`rulebook.md`).
- **Care:** Feed (`feeding.md`), Snacks (`snacks.md`), the picked toy ("Tennis ball", `ball-and-fetch.md`, or "Play rope", `rope.md`; without one it's a grey "Play ball", tooltip "Buy a toy in the Shop first"), Pet (`petting.md`: strokes, head pats or a belly rub at random) and Rest (`rest.md`).
- **Swap button** ("Change toy") in the corner of the toy's hole: the next toy he owns, and the menu stays open. Hidden until he owns 2 (`shop.md`).
- **Options**, every setting saved at once: Volume with a test bark (whole percents, arrow keys move 5; the play button is off while muted or at 0%), Mute (the same setting as the tray's), Quiet in fullscreen games, Quiet during calls (`sound.md`), Walks around (`wandering.md`), Grabs windows (`window-grab.md`), Start with Windows. All on one page. Gaming bark and Skin aren't shown until they do something.
- **The living scene** on top: sun, clouds, stars, falling stars, fireflies, swaying grass and butterflies. The energy sign shows his real energy (`stats.md`; tooltip and screen-reader name "Energy 70%").
- **The bones sign** hangs under the Ronda sign on every tab, day and night: how many bones you have (tooltip and screen-reader name "You have 9 bones"). It changes at once when a bone is taken or spent.
- **The snacks sign** hangs left of it on every tab: how many snacks you have (tooltip and screen-reader name "You have 3 snacks").
- **Debug builds:** T in the open menu, or the tray's "Menu look (debug)", switches day and night; B adds bones (`shop.md`); C takes a bone from his mouth (`bone-collect.md`); S sets the next state of his meters (`stats.md`).

## How it's built

- **Window:** its own (`MenuWindow`), transparent and topmost like the pet window, 56 px bigger than the card on every side for the tail. A `ClickThroughWatcher` (shared with the pet window, each passing its own hit test) lets clicks through everywhere but the card and the tail (`MenuSpot.CatchesMouse`).
- **Placement:** `MenuPlacement` puts the card on his left (right if there's no room), inside the work area, with the tail at his head.
- **Pop:** `PetMenu` holds open/closed and the pop progress. The progress moves with each drawn frame (`RequestAnimationFrame`), at most `MenuPopLongestFrame` (50 ms) a frame, so a click mid-pop turns it around from where it is and a slow frame doesn't skip the pop. The card is scaled around the tail tip (`Core/Animation/CubicBezier`, the 0.2, 1.5, 0.4, 1 curve); the window hides only when the pop-out ends.
- **First show:** a transparent window shows nothing for about 200 ms the first time, which swallowed the first pop-in. So at startup it's shown once at (−32000, −32000) without taking focus and hidden two frames later (`RenderOnceOffScreen`).
- **Day and night:** two theme dictionaries (`Styles/MenuColors.axaml`, keyed Light and Dark) switched by the window's `RequestedThemeVariant`; `DayNightClock` decides (`SwitchLook` for the debug switch).
- **Card:** pictures on top of each other, back to front: the open page's ground, the tabs' planks, the scene, the signs, the page, the card's edge and the tail. Which ground and planks show is picked by style classes in `MenuWindow`.
- **Pages:** `MenuNavigation` switches them; each page is its own view in `Views/MenuPages/`, laid out in card coordinates like `LOOK_SPEC.md`. Options go through `OptionsViewModel`; Volume is a `Slider` with the `MenuSlider` theme; Mute here and in the tray both follow `CurrentUserSettings.Changed`.
- **Styles (`App/Styles/`):** `MenuColors` (colours), `MenuPictures` (each frame of each picture, day and night) and `MenuControls` (fonts and themes):
  - `MenuButton`: see-through; `wooden` adds the hover and pressed tint. `MenuIconButton`: the ?, gear, close, arrows, plus, minus and play, picked by class. `MenuPlateButton`: raised plates.
  - A page with narrower or wooden plates gives its own pictures the names `MenuPlateButton` looks up (`MenuPlate...`).
  - `MenuTile` draws a `Controls/TileButton` in layers; its width picks the pictures, so a new tile width needs a new `tile_*` picture.
- **Care:** `CarePage`, `CareViewModel`. The toy's picture and name come from `ToyBox.Picked`; `Core/Play/Playing` throws the ball or the rope. Pet and Rest are off only while he has crashed; Snacks also with none left (tooltip "No snacks left"). `Core/Menu/MenuTiles` says which are greyed out, from his meters and hunger; `CareViewModel` asks it on each open, `Meters.Changed` and `SnackStock.Changed`, asks the feature and closes the menu.
- **Living scene:** `Scene/LivingScene.At(t, look, energy)` returns the ordered list of what to draw at second `t` (sun path and frame, star flicker, falling stars, fireflies, grass and butterfly sway, energy bar), with every number in `RondaSettings.Scene`; tests check it at given seconds.
  - `t` comes from one clock, `Scene/SceneClock`: the time since the menu opened, read from `TimeProvider`, never added up frame by frame. It restarts at 0 on each open and stops when the pop-out starts.
  - `SceneViewModel` asks for a new list about 30 times a second (`DispatcherTimer`, `RedrawInterval`), only while the menu is open, so a closed menu costs nothing.
  - `SceneView` draws the list in its own `Render` with `DrawImage(picture, sourceRect, destRect)` from strips loaded once (`ScenePictures`), at 2x, nearest neighbour, whole pixels (rounding half to even: the falling star's −7.5 becomes −8, like the motion picture), clipped to the card's stepped top corners.
  - The bones sign isn't in that list: it's a picture and a number in `MenuWindow`, bound to `SceneViewModel.BonesCount`, which follows `Bones.Changed`. The snacks sign is built the same way (`SnacksCount`, `SnackStock.Changed`).
  - With Windows animations off (`ISystemAnimations`, `SPI_GETCLIENTAREAANIMATION` in `WindowsSystemAnimations`) it draws `t = 0` once and starts no timer.
- **Fonts:** Jersey 10 at 18.667 and Jersey 15 at 27 (class `big`), no other sizes, so the letters land on whole pixels. Centre text with `HorizontalAlignment`, not `TextAlignment`: only the first is rounded to whole pixels. The window gets its font through `DynamicResource`; `StaticResource` there is looked up before the window's own resources exist, and silently leaves the default font.
- **Assets:** pictures in `src/App/Assets/Menu/` (`stall_*`, except `stall_toys_*`, and `buy_button_*` are only read by the drawing scripts), the Jersey fonts in `src/App/Assets/Fonts/`.
