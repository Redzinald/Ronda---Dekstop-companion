# Ronda sprite spec (v0.5.1, 2026-12-01)

**Art source:** the user's reference pixel art (a blue heeler in a play bow), cleaned to its true 84x67 grid and a 30-color palette. In every pose the head, paws and tail are the reference's own pixels. Bodies and legs are drawn to Australian Cattle Dog proportions and filled with patches of the reference's coat and leg textures. `happy` is the reference itself. The front-facing head (look_camera) is hand-built in the same palette: the reference's ear mirrored on both sides, its eye used for both eyes, black mask, white blaze, tan brows and cheeks, black nose.

**Front face (v0.5.1, redrawn 2026-12-01 after "look at camera feels weird"):** drawn as a region map (mask, blaze, tan, muzzle, muzzle shade). Each region is filled with the reference face's own speckle colours, so it matches the side views and doesn't look flat. The muzzle is long, with a big black nose (7 px wide) low on it. The mouth is dog lips: a philtrum under the nose and lip lines sloping down to the corners. The tongue variant parts the lips and shows a small tongue. Don't use a "w" mouth or flat colour fills: they read as a cat or a cartoon.

**Format:** 96x96 px frames, transparent PNG, facing left (mirror for right). Near paws on y=92. Show at 2x (192 px) with nearest-neighbour scaling. Emotes are separate 20x20 icons drawn above the head. Props are separate sprites: `bowl.png` (24x10, red bowl with kibble) and `ball.png` (9x9, red rubber ball).

**Numbers the app takes from the art:** frame size 96, standing paws' bottom edge row 93, hanging pose's bottom edge row 95 (lowest pixel row 94), hanging scruff grab point (47,28). The app reads each frame's scruff `anchor` and `lowestRow` from `ronda_anim.json` (v0.7, in `src/App/Assets/Sprites/`); only the frame size and the standing paws' row stay as constants in `Core/Animation/SpriteFacts` (a test checks the row against the JSON's `groundY`).

**Proportions (from the breed standard, in sprite px):** withers 44 · body length, point of chest to buttock, 49 (10:9) · chest depth 24, down to the elbow · front legs 20 from elbow to ground, 7–8 px wide · level back, short loin, sloping croup, moderate tuck-up · a relaxed tail hangs to the hock (raised only for walk, bark, happy and play) · far-side legs darker and offset so all four read.

**Lying (v0.4):** withers 22 px above the ground; the back slopes down to the hips (rump top about 15 px high), with a small tuck-up gap under the belly. Don't make it a high dome; that reads as fat.

**Walk (v0.4):** a trot with diagonal pairs — near front + far hind reach forward, far front + near hind push back. On the pushing-back hind leg the paw is behind the hock; on the reaching hind leg the paw is in front of the hock. Never the reverse, or the knees look backwards.

## States (key poses)
| state | emote | trigger |
|---|---|---|
| idle (standing, tail down) | none | awake, nothing happening |
| walk (trot, tail half up, tongue out) | none | wandering across the screen |
| sit_focus | timer | focus timer running |
| think (sit, head tilted up, eyes up) | think (...) | waiting for the LLM reply |
| look_camera (sit, face to the viewer; tongue variant) | none | chat open, listening or talking (v0.5; face redrawn in v0.5.1) |
| happy (the reference play bow) | heart | task done / timer finished / praised |
| bark (braced, head up, mouth open) | alert (!) | reminder fires / gaming time limit hit |
| eating (standing, muzzle in the bowl, tail up) | none | fed from the menu (built 2026-12-19, see Feeding below) |
| ball_bow (play bow, ball on the floor in front) | none | "Play" clicked, waits for a throw (v0.5) |
| ball_carry (standing, ball in mouth, tail up) | none | fetch: brings the ball back (v0.5) |
| bored (lying, chin on paws, half-closed eyes) | sigh | no input for a while |
| tired (sit, yawning, eyes closed) | sweat | long productive streak, before the crash |
| sleep (lying, head tucked, eyes closed) | zzz | idle timeout or post-productivity crash |
| dragged (hanging from the scruff, paws limp) | none | picked up by the mouse. v0.7: `pick_up` (3), `dragged_loop` (8, swings), `dragged_blink` (8), `regrab` (2); scruff anchor (47,28) on the loop, lowest row 93–94 (per frame in `ronda_anim.json`) |

Every transition between these, with triggers and timings, is in `docs/state-machine.md`; the visual map is the whiteboard "Ronda state map".

## Animation (decided 2026-11-30)
All animations run at **8 fps** (125 ms a frame), for a classic pixel-art feel, except walking, which runs at **16 fps** (62.5 ms a frame, changed 2026-12-17): at 8 fps a swinging paw jumped 6.5–9.5 px a frame, wider than the leg, and the eye read the jump as legs flickering back and forth. At 16 fps the jump is 2.7–4.9 px at the same speed. A clip with its own speed has `fps` in `ronda_anim.json`; the others use the top-level `fps`. The app is built with C# and Avalonia (decided 2026-11-30, see `docs/tech-decisions.md`). Exports stay generic: PNG strips plus a JSON file (`ronda_anim.json`) with frame counts, loop flags, move-per-frame and timings, plus GIF previews.

**Idle v1: a calm loop plus random fidgets (the user's pick).**
- `idle_loop`: 12 frames (1.5 s), seamless. The back rises 1 px, the head follows a frame later, and the hanging tail sways ±2 px at the tip.
- `idle_blink`: the same loop with a blink on frames 5–6. Play it in place of one loop cycle every 3–6 s.
- Fidgets: one at random every 8–20 s, then back to `idle_loop`. Weights: ear_flick (4 frames) 3, glance (8) 3, head_tilt (8) 2, sniff (8) 2, yawn (10) 1.
- Rule: switch clips only at the end of a loop cycle. Every fidget starts and ends on the rest pose.

**Walk v1 (v0.5, 16 fps since 2026-12-17).**
- `start_walk` (6 frames): the near front leads, the tail rises through horizontal, the mouth opens. The app moves him 0.5, 0.5, 1, 1, 1.5, 1.5 px (half a sprite px is 1 screen px at 2x).
- `walk_loop` (16 frames = 1 s): trot with diagonal pairs. Planted paws slide back exactly 2 px a frame, so the app moves him 2 px a frame and his feet never skate. Swinging paws lift up to 3.5 px with the toes drooping. The body bobs 1 px at mid-stride, with the head 1/8 s later; the tail swings ±5°.
- Ground contact (fixed 2026-12-17, `clear_ground` in `walk.py`): a tilted paw turns around its heel, so a pushed-back hind paw used to sink up to 2 px below the floor and a front toe dragged 6 px just after lift-off. Now a planted paw rests on its toes no lower than when standing (the heel lifts), and a swinging paw stays at least 1 px off the floor. - No flicker (fixed 2026-12-17): textures used to be pinned to the 96x96 canvas, so any part that moves within the frame (the body bobbing, a planted leg while the window moves) got new speckles every frame. In the walk, the body and upper legs now pin their texture to the body (`tex_at`), the front forearm and pastern to the paw, and the hind lower leg leans by sliding whole pixel rows (`Layer.paste_leaning`) instead of being rotated. Other clips are drawn as before. All three walk strips were re-rendered.
- `stop_walk` (8 frames): the back pair steps up under the body, the tail lowers to hanging, the mouth closes; moves 1.5, 1.5, 1, 1, 0.5, 0.5, 0, 0 px and ends on the idle rest frame.
- The 8 fps versions' frames are kept at the same moments; the frames in between were added (legs, lifts and tail angles halfway).
- Live preview: the artifact "Ronda Idle Player" (idle, fidgets, walking and wandering, with turn-around at the edges).

## Sounds (v0.8, 2026-12-06)
44 WAV files (44.1 kHz, 16-bit, mono, levelled against each other) in `src/App/Assets/Sounds/`, 1–4 versions per sound, all made in code (`ClaudeDrawItems/sfx2.py`). `sounds.json` maps clip frames to sounds (`clipEvents`, frames counted from 0) and lists state events, cooldowns and rules. Preview: `ClaudeDrawItems/previews/ronda_sounds_demo.mp4`.
- **Played now:** ear_flick (ear_flick fidget, frame 0), sniff (sniff, frame 1), yawn (yawn, frame 1), hm (head_tilt, frame 1, half the time), yip (pick_up and regrab, frame 0), whoosh (fall_start, frame 0), land (land, frame 0), ear_flap (land, frame 5, the head shake), whine (held over 6 s, once per hold), step (walk_loop frames 0 and 8, stop_walk frame 4), bowl (bowl_lands, frame 3), crunch (eat_loop frame 2, every bite; changed 2026-12-19 from 70% of bites, which left gaps of 2 s and more that sounded like he'd stopped, and played at 35% of the volume because it peaked much louder than the steps). Still to come with their states: bark, happy_bark, pant, boof, sigh, growl, squeak, bounce and snore.
- **Rules:** a random version, never the same one twice in a row; pitch varies by up to ±5% (played slightly faster or slower); each sound has a cooldown so repeats don't stack; volume 50% by default; loops make no sound of their own except paw steps. Volume and Mute are in the menu's Options (Mute also in the tray). Quiet while a fullscreen app is in front and during calls (both on by default, in the menu). Not built yet: quiet hours, snoring (off by default).

**Look at you (2026-12-17, standing).** `look_turn` (6 frames): the head lifts 1 px as he notices, then turns to face you. `look_loop` (12 frames, the idle breathing rhythm) and `look_blink` (same, blink on frames 6–7). `look_back` (6 frames): the same views the other way, ending on the exact idle rest frame. The face-on head is `front_head2`'s face at 86% width, one pixel higher, so it fits the standing body. In-betweens near the side are the side head with its muzzle foreshortened (`side_turn.py`); near the front they're the face turned 20 and 9 degrees in 3D (`head_turn.py`), so neither end pops (the old 30-degree face looked like a ball and the turn back jumped). Built by `look.py`.

**Feeding (2026-12-19, standing).** Same format: 96x96 frames facing left, 8 fps, 2x. Ronda only; the bowl is a separate prop. `bowl_lands` (6): the bowl drops in front of him and he glances down. `eat_start` (5) lowers the head into the bowl. `eat_loop` (6, loops): one bite (grab, lift, chew: jaw open, shut, open, back in); the crumb is taken on frame 0 (`biteOnFrame`). `lick_bowl` (12): two licks with the bowl standing still, he lifts his head out, then backs up 12 px (moves −2 px a frame for 6 frames, the push steps run backwards so planted paws stay still) with his head held over the rim, and puts his nose on the near rim; the bowl doesn't move until his nose pushes it (changed 2026-12-19: the first version slid the bowl 11 px toward his nose while he licked, as if it moved by itself). Preview: `lick_to_push_2x.gif`. `push_loop` (8, loops, moves 2 px a frame): he pushes the bowl with his nose; the bowl stays at x −7 in his frame and his head stays still against his body (muzzle at x 15, one pixel onto the rim), so head, body and bowl all move exactly 2 px a frame and planted paws stay still on screen (changed 2026-12-19: the package's 3, 3, 2, 0 px nudges made the bowl stop and jump, and a 1 px head bob made his body look faster than his head). `push_end` (7, moves 1 px on frame 0): a last shove (head dx −1 on frame 0, so his nose eases out instead of lurching) sends the bowl 32 px further, off the screen; the last frame is the idle rest frame. Previews: `feeding_demo.gif`, `push_loop_2x.gif`.
- **The bowl** (`props/bowl_food_back.png`, `props/bowl_food_front.png`, 24x17 at 2x): the back layer (inside, food, back rim) has 41 frames side by side, frame n = n bites eaten (0 full, 40 empty); the front layer (front wall and rim) has one. Draw order: bowl back, Ronda, bowl front, so his muzzle is inside the bowl.
- **Where:** per frame, `bowlX` (left edge in his 96 px frame; null = no bowl) and `bowlY` (added to `bowl.top`, 76; negative while it falls) in `ronda_anim.json`. Facing right, the bowl is mirrored too, at x = 96 − bowlX − 24. While he pushes, the bowl is up to 38 px past his frame, so the pet window has a transparent margin of 40 sprite px on each side.
- Built by `feed.py` and `bowl.py`; previews `feeding_demo.gif` (whole meal, eating shortened), `eating_30s.gif`, `eat_loop.gif`. The menu package's 8-frame `eat_loop` (bowl drawn in) was replaced; `docs/menu/new_clips.json` still describes the old one. The package's `behavior.feed` in `ronda_anim.json` still says he walks to the edge before eating; since 2026-12-19 he eats where he stands and pushes the bowl all the way (see Feeding in `docs/state-machine.md`).

**Bark, happy pack and jump forward (2026-12-22, standing; only `jump_forward` is wired into the app so far, see Wandering in `docs/state-machine.md`).** Same format: 96x96, facing left, paws on row 92, 2x. Every clip starts from the idle pose and ends on the exact idle rest frame. The exceptions: `bark_start` and `bark_loop` lead into the next clip, and `happy_turn` ends on the rest frame mirrored. Nothing goes below row 92 or past column 93. Built by `ClaudeDrawItems/export_happy.py` (it writes the strips, these `ronda_anim.json` entries, the `sounds.json` cues and the previews); previews in `ClaudeDrawItems/previews/`.
- **Bark (8 fps).** `bark_start` (3): he goes alert, head up, tail rising stiff (through `hang` −42 to `up` 86), breath in. `bark_loop` (8 = 1 s, loops): woof on frame 0 (mouth wide, head shoved up and forward), mouth half shut on frame 1, woof on frame 2, then a beat. The bark sound is a double woof with its 2nd woof 0.25–0.28 s in, so the cue is frame 0 only. Play it 3 times for the 3 s bark. `bark_end` (4) settles back. With the 1.5 s bark cooldown every other pass would be silent, so the bark cooldown needs to be 0.9 s.
- **Happy pack (16 fps, on the spot, `movePxPerFrame` all 0; one now and then as a random idle event).**
  - `happy_turn` (14): a bouncy turn to face the other way, feet stepping, ending on the idle frame mirrored across the 96 px frame (x → 95 − x), so the app flips his facing when it ends (`flipFacingAtEnd`). No jump.
  - `happy_bark` (32): three playful barks; his front bounces up on each (happy_bark cue on frames 2, 10, 18) and dips between, tail wagging.
  - `happy_spin` (33): spins round twice after his tail, nothing else.
  - `happy_spin_bark` (33): the same spins with a happy bark whenever his face comes round (frames 3, 13) and once more as he stops (26).
  - `happy_spin_hop` (49): two spins, then two hops with a happy bark on each take-off (27, 35).
  - `happy_bow` (41): play bow with his tail going, a pounce feint, springs up, tippy taps (quiet).
  - `happy_feet` (36): all four paws pattering up and down on the spot (step cue every 4 frames, 60% chance).
  - Happy barks half a second apart need the happy_bark cooldown at 0.45 s (it's 1.5 s).
  - Spinning frames are the side-view body turned in 3-D (`turn3d.py`: the standing silhouette inflated into a volume, legs, paws and tail as tubes, drawn with the sprite textures and outlines). The head art comes from `heads3d.py`: side, turned, face-on (with a barking mouth) and a back-of-head, chosen by head angle.
  - Tried and dropped (2026-12-22, not realistic enough): a hind-leg dance and zoomies (a gallop with a leap, then a levelled gallop).
- **Jump forward (16 fps), `jump_forward` (14), for hopping onto the next monitor at the screen edge.** He eyes the spot (0), rocks back onto his hind legs (1–2), drives off (3), stretches out in the air (4–7), front paws land (8), hind paws land just behind (9), the legs give and he straightens up (10–13). `movePxPerFrame` is 0, 0, 0, 0, 11, 15, 12, 11, 11, 0, 0, 0, 0, 0 (60 px). He only moves while all four paws are off the ground, so planted paws never slide. From front paws at the edge, his hind paws land 10 px past it. Cues: whoosh on 3, step on 8 and 9. If the next monitor's floor is at another height, spread the difference over frames 4–7.

**How it's built:** `dog.py` is the renderer; `poses3.py` and `poses5.py` hold the pose landmarks (spline silhouettes and leg joints); `front_head2.py` is the front face (`front_head.py` is the old v1, kept only for comparison); `props.py` the bowl and ball; `anim.py` the idle frame recipes; `walk.py` the walk and its transitions; `export_v05.py` rebuilds everything.
