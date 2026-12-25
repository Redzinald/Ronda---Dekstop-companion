---
name: ronda-code-rules
description: Use when writing, placing or reviewing code in the Ronda desktop pet solution (C#/.NET 11 + Avalonia 12): where files go and which logic belongs in Core, Platform.Windows, App or AI.
---

# Ronda code rules

Ronda is a desktop companion dog (Australian Cattle Dog) built with C# / .NET 11 and Avalonia 12. There is no server: everything runs on the user's PC in one process. Follow these rules for every file you add, move or review.

Exact behaviour is defined in the docs: states, transitions and general timings in `docs/state-machine.md`, each feature in `docs/features/<feature>.md` (the list is in `CLAUDE.md`), sprites in `docs/sprite-spec.md`, shared tech in `docs/tech-decisions.md`. Read the feature's doc before changing it; don't invent timings or transitions.

## Naming: no `Ronda.` prefix

Projects, folders and namespaces have no `Ronda.` prefix: `Core`, `Platform.Windows`, `App`, `Tests` (and `AI` later). Never add `Ronda.` back to a project, folder or namespace.

- The App project sets `<AssemblyName>Ronda</AssemblyName>`, so the program is `Ronda.exe`; its namespace is still `App`. The window title and other user-facing text say "Ronda".
- The App project has a class `App` inside namespace `App`. Inside namespace `App` (and `App.*`) write `App`; anywhere else write `global::App.App`. Never name another type the same as its namespace.

## Solution layout

```
Ronda/
├─ Ronda.slnx
├─ Directory.Build.props          # nullable, implicit usings, analyzers, warnings as errors
├─ src/
│  ├─ Core/                       # namespace Core – all logic: no Avalonia, no Windows calls
│  │  ├─ Pet/                     # PetState, PetEvent, PetStateMachine, FrameSteps (each feature's step, in order, every frame), Turning, FacingGeometry (left/right in his frame), PetMemory + PetMemoryStoreExtensions (change one part of what is saved), BodyShape
│  │  ├─ DragAndDrop/             # GrabAndDrop, Drag: grab, hold by the scruff, drop
│  │  ├─ Ground/                  # Fall, GroundPlacement: gravity and the floor (work area); MonitorBeyond: the monitor right beyond an edge
│  │  ├─ Energy/                  # EnergyLevel: how much he walks, picked by the user (his energy meter is in Stats/)
│  │  ├─ Focus/                   # FocusTimer
│  │  ├─ Reminders/               # Reminder, ReminderScheduler
│  │  ├─ Todos/                   # TodoItem, TodoList
│  │  ├─ Gaming/                  # GamingWatcher
│  │  ├─ Wander/                  # where and when to walk
│  │  ├─ Hiding/                  # FullscreenHiding: hidden while a fullscreen app is in front; FullscreenFinder: which monitors have one on top
│  │  ├─ Feeding/                 # Feeding: the meal (eat in place, push the bowl off the nearer edge), BowlLook, Hunger (one meal every 6 h)
│  │  ├─ Clothes/                 # Wardrobe (what he owns and wears), ClothesCatalog (pieces, costumes), ClothesOverlays + Outfit (what's drawn on him on a frame), ClothesBrowser (the Clothes page's parts), RowPager + ClothesRow (the row of tiles there and in the shop)
│  │  ├─ Shop/                    # ShopStall (shelf, picked piece, buying), ShopShelves, Bones (what he can spend), Offer
│  │  ├─ Stats/                   # Meters (energy, mood, bond), CareEffects (what changes them), CurrentStats + DogStats (what the Stats page shows), DebugStats, StatsPose, MeasuringPost
│  │  ├─ Petting/                 # Stroking (the Pet button: a random kind, start → loops → end), CursorPetting + CursorRub (rubbing his head with the cursor), PetKind, PetClips
│  │  ├─ Tricks/                  # KnownTricks (what he has learned), Teaching (for bones), Performing (does one when asked), TrickBoard (the Tricks page's buttons)
│  │  ├─ Rest/                    # Resting (the Rest button's nap; lies down and sleeps by himself without input; tired breaks and the crash), Tiredness (starts them from his energy)
│  │  ├─ Attention/               # ComingToYou (low mood: follows the cursor, looks at you), WalkToSpot (the trot cycles to a spot)
│  │  ├─ BoneFetch/               # BoneTrip (runs off, comes back with a bone or a present, plays with it until you take it), BoneSpot
│  │  ├─ BoneCollect/             # BoneCollecting (a click takes the bone), BoneShow ("Bone collected!"), CollectFlight (the flight, shared with ClothesCollect)
│  │  ├─ Presents/                # PresentSchedule (when he brings a parcel), PresentOpening (what is in it)
│  │  ├─ ClothesCollect/          # ClothesShow: new clothes fly to the middle, one after another
│  │  ├─ Play/                    # Ball (thrown, gravity, bounces, rolls to a stop, grabbed and flung, predicted), Fling, BallPlay (throws it from his paws), CatchPlanner + Fetch (runs after it and catches it), ThrowWait (waits for your throw while you hold the ball), EdgeRunPlanner (runs to the edge to jump to its monitor), BallPutAway (gone after 15 s left alone)
│  │  ├─ Menu/                    # PetMenu (open/closed, pop), MenuNavigation (tab and shop page), MenuTiles (which Care buttons are on), MenuPlacement, DayNightClock
│  │  │  └─ Scene/                # LivingScene (what the living background draws at second t), SceneClock, EnergyBar
│  │  ├─ Animation/               # ClipPlayer: which clip and frame, not the pictures; Stride: how far a clip's moves have taken him
│  │  ├─ Chance/                  # RandomExtensions: a weighted pick, a time between two
│  │  ├─ Sound/                   # SoundChooser: which sound on which frame (cooldowns, versions, pitch)
│  │  ├─ Saving/                  # SavedFile (settings.json and pet.json: keeps the previous save and unreadable files, retries failed saves), JsonSettingsStore, JsonPetMemoryStore, SaveFolder
│  │  ├─ Startup/                 # RunningCopy: only one Ronda at a time; --second-copy starts a test copy that never saves
│  │  ├─ Settings/                # RondaSettings: every timing, with defaults
│  │  └─ Interfaces/              # IIdleMonitor, IForegroundApp, IMicrophone, IAutostart, ISecretStore, ISystemAnimations
│  ├─ Platform.Windows/           # namespace Platform.Windows – WindowsIdleMonitor, RegistryAutostart,
│  │                              # CredentialManagerSecretStore, WindowsSoundOutput (NAudio), NativeMethods
│  ├─ AI/                         # (later) namespace AI – IChatClient setup, prompt + personality
│  └─ App/                        # namespace App, builds Ronda.exe
│     ├─ Assets/Sprites/          # ronda_anim.json + strips/<clip>.png, emotes/, props/ (AvaloniaResource)
│     ├─ Assets/Sounds/           # sounds.json + <sound>_<n>.wav (AvaloniaResource)
│     ├─ Assets/Menu/, Assets/Fonts/ # menu pictures, Jersey fonts
│     ├─ Styles/                  # menu colours and pictures (day/night theme dictionaries), button and switch themes
│     ├─ Views/                   # PetWindow, MenuWindow, BallWindow, SettingsWindow (.axaml + .cs)
│     │  └─ MenuPages/            # the menu's pages: Care, Tricks, ShopFront, Shop, Clothes, Stats, Options; RowArrows: the ‹ › beside a row of tiles
│     ├─ Controls/                # SceneView: the menu's living background; DressedDogView: him in his clothes (each its own Render); TileButton: a tile with a piece of clothes
│     ├─ ViewModels/              # PetViewModel, SettingsViewModel
│     ├─ Services/                # AssetFiles, SpriteLoader, SoundLoader
│     ├─ App.axaml(.cs)           # tray icon, startup
│     └─ Program.cs               # composition root: all DI registrations
├─ tests/Tests/                   # namespace Tests – same folders as Core
├─ ClaudeDrawItems/               # Python: makes the sprites and sounds, not part of the app
└─ docs/                          # status.md, state-machine.md, features/<feature>.md, sprite-spec.md, tech-decisions.md, menu/
```

## Where logic goes

- **Core – every decision.** Pet state and transitions, the event priority (dragged > bark > chat > focus > eating/play > wander/idle), energy, focus timer, reminders, to-dos, gaming time limit, wandering, which animation clip and frame to show.
- **Platform.Windows – answers questions, decides nothing.** Seconds since last input (`GetLastInputInfo`), which process is in front, autostart (registry Run key), saving/reading API keys (Credential Manager), playing a sound it is handed (NAudio). Implements interfaces from `Core/Interfaces`.
- **App – connects and draws.** `Program.cs` wires Core to Platform.Windows via DI; a timer ticks Core every 62.5 ms (clips play at 8 fps, walking at 16 fps); view models turn Core state into an image and window position; views draw and send clicks/drags back to Core as events.
- **AI (later) – talks to the user's own AI provider** through `IChatClient` and builds the prompt/personality. Core only knows the events "chat opened", "message sent", "reply arrived". "No AI" mode = no `IChatClient` registered; every core feature must work without it.

**Quick test:** if it could be tested with no window open and no Windows APIs, it belongs in Core.

## Rules

1. **References point only toward Core.** App, Platform.Windows, AI and Tests may reference Core. Core references nothing (no Avalonia, no Windows, no other project).
2. **One type per file.** File name = type name. Namespace = project + folder path, file-scoped (`namespace Core.Pet;`, `namespace App.ViewModels;`).
3. **Group Core by feature, not by kind.** Everything for reminders lives in `Core/Reminders/`; no global `Models/` or `Services/` folders in Core.
4. **No `DateTime.Now`, `Task.Delay` timing or `new Random()` in Core.** Inject `TimeProvider` and a random source. Tests use `FakeTimeProvider` (Microsoft.Extensions.TimeProvider.Testing) to skip ahead.
5. **No magic numbers.** Every timing and threshold from the docs (`docs/state-machine.md`, `docs/features/`) (bored 3 min, sleep 5 more min, energy start 100, tired below 20, happy 1.5 s, bark ~3 s and every 5 min, nap 10 min…) lives in `RondaSettings` with those values as defaults.
6. **Views hold no logic.** XAML + view-only code-behind (e.g. `BeginMoveDrag`, pointer events). View models expose what the view shows and forward user actions. Decisions stay in Core.
7. **Animation is split.** Choosing the clip and frame (switch only at the end of a loop cycle or a clip's last frame, fidget weights, blink timing, walk chain start_walk → walk_loop → stop_walk) is Core logic and is tested. Loading PNG strips + JSON and drawing them (nearest-neighbour, 2x) is App.
8. **P/Invoke only in Platform.Windows**, collected in `NativeMethods`. Use `OperatingSystem.IsWindows()` guards when registering Windows services in `Program.cs`.
9. **User data never in the repo or the app folder.** Settings and to-dos go in `%APPDATA%\Ronda\*.json`. API keys go in Windows Credential Manager. Never commit a key, not even a test one. No app-owned API key ships with the app.
10. **Tests mirror Core's folders** (`tests/Tests/Pet/PetStateMachineTests.cs`). Test names describe behaviour (e.g. `BecomesBoredAfterThreeMinutesWithoutInput`).
11. **Remove template placeholders** (`Class1.cs`, `UnitTest1.cs`) when the first real file goes in.

## Adding a feature – checklist

1. Read the feature's doc in `docs/features/` (and `docs/state-machine.md` for its states) for exact behaviour.
2. Put the logic in `src/Core/<Feature>/`. Anything OS-specific becomes an interface in `Core/Interfaces/`.
3. Add timings/thresholds to `RondaSettings` with defaults.
4. Write tests in `tests/Tests/<Feature>/` using `FakeTimeProvider`.
5. Implement any new interface in `Platform.Windows`.
6. Register services in `Program.cs`.
7. Expose state through a view model; bind it in the view.
8. `dotnet build` and `dotnet test` must pass with zero warnings.
9. Update the feature's doc (a new feature gets `docs/features/<feature>.md` and a line in `CLAUDE.md`'s docs list) and `docs/status.md`.

## Don'ts

- A `Ronda.` prefix on any project, folder or namespace.
- Avalonia types (`Bitmap`, `Window`, `Dispatcher`…) in Core.
- Windows calls outside Platform.Windows.
- Logic in code-behind or view models.
- Timings hard-coded where they're used.
- Secrets in config files, code or the repo.
