# Shop

The menu's Shop tab: a market stall where he tries clothes on for free and you buy them with bones. The page's design: `docs/menu/PAGES_SPEC.md`, step 3. Code: `Core/Shop/`, `App/ViewModels/Shop/`, `App/Views/MenuPages/ShopPage`.

## How it behaves

- **Shelves:** Head, Neck, Body, Paws, Costumes. The visor, the 2027 glasses and the 6 7 glasses are under Head. It opens on Head, then on the shelf it was last on; a shelf opens with its first piece picked.
- **All 32 pieces are sold**, the 2027 glasses too (user, 2026-12-23).
- **Only what he doesn't own shows** (user, 2026-12-24): a piece he owns, or a costume he has every piece of, isn't on the shelf.
  - What you just bought leaves the shelf at once. It stays picked, with "Put it on", until you pick something else or open another shelf. Why: with the next piece picked by itself, a double click would buy two.
  - A shelf with nothing left: "You have everything here", no name or button, and he wears his own clothes.
- **Prices** (`ClothesPrices`, by how special the piece is, all colours included; the user, 2026-12-24). 168 in all for what he doesn't start with, about 2 weeks of bones:
  - 2: bandana, scarf, cone, visor. 3: bow tie, rain boots, box.
  - 4: party hat, dog tags, silk tie, tuxedo bow tie. 5: propeller hat, 2027 glasses, hi-vis vest, harness, combat boots, socks and slides. 6: puffer vest, raincoat, two-tone shoes, 6 7 glasses, plunger. 7: fedora, camo helmet.
  - 9: bomber jacket. 12: hot dog, camo jacket. 13: banana peel. 15: pinstripe suit.
- **A click on a piece** picks it: he wears it on the page over his own clothes. The dog on the desktop doesn't change.
- **Costumes:** the ones from `ClothesCatalog.Costumes` (9) that he misses a piece of.
  - Picking one: he wears exactly that costume on the page, without his own clothes.
  - Price: the sum of `ClothesPrices` for the pieces he doesn't own, **20% off** (`CostumeDiscount`, rounded) while two or more are missing. Why not for the last one: it would be cheaper here than on its own shelf. With the starting clothes: Winter walk 6, Rainy day 7, New Year 10, Cyber 6, Biker 9, Snack time 14, Military 22, Mafia 26, Brainrot 24.
  - Buying takes the bones once and gives all missing pieces together. He doesn't put it on by himself.
  - "Put it on" replaces everything he wears; "Take it off" takes everything off. It counts as worn only in its exact colours (`clothes.md`).
  - Instead of the colour dots: "3 pieces", "You have 2 of 4 pieces" or "You have all 3 pieces".
- **Colours:** the dots change the picked piece's colour, before buying too. He keeps that colour when you buy it.
- **The button:** "Buy for 7"; "Can't afford 7" (disabled, tooltip "2 more bones to go"); once it's his, "Put it on" / "Take it off", which changes the desktop dog too.
- **Buying** takes the bones and gives him the piece at once. He doesn't put it on by himself. The piece flies to the middle of the screen: "Clothing collected!" (`clothes-collect.md`).
- **Bones:** start at **0**, saved in `pet.json`. He fetches them (`bone-fetch.md`); earning them with the focus timer comes later. The count is on the sign in the scene, on every tab (`menu.md`), not in the stall.
- **Debug builds:** B in the open menu adds **10** bones (`DebugBones`).
- **"Look in the shop"** on the Clothes page, when he owns nothing for a part, opens that part's shelf with its first piece picked (Face: the visor). With no full costume, it opens Costumes.

## How it's built

- `ShopStall`: the open shelf, the picked piece or costume, what he tries on, the offer (`Offer`: buy, can't afford, yours), buying. `ShopShelves`: which piece is on which shelf. `Bones`: how many, adding and spending.
- `ShopStall.Pieces` and `Costumes` leave out what the `Wardrobe` owns. On `Wardrobe.Changed` a shorter row goes in with `RowPager.KeepPlaceIn`, so the row doesn't jump back to its start.
- `ShopStall.Shelf` is null while the costumes show, like `ClothesBrowser.Part`. Why: `ClothesPart` is a body part, so it has no value for costumes.
- `Offer` and `Price` look only at the picked pieces he's missing (`MissingItems`), so a piece and a costume follow the same rules. `Bought` tells the same pieces, with their colours, once they're paid for.
- `Wardrobe.Receive` makes pieces his (`PetMemory.Bought`), all in one save and one `Changed`; the bones are saved just before, by `Bones`. A piece is his if bought or in `StartingClothes`.
- Shared with the Clothes page: `RowPager` (the row and its arrows; each page has its own), `RowViewModel`, `MenuDogViewModel` (him idling, only while his tab shows), `ColourDotViewModel`, the `MenuTile`, `MenuDot` and `MenuPlateButton` themes.
- One tile template for all shelves: `GoodsViewModel`, with `PieceGoodsViewModel` and `CostumeGoodsViewModel`.
- Head tiles are 80 wide with 8 px gaps, not the spec's 72 with 7: they don't all fit in a row, and this way a page holds exactly four.
- He faces right, so the whole dog view is mirrored (`clothes.md`).

## Not yet

- Running off to fetch the piece and coming back with the parcel. It's a new state: `docs/state-machine.md` first.
- Earning bones (needs the focus timer), and the puppy's text.
- Selling snacks (`snacks.md`) and toys, and maybe one page for Shop and Clothes.
