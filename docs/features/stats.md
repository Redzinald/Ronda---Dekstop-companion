# Stats

His four meters (Food, Energy, Mood, Bond) and the menu's Stats tab that shows them. How it looks: `docs/menu/LOOK_SPEC.md`. Code: `Core/Stats/`, `App/ViewModels/Stats/`, `App/Views/MenuPages/StatsPage`. All numbers: the user, 2026-12-24.

## The meters

All go from 0 to 100.

- **First run:** energy 100, mood 70, bond 0 (`EnergyAtFirst`, `MoodAtFirst`, `BondAtFirst`), and he came today.

### Food

- 100 after a meal, empty **8 h** later (`FoodEmptyAfter`).
- `FoodUsedByCare`: a ball he catches **-1**, a finished trick **-1**, nothing else. Each 1 makes him hungry 4.8 min sooner.
- It doesn't bring the next meal forward: Feed stays off until 6 h after the last one (`MealEvery`, `feeding.md`).
- A snack: **+10** (`FoodFromSnack`), never past 100; the next meal doesn't move (`snacks.md`).

### Energy

| when | change | setting |
|---|---|---|
| awake, and you used the PC in the last 3 min (`PcInUseWithin`) | -0.2 a minute | `EnergyPerMinuteWhilePcInUse` |
| walking around by himself, on top of that | -0.2 a minute | `EnergyPerMinuteWalking` |
| tugging the rope, on top of that | -30 a minute (0.5 a second) | `EnergyPerMinuteTugging` |
| playing with the squeaky duck (`duck.md`), on top of that | -6 a minute (3 in 30 s) | `EnergyPerMinuteWithDuck` |
| asleep, or the app is closed | +3.3 a minute, 30 min from 0 to 100 | `EnergyPerMinuteAsleep` |
| hidden by a fullscreen app | +0.5 a minute | `EnergyPerMinuteHidden` |
| a ball he catches | -2 | `EnergyFromCare` |
| a finished meal | +10 | `EnergyFromCare` |
| a finished trick | Give paw -1, Spin -2, Roll over -5, High five -1, Backflip -5, Kiss -5 | `EnergyFromTrick` |
| a trick he failed to learn, after its sign | the same as that trick | `EnergyFromTrick` |
| a bone trip, as he sets out | -0.5 | `EnergyPerBoneTrip` |

- Lying awake counts as awake.

### Tired and crashed

- **Below 20** (`EnergyLowBelow`) he is tired, from **0** until **50** (`CrashSleepsUntil`) he has crashed. What he does then: `rest.md`.

### Mood

- Drops 100 in **5.5 h** (`MoodEmptyAfter`), also hidden or with the app closed, but not while he sleeps with the app open.
- `MoodFromCare`: a finished petting (menu or cursor) **+25**, a finished meal **+30**, a ball he catches **+10**, a bone you take **+3**, a finished trick **+8**.
- **A snack** (`snacks.md`): after a trick **+12** (`MoodFromTreat`), weakened like that trick; without one **+5** (`MoodFromSnack`), half for each one before it within 30 min. No bond, no energy.
- **The same thing again within 30 min** (`RepeatsWithin`, counted from the last time) gives less each time (`MoodKeptOnRepeat`): petting and tricks **half** of the time before, each trick on its own; a catch **a fifth less**, so a ball session gives at most +50. Meals and bones never weaken. Saved, so a restart doesn't reset it. Why: four pettings in a row filled his mood.
- **A late meal:** **+15** (`MoodFromLateMeal`) once he has been hungry for more than **1 h** (`MealIsLateAfter`) of you using the PC. A snack ends the wait: it starts again when he's next hungry. Why only that time: he often gets hungry at night, and breakfast would always be late.
- **You're back** after **6 h** or more without input (`MissesYouAfter`; the app closed and the PC asleep count too): **+40** (`MoodFromSeeingYouAgain`). A greeting animation comes later.
- **A good sleep:** **+10** (`MoodFromGoodSleep`) when the Rest button's nap ends by itself (`rest.md`).
- **Above 70** (`MoodHighAbove`) he is happy: 1.5x bond, and happy fidgets among the others (`HappyFidgetWeights`: `happy_bow`, `happy_feet`, `happy_spin`, 1 each; not while tired).
- It decides how often he brings bones: `bone-fetch.md`.

- **Below 20** (`MoodLowBelow`) he comes to you and fetches no bones: `coming-to-you.md`.

### Too hungry and hungry

- **Below 20** (`FoodLowBelow`, `Meters.IsTooHungryToPlay`) he won't play, do or learn tricks, fetch bones or grab windows (`Meters.WantsToPlay`), the same as when he's tired. It uses the whole percent the page shows. A meal ends it, or enough snacks.
- **At 0** he is hungry: he brings his bowl (`bowl-fetch.md`) and tires faster. A new dog is at 0 until his first meal.
- Energy and mood go down **1.5x** as fast (`DropsFasterWhenHungry`) while his food is empty. If he gets hungry while the app is closed, only the time after that counts as hungry. Energy he gains is the same.

### Bond

- **+0.9** (`BondPerCare`) for the day's **first** petting, meal, catch, bone taken and trick, **1.5x** while he is happy (`BondGrowsFasterWhenHappy`), at most **3.5** a day (`BondMostPerDay`). So 4 of the 5 reach it, and 100 takes about a month. Why: 15 quick pettings gave a whole day's bond.
- **A missed day** is one you used the PC with him there and did none of these. The first is free (`BondFreeMissedDays`), each one after it **-2** (`BondLostPerMissedDay`). A day with care gives a free day again. It counts once you use the PC on a later day. Why: holidays cost nothing.
- **The higher it is, the sooner he fetches the next bone:** `bone-fetch.md`. With Mood and Food it also raises his chance to learn a trick: `tricks.md`. At 20, 50, 75 and 100 he brings a present: `presents.md`.

### What counts as finished

- **Petting:** its end clip has played. **Meal:** the last bite, where the 6 h and the 8 h start too. A grab before that: it doesn't count.
- **Catch:** the ball is in his mouth. **Bone:** your click takes it. **Trick:** its clip has played, and the sign is over if he just learned it. A failed one never counts: it only costs energy (`tricks.md`).

## The page

- **Him on the beam:** always grown for now (`DaysToGrow` 0): 48 cm (`GrownHeightCm`), in the clothes he wears, "Grown up" / "here since 24 Dec". The date beside him is the day he came. The arm of the measuring post touches his back.
- **Meters:** ten slots, green above 50, orange from 20, red below (`EnergyHighAbove`, `EnergyLowBelow`); Bond is always blue. Tooltip and screen reader: the percent, what raises it and what happens when it's low ("Mood 10%. He misses you and brings no bones. Pet him, play or do tricks."). The percent is rounded down (Food up). Why: he then never shows 20% while he counts as below 20, and never 0% food before he's hungry.

| row | above 50 | 20 to 50 | below 20 |
|---|---|---|---|
| Food | "Hungry at 18:40" | same | "Too hungry to play"; "Hungry since 12:10" once it's empty, "Hungry" if he has never eaten |
| Energy | "Ready to play" | "Getting tired" | "Needs a nap"; "Asleep until 14:32" while he sleeps off a crash (rounded up to the minute) |
| Mood | what last cheered him up: "Petted at 14:20", "Played at", "Fed at", "Bone taken at" or "Did a trick at"; "Happy to be here" before the first one | "Wants attention" | "Misses you" |
| Bond | "Day 8 together", counted from the day he came | same | same |

- The energy sign in the scene shows the same energy.
- **Debug builds:** S in the open menu sets the next real state, saved like any other: all good → energy 19 → energy 0 → mood 10 → hungry → bond 60. The rest is all good each time; bond stays as it was until the last one, which also makes the presents up to it due again (`presents.md`).

## How it's built

- `Meters` holds energy, mood and bond. `MeterTicker` calls `Meters.Step` every **1 s** (`MetersCheckInterval`); each step counts the time since the one before.
- More than **1 min** since the last step (`MetersAwayAfter`) counts as the app being closed. Why: the PC was asleep.
- Saved in `pet.json` (`PetMemory.Meters`, a `MeterMemory`) every **1 min** (`MetersSaveEvery`), after each care and when the app closes. `MeterTicker` also tries failed saves again (`docs/tech-decisions.md`, Saving safely).
- Bond is saved as it was at the last care, with that day and the missed days since; those are taken off when it's read. `LastUsedAt`, the last input he saw, finds both the missed days and your return.
- `CareEffects` listens to `Stroking.Finished`, `Feeding.Finished`, `Fetch.Caught`, `BoneTrip.Taken`, `BoneTrip.SetOut`, `Performing.Finished` and `Snacking.Eaten`.
- `CurrentStats` puts together `DogStats`, everything the page shows. The page reads only this.
- A PC clock set back changes nothing.
- `StatsPose` picks his clip, `MeasuringPost` places the arm and the dates.
- The meters are `Scene/EnergyBar` blocks drawn by a second `SceneView` over the signs.
- **The puppy is kept but hidden.** With `DaysToGrow` above 0 he starts as one: 29 cm (`PuppyHeightCm`), his full size as a pale shape behind him, two dates, `puppy_idle_loop` or below 20 energy `puppy_tired_loop`, no clothes. `PuppyClips` adds those clips to the `ClipCatalog` in `Program.cs`, because `ronda_anim.json` is an export that is dropped in unchanged and doesn't have them. The dog on the desktop would still be grown.

## Not yet

- Growing up.
- A greeting animation and what a bond unlocks: `docs/balance.md`.
