# Clips: bark, happy pack, jump forward

Shared format and art rules: `docs/sprite-spec.md`. Every clip starts from the idle pose and ends on the exact idle rest frame, except `bark_start` and `bark_loop` (they lead into the next clip) and `happy_turn` (ends mirrored). Nothing goes below row 92 or past column 93.

- The app uses `jump_forward` (`docs/features/wandering.md`), `happy_spin`, `happy_bow`, `happy_feet` and `happy_bark_once`.
- Built by `ClaudeDrawItems/export_happy.py`, which also writes the `ronda_anim.json` entries and the `sounds.json` cues.
- **Bark (8 fps).** `bark_start` (3): he goes alert, head up, tail rising stiff (through `hang` −42 to `up` 86), breath in. `bark_loop` (8 = 1 s, loops): woof on frame 0 (mouth wide, head shoved up and forward), mouth half shut on frame 1, woof on frame 2, then a beat. The bark sound is a double woof with its 2nd woof 0.25–0.28 s in, so the cue is frame 0 only. Play it 3 times for the 3 s bark (the bark cooldown has to drop to 0.9 s, `docs/features/sound.md`). `bark_end` (4) settles back.
- **Happy pack (`happy_turn`, `happy_feet` and the spins 32 fps, the rest 16; on the spot, `movePxPerFrame` all 0; one now and then as a random idle event).**
  - `happy_turn` (28): a bouncy turn to face the other way, feet stepping, ending on the idle frame mirrored across the 96 px frame (x → 95 − x), so the app flips his facing when it ends (`flipFacingAtEnd`). No jump.
  - `happy_bark` (32): three playful barks; his front bounces up on each (happy_bark cue on frames 2, 10, 18) and dips between, tail wagging.
  - `happy_bark_once` (16): one playful bark (happy_bark cue on frame 2), plays once, starts and ends on the idle rest frame. When he does it: `docs/features/sound.md`.
  - `happy_spin` (66): spins round twice after his tail, nothing else (step cue every 8 frames from 6).
  - `happy_spin_bark` (66): the same spins with a happy bark whenever his face comes round (frames 6, 26) and once more as he stops (52).
  - `happy_spin_hop` (98): two spins, then two hops with a happy bark on each take-off (54, 70).
  - `happy_bow` (41): play bow with his tail going, a pounce feint, springs up, tippy taps (quiet).
  - `happy_feet` (72): all four paws pattering up and down on the spot (step cue every 8 frames, 60% chance).
  - Happy barks come half a second apart (the happy_bark cooldown has to drop to 0.45 s, `docs/features/sound.md`).
  - Spinning frames are the side-view body turned in 3-D (`turn3d.py`: the standing silhouette inflated into a volume, legs, paws and tail as tubes, drawn with the sprite textures and outlines). The head art comes from `heads3d.py`: side, turned, face-on (with a barking mouth) and a back-of-head, chosen by head angle.
- **Jump forward (32 fps), `jump_forward` (28), for hopping onto the next monitor at the screen edge.** He eyes the spot (0–1), rocks back onto his hind legs (2–5), drives off (6–7), stretches out in the air (8–15), front paws land (16), hind paws land just behind (18), the legs give and he straightens up (20–27). He moves 60 px, on frames 8–17. He only moves while all four paws are off the ground, so planted paws never slide. From front paws at the edge, his hind paws land 10 px past it. Cues: whoosh on 6, step on 16 and 18. If the next monitor's floor is at another height, spread the difference over frames 8–15.
- Tried and dropped, not realistic enough: a hind-leg dance and zoomies.
