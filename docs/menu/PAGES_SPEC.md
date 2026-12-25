# Stats, Shop and Clothes: what to build

**For looks, places and tabs, `LOOK_SPEC.md` wins** (2026-12-25): the colours, fonts, sizes and pictures below are the older design. What the pages do still counts.

Three more pages for the menu in `MENU_SPEC.md`. Its window, colours, scene, small-icon rules, keyboard rules and pixel art rule apply here too. Designed 2026-12-23. Built so far: the Stats page (`docs/features/stats.md`; always grown for now, 2026-12-24), the Clothes page (`docs/features/clothes.md`) and the Shop page (`docs/features/shop.md`), both without the puppy text; the Shop also without him fetching the parcel.

The pictures in `docs/menu/preview/` named `*-stats-*`, `*-shop*` and `*-clothes*` are the approved design. Match them. Their names, dates and numbers are examples.

## How to work

Build **one step at a time**, in the order the user picks. After each step: build, run the tests, stop and tell the user what to click. Never show made-up numbers in the app: if something below doesn't exist yet, build it first or leave that part out, and say so.

| step | page | needs first |
|---|---|---|
| 1 | Five tabs and **Stats** | built, with real energy, mood and bond (2026-12-24). Growing up needs the puppy's clips (only his idle and tired loops are drawn) |
| 2 | **Clothes** | the clothes drawn over him in every clip (in the repo: `Sprites/clothes/`, `Sprites/wear.json`, scripts in `ClaudeDrawItems/clothes/`) |
| 3 | **Shop** | step 2, the focus timer (it earns the bones), and leaving the screen and coming back |

## Decided by the user

- Stats has a Bond meter. It doesn't say how many throws are left until he sleeps.
- Two sizes only, puppy and grown. No growth in cm per day: "Puppy, 19 days until he's grown".
- Clothes: him in the middle, body parts at the sides with a line to that part, then choose from the clothes he has; full costumes at the bottom.
- Nothing hangs: wooden pegs and then steel clips both looked off. Each piece is a tile, worn by a faded him.
- He starts with the collar, the trail boots and the beanie.
- Shop: its own tab. No text about how bones are earned. The button says "Buy for 7" and a bone, or "Can't afford 4" and a bone.

- Prices (2026-12-23): neck, face and paws 3, head 4, body 7, all colours included.
- The shop sells all 37 pieces, the 2027 glasses too. Prices now go by piece: 221 bones for what he doesn't start with (`docs/features/shop.md`).

- Energy, mood and bond (2026-12-24): all numbers in `docs/features/stats.md`. Bond can also go down.
- He is always grown for now (2026-12-24): no puppy, no puppy date, no pale shape.

## Not confirmed: ask before building

- 1 bone per finished focus session; nothing for feeding, playing or petting (so nobody grinds).
- Grown on day 27, or sooner with focus and care.
- What's in the six costumes.
- If he's grabbed, or the app closes, while he fetches a piece, it's still yours.

## Pictures

All in `src/App/Assets/Menu/` unless noted. Pixel art, shown at 2x. `_day` / `_night` pairs.

| file | size (art px) | what |
|---|---|---|
| `beam` | 194 x 6 | the wooden beam he stands on, all three pages |
| `measuring_post` | 18 x 58 | Stats: 1 art px = 1 cm, 0 to 50 |
| `grown_shape` | 96 x 96 | Stats: his full size as a pale shape, facing right |
| `stat_food`, `stat_energy`, `stat_mood`, `stat_bond` | 62 x 21 | the energy sign with other pictures and 4 px of chain on top |
| `part_tag`, `part_tag_*_on` | 48 x 21 | Clothes: swing tag, hole on the right. Mirror it for the right side |
| `clothes_tiles.png` | 72 pictures of 56 x 51, side by side | each piece on him, him at 40% so the piece stands out, see-through around him. In the order below. One file for day and night |
| `costume_tiles.png` | 10 pictures of 56 x 51, side by side | him in each full costume, not faded, in the order below. One file for day and night |
| `awning` | 194 x 13 | Shop |
| `bones_tag` | 34 x 19 | the scene, on every tab: how many bones you have (`MENU_SPEC.md`, Layout) |
| `buy_button_*_5f` | 94 x 22 each, 5 under each other | the raised button: 0 green (gold at night), 1 the same pressed, 2 pale, 3 pale pressed, 4 flat, for disabled |
| `wardrobe_icons.png` | 4 pictures of 28 x 22, side by side | Clothes: trunk shut, trunk open, basket empty, basket full. One file for day and night |
| `bone.png` | 11 x 7 | Shop: the bone on the button |
| `Sprites/props/parcel.png` | 12 x 12 | the parcel in his mouth |
| `Sprites/strips/puppy_idle_loop.png`, `puppy_tired_loop.png` | 24 frames of 96 x 96, 8 fps | the puppy, facing left. Not in `ronda_anim.json` |

**Order in `clothes_tiles.png`** (0 to 71): beanie mustard, beanie charcoal, propeller hat, party hat gold, party hat silver, cone, visor, glasses gold, glasses silver, scarf mustard, scarf charcoal, bandana, collar, bow tie burgundy, bow tie navy, tuxedo bow tie, puffer burgundy, puffer green, raincoat olive, raincoat navy, raincoat yellow, bomber, hi-vis yellow, hi-vis orange, harness olive, harness black, hot dog, box, trail boots, rain boots, camo helmet woodland, camo helmet desert, camo helmet arctic, camo helmet navy, fedora black, fedora cream, fedora burgundy, plunger, 6 7 glasses lime, 6 7 glasses cyan, dog tags steel, dog tags gold, silk tie red, silk tie black, silk tie gold, camo jacket woodland, camo jacket desert, camo jacket arctic, camo jacket navy, pinstripe suit black, pinstripe suit cream, pinstripe suit burgundy, banana peel, combat boots black, combat boots tan, two-tone shoes black, two-tone shoes brown, socks and slides blue, socks and slides pink, moon helmet, moon suit white, moon suit orange, moon suit navy, classic suit navy, classic suit charcoal, classic suit beige, tracksuit blue, tracksuit black, tracksuit red, moon boots white, moon boots orange, moon boots navy.

**Order in `costume_tiles.png`:**

| # | costume | pieces |
|---|---|---|
| 0 | Winter walk | mustard beanie, mustard scarf, green puffer vest, trail boots |
| 1 | Rainy day | yellow raincoat, rain boots |
| 2 | New Year | gold party hat, gold 2027 glasses, tuxedo bow tie |
| 3 | Cyber | visor, black harness, trail boots |
| 4 | Biker | bandana, bomber jacket |
| 5 | Snack time | propeller hat, hot dog |
| 6 | Military | woodland camo helmet, steel dog tags, woodland camo jacket, black combat boots |
| 7 | Mafia | black fedora, red silk tie, black pinstripe suit, black two-tone shoes |
| 8 | Brainrot | plunger, lime 6 7 glasses, banana peel, blue socks and slides |
| 9 | Astronaut | moon helmet, white moon suit, white moon boots |

## Colours to add

| name | day | night | used for |
|---|---|---|---|
| dim | `#54694B` | `#A9B6DC` | second-line text, text on a disabled button |
| tag text / small text | `#22331F` / `#66502F` | `#1D1408` / `#4A3A20` | swing tags; on a chosen tag both are `on` |
| string | `#3A2113` | `#CDBB9B` | string to a tag that isn't chosen; the chosen one is `acc` |
| ring, outline / fill | `#3A2113` / `#FFFAF0` | `#15101C` / `#FFE9BD` | where a string is tied to him |
| wood outline / light / main | `#3A2113` / `#F0C68A` / `#D09556` | `#15101C` / `#B0845F` / `#825B45` | measuring arm, stall posts |
| bones number | `#3A2113` | `#F6E6C8` | the number on the bones sign |
| bond slots, light / main | `#A9D6FF` / `#4A93DC` | same | Bond never turns yellow or red |

Positions below are `x, y, width, height` in px from the card's top left, like in `MENU_SPEC.md`. Text sizes are `size / weight`.

---

# Step 1: five tabs and Stats

## Tabs
Five don't fit with the icon beside the word, so the icon sits above it: icon 20 x 18, 3 px gap, 13 / 600 text, 44 px high, radius 12. The bar stays 20, 236, 388, 52. Each tab is as wide as its word plus an equal share of what's left, 4 px apart:

| Interactives | Stats | Shop | Clothes | Options |
|---|---|---|---|---|
| 24, 98 wide | 126, 59 | 189, 58 | 251, 74 | 329, 75 |

New small icons, 20 x 18, line 2 px, round ends:

| icon | path |
|---|---|
| `ruler` (Stats) | `M6 1.5H14V16.5H6ZM10.5 5.25H14M10.5 9H14M10.5 12.75H14` |
| `stall` (Shop) | `M2.5 7L4 1.5H16L17.5 7M2.5 7a2.5 2.5 0 0 0 5 0a2.5 2.5 0 0 0 5 0a2.5 2.5 0 0 0 5 0M4 11V16.5H16V11` |

Don't show a tab before its page works.

## Stats page
Him on a beam beside a measuring post; four signs hang from the beam.

| part | position | details |
|---|---|---|
| `measuring_post` | 74, 318, 36, 116 | stands on the beam |
| him | 100, 248, 192, 192 | facing right (mirrored): `idle_loop`, or the puppy's idle (tired below 20 energy). Behind a puppy: `grown_shape` in the same place |
| arm | 106, y, 92 or 100, 8 | touches his back: y = 434 - 2 x cm - 8. Puppy 29 cm, 92 wide; grown 48 cm, 100 wide. 2 px wood outline, 2 px light, 2 px main |
| two dates | x 20, y = 434 - 2 x cm - 7, 14 high | the day he came (at 29) and the day he's grown (at 48), 13 / 600 dim, with a 8 x 2 line at x 66. The one he is at now: 13 / 700 ink |
| text | 284, 340, 124 wide | "Grown up" 24 / 700, under it "here since 24 Dec" (the day he came) 14 / 600 dim. With the puppy: "Puppy" and "19 days until he's grown" |
| `beam` | 20, 434, 388, 12 | |
| signs | 284, 446 / 488 / 530 / 572, 124 x 42 | food, energy, mood, bond. Each one's chain joins it to the one above |
| rows | y 454 / 496 / 538 / 580, 34 high | name at x 20, 16 / 700; text at x 86, 14 / 600 dim |

Meters: ten slots like the energy bar in the scene (reuse `Scene/EnergyBar`), first slot 34 px right of the sign's left edge, 18 px below its top. Same colours and limits (50 and 20), except Bond.

| row | above 50 | 20 to 50 | low |
|---|---|---|---|
| Food | "Hungry at 18:40" (last meal + 6 h, sooner if he played) | same | "Hungry since 12:10" |
| Energy | "Ready to play" | "Getting tired" | "Needs a nap" |
| Mood | the last thing that cheered him up: "Petted at 14:20", "Played at", "Fed at" or "Bone taken at" | "Wants attention" | "Misses you" |
| Bond | "Day 8 together" | same | same |

---

# Step 2: Clothes

| part | position | details |
|---|---|---|
| him | 116, 260, 192, 192 | facing left, `idle_loop`, wearing what's chosen |
| `beam` | 20, 446, 388, 12 | |
| tags | 96 x 42: Head 20, 298 · Face 20, 348 · Neck 20, 398 · Body 312, 298 · Paws 312, 398 | name 15 / 700, 5 px from the top; under it, 21 px from the top, what he wears there or "Nothing", 12 / 600. Text starts 10 px from the left, 22 px on the mirrored right-hand tags. Chosen: the `_on` picture |
| clothes row | 20, 462, 388 x 102 | the chosen part's pieces as tiles, under the beam |
| Full costumes | 20, 570, 188, 44 | the pale `buy_button`, green while the costumes show. A dress-up trunk (56 x 44 at 8, -6 in the button), shut; it opens on hover and while the costumes show. Text at x 70, 15 / 700, centred in the top 38 px |
| Take it all off | 220, 570, 188, 44 | the same, with an empty laundry basket. When he wears nothing it's disabled: the flat picture, dim text centred in all 44 px, and the basket is full of his clothes (at 8, -4) |

- **Tiles:** 102 high, radius 12, soft, hover a little darker (lighter at night). The picture (112 x 102 at 2x) is centred and fills the tile, cut off by its round corners. Widths: Head 90 with 9 px gaps, Neck 72 with 7, Body and costumes 112 with 4, the rest 112 with 8. Centred if they fit in 388; else the row is 344 wide with two arrow buttons (370, 472 and 370, 518, 38 x 38, "Show earlier" and "Show more") that move it 348 px in 0.25 s.
- **Worn piece:** a 3 px acc frame inside the tile, drawn over the picture.
- **Colours:** a piece with more than one has a 28 px soft2 strip along the bottom of its tile, over the picture, with the dots in it: 16 px circles in 24 px buttons, 3 px above the bottom so the frame doesn't cut them. The chosen one has a 2 px bg ring and a 2 px ink ring. One colour: no strip.
- **Costumes:** the same tiles, with the name in the strip (13 / 700, ink). Chosen: the frame, the strip in acc and the name in `on`, like the Skin page.
- **Clicking:** a piece puts it on, again takes it off. A costume replaces everything he wears. The Ronda on the desktop changes at the same time.
- **Only what he owns shows.** Nothing for a part: a "Look in the shop" button instead (120, 490, the pale `buy_button`, text centred), as in `day-clothes-nothing-owned.png`. A costume shows once he owns all its pieces.
- **Puppy:** the clothes are drawn for the grown dog only. Text instead of the page: "His clothes are still too big" / "They fit when he's grown, in 19 days".
- **Drawing order:** him, paws, body, neck, face, head. Facing right, the 2027 glasses need their own mirrored pictures or the digits are backwards.

Strings, drawn without smoothing in card coordinates, each ending in a ring on him (8 x 8, corners cut, 2 px outline, 4 x 4 fill):

| part | ring centre | path |
|---|---|---|
| Head | 140, 322 | `M106 318h2v2h-2zM108 320h2v2h-2zM110 322h4v2h-4zM114 324h4v2h-4zM118 326h16v2h-16zM134 324h4v2h-4z` |
| Face | 138, 352 | `M106 368h14v2h-14zM120 366h4v2h-4zM124 364h2v2h-2zM126 362h4v2h-4zM130 360h2v2h-2zM132 358h2v2h-2zM134 356h4v2h-4z` |
| Neck | 162, 374 | `M106 418h4v2h-4zM110 416h6v2h-6zM116 414h4v2h-4zM120 412h4v2h-4zM124 410h4v2h-4zM128 408h2v2h-2zM130 406h2v2h-2zM132 404h4v2h-4zM136 402h2v2h-2zM138 400h2v2h-2zM140 398h2v2h-2zM142 396h2v2h-2zM144 394h2v2h-2zM146 392h2v2h-2zM148 390h2v2h-2zM150 388h2v2h-2zM152 386h2v2h-2zM154 384h2v2h-2zM156 382h2v2h-2zM158 380h2v2h-2zM160 378h2v2h-2z` |
| Body | 240, 348 | `M320 318h2v2h-2zM318 320h2v2h-2zM314 322h4v2h-4zM310 324h4v2h-4zM308 326h2v2h-2zM304 328h4v2h-4zM300 330h4v2h-4zM296 332h4v2h-4zM292 334h4v2h-4zM286 336h6v2h-6zM282 338h4v2h-4zM276 340h6v2h-6zM270 342h6v2h-6zM262 344h8v2h-8zM250 346h12v2h-12zM244 348h6v2h-6z` |
| Paws | 270, 438 | `M320 418h2v2h-2zM318 420h2v2h-2zM316 422h2v2h-2zM314 424h2v2h-2zM312 426h2v2h-2zM310 428h2v2h-2zM306 430h4v2h-4zM302 432h4v2h-4zM300 434h2v2h-2zM294 436h6v2h-6zM284 438h10v2h-10zM278 440h6v2h-6zM274 438h4v2h-4z` |

---

# Step 3: Shop

## Front page (2026-12-25)

Three stalls. The Shop tab always opens it. No preview pictures.

| part | position | details |
|---|---|---|
| Snacks, Clothing, Toys | 20, 302, 388 x 150; 20, 464 and 220, 464, 188 x 150 | soft, radius 16. The stall picture at 10, 8 inside, the name 15 / 600, 10 px from the bottom. Snacks isn't a button |
| snacks picture | 42, 338, 88 x 74 | `snack_amounts.png`, one for each amount |
| minus, plus | 136, 356 and 210, 356, 38 x 38 | small buttons in bg, "Fewer snacks" and "More snacks" |
| how many snacks | 174, 356, 36 wide | 20 / 700, centred |
| Buy | 256, 353, 128 x 44 | `snack_button`: "Buy for 3" or "Can't afford 3" and the bone, 16 / 700, 13 when off. Tooltips "Buy 9 snacks for 3 bones", "2 more bones to go" |
| pieces on Clothing's stall | 34, 500; 78, 500; 124, 500, 72 x 74 each | `stall_pieces.png`: neck or paws, body, head or face. Which ones and what covers what: `docs/features/shop.md` |
| Toys | | disabled, the picture is already grey; "Not available yet..." in dim |

## Clothing

A market stall. He tries on whatever you pick, for free.

The `*-shop*` previews still show the old bones sign in the stall. The count now hangs under the Ronda sign (`MENU_SPEC.md`, Layout), and the name, dots, pieces and button moved up: the positions below are right, not the pictures.

| part | position | details |
|---|---|---|
| back button | 20, 294, 38 x 38 | small button, `M14,8 H2.5 M7,3.5 L2.5,8 L7,12.5`, to the front page |
| Head, Neck, Body, Paws, Costumes | y 292, 42 high, from x 66: 62, 62, 61, 62, 95 wide | like the Options page names, without the 1 px line under them. The visor, the 2027 glasses and the 6 7 glasses are under Head |
| `awning` | 20, 336, 388, 26 | in front of the posts, behind him |
| two posts | 24 and 398, 358, 6, 138 | main wood, 2 px outline left and right |
| him | 20, 308, 192, 192 | facing right, `idle_loop`, in his own clothes plus the picked piece; on Costumes, only the picked costume |
| `beam` | 20, 494, 388, 12 | the counter |
| name | 204, 378 | 17 / 700, 22 high |
| colour dots | 200, 398 | like on the Clothes page. None on Costumes |
| pieces he has | 204, 400, 20 high | Costumes only, 14 / 600 dim: "3 pieces" (none his), "You have 2 of 4 pieces" or "You have all 3 pieces" |
| button | 204, 434, 188, 44 | below |
| goods | 20, 510, 388 x 102 | the same tiles as on the Clothes page, 48 px lower: Head 80 wide with 8 px gaps (eleven pieces, four at a time), Neck 72 with 7, Body 112 with 4, Paws 112 with 8, Costumes 112 with 4 (ten, three at a time, pictures from `costume_tiles.png`); arrows at 370, 520 and 370, 566. Only what he doesn't own shows (2026-12-24); nothing left: "You have everything here", 15 / 600 dim, centred at 20, 550, 388 wide, 22 high. Every tile has the 28 px strip: the price and the bone (15 / 700, 5 px apart). Picked: 3 px acc frame, strip in acc, text in `on` |

**The button** is a picture (`buy_button`), with the text in its top 38 px so it sits above the thick lower edge, and in all 44 px when disabled. Hover: a little lighter. Pressed: the pressed picture, text 4 px lower.

| when | picture | text |
|---|---|---|
| enough bones | buy | "Buy for", the price, the bone: 17 / 700, `on` |
| not enough | disabled | "Can't afford", the price, the bone: 15 / 700, dim |
| just bought | yours | "Put it on" or "Take it off": 17 / 700, ink |
| he's fetching it | disabled | "He's getting it...", then "Here it is!": 15 / 700, dim |

- Text, number and bone (22 x 14) read as one line: same font and size, **5 px** between them. Wider gaps looked wrong.
- Tooltip and screen reader: "Buy for 7 bones", or "2 more bones to go".

**Buying** (all of it on the desktop, the menu stays open):

1. The bones go down at once. He runs off the screen (`run_loop`).
2. Away for 0.9 s.
3. He runs back with `parcel.png` in his mouth and stops where he was.
4. "Here it is!" for 1.8 s, then the piece is his and the button says "Put it on".

`idle_loop` and `run_loop` have no mouth anchor yet. In the mockup the parcel (24 x 24) is at 16, 96 in his 192 px box when he stands (2 px up while he breathes in) and at 4, 112 when he runs, facing left. Leaving the screen and coming back is a new state: add it to `docs/state-machine.md` first.

- **Puppy:** instead of the stall, "You have 9 bones saved" / "The clothes fit when he's grown, in 19 days".
- Bones, owned pieces and what he wears are things Ronda remembers: `PetMemory` (`pet.json`).
- Rules in `src/Core` with unit tests: exactly enough bones, one too few, buying twice, a costume with one piece missing.
