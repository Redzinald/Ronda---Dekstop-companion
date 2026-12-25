# Ronda

Desktop companion app (a desktop pet) with an optional LLM "brain". C# / .NET 11 + Avalonia 12, Windows first. No server: everything runs on the user's PC.

## Character

- Australian Cattle Dog, male. Energetic, productive, hates being bored; after a lot of productivity he crashes and sleeps.
- Helps with daily tasks and focus (timers, reminders, to-dos). Can be dragged around; left alone, he falls asleep.
- Optional: barks when the user has been gaming too long (the user sets the limit).
- AI modes: **No AI** (every core feature works offline) and **Connect your AI** (OpenRouter sign-in or the user's own key; adds chat and personality). No app-owned API key ever ships.

## Docs: read only the ones the task needs

- `docs/status.md`: what's built so far.
- `docs/balance.md`: every change of the 2026-12-24 balance (meters, bones, prices, presents) and the art and UI it waits for.
- `docs/state-machine.md`: states, transitions, priorities, general timings. Implement exactly; don't invent transitions or timings.
- `docs/features/`, one file per feature (how he behaves, how it's built). Read it before changing the feature and update it after; a new feature gets its own file and a line here.
  - `drag-and-drop.md`: grab, hold, fall, land (`Core/DragAndDrop`, `Core/Ground`)
  - `wandering.md`: walks, jumping to the next monitor (`Core/Wander`)
  - `feeding.md`: the meal, 6 h hunger (`Core/Feeding`)
  - `snacks.md`: a biscuit on your cursor that he takes from your hand, after tricks or from the Snacks tile (`Core/Snacks`)
  - `ball-and-fetch.md`: ball physics, throws, catches, jumping after it (`Core/Play`)
  - `menu.md`: the menu window, looking at you, living scene, Options (`Core/Menu`)
  - `clothes.md`: what he owns and wears, how he's drawn dressed, the Clothes page (`Core/Clothes`)
  - `shop.md`: the Shop page, bones, prices, buying (`Core/Shop`)
  - `stats.md`: energy, mood and bond, and the Stats page (`Core/Stats`)
  - `petting.md`: the Pet button's random kinds (strokes, pats, belly rub) and rubbing his head with the cursor (`Core/Petting`)
  - `tricks.md`: Give paw, Spin, Roll over: teaching them for bones, doing them (`Core/Tricks`)
  - `coming-to-you.md`: low mood: he follows your cursor and looks at you (`Core/Attention`)
  - `rest.md`: the Rest button's nap, lying down and sleeping when nobody uses the PC (`Core/Rest`)
  - `bone-fetch.md`: he fetches a bone and plays with it until you take it (`Core/BoneFetch`)
  - `bowl-fetch.md`: hungry, he brings his empty bowl and follows your cursor with it until he's fed (`Core/BowlFetch`)
  - `presents.md`: clothes as the bond grows, a parcel with a few bones once a day (`Core/Presents`)
  - `bone-collect.md`: taking the bone, its flight and "Bone collected!" (`Core/BoneCollect`)
  - `clothes-collect.md`: bought clothes fly to the middle, "Clothing collected!" (`Core/ClothesCollect`)
  - `hiding.md`: hidden under a fullscreen app (`Core/Hiding`)
  - `sound.md`: cues, cooldowns, quiet times (`Core/Sound`)
- `docs/sprite-spec.md`: sprite format, art rules, every clip.
- `docs/tech-decisions.md`: stack, versions, what all features share (windows, click-through, tick, DI, settings), open questions.
- `docs/menu/LOOK_SPEC.md`: how the menu looks now ("under the grass"): places, colours, fonts, pictures, tabs. Wins over the two below for looks.
- `docs/menu/MENU_SPEC.md`: the menu's design, step by step; older pictures in `docs/menu/preview/`.
- `docs/menu/PAGES_SPEC.md`: the design of three more menu pages (Stats, Shop, Clothes), all built; pictures in the same `preview/`.

Write docs as short bullets with each number's `RondaSettings` name; keep a one-line "why" for choices that aren't obvious, no history.

The claude.ai Project "Ronda: AI Desktop Dog" uses these docs too: change them here. The live previews ("Ronda Idle Player") and the state map ("Ronda state map") are claude.ai artifacts, not repo files.

## Code rules

Follow the `ronda-code-rules` skill. In short:

- `src/Core`: every decision; references nothing (no Avalonia, no Windows APIs).
- `src/Platform.Windows`: only answers questions, implementing `Core/Interfaces`.
- `src/App`: connects and draws (DI in `Program.cs`, 62.5 ms tick); no logic in views or view models. Namespace `App`, builds `Ronda.exe`.
- No `Ronda.` prefix on projects, folders or namespaces.
- Inject `TimeProvider` and randomness; every timing in `RondaSettings`, defaults from the docs.
- Tests in `tests/Tests`, same folders as Core.

## Commands

```powershell
dotnet build
dotnet test
dotnet run --project src/App
```

- Warnings are errors (`Directory.Build.props`). CI (`.github/workflows/build.yml`) builds and tests in Release.
- While the user's Ronda is running, `src/App/bin` is locked: build the App with `-p:OutDir=<a temp folder>` instead, and don't stop their Ronda.

## Subagents

Use these for the jobs below instead of doing them inline: they start with a small context, and their images and logs stay out of this conversation. All but `bug-fixer`, `code-cleaner`, `tester-gamer` and `tester-accessibility` run on a cheaper model.

- `git-shipper` (Haiku): "handle git". Commit, push to `main`, wait for the build. Started by the `handle-git` skill.
- `ronda-visual-check` (Sonnet): any look at Ronda on screen (where he or the ball ends up, an animation, the menu). Give it the question and what right looks like; it answers in text. If it runs a test build, tell the user a second Ronda will appear before starting it.
- `bug-fixer` (Opus 5.6, extra high effort): something behaves wrong and the cause isn't obvious. Give it the symptom, how to reproduce it and what should happen; it finds the cause, adds a failing test, fixes it and reports, without committing. An obvious one-line fix stays here.
- `code-cleaner` (Opus 5.6, high effort): clean up, deduplicate, remove unused code, or look for improvements, without changing behaviour. Give it the scope (a feature, files, recent changes, everything) and "suggest only" if it shouldn't edit; it fixes the safe things and returns the rest as numbered suggestions, without committing. Show the user those suggestions and start it again with the ones they pick.
- `sprite-analyst` (Sonnet): pixel questions about strips, anchors, `ronda_anim.json` and the menu previews. It measures; changes to the art stay here.
- Testers, for "playtest", "test the app" or "reviews": each plays a test copy hands-on (`ronda-playtest` skill) and writes its own review, changing nothing. Tell the user a second Ronda will appear, run them one at a time, and show each review separately.
  - `tester-gamer` (Opus 5.6, high effort): a gaming enthusiast. What's fun, what's boring, gameplay ideas.
  - `tester-newbie` (Sonnet 5.6, high effort): the "dumb user". Knows nothing, reads nothing, says what confused them. Don't explain the app in its prompt.
  - `tester-accessibility` (Opus 5.6, high effort): users with disabilities. What each of them can't use and what's missing.

## New art waits for "put it in the repo"

Making or changing an animation, sprite, prop, clothes or sound: draw it outside the repo, show a preview, then stop. Nothing for it goes in the repo (no files, docs or code) until the user says to put it in; liking it isn't enough. Then put in only the finished files and write one short prompt for Claude in VS Code to build the rest. Steps and prompt format: the `ronda-art-handoff` skill.

## Assets

- `src/App/Assets/Sprites/`: `ronda_anim.json` (each clip's frames, loop, moves, anchors) + `strips/`, `emotes/`, `props/`; `wear.json` + `clothes/` (his clothes on every frame; rebuild them after changing a clip: `ClaudeDrawItems/clothes/README.md`).
- `src/App/Assets/Sounds/`: WAVs + `sounds.json` (which sound on which frame, cooldowns, rules).
- Once the user says to put it in, drop a new export in unchanged. `ClaudeDrawItems/` holds the Python generator (`export_v08.py`, `sfx2.py`) and `previews/` GIFs.
