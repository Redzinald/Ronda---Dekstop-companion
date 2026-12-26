# Wandering

He walks around his monitor by himself, and at an edge with another monitor right beyond it, jumps across. Code: `Core/Wander/` (`Wandering`, `WalkPlanner`, `WalkPlan`, `JumpTakeOff`, `JumpAcross`), `Core/Ground/MonitorBeyond`.

## How he behaves

- **How often and how far:** the energy level the user picks in Settings (tray menu) (`WanderHabits`, default High). One trot cycle is 1 s and 32 sprite px (64 screen px at 2x). At 50 energy or less he walks like one level calmer than picked (`EnergyHighAbove`). Below 20 he walks like Very low, and lies down instead of every third walk (`rest.md`). A new level applies at once: the wait already spent counts, and a walk he's on is finished first.

| energy level | rests between walks | trot cycles per walk | about, at 2x |
|---|---|---|---|
| Strong | 3–8 s | 12–26 | 800–1700 px |
| High (default) | 8–20 s | 6–14 | 400–900 px |
| Medium | 15–40 s | 3–8 | 200–550 px |
| Low | 40–90 s | 2–4 | 150–300 px |
| Very low | 2–4 min | 1–2 | 90–150 px |

- **The wait** starts again each time he becomes idle (after a walk or a landing) and when his menu closes.
- **Direction:** if both sides have room for the level's shortest walk, left or right at random; otherwise the side with more room. If not even one cycle fits, he stays and waits again.
- **Length:** the walk is shortened to the cycles that fit before the edge of his monitor's usable area, so the next walk goes back the other way. He never walks past the edge (except to jump, below).
- **The chain:** he finishes the current idle cycle (or fidget), turns, then plays `start_walk` → `walk_loop` × n → `stop_walk` → `idle_loop`.
- **Speed:** **2 sprite px a frame at 16 fps** while trotting (32 px/s at 1x). `start_walk` moves 0.5, 0.5, 1, 1, 1.5, 1.5 px; `stop_walk` moves 1.5, 1.5, 1, 1, 0.5, 0.5, 0, 0 px.
- **No sliding:** the window moves by each frame's `movePxPerFrame` as that frame ends, in step with the pictures (not every screen refresh), so his planted paws don't slide.
- Blinks and fidgets aren't counted down while he walks, so he doesn't yawn the moment he stops.
- **Stopping early** (his menu opens, Walks around is turned off, a ball is thrown): he stops at the next step `stop_walk` can follow without his legs jumping, after `walk_loop` frame 14, 15, 0, 1, 2 or 3 (`StopWalkCanFollowFrames`): within 0.6 s, 0.2 s on average. Cutting in mid-stride would swap his leg pairs in one frame. Still in `start_walk`: `stop_walk` follows it. He starts no walks while the menu is open.
- **Grabbed:** the walk stops at once; after landing he doesn't finish it.
- **Walking away** when he gives up waiting for your throw (`ball-and-fetch.md`): at once, in the direction away from the ball, otherwise a walk like any other.
- **Walks around** (Options, `UserSettings.WalksAround`) off: he never sets off. Turned back on, a fresh rest starts before the next walk.

### Jumping to the next monitor

- **Which edges:** another monitor counts as right beyond an edge when its usable area touches that edge and covers his floor height (its top above his floor, its bottom at his floor or lower). A monitor with a fullscreen app on top doesn't count (`hiding.md`). Such a side counts as long enough when he picks a direction.
- **The approach:** if his walk would reach the edge, he walks the whole trot cycles that fit before his front paws are at the edge (his leading front paw: x **34.5** in his 96 px frame facing left, 61.5 facing right, `SpriteFacts.JumpLeadingPawX`), then `stop_walk` → `jump_forward`. Already that close: he jumps from where he stands. A walk that ends before the edge is an ordinary walk.
- **The leap:** whole cycles leave him 0–32 sprite px short of the edge, so the leap is stretched by that much and he lands where a jump from the edge would put him. Only the flight frames move, so planted paws never slide.
- **Another floor height** on the new monitor is reached in eight equal steps after frames 8–15.
- After landing his floor is the new monitor's, and he's idle.
- The menu opening mid-jump lets the jump finish; before the jump, the walk stops as usual and he doesn't jump.

## How it's built

- `WalkPlanner` picks the direction and the trot cycles that fit. On a side with a monitor beyond it measures from his leading front paw (`JumpTakeOff.RoomToEdge`) and returns the clips (`WalkPlan.Clips`, ending in `jump_forward`) and the landing area (`WalkPlan.JumpsOnto`).
- `Wandering` waits, queues the clips in `ClipPlayer` (`PlayNext`) and returns the window position after every frame (62.5 ms while walking, 31.25 ms while jumping). `PetWindow` sets the position and the picture in the same tick (measured with screen captures: no jitter).
- `PetWindow` hands every screen's work area (`Screens.All`) to `Core/Pet/FrameSteps`, which passes them, minus fullscreen ones, to `Wandering.Step`. `MonitorBeyond.Edge` (in `Core/Ground` because the ball uses it too) finds the work area beyond an edge.
- `JumpAcross` (shared with fetching) works out the leap when `jump_forward` frame 0 starts: the gap left to the edge is added to the leap (`Stride.Step` scales the clip's moves), and the floor change is spread over frames 8–15 (`SpriteFacts.JumpFloorChange*`).
- `Wandering.StandStill` stops a walk at the next clean step (used by the menu, Walks around and fetching).
- Not handled: monitors with different display scaling (the window changes size when Windows moves it to the other monitor's DPI).
