# Ronda's menu: what to build

A small pop-out window that opens when you click Ronda. It has a dog house scene on top, then two tabs: **Interactives** (Feed, Play ball, Pet, Rest) and **Options** (Sound, Behaviour, Skin).

The pictures in `docs/menu/preview/` are the approved design. Match them. The hills and sky behind the window are only a fake desktop: don't build them.

App: C#, Avalonia. UI goes in `src/App`, rules and settings in `src/Core` (no Avalonia reference there), Windows calls in `src/Platform.Windows`, tests in `tests/Tests`. Follow the code rules in `.claude`.

## How to work

Build **one step at a time**. After each step: build, run the tests, then stop and tell the user what to click to check it. Don't start the next step on your own.

1. **The window.** Click on Ronda opens and closes it. Full look in day and night, both tabs, all pages. The scene may stand still. Buttons only show hover and pressed looks.
2. **The moving scene.** Sun, clouds, grass, butterflies, stars, fireflies, and the energy sign.
3. **Options.** All settings work and are saved.
4. **Interactives.** The four buttons make Ronda do things and change his energy.

Before step 1, read the existing pet window, animation player and state code, and reuse them. Don't write a second animation player.

## Files in this package

| where | what |
|---|---|
| `docs/menu/preview/*.png` | the approved look: day and night, every page, and what Ronda does (`ronda-actions.png`) |
| `docs/menu/new_clips.json` | new animation clips, same format as `ronda_anim.json`. Merge them into its `clips` (skip a name that already exists) |
| `src/App/Assets/Menu/*.png` | all pictures of the menu |
| `src/App/Assets/Sprites/strips/*.png` | the new clips, 96 × 96 px frames side by side, facing left |
| `src/App/Assets/Sprites/props/bowl_cream.png`, `ball_red.png` | new bowl and ball. Use these, not the old `bowl.png` and `ball.png` |
| `src/App/Assets/Fonts/Figtree-*.ttf` | the font, SemiBold (600) and Bold (700), with its license |

`eat_loop` already has the bowl in it, and `ball_bow_loop` and `ball_carry_loop` already have the ball in them.

**Pixel art rule:** scene pictures, signs and Ronda are shown at 2x, with no smoothing (`RenderOptions.BitmapInterpolationMode="None"`) and at whole pixel positions. The four `icon_*.png` files are already full size: show them at 1x (176 × 100).

---

# Step 1: the window

## Opening and closing
- **Click on Ronda** (an opaque pixel): open the menu. Click him again: close it. The X button and Esc close it too.
- **Click or drag?** Right now a press grabs him at once. Change that: on press, wait. If the mouse moves more than 4 px, or the press lasts longer than 250 ms, grab him as before. If it is released before that, it is a click.
- Starting a drag closes the menu.
- While the menu is open he stands still and looks at you: `look_loop`, with `look_blink` instead of one cycle every 3 to 6 s. When it closes he goes back to idle. If he is asleep, the menu opens but he keeps sleeping.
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
| close button | 378, 12, 38, 38 | soft, radius 11, icon `close` 16 × 16 |
| tab bar | 20, 236, 388, 52 | soft, radius 16 |
| tab Interactives | 24, 240, 188, 44 | radius 12, icon `paw` 20 × 16, 8 px gap, text 15 / 600 |
| tab Options | 216, 240, 188, 44 | same, icon `sliders` 18 × 15 |

A selected tab is acc with on-coloured text and icon. Not selected: no fill, soft2 on hover.

### Interactives

| button | position | icon |
|---|---|---|
| Feed | 20, 302, 188, 150 | `icon_feed` |
| Play ball | 220, 302, 188, 150 | `icon_play` |
| Pet | 20, 464, 188, 150 | `icon_pet` |
| Rest | 220, 464, 188, 150 | `icon_rest` |

Inside every button: the icon (176 × 100) is centred, 10 px from the top. The label is 15 / 600, centred, in a 16 px high line, 18 px from the bottom. All four labels must be at the same height. Radius 16, soft. Hover: soft2. Pressed: moves 2 px down. While he does it: acc with on-coloured text.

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

**Skin page:** three places at y 353, each 121 × 154, 12 px apart, radius 16. The first is his current look: 4 px acc frame, soft behind the picture `skin_blue` (2x = 112 × 104), and a 38 px high acc strip with "Blue". The other two are empty: 2 px dashed frame in line colour with a 30 × 30 `lock` in off colour. They can't be clicked. Centred below, at y 546: "More skins are coming later" (16 / 700).

There are **no** settings for snoring, quiet hours, when he gets bored, when he sleeps or how long he naps. His energy decides that.

### Small icons (path data, one colour: the text colour)

| icon | box | path |
|---|---|---|
| `close` | 8 × 8 | `M0 0h2v1h-2zM6 0h2v1h-2zM0 1h3v1h-3zM5 1h3v1h-3zM1 2h6v1h-6zM2 3h4v2h-4zM1 5h6v1h-6zM0 6h3v1h-3zM5 6h3v1h-3zM0 7h2v1h-2zM6 7h2v1h-2z` |
| `paw` | 16 × 13 | `M4 0h2v1h-2zM10 0h2v1h-2zM3 1h4v3h-4zM9 1h4v3h-4zM1 4h2v1h-2zM4 4h2v1h-2zM10 4h2v1h-2zM13 4h2v1h-2zM0 5h4v2h-4zM12 5h4v2h-4zM6 6h4v1h-4zM1 7h2v1h-2zM5 7h6v1h-6zM13 7h2v1h-2zM4 8h8v1h-8zM3 9h10v3h-10zM4 12h3v1h-3zM9 12h3v1h-3z` |
| `sliders` | 12 × 10 | `M3 0h2v1h-2zM3 1h2v1h-2zM0 2h12v1h-12zM3 3h2v1h-2zM3 4h2v1h-2zM8 5h2v1h-2zM8 6h2v1h-2zM0 7h12v1h-12zM8 8h2v1h-2zM8 9h2v1h-2z` |
| `play` | 8 × 8 | `M0 0h2v1h-2zM0 1h4v1h-4zM0 2h6v1h-6zM0 3h8v2h-8zM0 5h6v1h-6zM0 6h4v1h-4zM0 7h2v1h-2z` |
| `lock` | 10 × 10 | `M3 0h4v1h-4zM2 1h2v1h-2zM6 1h2v1h-2zM1 2h2v2h-2zM7 2h2v2h-2zM0 4h10v2h-10zM0 6h4v2h-4zM6 6h4v2h-4zM0 8h10v2h-10z` |

Draw them without anti-aliasing. Stretch each path from its whole box (so the empty edges stay), not from its own bounds.

Everything must work with the keyboard: Tab moves through it, Space or Enter presses, a 3 px vol ring shows the focus. Give the icon-only buttons names for screen readers: "Close", "Play a test bark", "Less", "More".

## Step 1 is done when
- A quick click opens the menu, and dragging him still works like before.
- Every page looks like its picture in `preview`, in day and in night.
- It opens on the correct side near each screen edge, and it is never cut off.

---

# Step 2: the moving scene

Draw from back to front. Positions are in px in the card, already at 2x. Strips with `_24f`, `_16f` or `_6f` in the name are **vertical**: frame 1 is on top. File sizes are half of the shown sizes.

| # | layer | when | position | motion |
|---|---|---|---|---|
| 1 | `sky_day`, `sky_night` | both | 0, 0, 428 × 216 | none. The moon is part of the night sky |
| 2 | `sun_day_16f` | day | 128 × 128, see the path | 16 frames at 4 fps |
| 3 | `clouds_day` | day | 0, 0, 428 × 216 | none |
| 4 | `stars1`, `stars2`, `stars3_night_6f` | night | 0, 0, 428 × 144 | flicker, see below |
| 5 | `falling_star_night` | night | 68 × 22 | two of them, see below |
| 6 | `foreground_day`, `foreground_night` | both | 0, 0, 428 × 236 | none |
| 7 | `energy_day`, `energy_night` | both | 20, 152, 124 × 34 | the bar, see below |
| 8 | `grass_day_24f`, `grass_night_24f` | both | 0, 152, 428 × 84 | 24 frames at 8 fps |
| 9 | `butterflies_day_24f` | day | 120, 108, 96 × 52 | 24 frames at 8 fps |
| 10 | `fireflies1_night`, `fireflies2_night` | night | 0, 106, 428 × 120 | repeat the picture twice side by side. Fade 0.15 ↔ 1 while drifting from (-6, 4) to (6, -4): the first in 3.6 s, the second in 2.7 s in the other direction |
| 11 | `sign_day`, `sign_night` | both | 12, 0, 208 × 84 | none |
| 12 | close button | both | 378, 12 | |

**Sun path**, one trip in 48 s, then again. Top left corner of the sun at these moments, moving straight between them in whole pixels: 0 s (-96, 104) · 4 s (-60, 60) · 8 s (-28, 32) · 10 s (56, -16) · 12 s (136, -38) · 19 s (180, -42) · 27 s (230, -44) · 35 s (284, -40) · 39 s (320, -26) · 43 s (350, 12) · 46 s (368, 48) · 48 s (380, 88). Start at 15 s.

**Stars:** each layer rests on frame 1. Once per cycle it plays 2, 3, 4, 5, 2, 6, 2 for about 1 s and goes back to 1. Cycles: 5.3 s, 7.1 s and 4.4 s, so they never flicker together.

**Falling stars:** the first starts at (240, 60) every 9 s and moves by (-312, 60) in 0.9 s. The second starts at (372, -18) every 14 s and moves by (-96, 18) in 0.85 s. They fade in and out quickly.

**Energy bar:** ten slots inside the sign. Slot `i` (0 to 9) is at x = 54 + 8 × i, y = 162, 6 × 14 px. Filled slots = energy / 10, rounded up. The top 4 px of a slot are lighter.

| energy | light | main |
|---|---|---|
| above 50 | `#B6E67A` | `#6FB83F` |
| 20 to 50 | `#FFD98A` | `#F0A02E` |
| below 20 | `#FF9C8A` | `#D9402F` |

Screen readers and the tooltip say "Energy 70%".

Run one timer for the whole scene, and **stop it while the menu is closed**. If Windows has animations turned off, show still pictures.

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

- Save every change at once to `%APPDATA%\Ronda\settings.json`. A missing or broken file means defaults, never a crash.
- If the app already has settings, use that code instead of making a second one.
- The play button plays one random bark at the current volume. If the app can't play sounds yet, disable that button and say so. Ask the user before adding an audio library.
- If a setting needs something the app can't do yet (finding calls or games), save it and list it as "not connected yet". Don't fake it.

---

# Step 4: what the four buttons do

One thing at a time. A new press replaces the one that is running. The button is lit while he does it. `ronda-actions.png` shows every pose.

| button | what he does | energy |
|---|---|---|
| **Feed** | `eat_loop` 3.6 s → `happy_loop` 1.3 s with hearts → idle | +10 while eating |
| **Play ball** | `ball_bow_loop` 0.9 s → the ball flies away → he runs after it (`run_loop`) and back with the ball in his mouth → `ball_carry_loop` 1.3 s → idle | -15 |
| **Pet** | `happy_loop` 2.6 s with hearts → idle | 0 |
| **Rest** | `sit` 0.4 s → `lie_loop` 0.9 s → `sleep_loop` with zzz until his energy is 100 (at least 5 s) → `lie_loop` 0.7 s → idle | +8 a minute |

- **Too tired:** below 20 energy, Play ball shows `tired_loop` for 2 s with the sweat drop and a bubble "Too tired...", then he does Rest.
- **Waking him:** any button, a click or a drag wakes him up.
- **The ball:** use `ball_red.png` at 2x. It starts at his front paws, flies about 340 px to the side with more room, 110 px high, in 0.4 s. He turns, runs there, takes it, turns and runs back. Never leave the screen. The ball needs its own small click-through window, or a bigger pet window.
- **Hearts:** three `heart.png` at 2x, at (22, 46), (58, 30) and (94, 44) in his 192 × 192 box, 0.4 s apart. Each rises 42 px and fades in 1.2 s, again and again.
- **zzz:** `zzz.png` at 2x at (66, 92), rises and fades in 2 s. **Sweat drop:** `sweat.png` at 2x at (72, 6).
- Switch clips when a loop cycle ends, like the rest of the app. Dragging him stops everything at once.

## Energy
0 to 100, starts at 100, saved between runs. The sign in the scene always shows the real number. A focus minute costs 1 and a finished task costs 5 (when those exist).

His energy also decides when he lies down bored and when he falls asleep, if nobody touches the PC:

| energy | bored after | then asleep after |
|---|---|---|
| above 50 | 4 min | 8 more min |
| 20 to 50 | 2 min | 3 more min |
| below 20 | tired, asleep in about 10 s | |

After a crash below 20 he sleeps 10 minutes and wakes up with 100.

Put the energy rules in `src/Core`, with unit tests: the limits 20 and 50, never below 0 or above 100, and Play ball at 19 and at 20.

---

# Not decided yet
Keep these as constants in one place, because the user may change them: when night starts (20:00 to 7:00), all energy amounts and times, the 2 h gaming limit, and closing the menu when a drag starts.
