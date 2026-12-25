# Tricks

Three tricks he learns for bones and then does when asked. Code: `Core/Tricks/` (`Trick`, `TrickClips`, `KnownTricks`, `Teaching`, `Performing`, `TrickBoard`, `TrickOffer`), `App/ViewModels/Tricks/`, `App/Views/MenuPages/TricksPage`.

| trick (`Trick`) | clip (frames) | price in bones (`TrickPrices`) |
|---|---|---|
| Give paw (`GivePaw`) | `trick_paw` (40) | 3 |
| Spin (`Spin`) | `happy_spin` (33) | 8 |
| Roll over (`RollOver`) | `trick_roll` (28) | 15 |

All 16 fps, played once, no movement, ending on the idle rest frame.

## How he behaves

- **State `DoingTrick`** (events `TrickStarted`, `TrickDone`): from the start until the clip's last frame starts, then idle.
- **Starting:** a request waits until he's idle, then the current idle cycle or fidget ends, `look_back` if he was looking at you, and the trick.
- **One request at a time:** another one is ignored while one waits or plays, and while he's held or falls. He can't be asked for a trick he doesn't know.
- **A grab** cancels it, waiting or playing, and it doesn't count.
- **Teaching** (`Teaching.TryTeach`): takes the bones, saves the trick at once (`PetMemory.Tricks` in `pet.json`), then he does it. A grab then doesn't undo it.
- **No bones are taken** when he knows it already, there are too few, or he can't be asked right now. Why: he always shows what you just paid for.
- **His meters:** each finished trick, the first one too, is `Care.Trick`: energy **-1**, **-2** and **-5** (`EnergyFromTrick`), food **-1**, mood **+8**, less when repeated (`stats.md`).
- **Then his treat:** a biscuit on your cursor by itself, mood **+12** more when he eats it. With no snacks left there's no treat, and the trick still counts (`snacks.md`).

## Sounds (`sounds.json`, `sound.md`)

- pat on `trick_paw` 11; land on `trick_roll` 9 (the roll), ear_flap on `trick_roll` 24. `happy_spin` has steps. A trick he just learned ends with one happy bark before the treat (`sound.md`).

## The Tricks page

Its own tab (`menu.md`). Three planks with a photo, the name and a button. Asking for a trick he knows closes the menu, so it's out of the way for the trick and its treat. Teaching keeps it open, so you see "Learning..." and "Good boy!"; so does a press while he's still busy with a trick, or held or falling.

| the button (`TrickOffer`) | when | look |
|---|---|---|
| "Teach for 8" + bone | he doesn't know it, you have enough bones | green; off while another trick waits or plays, or he's held or falls |
| "Can't afford 8" + bone | too few bones | off, tooltip "2 more bones to go" |
| "Learning..." | from teaching until the clip ends or a grab | off |
| "Good boy!" | the next **1.6 s** (`TrickPraiseFor`) | off |
| "Paw!", "Spin!", "Roll over!" | he knows it | pale |

- **Tired (below 20) or crashed:** every button is off, tooltip "Too tired for tricks" (`MenuTiles.CanDoTricks`). Hungry, they stay on.

## How it's built

- `TrickBoard` decides what each button says and whether it works, and does what a press asks for; `TrickViewModel` only turns that into text.
- `Teaching.Step` ends the praise, on his frame steps (`FrameSteps`).
- **Layout:** `docs/menu/LOOK_SPEC.md`. The planks are in the ground picture, so a fourth trick needs a new one. At night 14% black over the photo.
- **Pictures (`Assets/Menu/`):** `trick_photos.png`, three 84 x 56 photos side by side (paw, spin, roll), shown 1:1 (`TrickPhotos`). The button is `plate_70_*`: `TricksPage` gives it the resource names `MenuPlateButton` looks up, so the theme is shared with the Shop's button.
