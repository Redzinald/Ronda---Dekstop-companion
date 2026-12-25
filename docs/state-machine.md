# Ronda state machine (v1, 2026-11-30)

Visual map: the whiteboard artifact "Ronda state map". This doc is the exact table to implement: states, transitions, priorities and the general timings. Each feature's own rules and timings are in `docs/features/` (wandering, drag and drop, feeding, ball and fetch, menu, petting, rest, fetching a bone, hiding, sound).

## States
| posture | state | sprite / clip | emote |
|---|---|---|---|
| standing | **idle** (the hub) | idle_loop + blink + fidgets | none |
| standing | walk | start_walk → walk_loop → stop_walk | none |
| standing | bark | bark | alert (!) |
| standing | happy | play bow | heart |
| standing | eating (built 2026-12-19, `features/feeding.md`) | bowl_lands → eat_start → eat_loop × 40 → lick_bowl, where he stands | none |
| standing | pushing the bowl (part of the meal) | push_loop … → push_end, to the nearer edge; can't be grabbed or clicked | none |
| standing | ball_bow | play bow + ball on the floor | none |
| standing | ball_carry (fetch) | ball in mouth | none |
| standing (belly rub: on his back) | being petted (built 2026-12-22, `features/petting.md`) | one kind, start → loop × n → end, where he stands: strokes (pet_), head pats (pat_), belly rub (belly_), or the cursor (pet_cursor_); the hand and hearts are in the strips | hearts (in the strips) |
| standing | fetching (built 2026-12-22, `features/ball-and-fetch.md`) | start_run → run_loop × n → catch_high / catch_mid / catch_low → ball_hold_loop × 2 → ball_drop (or ball_give, or stop_run) | none |
| standing | waiting for your throw (built 2026-12-23, `features/ball-and-fetch.md`) | wait_feet_start → wait_feet_loop × 2 → wait_bow_start → wait_bow_loop …, then wait_feet_end / wait_bow_end; the ball is in your hand | none |
| sitting | sit_focus | sit | timer |
| sitting | think | sit, head up | think (...) |
| sitting | look_camera | sit, face to the viewer (tongue variant too) | none |
| lying | bored (`Resting`; built 2026-12-23, `features/rest.md`) | lie_down → rest_loop: lying awake, head up | none |
| lying | sleep (`Sleeping`; built 2026-12-23, `features/rest.md`) | doze_off → sleep_loop / sleep_dream, chin on paws | zzz (in the strips) |
| standing | fetching a bone (`FetchingBone`; `features/bone-fetch.md`) | bone_idea → start_run → run_loop off the screen, gone 1.5–3 s | none |
| standing / lying | with the bone (`WithBone`; `features/bone-fetch.md`) | bone_trot_loop × 4–8 → bone_trot_stop → bone_hold_loop, then bone_toss, or bone_lie_down → bone_chew_loop / bone_play_loop × 3–6 → bone_get_up, over and over; the bone is in the strips. With a present (`features/presents.md`): carry_loop × 4–8 → carry_stop → ball_hold_loop, then offer_start → offer_loop × 2–5 → offer_wait_loop, over and over; the parcel is drawn over him | none |
| standing | fetching his bowl (`FetchingBowl`; `features/bowl-fetch.md`) | bowl_hungry → start_walk → walk_loop off the screen, gone 1.5–3 s | none |
| standing | with his bowl (`WithBowl`; `features/bowl-fetch.md`) | bowl_walk_loop × 3 or more → bowl_walk_stop → bowl_put_down, then bowl_ask_look / bowl_ask_paw, over and over; after the cursor: bowl_pick_up → bowl_walk_start → bowl_walk_loop × n → bowl_walk_stop | none |
| standing (roll over: on his back) | doing a trick (`DoingTrick`; `features/tricks.md`) | happy_spin or trick_roll, once; paw_up → paw_offer_loop → paw_hold_0..16 while you hold his paw → paw_down; where he stands. Backflip: start_run → run_loop × n → trick_flip off the side of the screen (too close: start_run → run_loop → stop_run away from it first). Kiss: start_run → run_loop × n → stop_run to the middle (not if he's near it) → kiss_turn → kiss_show (full screen) → kiss_wag | none |
| sitting | having a snack (`Snacking`; `features/snacks.md`) | snack_sit → snack_look_0..8 (follows the biscuit on your cursor; snack_turn when it is behind him) → snack_take_0..8 → snack_crunch → snack_crumbs, or snack_up when you put it back | none |
| any | dragged | hanging from the scruff | none |
| any | falling (after a drop, and at launch) | fall_start → fall_loop | none |

## Default timings (tweak in settings)
- Bored after **3 min** without input; asleep after lying **1 min**. The Rest button's nap: until his energy is 100, at least **5 min** (`NapAtLeast`).
- Happy lasts **1.5 s**; bark **~3 s** (repeats every 5 min while the gaming limit is exceeded); eating **30 s** (40 bites), then no meal for **6 h** (`MealEvery`); ball_bow and waiting for your throw last **10 s** without a throw.
- Energy, mood and bond: how fast they change is in `features/stats.md`. **Below 20** energy he is tired, at **0** he crashes and sleeps until **50** (`features/rest.md`).
- Clips play at **8 fps** unless they have their own `fps` in `ronda_anim.json` (walking, running, catching and jumping: 16 fps).
- A bone every **40 min** (`BoneEveryWhenLowest`) to **10 min** (`BoneEveryWhenHappiest`) by his mood, half as long for the first 3 of a day, and up to half as long with a strong bond (`features/bone-fetch.md`); he plays with it until you take it.
- Everything else lives with its feature in `docs/features/`: walking speed and wander habits (`wandering.md`), gravity, press vs drag and grab (`drag-and-drop.md`), the menu's pop and night look (`menu.md`), the meal (`feeding.md`), the ball and fetch (`ball-and-fetch.md`), fullscreen checks (`hiding.md`), sound cooldowns (`sound.md`). Click-through is checked every **30 ms** (`docs/tech-decisions.md`, Pet window).

## Ground (decided 2026-12-01)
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
| idle | a ball is thrown that he can reach (built 2026-12-22) | fetching | start_run (cuts idle_loop / idle_blink at once) |
| fetching | ball dropped, given to you, or the chase stopped | idle | ball_drop / ball_give / stop_run (each ends on the idle rest frame) |
| fetching | reached the edge with the ball on the monitor beyond (2026-12-22) | idle on the next monitor, then fetching again | stop_run → jump_forward |
| idle (menu closed) | you hold the ball (longer than a click, once per hold) | waiting for your throw | wait_feet_start (cuts idle_loop / idle_blink at once) |
| waiting for your throw | you throw | idle, then fetching | wait_feet_end / wait_bow_end at once, then start_run |
| waiting for your throw | no throw for 10 s | walk, away from the cursor | the current clip finishes → wait_bow_end (or wait_feet_end) → start_walk |
| idle (menu closed) | no input for 3 min | bored | lie_down |
| idle | "Rest" in the menu | bored, then sleep after lying 1 min | lie_down → rest_loop → doze_off |
| idle, energy below 20 | every third walk | bored, for 30–60 s | lie_down → rest_loop → get_up |
| idle (no ball he still fetches) | energy 0 | bored, then sleep at once, until energy is 100 | lie_down → doze_off |
| bored | energy 0 | sleep, until energy is 100 | doze_off |
| bored | any input (after "Rest" or a tired break: only a click) | idle | get_up |
| bored | lying for 1 min | sleep | doze_off |
| sleep | any input (after a crash: only energy 50; after "Rest": a click, or nap time over with someone at the PC) | idle | wake_up (gets up and stretches) |
| idle (menu closed, not hidden, no ball wanted) | every 10–40 min by his mood (sooner for the day's first 3 and with a strong bond), not hungry, tired or sad, if a side edge has no monitor beyond | fetching a bone | bone_idea (cuts idle_loop / idle_blink at once) |
| fetching a bone | gone for 1.5–3 s | with the bone | bone_trot_loop |
| with the bone | a click on the bone (while he trots in: once he has stopped) | idle | bone_taken, or bone_taken_lying while lying (each cuts in at once and ends on idle) |
| with the bone, a present | a click on the parcel (while he trots in: once he has stopped) | idle | ball_give |
| falling, grabbed with the bone | reached the ground | idle, then with the bone | land → bone_hold_loop (ball_hold_loop with a present) |
| idle (menu closed, not hidden, PC in use, Walks around on) | hungry and Feed unlocked, energy 20 or more, a side edge has no monitor beyond; goes before coming to you | fetching his bowl | bowl_hungry (look_back first if he's looking at you) |
| fetching his bowl | gone for 1.5–3 s | with his bowl | bowl_walk_loop |
| with his bowl, standing on the floor | "Feed" in the menu | idle, then eating at once | the current clip finishes → bowl_fill |
| with his bowl, standing on the floor | "Pet", "Rest", "Snacks" or a trick asked | idle, then that at once | the current clip finishes → that one's clip |
| idle after that, still hungry | (next frame) | with his bowl | bowl_ask_look |
| falling, grabbed with his bowl | reached the ground | idle, then with his bowl | land → bowl_put_down |
| with his bowl | not hungry any more, or energy below 20 | idle, without the bowl | the current clip finishes |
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
| idle | asked for a trick he knows, or just taught one | doing a trick | paw_up, happy_spin, trick_roll, high_five_start or start_run (backflip, kiss; kiss_turn near the middle); look_back first if he's looking at you |
| doing a trick (backflip) | no side of his monitor is free any more as he sets off | idle, not counted | the current clip finishes |
| doing a trick (kiss) | Esc, or a fullscreen app on his monitor | idle, not counted | idle_loop at once |
| doing a trick | the clip's last frame starts | idle, then having a snack if there's one left | the same clip (ends on the idle rest frame) |
| idle (no fullscreen app, a snack left) | "Snacks" in the menu, or a trick finished | having a snack | snack_sit; look_back first if he's looking at you |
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
| lie_down / get_up | standing ⇄ lying (lie_down sniffs, turns round twice, then folds down) | done (2026-12-23) |
| doze_off / wake_up | bored ⇄ sleep (wake_up includes a stretch; sleep_loop / sleep_dream, with Z's or without) | done (2026-12-23) |
| bone_idea (24), bone_trot_loop (6, loop), bone_trot_stop (6), bone_toss (62), bone_lie_down (30), bone_play_loop (84, loop), bone_get_up (9), bone_taken (28), bone_taken_lying (34), all 16 fps; bone_hold_loop (12, loop), bone_chew_loop (32, loop), 8 fps | idle → fetching a bone → with the bone → idle | done (2026-12-24) |
| bowl_hungry (40), bowl_walk_start (6), bowl_walk_loop (16, loop), bowl_walk_stop (8), bowl_put_down (46), bowl_ask_look (57), bowl_ask_paw (78), bowl_pick_up (32), bowl_fill (32), all 16 fps | idle → fetching his bowl → with his bowl → eating or idle | done (2026-12-24) |
| look_turn (6 frames) / look_loop + look_blink (12 each, loop) / look_back (6) | idle ⇄ looking at you while the menu is open: the head eases round to face you, he watches you (a blink every 3–6 s), and turns back when it closes. look_turn may start at once from idle_loop/idle_blink, look_back at once from look_loop/look_blink (both start on the matching pose) | done (2026-12-17) |
| paw_up (11), paw_offer_loop (32, loop), paw_hold_0..16 (6 each, loop), paw_down (11), happy_spin (33), trick_roll (28), trick_flip (37), kiss_turn (16), kiss_wag (68), all 16 fps | idle → doing a trick → idle | done (2026-12-24) |
| snack_sit (14), snack_turn (13), snack_take_0..8 (8 each), snack_crunch (72), snack_crumbs (37), snack_up (6), all 16 fps; snack_look_0..8 (24 each, loop), 8 fps | idle → having a snack → idle | done (2026-12-24) |
| bow_down / bow_up | idle ⇄ happy / ball_bow | to do |
| bowl_lands, eat_start / lick_bowl, push_loop, push_end | idle → eating → idle (`features/feeding.md`) | done (2026-12-19) |
| pick_up / regrab / fall_start / land | any → dragged → falling → idle | done (v0.7) |
| jump_up, pick_up_ball, drop_ball | ball play | to do |
| start_run (2), run_loop (8, loop), stop_run (4), all 16 fps | idle → fetching (running) → idle | done (2026-12-22) |
| catch_high (18), catch_mid (4), catch_low (6), 16 fps | running → holding the ball; each follows a full run_loop | done (2026-12-22) |
| ball_hold_loop (12, 8 fps, loop), ball_drop (12), ball_give (8) | holding → idle | done (2026-12-22) |
| wait_feet_start (2) / wait_feet_loop (16, loop) / wait_feet_end (4); wait_bow_start (4) / wait_bow_loop (24, loop) / wait_bow_end (5), all 16 fps | idle → waiting for your throw → idle | done (2026-12-23) |
| pet_start (10) / pet_loop (24, loop) / pet_end (10); pat_ (10 / 24 / 10); belly_ (24 / 24 / 18); pet_cursor_ (8 / 24 / 10), all 16 fps | idle → being petted → idle | done (2026-12-22) |

## Rules
- Switch clips only at the end of a loop cycle, or at a clip's last frame (the nine snack_look loops are in step, and so are the 17 paw_hold loops, so they swap on any frame; taking his paw starts paw_hold_6 at once). Every clip starts and ends on its state's rest frame.
- start_walk → walk_loop (repeat) → stop_walk → idle_loop is one fixed chain; stop only at the end of a trot cycle.
- One-shot states (bark, happy, eating) return to the state they came from by themselves.
- Facing: walking right mirrors the sprites. He turns only at idle, never mid-stride; waiting for your throw he also turns with the ball, and with a snack by snack_turn.
- Facing while dragged: `docs/features/drag-and-drop.md`.
