# Squeaky duck

A toy he throws, hunts and plays with on the floor while you squeak, drag or throw it. Code: `Core/Duck/`, `Core/Play/DuckPlay`, `App/Views/DuckWindow`. Clips: `docs/clips/duck.md`. The preview's numbers: `ClaudeDrawItems/duck_sim.js`; here they're the `Duck...` settings.

## How it behaves

- **In the menu:** "Squeaky duck", on the toy stall and on the Care button (`shop.md`, `menu.md`).
- **When:** you press it on Care, once he's idle with the menu closed and no bone trip on. Too tired or hungry to play: nothing happens. Pressed again while it's out: nothing.
- **The throw:** from his mouth, to the side of his monitor with more room (`DuckThrowSideMin`, `DuckThrowUpMin` and their `Max`).
- **The bounce:** off the floor, the sides and the top of his monitor. Every hit squashes it and squeaks: louder and lower the harder it is, small up to 210 px/s (`DuckSmallSqueakUpTo`), long from 640 (`DuckLongSqueakFrom`).
  - It always stops upright, at least **22 px** from the sides (`DuckEdgeMargin`). Why: closer than that he can't reach it.
- **Lines:** three short lines pop out of the duck at every squeak, also when Ronda is muted: longer for a long squeak, shorter for a small one. Above the loose duck; in front of the one he holds, so they stay off his face. Not when it fills up again.
- **Energy:** the least of all toys, and only by time (`EnergyPerMinuteWithDuck`, `stats.md`). A throw or a squeak costs nothing.
- **It disappears** after **30 s** (`DuckPutAwayAfter`) of him playing without you touching it. He goes idle once he's through with what he's doing (the whole game, hunt or sniff), never in the middle of it.
  - Squeaking, dragging or throwing it starts the 30 s over. They don't run while you hold it.

## What he does

- **It bounces:** he runs to 46 px short of where it will stop (`DuckStopsShort`) and crouches until it lies still.
- **It lies still:** he goes for it in one of four ways (`DuckApproach`), from a shuffled bag, never the same twice in a row. The first of each throw has its own bag. Why: every throw started the same.
  - **Sniff:** walks up, sniffs, nudges it, jumps back, then dives or grabs it.
  - **Stalk:** creeps up, then dives.
  - **Dive:** dives from where he is.
  - **Run and grab:** runs straight into `duck_pick`.
  - Half the dives start with a wiggle (`DuckWiggleChance`). Further than 74 px (`DuckRunsPast`) he runs closer first; closer than 10 px (`DuckPickWithin`) he just picks it up. Is it under him: he walks a few steps away first.
  - The duck isn't within 9 px when he lands (`DuckCatchWithin`): `land`, and he starts again.
- **He has it:** he keeps it and plays one game after another. He never brings or offers it to you.
- **Games:** pull, roll, dig and sit on it, from a shuffled bag: each once per round, never the same twice in a row. In dig and sit on it the duck shoots out behind him, and he hunts it again.

## What you do

- **Press it** within 26 px (`DuckClickReach`): it squeaks and stays squashed while you hold.
- **Drag it** over 10 px (`DuckDragStart`): it's in your hand. Shaking squeaks. It stays on his monitor. Why: he couldn't fetch it from another one.
- **Let go:** it flies at your hand's speed, at most `DuckMaxFlingSpeed`; held still, it falls.
- **While you hold or squeeze it** he breaks off (in the middle of a dive he lands first), sits and tips his head at each squeak, the other way each time. He gets up 2 s after the last one (`DuckSitsFor`), or at once when you throw it.
- **In his mouth:** a press squeezes it: `duck_wow`, one `duck_chomp` per squeeze (at most 8, `DuckChompsMost`), `duck_proud`, then a game. He answers once the catch or the game he's in is through, so nothing is cut off; before dig or sit on it lets the duck go, it only squeaks. A drag takes it at any time: `duck_give`.
- **Picked up by the scruff:** he drops the duck, and hunts it again after landing. Set down on another monitor: the duck is gone.

## How it's built

- **States:** idle → `PlayingWithDuck` (`DuckPlayStarted`) → idle (`DuckPlayDone`).
- `DuckPlay` has only the 30 s: `Start()`, `Touch()`, `IsHeld`, `Step()` and `IsOver`.
- `DuckTrip` is his side: `DuckStage` says what he's doing, `DuckWalks` plans his runs, walks and pounces, `ShuffledBag` (`Core/Chance`) picks the game and the way he goes for it, `HeadTilt` tips his head. It steps before `RopeTrip` and `BoneTrip`, for the same reason as the rope (`rope.md`).
- **Every plan ends in `duck_hold_loop`:** its first frame means the plan is through, and `DuckTrip` replaces it before it shows. Why: he turns exactly when the next clip starts.
- `SqueakyDuck` is the duck itself: who has it, your hand, squeaks and squash. `DuckFlight` moves it 960 steps a second (`DuckStepsPerSecond`). The random part of each bounce is drawn at the throw. Why: that way he knows where it will stop.
- `DuckShape` reads from `props/duck.png` how far the duck reaches at each angle, so it touches what it hits, squashed too.
- **`DuckWindow`** (108 × 108 DIP) follows on every screen refresh and is hidden while he has the duck. In his mouth the press goes through `GrabAndDrop` (`DuckPressed`, `DuckReleased`; `DuckSpot`), so it neither drags him nor opens the menu.
- `SqueakLines` hears `SqueakyDuck.Squeaked` and the duck squeaks in `sounds.json` directly, not through `SoundChooser`. Why: that way muting doesn't hide them. `SqueakLinesWindow` follows the duck and never catches the mouse.
- `ToyInPlay`: like the rope, the duck is never drawn as a ball.
