# Ronda – a desktop companion dog

Ronda is an Australian Cattle Dog who lives on your desktop. He keeps you company, helps you stay focused with timers, reminders and to-dos, gets bored when nothing happens, and falls asleep if you leave him alone. If you want, you can connect your own AI so he can chat with you.

> **Status:** early development. Nothing playable yet.

## Features (planned)

- **Lives on top of your windows.** Drag him anywhere; clicks on the empty space around him go through to the apps underneath.
- **Focus helper.** Focus timer, reminders and a to-do list.
- **Has moods.** Bored after a few minutes without input, asleep a few minutes later. After a long productive streak he gets tired and crashes into a nap.
- **Gaming limit (optional).** Barks when you've been gaming longer than the limit you set.
- **Two AI modes:**
  - **No AI**: everything above works offline.
  - **Connect your AI**: sign in with OpenRouter or paste your own API key (OpenAI, Anthropic, Gemini) to add chat and personality. No API key ships with the app; your key is stored in the Windows credential store.

## Tech stack

- C# / .NET 11
- [Avalonia](https://avaloniaui.net/) 12 – transparent pet window, tray icon, settings
- CommunityToolkit.Mvvm
- xUnit for tests

## Getting started

You need Windows and the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/Redzinald/Ronda---Dekstop-companion.git
cd Ronda---Dekstop-companion
dotnet build
dotnet run --project src/Ronda.App
dotnet test
```

## Project structure

```
src/
  Ronda.Core/              all logic: state machine, energy, focus timer, reminders,
                           to-dos, gaming limit, wandering, animation timing
  Ronda.Platform.Windows/  Windows calls: idle time, foreground app, autostart, key storage
  Ronda.App/               Avalonia UI: pet window, sprites, tray menu, settings
tests/
  Ronda.Tests/             unit tests, same folders as Ronda.Core
tools/sprites/             sprite pipeline (Python), not part of the app
docs/                      design notes
```

## How the code is organised

- **All decisions live in `Ronda.Core`.** It references no other project, no Avalonia and no Windows APIs, so all of it can be unit-tested.
- **`Ronda.Platform.Windows` only answers questions** ("how long since the last input?", "which app is in front?"). It implements interfaces declared in Core.
- **`Ronda.App` connects and draws.** `Program.cs` wires Core to Platform, a timer ticks Core every 125 ms, view models turn Core's state into sprites and window positions, and views send clicks and drags back to Core.
- **No hidden timings.** Every timing (bored after 3 min, asleep 5 min later, energy limits…) lives in one settings class with defaults, so it can be changed in settings.
- **Time and randomness are injected** (`TimeProvider`, a random source), so tests can skip ahead minutes in a millisecond.

Example: you stop touching the PC → each tick the app asks Platform for the idle time and passes it to Core → after 3 minutes Core switches Ronda to `bored` → the view plays the lie-down animation.

## Roadmap

- [ ] Click-through test window
- [ ] Pet state machine with tests
- [ ] Sprite animation player
- [ ] Tray menu and autostart
- [ ] Focus timer, reminders, to-dos
- [ ] Gaming-time bark
- [ ] Connect your AI (OpenRouter / own API key)

## License

No license chosen yet.
