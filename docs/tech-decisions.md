# Ronda tech decisions (2026-11-30, updated 2026-12-01)

## Decided
- **App stack: C# / .NET with Avalonia.** Avalonia is a cross-platform desktop UI framework (Windows, macOS, Linux): UI in XAML, logic in C#, drawn with Skia. Chosen because the pet window is the hardest part of a desktop pet, and Avalonia's transparent windows let clicks on empty areas pass through out of the box (still to be confirmed with a test app on Windows).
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
- **Pet window:** `WindowDecorations="None"` (Avalonia 12 name; it was `SystemDecorations` in Avalonia 11), `TransparencyLevelHint="Transparent"`, `Background="{x:Null}"`, `Topmost="True"`, `ShowInTaskbar="False"`. Clicks on empty areas should go through to the apps underneath; only Ronda catches the mouse. If they don't on Windows, the fallback is toggling `WS_EX_TRANSPARENT` on the window while the cursor isn't over Ronda.
- **Dragging:** `BeginMoveDrag(e)` from the sprite's `PointerPressed` handler.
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
