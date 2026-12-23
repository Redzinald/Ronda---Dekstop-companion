# Stats

The menu's Stats tab: how big he is, how long until he's grown, and four meters. The page's design: `docs/menu/PAGES_SPEC.md`, step 1. Code: `Core/Stats/`, `App/ViewModels/Stats/`, `App/Views/MenuPages/StatsPage`.

**Every number on it is made up** (`MockStats`; the user asked for a mock first, 2026-12-23). Replace it before a release.

## How it behaves

- **Him on the beam:** a puppy (29 cm, `PuppyHeightCm`) with his full size as a pale shape behind him, or grown (48 cm, `GrownHeightCm`) in the clothes he wears. The arm of the measuring post touches his back.
- **Puppy clips:** `puppy_idle_loop`, or `puppy_tired_loop` below 20 energy (`EnergyLowBelow`). He wears nothing: the clothes are drawn for the grown dog only.
- **Dates:** the day he came and the day he's grown; the one he is at now is bold.
- **Meters:** ten slots, green above 50, orange from 20, red below (`EnergyHighAbove`, `EnergyLowBelow`); Bond is always blue. Tooltip and screen reader: "Food 60%".
- **Food** says "Hungry at 18:40", and "Hungry since 12:10" once the meter is empty (not already below 20: he isn't hungry yet then).
- **The mock:** a puppy on day 8; the dates follow today's date. The dog on the desktop stays grown, and the scene's energy sign stays at 70.
- **Debug builds:** S in the open menu shows the next mock: puppy → hungry and tired puppy → grown.

## How it's built

- `DogStats`: everything the page shows, with the days worked out from the dates. The page reads only this, so real data replaces `MockStats` and nothing else changes.
- `StatsPose` picks his clip, `MeasuringPost` places the arm and the dates.
- The meters are `Scene/EnergyBar` blocks drawn by a second `SceneView` over the signs.
- `PuppyClips` adds the two puppy clips to the `ClipCatalog` in `Program.cs`, because `ronda_anim.json` is an export that is dropped in unchanged and doesn't have them.

## Not yet

- Real numbers: hunger exists (`Core/Feeding/Hunger`); energy, mood, bond and growing up don't.
