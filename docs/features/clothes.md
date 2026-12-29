# Clothes

What he wears, on the desktop and on the menu's Clothes tab, where you pick it part by part or as a full costume. How it looks: `docs/menu/LOOK_SPEC.md`. The pictures and how to rebuild them: `ClaudeDrawItems/clothes/README.md`. Code: `Core/Clothes/`, `App/Controls/DressedDogView`, `App/Services/DogDresser` and `ClothesLoader`, `App/Views/MenuPages/ClothesPage`, `App/ViewModels/Clothes/`.

## How it behaves

- **Parts:** Head, Face, Neck, Body, Paws. A tag for each shows what he wears there, or "Nothing". It opens on Head, then on the part it was last on.
- **A click on a piece** puts it on; again takes it off. One piece per part: a new one replaces the old one.
- **Order:** from cheap to expensive by `ClothesPrices`, costumes by the sum of all their pieces.
- **Colours:** a dot changes the piece's colour. On a piece he isn't wearing it only changes the picture; it doesn't put it on.
- **Full costumes** replace everything he wears. A costume shows once he owns all its pieces, and counts as worn only in its exact colours.
- He wears it at once, in every clip, on the desktop and on the page.
- **His clothes are part of him:** a click, a grab or the hand cursor works on them too, also on a hat above his frame. Their see-through pixels let clicks through. Why: you grab what you see.
- **Take it all off** is disabled while he wears nothing. Its laundry basket is empty while he's dressed and full once everything is off.
- **The trunk** on Full costumes opens on hover and while the costumes show.
- **What he owns:** collar, trail boots, beanie, in every colour (`StartingClothes`, confirmed 2026-12-23). The rest is bought in the Shop (`shop.md`).
- **Nothing owned for a part, or no costume:** a "Look in the shop" button (`shop.md`).
- **A row that doesn't fit** gets two arrows and slides in **0.25 s** (`ClothesSlide`), at once with Windows animations off. The last page ends with the last piece, so it's never half empty.
- **Coat (only in the owner's builds):** two dots, Blue and Black, between the Body and Paws tags. Free; a click changes him at once on the desktop, on every menu page and in the kiss. Remembered in `pet.json` (`PetMemory.Coat`, Blue at first). Builds without the black pictures always show him blue, with no sign of the choice.
- What he wears is remembered after a restart (`pet.json`). The colour of a piece he isn't wearing isn't.

## How he's drawn dressed

- `ClothesOverlays` reads `Sprites/wear.json`: for each piece, clip and frame, which part of its picture goes where on him, and the colour swaps.
- `Outfit.On(clip, frame, facing, items, overlays)` decides what to draw: one piece per part, in `DrawOrder` (paws, body, neck, face, head). A clip the clothes weren't built for shows him without them.
- `DogDresser.LookOf` adds the pictures; `DressedDogView` draws him and then each piece at 2x, nearest neighbour. The Shop page uses both too, with his clothes plus the picked piece.
- `ClothesLoader` makes each (picture, colour) once, swapping RGB and keeping alpha, and builds the shape for clicks from the alpha.
- **Facing right**, the whole view is mirrored, so the pieces go along. The 2027 glasses and the 6 7 glasses have a back-to-front picture for that; `PetWindow` picks the picture again when he turns while held.
- **Room:** the pet window has 32 DIP (16 sprite px) above his frame for hats, besides the 80 DIP at the sides (`feeding.md`). `PetWindow.DogPosition` leaves it out, so Core still works in his 96 px frame.
- `PetWindow.DogScreen` finds his monitor from his frame without the room above, so that room can't make him count as on the monitor above.
- **Coats:** the black coat is `Coat.Silver` in code, folders and file names, because `pet.json` saves "Silver". Each coat has its own strips (`strips/`, `strips_silver/`) and kiss close-up (`kiss/dog.png`, `kiss/dog_silver.png`), with the same frames and outline, so the clothes, `wear.json`, `ronda_anim.json` and `kiss.json` hold for both. `SpriteLoader` and `KissPictures` pick the picture; a clip without a black strip shows its blue one.
- **Black is only built with `src/App/owner.txt`** (ignored by git): without it `App.csproj` leaves the black pictures out. Move it away before building a copy for someone else.
- A new or changed clip needs the clothes rebuilt (the README); `ClothesOverlaysTests` fails until then.

## How the page is built

- `ClothesCatalog`: the 37 pieces with their part and colours, and the 10 costumes. New ones go at the end. Its order is the order of the pictures in `clothes_tiles.png` and `costume_tiles.png`; `ClothesPictures` relies on that.
- The cone is on his Head and the visor on his Face, so he can wear both.
- `Wardrobe`: what he owns and wears. When loading, it leaves out saved clothes he doesn't own.
- `CoatChoice`: his coat, loaded and saved like `Wardrobe`; `Program` tells it if the build has the black pictures. Without them a saved Silver stays saved but he's blue. `CoatDotViewModel` is a dot.
- `PetMemory` is shared with `Hunger`, `Bones` and `Meters`, so each changes only its own part, through `IPetMemoryStore.Change` (`Core/Pet/PetMemoryStoreExtensions`), which loads it again right before saving. Otherwise a meal would undo his clothes, or the other way round.
- `ClothesBrowser`: which part or the costumes; it shows a newly bought piece at once. `RowPager`: how far the row has moved. `ClothesRow`: where each tile is, when there are arrows.
- A tile is a `TileButton` with the `MenuTile` theme, in layers: plate, picture, strip, dots or name, ring (`docs/menu/LOOK_SPEC.md`). A piece with one colour has no strip (`HasStrip`).
- "Puffer", "Camo", "Combat", "Classic" and "Helmet" (the moon one) on the tags (`ToTagText`), because the full names don't fit.
- The two buttons use the `MenuPlateButton` theme (here with the wooden `plate_94_wood_*`); the Shop's button uses it too. Their pictures come from `wardrobe_icons.png`: `Image.before` and `Image.after` swap by style, no view model code.
- He plays `idle_loop` from the menu's `SceneClock` (`MenuDogViewModel`, `ClipCatalog.FrameAt`), only while the tab shows.
- Pieces outside the visible part of the row are skipped by Tab.
- Not yet: the puppy's text ("His clothes are still too big"), as there is no puppy yet.
