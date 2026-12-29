# No gravity

In the Astronaut costume he can float: he bounces off the sides of the screen, and you can catch and throw him. Code: `Core/NoGravity/`, `App/Views/NoGravityWindow`, `App/Controls/FloatView`, `App/Services/FloatSheets`. Pictures, clips and sounds: `docs/clips/no-gravity.md`. The approved preview: `ClaudeDrawItems/no_gravity_sim.js`; here its numbers are the `NoGravity...` settings, in sprite px and seconds.

## How it behaves

- **A double click** on him (the second press within 0.3 s, `DoubleClickWithin`) turns his gravity off, and another turns it on. Only in the whole Astronaut costume, in its exact colours.
- **Off, at once:** whatever he's doing ends as if you picked him up. He can't start while he pushes his bowl, falls or is held. `lift` plays in 0.5 s and takes him 44 px up (`NoGravityLiftFor`, `NoGravityLiftHeight`), then he floats. Why faster than it was drawn: it has to feel sudden.
  No walks, sleep, bone trips or toys meanwhile; Care and Tricks requests are ignored.
- **Floating:** `float`; `fly` over 170 px/s (`NoGravityFlyFrom`) until he's under 120 (`NoGravityFloatUnder`). He loses 4% of his speed a second (`NoGravityAirDrag`).
  - Slow for 2.5 s (`NoGravitySwimAfter`): he paddles himself upright, and later swims a little every 4 to 8 s (`NoGravityRestsMin`, `NoGravityRestsMax`).
- **Bounces** off all 4 sides of his monitor's work area, also where another monitor touches it.
  - The part of him that faces the wall picks the clip. 60% of the time he sees the wall coming and turns his paws to it (`NoGravitySeesItComing`, `NoGravityLookAhead`).
  - Paws push off at 120 px/s or more (`NoGravityPushOff`). Nose, back and bum lose some speed (`NoGravityNoseKeep` and so on), and a hit off his middle turns him.
  - Slower than 40 px/s (`NoGravitySoftHit`) he only touches the wall.
  - A little dust at the wall, cut off where his window ends.
- **In your hand:** pressed and moved 2 px (`DragStartDistance`), he hangs by the scruff and swings behind your hand. Let go: he flies at your hand's speed over the last 70 ms (`NoGravityThrowMeasuredOver`), at most 900 px/s (`NoGravityMaxThrow`).
  - Carried to another monitor, he stays there.
  - A fullscreen app doesn't hide him while you hold him, as with an ordinary drag.
- **A click** opens or closes the menu and he keeps floating. In the costume the menu waits 0.3 s, on the ground too. Why: otherwise it would flash at every double click. The menu stays where it opened. Why: its buttons would fly around with him.
- **It ends** with a double click, when a piece comes off or changes colour, or when a fullscreen app hides him. He turns upright in the air, falls with the speed he had, and lands (`fall_loop`, `land`). In your hand, he drops out of it.
- **Never saved:** after a restart gravity is on.
- He's always blue here, also with the black coat: the costume is drawn into the pictures.

## How it's built

- **State:** `PetState.NoGravity`, from the first frame of `lift` until he's upright; then the ordinary `Falling`. `NoGravityTrip.StartIfDue` runs on the screen refresh after the click, and in `FrameSteps` in case his pictures were still loading. It goes through `Dragged`, so every feature cleans up as for a grab.
- `Clicks` (`Core/DragAndDrop/`) tells one click from two, for both windows.
- `NoGravityTrip` holds the stages (`NoGravityStage`), presses and the end. `Flight` floats and swims, `Bouncing` does the walls, `ScruffSwing` your hand. They all move one `FloatingBody`, whose place is his middle in sprite px from the work area's corner (`FloatRoom`).
- `FloatClipCatalog` reads `no_gravity.json` and picks the picture, its edges and the pixel under the cursor. `FloatingBody.Show` keeps the shown picture's edges inside the work area.
- **Different from the preview:** a quarter turn moves the touch points along with the picture. The preview had their signs the wrong way round, so some bounces turned him the wrong way.
- Steps are at most 1/120 s (`NoGravityStepsPerSecond`), however slow the screen is.
- **`NoGravityWindow`**: 288 x 288 DIP, his middle in the centre, moved every screen refresh. Clicks pass through its see-through pixels.
- **`PetWindow` stays open but draws nothing**, and is moved along. Why: the menu, the fullscreen check and the fall take his place from it. It lets go of the dog two frames after the other window shows, so he doesn't blink.
- `ClipPlayer` loops `fall_loop` meanwhile. Why: it has no sounds or fidgets, and it's what he falls in.
- **Memory:** `FloatSheets` opens the 13 PNGs (about 60 MB) in the background when he puts the costume on (or starts in it), so a double click never waits. They're disposed when it comes off.
- `Fall.Start` takes his speed along; the sideways part fades by `FallSidewaysDrag`.
