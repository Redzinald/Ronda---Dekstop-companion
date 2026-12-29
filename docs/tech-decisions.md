# Ronda tech decisions (2026-11-30, updated 2026-12-22)

The stack and what every feature shares. Each feature's own implementation notes are in `docs/features/`.

## Decided

- **App stack: C# / .NET with Avalonia.** A cross-platform desktop UI framework (Windows, macOS, Linux): UI in XAML, logic in C#, drawn with Skia. Chosen because the pet window is the hardest part of a desktop pet. (Its transparent windows don't let clicks through on their own, checked 2026-12-01; see Pet window.)
- **AI: two modes, picked by the user.**
  - **No AI** (basic mode). Every core feature works without AI: timers, reminders, to-dos, idle → sleep, dragging, the gaming-time bark.
  - **Connect your AI.** The user links their own AI provider; the AI adds chat and personality on top.
  - No built-in free AI, and no app-owned API key shipped in the installer (anyone could extract it).
- **No server.** Everything runs on the user's PC in one process; AI requests go straight from the app to the user's own provider.
- **Solution layout (2026-12-01), no `Ronda.` prefix on projects, folders or namespaces:** `src/Core` (every decision; no Avalonia reference), `src/Platform.Windows` (OS calls), `src/App` (Avalonia; namespace `App`, `AssemblyName` = `Ronda` so it builds `Ronda.exe`), `tests/Tests` (xUnit); `src/AI` later. Solution file `Ronda.slnx`. Repo: github.com/Redzinald/Ronda---Dekstop-companion. Code rules: the `ronda-code-rules` skill.

## Considered and dropped

- Tauri 2 (needs Rust) · Electron (too heavy for an all-day startup app) · Wails v3 (Go; click-through is manual, newer project) · Flutter (no selective click-through) · Qt (macOS transparency issues, LGPL licensing) · Godot (menus and settings are clunky) · WPF (Windows only).
- A default free AI (local model or our own proxy server).

## Versions (checked 2026-12-01)

- .NET 11 SDK (11.0.100), target `net11.0`. .NET 11 (STS) and .NET 10 (LTS) are both supported until November 2028.
- Avalonia 12.2.0 (released 2026-11-23). Its `avalonia.app` / `avalonia.mvvm` templates default to `net11.0`; the MVVM template defaults to CommunityToolkit.Mvvm.
- NAudio 3.3.0 (checked 2026-12-06): `NAudio.Core` and `NAudio.WinMM` only (the `NAudio` meta-package also pulls in WinForms).
- CI: GitHub Actions on `windows-latest` with `actions/checkout@v7` and `actions/setup-dotnet@v6`; Release build and tests.

## Shared implementation notes

- **Pet window:** `WindowDecorations="None"` (Avalonia 12; `SystemDecorations` in 11), `TransparencyLevelHint="Transparent"`, `Background="{x:Null}"`, `Topmost="True"`, `ShowInTaskbar="False"`, `ShowActivated="False"`. It's wider than his picture, for the bowl (`features/feeding.md`), and taller, for hats (`features/clothes.md`).
- **Always on top, in a fixed order:** the trick sign at the bottom, then the pet, then the ball (so the ball in his mouth is never behind his head), then the menu (`App/Services/WindowLayer`).
  - Something outside Ronda can clear `WS_EX_TOPMOST` while Avalonia still says `Topmost` (seen 2026-12-22 with Apex Legends fullscreen on the other monitor: he sat behind a maximized VS Code, only the ball showing). Clearing it on one of Ronda's windows clears it on all three.
  - So every **1 s** (`AlwaysOnTopCheckInterval`) and whenever one of them is shown, `AlwaysOnTopWatcher` checks that all three are topmost and in that order (`EnumWindows`); if not, it puts each back with `SetWindowPos(HWND_TOPMOST)`, bottom first, without activating (`Platform.Windows/WindowsAlwaysOnTop`).
  - Putting back only the window that lost the flag raised him above the ball.
- **Click-through:** only his body and his clothes catch the mouse. Avalonia doesn't do this (the whole transparent window answers the hit-test), so every **30 ms** the app reads the cursor (`GetCursorPos`), asks Core whether it's on a solid pixel of his body (`Core/Pet/BodyShape`, made from the sprite's alpha) or he's being dragged, and sets `WS_EX_LAYERED` + `WS_EX_TRANSPARENT` when not (`Platform.Windows/WindowsClickThrough`, `App/Services/ClickThroughWatcher`, shared by every window, each with its own hit test). The window stays drawn with these flags. The shape follows the frame on screen (`SpriteLoader.ShapeOf`, built once per clip). Facing right, the image is mirrored (`ScaleTransform(-1, 1)`) and `BodyShape` mirrors its lookup.
- **Dependency injection:** `Program.cs` registers every service once in a `ServiceCollection` (singletons, `ValidateOnBuild` on; Windows services behind `OperatingSystem.IsWindows()`), passes the provider to `App`, and `App` resolves `PetWindow`, which gets its services through its constructor. Windows have no parameterless constructor, so Avalonia's AVLN3001 is suppressed in `App.csproj` (the XAML previewer can't preview them).
- **Smooth window movement (measured on a 144 Hz screen):** `DispatcherTimer` and `RequestAnimationFrame` only move a window about every 30 ms, unevenly, which made a fall look jerky. Waiting for each screen refresh with `DwmFlush` on a background thread, then moving the window on the UI thread, gives one move per refresh (~7 ms at 144 Hz): `IScreenRefresh` (Core/Interfaces), `DwmScreenRefresh` (Platform.Windows; sleeps 16 ms if `DwmFlush` fails), `RefreshLoop` (App/Services, transient: one loop per moving window). Movement is time-based, so it's the same speed at any refresh rate.
- **Sprites and the tick:** `DressedDogView` draws his frame and his clothes at 2x, nearest neighbour (`features/clothes.md`). `App/Services/SpriteLoader` cuts frames out of the strips and builds each frame's body shape.
  - `Core/Animation/ClipPlayer` decides the clip and frame. It holds each frame for as many ticks as the clip's fps asks (four at 8 fps, two at 16 fps, one at 32 fps), and `Tick()` says whether a new frame started. Blink and fidget countdowns count ticks, so they're in real time whatever the clip. The base clip switches at once; idle swaps in `idle_blink` or a weighted fidget only at the end of a cycle.
  - `ClipCatalog` reads each clip's frame count, moves and own `fps` (default `SpriteFacts.Fps`, 8) from `ronda_anim.json`. Blink and fidget timings and weights come from `RondaSettings` (defaults from `docs/clips/idle-and-walk.md`), not the JSON's `behavior` section.
  - `PaceFrame` (62.5 ms) is the time the rope pull, the snack head turn and the bitten window's gap are set in. Why: their speed must not change with the tick.
  - `App/Services/FrameTicker` runs the tick (`TickInterval`, 31.25 ms): a background thread waits on a high-resolution waitable timer (`WindowsPreciseTimer`, `IPreciseTimer`) until `Core/Animation/TickSchedule` says the next tick is due (start + n × 31.25 ms, so lateness never adds up; ticks missed during sleep are skipped), then ticks `ClipPlayer` on the UI thread at `Send` priority and, only when a new frame started, moves the window and swaps the picture. With `DispatcherTimer`, frames lasted 125–146 ms at random and walking looked shaky; now 124–126 ms (measured).
- **Tray:** Avalonia's `TrayIcon` with a menu: Settings, Mute sounds, Quit (and "Fetch a bone (debug)", "Bring a present (debug)", "Grab a window (debug)" and "Menu look (debug)" in Debug builds). Settings opens a small window (`Views/SettingsWindow`, `ViewModels/SettingsViewModel`) that holds the energy level for now; a change applies and is saved at once.
- **Start with Windows (built 2026-12-19):** `Core/Settings/StartWithWindows` keeps the Run key in step with `UserSettings.StartsWithWindows` (default on) through `IAutostart`. `Platform.Windows/RegistryAutostart` writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Ronda` = the running exe's path in quotes, or deletes it.
  - A Release build applies the setting at every start, so a fresh install starts with Windows and a moved exe gets its new path.
  - A Debug build writes the key only when the switch is flipped, so a dev build never adds itself to startup (flip it off when done testing).
  - If the user turns Ronda off in Task Manager's startup apps, Windows keeps that separately and the switch doesn't know.
  - macOS later: a LaunchAgent.
- **User data:** what the user chooses is in `Core/Settings/UserSettings` (energy level, volume, mute, quiet times, walks around, grabs windows, start with Windows), saved to `%APPDATA%\Ronda\settings.json` by `Core/Saving/JsonSettingsStore` (`ISettingsStore`). What Ronda remembers between runs is in `Core/Pet/PetMemory` (his last meal, his meters, his bones, what he owns and wears), saved to `%APPDATA%\Ronda\pet.json` by `JsonPetMemoryStore` (`IPetMemoryStore`). `RondaSettings` stays the fixed table of timings. To-dos: suggested `%APPDATA%\Ronda\*.json` (not decided).
- **Saving safely:** both stores are a `Core/Saving/SavedFile`; `Program.cs` gives them the folder (`SaveFolder`).
  - Each file is read once, at the start; after that what's in memory counts, so a locked file is never taken for an empty one.
  - A save writes `pet.json.new`, renames the last one to `pet.json.previous` and puts the new one in its place. Why: a PC that shuts down mid-write would lose his clothes and bones.
  - A save that fails (file locked, disk full) is tried again every **1 s** (`MetersCheckInterval`, `MeterTicker`), with the next change and when the app closes.
  - Unreadable (cut off, or a name only a newer build knows): kept as `pet.json.unreadable-1`, `-2`…, never overwritten.
  - Missing or unreadable: he goes on from `pet.json.previous`; without a readable one, from the defaults. To start over on purpose, delete both.
  - Locked at the start: he waits up to **5 s** (`SaveFileWaitAtStart`). Still locked: he starts from the save before, or the defaults, and that file isn't saved until the next start. Why: anything saved then would replace what couldn't be read.
- **One Ronda at a time:** `Core/Startup/RunningCopy` holds a named mutex. A second start exits at once, before it reads or writes anything; Windows frees the mutex when the first closes or crashes.
  - `Ronda.exe --second-copy` starts next to it, for on-screen checks. That copy reads the save files but never writes them. Why: two copies would overwrite each other's bones and clothes.
- **Idle time (built 2026-12-23):** `IIdleMonitor`, on Windows `GetLastInputInfo` against `GetTickCount` (`features/rest.md`).
- **Game detection for the gaming bark (not built):** the foreground window's process.
- **AI code (not built):** one interface for every provider (e.g. `IChatClient` from Microsoft.Extensions.AI). "No AI" means no client is registered.
- **"Connect your AI" options to choose from:** Sign in with OpenRouter (OAuth PKCE; the app gets an API key tied to the user's own account, with access to many models), or paste an API key (OpenAI, Anthropic, Gemini). Keys go in the OS credential store, never a config file.

## Open questions

- Platform at launch: Windows only, or Windows + macOS.
- Which providers the "Connect your AI" screen offers.
