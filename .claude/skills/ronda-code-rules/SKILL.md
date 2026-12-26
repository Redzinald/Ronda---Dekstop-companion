---
name: ronda-code-rules
description: Use when writing, placing or reviewing Ronda's C# or Avalonia code, for where files go and which logic belongs in Core, Platform.Windows, App or AI.
---

# Ronda code rules

## Which project

**Quick test:** if it could be tested with no window open and no Windows APIs, it belongs in Core.

| project | does | never |
|---|---|---|
| `src/Core` | every decision: states, priorities, meters, timers, where he walks, which clip and frame shows | Avalonia types, Windows calls, references to any other project |
| `src/Platform.Windows` | answers questions: idle time, app in front, autostart, keys, plays a sound it's handed. Implements `Core/Interfaces` | decides anything |
| `src/App` | `Program.cs` wires everything with DI; a 31.25 ms tick drives Core; view models turn Core state into what a view shows; views draw and send input back | logic in views, code-behind or view models |
| `src/AI` (later) | talks to the user's own provider through `IChatClient`. Core only knows "chat opened", "message sent", "reply arrived" | being required: with no client registered every core feature still works |

- Tests: `tests/Tests`, same folders as Core.
- In `src/App`: `Views/` (windows, `MenuPages/`), `Controls/` (things with their own `Render`), `ViewModels/`, `Services/` (loaders, watchers), `Styles/` (menu colours, pictures, themes), `Assets/`.

## Names

- No `Ronda.` prefix on projects, folders or namespaces. Only the program is called `Ronda.exe` (`AssemblyName`), and text the user sees.
- Namespace = project + folder path, file-scoped: `namespace Core.Pet;`. One type per file, file name = type name.
- The class `App` sits in namespace `App`: write `App` inside it, `global::App.App` anywhere else. Never name another type like its namespace.
- Core is grouped by feature (`Core/Shop/`, `Core/Rest/`), never by kind: no `Models/`, `Services/` or `Utils`. `ls src/Core` shows the features; look for an existing type before adding one.

## Rules

1. **Time and chance are injected:** `TimeProvider` and a random source. No `DateTime.Now`, `Task.Delay` or `new Random()` in Core. Tests use `FakeTimeProvider`.
2. **No magic numbers.** Every timing and threshold is in `RondaSettings`, with the docs' value as its default.
3. **Views hold no logic**, only drawing and pointer events. Decisions go to Core.
4. **Animation is split:** Core picks the clip and frame, and that is tested. App loads strips and draws them (nearest neighbour, 2x).
5. **P/Invoke only in Platform.Windows**, in `NativeMethods`. Register Windows services behind `OperatingSystem.IsWindows()`.
6. **User data** goes in `%APPDATA%\Ronda\*.json`, API keys in Windows Credential Manager. Never a key in the repo, not even a test one.
7. **Test names say the behaviour:** `BecomesBoredAfterThreeMinutesWithoutInput`.

## Adding a feature

1. Read its doc in `docs/features/`, and its rows in `docs/state-machine.md`.
2. Logic and tests in `Core/<Feature>/` and `tests/Tests/<Feature>/`; numbers in `RondaSettings`.
3. Anything from the OS: an interface in `Core/Interfaces`, implemented in Platform.Windows.
4. Register it in `Program.cs`, show it through a view model.
5. `dotnet build` and `dotnet test` pass with zero warnings.
6. Update the feature's doc. Only for a new feature, or a finished "not yet": also its line in `docs/status.md`, and a new doc's name in `CLAUDE.md`.
