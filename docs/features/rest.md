# Resting and sleeping

The menu's Rest button, and lying down and falling asleep by himself when nobody uses the PC. Code: `Core/Rest/Resting`, `Core/Interfaces/IIdleMonitor`, `Platform.Windows/WindowsIdleMonitor`. Clips: `docs/sprite-spec.md`, Resting and sleeping.

## How he behaves

- **States:** `Resting` (lying awake; the state map's "bored") → `Sleeping` (from `doze_off`'s first frame) → idle as the last frame of `get_up` or `wake_up` starts. Meanwhile he doesn't wander, eat, fetch or get petted; what you ask for starts once he's up.
- **Starting:** only from idle, at the end of the current idle cycle or fidget (`look_back` first if he was looking at you), where he stands, facing the way he faces.

### "Rest" in the menu

- Closes the menu. `lie_down` → `rest_loop` until he's been lying **1 min** (`AsleepAfterLyingFor`) → `doze_off` → asleep for **10 min** (`NapFor`) → `wake_up`.
- Using the mouse and keyboard doesn't wake him: you asked him to rest while you work.
- Nap over but nobody at the PC (no input for `BoredAfter`): he sleeps on until there's input. Why: he'd only get up and lie down again.
- If he's busy (walking, eating, fetching), he lies down once he's idle. Ignored while he's held or falls; a grab forgets it.

### By himself

- **3 min** without mouse or keyboard input (`BoredAfter`): `lie_down`, then `rest_loop`. After **1 min** of lying (`AsleepAfterLyingFor`, the same for both kinds, from `lie_down`'s first frame, checked as each `rest_loop` ends): `doze_off`, asleep. Not while the menu is open.
- **Any input** gets him up: `get_up` while awake, `wake_up` while asleep. No time limit on this sleep.

### Waking and getting up

- **A click** wakes him from either kind; the menu opens at once, and he looks at you when he's up. A menu button pressed meanwhile starts then too.
- **A grab** stops everything at once (`pick_up`).
- Otherwise he finishes the clip or loop he's in first (up to 4.5 s for `lie_down`, 3 s for a loop). Why: the clips only join there.
- Clicked before `lie_down` has started: he just stays up.

### Asleep

- After each sleep loop, **15%** of the time (`DreamChance`) one dream plays in place of the next loop, never two in a row.
- **Z's:** `SleepWithZzz` (true) picks `sleep_loop_zzz` / `sleep_dream_zzz`, otherwise the plain ones, never mixed. They're drawn in the strips: don't add the menu package's `zzz.png`.
- Silent, no snoring. Cues: `sound.md`.

### Not built

- Energy: how fast he gets sleepy, +8 a minute while resting, and the tired crash.

## How it's built

- `Resting.Step` runs each frame in `PetWindow.NextFrame`, starts and wakes him; `ClipPlayer.FrameStarted` picks what follows as each clip's last frame starts, like `Stroking`.
- "Any input" is `IIdleMonitor.IdleFor` dropping below `BoredAfter`: it only grows without input, so nothing has to be remembered.
- `WindowsIdleMonitor` reads `GetLastInputInfo`. A game controller doesn't count as input there.
