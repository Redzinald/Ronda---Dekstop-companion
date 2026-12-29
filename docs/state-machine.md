# State machine

This is the exact table to implement: states, transitions, priorities and the general timings. Each feature's own rules and timings are in `docs/features/` (wandering, drag and drop, feeding, ball and fetch, menu, petting, rest, fetching a bone, hiding, sound).

## States
| posture | state | sprite / clip | emote |
|---|---|---|---|
| standing | **idle** (the hub) | idle_loop + blink + fidgets | none |
| standing | walk | start_walk → walk_loop → stop_walk | none |
| standing | bark | bark | alert (!) |
| standing | happy | play bow | heart |
| standing | eating (`features/feeding.md`) | bowl_lands → eat_start → eat_loop × 40 → lick_bowl, where he stands | none |
| standing | pushing the bowl (part of the meal) | push_loop … → push_end, to the nearer edge; can't be grabbed or clicked | none |
| standing | ball_bow | play bow + ball on the floor | none |
| standing | ball_carry (fetch) | ball in mouth | none |
| standing (belly rub: on his back) | being petted (`features/petting.md`) | one kind, start → loop × n → end, where he stands: strokes (pet_), head pats (pat_), belly rub (belly_), or the cursor (pet_cursor_); the hand and hearts are in the strips | hearts (in the strips) |
| standing | fetching (`features/ball-and-fetch.md`) | start_run → run_loop × n → catch_high / catch_mid / catch_low → ball_hold_loop × 2 → ball_drop (or ball_give, or stop_run) | none |
| standing | waiting for your throw (`features/ball-and-fetch.md`) | wait_feet_start → wait_feet_loop × 2 → wait_bow_start → wait_bow_loop …, then wait_feet_end / wait_bow_end; the ball is in your hand | none |
| sitting | sit_focus | sit | timer |
| sitting | think | sit, head up | think (...) |
| sitting | look_camera | sit, face to the viewer (tongue variant too) | none |
| lying | bored (`Resting`; `features/rest.md`) | lie_down → rest_loop: lying awake, head up | none |
| lying | sleep (`Sleeping`; `features/rest.md`) | doze_off → sleep_loop / sleep_dream, chin on paws | zzz (in the strips) |
| standing | fetching a bone (`FetchingBone`; `features/bone-fetch.md`) | bone_idea → start_run → run_loop off the screen, gone 1.5–3 s | none |
| standing / lying | with the bone (`WithBone`; `features/bone-fetch.md`) | bone_trot_loop × 4–8 → bone_trot_stop → bone_hold_loop, then bone_toss, or bone_lie_down → bone_chew_loop / bone_play_loop × 3–6 → bone_get_up, over and over; the bone is in the strips. With a present (`features/presents.md`): carry_loop × 4–8 → carry_stop → ball_hold_loop, then offer_start → offer_loop × 2–5 → offer_wait_loop, over and over; the parcel is drawn over him | none |
| standing | fetching his bowl (`FetchingBowl`; `features/bowl-fetch.md`) | bowl_hungry → start_walk → walk_loop off the screen, gone 1.5–3 s | none |
| standing | with his bowl (`WithBowl`; `features/bowl-fetch.md`) | bowl_walk_loop × 3 or more → bowl_walk_stop → bowl_put_down, then bowl_ask_look / bowl_ask_paw, over and over; after the cursor: bowl_pick_up → bowl_walk_start → bowl_walk_loop × n → bowl_walk_stop | none |
| standing (roll over: on his back) | doing a trick (`DoingTrick`; `features/tricks.md`) | happy_spin or trick_roll, once; paw_up → paw_offer_loop → paw_hold_0..16 while you hold his paw → paw_down; where he stands. Backflip: start_run → run_loop × n → trick_flip off the side of the screen (too close: start_run → run_loop → stop_run away from it first). Kiss: start_run → run_loop × n → stop_run to the middle (not if he's near it) → kiss_turn → kiss_show (full screen) → kiss_wag. Being taught: that, or its fail_ clip (backflip after its run-up, kiss after kiss_turn), then the sign: idle_loop → sign_glad or sign_sad → sign_glad_over or sign_sad_over | none |
| sitting | having a snack (`Snacking`; `features/snacks.md`) | snack_sit → snack_look_0..8 (follows the biscuit on your cursor; snack_turn when it is behind him) → snack_take_0..8 → snack_crunch → snack_crumbs, or snack_up when you put it back | none |
| standing | with the rope (`WithRope`; `features/rope.md`) | rope_trot_loop × n → rope_trot_stop, to the cursor, then rope_offer_start → rope_offer_loop (rope_offer_up_ when it's above him); after a tug tug_win or tug_slip; the rope on the floor: start_run → run_loop × n → rope_pick | none |
| standing (hind legs, or off the floor) | tugging (`Tugging`; `features/rope.md`) | tug_start, then tug_loop / tug_shake / tug_back_loop / tug_slide_loop / tug_rear_loop / tug_hang_loop by where your hand is | none |
| standing | grabbing a window (`GrabbingWindow`; `features/window-grab.md`) | start_walk → walk_loop × n → stop_walk → window_spot → window_bite / window_rear_low / window_rear / window_jump → window_heave → window_walk_ start, loop × 2–5, stop (or window_back_ start, loop × 3–8, stop) → window_hold_loop → window_shake (half the time) → window_let_go | none |
| standing | playing with the squeaky duck (`PlayingWithDuck`; `features/duck.md`) | start_run → run_loop × n → stop_run → duck_stalk_start, then at random: sniffs it, stalks it, dives (duck_dive, half the time after duck_wiggle) or runs into duck_pick; with it: one random game after another; duck_sit_loop while you hold it | none |
| any | no gravity (`NoGravity`; `features/no-gravity.md`) | lift → float, then fly, paddle and the bounces by what he does; in your hand float, pull1 or pull2 (its own pictures and window) | none |
| any | dragged | hanging from the scruff | none |
| any | falling (after a drop, and at launch) | fall_start → fall_loop | none |

## Default timings (tweak in settings)
- Bored after **3 min** without input; asleep after lying **1 min**. The Rest button's nap: until his energy is 100, at least **5 min** (`NapAtLeast`).
- Happy lasts **1.5 s**; bark **~3 s** (repeats every 5 min while the gaming limit is exceeded); eating **30 s** (40 bites), then no meal for **6 h** (`MealEvery`); ball_bow and waiting for your throw last **10 s** without a throw.
- Energy, mood and bond: how fast they change is in `features/stats.md`. **Below 20** energy he is tired, at **0** he crashes and sleeps until **50** (`features/rest.md`). **Below 20** food he is too hungry for play, tricks, bone trips and window grabs (`features/feeding.md`).
- Clips play at **8 fps** unless they have their own `fps` in `ronda_anim.json` (walking: 16 fps; running, catching and jumping: 32 fps).
- A bone every **40 min** (`BoneEveryWhenLowest`) to **10 min** (`BoneEveryWhenHappiest`) by his mood, half as long for the first 3 of a day, and up to half as long with a strong bond (`features/bone-fetch.md`); he plays with it until you take it.
- Everything else lives with its feature in `docs/features/`: walking speed and wander habits (`wandering.md`), gravity, press vs drag and grab (`drag-and-drop.md`), the menu's pop and night look (`menu.md`), the meal (`feeding.md`), the ball and fetch (`ball-and-fetch.md`), fullscreen checks (`hiding.md`), sound cooldowns (`sound.md`). Click-through is checked every **30 ms** (`docs/tech-decisions.md`, Pet window).

## Ground
- Ronda always stands on the ground and walks along it. The ground is the bottom edge of his monitor's usable area: the top of the taskbar when the taskbar is at the bottom. With the taskbar at the top or side, or auto-hidden, it's still the bottom edge of the usable area.
- His near paws (sprite row 92, `docs/sprite-spec.md`) touch the ground.
- Being dragged, falling and landing: `docs/features/drag-and-drop.md`.

## Priority (when events clash)
dragged > bark > chat (look_camera / think) > focus > eating / play / petting > wander / idle. A lower event waits in a queue until the higher one ends.

## Transitions
"cut" = same posture, only the head or eyes change; no clip needed.

| from | event | to | clip |
|---|---|---|---|
| idle | wander timer, or a target (bowl, ball) | walk | start_walk |
| idle (menu closed), mood below 20 | the cursor is not above him (`features/coming-to-you.md`) | walk, until he is under the cursor | start_walk |
| idle, came to you | under the cursor, or at the edge nearest to it | idle, looking at you until the cursor moves away or his mood is 20 | look_turn → look_loop → look_back |
| walk | arrived / stopped | idle | stop_walk |
| walk | reached an edge with a monitor beyond | idle, on the next monitor | stop_walk → jump_forward |
| walk | reached the ball | ball_carry | stop_walk → pick_up_ball |
| walk | a ball is thrown | idle, then fetching | stop_walk |
| idle | a ball is thrown that he can reach | fetching | start_run (cuts idle_loop / idle_blink at once) |
| fetching | ball dropped, given to you, or the chase stopped | idle | ball_drop / ball_give / stop_run (each ends on the idle rest frame) |
| fetching | reached the edge with the ball on the monitor beyond | idle on the next monitor, then fetching again | stop_run → jump_forward |
| idle (menu closed) | you hold the ball (longer than a click, once per hold) | waiting for your throw | wait_feet_start (cuts idle_loop / idle_blink at once) |
| waiting for your throw | you throw | idle, then fetching | wait_feet_end / wait_bow_end at once, then start_run |
| waiting for your throw | no throw for 10 s | walk, away from the cursor | the current clip finishes → wait_bow_end (or wait_feet_end) → start_walk |
| idle (menu closed) | no input for 3 min | bored | lie_down |
| idle | "Rest" in the menu | bored, then sleep after lying 1 min | lie_down → rest_loop → doze_off |
| idle, energy below 20 | every third walk | bored, for 30–60 s | lie_down → rest_loop → get_up |
| idle (no ball he still fetches) | energy 0 | bored, then sleep at once, until energy is 50 | lie_down → doze_off |
| bored | energy 0 | sleep, until energy is 50 | doze_off |
| bored | any input (after "Rest" or a tired break: only a click) | idle | get_up |
| bored | lying for 1 min | sleep | doze_off |
| sleep | any input (after a crash: only energy 50; after "Rest": a click, or nap time over with someone at the PC) | idle | wake_up (gets up and stretches) |
| idle (menu closed, not hidden, no ball wanted) | every 10–40 min by his mood (sooner for the day's first 3 and with a strong bond), not too hungry, tired or sad, if a side edge has no monitor beyond | fetching a bone | bone_idea (cuts idle_loop / idle_blink at once) |
| fetching a bone | gone for 1.5–3 s | with the bone | bone_trot_loop |
| with the bone | a click on the bone (while he trots in: once he has stopped) | idle | bone_taken, or bone_taken_lying while lying (each cuts in at once and ends on idle) |
| with the bone, a present | a click on the parcel (while he trots in: once he has stopped) | idle | ball_give |
| falling, grabbed with the bone | reached the ground | idle, then with the bone | land → bone_hold_loop (ball_hold_loop with a present) |
| idle (menu closed, not hidden, PC in use, Walks around on) | hungry and Feed unlocked, energy 20 or more, a side edge has no monitor beyond; goes before coming to you | fetching his bowl | bowl_hungry (look_back first if he's looking at you) |
| fetching his bowl | gone for 1.5–3 s | with his bowl | bowl_walk_loop |
| with his bowl, standing on the floor | "Feed" in the menu | idle, then eating at once | the current clip finishes → bowl_fill |
| with his bowl, standing on the floor | "Pet", "Rest" or "Snacks" asked | idle, then that at once | the current clip finishes → that one's clip |
| idle after that, still hungry | (next frame) | with his bowl | bowl_ask_look |
| falling, grabbed with his bowl | reached the ground | idle, then with his bowl | land → bowl_put_down |
| with his bowl | not hungry any more, or energy below 20 | idle, without the bowl | the current clip finishes |
| idle (menu closed, not hidden, no ball wanted) | "Play rope" in the menu, no bone trip on, not too hungry or tired | with the rope, which flies from his paws | idle_loop until it lies still, then start_run |
| with the rope | you press on it | tugging | tug_start (cuts in at once) |
| tugging | you let go, Esc, Alt+Tab, or a fullscreen app | with the rope | tug_win at once |
| tugging | dragged 3000 px (hard tugs count for more), or further than he can follow | with the rope; it's in your hand | tug_slip at once |
| tugging | 2 s off the floor, or let go while he hangs | falling, without the rope | fall_loop |
| falling, a rope trip on | reached the ground | idle, then with the rope | land (the rope hangs from his mouth), then rope_hold_loop if he has it |
| with the rope | nobody took it for 3 s | with the rope, which lies on the floor | ball_drop → idle_loop (offering up: rope_offer_up_end → rope_offer_start first) |
| with the rope, dropped | you lift it and your hand is near his mouth | tugging | tug_start (cuts in at once) |
| with the rope, dropped | nobody took it for 10 s | idle, the rope is gone | idle_loop goes on |
| idle (menu closed, not hidden, no ball wanted) | energy 80 or more, no attention for 10 min, 30 min since the last window, someone at the PC, not too hungry, tired or sad, "Grabs windows" on, a window he can reach | grabbing a window | start_walk, or window_spot if he's there already (cuts idle_loop / idle_blink at once) |
| grabbing a window | he's done, or you take the window, click him, open the menu or turn the switch off, or a fullscreen app hides him | idle | window_let_go (cuts in at once); on his way there: stop_walk, or window_spot ends |
| idle | duck play starts (not connected yet: `features/duck.md`) | playing with the duck | not drawn yet |
| playing with the duck | nobody touched the duck for 30 s (not counted while you hold it) | idle, the duck is gone | the whole game or hunt finishes |
| idle | focus timer started | sit_focus | sit_down |
| sit_focus | timer finished | happy | stand_up → bow_down |
| sit_focus | timer cancelled | idle | stand_up |
| idle | chat opened | look_camera | sit_down |
| sit_focus | chat opened | look_camera | cut |
| look_camera | message sent | think | cut |
| think | reply arrived | look_camera | cut |
| look_camera / think | chat closed | idle (or sit_focus if a timer is running) | stand_up (or cut) |
| idle | reminder due, or gaming limit hit | bark | cut |
| sitting / lying state | reminder due, or gaming limit hit | bark | stand_up / get_up (wake_up first if asleep) |
| bark | ~3 s, or you click him | the state before it | cut, or that posture's clip |
| idle | task done | happy | bow_down |
| idle | "Pet" in the menu | being petted | a random kind's start: pet_start, pat_start or belly_start (no belly_start while a ball needs him); look_back first if he's looking at you |
| idle (menu closed) | the cursor rubs his head | being petted | pet_cursor_start |
| being petted | a loop ends, more loops due ("Pet" again, or still rubbed for the cursor kind) | being petted | the same kind's loop |
| being petted | the end clip's last frame starts | idle | pet_end / pat_end / belly_end / pet_cursor_end (each ends on the idle rest frame) |
| idle | asked for a trick he knows, or being taught one | doing a trick | paw_up, happy_spin, trick_roll, high_five_start or start_run (backflip, kiss; kiss_turn near the middle); a failed give paw, spin, roll over or high five: its fail_ clip; look_back first if he's looking at you |
| doing a trick (backflip) | no side of his monitor is free any more as he sets off | idle, not counted | the current clip finishes |
| doing a trick (kiss) | Esc, or a fullscreen app on his monitor | idle, not counted | idle_loop at once |
| doing a trick (being taught) | a fullscreen app on his monitor | idle, not counted, the result stays | idle_loop at once, the sign and the raven are gone |
| doing a trick (being taught) | the sign is up | doing a trick | sign_glad or sign_sad (cuts idle_loop), then its _over clip as the sign drops |
| doing a trick (being taught) | the last frame of the _over clip starts | idle; learned: a snack is offered if there's one left | the same clip (ends on the idle rest frame) |
| doing a trick he knows | the clip's last frame starts | idle; a snack is offered if there's one left (`docs/features/snacks.md`) | the same clip (ends on the idle rest frame) |
| idle (no fullscreen app, a snack left) | "Snacks" in the menu, or a right click while a trick's snack offer is open | having a snack | snack_sit; look_back first if he's looking at you |
| having a snack, waiting | the biscuit is at his mouth | having a snack, eating | snack_take_N at once → snack_crunch → snack_crumbs |
| having a snack, waiting | a click, 30 s, or a fullscreen app | having a snack, getting up | his head goes level → snack_up (after snack_sit or snack_turn if one plays) |
| having a snack | the last frame of snack_crumbs or snack_up starts | idle | the same clip (ends on the idle rest frame) |
| happy | 1.5 s | idle | bow_up |
| idle | "Feed" in the menu | eating, where he stands | bowl_lands |
| eating | bowl licked | pushing the bowl (ignores touch) | push_loop |
| pushing the bowl | bowl pushed off the screen | idle | push_end (ends on the idle rest frame) |
| idle | "Play" in the menu | ball_bow | bow_down |
| ball_bow | ball thrown | walk (runs) → ball_carry | jump_up |
| ball_bow | no throw for 10 s | idle | bow_up |
| ball_carry | brought back to you | ball_bow | drop_ball → bow_down |
| any on the ground but pushing the bowl | a double click, in the whole Astronaut costume | no gravity (what he was doing ends as if he was picked up) | lift (cuts in at once) |
| no gravity | you press and drag him, or let go | no gravity (a drag here isn't "dragged") | float / pull1 / pull2, then he flies |
| no gravity | a double click, a costume piece comes off or changes colour, or a fullscreen app hides him | falling, once he has turned upright | fly while he turns → fall_loop |
| any but pushing the bowl and no gravity | drag starts | dragged | pick_up (regrab if falling) |
| dragged | dropped | falling | fall_start |
| falling | reached the ground | idle | land |

## Transition clips

The clips that exist, with their frames: `docs/clips/` and `ronda_anim.json`. Still to draw, for states that aren't built: `sit_down` / `stand_up` (standing to sitting), `bow_down` / `bow_up` (idle to happy or ball_bow), `jump_up`, `pick_up_ball`, `drop_ball` (ball play).

## Rules
- Switch clips only at the end of a loop cycle, or at a clip's last frame (the nine snack_look loops are in step, and so are the 17 paw_hold loops, so they swap on any frame; taking his paw starts paw_hold_6 at once). Every clip starts and ends on its state's rest frame.
- start_walk → walk_loop (repeat) → stop_walk → idle_loop is one fixed chain; stop only at the end of a trot cycle.
- One-shot states (bark, happy, eating) return to the state they came from by themselves.
- Facing: walking right mirrors the sprites. He turns only at idle, never mid-stride; waiting for your throw he also turns with the ball, and with a snack by snack_turn.
- Facing while dragged: `docs/features/drag-and-drop.md`.
