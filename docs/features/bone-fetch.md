# Fetching a bone

Now and then he has an idea, runs off the screen, comes back with a bone and plays with it until you take it. Code: `Core/BoneFetch/` (`BoneTrip`, `BoneSpot`). What happens once you take it: `bone-collect.md`. Clips: `docs/sprite-spec.md`, Fetching a bone.

## How he behaves

- **When:** **5 min** after launch (`BoneEveryMin`), then counted from each bone taken. Each bone taken makes the wait **30 s** longer (`BoneEveryGrowsBy`), up to **30 min** (`BoneEveryMax`, after 50 bones). A new launch starts at 5 min again.
  - Only from idle (in `idle_loop` or `idle_blink`), with the menu closed, not hidden under a fullscreen app, no ball he wants, energy 20 or more (`rest.md`) and mood 20 or more (`coming-to-you.md`). Otherwise he goes as soon as that's true.
- **A stronger bond brings bones sooner:** the wait (the longest one too) × (1 − bond / 200), so half as long at bond 100 (`BoneWaitCutAtFullBond`). At bond 0, 50 and 100 the first bone comes after 5 min, 3 min 45 s and 2 min 30 s. The bond of the moment counts (`stats.md`).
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

## Later: a present

Put off by the user on 2026-12-24. Don't build it until they ask. Their plan:

- From bond 50, every 5 to 9 days (random, the next date saved) a bone trip brings a present instead of a bone: he comes back with `run_loop` and `props/parcel.png` in his mouth (positions in `docs/menu/PAGES_SPEC.md`, Buying) and waits in `idle_loop`.
- A click on the parcel gives a random clothes piece you don't own, for free, and the menu opens on the Clothes page with that piece picked. If you own them all: 5 bones.
- Menu buttons and grabbing work like when he has a bone.
- Leave room for an animation when the present is clicked; there is none yet. The debug key's bond 60 should then also make a present due.
- An idea, not decided: `carry_*` and `offer_*` instead of `run_loop` and `idle_loop`. They have a mouth point on every frame.

## How it's built

- **States:** `FetchingBone` (idea, running off, gone) → `WithBone` (trots in, plays, `bone_taken`) → idle. After a grab with the bone: idle → `WithBone` on the first frame after landing.
- `BoneTrip.Step` runs on every frame, after the ball classes and before `Wandering`. Why: what you asked for in the menu goes before a new trip.
- **He stops exactly at the edge**, so the pet window's 80 DIP margin still touches his monitor. Why: `PetWindow.DogScreen` finds his monitor by the window, and would lose it.
- The monitor he left from is remembered for the whole trip, so he comes back to that one.
- While he's gone `bone_hold_loop` plays off the screen. Why: `run_loop` would keep making step sounds.
- `BoneSpot`: where the bone is on the screen (`ClipCatalog.BonePointOf`, mirrored facing right) and whether a press is on it. `GrabAndDrop` asks it on the press and raises `BoneClicked` instead of `Clicked`.
- `PetWindow` gives `BoneTrip` every monitor, not only those without a fullscreen app.
