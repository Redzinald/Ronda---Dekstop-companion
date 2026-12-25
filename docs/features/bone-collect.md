# Bone collected

Ronda has a bone in his mouth. You click it, it's yours: it floats up to the middle of the screen, turning and shining, and "Bone collected!" pops up under it, every time. How he gets the bone: `bone-fetch.md`. Code: `Core/BoneCollect/`, `App/Views/BoneWindow`. Preview: the claude.ai artifact "Bone collected", and `ClaudeDrawItems/previews/bone_collect.gif`.

## How it behaves

- **The click** on the bone (`bone-fetch.md`) adds **1** bone (`BonesPerTake`) with `Bones.Add` at once, so quitting mid-flight loses nothing. The bone leaves his mouth in the same frame and the show starts exactly where it was.
- **Flight, 2 s** (`BoneFlight`; the user's pick): it rises first, then drifts sideways into place. It grows, turns once and sheds stars.
- **It lands in the middle** of the usable area of the monitor you clicked it on.
- **Shine, 2.5 s:** flash, ring and stars, the letters pop in (0.9 s); it hangs there shining for **1 s** (the user's pick); then it shrinks into sparkles and the text fades (0.6 s). 4.5 s in all.
- **Clicks go through it** the whole time, and it never takes the focus.
- **Another bone taken meanwhile** starts the show again from the new bone. Both count.
- **Under a fullscreen app** it isn't shown, like the ball. The bone still counts.
- **Windows animations off** (`ISystemAnimations`): no flight; `bone_shine` frame 22 stands in the middle for 3 s (`BoneStillShown`).
- **Sound** (`sound.md`): collect_fly as the flight starts, collect_bone as it lands. Another bone taken mid-flight plays its own two; the old one never lands. Animations off: only the landing sound, at once. Hidden under a fullscreen app: silent.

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
- Settings: `BoneFlightEasing`, `BoneFlightBend` (the 0.2 below).
- e = `BoneFlightEasing`, `CubicBezier(0.45, 0.05, 0.3, 1)`, of progress p (time / `BoneFlight`).
- Middle point C = (S.x + 0.2 x (E.x − S.x), E.y).
- Bone's centre = (1−e)² S + 2(1−e)e C + e² E.
- Window corner = bone's centre − (84, 64) x 2 x the screen's scaling.

## How it's built

- `BoneCollecting.Collect` adds the bone (`Bones.Add`) and starts the show. Both the click and the debug key use it.
- `BoneShow`: started with S, the usable area and the screen px per sprite px. `Step` answers which strip, which frame and where, or null when it's over. `TookOff` and `Landed` (once per flight) start the sounds. Time from `TimeProvider`.
- `CollectFlight`: the path and timing of one flight, made new for each bone. Shared with bought clothes (`clothes-collect.md`), so changing it or its settings changes both.
- `BoneWindow`, made like `BallWindow`: one 336 x 280 DIP image, moved by its own `RefreshLoop` once per screen refresh. Why: at 16 fps the flight would stutter. Its `ClickThroughWatcher` never catches the mouse. It's rendered once off the screen at launch, with both strips loaded.
- `WindowLayer.Bone` is above him, the ball and the menu; only bought clothes are higher.
- Frame counts, frame size, the bone's centre and the 12 DIP (6 sprite px, `BoneRestsAboveMiddle`) are in `SpriteFacts`.
- **Debug builds:** C in the open menu takes a bone from his mouth's place, to see the show without waiting for him to bring one.
