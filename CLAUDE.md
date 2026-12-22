# Ronda

Desktop companion app (a desktop pet) with an optional LLM "brain". C# / .NET 11 + Avalonia 12, Windows first. No server: everything runs on the user's PC.

## Character

- Australian Cattle Dog, male. Energetic, productive, hates being bored; after a lot of productivity he crashes and sleeps.
- Helps with daily tasks and focus (timers, reminders, to-dos). Can be dragged around; left alone, he falls asleep.
- Optional: barks when the user has been gaming too long (the user sets the limit).
- AI modes: **No AI** (every core feature works offline) and **Connect your AI** (OpenRouter sign-in or the user's own key; adds chat and personality). No app-owned API key ever ships.

## Docs: read the relevant one before implementing

- `docs/status.md`: what's built so far and where it lives.
- `docs/state-machine.md`: every state, transition, priority and timing. Implement exactly; don't invent transitions or timings.
- `docs/sprite-spec.md`: sprite format, poses, clips and their rules.
- `docs/tech-decisions.md`: stack, versions, implementation notes, open questions.
- `docs/menu/MENU_SPEC.md`: the menu, built step by step; approved pictures in `docs/menu/preview/`.

The claude.ai Project "Ronda: AI Desktop Dog" uses these docs too: change them here. The live previews ("Ronda Idle Player") and the state map ("Ronda state map") are claude.ai artifacts, not repo files.

## Code rules

Follow the `ronda-code-rules` skill. In short:

- `src/Core`: every decision; references nothing (no Avalonia, no Windows APIs).
- `src/Platform.Windows`: only answers questions, implementing `Core/Interfaces`.
- `src/App`: connects and draws (DI in `Program.cs`, 62.5 ms tick); no logic in views or view models. Namespace `App`, builds `Ronda.exe`.
- No `Ronda.` prefix on projects, folders or namespaces.
- Inject `TimeProvider` and randomness; every timing in `RondaSettings`, defaults from `docs/state-machine.md`.
- Tests in `tests/Tests`, same folders as Core.

## Commands

```powershell
dotnet build
dotnet test
dotnet run --project src/App
```

- Warnings are errors (`Directory.Build.props`). CI (`.github/workflows/build.yml`) builds and tests in Release.
- While the user's Ronda is running, `src/App/bin` is locked: build the App with `-p:OutDir=<a temp folder>` instead, and don't stop their Ronda.

## Assets

- `src/App/Assets/Sprites/`: `ronda_anim.json` (each clip's frames, loop, moves, anchors) + `strips/`, `emotes/`, `props/`.
- `src/App/Assets/Sounds/`: WAVs + `sounds.json` (which sound on which frame, cooldowns, rules).
- Drop a new export in unchanged. `ClaudeDrawItems/` holds the Python generator (`export_v08.py`, `sfx2.py`) and `previews/` GIFs.
