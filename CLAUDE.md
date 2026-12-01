# Ronda

Ronda is a desktop companion app (a desktop pet) with an optional LLM "brain". C# / .NET 11 + Avalonia 12, Windows first. No server: everything runs on the user's PC.

## Character

- Australian Cattle Dog, male. Energetic, productive, hates being bored.
- After a lot of productivity he crashes and sleeps for a while.
- Helps with daily tasks and staying focused (timers, reminders, to-dos).
- Can be dragged around the screen. If nobody touches him for a while, he falls asleep (idle).
- Optional setting: barks when the user has been gaming too long (the user sets the limit).
- Two AI modes: **No AI** (every core feature works offline) and **Connect your AI** (OpenRouter sign-in or the user's own API key; adds chat and personality). No app-owned API key ever ships with the app.

## Docs – read the relevant one before implementing a feature

- `docs/state-machine.md` – every state, transition, priority and default timing. This is the exact table to implement; don't invent transitions or timings.
- `docs/sprite-spec.md` – sprite format, poses, animation clips and their rules.
- `docs/tech-decisions.md` – stack, AI modes, versions, implementation notes, open questions.

These are copies of the docs in the claude.ai Project "Ronda: AI Desktop Dog" (copied 2026-12-01). When a decision changes, update the doc here, and the claude.ai Project too if it's still in use. The live previews ("Ronda Idle Player") and the state map whiteboard ("Ronda state map") are artifacts on claude.ai, not files in this repo.

## Code rules

Follow the `ronda-code-rules` skill in `.claude/skills/ronda-code-rules/SKILL.md`. In short:

- `src/Core` holds every decision (state machine, energy, timers, reminders, to-dos, gaming limit, wandering, which animation clip/frame). It references nothing: no Avalonia, no Windows APIs, no other project.
- `src/Platform.Windows` only answers questions (idle time, foreground app, autostart, key storage) by implementing interfaces from `Core/Abstractions`.
- `src/App` connects and draws: DI in `Program.cs`, a 125 ms tick, view models, views. No logic in views or view models.
- No `Ronda.` prefix on projects, folders or namespaces. The App project builds `Ronda.exe` via `AssemblyName`; its namespace is `App`.
- Inject `TimeProvider` and randomness; every timing lives in `RondaSettings` with defaults from `docs/state-machine.md`.
- Tests in `tests/Tests`, same folders as Core.

## Commands

```powershell
dotnet build
dotnet test
dotnet run --project src/App
```

The build treats warnings as errors (`Directory.Build.props`), so it must pass with zero warnings. CI runs the same build and tests on GitHub Actions (`.github/workflows/build.yml`).

## Not in the repo yet

- Sprite PNG strips + `ronda_anim.json` → will go in `src/App/Assets/Sprites/`.
- The Python sprite pipeline (`dog.py`, `poses3.py`, `poses5.py`, `walk.py`, `export_v05.py`, …) → will go in `tools/sprites/`.
