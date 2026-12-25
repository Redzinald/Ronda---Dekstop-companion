# Ronda's menu: what to build

**For looks, places and tabs, `LOOK_SPEC.md` wins** (2026-12-25): the colours, fonts, sizes and pictures below are the older design. What things do still counts.

A small pop-out window that opens when you click Ronda. It has a dog house scene on top, then three tabs: **Interactives** (Feed, Snacks, Play ball, Pet, Rest), **Clothes** (empty for now; added 2026-12-22, after the pictures in `preview`, which show two tabs) and **Options** (Sound, Behaviour, Skin).

The pictures in `docs/menu/preview/` are the approved design. Match them. The hills and sky behind the window are only a fake desktop: don't build them.

App: C#, Avalonia. UI goes in `src/App`, rules and settings in `src/Core` (no Avalonia reference there), Windows calls in `src/Platform.Windows`, tests in `tests/Tests`. Follow the code rules in `.claude`.

## How to work

Build **one step at a time**. After each step: build, run the tests, then stop and tell the user what to click to check it. Don't start the next step on your own.

1. **The window.** Click on Ronda opens and closes it. Full look in day and night, both tabs, all pages. The scene may stand still. Buttons only show hover and pressed looks.
2. **The living background.** Sun, grass, butterflies, stars, falling stars, fireflies, and the energy sign.
3. **Options.** All settings work and are saved.
4. **Interactives.** The four buttons make Ronda do things.

Before step 1, read the existing pet window, animation player and state code, and reuse them. Don't write a second animation player.

## Files in this package

| where | what |
|---|---|
| `docs/menu/preview/*.png` | the approved look: day and night, every page, the moving background at given seconds (`motion-day.png`, `motion-night.png`), and what Ronda does (`ronda-actions.png`) |
| `docs/menu/new_clips.json` | new animation clips, same format as `ronda_anim.json`. Merge them into its `clips` (skip a name that already exists) |
| `src/App/Assets/Menu/*.png` | all pictures of the menu |
| `src/App/Assets/Sprites/strips/*.png` | the new clips, 96 × 96 px frames side by side, facing left |
| `src/App/Assets/Sprites/props/bowl_cream.png`, `ball_red.png` | new bowl and ball. Use these, not the old `bowl.png` and `ball.png` |
| `src/App/Assets/Fonts/Figtree-*.ttf` | the font, SemiBold (600) and Bold (700), with its license |

`eat_loop` already has the bowl in it, and `ball_bow_loop` and `ball_carry_loop` already have the ball in them.

**Pixel art rule:** scene pictures, signs and Ronda are shown at 2x, with no smoothing (`RenderOptions.BitmapInterpolationMode="None"`) and at whole pixel positions. The five `icon_*.png` files are already full size: show them at 1x (176 × 100). The small icons in the tabs and on small buttons are the exception: they are smooth, see "Small icons".

---

# Step 1: the window

## Opening and closing
- **Click on Ronda** (an opaque pixel): open the menu. Click him again: close it. The X button and Esc close it too.
- **Click or drag?** Right now a press grabs him at once. Change that: on press, wait. If the mouse moves more than 4 px, or the press lasts longer than 250 ms, grab him as before. If it is released before that, it is a click.
- Starting a drag closes the menu.
- While the menu is open he stands still and looks at you: `look_loop`, with `look_blink` instead of one cycle every 3 to 6 s. When it closes he goes back to idle. If he is asleep, the click wakes him: the menu opens and he looks at you once he's up (built 2026-12-23).
- Opening animation: 0.32 s, scale 0.2 → 1 with a small overshoot (cubic-bezier 0.2, 1.5, 0.4, 1), fade in, growing from the tail.
- The menu is its own window: no title bar, transparent, always on top, not in the taskbar, not resizable. Clicks on the transparent parts go through to the apps below.

## Place on the screen
- Card: 428 × 634, corner radius 22. Leave at least 40 px of transparent window around it for the shadow and the tail.
- Normally on Ronda's **left**: the card's right edge is 26 px left of his 192 × 192 box, and its bottom edge is 42 px above the bottom of that box.
- No room on the left: put it on his right, 26 px away, and mirror the tail.
- Keep the whole card inside the work area of the screen he is on. The tail stays at the height of his head.
- Check it at 100%, 125% and 150% Windows scaling.

## Colours

| name | day | night | used for |
|---|---|---|---|
| bg | `#F6FAEE` | `#16213F` | card |
| ink | `#22331F` | `#EEF2FF` | text, small icons |
| line | `#D6E2C6` | `#2B3A63` | lines between rows, dashed frames |
| soft | `#E2ECD3` | `#263560` | buttons, tab bar |
| soft2 | `#CFDFB8` | `#34457A` | hover |
| acc | `#3C7A3A` | `#FFC861` | selected, switch on |
| on | `#FFFFFF` | `#2A1C05` | text on acc, knob of a switch that is on |
| off | `#7C9373` | `#5F70A0` | switch off, locks |
| vol | `#DD7A1F` | `#FFC861` | volume slider, keyboard focus ring |
| track | `#CBDCB3` | `#34457A` | empty part of the slider |
| edge | `#B5CB9C` | `#5068A8` | 2 px outline around the card and tail |
| shadow | `rgba(30,50,25,.35)` | `rgba(4,8,20,.6)` | 0 / 16 px, blur 36 px |

Put them in a day and a night theme dictionary, so one switch changes everything.

**Day or night:** by the PC's local time, checked every minute. Night is 20:00 to 7:00 (one constant each, easy to change). Add a way to force day or night while developing.

## Layout
All positions are `x, y, width, height` in px from the card's top left corner. There is one 20 px margin on the left, right and bottom.

| part | position | details |
|---|---|---|
| scene | 0, 0, 428, 236 | clipped to the card's top corners. The grass hangs over the card colour |
| tail | 427, 532, 26, 36 | triangle pointing right, bg colour. Behind it the same shape in edge colour at 429, 529, 28, 42 |
| Ronda sign | 12, 0, 208, 84 | `sign_day` / `sign_night` |
| energy sign | 20, 152, 124, 34 | `energy_day` / `energy_night`, behind the grass |
| snacks sign | 66, 78, 68, 38 | `snacks_tag_day` / `snacks_tag_night`, left of the bones sign on every tab. How many snacks you have, like the bones sign: 16 / 700, centred in 100, 82, 30, 34; 4 digits shrink to fit. Tooltip and screen reader: "You have 3 snacks" |
| bones sign | 140, 78, 68, 38 | `bones_tag_day` / `bones_tag_night`, hangs under the Ronda sign on every tab. How many bones you have: 16 / 700, centred in 174, 82, 30, 34; 4 digits shrink to fit. Tooltip and screen reader: "You have 9 bones" |
| close button | 378, 12, 38, 38 | soft, radius 11, icon `close` |
| tab bar | 20, 236, 388, 52 | soft, radius 16. The tabs below are the old layout: icon above the word and four tabs since 2026-12-23, see `PAGES_SPEC.md`, step 1 |
| tab Interactives | 24, 240, 124, 44 | radius 12, icon `paw`, 8 px gap, text 15 / 600 |
| tab Clothes | 152, 240, 124, 44 | same, icon `shirt` (2026-12-22: the tabs were 188 wide at 24 and 216 before Clothes came in) |
| tab Options | 280, 240, 124, 44 | same, icon `sliders` |

A selected tab is acc with on-coloured text and icon. Not selected: no fill, soft2 on hover.

### Interactives

These five are its Care page; the Tricks page beside it: `docs/features/tricks.md`.

| button | position | icon |
|---|---|---|
| Feed | 20, 346, 188, 128 | `icon_feed` |
| Snacks | 220, 346, 188, 128 | `icon_snacks` |
| Play ball | 20, 486, 121, 128 | `icon_play` |
| Pet | 153, 486, 122, 128 | `icon_pet` |
| Rest | 287, 486, 121, 128 | `icon_rest` |

Inside every button: the icon (176 × 100) is centred, at the top; the three narrow ones cut its empty sides. The label is 15 / 600, centred, 11 px from the bottom. All labels must be at the same height. Radius 16, soft. Hover: soft2. Pressed: moves 2 px down. While he does it: acc with on-coloured text.

### Options
Three page names at y 292, each 129.3 × 42: **Sound, Behaviour, Skin** (15 / 600, selected 15 / 700 with a 3 px acc line under it). Under all of them a 1 px line.

The rows start at y 335, x 20, 388 wide, **68 high**, with a 1 px line under each row but the last. Label on the left 16 / 700, controls on the right, 8 px apart, centred vertically. The right edge of every control is at x 408.

| page | rows |
|---|---|
| Sound | **Volume**: slider, "50%" (44 wide, right aligned), play button 38 × 38 with icon `play` · **Mute** · **Quiet in fullscreen games** · **Quiet during calls** |
| Behaviour | **Walks around** · **Gaming bark**: `-` "2 h" `+`, then the switch. At 75% opacity when the switch is off · **Start with Windows** |
| Skin | see below |

- Switch: 50 × 28, radius 14, off or acc. Knob 20 × 20, 4 px from the edge: white when off, on when on.
- Slider: line 8 px high, vol and track. Knob 24 × 24: bg with a 4 px vol ring.
- Small buttons (`-`, `+`, play, close): 38 × 38, radius 11, soft, text 17 / 700.

**Skin page:** three places at y 353, each 121 × 154, 12 px apart, radius 16. The first is his current look: 4 px acc frame, soft behind the picture `skin_blue` (2x = 112 × 104), and a 38 px high acc strip with "Blue". The other two are empty: 2 px dashed frame in line colour with a `lock` in off colour, centred. They can't be clicked. Centred below, at y 546: "More skins are coming later" (16 / 700).

There are **no** settings for snoring, quiet hours, when he gets bored, when he sleeps or how long he naps.

### Small icons (path data, one colour: the text colour)

| icon | size | draw | path |
|---|---|---|---|
| `paw` | 20 × 18 | filled | `M4.9 3.7a2.1 2.9 0 1 0 4.2 0a2.1 2.9 0 1 0 -4.2 -0zM10.9 3.7a2.1 2.9 0 1 0 4.2 0a2.1 2.9 0 1 0 -4.2 -0zM.79 8.79a1.9 2.5 -18 1 0 3.61 -1.17a1.9 2.5 -18 1 0 -3.61 1.17zM15.59 7.61a1.9 2.5 18 1 0 3.61 1.17a1.9 2.5 18 1 0 -3.61 -1.17zM10 8.4c-2.6 0-5.4 3.2-5.4 5.9 0 1.7 1.1 2.8 2.6 2.8 1.1 0 1.8-.6 2.8-.6s1.7.6 2.8.6c1.5 0 2.6-1.1 2.6-2.8 0-2.7-2.8-5.9-5.4-5.9z` |
| `sliders` | 20 × 18 | line, 2 px | `M1.5 5h3M10 5h8.5M1.5 13h8.5M15.5 13h3M4.4 5a2.6 2.6 0 1 0 5.2 0a2.6 2.6 0 1 0 -5.2 -0zM10.4 13a2.6 2.6 0 1 0 5.2 0a2.6 2.6 0 1 0 -5.2 -0z` |
| `shirt` | 20 × 18 | line, 2 px | `M7 1.5Q10 4.5 13 1.5L18.5 4.5L16.5 8.5L14.5 7.5V16.5H5.5V7.5L3.5 8.5L1.5 4.5Z` (added 2026-12-22) |
| `close` | 16 × 16 | line, 2.5 px | `M3 3L13 13M13 3L3 13` |
| `play` | 16 × 16 | filled | `M4 3.2v9.6c0 .9 1 1.5 1.8 1l7.6-4.8c.7-.5.7-1.5 0-2l-7.6-4.8c-.8-.5-1.8.1-1.8 1z` |
| `lock` | 26 × 28 | line, 2.5 px | `M7.5 12V8.5a5.5 5.5 0 0 1 11 0V12M6.5 12h13a2.5 2.5 0 0 1 2.5 2.5v8a2.5 2.5 0 0 1 -2.5 2.5h-13a2.5 2.5 0 0 1 -2.5 -2.5v-8a2.5 2.5 0 0 1 2.5 -2.5zM13 17v3` |

These six are **smooth** icons, not pixel art, so their lines look as thick as the letters next to them. Draw them with normal anti-aliasing at exactly this size: one unit in the path is 1 px. Never stretch them to another size. Lines have round ends and round corners (`StrokeLineCap="Round"`, `StrokeJoin="Round"`). Put each path in a box of the given size, so it keeps its place. Place the box on whole pixels (`UseLayoutRounding="True"`).

Everything must work with the keyboard: Tab moves through it, Space or Enter presses, a 3 px vol ring shows the focus. Give the icon-only buttons names for screen readers: "Close", "Play a test bark", "Less", "More".

## Step 1 is done when
- A quick click opens the menu, and dragging him still works like before.
- Every page looks like its picture in `preview`, in day and in night.
- It opens on the correct side near each screen edge, and it is never cut off.

---

# Step 2: the living background

The still picture becomes a small living scene. Everything that moves:

| day | night |
|---|---|
| the sun crosses the sky and its rays turn | stars flicker now and then |
| grass and flowers sway | stars fall now and then |
| two butterflies fly around | grass and flowers sway |
| | fireflies glow and drift |

`docs/menu/preview/motion-day.png` and `motion-night.png` show how it looks at given seconds. Clouds, moon, trees, fence, house, signs and the close button stand still.

## How to build it
- **One control** draws the whole scene, for example `SceneView`, with its own `Render`. It replaces the still picture. Don't make a control and a timer for every layer.
- **One clock.** `t` is the number of seconds since the menu opened, from a `Stopwatch`. Every position and frame is worked out from `t` with the rules below. Never add up steps frame by frame, because that drifts and stutters.
- Put the rules in a small class without any Avalonia types, so they can be unit tested.
- A timer redraws about **30 times a second while the menu is open**. Stop it when the menu starts to pop out, and start again from `t = 0` the next time it opens. A closed menu must use no CPU.
- Load every picture once and keep it. Don't load pictures or cut them up while drawing: draw a part of the strip with `DrawImage(picture, sourceRect, destRect)`.
- Nearest neighbour only (`RenderOptions.BitmapInterpolationMode="None"`). Pictures are shown at 2x. Round every position to whole pixels.
- Clip the scene to 428 × 236 with the card's round top corners (22).
- If Windows has animations turned off, draw `t = 0` once and start no timer.
- When day turns to night while the menu is open, just switch to the other set of layers.

## Layers
Draw from back to front. Positions and sizes are in px in the card, already at 2x. The files are half that size. Strips (`_24f`, `_16f`, `_6f`) are **vertical**, and **frames count from 0**: frame `f` starts at row `f × frame height`.

| # | file | when | x, y, width, height | frame |
|---|---|---|---|---|
| 1 | `sky_day` / `sky_night` | both | 0, 0, 428, 216 | |
| 2 | `sun_day_16f` | day | moves, 128 × 128 | `floor(t × 4) mod 16` |
| 3 | `clouds_day` | day | 0, 0, 428, 216 | |
| 4 | `stars1_night_6f`, `stars2_night_6f`, `stars3_night_6f` | night | 0, 0, 428, 144 | see Stars |
| 5 | `falling_star_night`, twice | night | moves, 68 × 22 | |
| 6 | `foreground_day` / `foreground_night` | both | 0, 0, 428, 236 | |
| 7 | `energy_day` / `energy_night` and the bar | both | 20, 152, 124, 34 | see Energy bar |
| 8 | `grass_day_24f` / `grass_night_24f` | both | 0, 152, 428, 84 | `floor(t × 8) mod 24` |
| 9 | `butterflies_day_24f` | day | 120, 108, 96, 52 | `floor(t × 8) mod 24` |
| 10 | `fireflies1_night`, `fireflies2_night` | night | move, 214 × 120, each twice | |
| 11 | `sign_day` / `sign_night` | both | 12, 0, 208, 84 | |

The order matters: the sun and the falling stars go **behind** the trees, the house and the Ronda sign, and the grass goes **in front of** the energy sign.

## Sun (day)
One trip takes 48 s and then starts again. `p = (t + 15) mod 48`. Find the two rows around `p`, go in a straight line between them, and round x and y to **even** numbers, so the sun stays on the pixel grid.

| p (s) | 0 | 4 | 8 | 10 | 12 | 19 | 27 | 35 | 39 | 43 | 46 | 48 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| x | -96 | -60 | -28 | 56 | 136 | 180 | 230 | 284 | 320 | 350 | 368 | 380 |
| y | 104 | 60 | 32 | -16 | -38 | -42 | -44 | -40 | -26 | 12 | 48 | 88 |

## Stars (night)
Each of the three layers rests on frame 0 and flares for about a second once per cycle. The cycles are different, so they never flare together for long.

| layer | cycle | offset |
|---|---|---|
| `stars1` | 5.3 s | 0 |
| `stars2` | 7.1 s | 2 |
| `stars3` | 4.4 s | 1 |

`u = ((t + offset) mod cycle) / cycle`, then:

| u | below 0.40 | 0.40 | 0.43 | 0.46 | 0.49 | 0.52 | 0.55 | 0.58 | from 0.62 |
|---|---|---|---|---|---|---|---|---|---|
| frame | 0 | 1 | 2 | 3 | 4 | 1 | 5 | 1 | 0 |

## Falling stars (night)
Two stars use the same picture. `s = (t - first) mod period`. Before `first`, and when `s` is past `gone`, draw nothing.

| | first | period | start x, y | moves by | move time | steps | fully visible until | gone at |
|---|---|---|---|---|---|---|---|---|
| star A | 1.2 s | 9 s | 240, 60 | -312, 60 | 0.90 s | 24 | 0.54 s | 0.90 s |
| star B | 5.5 s | 14 s | 372, -18 | -96, 18 | 0.84 s | 12 | 0.84 s | 1.40 s |

- Position: `q = min(1, floor(s / moveTime × steps) / steps)`, then start + move × q.
- Opacity: from 0 to 1 in the first 1% of the period, stays 1 until "fully visible until", then goes down to 0 at "gone at".

## Fireflies (night)
Each picture is 214 × 120 and is drawn **twice side by side** to fill 428.

- `a1 = 0.5 - 0.5 × cos(π × t / 3.6)` for `fireflies1`
- `a2 = 0.5 + 0.5 × cos(π × (t + 1.3) / 2.7)` for `fireflies2`
- x = `-6 + 12 × a` (and 214 more for the second copy), y = `110 - 8 × a`, opacity = `0.15 + 0.85 × a`

## Energy bar
Ten slots inside the sign. Slot `i` (0 to 9) is at x = 54 + 8 × i, y = 162, 6 × 14 px. Filled slots = energy / 10, rounded up. The top 4 px of a slot are lighter. Energy is his real one (`docs/features/stats.md`).

| energy | light | main |
|---|---|---|
| above 50 | `#B6E67A` | `#6FB83F` |
| 20 to 50 | `#FFD98A` | `#F0A02E` |
| below 20 | `#FF9C8A` | `#D9402F` |

Screen readers and the tooltip say "Energy 70%".

## Numbers for the unit tests
The falling star positions are before rounding to whole pixels.

| t | sun x, y, frame | stars 1, 2, 3 | star A | star B |
|---|---|---|---|---|
| 0 | 154, -40, 0 | 0, 0, 0 | none | none |
| 1.6 | 164, -40, 6 | 0, 4, 1 | 110, 85 | none |
| 2.35 | 170, -42, 9 | 2, 1, 0 | none | none |
| 3.1 | 174, -42, 12 | 1, 0, 0 | none | none |
| 6 | 192, -42, 8 | 0, 0, 1 | none | 316, -7.5 |
| 10.6 | 222, -44, 10 | 0, 0, 0 | 110, 85 | none |
| 17 | 264, -42, 4 | 0, 0, 0 | none | none |
| 31 | 368, 48, 12 | 0, 0, 0 | none | none |

## Step 2 is done when
- Day: within a few seconds you see the rays turn, the grass sway and the butterflies move. After 15 to 30 s the sun has clearly moved.
- Night: a star falls about 1 s after opening, then one every few seconds. Stars flicker, not all at once. Fireflies glow softly.
- Nothing jumps when a loop starts again, and nothing is blurry.
- `motion-day.png` and `motion-night.png` match what the control draws at the same `t`. Save a few pictures of it and compare.
- With the menu closed, the app uses no more CPU than before.

---

# Step 3: Options

| setting | default | does |
|---|---|---|
| Volume | 50% | volume of all his sounds |
| Mute | off | no sounds at all |
| Quiet in fullscreen games | on | no sounds while a fullscreen app is in front. The gaming bark still plays |
| Quiet during calls | on | no sounds during a call |
| Walks around | on | off: he never walks by himself |
| Gaming bark | on, 2 h | barks when you have been gaming longer than this, 1 to 8 h |
| Start with Windows | on | Run key in the registry for the current user |

- Save every change at once to `%APPDATA%\Ronda\settings.json`. A missing or broken file means the save before it, or the defaults, never a crash.
- If the app already has settings, use that code instead of making a second one.
- The play button plays one random bark at the current volume. If the app can't play sounds yet, disable that button and say so. Ask the user before adding an audio library.
- If a setting needs something the app can't do yet (finding calls or games), save it and list it as "not connected yet". Don't fake it.

---

# Step 4: what the four buttons do

One thing at a time. A new press replaces the one that is running. The button is lit while he does it. `ronda-actions.png` shows every pose.

| button | what he does |
|---|---|
| **Feed** | the menu closes → the bowl lands where he stands → eats 30 s (40 bites) → licks the bowl → pushes it to the nearer screen edge and off it (can't be grabbed or clicked while pushing) → idle (no `happy_loop`; built 2026-12-19, `docs/features/feeding.md`). Once every 6 h: after his last bite the tile is greyed out and says "Feed in 5 h 42 min" until he's hungry again (built 2026-12-22) |
| **Snacks** | the menu closes → a biscuit on your cursor, he sits down and takes it from your hand (`docs/features/snacks.md`) |
| **Play ball** | `ball_bow_loop` 0.9 s → the ball flies away → he runs after it (`run_loop`) and back with the ball in his mouth → `ball_carry_loop` 1.3 s → idle (built so far, 2026-12-22: the throw, high, head height or low; he runs after it, catches it, holds it and drops it where he caught it; no bow, no bringing it back) |
| **Pet** | `happy_loop` 2.6 s with hearts → idle (built instead, 2026-12-22: the menu closes and a drawn hand pets him with hearts, a random kind each time: strokes, head pats or a belly rub, start → loop × 3 → end, 5.75–7.1 s → idle; `docs/features/petting.md`) |
| **Rest** | `sit` 0.4 s → `lie_loop` 0.9 s → `sleep_loop` with zzz → `lie_loop` 0.7 s → idle (built instead, 2026-12-23: `lie_down` → `rest_loop`, 1 min lying in all → `doze_off` → asleep 10 min → `wake_up`; `docs/features/rest.md`) |

- **Waking him:** any button, a click or a drag wakes him up.
- **The ball:** use `ball_red.png` at 2x. It starts at his front paws, flies about 340 px to the side with more room, 110 px high, in 0.4 s. He turns, runs there, takes it, turns and runs back. Never leave the screen. The ball needs its own small click-through window, or a bigger pet window. Built so far (2026-12-22): the button closes the menu and throws the ball from his paws with gravity and bounces, in its own click-through window; he doesn't bow, chase or carry it yet (numbers in `docs/features/ball-and-fetch.md`).
- **Hearts:** three `heart.png` at 2x, at (22, 46), (58, 30) and (94, 44) in his 192 × 192 box, 0.4 s apart. Each rises 42 px and fades in 1.2 s, again and again.
- **zzz:** `zzz.png` at 2x at (66, 92), rises and fades in 2 s. **Sweat drop:** `sweat.png` at 2x at (72, 6).
- Switch clips when a loop cycle ends, like the rest of the app. Dragging him stops everything at once.
- What each of them does to his energy: `docs/features/stats.md`.

---

# Not decided yet
Keep these as constants in one place, because the user may change them: when night starts (20:00 to 7:00), the 2 h gaming limit, and closing the menu when a drag starts.
