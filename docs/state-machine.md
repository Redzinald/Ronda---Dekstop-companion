# Ronda state machine (v1, 2026-11-30)

Visual map: the whiteboard artifact "Ronda state map". This doc is the exact table to implement.

## States
| posture | state | sprite / clip | emote |
|---|---|---|---|
| standing | **idle** (the hub) | idle_loop + blink + fidgets | none |
| standing | walk | start_walk → walk_loop → stop_walk | none |
| standing | bark | bark | alert (!) |
| standing | happy | play bow | heart |
| standing | eating (built 2026-12-19, `Feeding`) | bowl_lands → eat_start → eat_loop × 40 → lick_bowl, where he stands | none |
| standing | pushing the bowl (part of the meal) | push_loop … → push_end, to the nearer edge; can't be grabbed or clicked | none |
| standing | ball_bow | play bow + ball on the floor | none |
| standing | ball_carry (fetch) | ball in mouth | none |
| standing | fetching (built 2026-12-22, `Fetch`) | start_run → run_loop × n → catch_high / catch_mid / catch_low → ball_hold_loop × 2 → ball_drop (or ball_give, or stop_run) | none |
| sitting | sit_focus | sit | timer |
| sitting | think | sit, head up | think (...) |
| sitting | look_camera | sit, face to the viewer (tongue variant too) | none |
| sitting | tired | sit, yawning | sweat |
| lying | bored | lying, chin on paws | sigh |
| lying | sleep | lying, head tucked | zzz |
| any | dragged | hanging from the scruff | none |
| any | falling (after a drop, and at launch) | fall_start → fall_loop | none |

## Default timings (tweak in settings)
- Bored after **3 min** without input; sleep after **5 more min**.
- Wander (built 2026-12-14): how often and how far depends on the energy level the user picks (table in Wandering); never past the screen edge. The wait starts again each time he becomes idle (after a walk or a landing). Where he goes: see Wandering.
- Walking speed: **2 sprite px a frame at 16 fps** while trotting (32 px/s at 1x). Start and stop ease in and out: start moves 0.5, 0.5, 1, 1, 1.5, 1.5 px; stop moves 1.5, 1.5, 1, 1, 0.5, 0.5, 0, 0 px. Every other clip stays at 8 fps.
- Happy lasts **1.5 s**; bark **~3 s** (repeats every 5 min while the gaming limit is exceeded); eating **30 s** (40 bites, see Feeding), then no meal for **6 h** (`MealEvery`); ball_bow waits **10 s** for a throw.
- Energy: starts at 100. A focus minute costs 1, a finished task 5. **Below 20** he gets tired at the next safe moment, crashes **~10 s** later, and sleeps **10 min**, then energy is back to 100.
- Gravity (`RondaSettings.Gravity`): **1500 sprite px/s²**, accelerating from a standstill (about 0.75 s from the top of a 1080p screen at 2x). The v0.7 sprite README suggests 2200 screen px/s²; we keep 1500 sprite px/s² (decided 2026-12-05).
- Press vs. drag (2026-12-17): a press alone doesn't lift him. He's picked up once the pointer moves **2 sprite px** (`DragStartDistance`; 4 screen px at 2x, the same distance Windows uses to start a drag) with the button held. A press released without that, within **250 ms** (`ClickMaxDuration`, from `docs/menu/MENU_SPEC.md`), is a click: it leaves him where he is and opens or closes his menu (built 2026-12-17). A longer press that doesn't move does nothing. Caught mid-air, he's grabbed straight away.
- Grab: the window stays put where he's picked up, then slides so his scruff is under the cursor over **0.3 s** (`GrabOffsetFade`; the offset fades as e^(−t/0.3 s)). While held, `dragged_blink` replaces one swing every **3–6 swings**. While falling, the window moves **once per screen refresh** (144 times a second on a 144 Hz screen); sprite frames stay at 8 fps.
- Menu (built 2026-12-17, step 1 of `docs/menu/MENU_SPEC.md`): pops in over **0.32 s** and out over **0.18 s** (`MenuPopIn`, `MenuPopOut`). While it's open he starts no walks. A walk he's on stops at the next step that `stop_walk` can follow without his legs jumping: after `walk_loop` frame 14, 15, 0, 1, 2 or 3 (`StopWalkCanFollowFrames`, changed 2026-12-17), so within 0.6 s and 0.2 s on average, instead of finishing the 1 s trot cycle. Cutting in mid-stride would swap his leg pairs in one frame. If he's still in `start_walk`, `stop_walk` follows it. The wait for the next walk starts again when the menu closes. Starting a drag closes it (`CloseMenuOnDrag`). Night look from **20:00 to 7:00** local time (`NightStarts`, `NightEnds`), checked every minute.
- Click-through: the cursor is checked every **30 ms** to decide whether his window catches the mouse (only on his body, or while dragged).
- Fullscreen (decided 2026-12-22, per monitor since later that day): while a fullscreen app is in front (a game, a fullscreen video, a presentation) he's hidden if he's on the same monitor as it (his frame's centre is on it), always (no setting). In front means on top on that monitor (changed 2026-12-22): a game still running behind a browser or an editor on the same monitor doesn't count, so he stays; a game on one monitor while you work on the other still does. Each monitor counts on its own, so a game on one and a fullscreen video on the other hide him on both. On another monitor he stays. He doesn't jump onto the monitor with the fullscreen app (it counts as no monitor there, so he stops short at the edge), and neither does the ball; dragged or carried there, he or the ball hides. The ball hides by the same rule, on its own (its centre). His sounds follow Quiet in fullscreen games wherever he is: sound isn't tied to a monitor. Checked every **1 s** (`FullscreenCheckInterval`); he comes back within a second after it. Hiding closes his menu at once, without the pop-out. He isn't hidden while held. Everything else keeps going out of sight (a walk or a meal goes on), so he may come back somewhere else. His sounds while hidden follow Quiet in fullscreen games.
- Sounds (`RondaSettings`, defaults from `sounds.json` v0.8): cooldowns yip **2.5 s**, bark 1.5 s, happy_bark 1.5 s, boof 3 s, whine 10 s, hm 6 s, sniff 3 s, yawn 8 s, sigh 8 s, growl 4 s, squeak 0.4 s, whoosh 0.5 s, land 0.5 s. He whines once per hold after **6 s** held. Per-sound loudness (`SoundLoudness`, on top of the user's volume): crunch **0.35**. Volume **50%** by default (the user's setting), pitch varies by up to **±5%**.

## Ground (decided 2026-12-01)
- Ronda always stands on the ground and walks along it. The ground is the bottom edge of his monitor's usable area: the top of the taskbar when the taskbar is at the bottom. With the taskbar at the top or side, or auto-hidden, it's still the bottom edge of the usable area.
- His near paws (sprite row 92, `docs/sprite-spec.md`) touch the ground.
- At launch (changed 2026-12-05) he appears in the middle of the screen and drops onto the ground below, in the hanging pose, then stands up (same fall as after a drag).
- While dragged (v0.7, built 2026-12-05): grabbed while standing plays `pick_up`, grabbed while falling plays `regrab`, then `dragged_loop`. He hangs from the current frame's scruff `anchor` (per frame in `ronda_anim.json`, (47,28) on the loop) under the cursor. The current frame's `lowestRow` can touch the ground but never go below it: he can't be dragged onto or behind the taskbar. The ground used is the one of the monitor under the cursor.
- Gravity: when dropped (or at launch) he plays `fall_start`, then `fall_loop`, and falls straight down to the ground of the monitor he's on. When the current frame's `lowestRow` reaches the ground, he snaps so his standing paws (row 92) are on it and plays `land`, which ends on the idle rest frame, then `idle_loop`. Grabbing him mid-fall catches him (dragged has the highest priority). Speed and smoothness: see Default timings.

## Wandering (built 2026-12-14)
- The user picks one of five energy levels in Settings (`RondaSettings.WanderHabits`, default High). One trot cycle is 1 s and 32 sprite px (64 screen px at 2x). A new level applies straight away: the wait already spent counts, and a walk he's on is finished first.

| energy level | rests between walks | trot cycles per walk | about, at 2x |
|---|---|---|---|
| Strong | 3–8 s | 12–26 | 800–1700 px |
| High (default) | 8–20 s | 6–14 | 400–900 px |
| Medium | 15–40 s | 3–8 | 200–550 px |
| Low | 40–90 s | 2–4 | 150–300 px |
| Very low | 2–4 min | 1–2 | 90–150 px |

- If both sides have room for the level's shortest walk, he picks left or right at random; otherwise he goes to the side with more room. If not even one cycle fits, he stays and waits again.
- Blinks and fidgets aren't counted down while he walks, so he doesn't yawn the moment he stops.
- The walk is shortened to the cycles that fit between his window and the edge of his monitor's usable area, and the next walk goes back the other way.
- Jumping to the next monitor (changed 2026-12-22; he used to never cross by himself): if another monitor is right beyond the edge he walks toward (its usable area touches that edge and covers his floor height: its top is above his floor and its bottom is at his floor or lower), he jumps across instead of stopping short. Such a side counts as long enough when he picks a direction. If his walk would reach the edge, he walks the whole trot cycles that fit before his front paws are at the edge (his leading front paw, x **34.5** in his 96 px frame facing left, 61.5 facing right), then `stop_walk` and `jump_forward`; already that close, he jumps straight from where he stands. A walk that ends before the edge is an ordinary walk. The window moves by the jump's `movePxPerFrame` as each frame ends, like walking. Whole trot cycles leave him 0–32 sprite px short of the edge, so the leap is stretched by that much (only the flight frames move, so planted paws never slide) and he lands where a jump from the edge would put him. A lower floor on the new monitor is reached in four equal steps after frames 4–7. After landing his floor is the new monitor's, and he's idle. The menu opening mid-jump lets the jump finish; before it, the walk stops as usual and he doesn't jump.
- He finishes the current idle cycle (or fidget), turns, then plays start_walk.
- The window moves by each frame's `movePxPerFrame` as that frame ends, in step with the pictures and not on every screen refresh, so his planted paws don't slide.
- Grabbing him stops the walk at once; after landing he doesn't finish it.

## Feeding (built 2026-12-19)
- "Feed" in the menu asks for a meal (`Core/Feeding/Feeding.Serve`) and closes the menu. It's ignored while he eats or pushes the bowl, is held or falls, and for **6 h** after his last meal (see below). If he's walking, the meal starts once he's idle again. (Changed 2026-12-19: he used to walk to the edge first; now he eats where he stands.)
- At the next clean moment (the current idle cycle or fidget ends; if he was looking at you, `look_back` first) the bowl lands where he stands: `bowl_lands` (the bowl drops in front of him), `eat_start`, `eat_loop` × **40** (`FeedBites`; one crumb a loop on `biteOnFrame`, so 40 × 6 frames at 8 fps = **30 s**), `lick_bowl`. As the bowl lands he faces the **nearer** edge of his monitor's usable area, so the bowl is on that side.
- Then he pushes the bowl all the way to that edge: `push_loop` (2 px a frame, 16 sprite px a second) until his frame is **15 sprite px** or less from the edge (`PushEndWithin`), checked as each loop's last frame starts, then `push_end`: the bowl slides off the screen, and its last frame is the idle rest frame, so he's idle again (`MealDone`). From the middle of a 1920 px screen at 2x that's about 27 s of pushing.
- He moves by each frame's `movePxPerFrame` as that frame ends, like walking.
- While eating (state `Feeding`), grabbing him ends the meal at once and the bowl goes away; a click opens the menu. Once the push starts (state `Pushing`, event `PushStarted`), he can't be disturbed: presses, drags and clicks on him are ignored until the bowl is gone (`PetStateMachine.IgnoresTouch`). While he eats or pushes he doesn't wander or turn to look at you; if the menu is still open when the meal ends, he turns to you again.
- One meal every 6 hours (built 2026-12-22, `Core/Feeding/Hunger`): the **6 h** (`MealEvery`) start with his 40th bite, so a meal cut short by a grab doesn't count. The time of his last meal is saved in `%APPDATA%\Ronda\pet.json` (`PetMemory.LastMealAt`), so a restart doesn't reset it. If the PC clock is set back before that time, he's hungry again. Until then the menu's Feed tile is greyed out (disabled, grey icon) and says "Feed in 5 h 42 min" (rounded up to the minute; "Feed in 42 min" under an hour), refreshed every **1 s** while the menu is open (`HungerCheckInterval`). Snacks will be a separate action (not designed yet).
- Energy (+10 while eating, `docs/menu/MENU_SPEC.md`) comes later, with the energy meter.

## Ball (thrown, gravity and bounces built 2026-12-22)
- "Play ball" in the menu asks for a throw (`Core/Play/BallPlay.Request`) and closes the menu. As soon as he stands idle again (idle_loop or idle_blink, so after look_back; not while he walks, eats or fetches) he turns to the side of his monitor's usable area with more room, and the ball (`ball_red.png`, 9 sprite px) appears on the floor just in front of his front paws (its left edge at x **16** of his 96 px frame facing left, `SpriteFacts.BallStartLeft`; mirrored facing right) and is thrown that way. A new press throws again from his paws; the old ball is gone.
- Three kinds of throw (2026-12-22), picked at random, equally often (`BallThrowWeights`, keyed by the catch each is meant for): **high** (for `catch_high`), **head height** (for `catch_mid`) and **low** (the ordinary bouncing throw below, picked up with `catch_low`). The high and head-height throws are worked out backwards from the catch (`CatchPlanner.AimFor`): where his mouth will be on the catch frame if he runs `start_run` + **1** `run_loop` (`AimedThrowLoops`) with a stride picked at random between **0.85** and **1.2** of his normal one (`AimedStrideMin`/`Max`, so throws land nearer or farther each time and he has to adjust), and how long that takes; the ball is launched so its centre is exactly there at that moment (the 1 ms steps' gravity included). At 2x that is a lob about 650 px high caught at the top of his leap 1.25 s later, or a toss about 215 px high caught at head height after 0.69 s. If he wouldn't have room to run and land on that side, it's the low throw instead.
- The throw (`Core/Play/Ball`, in sprite px, ×2 on screen): it rises **55 px** (`BallThrowHeight`, 110 px at 2x) and first lands **170 px** away (`BallThrowDistance`, 340 px at 2x), with the same gravity as Ronda (`Gravity`, 1500 sprite px/s²), so the first hop takes about 0.54 s. Each bounce keeps **0.6** of its upward speed (`BallBounce`) and **0.7** of its sideways speed (`BallSpeedKeptOnBounce`). Once a bounce would be slower than **60 px/s** (`BallRollsBelowSpeed`) it rolls instead and slows by **400 px/s²** (`BallRollFriction`) until it stops. At the left and right edges of the usable area it bounces back, keeping **0.6** of its speed (`BallWallBounce`), unless another monitor is right beyond that edge (changed 2026-12-22): if that monitor's usable area touches the edge and covers the ball's height where it crosses (`Core/Ground/MonitorBeyond`, the same test as Ronda's jump but for the ball's own top and bottom), the ball goes on to it and from then on uses its floor, edges and ceiling (a lower floor there: it falls to it). The top of the usable area is a ceiling (2026-12-22): the ball bounces down off it, keeping **0.6** of its speed, so a hard fling never takes it off the screen. It never leaves the screens. From the middle of the screen at 2x: hops of 110, 39, 14 and 5 px, at rest about 580 px from where it started, after about 1.4 s.
- The floor is the bottom of the usable area, like Ronda's. The ball is simulated in **1 ms** steps (`BallSimulationStep`), so it moves the same at any frame rate; a frame longer than **50 ms** (`BallLongestFrame`) counts as 50 ms, so it doesn't jump after a pause.
- Grabbing it (2026-12-22): a press on the ball picks it up at once (no click to tell apart), and it follows the cursor from where it was grabbed, inside the usable area of the monitor under the cursor (never below its floor), so it can be carried to another monitor. While held it doesn't fly. Let go, it flies on at the speed the cursor moved over the last **60 ms** (`BallFlingMeasuredOver`), at most **1500 px/s** (`BallMaxFlingSpeed`, 3000 screen px/s at 2x), then falls, bounces and rolls as above. Held still, it just drops.
- It stays where it stops.

## Fetch (built 2026-12-22, `Core/Play/Fetch`, `CatchPlanner`)
- Every throw counts, from the menu or yours (letting go of the ball after grabbing it, even held still); his own drop doesn't. After a throw he wants the ball: if he's walking he stops (stop_walk), and as soon as he's idle on idle_loop or idle_blink with his menu closed he sets off. `start_run` cuts the idle clip at once (like look_turn), so a throw from the menu and the run start on the same frame.
- He always goes for the ball, near or far (changed 2026-12-22). A chase is `start_run`, any number of `run_loop`s (none included), then the catch clip: with no stride between, `start_run` leads straight into the catch, a pounce for a ball right in front of him (`start_run`'s launch flows into the braking pose `catch_mid` and `catch_low` start from, and into `run_loop`'s first pose, which `catch_high` starts from). One stretch covers the whole chase, catch clip included, so the leap's length adapts too.
- He runs first and works out the catch only near the end (changed 2026-12-22, so it doesn't look worked out in advance). Setting off, if a catch fits within **3** strides (`FetchCommitStrides`) that can't wait until he's running (a pounce always; otherwise if it no longer fits from the end of `start_run` at the normal pace), he commits at once and turns that way. Otherwise he turns toward where the ball is now (its centre against his frame's centre) and runs at his own pace (`start_run`, then `run_loop`s at the normal stride), if he has room for `start_run`, a stride and `stop_run`. From standing still the stride may shrink as far as needed so no distance is left out: a pounce stretches from **0** to **2** (`PounceStretchMax`), and the shortest stretch for one or two strides is lowered to meet the longest reach of one fewer (about 0.49 for one stride and 0.71 for two with `catch_low`), so every distance has a chase.
- At the start of each stride (`run_loop` frame 0) he looks at the ball's predicted path, frame by frame for the next **6 s** (`FetchLookAhead`, the same physics: bounces, walls, ceiling, monitors), and asks whether he could catch it after this stride or the next one or two (**3** strides at most, `FetchCommitStrides`; at least the current one, the clips' rule). A catch fits when, on the frame its catch frame would start, the ball is at that catch's height (within **8 sprite px**, `CatchPlanReach`, of the frame's `ballY` for `catch_high` and `catch_mid`; for `catch_low`, no higher than that, so anything on the ground) and a stretch between **0.8** and **1.25** (`RunStretchMin`/`Max`) of the rest of the chase puts his mouth (`ballX` on the catch frame) exactly on it, ending the catch clip inside the usable area (`CatchPlanner.Plan`; the earliest catch wins, then the stretch nearest 1). He commits as late as he can: if the catch also fits from the next stride at the normal pace, he runs this stride normally and decides again. Committed, the remaining strides and the catch clip take the stretch. Three strides is the least that always works once running: with one or two, a resting ball can fall between what one stretched stride and two can reach, and he'd run past it.
- No catch fits yet: he runs another normal stride while the ball will still be ahead of his mouth after it and he has room for it and `stop_run`; otherwise `stop_run`, and he turns and sets off again once idle (it counts as a try). A ball still bouncing where no catch fits yet: he runs toward it if it's more than two strides ahead, otherwise he waits, standing, until one fits (it comes low enough, or rests).
- A resting ball his mouth can't reach exactly (against a screen edge, where his frame would leave the screen, or lying under him): he gets as close as he can (stretch clamped, down to a pounce on the spot) and the ball snaps the rest of the way into his mouth on the catch frame, if that's no more than **32 sprite px** (`CatchReach`). Exact catches always come first; the snap is only for a ball that has stopped.
- On the catch frame the ball goes in his mouth if it's within **32 sprite px** (`CatchReach`) of it and it's still the throw he chased. Then it follows his mouth (`ballX`/`ballY` of every frame), he holds it for **2** `ball_hold_loop`s (`BallHoldLoops`, 3 s), plays `ball_drop`, and the ball stays where that clip puts it, on the floor in front of him. A miss: the clip plays out and he tries again, at most **3** times for one throw (`FetchTries`).
- Grab the ball while he runs: he stops (`stop_run` after the current stride). Throw it again while he runs: at the start of his next stride he decides again, as above, for the new throw (keeping his direction; if it's behind him, `stop_run`, then he sets off again once idle). Take it from his mouth: `ball_give` (at once from `ball_hold_loop`; after the catch clip if he's still in it; during `ball_drop` he just finishes). Pick him up: he drops it (it falls), and the fetch is over.
- The ball on another monitor (added 2026-12-22, `Core/Play/EdgeRunPlanner`): if where the ball will be in **6 s** (the end of its predicted path) is past one side of his monitor, and a monitor right beyond that side covers his floor height (the same rule as wandering's jump; a fullscreen monitor isn't one), he runs to that edge and jumps across: `start_run`, `run_loop`s, `stop_run` (it ends on the idle rest pose `jump_forward` starts from), then `jump_forward`. The run's stretch (**0.8**–**1.25**, up to **2** with no stride between) is solved so that after `stop_run` his leading front paw (x **34.5** facing left, 61.5 facing right) is right at the edge; when no stride count fits exactly he stops short and the leap is stretched by the rest, as in wandering (at most about 70 sprite px, when the edge is just under one stride and a dash away). His paws already at the edge: he jumps from where he stands. Only if the ball will still be beyond that side when he lands (the path at his landing frame); a ball that will come back onto his monitor first he chases there. A catch on his own monitor always comes first. When running, he checks this at the start of each stride (only toward the way he runs; he finishes the current stride, and if the edge is closer than that stride and `stop_run`, the stride shrinks so he doesn't run past it). Standing, he runs first like any chase if he has room for two strides, and decides at the first stride. The leap and the lower or higher floor are the same as wandering's (`Core/Wander/JumpAcross`, shared). After landing he's idle on the new monitor and sets off again from there (a jump isn't a try), so a ball two monitors away takes two jumps. Grab the ball while he runs to the edge: he stops as usual; once in `stop_run` or the jump he finishes it.
- He doesn't bring it back to you yet (`carry_*`, `offer_*` aren't used).

## Priority (when events clash)
dragged > bark > chat (look_camera / think) > focus > eating / play > wander / idle. A lower event waits in a queue until the higher one ends.

## Transitions
"cut" = same posture, only the head or eyes change; no clip needed.

| from | event | to | clip |
|---|---|---|---|
| idle | wander timer, or a target (bowl, ball) | walk | start_walk |
| walk | arrived / stopped | idle | stop_walk |
| walk | reached an edge with a monitor beyond | idle, on the next monitor | stop_walk → jump_forward |
| walk | reached the ball | ball_carry | stop_walk → pick_up_ball |
| walk | a ball is thrown | idle, then fetching | stop_walk |
| idle | a ball is thrown that he can reach (built 2026-12-22) | fetching | start_run (cuts idle_loop / idle_blink at once) |
| fetching | ball dropped, given to you, or the chase stopped | idle | ball_drop / ball_give / stop_run (each ends on the idle rest frame) |
| fetching | reached the edge with the ball on the monitor beyond (2026-12-22) | idle on the next monitor, then fetching again | stop_run → jump_forward |
| idle | no input for 3 min | bored | lie_down |
| bored | any input | idle | get_up |
| bored | 5 more min without input | sleep | doze_off |
| sleep | any input, or nap time over | idle | wake_up (stretch) → get_up |
| idle | focus timer started | sit_focus | sit_down |
| sit_focus | timer finished | happy | stand_up → bow_down |
| sit_focus | timer cancelled | idle | stand_up |
| sit_focus | energy below 20 | tired | cut |
| tired | ~10 s | sleep | crash (sit → lie, eyes close) |
| idle | chat opened | look_camera | sit_down |
| sit_focus | chat opened | look_camera | cut |
| look_camera | message sent | think | cut |
| think | reply arrived | look_camera | cut |
| look_camera / think | chat closed | idle (or sit_focus if a timer is running) | stand_up (or cut) |
| idle | reminder due, or gaming limit hit | bark | cut |
| sitting / lying state | reminder due, or gaming limit hit | bark | stand_up / get_up (wake_up first if asleep) |
| bark | ~3 s, or you click him | the state before it | cut, or that posture's clip |
| idle | petted (click), task done | happy | bow_down |
| happy | 1.5 s | idle | bow_up |
| idle | "Feed" in the menu | eating, where he stands | bowl_lands |
| eating | bowl licked | pushing the bowl (ignores touch) | push_loop |
| pushing the bowl | bowl pushed off the screen | idle | push_end (ends on the idle rest frame) |
| idle | "Play" in the menu | ball_bow | bow_down |
| ball_bow | ball thrown | walk (runs) → ball_carry | jump_up |
| ball_bow | no throw for 10 s | idle | bow_up |
| ball_carry | brought back to you | ball_bow | drop_ball → bow_down |
| any but pushing the bowl | drag starts | dragged | pick_up (regrab if falling) |
| dragged | dropped | falling | fall_start |
| falling | reached the ground | idle | land |

## Transition clips
| clip | from → to | status |
|---|---|---|
| start_walk (6 frames, 16 fps) | idle → walk | done (v0.5) |
| walk_loop (16 frames at 16 fps, trot) | walking | done (v0.5) |
| stop_walk (8 frames, 16 fps) | walk → idle | done (v0.5) |
| jump_forward (14 frames, 16 fps) | idle → idle on the next monitor (wandering, and fetching a ball on that monitor) | done (2026-12-22) |
| sit_down / stand_up | standing ⇄ sitting | to do |
| lie_down / get_up | standing ⇄ lying | to do |
| doze_off / wake_up | bored ⇄ sleep (wake_up includes a stretch) | to do |
| crash | tired (sit) → sleep (lie) | to do |
| look_turn (6 frames) / look_loop + look_blink (12 each, loop) / look_back (6) | idle ⇄ looking at you while the menu is open: the head eases round to face you, he watches you (a blink every 3–6 s), and turns back when it closes. look_turn may start at once from idle_loop/idle_blink, look_back at once from look_loop/look_blink (both start on the matching pose) | done (2026-12-17) |
| bow_down / bow_up | idle ⇄ happy / ball_bow | to do |
| bowl_lands, eat_start / lick_bowl, push_loop, push_end | idle → eating → idle (see Feeding) | done (2026-12-19) |
| pick_up / regrab / fall_start / land | any → dragged → falling → idle | done (v0.7) |
| jump_up, pick_up_ball, drop_ball | ball play | to do |
| start_run (2), run_loop (8, loop), stop_run (4), all 16 fps | idle → fetching (running) → idle | done (2026-12-22) |
| catch_high (18), catch_mid (4), catch_low (6), 16 fps | running → holding the ball; each follows a full run_loop | done (2026-12-22) |
| ball_hold_loop (12, 8 fps, loop), ball_drop (12), ball_give (8) | holding → idle | done (2026-12-22) |

## Rules
- Switch clips only at the end of a loop cycle, or at a clip's last frame. Every clip starts and ends on its state's rest frame.
- start_walk → walk_loop (repeat) → stop_walk → idle_loop is one fixed chain; stop only at the end of a trot cycle.
- One-shot states (bark, happy, eating) return to the state they came from by themselves.
- Facing: walking right mirrors the sprites. He turns only at idle, never mid-stride.
- Facing while dragged (decided 2026-12-01): he turns to face the way he's being dragged once the cursor has moved **4 sprite px** the other way (smaller wiggles are ignored). The picture is mirrored around the middle of his window, and the window shifts so his (mirrored) scruff stays under the cursor. He keeps that facing after the drop: he falls and lands facing that way.
