# Ronda's clothes: the pictures drawn over him

These scripts make the clothes the app draws over Ronda, in every clip. The output goes into the app:

- `src/App/Assets/Sprites/clothes/<item>.png`: one picture per item, holding every frame of that item. Each frame is cropped, and repeated frames are stored once.
- `src/App/Assets/Sprites/wear.json`: which part of the picture goes where, for every clip and frame.

The app reads them with `Core/Clothes/ClothesOverlays`. There are 40 items: the 37 pieces of `ClothesCatalog`, plus a Santa hat, coat and boots that aren't in the catalog yet (`ClothesOverlays` skips them).

## How it works

`dress.py` hooks into the repo's own renderer (`dog.Layer` and `dog.compose` in `ClaudeDrawItems`). For every pixel of every drawn frame, it knows the matching spot on the standing dog, whatever his pose: bent, lying, on his back, hanging, or turned in the 3D spins. It also knows where his head is and which way he looks.

`items.py` (collar, hi-vis vest, raincoat, puffer vest, trail boots, bow tie), `items2.py` (the second set and the Santa clothes), `items3.py` (the military, mafia and brainrot pieces) and `items4.py` (the full-body suits: moon suit, helmet and boots, classic suit, tracksuit) paint each item once in those coordinates.

For each clip and item, `build.py` draws the clip twice, with the item and without it, and keeps only the pixels that differ. Drawn over the plain dog, those pixels give exactly the dressed dog. That includes where the item goes behind his legs or head, and it keeps the petting hand, the hearts and the Z's in front of the clothes.

A few items move by themselves:

- The collar's tag and the dog tags swing like a pendulum.
- The silk tie flies in the wind, and the plunger's stick wobbles when he moves.
- The scarf's end and the Santa hat's tip stream back when he runs and fly up when he's dropped.
- The propeller turns faster the more he moves.
- The cone knocks about in his fidgets.
- The party hat's blowout unrolls in ear flick, glance and head tilt.

## Rebuilding (after changing a clip or an item)

**For the clips in the app now, use `ClaudeDrawItems/new_look/make.py` (its README).** It runs `build.py` and `atlas.py` on the new look; run alone, `build.py` stops, because its plain dog is the old one.

Run from any folder; the outputs go there, in `ov/` (gitignored):

```
python ClaudeDrawItems/clothes/build.py 0 4      # in four terminals: 0 4, 1 4, 2 4, 3 4
python ClaudeDrawItems/clothes/atlas.py          # packs ov/ into the app's clothes/ and wear.json
```

- `build.py <part> <parts> [items]` draws clips part, part + parts, part + 2 parts and so on.
  - Pass items as keys, e.g. `collar,scarf`; without them it draws every item.
  - It first checks that every plain clip matches the app's strip exactly, so the renderer and the strips agree.
  - It skips pieces already in `ov/`, so a stopped run picks up where it left off. Delete `ov/<item>` to redo an item.
  - A full run is 3552 item-clip pieces. 2016 of them took about 20 minutes on 4 cores.
- `atlas.py` reads every clip in `ronda_anim.json`, including the `_zzz` clips: their Z's stay in front of the clothes. It checks that every packed frame reads back exactly. It takes about 25 seconds.
- `tiles.py` makes the menu's small pictures of the `items3.py` pieces and costumes, from `wear.json` and `clothes/`, so run it after `atlas.py`. It puts them at the end of `clothes_tiles.png` and `costume_tiles.png`, in the order of `ClothesCatalog`; running it again replaces them.
- `collect.py [items]` makes the "Clothing collected!" pictures (`Sprites/clothes_collect/`): each piece as a small 3D model (`collect3d.c`, `collect_models.py`), and the light and text. Needs gcc; all of it takes about 3 minutes. How the app shows them: `docs/features/clothes-collect.md`.
- `shop.py` makes the pictures of the Shop's front page (`src/App/Assets/Menu/`): the stalls, `stall_pieces.png` (every piece, in the order of `ClothesCatalog.Pieces`: run it again after adding one), `snack_amounts.png` and the narrower Buy plate `snack_button`. The goods are the 3D models of `collect_models.py`, so it needs gcc. What the app does with them: `docs/features/shop.md`.
- `unpack.py` puts the app's clothes back into `ov/`. For a new clip, run it first, then `build.py 0 1` (it draws only what's missing) and `atlas.py`.
- `export_kiss.py` makes the kiss trick's close-up (`Sprites/kiss/`): him, his tongue, the slobber, the hearts and every piece as he comes up to the screen (`../kiss.py`, `kisswear.py`, `wearfront.py`). Needs `pip install opencv-python`. A new or changed piece needs `export_kiss.py wear 0 1` and `export_kiss.py json` too.
- `allclips.py` lists how each clip is drawn (the same functions as the exporters). Add a new clip's group there, or in `build.py` for petting and sleeping.
  - Building the bone or bowl clips: leave `snack` and `high_five` out of `allclips.py` (their imports and their `G.update` lines) for that run: `high_five.py` imports `snack.py`, and `snack.py` reuses `bone.py`'s colour letters 1-5 and `bowl_fetch.py`'s `lick1` and `lick2`, so with it imported those clips don't match their strips and `build.py` stops.

## wear.json

```
{ "frameSize": 96, "order": ["paws", "body", "neck", "face", "head"],
  "items": [ { "key": "beanie", "piece": "Beanie", "name": "Knit beanie", "slot": "head",
               "file": "clothes/beanie.png",
               "rects": [[x, y, w, h], ...],              // pictures inside the file
               "clips": { "idle_loop": [picture, x, y,  picture, x, y, ...], ... },   // 3 numbers per frame
               "colours": [ { "colour": "Mustard", "label": "Mustard", "swatch": "#efb92f", "swap": [] },
                            { "colour": "Charcoal", ..., "swap": [[0xRRGGBB from, 0xRRGGBB to], ...] } ],
               "right": { "file": "clothes/glasses_right.png", "rects": ..., "clips": ... } }   // 2027 and 6 7 glasses only
  ] }
```

- **piece and colour** are the app's `ClothesPiece` and `ClothesColour` names. No colours means one look (`ClothesColour.Only`). The first colour is the picture as drawn; the others swap colours one for one.
- **x, y** are where the picture's top-left goes in his 96 px frame, in sprite pixels. They can be negative or reach past 96, by up to 16 px: hats, the cone, the propeller and the blowout stick out of his frame. Picture -1 means nothing of that item shows on that frame.
- **Draw order:** him, then paws → body → neck → face → head (`ClothesOverlays.DrawOrder`), with normal alpha blending. The cone, the visor's glow and the propeller's blur are see-through.
- **Facing right:** mirror the piece together with him, x → 96 − x − width. The 2027 glasses and the 6 7 glasses have a facing-right picture (`right`), drawn back to front so the mirrored digits still read the right way.
- **Coats (skins):** the clothes never use the dog's 28 colours, so a coat colour swap can run on the clothes too without changing them.
- **Known limit:** in the 3 quick frames where he rolls onto his back (`belly_start`, `belly_end`), the parts of a hat or cone outside his 96 px frame are left out.
