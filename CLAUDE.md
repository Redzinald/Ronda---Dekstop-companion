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
- `docs/menu/MENU_SPEC.md` – Ronda's menu (opens when he's clicked), built one step at a time; `docs/menu/preview/` holds the approved pictures.

These are copies of the docs in the claude.ai Project "Ronda: AI Desktop Dog" (copied 2026-12-01). When a decision changes, update the doc here, and the claude.ai Project too if it's still in use. The live previews ("Ronda Idle Player") and the state map whiteboard ("Ronda state map") are artifacts on claude.ai, not files in this repo.

## Code rules

Follow the `ronda-code-rules` skill in `.claude/skills/ronda-code-rules/SKILL.md`. In short:

- `src/Core` holds every decision (state machine, energy, timers, reminders, to-dos, gaming limit, wandering, which animation clip/frame). It references nothing: no Avalonia, no Windows APIs, no other project.
- `src/Platform.Windows` only answers questions (idle time, foreground app, autostart, key storage) by implementing interfaces from `Core/Interfaces`.
- `src/App` connects and draws: DI in `Program.cs`, a 62.5 ms tick (8 fps clips hold each frame for two ticks, walking runs at 16 fps), view models, views. No logic in views or view models.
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

## Sprites and sounds (v0.8, imported 2026-12-06)

- `src/App/Assets/Sprites/`: `ronda_anim.json` (every clip's frames, loop flag, move per frame, and for the grab/fall clips each frame's scruff `anchor` and `lowestRow`), `strips/<clip>.png` (frames side by side), `emotes/`, `props/`. Drop a new export in here unchanged.
- `src/App/Assets/Sounds/`: 44 WAV files (1–4 versions per sound) and `sounds.json` (which sound plays on which clip frame, plus state events, cooldowns and rules). Drop a new export's `sfx/` in here unchanged.
- `ClaudeDrawItems/`: the Python generator (`export_v08.py` rebuilds everything, `sfx2.py` makes the sounds) and `previews/` (GIFs of every clip and transition, and `ronda_sounds_demo.mp4`).
- The app plays idle (with blinks and fidgets) and the full grab-and-drop set: `pick_up`, `dragged_loop`/`dragged_blink`, `regrab`, `fall_start`, `fall_loop`, `land`, with their sounds (volume and mute in the menu, mute also in the tray). He also wanders (`start_walk`, `walk_loop`, `stop_walk`); how far and how often depends on the energy level picked in Settings (tray menu). At a screen edge with another monitor right beyond it he jumps across (`jump_forward`, 2026-12-22, `Core/Ground/MonitorBeyond`); otherwise he stops short and turns back. Feed in his menu (2026-12-19, `Core/Feeding/Feeding.cs`): the menu closes, a bowl drops in front of him where he stands, he eats 40 bites (30 s), licks the bowl and pushes it to the nearer screen edge and off it; while pushing he can't be grabbed or clicked. Play ball in his menu (2026-12-22, `Core/Play/`): the menu closes and the ball is thrown from his front paws toward the side with more room, with gravity and bounces, then rolls to a stop and stays there (its own click-through `BallWindow`). It can be grabbed, carried (also to another monitor) and flung; the top of the screen is a ceiling, and at a side edge with another monitor right beyond it the ball goes on to that monitor. He fetches every throw, the menu's and yours (2026-12-22, `Core/Play/Fetch`, `CatchPlanner`): he always goes for it: a ball right next to him he pounces on (`start_run` straight into the catch), otherwise he runs toward it at his own pace (`start_run`, `run_loop`), and only in the last strides before the catch works out where it will be (its predicted path) and stretches his stride so it meets his mouth on the catch frame of `catch_high`, `catch_mid` or `catch_low`, picked by its height then, holds it (`ball_hold_loop`) and drops it in front of him (`ball_drop`); take it from his mouth and he lets go (`ball_give`). Menu throws are high, head height or low at random; the first two are aimed backwards from the catch, for a random stride, so they land a bit nearer or farther each time. A ball on another monitor (beyond an edge with a monitor right there, not the fullscreen one) he runs to the edge for, his front paws stopping right at it, and jumps across (`stop_run` → `jump_forward`, the same leap as wandering, `Core/Wander/JumpAcross`), then fetches it there (`Core/Play/EdgeRunPlanner`). He doesn't bow or bring it back yet, and the ball itself has no sounds yet (the clips' squeak and step cues play). One meal every 6 h (2026-12-22, `Core/Feeding/Hunger`, saved in `%APPDATA%\Ronda\pet.json`): after his last bite the Feed tile is greyed out with a "Feed in 5 h 42 min" countdown (`bowl_lands`, `eat_start`, `eat_loop`, `lick_bowl`, `push_loop`, `push_end`; the bowl is `props/bowl_food_back.png` + `bowl_food_front.png`, drawn behind and in front of him). The pet window has an 80 DIP transparent margin on each side for the bowl. The other states still need clips.
- A click on him pops his menu in and out (step 1 of `docs/menu/MENU_SPEC.md`, 2026-12-17): the three tabs (Interactives, Clothes, Options; Clothes added 2026-12-22, still an empty page) and the Options pages (Sound, Behaviour, Skin) switch when clicked, and the buttons don't do anything yet. Every Options setting works and is saved (step 3, 2026-12-19): Volume with a test bark, Mute (shared with the tray), Quiet in fullscreen games, Quiet during calls (a call = an app using the microphone), Walks around, Start with Windows. Gaming bark is marked "Coming later". The scene on top is alive (step 2, 2026-12-17): sun, clouds, stars, falling stars, fireflies, swaying grass and butterflies, worked out from the seconds since the menu opened by `Core/Menu/Scene/LivingScene` and drawn by `App/Controls/SceneView`; the energy sign shows 70 until energy exists. In Debug builds, T in the open menu switches day and night. While a fullscreen app is in front (game, fullscreen video) he's hidden if he's on its monitor, always (2026-12-22, `Core/Hiding/FullscreenHiding`, checked every second; in front means the top window on that monitor covers it, `Core/Hiding/FullscreenFinder`, so a game behind Chrome or VS Code doesn't hide him; his menu closes at once); on another monitor he stays (but keeps quiet with Quiet in fullscreen games), and neither he nor the ball goes onto that monitor by itself. Its pictures are in `src/App/Assets/Menu/`, the Figtree font in `src/App/Assets/Fonts/`. The menu package also brought new strips, props and `docs/menu/new_clips.json`; those aren't used yet (new_clips.json isn't merged into `ronda_anim.json`, and its `eat_loop` is outdated: the feeding package replaced that clip). Exception: the look clips are in `ronda_anim.json` and used: while the menu is open he looks at you (`look_turn` → `look_loop` with `look_blink` → `look_back` when it closes), handled by `Core/Menu/LookAtYou.cs`.
