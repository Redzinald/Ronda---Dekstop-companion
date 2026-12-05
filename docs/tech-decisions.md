# Ronda tech decisions (2026-11-30, updated 2026-12-01)

## Decided
- **App stack: C# / .NET with Avalonia.** Avalonia is a cross-platform desktop UI framework (Windows, macOS, Linux): UI in XAML, logic in C#, drawn with Skia. Chosen because the pet window is the hardest part of a desktop pet, and Avalonia's transparent windows were expected to let clicks on empty areas pass through out of the box. Checked 2026-12-01 on Windows 11: they don't (the whole window answers the hit-test as its own), so click-through is done with Windows window flags; see "Pet window" below.
- **AI: two modes, picked by the user.**
  - **No AI** (basic mode). Every core feature works without AI: timers, reminders, to-dos, idle → sleep, dragging, the gaming-time bark.
  - **Connect your AI.** The user links their own AI provider; the AI adds chat and personality on top of the core features.
  - No built-in free AI, and no app-owned API key shipped in the installer (anyone could extract it).
- **No server.** Everything runs on the user's PC in one process; AI requests go straight from the app to the user's own provider.
- **Solution layout (2026-12-01), no `Ronda.` prefix on projects, folders or namespaces:** `src/Core` (state machine, timers, to-dos; no Avalonia reference), `src/Platform.Windows` (OS calls), `src/App` (Avalonia; namespace `App`, `AssemblyName` = `Ronda` so it builds `Ronda.exe`), `tests/Tests` (xUnit); `src/AI` later. Solution file `Ronda.slnx`. Repo: github.com/Redzinald/Ronda---Dekstop-companion. Code rules: the `ronda-code-rules` skill (`.claude/skills/ronda-code-rules/SKILL.md`).

## Considered and dropped
- Tauri 2 (needs Rust) · Electron (too heavy for an all-day startup app) · Wails v3 (Go; click-through is manual, newer project) · Flutter (no selective click-through) · Qt (macOS transparency issues, LGPL licensing) · Godot (menus and settings are clunky) · WPF (Windows only).
- A default free AI (local model or our own proxy server).

## Versions (checked 2026-12-01)
- .NET 11 SDK (11.0.100), target `net11.0`. .NET 11 (STS) and .NET 10 (LTS) are both supported until November 2028.
- Avalonia 12.2.0 (released 2026-11-23). Its `avalonia.app` / `avalonia.mvvm` templates default to `net11.0` and the MVVM template defaults to CommunityToolkit.Mvvm.
- CI: GitHub Actions on `windows-latest` with `actions/checkout@v7` and `actions/setup-dotnet@v6`.

## Implementation notes (from discussion, not final)
- **Pet window:** `WindowDecorations="None"` (Avalonia 12 name; it was `SystemDecorations` in Avalonia 11), `TransparencyLevelHint="Transparent"`, `Background="{x:Null}"`, `Topmost="True"`, `ShowInTaskbar="False"`. Clicks on empty areas go through to the apps underneath; only Ronda's body catches the mouse. Avalonia doesn't do this by itself, so (built 2026-12-01): every 30 ms the app reads the cursor position (`GetCursorPos`), asks Core whether it's on a solid pixel of his body (`Core/Pet/BodyShape`, made from the sprite's alpha) or he's being dragged, and sets `WS_EX_LAYERED` + `WS_EX_TRANSPARENT` on the window when it isn't (`Platform.Windows/WindowsClickThrough`, watched by `App/Services/ClickThroughWatcher`). Tested: the window stays drawn with these flags, and clicks pass through while `WS_EX_TRANSPARENT` is set. The shape is frame 0 of `idle_loop` for now; it has to follow the shown frame once animation exists. When he faces right the image is mirrored (`ScaleTransform(-1, 1)`), and `BodyShape` mirrors its lookup to match.
- **Dragging (changed 2026-12-01):** our own drag, not `BeginMoveDrag`. Pressing the left button on the sprite captures the mouse and switches to the hanging pose (`dragged_loop`); from then on the window is placed so his scruff (sprite point (47,28), mirrored when he faces right) is under the cursor (in screen pixels); release ends it. Why: after a drop the app must move the window itself (gravity, see `docs/state-machine.md` "Ground"), and the dragged pose hangs from its grab point (`docs/sprite-spec.md`). `BeginMoveDrag` hands the window to Windows until release, so neither is possible with it. The drag maths (scruff under the cursor, never below the ground) is `Core/Pet/Drag`, which way he faces is `Core/Pet/Turning` (kept after the drag ends, and meant to be reused by walking), and which picture to show is `Core/Animation/ClipChooser`; `PetWindow` only forwards the mouse events. With the state machine, drag start and drop also become events.
- **Dependency injection (2026-12-01):** `Program.cs` registers every service once in a `ServiceCollection` (all singletons, `ValidateOnBuild` on; Windows services behind `OperatingSystem.IsWindows()`), passes the provider to `App`, and `App` resolves `PetWindow`, which gets its services through its constructor. Because windows no longer have a parameterless constructor, Avalonia's warning AVLN3001 is suppressed in `App.csproj`; the only cost is that the XAML previewer can't preview those windows.
- **Smooth window movement (measured 2026-12-01 on a 144 Hz screen):** `DispatcherTimer` and Avalonia's `RequestAnimationFrame` only move the window about every 30 ms (~33 fps, uneven), which makes a fall look jerky. Waiting for each screen refresh with `DwmFlush` on a background thread, then moving the window on the UI thread, gives one move per refresh (~7 ms at 144 Hz). Built as `IScreenRefresh` (Core/Abstractions), `DwmScreenRefresh` (Platform.Windows, sleeps 16 ms if `DwmFlush` fails) and `RefreshLoop` (App/Services). Movement is time-based, so it looks the same speed at any refresh rate.
- **Sprites:** an `Image` control that swaps frames every 125 ms (8 fps), shown at 2x with `RenderOptions.BitmapInterpolationMode="None"` for crisp pixel art. Uses the PNG strips + JSON from `docs/sprite-spec.md`.
- **Tray and menu:** Avalonia's built-in `TrayIcon` with a menu.
- **Autostart:** not built into Avalonia; a registry Run key on Windows, a LaunchAgent on macOS.
- **Idle time and game detection:** OS calls (on Windows, `GetLastInputInfo` and the foreground window's process).
- **AI code:** one interface for every provider (e.g. `IChatClient` from Microsoft.Extensions.AI). "No AI" means no client is registered.
- **"Connect your AI" options to choose from:** Sign in with OpenRouter (OAuth PKCE; the app gets an API key tied to the user's own account, with access to many models), or paste an API key (OpenAI, Anthropic, Gemini). Store keys in the OS credential store, not in a config file.
- **User data:** suggested `%APPDATA%\Ronda\*.json` for settings and to-dos (not decided).

## Open questions
- Platform at launch: Windows only, or Windows + macOS.
- What the customizable menu contains.
- Which providers the "Connect your AI" screen offers.
