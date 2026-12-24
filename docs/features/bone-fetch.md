# Fetching a bone

Now and then he has an idea, runs off the screen, comes back with a bone and plays with it until you take it. Code: `Core/BoneFetch/` (`BoneTrip`, `BoneSpot`). What happens once you take it: `bone-collect.md`. Clips: `docs/sprite-spec.md`, Fetching a bone. Sometimes he brings a present instead: `presents.md`.

## How he behaves

- **When:** his mood decides (`BoneClock`): a bone every **40 min** at mood 20 (`BoneEveryWhenLowest`), every **10 min** at 100 (`BoneEveryWhenHappiest`), evenly in between. Counted from each bone taken. The wait follows his mood as it changes, so time with a high mood brings the bone closer. Below 20 it stands still.
  - **The first 3 bones of a day** (`QuickBonesPerDay`) take **half** the wait (`QuickBoneWaitShare`).
  - How far he is and the day's count are saved every minute. Why: restarting the app gave more bones. Time with the app closed or the PC asleep doesn't count.
  - Only from idle (in `idle_loop` or `idle_blink`), with the menu closed, not hidden under a fullscreen app, no ball he wants, energy 20 or more (`rest.md`), mood 20 or more (`coming-to-you.md`) and not hungry (`feeding.md`). Otherwise he goes as soon as that's true.
- **A stronger bond brings bones sooner:** the wait × (1 − bond / 200), so half as long at bond 100 (`BoneWaitCutAtFullBond`). The bond of the moment counts (`stats.md`).
- **Debug builds:** the tray's "Fetch a bone (debug)" closes the menu and sends him without the wait (`BoneTrip.SendNow`). If he's busy he goes once he's idle; with a trip on or a bone in his mouth it does nothing.
- **Which way:** the nearer side edge with no monitor beyond (`MonitorBeyond.Edge`). None free: he skips it and waits the same time again.
  - A monitor with a fullscreen app still counts as a monitor. Why: he'd run across the game.
- **Off he goes:** `bone_idea` → `start_run` → `run_loop` until his 96 px frame is just past the edge.
- **Gone 1.5–3 s** (`BoneGoneMin`, `BoneGoneMax`), then back through the same edge: `bone_trot_loop` × **4–8** (`BoneTrotLoopsMin`, `BoneTrotLoopsMax`; fewer on a very narrow monitor) → `bone_trot_stop`.
- **Plays until you take it**, with no time limit. One `bone_hold_loop`, then at random:
  - `bone_toss` (half the time, `BoneTossChance`), or
  - `bone_lie_down` → **3–6** loops (`BoneLyingLoopsMin`, `BoneLyingLoopsMax`), each `bone_chew_loop` or `bone_play_loop` (half and half, `BoneChewChance`) → `bone_get_up`.
- **Silent while you're away:** no sounds from `bone_` clips after **3 min** without input (`BoredAfter`).
- **A click on the bone** (pressed within **12 sprite px** of its centre, `BoneClickReach`) takes it and doesn't touch the menu. A click elsewhere on him opens the menu as usual.
  - It cuts in at once: `bone_taken_lying` during `bone_lie_down`, `bone_chew_loop` or `bone_play_loop`, otherwise `bone_taken`. Then idle.
  - While he trots in: taken when `bone_trot_stop` ends.
- **Feed, Play ball, Pet and Rest** wait until the bone is taken. He doesn't lie down to sleep meanwhile either.
- **Grabbed with the bone** (from the trot in onwards): he has it again after landing, in `bone_hold_loop`. **Grabbed before that:** the trip is off and he waits the same time again.

## How it's built

- **States:** `FetchingBone` (idea, running off, gone) → `WithBone` (trots in, plays, `bone_taken`) → idle. After a grab with the bone: idle → `WithBone` on the first frame after landing.
- `BoneTrip.Step` runs on every frame, after the ball classes and before `Wandering`. Why: what you asked for in the menu goes before a new trip.
- **He stops exactly at the edge**, so the pet window's 80 DIP margin still touches his monitor. Why: `PetWindow.DogScreen` finds his monitor by the window, and would lose it.
- The monitor he left from is remembered for the whole trip, so he comes back to that one.
- While he's gone `bone_hold_loop` plays off the screen. Why: `run_loop` would keep making step sounds.
- `BoneSpot`: where the bone is on the screen (`ClipCatalog.BonePointOf`, mirrored facing right) and whether a press is on it. `GrabAndDrop` asks it on the press and raises `BoneClicked` instead of `Clicked`.
- `FrameSteps` gives `BoneTrip` every monitor, not only those without a fullscreen app.
