# Hidden in fullscreen

He hides while a fullscreen game or video is on top of his monitor: a fullscreen app that's playing sound. Code: `Core/Hiding/` (`FullscreenHiding`, `FullscreenFinder`, `ScreenWindow`), `Platform.Windows/WindowsForegroundApp`, `App/Services/FullscreenWatcher`.

## How he behaves

- **Hidden** while his frame's centre is on a monitor whose top window is fullscreen and playing sound. Always; no setting.
- **Fullscreen with no sound doesn't count:** a browser, an editor or any other app in F11 with nothing playing; he stays.
  - Why sound: Chrome in F11 and a fullscreen YouTube video are the same window; sound is what tells them apart, and games always play it.
- **Gone quiet:** a fullscreen app still counts for **5 s** (`FullscreenSilenceGrace`) after its sound stops, so a gap between videos doesn't pop him out; a longer pause brings him back.
- **On top** means the top window on that monitor. A game still running behind a browser or an editor on the same monitor doesn't count, so he stays. A game on one monitor while you work on the other still does.
- **Each monitor counts on its own:** a game on one and a fullscreen video on the other hide him on both.
- **On another monitor** he stays. Neither he nor the ball goes onto a fullscreen monitor by himself (it counts as no monitor there, so he stops short at the edge). Dragged or carried there, he or the ball hides. The ball follows the same rule on its own (its centre).
- **Checked** every **1 s** (`FullscreenCheckInterval`); he comes back within a second after it.
- Hiding closes his menu at once, without the pop-out. He isn't hidden while held.
- Everything else goes on out of sight (a walk or a meal), so he may come back somewhere else.
- **Sounds:** Quiet in fullscreen games applies wherever he is, hidden or not; sound isn't tied to a monitor (`sound.md`).
- **Limits:** sound counts per program, so music or a video in another Chrome window hides him behind Chrome in F11. A muted video, a silent game or a slideshow without sound doesn't hide him.

## How it's built

- **`IForegroundApp` only gathers facts:** `Monitors`, `WindowsFrontToBack` and `IsPlayingSound(processId)`.
- **`WindowsForegroundApp`:**
  - Monitors from `EnumDisplayMonitors`; windows front to back from `EnumWindows`. It leaves out hidden, minimized and cloaked windows, the desktop (`Progman`/`WorkerW`, which spans every monitor), tool windows, click-through windows (overlays such as a game overlay) and Ronda's own. For each window: its rectangle, always-on-top (`WS_EX_TOPMOST`), maximized (`IsZoomed`), whether it has a title bar or resize border (`WS_CAPTION`, `WS_THICKFRAME`) and its process.
  - A Store app's frame (`ApplicationFrameWindow`) belongs to ApplicationFrameHost; it uses the process of its content (`Windows.UI.Core.CoreWindow`), the one that plays the sound.
  - `IsPlayingSound`: an active audio session (`NAudio.Wasapi`) on any output device from that process or another process of the same program (same exe path: Chrome and Edge play sound from a separate process). System sounds are left out.
- **`FullscreenFinder.Find` decides**, per monitor, from the first window in that order that overlaps it:
  - it covers the whole monitor and isn't maximized with a frame (`HasFrame`): fullscreen, if its app is playing sound or was within `FullscreenSilenceGrace`;
  - an ordinary window: not fullscreen;
  - always-on-top without covering it (the taskbar, a small always-on-top player): looked past.
  - No window covering the monitor (say the game is minimized): not fullscreen.
  - It asks about sound only for apps covering a monitor (none when nothing's fullscreen), and forgets when it last heard an app once that app stops covering one.
- **Why maximized windows don't count:** on a monitor without a taskbar, or with an auto-hiding one, a maximized window covers the whole monitor, and he'd vanish whenever you maximize a browser. Real fullscreen (games, F11, a video's fullscreen button) has no frame.
  - Why the frame and not just maximized: Chrome that goes fullscreen from a maximized window still says it's maximized, but drops its frame.
- **Why not the foreground window or the shell's state:** the foreground window can be on the other monitor (that hid him on the wrong one), and the shell's `SHQueryUserNotificationState` says "busy" as long as a fullscreen game runs, even behind other windows (measured with Apex Legends), which hid him behind Chrome or VS Code.
- **`FullscreenHiding`:** `Check(centre)` hides him while his frame's centre is on such a monitor and he isn't held. `Covers(point)` answers the same for the ball's centre (`BallWindow` asks on every moving frame and when the check changes). `WithoutFullscreen(workAreas)` leaves those monitors out of the work areas wandering, fetching and the ball get.
- `Changed` fires when he hides or shows or the monitors change; hiding calls `PetMenu.CloseAtOnce` (pop progress 0, so the menu window hides on its next frame).
- `FullscreenWatcher` checks every `FullscreenCheckInterval` (`DispatcherTimer`) and hides or shows the pet window. The pet window has `ShowActivated="False"`, so coming back never takes focus from the app you're in.
- **Coming back doesn't drop him again:** Avalonia raises `Opened` on every `Show()`, so the drop he does when Ronda starts is a one-time handler (`PetWindow.DropOnFirstOpen`), and `GrabAndDrop.Drop` does nothing unless he can fall (idle or held). Otherwise a walk or a fetch cut by hiding left him in `fall_loop` for good.
- Quiet times (`sound.md`) uses the same `FullscreenFinder`.
- Measured 2026-12-22 with Apex Legends in front: the right monitor found, windows about 0.2 ms a check; the sound check about 6 ms (the first one about 140 ms, loading Windows' audio), only while something covers a monitor.
