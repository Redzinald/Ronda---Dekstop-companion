# What's built

What the app does now and where it lives. Details for each feature: `docs/features/`.

## Animation and sound

- Idle with blinks and fidgets.
- Grab and drop: `pick_up`, `dragged_loop`/`dragged_blink`, `regrab`, `fall_start`, `fall_loop`, `land`.
- Sounds on clip frames (`docs/features/sound.md`). Volume and mute in the menu; mute also in the tray.
- 12 new sounds and calmer rules (2026-12-25): quiet while he waits with a bone, his bowl or a present, silent walks, a sad whine when he comes to you with a low mood, a meal that gets quieter, bounces as loud as the ball lands.
- "Bone collected!" and "Clothing collected!" have sounds: one for the flight, one for each landing (2026-12-25).
- One happy bark (`happy_bark_once`) after a new trick, 1 s after new clothes land, and when you come back after he slept 15 min or longer.
- The other states (gaming bark…) still need clips.

## Wandering

- `start_walk`, `walk_loop`, `stop_walk`. How far and how often: the energy level in Settings (tray menu).
- At a screen edge with another monitor right beyond, he jumps across (`jump_forward`, 2026-12-22, `Core/Ground/MonitorBeyond`, `Core/Wander/JumpAcross`). Otherwise he stops short and turns back.

## Menu (`docs/menu/MENU_SPEC.md`)

- A click on him pops it in and out (step 1, 2026-12-17). Tabs: Care, Tricks, Shop, Clothes, Stats, and Options behind the gear.
- The "under the grass" look (2026-12-25, `docs/menu/LOOK_SPEC.md`): earth, planks and holes under the lawn, pixel fonts, pixel buttons.
- Living scene on top (step 2): sun, clouds, stars, falling stars, fireflies, swaying grass, butterflies. `Core/Menu/Scene/LivingScene` decides, `App/Controls/SceneView` draws. The energy sign shows his real energy. Small signs under the Ronda sign show how many snacks and bones you have, on every tab (2026-12-24). Debug builds: T switches day and night.
- Every Options setting works and is saved (step 3, 2026-12-19): Volume with a test bark, Mute (shared with the tray), Quiet in fullscreen games, Quiet during calls (an app using the microphone), Walks around, Start with Windows. Not yet, and not shown: gaming bark, skins.
- While it's open he looks at you: `look_turn` → `look_loop` / `look_blink` → `look_back` (`Core/Menu/LookAtYou`).
- Pictures in `src/App/Assets/Menu/`, Jersey fonts in `src/App/Assets/Fonts/`.

## Clothes (2026-12-23, `Core/Clothes/`)

- Pick pieces per part, colours and full costumes; saved in `pet.json`. He starts with the collar, the trail boots and the beanie; the rest is bought in the Shop.
- He wears them in every clip, on the desktop and on the page (`Outfit`, `DressedDogView`, `Sprites/wear.json`). Clicks on his clothes count as on him.
- 37 pieces and 10 costumes; the newest are the full-body suits (2026-12-25): moon suit with helmet and boots (the Astronaut costume), classic suit, tracksuit.
- Silver coat (2026-12-25, `CoatChoice`): two dots on the page switch him between blue and silver, everywhere. Only in builds with `src/App/owner.txt`.
- `wear.json` also has a Santa hat, coat and boots that aren't in the catalog.

## Shop (2026-12-23, `Core/Shop/`)

- A front page with three stalls (2026-12-25, `ShopFrontPage`): snacks for bones, 3 for each (`SnackOrder`), Clothing with three random pieces on its counter (`StallPieces`), and Toys, not available yet.
- Clothing: all 37 pieces on four shelves, and a Costumes shelf with 10 costumes to buy a whole one at once; he tries the picked one on. Only what he doesn't own shows (2026-12-24). Prices, buying with bones, "Put it on" / "Take it off" for what you just bought. Bones and bought pieces are saved in `pet.json`.
- Each piece you buy flies from the Buy button to the middle of the screen: "Clothing collected!" (2026-12-24, `Core/ClothesCollect/`, `ClothesCollectWindow`).
- Bones come from the ones he fetches (below); debug builds: B adds 10. Not yet: earning them with the focus timer, and running off to fetch the parcel.

## Stats (2026-12-23, `Core/Stats/`)

- The page: him on the measuring post, the day he came, and the Food, Energy, Mood and Bond meters. He is always grown for now; the puppy is kept but hidden.
- Real energy, mood and bond (2026-12-24, `Meters`), saved in `pet.json`; they also change while the app is closed. Debug builds: S sets the next state.
- What low energy does: Rest and sleep, below. The balance was redone on 2026-12-24: every number and the art it waits for is in `docs/balance.md`. Below 20 mood he fetches no bones, and follows your cursor all the time, looking at you when he is under it (2026-12-24, `Core/Attention/`). A strong bond brings bones sooner, up to twice as often. Not yet: growing up.

## Feed (2026-12-19, `Core/Feeding/`)

- The menu closes and a bowl drops in front of him. He eats 40 bites (30 s), licks the bowl, and pushes it to the nearer screen edge and off. He can't be grabbed or clicked while pushing.
- Clips: `bowl_lands`, `eat_start`, `eat_loop`, `lick_bowl`, `push_loop`, `push_end`. The bowl is `props/bowl_food_back.png` + `bowl_food_front.png`, drawn behind and in front of him. The pet window has an 80 DIP transparent margin on each side for it.
- One meal every 6 h (`Hunger`, saved in `%APPDATA%\Ronda\pet.json`): the Feed tile is greyed out with a "Feed in 5 h 42 min" countdown.
- Catches and tricks use a little of his food (2026-12-24, `FoodUsedByCare`), without bringing the next meal forward. Hungry, he won't play ball or fetch bones.

## Play ball and fetch (2026-12-22, `Core/Play/`)

- The ball is thrown from his front paws toward the side with more room: gravity, bounces, rolls to a stop (its own click-through `BallWindow`).
- You can grab it, carry it (also to another monitor) and fling it. The top of the screen is a ceiling; at a side edge with a monitor beyond, it goes on to that monitor.
- Menu throws are high, head height or low at random. High and head height are aimed for a random stride, so they land a bit nearer or farther each time.
- He fetches every throw, the menu's and yours (`Fetch`, `CatchPlanner`):
  - a ball right next to him: he pounces (`start_run` straight into the catch);
  - otherwise he runs at his own pace and adjusts his stride only in the last strides;
  - `catch_high`, `catch_mid` or `catch_low` by the ball's height; he holds it (`ball_hold_loop`) and drops it in front of him (`ball_drop`);
  - take it from his mouth and he lets go (`ball_give`).
- A ball on another monitor: he runs to the edge and jumps across, then fetches it there (`EdgeRunPlanner`).
- A ball left alone for 15 s disappears (`BallPutAway`).
- Hold the ball and he waits for your throw: excited feet, then a play bow. After 10 s he gives up and walks away (`ThrowWait`, 2026-12-23).
- The ball sounds each time it lands, louder the harder (2026-12-25).
- Not yet: bringing it back.

## Pet (2026-12-22, `Core/Petting/`)

- "Pet" in the menu closes it and a drawn hand pets him, a random kind each time: strokes, head pats or a belly rub (`pet_`, `pat_`, `belly_` clips, start → loop × 3 → end). No belly rub while a ball needs him.
- Rubbing the cursor back and forth over his head pets him too (`pet_cursor_` clips, no hand drawn); he goes on while you rub (`CursorPetting`, `CursorRub`, `App/Services/PettingWatcher`).
- Hearts, grumble and sigh cues; a grab stops any kind; if he's busy, a menu Pet waits until he's idle.

## Tricks (2026-12-24, `Core/Tricks/`)

- Give paw, Spin and Roll over: taught for bones, saved in `pet.json`, done once he's idle; a finished one changes his meters.
- Give paw is a real handshake (2026-12-25, `PawShaking`, `HandWindow`): he holds his paw out, your cursor turns into a hand, and you take the paw and shake it up and down. He puts it down once shaken, or after 10 s with no hand near.
- High five (2026-12-25, `HighFive`): he holds his paws up until your cursor claps them, again and again if you like; ends by itself without a clap.
- Backflip (2026-12-25, `WallFlip`): he runs at the nearest side of the screen with no monitor beyond it, up it and over backwards. Too close, he runs away from it first; no free side, the button is off.
- Kiss (2026-12-25, `Kissing`, `KissShow`, `KissWindow`): he runs to the middle of the screen, comes up to the glass and licks all of it, in his clothes. Esc or a grab ends it, uncounted.
- The Tricks tab: teach him a trick, then ask for it (`TrickBoard`, `TricksPage`); two arrows show the next or previous three (`TrickPager`).

## Snacks (2026-12-24, `Core/Snacks/`)

- The Snacks tile, and every finished trick, puts a biscuit on your cursor (`SnackWindow`). He sits down, follows it with his head, turns round after it, and takes it when it comes near his mouth. A click, 30 s or a fullscreen app puts it back.
- +10% food, and mood: +12 after a trick (which alone gives +8), +5 without one.
- A stock you buy in the Shop, saved in `pet.json` (2026-12-25, `SnackStock`). None left: the tile is grey and tricks bring no treat. Not yet: snacks in parcels.

## Rest and sleep (2026-12-23, `Core/Rest/`)

- "Rest" in the menu: he sniffs, turns round twice, lies down, dozes off after 1 min and naps until his energy is full.
- By himself: lies down after 3 min without mouse or keyboard input, asleep 1 min later, up again at any input (`IIdleMonitor`, `GetLastInputInfo`).
- Asleep he dreams now and then; Z's on (`SleepWithZzz`). A click or a grab wakes him.
- Sleeping gives energy (`docs/features/stats.md`). Below 20 energy he is tired: no ball, no bone trips, short walks, yawns and breaks lying down. At 0 he crashes and sleeps until 50, whatever you do (2026-12-24, `Tiredness`).

## Fetching a bone (2026-12-24, `Core/BoneFetch/`, `Core/BoneCollect/`)

- Every 10 to 40 min, sooner the happier he is (`BoneClock`), he gets an idea, runs off the nearer edge with no monitor beyond, and trots back in with a bone. He tosses it, lies down to chew it and plays with it until you take it.
- A click on the bone takes it: 1 bone, which flies to the middle of the screen, shines and says "Bone collected!" (`BoneWindow`). A click elsewhere on him still opens the menu.
- Feed, Play ball, Pet and Rest wait until it's taken. Grabbed with the bone, he has it again after landing.
- At bond 10, 25, 50, 75 and 100 he brings a present instead: a click on the parcel gives a clothes piece you don't own, or 15 bones if you own them all. Once a day a parcel with 2 or 3 bones (2026-12-24, `Core/Presents/`). Not yet: an opening animation.
- Debug builds: the tray's "Fetch a bone (debug)" and "Bring a present (debug)" send him at once; C in the open menu shows the flight.

## Fetching his empty bowl (2026-12-24, `Core/BowlFetch/`)

- Hungry with Feed unlocked, he walks off the nearer free edge and comes back with his empty bowl, puts it down under your cursor and asks, following the cursor until he's fed (`BowlTrip`).
- Feed fills that bowl (`bowl_fill`). Petted, resting, after a trick or a grab he has it again; below 20 energy it's gone.

## Hidden in fullscreen (2026-12-22, `Core/Hiding/`)

- Hidden while a fullscreen game or video is the top window on his monitor: fullscreen and playing sound (`FullscreenFinder`). Checked every second; his menu closes at once.
- A browser or other app in F11 with nothing playing doesn't count, nor does a game behind Chrome or VS Code. A paused video brings him back after 5 s.
- On another monitor he stays (quiet with Quiet in fullscreen games). Neither he nor the ball goes onto that monitor by itself.

## Saving and starting (`Core/Saving/`, `Core/Startup/`)

- `settings.json` and `pet.json` survive a crash, a locked file and a full disk; an unreadable one is kept aside and he goes on from the save before it (2026-12-24, `SavedFile`).
- Only one Ronda runs at a time; a second start exits by itself (2026-12-24, `RunningCopy`).

## Not used yet

- `bone_trot_start`: he comes in already trotting.
- From the menu package: new strips, props and `docs/menu/new_clips.json`. It isn't merged into `ronda_anim.json`, and its `eat_loop` is outdated (the feeding package replaced that clip).
