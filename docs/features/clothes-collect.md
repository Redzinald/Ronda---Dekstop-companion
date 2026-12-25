# Clothing collected

You buy clothes in the Shop: each new piece floats from the Buy button to the middle of the screen, turning and shining, and "Clothing collected!" pops up under it. The same show as "Bone collected!" (`bone-collect.md`: path, easing, timing). Code: `Core/ClothesCollect/`, `App/Views/ClothesCollectWindow`.

## How it behaves

- **Starts** when a piece is bought (`shop.md`), not for "Put it on", "Take it off" or "Can't afford". A piece from a present (`presents.md`) flies from the parcel instead of the button. The piece is already his, so quitting mid-flight loses nothing.
- **Flies** from the middle of the Buy button to the middle of that monitor's usable area, 12 DIP higher (`BoneRestsAboveMiddle`). Flight 2 s (`BoneFlight`), then the shine 2.5 s: 4.5 s a piece.
- **In the colour you bought it in.** A costume shows only its new pieces, one after another, in the costume's order and colours.
- **Bought while one is showing:** it waits its turn, unlike a second bone, which starts the show again. Why: every piece looks different, so each gets seen.
- **Closing the menu** doesn't stop it. Each piece keeps the button's place and monitor from when you bought it.
- **Clicks go through it**, and it never takes the focus.
- **Under a fullscreen app** it isn't shown, but its time runs on.
- **Windows animations off** (`ISystemAnimations`): no flight; frame 70 stands in the middle for 3 s (`BoneStillShown`), each piece in turn.
- **Sound** (`sound.md`): collect_fly as the flight starts, collect_clothes as it lands. Every piece of a costume plays both. Animations off: only the landing sound, at once. Hidden under a fullscreen app: silent.
- **He barks happily** 1 s (`HappyBarkAfterLanding`) after the first piece lands. Held, falling or resting by then: no bark.

## The art

`Sprites/clothes_collect/`, shown at 2x, nearest neighbour. Every picture holds the same **88 frames**, 8 in a row (frame n: column n % 8, row n / 8). Three are drawn on top of each other, same frame number:

| picture | frame | what |
|---|---|---|
| `back.png` | 192 x 140 | the light; the piece's centre is at **(96, 64)** |
| `<ClothesPiece>.png` | 112 x 112 | the piece; its middle (56, 56) goes on (96, 64) |
| `front.png` | 192 x 140 | stars and text |

- Frames 0-47: the flight, frame = floor(48 x progress). 48-87: 16 fps, once.
- `ClothesLoader` swaps the piece's colours, as for the clothes he wears.
- The Santa hat, coat and boots have a picture but aren't in the catalog.
- Rebuild: `ClaudeDrawItems/clothes/README.md` (`collect.py`).

## How it's built

- `ShopStall.Bought` tells the new `ClothesItem`s. `ShopPage` adds the button's place, the monitor and the scale, because only the view knows them; `ShopViewModel` passes it all to `ClothesShow`.
- `ClothesShow`: the queue (`WaitingPiece`). `Step` answers which piece, which frame and where, starts the next piece when one is over, and answers null when all are. `TookOff` and `Landed` (once per piece) start the sounds.
- `CollectFlight` (`Core/BoneCollect/`): the path and timing of one flight, shared with `BoneShow`.
- `ClothesCollectWindow`, made like `BoneWindow`: 384 x 280 DIP, its own `RefreshLoop`, never catches the mouse, rendered once off the screen at launch with the light and text loaded. A piece's picture is loaded when it's first shown.
- `WindowLayer.Clothes` is the last value, so it's above everything, the bone too.
- Frame sizes and the centre are in `SpriteFacts` (`ClothesShow...`); the frame counts and speed are the bone's.
