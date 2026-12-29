# Menu look: under the grass

How the menu looks: under the lawn is earth, planks hold the lawn up, things lie in holes he dug. Picked by the user on 2026-12-25.

- What the pages do: `docs/features/` (`menu`, `tricks`, `shop`, `clothes`, `stats`). This file is only looks and places.
- All places are card px (428 x 634, from the card's top left), all pictures are shown at 2x with no smoothing.
- The pictures are drawn by `ClaudeDrawItems/menu_look.py`. Change them there.

## Rules

- No rounded corners, no blur, no soft shadow, no thin line icons, no Figtree, no see-through "disabled" buttons.
- Two kinds of buttons: things you give him lie loose and lift when you point at them; anything that costs bones is a raised plate.
- Nothing says "coming later". What doesn't work yet isn't shown.

## Text

- `Assets/Fonts/Jersey10-Regular.ttf` ("Jersey 10") at **18.667**, line height 20: everything.
- `Assets/Fonts/Jersey15-Regular.ttf` ("Jersey 15") at **27**, line height 28: names of rows, tricks, the picked piece, the snack amount, "Grown up".
- Only these two sizes, regular weight: at them the letters land on whole pixels. The window needs `TextOptions.TextRenderingMode="Alias"`.

## Colours (`Styles/MenuColors.axaml`)

| key | day | night | for |
|---|---|---|---|
| `MenuInk` | FBF3E4 | FFF3D6 | text on earth and in holes |
| `MenuDim` | DCC9A8 | CDBFD0 | small text on earth |
| `MenuOff` | A99579 | 9486A0 | names of things that are off |
| `MenuWoodInk` (new) | 2E180B | FFF3D6 | text on wood |
| `MenuCreamInk` (new) | 2E180B | 2A1608 | text on cream (picked tabs, plain plates) |
| `MenuWallInk` (new) | 2E180B | 24120A | text and ticks on the board wall |
| `MenuOn` | FFFFFF | 2A1C05 | text on the green / gold plate and strip |
| `MenuFlatInk` (new) | 4A2E16 | D9C3A4 | text on a disabled plate |
| `MenuTagInk`, `MenuTagSmall` | 2E180B, 6E4C28 | 2A1608, 5A3C1C | the tags on Clothes |
| `MenuVol` | FFD94F | FFD94F | focus ring: 3 px, square corners |
| `MenuHover`, `MenuPressed` (new) | 2EFFF0C8, 38281405 | same | a flat tint over wooden and cream buttons |

`MenuBonesInk`, `MenuString`, `MenuRing*` and `MenuWood*` stay. `MenuBg`, `MenuSoft`, `MenuSoft2`, `MenuLine`, `MenuTrack`, `MenuEdge`, `MenuAcc` and `MenuShadow` go once nothing uses them.

## Pictures (`src/App/Assets/Menu/`, `_day` and `_night` unless noted, frames under each other)

| file | frame (art px) | frames |
|---|---|---|
| `ground_<care, tricks, shop, clothing, clothes, stats, options>` | 214 x 177 | 1: everything fixed on that page, bottom corners cut |
| `tabs_*_6f` | 214 x 41 | 0 none picked (Options), 1 Care, 2 Tricks, 3 Shop, 4 Clothes, 5 Stats; icons included |
| `frame` | 216 x 319 | 1: the card's edge, empty inside |
| `tail` | 15 x 22 | 1: points right; mirror it for the other side |
| `corner_buttons_*_3f` | 18 x 19 | gear, gear while Options is open, close |
| `ask_button_*_2f` | 18 x 19 | the ?, lit |
| `wood_buttons_*_8f` | 19 x 19 | back / earlier, more, minus, plus, then the same four disabled |
| `shelf_tabs_*_2f` | 172 x 19 | not picked, picked. Cut at x 0, 33, 66, 99 (31 wide) and 132 (40 wide) |
| `plate_64`, `plate_70`, `plate_94` `_*_5f` | 64 / 70 / 94 x 22 | green (gold), pressed, cream, pressed, disabled: the order of `buy_button` |
| `plate_94_wood_*_5f` | 94 x 22 | cream (selected), pressed, wood, pressed, disabled |
| `tile_36`, `_40`, `_45`, `_56` `_*_4f` | (width + 2) x 54 | layers on top of each other: 0 plate, 1 wooden strip, 2 strip of the picked one, 3 yellow ring |
| `stall_toys` | 84 x 56 | 1 |
| `awning_toys` | 194 x 13 | 1 |
| `swap_button` | 14 x 14 | 1 |
| `toy_tile_tennis.png`, `toy_tile_rope.png`, `toy_tile_duck.png` and `toy_counter_tennis.png`, `toy_counter_rope.png`, `toy_counter_duck.png` (one file each) | 56 x 51, 22 x 24 | 1 |
| `icon_tennis.png`, `icon_rope.png`, `icon_duck.png` (one file each) | 176 x 100 | 1, shown 1:1 |
| `switch_*_2f` | 30 x 13 | off, on |
| `play_button_*_2f` | 20 x 19 | normal, disabled |
| `slider_ball.png` (one file) | 13 x 13 | 1 |
| `colour_dot_2f.png` (one file) | 11 x 11 | edge, edge with the ring of the chosen one |

## The card, from back to front

1. `ground_*` of the open page at 0, 280 (428 x 354).
2. `tabs_*` at 0, 216 (428 x 82).
3. `SceneView` as now, not hit-testable, so the grass hangs over the planks. Its clip: `M418,0 418,2 422,2 422,4 424,4 424,6 426,6 426,10 428,10 428,236 0,236 0,10 2,10 2,6 4,6 4,4 6,4 6,2 10,2 10,0 Z`.
4. The energy, bones and snacks signs as now, numbers in Jersey 10.
5. Corner buttons, 36 x 38 at y 12: ? (Rulebook) at x 300, gear (Options) at x 342, close at x 384. On hover or keyboard focus the ? fades to its lit picture in 0.12 s, without the hover tint.
6. The page's content.
7. `frame_*` at -2, -2 (432 x 638), then `tail_*` at 426, `TailTipY` - 22 (30 x 44); on the other side mirrored at -28. Both not hit-testable.

The old border, shadow and tail paths go. `MenuLayout`'s numbers stay.

## Navigation

- `MenuTab`: **Care, Tricks, Shop, Clothes, Stats, Options**. `InteractivesPage` and `OptionsPage` go; the menu opens on Care. Shop keeps `ShopPage` (Front, Clothing, Toys).
- Tab buttons, see-through, y 222, 60 high: x 0, 86, 172, 256, 342, widths 86, 86, 84, 86, 86. Name centred, top at y 259 in `MenuWoodInk`; picked at y 263 in `MenuCreamInk`.
- Options has no plank: the gear lights up instead.

## Care

- Buttons: Feed 20, 298 and Snacks 218, 298 (190 x 146); the toy (Tennis ball, Play rope or Squeaky duck; Play ball without one) 20, 454, Pet 152, 454 and Rest 284, 454 (124 x 146). The holes are in the ground picture.
- The 176 x 100 icon centred, 12 px from the top; name centred, 33 px above the bottom edge.
- Swap button ("Change toy"), over the toy's hole: 28 x 28 at 114, 456, clickable 38 x 38 at 109, 451.
- Hover: the icon sits 6 px higher; pressed: 2 px lower. No background.
- Off (rules as now): the grey icon, the name in `MenuOff` ("Feed in 5 h 42 min"), no lift.

## Tricks

- Three planks (in the ground picture), 86 px apart. For plank i, y = 300 + 86 i: photo 30, y + 8 (84 x 56, square, a 2 px `MenuWoodEdge` line around it); name x 128, y + 21, Jersey 15, `MenuWoodInk`; plate 258, y + 14 (140 x 44, `plate_70`).
- Not learned yet: `secret_photo.png` (84 x 56, one for day and night) in the photo's place, with the same night shade over it.
- The dashed box and "More tricks are coming later" go. The list shows three tricks at a time.
- Arrows (`wood_buttons`, `MenuEarlier` and `MenuMore`, 38 x 38) at x 168 and 222, y 560: show the next or previous three tricks (fewer on the last page if that's all there is), the Off pictures at the ends.

## Shop, front

The three stalls, the grey one too, are in the ground picture, and `stall_toys` goes over the grey one; `stall_snacks`, `stall_clothing`, `stall_toys_off` and `snack_button` aren't used any more.

- Snacks: amount picture 42, 330 (88 x 74); minus 136, 348 and plus 210, 348 (38 x 38); amount centred in x 174 to 210, y 353, Jersey 15, `MenuWallInk`; plate 256, 346 (128 x 44, `plate_64`); "Snacks" centred, y 417.
- Clothing: button 20, 454 (190 x 146), hover tint; its three pieces at x 34, 78 and 124, y 486 (72 x 74); name centred, y 574.
- Toys: button 218, 454 (190 x 146), hover tint; `stall_toys` at 228, 458 (168 x 112) covers the grey stall in the ground picture; name centred, y 574, `MenuInk`.

## Shop, Clothing

- Back 20, 294 (38 x 38). Shelf tabs from x 64, y 294, 38 high, 4 px apart: Head, Neck, Body, Paws 62 wide, Costumes 80. Name centred, y + 8; `MenuWoodInk`, picked `MenuCreamInk`.
- Awning, posts, beam, him and the plate (`plate_94`, 204, 434) stay where they are, in front of the wall in the ground picture. Name 204, 374, Jersey 15; dots from y 402; pieces text y 404, Jersey 10; all `MenuWallInk`.
- Goods 4 px lower than now: tiles at y 514, arrows at 370, 522 and 568 (`wood_buttons`). Sold out: "You have everything here" in `MenuDim`.

## Shop, Toys

- The ground, posts, beam, back button, him and the plate of Clothing. "Toys" at 70, 299, Jersey 15, `MenuInk`; `awning_toys` at 20, 336 (388 x 26).
- The picked toy 156, 448 (44 x 48), in front of him; its name 204, 374, Jersey 15, `MenuWallInk`.
- Tiles from x 20, y 514, 90 wide. Sold out: as in Clothing.

## Tiles (Shop and Clothes)

- Same places and widths as `ClothesRow` (72, 80, 90 and 112 px use `tile_36`, `_40`, `_45` and `_56`), 102 high. A layer picture is 4 px wider than the tile and 108 high, placed 2 px left of and above it.
- Order: plate, the piece's picture (cut 2 px inside the plate), strip, text or dots, ring. The strip: 72 to 102 px from the tile's top, its text 76 px from the top.
- Picked or worn: strip 2 with `MenuOn` text, and the ring. A piece with one colour on Clothes has no strip.
- The ring sticks out 2 px: a sliding row clips 4 px outside the tiles on every side.
- Colour dots, 24 px apart, 74 px from the top (from y 402 in the stall): the colour in the middle is the 10 x 10 path `M2 0h6v2h2v6h-2v2h-6v-2h-2v-6h2z`, with `colour_dot_2f` (22 x 22) around it.

## Clothes

- Him, the strings, rings, tags and beam stay where they are, in front of the wall in the ground picture.
- Tag text at x 10 (left tags) or 20 (right tags): part at y 2 in `MenuTagInk`, what he wears at y 19 in `MenuTagSmall`; both `MenuOn` on the picked tag.
- Three names are too long for a tag: use "Puffer", "Camo" and "Combat" there, and keep "Puffer vest", "Camo jacket" and "Combat boots" as full names.
- Coat, only in the owner's builds, between the Body and Paws tags: "Coat" centred in x 312 to 408, y 346, Jersey 10, `MenuWallInk`; two colour dots centred under it, y 366: Blue 5A6470, Black 22252E.
- Tiles at y 462, arrows at 370, 472 and 518.
- Full costumes 20, 570 and Take it all off 220, 570 (188 x 44, `plate_94_wood`), icons as now, text at x 68. "Look in the shop" uses the same wood plate.

## Stats

- Post, beam, him and the four signs stay where they are, in front of the wall in the ground picture.
- On the wall in `MenuWallInk`: dates x 22, 3 px above `GrownOnTop` / `CameOnTop`, ticks as now; age 294, 340, Jersey 15; text under it 294, 370, 110 wide, line height 18.
- Rows: names x 22, y 456, 498, 540, 582, Jersey 15, `MenuInk`; what he says x 108, y 462, 504, 546, 588, `MenuDim`.

## Options, one page

- Names at x 34, Jersey 15, `MenuWoodInk`, at y: Volume 304, Mute 348, Quiet in fullscreen games 388, Quiet during calls 428, Walks around 484, Grabs windows 524, Start with Windows 564.
- Switches (60 x 26) at x 336, y 350, 390, 430, 486, 526, 566; clickable 68 x 40 around them.
- Volume: groove 132, 316 (168 x 12), 2 px `MenuWoodEdge` line, square; empty 4A2E1B with a 2 px 2D1A0E top; filled 4D9A4A with a 7DBB68 top (night E0A23C, FFD98A). The knob is `slider_ball` (26 x 26, centre y 321). Percent centred in x 306 to 352, y 308. Test bark 356, 302 (40 x 38, `play_button`).
- Skin and Gaming bark aren't shown until they do something. Their saved settings, if any, stay.
- The planks and lines are part of `ground_options`. Adding or removing a row means redrawing it in `menu_look.py`.

## Places older than this look

"As now" and "stay where they are" above mean these (x, y, width, height).

- **Card:** `Core/Menu/MenuLayout`. **Scene:** 0, 0, 428, 236; every layer, path and time is in `Core/Menu/Scene/SceneSettings`, checked by `LivingSceneTests`.
- **Signs:** Ronda 12, 0, 208, 84. Energy 20, 152, 124, 34, behind the grass. Snacks 66, 78, 68, 38, its number centred in 100, 82, 30, 34. Bones 140, 78, 68, 38, its number centred in 174, 82, 30, 34; four digits shrink to fit.
- **Shop, Clothing:** awning 20, 336, 388, 26, in front of the posts and behind him; posts at x 24 and 398, y 358, 6 x 138; him 20, 308, 192, 192, facing right; beam 20, 494, 388, 12.
- **Clothes:** him 116, 260, 192, 192, facing left; beam 20, 446, 388, 12; tags 96 x 42: Head 20, 298, Face 20, 348, Neck 20, 398, Body 312, 298, Paws 312, 398. The strings and rings are paths in `ClothesPage.axaml`.
- **Stats:** post 74, 318, 36, 116; him 100, 248, 192, 192, facing right; the arm on his back at y 434 - 2 x cm - 8; beam 20, 434, 388, 12; signs 284, 446 / 488 / 530 / 572, 124 x 42, the first of ten slots 34 px right and 18 px below a sign's corner.
- **Pictures of clothes** (`clothes_tiles.png` 56 x 51 each, `costume_tiles.png`, `stall_pieces.png`): in the order of `ClothesCatalog`.
- **Buttons with a price:** text, number and bone in one line, same size, 5 px apart.
- **Keyboard:** Tab reaches everything, Space or Enter presses. Icon-only buttons have names for screen readers.
