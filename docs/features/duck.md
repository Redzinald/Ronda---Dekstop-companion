# Squeaky duck

A toy he plays with on the floor while you squeak, drag or throw it. The rules and the menu pictures are in; the animations aren't, so you can't get it yet. Code: `Core/Play/DuckPlay`.

## How it behaves

- **In the menu:** "Squeaky duck", on the toy stall and on the Care button (`shop.md`, `menu.md`).
- **Energy:** the least of all toys, and only by time (`EnergyPerMinuteWithDuck`, `stats.md`). A throw or a squeak costs nothing.
- **It disappears** after **20 s** (`DuckPutAwayAfter`) of him playing without you touching it. He goes idle when his current clip ends, not in the middle of it.
  - Squeaking, dragging or throwing it starts the 20 s over. They don't run while you hold it.

## How it's built

- **States:** idle → `PlayingWithDuck` (`DuckPlayStarted`) → idle (`DuckPlayDone`).
- `DuckPlay` has only the rules: `Start()`, `Touch()`, `IsHeld`, `Step()` and `IsOver`. It counts only in `PlayingWithDuck`, and doesn't change his state or play clips.
- `ToyInPlay`: like the rope, the duck is never drawn as a ball.

## Not yet

- The animations, and the duck on the desktop.
- `Playing.Request()` does nothing with the duck picked: connect it to `DuckPlay`, and register `DuckPlay` in `Program.cs`.
- Selling it: `[Toy.Duck] = 10` in `ToyPrices`.
