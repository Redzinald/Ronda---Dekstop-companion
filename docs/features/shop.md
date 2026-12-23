# Shop

The menu's Shop tab: a market stall where he tries clothes on for free and you buy them with bones. The page's design: `docs/menu/PAGES_SPEC.md`, step 3. Code: `Core/Shop/`, `App/ViewModels/Shop/`, `App/Views/MenuPages/ShopPage`.

## How it behaves

- **Shelves:** Head, Neck, Body, Paws. The visor and the 2027 glasses are under Head. It opens on Head, then on the shelf it was last on; a shelf opens with its first piece picked.
- **All 20 pieces are sold**, the 2027 glasses too (user, 2026-12-23).
- **Prices** (`ClothesPrices`, by part, all colours included; confirmed 2026-12-23): Head 4, Face 3, Neck 3, Body 7, Paws 3.
- **A click on a piece** picks it: he wears it on the page over his own clothes. The dog on the desktop doesn't change.
- **Colours:** the dots change the picked piece's colour, before buying too. He keeps that colour when you buy it.
- **The button:** "Buy for 7"; "Can't afford 7" (disabled, tooltip "2 more bones to go"); once it's his, "Put it on" / "Take it off", which changes the desktop dog too.
- **Buying** takes the bones and gives him the piece at once. He doesn't put it on by himself.
- **Bones:** start at **0**, saved in `pet.json`. Nothing earns them yet: that comes with the focus timer.
- **Debug builds:** B in the open menu adds **10** bones (`DebugBones`).
- **"Look in the shop"** on the Clothes page, when he owns nothing for a part, opens that part's shelf with its first piece picked (Face: the visor).

## How it's built

- `ShopStall`: the open shelf, the picked piece, what he tries on, the offer (`Offer`: buy, can't afford, yours), buying. `ShopShelves`: which piece is on which shelf. `Bones`: how many, adding and spending.
- `Wardrobe.Receive` makes a piece his (`PetMemory.Bought`); it's his if bought or in `StartingClothes`.
- Shared with the Clothes page: `RowPager` (the row and its arrows; each page has its own), `RowViewModel`, `MenuDogViewModel` (him idling, only while his tab shows), `ColourDotViewModel`, the `MenuTile`, `MenuDot` and `MenuPlateButton` themes.
- Head tiles are 80 wide with 8 px gaps, not the spec's 72 with 7: six don't fit in a row, and this way a page holds exactly four.
- He faces right, so the whole dog view is mirrored (`clothes.md`).

## Not yet

- Running off to fetch the piece and coming back with the parcel. It's a new state: `docs/state-machine.md` first.
- Earning bones (needs the focus timer), and the puppy's text.
