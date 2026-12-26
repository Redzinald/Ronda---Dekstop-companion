# Grabbing a window

Full of energy and left alone, he bites one of your windows and walks off with it, or pulls it backwards. Code: `Core/WindowGrab/`, `Core/Interfaces/IAppWindows`, `Platform.Windows/WindowsAppWindows`. Clips, and where the window goes on each frame: `docs/clips/window-grab.md`.

## How he behaves

- **When:** his energy is **80** or more (`WindowGrabEnergyFrom`), nobody clicked, petted, fed or played with him for **10 min** (`WindowGrabAfter`), someone is at the PC (no input for less than `BoredAfter`), and he's free as for a bone (`bone-fetch.md`). Then at most once every **30 min** (`WindowGrabEvery`). Both waits count from the start of the app and aren't saved.
  - Why 80 and not 100: energy drops all the time you use the PC, so he'd almost never be at 100 with you there.
  - No window he can take: he looks again after **1 min** (`WindowLookAgainAfter`). Why: listing every window each frame is wasteful.
- **Which window:** the one with the nearest corner he can bite, wholly inside his monitor's usable area, at least **50 sprite px** each way (`WindowSmallestSide`; apps have tiny invisible ones), with room to walk.
  - Never the foreground window, or a maximized, fullscreen, minimized, topmost or admin one.
  - Never a corner under another window. Why: he'd seem to bite the one in front.
- **Which way:** half the time he walks off with it, otherwise he pulls it backwards (`WindowWalkOffChance`); no room for the one he picked: the other. Low windows (bottom edge below row 66): always backwards, by the side.
- **Off he goes:** `start_walk` → `walk_loop` × n → `stop_walk` to the corner (none if he's there already) → `window_spot` → the bite clip nearest in height.
  - Walking off: `window_heave` → `window_walk_start` → loops × **2–5** (`WindowWalkLoopsMin`, `WindowWalkLoopsMax`) → `window_walk_stop`.
  - Backwards: `window_back_start` → loops × **3–8** (`WindowBackLoopsMin`, `WindowBackLoopsMax`) → `window_back_stop`.
  - Fewer loops if there's less room. Then `window_hold_loop`, half the time `window_shake` (`WindowShakeChance`), `window_let_go`, idle.
- **The window stays on his monitor and above the taskbar.**
- **He lets go at once** (`window_let_go`) when you move, resize, close, minimize, maximize or focus that window, click him, open his menu or turn the switch off, when a fullscreen app hides him, or when Windows refuses the move. In the air, he comes down while he lets go. Still on his way there: he stops at the next clean step.
- **Grabbed:** the window stays where it is.
- **Options, "Grabs windows"** (`UserSettings.GrabsWindows`, on by default). It doesn't depend on "Walks around", like the bone trips.
- **Debug builds:** the tray's "Grab a window (debug)" sends him without the wait (`WindowTrip.SendNow`), once he's idle. Nothing happens if there's no window he can take.

## How it's built

- **State:** `GrabbingWindow`, from the first step until the last frame of `window_let_go`. `WindowTrip.Step` runs after `BowlTrip` and before `Tiredness`.
- `WindowGrabPlanner` picks the window, the bite and where he stands. The walk there is stretched × 0.75–1.35 (`WindowWalkStretchMin`, `WindowWalkStretchMax`) to end on the spot; what's left fades after the bite (`WindowGapKeptPerFrame`).
- `WindowInTeeth` moves the window with `teethX`/`teethY`. After pulling backwards he keeps the edge he bit while he holds and shakes it. Why: changing to the other edge would make the window jump by its width.
- **Did you take it?** Every frame its place is compared with his last **16** moves (`WindowMayLagMoves`), give or take **3** real px (`WindowTakenPast`). Why: the moves are asynchronous, so a slow app is a little behind, and apps that don't know the screen scale round their place.
- `WindowsAppWindows`: edges from `DWMWA_EXTENDED_FRAME_BOUNDS` (without the invisible border), moved by `SetWindowPos` without resizing, raising or focusing it. A process it can't look into counts as admin.
