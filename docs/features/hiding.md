# Hidden in fullscreen

He hides while a fullscreen app (a game, a fullscreen video, a presentation) is on top of his monitor. Code: `Core/Hiding/` (`FullscreenHiding`, `FullscreenFinder`, `ScreenWindow`), `Platform.Windows/WindowsForegroundApp`, `App/Services/FullscreenWatcher`.

## How he behaves

- **Hidden** while his frame's centre is on a monitor with a fullscreen app on top. Always; no setting.
- **On top** means the top window on that monitor. A game still running behind a browser or an editor on the same monitor doesn't count, so he stays. A game on one monitor while you work on the other still does.
- **Each monitor counts on its own:** a game on one and a fullscreen video on the other hide him on both.
- **On another monitor** he stays. Neither he nor the ball goes onto a fullscreen monitor by himself (it counts as no monitor there, so he stops short at the edge). Dragged or carried there, he or the ball hides. The ball follows the same rule on its own (its centre).
- **Checked** every **1 s** (`FullscreenCheckInterval`); he comes back within a second after it.
- Hiding closes his menu at once, without the pop-out. He isn't hidden while held.
- Everything else goes on out of sight (a walk or a meal), so he may come back somewhere else.
- **Sounds:** Quiet in fullscreen games applies wherever he is, hidden or not; sound isn't tied to a monitor (`sound.md`).

## How it's built

- `IForegroundApp.FullscreenMonitors` gives every monitor with a fullscreen app on top. Quiet times only asks whether there's any.
- **`WindowsForegroundApp` only gathers facts:** the monitors (`EnumDisplayMonitors`) and the windows front to back (`EnumWindows`). It leaves out hidden, minimized and cloaked windows, the desktop (`Progman`/`WorkerW`, which spans every monitor), tool windows, click-through windows (overlays such as a game overlay) and Ronda's own. For each window: its rectangle, always-on-top (`WS_EX_TOPMOST`) and maximized (`IsZoomed`).
- **`FullscreenFinder.Find` decides**, per monitor, from the first window in that order that overlaps it:
  - it covers the whole monitor and isn't maximized: fullscreen;
  - an ordinary window: not fullscreen;
  - always-on-top without covering it (the taskbar, a small always-on-top player): looked past.
  - No window covering the monitor (say the game is minimized): not fullscreen.
- **Why maximized windows don't count:** on a monitor without a taskbar, or with an auto-hiding one, a maximized window covers the whole monitor, and he'd vanish whenever you maximize a browser. Real fullscreen (games, F11, a video's fullscreen button) isn't a maximized window.
- **Why not the foreground window or the shell's state:** the foreground window can be on the other monitor (that hid him on the wrong one), and the shell's `SHQueryUserNotificationState` says "busy" as long as a fullscreen game runs, even behind other windows (measured with Apex Legends), which hid him behind Chrome or VS Code.
- **`FullscreenHiding`:** `Check(centre)` hides him while his frame's centre is on such a monitor and he isn't held. `Covers(point)` answers the same for the ball's centre (`BallWindow` asks on every moving frame and when the check changes). `WithoutFullscreen(workAreas)` leaves those monitors out of the work areas wandering, fetching and the ball get.
- `Changed` fires when he hides or shows or the monitors change; hiding calls `PetMenu.CloseAtOnce` (pop progress 0, so the menu window hides on its next frame).
- `FullscreenWatcher` checks every `FullscreenCheckInterval` (`DispatcherTimer`) and hides or shows the pet window. The pet window has `ShowActivated="False"`, so coming back never takes focus from the app you're in.
- Measured 2026-12-22 with Apex Legends in front: the right monitor found, about 0.2 ms a check.
