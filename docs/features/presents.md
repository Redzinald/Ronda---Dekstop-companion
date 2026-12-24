# Presents

Sometimes he comes back from a bone trip with a wrapped parcel instead of a bone: clothes when the bond has grown, a few bones once a day. Code: `Core/Presents/`, the trip itself in `Core/BoneFetch/BoneTrip`. The plan is the user's, 2026-12-24.

## How it behaves

- **Clothes:** once each at bond **10, 25, 50, 75 and 100** (`PresentsAtBond`). A bond that drops and comes back doesn't bring the same one again. A bond that is already high brings the ones below it one trip after another.
- **The daily parcel:** once a day, due at a random moment within **6 h** (`DailyParcelWithin`) of the day's start with the app open. Not taken that day, it's still due the next.
- Once one is due, his next bone trip brings it (`bone-fetch.md`: when he goes, which way, how long he's gone). Both due: the clothes first.
- **Comes in** at a trot with the parcel in his mouth: `carry_loop` × 4–8 (as with a bone) → `carry_stop` → `ball_hold_loop` once.
- **Offers it until you take it**, with no time limit: `offer_start`, then **2–5** `offer_loop` (`PresentOfferLoopsMin`, `PresentOfferLoopsMax`) and one `offer_wait_loop`, over and over. Silent after 3 min without input, like the bone.
- **A click on the parcel** (within 12 sprite px, `BoneClickReach`) opens it at once with `ball_give`; while he trots in, once he has stopped. A click elsewhere on him opens the menu.
- **Inside the daily parcel:** **2 or 3** bones (`DailyParcelBonesMin`, `DailyParcelBonesMax`) with one "Bone collected!".
- **Inside the others:** a random piece you don't own, picked at the click, so a piece bought meanwhile never comes. Free, in its first colour or the one you last picked for it in the Shop.
  - It flies from the parcel to the middle: "Clothing collected!" (`clothes-collect.md`).
  - The menu doesn't open (the user's pick). The piece is on the Clothes page; he doesn't put it on by himself.
- **You own them all:** **15** bones (`PresentBones`) with one "Bone collected!".
- **Menu buttons and grabbing** work as with a bone: he has the parcel again after landing.
- It counts as a bone taken for mood and bond, and the Stats page says "Bone taken at". Why not its own `Care`: older builds can't read a new name in `pet.json` and would start from an empty one. It doesn't make the next bone wait longer.
- **Debug builds:** the tray's "Bring a present (debug)" sends him for one now, at any bond (`BoneTrip.SendNow(forPresent: true)`). The S key's bond 60 makes those at 10, 25 and 50 due (`stats.md`).

## How it's built

- `PresentSchedule`: whether one is due and which kind (`PresentKind`). Saved in `pet.json`: `PresentsGivenUpToBond`, `DailyParcelAt`, `DailyParcelTakenOn`.
- `PresentOpening`: picks the piece, gives it and starts the show.
- `BoneTrip` decides bone or present as he comes back in; `CarryClips` holds the clips of each. Same states: `FetchingBone` → `WithBone`.
- `BoneSpot.HoldsPresent`: what's in his mouth. `BoneSpot.Parcel` is where the parcel is drawn: `props/parcel.png` (12 x 12), its centre 3 sprite px under the clip's ball point (`ParcelBelowMouth`), on whole sprite pixels. `PetWindow` draws it over him, and its own square catches the mouse.
- Why the `carry_` and `offer_` clips and not `run_loop` and `idle_loop`: they have a mouth point on every frame.

## Not yet

- Clothes only presents give (the user picks them), and snacks in the parcels (`snacks.md`).
- An animation of the parcel opening. It would go between the click and the piece's flight.
- A sound of its own: `ball_give` squeaks.
