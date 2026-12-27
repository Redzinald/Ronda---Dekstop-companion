# Fetching his empty bowl

Hungry (8 h after a meal, sooner with play: `stats.md`) and Feed is unlocked: he walks off the screen, comes back with his empty bowl, puts it down under your cursor and asks until he's fed. Code: `Core/BowlFetch/BowlTrip`. Clips and the bowl's pictures: `docs/clips/bowl-fetch.md`. The meal itself: `feeding.md`.

## How he behaves

- **When:** he's idle, hungry and Feed is unlocked (`Hunger.IsHungry` and `IsMealDue`), energy 20 or more, the menu closed, not hidden, you used the PC in the last 3 min (`PcInUseWithin`) and Walks around is on. He goes at once, before coming to you with a low mood (`coming-to-you.md`).
  - Feed unlocked but not hungry yet: he stays.
  - Hungry with Feed still locked (catches and tricks used up his food): he stays.
- **Off he goes:** the current idle cycle or fidget ends (`look_back` first if he was looking at you) → `bowl_hungry` → `start_walk` → `walk_loop` until he's just past the edge.
  - Which edge: as for a bone, the nearer one with no monitor beyond (`MonitorBeyond.NearestFreeSide`). None free: he doesn't go.
- **Gone 1.5–3 s** (`BoneGoneMin`, `BoneGoneMax`), then back through the same edge: at least **3** `bowl_walk_loop` (`BowlWalkInLoopsMin`, so all of him is on the screen) and on until he's under your cursor → `bowl_walk_stop`.
  - At each `bowl_walk_loop`'s start he checks where the cursor is now and walks longer or shorter.
- **Stopped under your cursor** (within 20 sprite px, `UnderCursorWithin`): `bowl_put_down`, then he asks, over and over: `bowl_ask_paw` **35%** of the time (`BowlPawChance`), otherwise `bowl_ask_look`.
- **Stopped elsewhere:** he turns if needed and goes on with `bowl_walk_start`.
- **The cursor moves away** by more than 48 sprite px (`FollowsCursorPast`), checked as an ask clip ends: `bowl_pick_up` → `bowl_walk_start` → `bowl_walk_loop` × n → `bowl_walk_stop`.
- **Cursor on another monitor:** he waits at the edge of his monitor nearest to it, as in `coming-to-you.md`.
- **Feed:** once the bowl stands and the clip ends, `bowl_fill` and the meal, where he stands and without turning. He pushes the bowl off the way he faces.
- **Pet, a trick, Snacks or Rest:** once the bowl stands and the clip ends, he does it without the bowl. Then he has it again (`bowl_ask_look`), but not after a snack he ate: that makes him less hungry (`snacks.md`).
- Asked for any of these while he walks with the bowl, he stops at the end of the trot cycle and puts it down first.
- **Rubbing his head** with the cursor does nothing while he has the bowl, the same as with a bone.
- **Grabbed with it:** he has it again after landing (`bowl_put_down`). **Grabbed before he has it:** he starts over once he's idle.
- **Menu open:** he stops, puts the bowl down and only plays `bowl_ask_look`. The same place, but with both ask clips, when Walks around is switched off. Opened before he has the bowl, it doesn't stop him.
- He doesn't lie down by himself while he has it.
- **It ends without a meal** when he's no longer hungry or below 20 energy: the bowl is gone when the clip ends. Rested and still hungry, he fetches it again.
- **Silent while you're away:** no sounds from `bowl_` clips after 3 min without input (`BoredAfter`).

## How it's built

- **States:** `FetchingBowl` (hungry, walking off, gone) → `WithBowl` (walks in, asks, follows you) → idle, or `Feeding` through idle. After a grab, a petting, a trick or a nap: idle → `WithBowl` on the next frame.
- `BowlTrip.Step` runs right after `BoneTrip` in `FrameSteps`.
- **Handing over:** as the last frame of a clip with the bowl on the floor starts, he goes idle if something is asked (`IsAsked` / `IsBusy`). Why there: that feature's step runs later in the same frame and queues its clip, so no idle cycle without the bowl shows in between.
- `Feeding.HasHisBowl` is the one place that knows he has it. Why: the meal then starts with `bowl_fill` instead of `bowl_lands`, without knowing about `BowlTrip`.
- `Feeding.Bowl` shows the empty bowl on any frame with a `bowlPicture`, whatever the state. Why: it stays until the clip ends, also when he's already idle.
- `WalkToSpot` plans his walks in the ordinary walk clips, and `BowlTrip` swaps in the `bowl_walk_` ones. Why: both cover the same distances.
- While he's gone `bowl_ask_look` plays off the screen. Why: it has no sounds.
