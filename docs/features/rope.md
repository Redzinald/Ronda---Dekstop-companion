# Tug of war with the rope

"Play rope" in his menu: the rope is thrown, he picks it up and holds it out to you. Press and hold it and he pulls, your real cursor too. Code: `Core/Rope/`, `App/Views/RopeWindow`, `App/Services/RopePainter`. Clips: `docs/clips/rope.md`. The preview's numbers: `ClaudeDrawItems/rope_sim.js`.

## How he behaves

- **When:** only when you press "Play rope" on Care, with the rope picked (`menu.md`, `shop.md`). He never brings it by himself.
- **The throw:** once he's idle, with the menu closed and no bone trip on, he turns to the side of his monitor with more room. The rope flies that way from his front paws: up **55 sprite px** (`RopeThrowHeight`), landing about **120** away (`RopeThrowDistance`).
- **Walls:** a loose rope bounces off the sides and the top of its monitor, keeping half its speed (`RopeLine.WallBounce`), also where another monitor is beyond it. Why: he can't fetch it from there. In your hand it passes onto the next monitor; let go there, it lies **10 s** (`RopeLiesForYouFor`) and disappears.
  - Too tired or hungry to play: nothing is thrown, as with the ball.
- **Pressed again** while the rope is out, or he has it: nothing happens.
- **Picks it up** once it has lain still for `RopeLiesFor`: `start_run` → `run_loop` × n → `rope_pick`.
- **Comes to the cursor** with his mouth under it, and trots after it when it's further than `FollowsCursorPast`. He stays on his monitor, and stays put while the menu is open.
- **Offers it:** `rope_offer_start` → `rope_offer_loop`. The cursor above row 44 of his frame (`RopeUpAboveRow`): the `rope_offer_up_` clips.
- **Nobody takes it for 3 s** (`RopeOfferFor`, from the moment he holds it out; following the cursor starts it over): he lets it fall (`ball_drop`, without its bounce sound). Not while the menu is open.
- **The dropped rope** lies **10 s** (`RopeLiesForYouFor`), then disappears and he's done.
  - **Press and hold it** (within `RopeClickReach`) and lift it: he bites the other end once your hand is within the rope's length of his mouth, at most **10 px** below it (`RopeBitesBelow`), and the tug starts. Until then he waits, and turns to your hand.
  - Let go before that, or move him: he fetches it and offers it again.
- **Feed, Play ball, Pet and Rest** wait until he's done with the rope.
- **Silent while you're away:** no sounds from `rope_` clips after `BoredAfter`.
- **Picked up by the scruff with the rope:** it hangs from his mouth by the middle, also while he falls, and he offers it again after landing. Grabbed before he has it: he fetches it after landing.

## The tug

- **Press and hold on the rope**, within **14 sprite px** of his mouth (`RopeClickReach`), once he's all on his monitor. Elsewhere on him: menu and drag as usual.
- `tug_start`, then `TugRules` picks on every frame (16 fps). Each choice lasts 3 frames (`RopeModeFrames`; pulling 2, `RopeLoopFrames`), but being lifted cuts in.
  - **Pulls** (`tug_loop`, after each one half the time `tug_shake`, `RopeShakeChance`; `tug_up_` with your hand above row 44): moves your cursor toward his mouth by the clip's `pull` × **4.6 px** a frame (`RopePull`), only when the rope is nearly taut (`RopeTautWithin`).
  - **Tires** from full strength to **0.35** (`RopeStrengthLeast`) over **16 s** (`RopeTiresIn`).
  - **Slides after your hand** (`tug_slide_loop`) once it's past the rope's **34 px** (`RopeLength`) + **7** (`RopeGive`): on every screen refresh, a little behind (`RopeFollowsBy`), with the rope never stretched more than **12 px** further (`RopeStretchMost`). Onto the next monitor too, if he could walk there.
  - **Steps back** (`tug_back_loop`) 2 to 4 px a frame while it's slack (`RopeSlackToStepBack`, `RopeSlackToStop`). Not at the edge of his monitor.
  - **Rears** (`tug_rear_`) or **hangs** (`tug_hang_loop`) when your hand is 7 or 36 px higher than the rope reaches (`RopeRearsPast`, `RopeHangsPast`). Hanging he swings along under your hand, until his feet touch the floor (`RopeLandsPast`). A hand to the side drags him under it first. Why: he used to jump there.
  - **Turns** when your hand is 12 px past his middle (`RopeTurnsPast`). In the air, once your hand moves 4 px the other way (`PixelDiffOnDragTurn`, like when he's carried by the scruff), and around his mouth, so the rope stays put. Why: there he hangs under your hand, which never passes his middle.
- **You let go:** `tug_win`, then he offers it again, with a new 3 s. Letting go, Alt+Tab, Esc, a lost pointer capture and a fullscreen app all count. While he hangs: he and the rope both fall, and he picks it up.
- **Hard tugs** wear his grip down faster: once your hand pulls the tight rope sideways quicker than **500 px** a second (`RopeHardTugFrom`), each px counts more the faster it is (`RopeHardTugCosts`), up to 30 extra (`RopeHardTugMost`; the speed is smoothed by `RopeTugFeltBy`). A few hard tugs win. Why: calm dragging must not pull it out of his mouth.
- **You win** after dragging him **3000 px** (`RopeLosesAfter`; he wins back 1.2 a frame while he isn't sliding, `RopeWinsBackPerFrame`), tugging hard, or pulling 20 px further than he can follow (`RopeSnapsPast`): `tug_slip`. Or after **32 frames** (2 s) in the air (`RopeHangFrames`; on the floor he wins back 0.25 a frame, `RopeRestsPerFrame`, so short dips don't start it over): `fall_loop` → `land`.
  - The rope hangs from your cursor until you let go. Once it has lain on the floor for `RopeLiesFor` he runs to it: `rope_pick`, then he offers it again. Is it under him: he walks a few steps away first.

- **Energy:** tugging uses 0.5 a second, a ball he catches 2 (`stats.md`).

## How it's built

- **States:** idle → `WithRope` ⇄ `Tugging` → idle. Lifted: `Tugging` → falling → idle → `WithRope`.
- `RopeTrip.Step` runs just before `BoneTrip`. Why: after a landing he's idle for one frame, and must take up the rope again before a bone that's due.
- **The button** goes through `Core/Play/Playing`: the rope picked, `RopeTrip.Request`; a ball picked, `BallPlay.Request`.
- **The throw** (`TugRope.Throw`, `RopeLine.Throw`): every point gets the same start speed. No drag until it touches the floor. Why: that way it reaches the height and distance in the settings.
- `RopeStage` in `RopeTrip` says who has the rope. `TugRope` holds its ends, `RopeLine` moves it (10 points, 240 steps a second), `TugOfWar` plays the tug, `RopeWalks` plans his trots and runs.
- **The press** goes through `GrabAndDrop` (`RopePressed`, `RopeReleased`), so it neither drags him nor opens the menu. `PetWindow` keeps the pointer capture and hides the arrow.
- **The cursor** moves only in `TugOfWar.Follow`, only in `Tugging` with your end in your hand, and never off his monitor: `IMouseCursor.MoveBy` (`SetCursorPos`). Why one place: letting go can't leave it held.
- `TugOfWar.Follow` moves him between his frames (`HeMoved`), called by `RopeWindow` on every screen refresh. `TugRules` still picks the clip once a frame.
- **The rope's picture moves with him** while he has it, with your hand or the loose rope otherwise (`TugRope.TopLeft`). Why: a window moves before its new picture shows, so his end came loose from his mouth.
- **`RopeWindow`** (top `WindowLayer`, 480 × 480 DIP) never catches the mouse. It follows on every screen refresh and draws the rope at 2x with `RopePainter`, and `props/hand_hold.png` over it. Hidden during the `rope_` clips and `tug_win`, which have it drawn in.
