# What's built

One line each. How it works is only in `docs/features/`; change a line here when a feature is added or something under "Not yet" gets done.

## Built

- **Him:** idle with blinks and fidgets, wandering, jumping to the next monitor, grab and drop, sounds, hidden under fullscreen apps.
- **Menu:** the "under the grass" look, living scene, tabs Care, Tricks, Shop, Clothes, Stats, and Options.
- **Care:** Feed (every 6 h), Snacks (bought in the Shop, offered after a trick: right click), Play ball with throwing and fetching, once you buy him the tennis ball, Play rope (tug of war), once you buy him the rope, Squeaky duck, once you buy him the duck, Pet (three kinds, and rubbing his head), Rest.
- **Tricks:** Give paw (a handshake), Spin, Roll over, High five, Backflip, Kiss. Teaching one can fail; a sign says how it went.
- **Meters:** food, energy, mood and bond are real and saved. Tired, crashing, coming to you with a low mood.
- **By himself:** fetches bones, brings his empty bowl when hungry, brings presents, grabs a window when full of energy and left alone, lies down and sleeps when nobody is there.
- **Clothes and Shop:** 37 pieces, 10 costumes, "collected!" shows for bones and clothes. A tennis ball, a rope and a squeaky duck in the toy stall. Black coat in the owner's builds only.
- **No gravity:** in the Astronaut costume he floats, bounces off the sides of the screen and can be thrown. A double click starts and ends it.
- **Rulebook:** the ? in the menu drops a book about raising him; closing it gets it eaten.
- **App:** safe saving, one Ronda at a time, starts with Windows.

## Not yet

- Focus timer, reminders, to-dos; bones for focus sessions.
- Gaming bark (planned: a limit of 1 to 8 h, 2 h at first). It needs its clip, and the app in front (`docs/tech-decisions.md`).
- Connect your AI, chat (look_camera, think).
- The puppy and growing up: hidden behind `DaysToGrow` (`docs/features/stats.md`). Day 27 was suggested, not confirmed.
- More toys in the Shop, red roan or other coats.
- Him running off to fetch what you buy (a new state: `docs/state-machine.md` first).
- Bringing the ball back to you.
- Everything in `docs/balance.md`.

## In the repo but not used

- Clips: `bone_trot_start`, `trick_paw`, `duck_trot_*`, `duck_offer_*`, `duck_give_up`.
- Clothes: the Santa hat, coat and boots, in `wear.json` but not in `ClothesCatalog`.
- From the first menu package, replaced or never wired in: strips `ball_bow_loop`, `ball_carry_loop`, `happy_loop`, `lie_loop`, `sit`, `tired_loop`; `props/bowl_cream.png`.
- Only read by drawing scripts: `Assets/Menu/stall_*` (not `stall_toys_*`), `buy_button_*`.
