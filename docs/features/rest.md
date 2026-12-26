# Resting and sleeping

The menu's Rest button, lying down and falling asleep by himself when nobody uses the PC, and being tired and crashing when his energy runs out. Code: `Core/Rest/Resting`, `Core/Rest/Tiredness`, `Core/Interfaces/IIdleMonitor`, `Platform.Windows/WindowsIdleMonitor`. Clips: `docs/clips/rest.md`.

## How he behaves

- **States:** `Resting` (lying awake; the state map's "bored") → `Sleeping` (from `doze_off`'s first frame) → idle as the last frame of `get_up` or `wake_up` starts. Meanwhile he doesn't wander, eat, fetch or get petted; what you ask for starts once he's up.
- **Starting:** only from idle, at the end of the current idle cycle or fidget (`look_back` first if he was looking at you), where he stands, facing the way he faces.

### "Rest" in the menu

- Closes the menu. `lie_down` → `rest_loop` until he's been lying **1 min** (`AsleepAfterLyingFor`) → `doze_off` → asleep until his energy is **100**, at least **5 min** (`NapAtLeast`) → `wake_up`. From 0 energy that is 30 min. Ending by itself, it cheers him up (`stats.md`).
- Using the mouse and keyboard doesn't wake him: you asked him to rest while you work.
- Nap over but nobody at the PC (no input for `BoredAfter`): he sleeps on until there's input. Why: he'd only get up and lie down again.
- If he's busy (walking, eating, fetching), he lies down once he's idle. Ignored while he's held or falls; a grab forgets it.

### By himself

- **3 min** without mouse or keyboard input (`BoredAfter`): `lie_down`, then `rest_loop`. After **1 min** of lying (`AsleepAfterLyingFor`, the same for both kinds, from `lie_down`'s first frame, checked as each `rest_loop` ends): `doze_off`, asleep. Not while the menu is open.
- **Any input** gets him up: `get_up` while awake, `wake_up` while asleep. No time limit on this sleep.

### Tired: energy below 20

- **He won't play:** the Play ball tile is greyed out, tooltip "Too tired to play". He ignores a ball you throw or hold. A fetch he started before he got tired he finishes, and he still chases the ball if you throw it again before he has it.
- **No bone trips.** One that came due meanwhile starts once he's at 20 again.
- **Walks like "Very low"** (`TiredWalksLike`), whatever the setting. Every **3rd** walk (`TiredLiesDownEveryWalks`) he lies down instead: `lie_down` → `rest_loop` for **30–60 s** (`TiredLiesForMin`, `TiredLiesForMax`) → `get_up`. A click gets him up sooner. Nobody at the PC by then: he stays down and falls asleep as below. Walks around off: no walks, so no lying down either.
- **Yawns:** every **2nd** fidget is `yawn` (`TiredYawnEveryFidgets`), the others never are.

### The crash: energy 0

- He finishes what he's doing (a walk, a meal, a fetch; with a bone, once you take it), also with the menu open. After a trick he also waits while its snack offer is open or a snack is asked (`snacks.md`). Then `lie_down` → `doze_off`, with no lying awake between. Already lying awake: `doze_off` as soon as the clip ends.
- He sleeps until his energy is **50** (`CrashSleepsUntil`): 15 min at +3.3 a minute (longer if a fullscreen app hides him, that gives only 0.5).
- **Nothing wakes him:** no input, click, cursor or button. A click still opens the menu; all the Care buttons are greyed out and Stats says "Asleep until 14:32".
- **Dragged:** he hangs and falls as usual, then lies down and sleeps on.
- **App closed:** the crash is saved. Started again before he's at 50, he lands, lies down and sleeps on.
- At 50 with nobody at the PC he sleeps on until there's input, like after a nap.

### Waking and getting up

- **A click** wakes him from either kind; the menu opens at once, and he looks at you when he's up. A menu button pressed meanwhile starts then too.
- **A grab** stops everything at once (`pick_up`).
- Otherwise he finishes the clip or loop he's in first (up to 4.5 s for `lie_down`, 3 s for a loop). Why: the clips only join there.
- Clicked before `lie_down` has started: he just stays up.

### Asleep

- After each sleep loop, **15%** of the time (`DreamChance`) one dream plays in place of the next loop, never two in a row.
- **Z's:** `SleepWithZzz` (true) picks `sleep_loop_zzz` / `sleep_dream_zzz`, otherwise the plain ones, never mixed. They're drawn in the strips: don't add the menu package's `zzz.png`.
- Silent, no snoring. Cues: `sound.md`.

## How it's built

- `Resting.Step` runs each frame in `Core/Pet/FrameSteps`, starts and wakes him; `ClipPlayer.FrameStarted` picks what follows as each clip's last frame starts, like `Stroking`.
- `RestKind` is why he lies down: the button's nap, until there's input, a tired break, or the crash. `Resting` runs all four.
- `Meters.IsTired` and `Meters.IsCrashed` (saved in `pet.json`) are the only places that decide it; `Wandering`, `BallPlay`, `Fetch`, `ThrowWait` and `BoneTrip` ask them.
- `Tiredness` starts the crash. Its `Step` runs after `BoneTrip` and before `Wandering`. Why: landing with a bone he is idle for one frame, and the bone goes first.
- The frame ticker starts with the first drop, not before. Why: a crash saved from last time would make him lie down in mid-air.
- "Any input" is `IIdleMonitor.IdleFor` dropping below `BoredAfter`: it only grows without input, so nothing has to be remembered.
- `WindowsIdleMonitor` reads `GetLastInputInfo` and compares it with Windows' own `GetTickCount`. Why not `Environment.TickCount`: since .NET 11 it leaves out the time the PC slept. A game controller doesn't count as input there.
