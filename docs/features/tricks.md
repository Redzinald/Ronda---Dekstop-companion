# Tricks

Six tricks he learns for bones and then does when asked. Code: `Core/Tricks/` (`Trick`, `TrickClips`, `KnownTricks`, `Teaching`, `Performing`, `PawShaking`, `Shake`, `HandLook`, `HighFive`, `HandSpot`, `WallFlip`, `WallFlipPlanner`, `WallFlipPlan`, `Kissing`, `KissRunPlanner`, `KissShow`, `TrickBoard`, `TrickOffer`, `TrickPager`, `TeachChance`, `Lesson`, `TrickSign`, `SignShow`, `Raven`, `Stumble`), `App/ViewModels/Tricks/`, `App/Views/MenuPages/TricksPage`, `App/Views/HandWindow`, `App/Views/KissWindow`, `App/Views/TrickSignWindow`, `App/Views/RavenWindow`.

| trick (`Trick`) | clip (frames) | price in bones (`TrickPrices`) |
|---|---|---|
| Give paw (`GivePaw`) | `paw_up` (11), `paw_offer_loop` (32, loops), `paw_hold_0..16` (6 each, loop), `paw_down` (11) | 3 |
| Spin (`Spin`) | `happy_spin` (33) | 8 |
| Roll over (`RollOver`) | `trick_roll` (28) | 15 |
| High five (`HighFive`) | `high_five_start` (12), `high_five_loop` (24, loops), `high_five_hit` (16), `high_five_end` (10) | 5 |
| Backflip (`Backflip`) | `start_run` (2), `run_loop` (8) x n, `trick_flip` (37) | 25 |
| Kiss (`Kiss`) | `start_run` (2), `run_loop` (8) x n, `stop_run` (4), `kiss_turn` (16), `kiss_show` (108, not a strip), `kiss_wag` (68) | 15 |

All 16 or 32 fps (`ronda_anim.json`), ending on the idle rest frame; only the backflip and the kiss move him. Spin and Roll over play once; Give paw waits for your hand and High five for your clap (below).

## How he behaves

- **State `DoingTrick`** (events `TrickStarted`, `TrickDone`): from the start until the (last) clip's last frame starts, then idle. When he's being taught, until the last frame of the sign's `_over` clip starts.
- **Starting:** a request waits until he's idle, then the current idle cycle or fidget ends, `look_back` if he was looking at you, and the trick.
- **One request at a time:** another one is ignored while one waits or plays, and while he's held or falls. He can't be asked for a trick he doesn't know.
- **A grab** cancels it, waiting or playing, and it doesn't count.
- **Teaching** (`Teaching.TryTeach`): takes the bones, then decides once whether he learns it (below). Learned: saved at once (`PetMemory.Tricks` in `pet.json`), then he does it. Failed: not learned, no refund, and he can be taught again for the full price.
- **No bones are taken** when he knows it already, there are too few, or he can't be asked right now. Why: he always shows what you just paid for.
- **His meters:** each finished trick, the one he just learned too (after its sign), is `Care.Trick`: energy **-1**, **-2**, **-5**, High five **-1**, Backflip **-5** and Kiss **-5** (`EnergyFromTrick`), food **-1**, mood **+8**, less when repeated (`stats.md`).
- **Then his treat, if you give it:** a hint on your cursor offers a snack for 10 s, and a right click anywhere gives it: mood **+12** more when he eats it. Without one, or with no snacks left, the trick still counts (`snacks.md`).

## Teaching can fail (`TeachChance`, `Lesson`, `TrickSign`)

- **The chance in %** = **35** (`TeachChanceBase`) + **20** (`TeachChanceYoung`) x how young he is + **45** (`TeachChanceCare`) x the average of his Bond, Mood and Food / 100 + **10** (`TeachChancePerFail`) x his failed tries at this trick, rounded, never below **5** (`TeachChanceMin`) or above **95** (`TeachChanceMax`).
  - How young: 1 on the day he came, falling to 0 after `DaysToGrow` days; 0 when `DaysToGrow` is 0.
  - The menu shows the percent, never what it depends on.
- **Failed tries** are counted for each trick on its own and saved at once (`PetMemory.FailedTries`), also when a grab cuts the clip short. The count goes when he learns the trick. Why: bad luck can't go on forever, and the bones weren't for nothing.
- **Only while teaching:** a trick he knows never fails and never brings up a sign.
- **He fails:** his fail clip replaces the trick (`docs/clips/trick-signs.md`).
  - Give paw and High five don't wait for your hand. High five moves him 9 px forward, never off the screen (`Stumble`).
  - The backflip keeps its run-up, and he turns round as the clip ends. The kiss keeps its run and `kiss_turn`.
  - Spin: a raven flies over him and on across his monitor (`Raven`), also after the clip has ended.
- **The sign,** learned or failed: starts 26 frames (`leadFrames`) before his last clip ends, or at its first frame if it's shorter. `idle_loop` while it rises, `sign_glad` or `sign_sad`, then the `_over` clip as it drops.
- **After the sign:** learned, the trick counts, then the treat hint and "Good boy!". Failed, he only loses the trick's energy (`EnergyFromTrick`): no mood, bond, food, treat hint or praise.
- **A grab, or a fullscreen app on his monitor,** ends the clip, the sign and the raven at once. The result stays, but it doesn't count, so a fail then costs no energy. In the middle of a backflip a fullscreen app puts him back on the floor.
- **Windows animations off:** nothing trembles and no earth flies.

## Give paw (`PawShaking`)

- **Start:** `paw_up`; on its first frame he turns to face the cursor. Then `paw_offer_loop`, his paw held out.
- **Your hand:** the cursor within **30** sprite px (`PawHandNear`) of his paw turns into an open hand.
- **Take it:** a left press within **22** px (`PawReach`): `paw_hold_6` at once, a holding hand on his paw, one pat sound.
- **Held:** his paw follows the cursor up and down. Strip = 6 + the sprite px the cursor moved down since the press, 0 to 16, at most **140** px/s (`PawFollowSpeed`). Holding has no time limit.
- **Shaken** (`Shake`): **2** or more changes of direction (`PawShakeTurns`) of at least **3** px each (`PawShakeMove`). Only movement his paw can follow counts, so not past strip 0 or 16.
- **Let go:** releasing the button, or the cursor more than **30** px sideways from his paw (`PawSlipsPast`). The paw goes back to strip 6 at **50** px/s (`PawBackSpeed`) and that short loop ends, then `paw_down` if it was shaken; if not, he offers it again.
- **No hand:** `paw_down` after **10 s** (`PawWaitFor`) with no hand near, at the end of the loop then playing. A hand near starts the 10 s again, so he offers it for as long as the cursor stays there.
- **A fullscreen app on his monitor:** `paw_down` at once, held or not.
- **It counts, shaken or not,** as `paw_down`'s last frame starts.

## High five (`HighFive`)

- Only when asked, never because the cursor comes close.
- **Start:** `high_five_start`; on its first frame he turns to face the cursor. Then `high_five_loop`, both paws up, until the clap.
- **Clap:** the cursor within **11** sprite px (`HighFiveReach`) of his pads, (4, 44) in his frame facing left, mirrored facing right. No click. `high_five_hit` starts at once, not at the loop's end; with the cursor already there, right after `high_five_start`.
- **Again:** after a hit he holds his paws up again. The next clap counts once the cursor has been **16** px (`HighFiveAway`) from the pads, also if that was during the hit. Why: a cursor left on his paws would clap forever.
- **End:** no clap within **10 s** (`HighFiveWaitFor`), or after a hit none within **1.4 s** (`HighFiveAgainFor`), both counted from when the loop starts: `high_five_end` at the end of that loop, so 10.5 s and 1.5 s. A clap before the loop ends still counts, because his paws are still up.
- **It counts, clapped or not,** as `high_five_end`'s last frame starts.
- **The mouse:** while `high_five_loop` plays, his window catches it within **24** px (`HighFiveHandWithin`) of the pads and shows the hand cursor, also outside his 96 px frame (`HandSpot`, drawn behind him as a see-through circle).

## Backflip (`WallFlip`, `WallFlipPlanner`)

- **The wall:** the nearest side of his monitor with no monitor beyond it (`MonitorBeyond.NearestFreeSide`). A monitor with a fullscreen app still counts as a monitor.
- **No free wall:** the button is off (`WallFlip.HasFreeWall`). If he gets onto such a monitor after you asked, he calls it off and it doesn't count (`Performing.CallOff`).
- **What he does:** faces the wall, `start_run`, `run_loop` x n, `trick_flip`: up the side of the screen and over backwards. No `stop_run`.
- **Where he jumps:** `trick_flip` starts with exactly **126** sprite px (`SpriteFacts.FlipStartsFromEdge`) between his frame and the wall. n (0 or more) and one stretch of **0.8 to 1.25** (`RunStretchMin`, `RunStretchMax`) for `start_run` and the loops make the run-up fit, the stretch as close to 1 as it gets. `trick_flip` is never stretched.
- **Too close for that:** first `start_run`, `run_loop`, `stop_run` away from the wall, stretched so that the run-up fits after it, then he turns and goes.
- **Two loops away** where one can't work: about 20 to 44 px from the wall. Why: one loop then leaves a run-up of 20 to 102 px, between no loop and one, whatever the stretch.
- **Off the screen:** his window goes 15 sprite px past the edge and 53 up, and comes back exactly to the floor.
- **It counts** as `trick_flip`'s last frame starts. A grab cancels it, also in the air: he then falls from there.

## Kiss (`Kissing`, `KissRunPlanner`, `KissShow`)

- **What he does:** runs to about the middle of his monitor, `kiss_turn`, comes up to the glass and licks the whole screen, goes back, `kiss_wag`.
- **The run:** `start_run`, `run_loop` x n (1 or more), `stop_run`, with one stretch of **0.8 to 1.25** (`RunStretchMin`, `RunStretchMax`) for `start_run` and the loops. Closer to the middle than the shortest such run (126 sprite px): no run, he kisses from where he stands.
- **The show:** 170 frames at 16 fps over the whole monitor. 0-107 play during `kiss_show`, with him hidden in his own window; 108-169 (only slobber and hearts) over him during `kiss_wag`.
- **Esc,** also pressed in another app, ends it at once: show gone, idle, not counted, no happy bark. So does a grab, and a fullscreen app on his monitor. An Esc from before you asked doesn't count.
- **Over a fullscreen app** he can't be asked: he and his menu are hidden there.
- **Clicks go through it,** so he can't be grabbed while he's at the glass.
- **It counts** as `kiss_wag`'s last frame starts.

## Sounds (`sounds.json`, `sound.md`)

- pat as you take his paw (`PawShaking.Taken`, not in `clipEvents`) and on `high_five_hit` 1; land on `trick_roll` 9 (the roll), ear_flap on `trick_roll` 24; step on `trick_flip` 1, 2, 9, 11; whoosh on `trick_flip` 6, 13; land on `trick_flip` 22. `happy_spin` has steps. The kiss's cues are in `kiss.json` (`KissShow.Cues`, added to the `SoundCatalog`), lick_big for the three licks. The fail and sign clips have their own cues; the sign's sounds are in `sound.md`.

## The Tricks page

Its own tab (`menu.md`). Tricks go from cheap to expensive (`TrickPrices`), learned ones too. Three planks with a photo, the name and a button; two arrows under them show the next or previous three (`TrickPager`), greyed out at the ends. Tricks from the page before never stay; a last page with fewer leaves planks empty. It opens at the top. Asking for a trick and teaching one close the menu, so it's out of the way for the trick, the sign and the treat. It stays open when you press a trick he knows while he's still busy with one, or held or falling.

| the button (`TrickOffer`) | when | look |
|---|---|---|
| "Teach for 8" + bone | he doesn't know it, you have enough bones | green, tooltip "72% chance to succeed"; off while another trick waits or plays, or he's held or falls |
| "Can't afford 8" + bone | too few bones | off, tooltip "2 more bones to go" |
| "Learning..." | from teaching until the sign is over or a grab | off |
| "Good boy!" | the next **1.6 s** (`TrickPraiseFor`), if he learned it | off |
| "Paw!", "Spin!", "Roll over!", "High five!", "Flip!", "Kiss!" | he knows it | pale |

- **Not learned yet:** a "?" with a paw print for its dot, on black with a soft grey glow (`secret_photo.png`), instead of the photo; the name still shows. The photo appears with "Good boy!" (`TrickBoard.IsSecret`). Why: the trick stays a surprise until he has done it once.
- **Tired (below 20) or crashed:** every button is off, tooltip "Too tired for tricks" (`MenuTiles.CanDoTricks`).
- **Too hungry (food below 20, `stats.md`):** every button is off, "Teach" too, tooltip "Too hungry for tricks".
- **No free wall:** the backflip's button is off, tooltip "No free wall on this screen" (`TrickBoard.HasNoWallFor`).

## How it's built

- `TrickBoard` decides what each button says and whether it works, and does what a press asks for; `TrickViewModel` only turns that into text.
- `pawX`/`pawY` in `ronda_anim.json` are the middle of his paw on the offer and hold clips (`ClipCatalog.PawPointOf`).
- `PawShaking.Follow` moves the paw by the time passed and says which hand shows where (`HandLook`). `HandWindow` calls it on every screen refresh; each tick does too, so he also finishes without the window.
- **`HandWindow`** (top `WindowLayer`) is a 240 x 240 see-through window like `SnackWindow`, only visible while a hand shows. Pixel (14, 7) of both pictures is in its middle: on the cursor (open) or his paw (holding); mirrored when he faces right. Held, it captures the mouse, so the arrow stays hidden outside it too.
- **`WallFlip.Step`** gives his position, right after `Performing.Step` in `FrameSteps`. It plans once `Performing.Doing` is the backflip, and works out the run-up's stretch again as the run-up starts, so rounding never moves the jump.
- `moveUpPxPerFrame` in `ronda_anim.json` is how far his window goes up as each frame ends (`ClipCatalog.RiseOf`), like `movePxPerFrame` sideways.
- **`Kissing.Step`** gives his position, right after `WallFlip.Step`. It replaces the queue once `Performing.Doing` is the kiss, and asks for Esc (`IEscapeKey`) on every frame of his.
- **`kiss_show`** is a clip without a strip (`KissShow.Clips`, added to the `ClipCatalog`): the show, its sounds and his own clips then share one clock. While it plays `PetWindow` hides him and catches no mouse (`Kissing.IsAtTheScreen`).
- **`Performing.Lesson`** is the try that's going on. `Performing.LastClipOf` says which clip ends it, `Finished` or `Failed` how it went.
- **`TrickSign`** counts the sign's frames on his ticks (32 a second), so the sign, his clips and the sounds share one clock. `SignShow` reads `Sprites/trick_sign.json` and says what to draw on a frame, ported from `ClaudeDrawItems/trick_signs/trick_signs_sim.js`.
- **`TrickSignWindow`** (under him) and **`RavenWindow`** (over him) are see-through strips as wide as his monitor's work area (`ScreenStrip`), so nothing shows past its sides or below the floor. `PetWindow` moves only his picture when the ground shakes him (`TrickSign.Hop`), so his place stays the same.
- **`KissShow`** reads `Sprites/kiss/kiss.json` and says what to draw on a frame, back to front, in screen pixels: him and his clothes under, him and his clothes over (`ClothesOverlays.DrawOrder`), tongue, slobber, hearts.
  - The 960 x 540 canvas goes from "rest" (2 DIP per px, its `paws` on column 51 and row 93 of his frame) to "cover" (fills the monitor, centred) by `near`. The slobber always uses "cover".
  - Facing right everything is mirrored; the glasses with writing have their own pictures.
- **`KissWindow`** covers his monitor above everything but the hand (`WindowLayer.Kiss`), never catches the mouse or takes the focus. It opens empty and loads its pictures on `kiss_turn`'s first frame, so nothing blinks when he comes closer. `KissView` draws it.
- `Teaching.Step` ends the praise, on his frame steps (`FrameSteps`).
- **Layout:** `docs/menu/LOOK_SPEC.md`. The three planks are in the ground picture, so more tricks are reached with the arrows. At night 14% black over the photo.
- **Pictures (`Assets/Menu/`):** `trick_photos.png`, 84 x 56 photos side by side in the order of `Trick`, shown 1:1 (`TrickPhotos`). `secret_photo.png` is the same size, drawn by `ClaudeDrawItems/secret_photo.py`. The button is `plate_70_*`: `TricksPage` gives it the resource names `MenuPlateButton` looks up, so the theme is shared with the Shop's button.
