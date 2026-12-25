# Clips: the meal

Shared format and art rules: `docs/sprite-spec.md`. 8 fps. How the app plays them: `docs/features/feeding.md`. Built by `feed.py` and `bowl.py`.

- Ronda only; the bowl is a separate prop.
- `bowl_lands` (6): the bowl drops in front of him and he glances down.
- `eat_start` (5) lowers the head into the bowl.
- `eat_loop` (6, loops): one bite (grab, lift, chew: jaw open, shut, open, back in); the crumb is taken on frame 0 (`biteOnFrame`).
- `lick_bowl` (12): two licks with the bowl standing still, he lifts his head out, then backs up 12 px (moves −2 px a frame for 6 frames, the push steps run backwards so planted paws stay still) with his head held over the rim, and puts his nose on the near rim. The bowl never moves until his nose pushes it.
- `push_loop` (8, loops, moves 2 px a frame): he pushes the bowl with his nose; the bowl stays at x −7 in his frame and his head stays still against his body (muzzle at x 15, one pixel onto the rim), so head, body and bowl all move exactly 2 px a frame and planted paws stay still on screen (uneven nudges made the bowl stop and jump, and a head bob made his body look faster than his head).
- `push_end` (7, moves 1 px on frame 0): a last shove (head dx −1 on frame 0, so his nose eases out instead of lurching) sends the bowl 32 px further, off the screen; the last frame is the idle rest frame.
- **The bowl** (`props/bowl_food_back.png`, `props/bowl_food_front.png`, 24x17 at 2x): the back layer (inside, food, back rim) has 41 frames side by side, frame n = n bites eaten (0 full, 40 empty); the front layer (front wall and rim) has one. Draw order: bowl back, Ronda, bowl front, so his muzzle is inside the bowl.
- **Where:** per frame, `bowlX` (left edge in his 96 px frame; null = no bowl) and `bowlY` (added to `bowl.top`, 76; negative while it falls) in `ronda_anim.json`. Facing right, the bowl is mirrored too, at x = 96 − bowlX − 24. While he pushes, the bowl is up to 38 px past his frame, so the pet window has a transparent margin of 40 sprite px on each side.
- `behavior.feed` in `ronda_anim.json` is old: it says he walks to the edge first. He eats where he stands.
