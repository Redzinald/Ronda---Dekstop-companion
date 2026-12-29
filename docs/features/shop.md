# Shop

The menu's Shop tab: a front page with three stalls (snacks, clothing, toys), behind Clothing the stall where he tries clothes on for free, and behind Toys the toy stall. You pay with bones. How it looks: `docs/menu/LOOK_SPEC.md`. Code: `Core/Shop/`, `App/ViewModels/Shop/`, `App/Views/MenuPages/ShopFrontPage`, `ShopPage` and `ToysPage`.

## The front page

- **The Shop tab always goes here,** also when Shop is already open (`ShopPage.Front`).
- **Snacks:** minus and plus pick 1 to **9** bones (`SnackBonesMost`), **3** snacks for each (`SnacksPerBone`). The picture and the number show how many snacks that is.
  - Back to 1 bone each time the menu opens. Plus stops at 9 and at the bones you have, minus at 1.
  - "Buy for 3" (tooltip "Buy 9 snacks for 3 bones") takes the bones and adds the snacks at once (`snacks.md`); the amount stays. "Can't afford 3" is off, tooltip "2 more bones to go".
- **Clothing** opens the clothes stall below. On its counter stand three random pieces, new ones each time the front page shows (`StallPieces`): neck or paws on the left, body in the middle, head or face on the right.
  - Only pieces he doesn't own; for a spot where he owns them all, any of them. Never the same twice in a row if there's another.
  - The body piece covers the others, but face pieces, the collar and both bow ties go over it.
- **Toys** opens the toy stall below.

## The clothes stall

- **The back button** left of the shelves goes to the front page.
- **Shelves:** Head, Neck, Body, Paws, Costumes. The visor, the 2027 glasses and the 6 7 glasses are under Head. It opens on Head, then on the shelf it was last on; a shelf opens with its first piece picked.
- **All 37 pieces are sold**, the 2027 glasses too (user, 2026-12-23).
- **Only what he doesn't own shows** (user, 2026-12-24): a piece he owns, or a costume he has every piece of, isn't on the shelf.
  - What you just bought leaves the shelf at once. It stays picked, with "Put it on", until you pick something else or open another shelf. Why: with the next piece picked by itself, a double click would buy two.
  - A shelf with nothing left: "You have everything here", no name or button, and he wears his own clothes.
- **Prices** (`ClothesPrices`, by how special the piece is, all colours included; the user, 2026-12-24). 221 in all for what he doesn't start with, about 2.5 weeks of bones:
  - 2: bandana, scarf, cone, visor. 3: bow tie, rain boots, box.
  - 4: party hat, dog tags, silk tie, tuxedo bow tie. 5: propeller hat, 2027 glasses, hi-vis vest, harness, combat boots, socks and slides. 6: puffer vest, raincoat, two-tone shoes, 6 7 glasses, plunger, moon boots. 7: fedora, camo helmet. 8: moon helmet.
  - 9: bomber jacket, tracksuit. 12: hot dog, camo jacket, classic suit. 13: banana peel. 15: pinstripe suit. 18: moon suit.
- **Order:** every shelf goes from cheap to expensive, costumes by the price they have now. The same price: the order of `ClothesCatalog`.
- **A click on a piece** picks it: he wears it on the page over his own clothes. The dog on the desktop doesn't change.
- **Costumes:** the ones from `ClothesCatalog.Costumes` (10) that he misses a piece of.
  - Picking one: he wears exactly that costume on the page, without his own clothes.
  - Price: the sum of `ClothesPrices` for the pieces he doesn't own, **20% off** (`CostumeDiscount`, rounded) while two or more are missing. Why not for the last one: it would be cheaper here than on its own shelf. With the starting clothes: Winter walk 6, Rainy day 7, New Year 10, Cyber 6, Biker 9, Snack time 14, Military 22, Mafia 26, Brainrot 24, Astronaut 26.
  - Buying takes the bones once and gives all missing pieces together. He doesn't put it on by himself.
  - "Put it on" replaces everything he wears; "Take it off" takes everything off. It counts as worn only in its exact colours (`clothes.md`).
  - Instead of the colour dots: "3 pieces", "You have 2 of 4 pieces" or "You have all 3 pieces".
- **Colours:** the dots change the picked piece's colour, before buying too. He keeps that colour when you buy it.
- **The button:** "Buy for 7"; "Can't afford 7" (disabled, tooltip "2 more bones to go"); once it's his, "Put it on" / "Take it off", which changes the desktop dog too.
- **Buying** takes the bones and gives him the piece at once. He doesn't put it on by himself. The piece flies to the middle of the screen: "Clothing collected!" (`clothes-collect.md`).
- **Bones:** start at **0**, saved in `pet.json`. He fetches them (`bone-fetch.md`); earning them with the focus timer comes later. The count is on the sign in the scene, on every tab (`menu.md`), not in the stall.
- **Debug builds:** B in the open menu adds **10** bones (`DebugBones`).
- **"Look in the shop"** on the Clothes page, when he owns nothing for a part, goes straight to the clothes stall and opens that part's shelf with its first piece picked (Face: the visor). With no full costume, it opens Costumes.

## The toy stall

- **Toys:** he starts with none. The tennis ball costs **5**, the rope **6**, the squeaky duck **10** (`ToyPrices`; `rope.md`, `duck.md`). The red ball isn't sold or given; its code and pictures are still there.
- He stands there in his own clothes with excited feet (`wait_feet_loop`), the picked toy in front of him. No shelf tabs, colours or arrows.
- **Only what he doesn't own is on the shelf,** from cheap to expensive. The first toy is picked each time the page opens.
- **The button:** "Buy for 5", or "Can't afford 5" (disabled, tooltip "2 more bones to go").
- **Buying** takes the bones and gives him the toy at once. Its tile leaves the shelf, the toy stays in front of him and the button says "It's yours!" (disabled) until the next visit.
- **Nothing left:** "You have everything here", with no toy, name or button.
- His first toy is picked at once. After that he keeps playing with the toy he had: you change it on Care (`menu.md`).

## How it's built

- `MenuNavigation.ShopPage` says which page shows. `Show(MenuTab.Shop)` means the front page, `Show(ShopPage.Clothing)` opens the Shop on the clothes stall from any tab, `Show(ShopPage.Toys)` on the toy stall.
- `Core/Play/ToyBox`: the toys he owns, the picked one, `Next()`, `Buy()`. Saved as `PetMemory.ToysBought` and `Toy`; a saved pick he doesn't own becomes the first toy he owns, or none. `ToyStall`: the shelf, the picked toy and the offer. `ToyPictures`: their pictures.
- `SnackOrder`: the amount, its limits, buying. `StallPieces`: the three pieces, told from back to front, so the page only draws them in that order.
- **Pictures (`Assets/Menu/`, shown 2x, drawn by `ClaudeDrawItems/clothes/shop.py`):** `stall_snacks`, `stall_clothing` and `stall_toys_off`, which `menu_look.py` puts in the ground picture; `stall_toys` (`menu_toys.py`) is drawn over the grey one; `StallPictures` cuts `snack_amounts.png` (1 to 9 bones) and `stall_pieces.png` (the order of `ClothesCatalog.Pieces`).
- The snacks' Buy plate is the narrower `plate_64_*`: `ShopFrontPage` gives it the resource names `MenuPlateButton` looks up, like the Tricks page.
- `ShopStall`: the open shelf, the picked piece or costume, what he tries on, the offer (`Offer`: buy, can't afford, yours), buying. `ShopShelves`: which piece is on which shelf. `Bones`: how many, adding and spending.
- `ShopStall.Pieces` and `Costumes` leave out what the `Wardrobe` owns. On `Wardrobe.Changed` a shorter row goes in with `RowPager.KeepPlaceIn`, so the row doesn't jump back to its start.
- `ShopStall.Shelf` is null while the costumes show, like `ClothesBrowser.Part`. Why: `ClothesPart` is a body part, so it has no value for costumes.
- `Offer` and `Price` look only at the picked pieces he's missing (`MissingItems`), so a piece and a costume follow the same rules. `Bought` tells the same pieces, with their colours, once they're paid for.
- `Wardrobe.Receive` makes pieces his (`PetMemory.Bought`), all in one save and one `Changed`; the bones are saved just before, by `Bones`. A piece is his if bought or in `StartingClothes`.
- Shared with the Clothes page: `RowPager` (the row and its arrows; each page has its own), `RowViewModel`, `MenuDogViewModel` (him idling, only while his tab shows), `ColourDotViewModel`, the `MenuTile`, `MenuDot` and `MenuPlateButton` themes.
- One tile template for all shelves: `GoodsViewModel`, with `PieceGoodsViewModel` and `CostumeGoodsViewModel`.
- Head tiles are 80 wide with 8 px gaps, not 72 with 7 like the others: they don't all fit in a row, and this way a page holds exactly four.
- He faces right, so the whole dog view is mirrored (`clothes.md`).

## Not yet

- Running off to fetch the piece and coming back with the parcel. It's a new state: `docs/state-machine.md` first.
- Earning bones (needs the focus timer), and the puppy's text.
- Maybe one page for Shop and Clothes.
