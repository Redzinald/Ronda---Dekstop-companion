# Ronda

Desktop pet with an optional LLM "brain": an Australian Cattle Dog, male, energetic and productive, hates being bored, crashes and sleeps after a lot of work. He helps with focus (timers, reminders, to-dos), can be dragged around, falls asleep when left alone, and can bark when the user has been gaming too long.

- C# / .NET 11 + Avalonia 12, Windows first. No server: everything runs on the user's PC.
- AI modes: **No AI** (every core feature works offline) and **Connect your AI** (OpenRouter sign-in or the user's own key; adds chat and personality). No app-owned API key ever ships.

## Read little

- Open only the docs and code the task needs: the feature's own file first. In a doc over 8 KB, `grep -n '^#'` and read the section, not the file.
- Never open whole: `wear.json` (1.9 MB), `kiss.json`, `ronda_anim.json`, `sounds.json`. Ask them one question with a short Python script.
- Don't open strips or GIFs to learn sizes or frame counts: `docs/clips/` and `ronda_anim.json` have them.
- Build and test quietly (`--nologo -v q`) and read only the failures.

## Docs

- `docs/features/<feature>.md`: how each feature behaves and is built. Read it before changing the feature, update it after. Named like the feature: ball-and-fetch, bone-collect, bone-fetch, bowl-fetch, clothes, clothes-collect, coming-to-you (low mood), drag-and-drop, duck, feeding, hiding (fullscreen), menu, no-gravity, petting, presents, rest (nap, sleep, crash), rope, rulebook, shop, snacks, sound, stats (energy, mood, bond), tricks, wandering, window-grab.
- `docs/state-machine.md`: states, transitions, priorities. Implement exactly; don't invent transitions or timings.
- `docs/clips/<group>.md`: the frames, moves and props of each animation. `docs/sprite-spec.md`: the sprite format and art rules they share.
- `docs/menu/LOOK_SPEC.md`: how the menu looks: places, colours, fonts, pictures.
- `docs/tech-decisions.md`: windows, click-through, tick, DI, saving, versions, open questions.
- `docs/balance.md`: what the balance still waits for. `docs/status.md`: what's built and what isn't, one line each.

Write docs as short bullets with each number's `RondaSettings` name, and a one-line "why" for choices that aren't obvious. No history, no dates, and each fact in one file only: elsewhere, link to it.

The claude.ai Project "Ronda: AI Desktop Dog" syncs `docs/`: change them here.

## Code

Follow the `ronda-code-rules` skill. In short: `src/Core` decides everything and references nothing; `src/Platform.Windows` only answers questions; `src/App` connects and draws. Every timing is in `RondaSettings`. Tests in `tests/Tests`, same folders as Core.

```powershell
dotnet build --nologo -v q
dotnet test --nologo -v q
dotnet run --project src/App
```

- Warnings are errors. CI builds and tests in Release.
- While the user's Ronda runs, `src/App/bin` is locked: build the App with `-p:OutDir=<a temp folder>`, and don't stop their Ronda.

## Agents

Give the jobs in the agents' descriptions to them, so images and logs stay out of this conversation. An obvious one-line fix stays here.

- Say that a second Ronda will appear before starting a tester, or a visual check with a test build.
- Testers: one at a time, only when the user asks, each review shown separately.
- `code-cleaner`: show the user its numbered suggestions and start it again with the ones they pick.

## Art and sounds

- Nothing new goes in the repo until the user says "put it in the repo"; liking it isn't enough. Steps: the `ronda-art-handoff` skill.
- `src/App/Assets/Sprites/`: `ronda_anim.json` + `strips/`, `props/`, `emotes/`, `kiss/`; `wear.json` + `clothes/` (rebuild after changing a clip: `ClaudeDrawItems/clothes/README.md`). `src/App/Assets/Sounds/`: WAVs + `sounds.json`.
- `ClaudeDrawItems/`: the Python that draws them. `previews/` holds GIFs for people; don't read them.
