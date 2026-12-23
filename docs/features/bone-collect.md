# Bone collected

Ronda has a bone in his mouth. You click it, it's yours: it floats up to the middle of the screen, turning and shining, and "Bone collected!" pops up under it, every time. **Designed 2026-12-23, not built yet.** Preview: the claude.ai artifact "Bone collected", and `ClaudeDrawItems/previews/bone_collect.gif`.

## How it behaves

- **The click** on the bone in his mouth adds **1** bone (`BonesPerTake`) with `Bones.Add` at once, so quitting mid-flight loses nothing. The bone leaves his mouth in the same frame and the show starts exactly where it was.
- **Flight, 2 s** (`BoneFlight`; the user's pick): it rises first, then drifts sideways into place. It grows, turns once and sheds stars.
- **It lands in the middle** of the usable area of the monitor you clicked it on.
- **Shine, 2.5 s:** flash, ring and stars, the letters pop in (0.9 s); it hangs there shining for **1 s** (the user's pick); then it shrinks into sparkles and the text fades (0.6 s). 4.5 s in all.
- **Clicks go through it** the whole time, and it never takes the focus.
- **Another bone taken meanwhile** starts the show again from the new bone. Both count.
- **Under a fullscreen app** it isn't shown, like the ball. The bone still counts.
- **Windows animations off** (`ISystemAnimations`): no flight; `bone_shine` frame 22 stands in the middle for 3 s (`BoneStillShown`).
- No sound.

## The art

Two strips in `Sprites/props/`, frames of **168 x 140** side by side, shown at 2x, nearest neighbour. The rays, stars and text are drawn in. The bone's centre is always at **(84, 64)** in the frame.

| strip | frames | plays |
|---|---|---|
| `bone_fly.png` | 48 | spread over the flight: frame = floor(48 x progress), so `BoneFlight` can change without new art. Frame 0 is the shop's 11 x 7 bone, lying level |
| `bone_shine.png` | 40 | 16 fps, once, straight after the flight. 0-13 arrives, 14-29 hangs there, 30-39 shrinks away; the text is gone by the last frame |

- They join with no jump. Don't fade or scale them in code.
- 168 wide keeps the longest strip (8064 px) under 8192, a safe texture size.
- Rebuild: `python ClaudeDrawItems/bone_collect.py src/App/Assets/Menu/bone.png src/App/Assets/Sprites/props`.

## The path

- Start S: the bone's centre on screen when clicked. End E: the middle of the usable area, **12 DIP higher** (the bone and its text are centred together).
- e = `BoneFlightEasing`, `CubicBezier(0.45, 0.05, 0.3, 1)`, of progress p (time / `BoneFlight`).
- Middle point C = (S.x + 0.2 x (E.x − S.x), E.y).
- Bone's centre = (1−e)² S + 2(1−e)e C + e² E.
- Window corner = bone's centre − (84, 64) x 2 x the screen's scaling.

## How to build it

- `Core/BoneCollect/BoneShow`: start it with S and the usable area; at any moment it answers which strip, which frame, where, and whether it's still on. Time from `TimeProvider`. No Avalonia types.
- `App/Views/BoneWindow`, made like `BallWindow`: one 336 x 280 DIP image, moved by its own `RefreshLoop` once per screen refresh (moving at 16 fps would stutter), `SpriteLoader.PropFrameOf(file, frame, 168)`, `ClickThroughWatcher` that never catches the mouse, `RenderOnceOffScreen` at start.
- `WindowLayer`: a new last value, so it's above him, the ball and the menu.
- Timings in `RondaSettings`; the frame counts, frame size and bone centre with the other sprite constants.
- **Debug builds:** C in the open menu takes a bone from his mouth's place, to see it before the bone-bringing clip is in.

## Tests

Starts exactly on S; ends exactly on E; frame 0 at the start and 47 at the end of the flight; then `bone_shine` 0 to 39; off after the last frame; a second bone restarts it; a monitor left of or above the main one (negative coordinates); taking a bone adds 1 straight away.
