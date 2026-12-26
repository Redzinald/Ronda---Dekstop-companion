# Squeaky duck

A toy he throws, hunts and plays with on the floor while you squeak, drag or throw it. Code: `Core/Duck/`, `Core/Play/DuckPlay`, `App/Views/DuckWindow`. Clips: `docs/clips/duck.md`. The preview's numbers: `ClaudeDrawItems/duck_sim.js`; here they're the `Duck...` settings.

## How it behaves

- **In the menu:** "Squeaky duck", on the toy stall and on the Care button (`shop.md`, `menu.md`).
- **When:** you press it on Care, once he's idle with the menu closed and no bone trip on. Too tired or hungry to play: nothing happens. Pressed again while it's out: nothing.
- **The throw:** from his mouth, to the side of his monitor with more room (`DuckThrowSideMin`, `DuckThrowUpMin` and their `Max`).
- **The bounce:** off the floor, the sides and the top of his monitor. Every hit squashes it and squeaks: louder and lower the harder it is, small up to 210 px/s (`DuckSmallSqueakUpTo`), long from 640 (`DuckLongSqueakFrom`).
  - It always stops upright, at least **22 px** from the sides (`DuckEdgeMargin`). Why: closer than that he can't reach it.
- **Energy:** the least of all toys, and only by time (`EnergyPerMinuteWithDuck`, `stats.md`). A throw or a squeak costs nothing.
- **It disappears** after **30 s** (`DuckPutAwayAfter`) of him playing without you touching it. He goes idle when his current clip ends, not in the middle of it; out of a run, a trot or an offer he stops first.
  - Squeaking, dragging or throwing it starts the 30 s over. They don't run while you hold it.

## What he does

- **It bounces:** he runs to 46 px short of where it will stop (`DuckStopsShort`) and crouches until it lies still.
- **The first time in a game** he meets it lying still: walks up, sniffs, nudges it, jumps back, wiggles, dives.
- **After that:** runs closer if it's further than 74 px (`DuckRunsPast`), stalks, wiggles, dives. Closer than 10 px (`DuckPickWithin`): `duck_pick`. Is it under him: he walks a few steps away first.
  - The duck isn't within 9 px when he lands (`DuckCatchWithin`): `land`, and he starts again.
- **He has it:** each time he picks at random: half the time he brings it to you (`DuckBringChance`), otherwise he plays a game. He picks again after every game he still has it, and after you squeeze it.
- **Bringing it:** trots to the cursor when it's further than `FollowsCursorPast` and offers it (up when the cursor is above row 44, `DuckUpAboveRow`). Nobody takes it for **5 s** (`DuckOfferFor`): he plays a game. Why: bringing it twice in a row looks stuck.
- **Games:** pull, roll, dig and sit on it, from a shuffled bag: each once per round, never the same twice in a row. In dig and sit on it the duck shoots out behind him, and he hunts it again.

## What you do

- **Press it** within 26 px (`DuckClickReach`): it squeaks and stays squashed while you hold.
- **Drag it** over 10 px (`DuckDragStart`): it's in your hand. Shaking squeaks. It stays on his monitor. Why: he couldn't fetch it from another one.
- **Let go:** it flies at your hand's speed, at most `DuckMaxFlingSpeed`; held still, it falls.
- **While you hold or squeeze it** he breaks off (in the middle of a dive he lands first), sits and tips his head at each squeak, the other way each time. He gets up 2 s after the last one (`DuckSitsFor`), or at once when you throw it.
- **In his mouth:** a press squeezes it: `duck_wow`, one `duck_chomp` per squeeze (at most 8, `DuckChompsMost`), `duck_proud`. A drag takes it: `duck_give`, or `duck_give_up` out of the up offer. During a dive or a game a press only squeaks, but you can still take it.
- **Picked up by the scruff:** he drops the duck, and hunts it again after landing. Set down on another monitor: the duck is gone.

## How it's built

- **States:** idle → `PlayingWithDuck` (`DuckPlayStarted`) → idle (`DuckPlayDone`).
- `DuckPlay` has only the 30 s: `Start()`, `Touch()`, `IsHeld`, `Step()` and `IsOver`.
- `DuckTrip` is his side: `DuckStage` says what he's doing, `DuckWalks` plans his runs, walks and pounces, `DuckGameBag` picks the game, `HeadTilt` tips his head. It steps before `RopeTrip` and `BoneTrip`, for the same reason as the rope (`rope.md`).
- **Every plan ends in `duck_hold_loop`:** its first frame means the plan is through, and `DuckTrip` replaces it before it shows. Why: he turns exactly when the next clip starts.
- `SqueakyDuck` is the duck itself: who has it, your hand, squeaks and squash. `DuckFlight` moves it 960 steps a second (`DuckStepsPerSecond`). The random part of each bounce is drawn at the throw. Why: that way he knows where it will stop.
- `DuckShape` reads from `props/duck.png` how far the duck reaches at each angle, so it touches what it hits, squashed too.
- **`DuckWindow`** (108 × 108 DIP) follows on every screen refresh and is hidden while he has the duck. In his mouth the press goes through `GrabAndDrop` (`DuckPressed`, `DuckReleased`; `DuckSpot`), so it neither drags him nor opens the menu.
- `ToyInPlay`: like the rope, the duck is never drawn as a ball.
