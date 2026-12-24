# Stats

His four meters (Food, Energy, Mood, Bond) and the menu's Stats tab that shows them. The page's design: `docs/menu/PAGES_SPEC.md`, step 1. Code: `Core/Stats/`, `App/ViewModels/Stats/`, `App/Views/MenuPages/StatsPage`. All numbers: the user, 2026-12-24.

## The meters

All go from 0 to 100.

- **First run:** energy 100, mood 70, bond 0 (`EnergyAtFirst`, `MoodAtFirst`, `BondAtFirst`), and he came today.

### Food

- 100 after a meal, empty **6 h** later (`MealEvery`).
- `FoodUsedByCare`: a ball he catches **-1**, a finished petting **-0.5**, a bone you take **-0.5**. Each 1 makes him hungry 3.6 min sooner.
- It doesn't bring the next meal forward: Feed stays off until 6 h after the last one (`feeding.md`).

### Energy

| when | change | setting |
|---|---|---|
| awake, and you used the PC in the last 3 min (`PcInUseWithin`) | -0.3 a minute | `EnergyPerMinuteWhilePcInUse` |
| walking around by himself, on top of that | -0.2 a minute | `EnergyPerMinuteWalking` |
| asleep, or the app is closed | +10 a minute | `EnergyPerMinuteAsleep` |
| hidden by a fullscreen app | none | |
| a ball he catches | -5 | `EnergyFromCare` |
| a finished meal | +10 | `EnergyFromCare` |
| a finished trick | -50 (for now) | `EnergyFromCare` |
| a bone trip, as he sets out | -0.5 | `EnergyPerBoneTrip` |

- Lying awake counts as awake.

### Tired and crashed

- **Below 20** (`EnergyLowBelow`) he is tired, from **0** until **100** he has crashed. What he does then: `rest.md`.

### Mood

- Drops 100 in **8 h** (`MoodEmptyAfter`), always: also asleep, hidden or with the app closed.
- `MoodFromCare`: a finished petting (menu or cursor) **+25**, a finished meal **+30**, a ball he catches **+10**, a bone you take **+3**, a finished trick **+20**.

- **Below 20** (`MoodLowBelow`) he comes to you and fetches no bones: `coming-to-you.md`.

### Hungry

- Energy and mood go down **1.5x** as fast (`DropsFasterWhenHungry`) while his food is empty. If he gets hungry while the app is closed, only the time after that counts as hungry. Energy he gains is the same.

### Bond

- **+0.5** for each petting, meal, catch, bone taken and trick (`BondPerCare`), at most **7.5** a day (`BondMostPerDay`).
- A calendar day with none of these: the first is free (`BondFreeMissedDays`), each one after it **-2** (`BondLostPerMissedDay`). A day with care gives a free day again. A day counts as missed once it's over.
- **The higher it is, the sooner he fetches the next bone:** `bone-fetch.md`. From 50 he brings presents: `presents.md`.

### What counts as finished

- **Petting:** its end clip has played. **Meal:** the last bite, where the 6 h start too. A grab before that: it doesn't count.
- **Catch:** the ball is in his mouth. **Bone:** your click takes it. **Trick:** its clip has played (`tricks.md`).

## The page

- **Him on the beam:** always grown for now (`DaysToGrow` 0): 48 cm (`GrownHeightCm`), in the clothes he wears, "Grown up" / "here since 24 Dec". The date beside him is the day he came. The arm of the measuring post touches his back.
- **Meters:** ten slots, green above 50, orange from 20, red below (`EnergyHighAbove`, `EnergyLowBelow`); Bond is always blue. Tooltip and screen reader: "Food 60%". The percent is rounded down (Food up). Why: he then never shows 20% while he counts as below 20, and never 0% food before he's hungry.

| row | above 50 | 20 to 50 | below 20 |
|---|---|---|---|
| Food | "Hungry at 18:40" | same | same; "Hungry since 12:10" once it's empty, "Hungry" if he has never eaten |
| Energy | "Ready to play" | "Getting tired" | "Needs a nap"; "Asleep until 14:32" while he sleeps off a crash (rounded up to the minute) |
| Mood | what last cheered him up: "Petted at 14:20", "Played at", "Fed at", "Bone taken at" or "Did a trick at"; "Happy to be here" before the first one | "Wants attention" | "Misses you" |
| Bond | "Day 8 together", counted from the day he came | same | same |

- The energy sign in the scene shows the same energy.
- **Debug builds:** S in the open menu sets the next real state, saved like any other: all good → energy 19 → energy 0 → mood 10 → hungry → bond 60. The rest is all good each time; bond stays as it was until the last one, which also makes a present due (`presents.md`).

## How it's built

- `Meters` holds energy, mood and bond. `MeterTicker` calls `Meters.Step` every **1 s** (`MetersCheckInterval`); each step counts the time since the one before.
- More than **1 min** since the last step (`MetersAwayAfter`) counts as the app being closed. Why: the PC was asleep.
- Saved in `pet.json` (`PetMemory.Meters`, a `MeterMemory`) every **1 min** (`MetersSaveEvery`), after each care and when the app closes. `MeterTicker` also tries failed saves again (`docs/tech-decisions.md`, Saving safely).
- Bond is saved as it was at the last care, with that day; the missed days are taken off when it's read. Why: nothing has to run at midnight.
- `CareEffects` listens to `Stroking.Finished`, `Feeding.Finished`, `Fetch.Caught`, `BoneTrip.Taken`, `BoneTrip.SetOut` and `Performing.Finished`.
- `CurrentStats` puts together `DogStats`, everything the page shows. The page reads only this.
- A PC clock set back changes nothing.
- `StatsPose` picks his clip, `MeasuringPost` places the arm and the dates.
- The meters are `Scene/EnergyBar` blocks drawn by a second `SceneView` over the signs.
- **The puppy is kept but hidden.** With `DaysToGrow` above 0 he starts as one: 29 cm (`PuppyHeightCm`), his full size as a pale shape behind him, two dates, `puppy_idle_loop` or below 20 energy `puppy_tired_loop`, no clothes. `PuppyClips` adds those clips to the `ClipCatalog` in `Program.cs`, because `ronda_anim.json` is an export that is dropped in unchanged and doesn't have them. The dog on the desktop would still be grown.

## Not yet

- Growing up.
