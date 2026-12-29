# Sound

Sounds on clip frames, with versions, pitch, cooldowns and quiet times. Code: `Core/Sound/` (`SoundChooser`, `QuietTimes`, `RecentAnswer`), `Platform.Windows/` (`WindowsSoundOutput`, `WindowsMicrophone`), `App/Services/` (`FrameSounds`, `SoundPlayer`, `SoundLoader`).

## How it sounds

- **The files:** 137 WAV files (44.1 kHz, 16-bit, mono, levelled against each other) in `src/App/Assets/Sounds/`, 1–4 versions per sound (book_page 7, book_bite 12), made in code (`ClaudeDrawItems/sfx2.py`, `sfx4.py`; exported by `export_sounds.py`), except buy, which is cut from real CC0 recordings (`sfx_buy.py`), as are the failed tricks' and the sign's (`trick_signs/sfx_signs.py`). `sounds.json` maps clip frames to sounds (`clipEvents`, frames counted from 0) and lists state events, cooldowns and rules.
- **A cue's fields** (`SoundCue`): `frame`, `sound`, `chance` (default 1), `loudness` (times the volume, default 1), `everySec` (this cue at most once in N s), `quietEverySec` (also plays while he's quiet, at most once in N s).
- **Played now** (clip, frame):
  - idle fidgets: sniff (sniff, 1, at most once a minute), yawn (yawn, 1, at most every 5 min), step (`happy_feet` 60%, `happy_spin` at 1.5 loudness); the ear flick and head tilt are silent;
  - grab and fall: yip (`pick_up` and `regrab`, 0), whoosh (`fall_start`, 0), land (`land`, 0), ear_flap (`land`, 5, the head shake), whine (held over **6 s**, once per hold);
  - walking and jumping: step (`walk_loop` 0 and 8, `stop_walk` 4, only on the first walk of a low mood; `jump_forward` 8 and 9), whoosh (`jump_forward`, 3);
  - low mood: sad_whine (`look_turn`, 3) when he reaches you, at most every **10 min** (`SadWhineEvery`), never because the menu opened;
  - feeding: clunk (`bowl_lands`, 3), pour (`bowl_fill`, 8), chew (`eat_loop`, 2, every bite), lick (`lick_bowl`), scrape (`push_loop`, 0, once per meal by its cooldown);
  - his empty bowl: sniff (`bowl_hungry` 9, `bowl_ask_paw` 9 half the time), steps while he walks with it and asks, clunk (`bowl_put_down`, 23);
  - fetch: steps on `start_run`, `run_loop` and `stop_run`, whoosh and steps in `catch_high`, squeak on each catch frame, bounce (`ball_drop`, 4: that bounce is in the clip; silent when he drops the rope);
  - the flying ball: bounce at every landing (below);
  - petting: grumble (`pet_loop`, `pat_loop`, `belly_loop`, `pet_cursor_loop`, 20), sigh (`pet_end`, `pat_end`, `pet_cursor_end`, 6), land (`belly_start` 10, the roll), ear_flap (`belly_end` 14, the shake);
  - snacks: sniff (`snack_sit`, 2; `snack_crumbs`, 5), steps (`snack_turn`), biscuit, chew twice and gulp (`snack_crunch`, 10, 20, 32, 48);
  - tricks: pat (as you take his paw, `PawShaking.Taken`), land and ear_flap (`trick_roll` 9 and 24), the kiss's own cues (`kiss.json`);
  - a failed trick and the sign: raven, scratch, wall_claws, steps, land, sigh, ear_flap, boof and sad_whine on the `fail_` and `sign_` clips (`docs/clips/trick-signs.md`);
  - resting: sniff (`lie_down`, 1, 60%), steps while he turns (`lie_down`), sigh (`lie_down` 68, half the time; `doze_off` 10), yawn (`wake_up`, 5); asleep he's silent;
  - fetching a bone: sniff (`bone_idea`, 4), steps (`bone_trot_loop`, `bone_trot_stop`), growl (`bone_toss` 7, `bone_play_loop` 48, 40%), whoosh, steps and land while he tosses it, crunch (`bone_chew_loop`, `bone_play_loop`), tooth (`bone_taken` and `bone_taken_lying`, 0);
  - a present: paper (`ball_give`, 1), only when he gives a parcel; giving the ball is silent;
  - happy_bark (`happy_bark_once`, 2, and `sign_glad`, 82, at 0.7 loudness; below).
- **Quiet while he waits for you:** only cues with `quietEverySec` play (now a crunch of `bone_chew_loop` every 20 s), so he doesn't nag.
  - Bone: from the end of his first `bone_toss` or first lying loop until it's taken.
  - Empty bowl: from the end of the first `bowl_put_down` until Feed fills it.
  - Present: from the first `offer_wait_loop` until it's opened.
  - It covers his waiting clips (`bone_`, `bowl_`, `carry_`, `offer_`, `rope_`), so picking him up, petting or a trick still sounds. Taking the bone or parcel and filling the bowl always do.
  - `walk_loop` and `stop_walk` are always quiet, except on the first walk to you of a low mood.
  - After `BoredAfter` (3 min) without input those waiting clips are fully silent: nobody is there to hear them.
- **The ball bounces** each time it lands at **60** sprite px/s or faster (`BallHeardFromSpeed`). Loudness = that speed / **405** (`BallLoudestAtSpeed`, about a menu throw's first landing), at most 1.
- **Collecting** (`bone-collect.md`, `clothes-collect.md`): collect_fly as each flight starts, then collect_bone or collect_clothes on the first moment it has landed, for every piece of a costume.
  - collect_fly has no random pitch change: it lasts exactly as long as `BoneFlight` (2 s), so it ends as the piece lands.
  - Windows animations off: only the landing sound, at once.
  - Silent when the show is hidden under a fullscreen app (`FullscreenHiding.Covers`), also with Quiet in fullscreen games off.
- **Buying:** buy, once the moment bones are spent: snacks, a toy, a piece of clothing, a whole costume (once), a trick. Silent when there aren't enough bones.
  - No cooldown. Follows volume, mute and quiet times.
  - With clothes it plays together with collect_fly; neither waits for the other.
- **The trick sign** (`tricks.md`): sign_shake, sign_push, sign_rosette or sign_nail, and sign_drop at the times in `trick_sign.json`, with their own loudness. Silent while he's hidden; no new one starts once the sign is gone.
- **The meal gets quieter:** chewing falls evenly from 1 at the first bite to **0.45** (`LastBiteLoudness`) at the last.
- **One happy bark** (`happy_bark_once`, from idle, `look_back` first; `Performing.BarkHappily`):
  - **1 s** (`HappyBarkAfterLanding`) after "Clothing collected!" lands, once per costume (its first piece). Why the wait: so he doesn't bark over the landing sound;
  - after `wake_up`, when he slept **15 min** or longer (`WelcomeBarkAfterAsleep`) because you were away.
  - Busy, he barks once he's idle; held, falling, lying or asleep he skips it.
  - A trick he just learned has its bark in `sign_glad` instead.
- **Crunch** (his bone) plays at **0.35** loudness (`SoundLoudness`, on top of the user's volume), because it peaked much louder than the steps.
- **Still to come**, with their states: bark, pant.
- **Rules:** a random version, never the same one twice in a row; pitch varies by up to **±5%** (played slightly faster or slower; not collect_fly, nor the rulebook's opening, closing and bites: `rulebook.md`); each sound has a cooldown so repeats don't stack; loops make no sound of their own except paw steps.
- **Cooldowns** (`RondaSettings`, defaults from `sounds.json`): yip **2.5 s**, bark 1.5 s, happy_bark 1.5 s, boof 3 s, whine 10 s, sniff 3 s, yawn 8 s, sigh 8 s, growl 4 s, squeak 0.4 s, whoosh 0.5 s, land 0.5 s, grumble 10 s, scrape 60 s.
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
- **Core decides everything else:** `ClipPlayer.FrameStarted` → `SoundChooser` (the frame's cue and its chance, cooldown, version, pitch, loudness, the whine after 6 s held, quiet, mute) → `FrameSounds` gets the WAV bytes from `SoundLoader` (AvaloniaResource) → `ISoundOutput`. `SoundPlayer` turns a `SoundToPlay` into bytes, for frame sounds and the test bark (`SoundChooser.TestBark`: a random bark, never the same one twice in a row).
- `FrameSounds` hands `SoundChooser` a `SoundMoment` with each frame: is he waiting quietly (`BoneTrip`, `BowlTrip`), are his steps heard and has he reached you (`ComingToYou`), does he give a parcel (`BoneTrip`), how loud is this bite (`Feeding`).
- `Ball.Landed` gives each landing's speed (predicted landings don't count) → `SoundChooser.ForBounce`.
- `BoneShow` and `ClothesShow` tell when a flight starts and lands, and where (`TookOff`, `Landed`) → `FrameSounds` asks `FullscreenHiding.Covers` → `SoundChooser.ForCollect`. These sounds have no `clipEvents`.
- `TrickSign.Sounded` gives the sign's sounds → `SoundChooser.ForCollect`, hidden when he is.
- `Bones.Spent` (raised by `TrySpend`, which every purchase goes through) → `SoundChooser.ForCollect`, never counted as hidden.
- The sad whine and the paper aren't in `sounds.json`: their clips also play at other times, so `SoundChooser` adds them.
- The bark uses the tricks' state (`DoingTrick`), so nothing else starts meanwhile and he looks at you again after it when the menu is open.
- The cue map comes from `sounds.json`; cooldowns, the whine delay and the pitch range from `RondaSettings`; the volume is the user's.
- `ClipPlayer.ClipReplaced` restarts the frame schedule when a clip cuts in, so sounds timed to a clip's frames (the landing thump) stay in step.
- **`QuietTimes`** asks Windows only when a sound is about to play and keeps the answer for `QuietRecheckAfter` (2 s, `RecentAnswer`).
  - Fullscreen: `FullscreenFinder.Find` (`hiding.md`).
  - Calls: `WindowsMicrophone` reads Windows' microphone indicator from the registry (`HKCU\...\CapabilityAccessManager\ConsentStore\microphone`, packaged apps and `NonPackaged`; in use = `LastUsedTimeStart` set and `LastUsedTimeStop` 0).
  - Measured: about 0.1 ms and 0.9 ms.
