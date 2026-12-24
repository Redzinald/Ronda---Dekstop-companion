# Sound

Sounds on clip frames, with versions, pitch, cooldowns and quiet times. Code: `Core/Sound/` (`SoundChooser`, `QuietTimes`, `RecentAnswer`), `Platform.Windows/` (`WindowsSoundOutput`, `WindowsMicrophone`), `App/Services/` (`FrameSounds`, `SoundPlayer`, `SoundLoader`).

## How it sounds

- **The files (v0.8, 2026-12-06):** 44 WAV files (44.1 kHz, 16-bit, mono, levelled against each other) in `src/App/Assets/Sounds/`, 1–4 versions per sound, all made in code (`ClaudeDrawItems/sfx2.py`). `sounds.json` maps clip frames to sounds (`clipEvents`, frames counted from 0) and lists state events, cooldowns and rules. Preview: `ClaudeDrawItems/previews/ronda_sounds_demo.mp4`.
- **Played now** (clip, frame):
  - idle fidgets: ear_flick (ear_flick, 0), sniff (sniff, 1), yawn (yawn, 1), hm (head_tilt, 1, half the time);
  - grab and fall: yip (`pick_up` and `regrab`, 0), whoosh (`fall_start`, 0), land (`land`, 0), ear_flap (`land`, 5, the head shake), whine (held over **6 s**, once per hold);
  - walking and jumping: step (`walk_loop` 0 and 8, `stop_walk` 4, `jump_forward` 8 and 9), whoosh (`jump_forward`, 3);
  - feeding: bowl (`bowl_lands`, 3), crunch (`eat_loop`, 2, every bite);
  - fetch: steps on `start_run`, `run_loop` and `stop_run`, whoosh and steps in `catch_high`, squeak on each catch frame and on `ball_give` 1, bounce (`ball_drop`, 4);
  - petting: hm (`pet_start` 4, `pat_start` 4, `pet_cursor_start` 2, `belly_start` 18, half the time), sigh (`pet_end`, `pat_end`, `pet_cursor_end`, 6), land (`belly_start` 10, the roll), ear_flap (`belly_end` 14, the shake);
  - snacks: ear_flick and sniff (`snack_sit`, 0 and 2), steps (`snack_turn`), crunch (`snack_crunch`, 7 times), sniff (`snack_crumbs`, 5);
  - tricks: hm (`trick_paw` 5, half the time), land and ear_flap (`trick_roll` 9 and 24);
  - resting: sniff (`lie_down`, 1, 60%), steps while he turns (`lie_down`), sigh (`lie_down` 68, half the time; `doze_off` 10), yawn (`wake_up`, 5); asleep he's silent;
  - fetching a bone: ear_flick and sniff (`bone_idea`, 0 and 4), steps (`bone_trot_loop`, `bone_trot_stop`), growl (`bone_toss` 7, `bone_play_loop` 48, 40%), whoosh, steps and land while he tosses it, crunch (`bone_chew_loop`, `bone_play_loop`), ear_flick (`bone_taken`, 2). Silent after `BoredAfter` (3 min) without input: he plays until you take it, so he would crunch at an empty chair. The same for `carry_` and `offer_` clips, when he brings a present.
- **Crunch** plays on every bite (at 70% of bites, gaps of 2 s and more sounded like he'd stopped) at **0.35** loudness (`SoundLoudness`, on top of the user's volume), because it peaked much louder than the steps.
- **Still to come**, with their states: bark, happy_bark, pant, boof.
- **Rules:** a random version, never the same one twice in a row; pitch varies by up to **±5%** (played slightly faster or slower); each sound has a cooldown so repeats don't stack; loops make no sound of their own except paw steps.
- **Cooldowns** (`RondaSettings`, defaults from `sounds.json`): yip **2.5 s**, bark 1.5 s, happy_bark 1.5 s, boof 3 s, whine 10 s, hm 6 s, sniff 3 s, yawn 8 s, sigh 8 s, growl 4 s, squeak 0.4 s, whoosh 0.5 s, land 0.5 s.
  - To change when their clips are wired in: bark to **0.9 s** (the 3 s bark plays `bark_loop` 3 times; at 1.5 s every other pass would be silent), happy_bark to **0.45 s** (happy barks come half a second apart).
- **Volume** **50%** by default (`UserSettings.Volume`, 0–100, played as 0.0–1.0); at 0 or muted nothing plays. Volume and Mute are in the menu's Options; Mute also in the tray.
- **Quiet times** (both on by default, in the menu's Options):
  - Quiet in fullscreen games: while a fullscreen game or video (a fullscreen app playing sound) is on top of any monitor (`hiding.md`).
  - Quiet during calls: while any app uses the microphone, so a voice recorder or open game voice chat counts too.
  - The menu's test bark ignores quiet times but not Mute; the gaming bark will ignore them too.
- **Not built yet:** quiet hours. No snoring: he sleeps silently (`stateEvents.sleep` stays off).

## How it's built

- **NAudio 3.3** (`NAudio.Core` + `NAudio.WinMM`, MIT licence) in Platform.Windows behind `ISoundOutput`; `NAudio.Wasapi` only reads which apps play sound (`hiding.md`).
  - Each sound gets its own `WaveOut`, disposed when the sound ends, so no audio stream stays open between sounds (an open stream costs CPU all day and can keep Windows from sleeping).
  - The device is opened on a background thread: it takes 8–21 ms and froze his movement.
  - Pitch is a speed change (like the web player's `playbackRate`): the samples are labelled with a slightly different sample rate and resampled back (`WdlResamplingSampleProvider`). Volume is applied to the samples. No audio device: the sound is skipped (`MmException`).
- **Core decides everything else:** `ClipPlayer.FrameStarted` → `SoundChooser` (the frame's cue and its chance, cooldown, version, pitch, the whine after 6 s held, mute) → `FrameSounds` gets the WAV bytes from `SoundLoader` (AvaloniaResource) → `ISoundOutput`. `SoundPlayer` turns a `SoundToPlay` into bytes, for frame sounds and the test bark (`SoundChooser.TestBark`: a random bark, never the same one twice in a row).
- The cue map comes from `sounds.json`; cooldowns, the whine delay and the pitch range from `RondaSettings`; the volume is the user's.
- `ClipPlayer.ClipReplaced` restarts the frame schedule when a clip cuts in, so sounds timed to a clip's frames (the landing thump) stay in step.
- **`QuietTimes`** asks Windows only when a sound is about to play and keeps the answer for `QuietRecheckAfter` (2 s, `RecentAnswer`).
  - Fullscreen: `FullscreenFinder.Find` (`hiding.md`).
  - Calls: `WindowsMicrophone` reads Windows' microphone indicator from the registry (`HKCU\...\CapabilityAccessManager\ConsentStore\microphone`, packaged apps and `NonPackaged`; in use = `LastUsedTimeStart` set and `LastUsedTimeStop` 0).
  - Measured: about 0.1 ms and 0.9 ms.
