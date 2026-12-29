# Drag and drop

Grab him, carry him, let go: he falls to the ground and lands. Code: `Core/DragAndDrop/` (`GrabAndDrop`, `Drag`), `Core/Ground/` (`Fall`, `GroundPlacement`), `Core/Pet/Turning`. The ground itself: `docs/state-machine.md`, Ground.

## How he behaves

- **Launch:** he appears in the middle of the screen in the hanging pose and falls onto the ground below, then stands up (the same fall as after a drag).
- **Press vs drag:** a press alone doesn't lift him. He's picked up once the pointer moves **2 sprite px** (`DragStartDistance`; 4 screen px at 2x, Windows' own drag distance) with the button held.
  - Released before that, within **250 ms** (`ClickMaxDuration`): a click. He stays put and his menu opens or closes. On the bone he has, it takes the bone instead (`bone-fetch.md`).
  - In the Astronaut costume a click waits for a second one (`no-gravity.md`).
  - A longer press that doesn't move does nothing.
  - Caught mid-air, he's grabbed at once.
- **Picked up:** `pick_up` while standing, `regrab` while falling, then `dragged_loop`. `dragged_blink` replaces one swing every **3–6 swings**.
- **Hanging:** from the current frame's scruff `anchor` (per frame in `ronda_anim.json`; (47,28) on the loop). The window stays where he's picked up, then slides so the scruff is under the cursor over **0.3 s** (`GrabOffsetFade`; the offset fades as e^(−t/0.3 s)).
- **Never below the ground:** the frame's `lowestRow` can touch the ground but not go below it, so he can't be dragged onto or behind the taskbar. The ground used is the one of the monitor under the cursor.
- **Facing:** he turns to face the way he's dragged once the cursor has moved **4 sprite px** the other way (smaller wiggles are ignored). The picture is mirrored around the middle of his window and the window shifts so his scruff stays under the cursor. He keeps that facing after the drop: he falls and lands facing that way.
- **Fall:** dropped (or at launch) he plays `fall_start`, then `fall_loop`, and falls straight down to the ground of the monitor he's on.
  - Gravity **1500 sprite px/s²** (`Gravity`), from a standstill: about 0.75 s from the top of a 1080p screen at 2x. (The v0.7 sprite README suggests 2200 screen px/s²; we kept 1500 sprite px/s².)
- **Land:** when the frame's `lowestRow` reaches the ground he snaps so his standing paws (row 92) are on it and plays `land` (ends on the idle rest frame), then `idle_loop`.
- **What a grab interrupts:** mid-fall it catches him (dragged has the highest priority); a walk stops at once and isn't finished after landing; a meal ends; a fetch ends (he drops the ball). While he pushes the bowl he can't be grabbed. Starting a drag closes his menu (`CloseMenuOnDrag`).
- **Sounds:** yip on `pick_up`/`regrab`, whoosh on `fall_start`, land and ear_flap on `land`, a whine once per hold after **6 s** held (`sound.md`).

## How it's built

- **Our own drag, not `BeginMoveDrag`:** after a drop the app must move the window itself (gravity), and he hangs from a grab point. `BeginMoveDrag` hands the window to Windows until release, so neither works with it.
- Pressing on his body captures the mouse. While held, the window is moved on every screen refresh (`RefreshLoop`) from `GetCursorPos`, so it keeps moving as the offset fades and the scruff point changes even when the mouse is still. Release ends it.
- While falling, the window moves once per screen refresh (144 a second at 144 Hz); sprite frames stay at 8 fps.
- `PetStateMachine` holds his state. `GrabAndDrop` decides the flow: `pick_up` or `regrab` on press, fall on release or at launch, land when the frame's lowest row reaches the ground. `Drag` keeps the frame's scruff (mirrored facing right) under the cursor, with the offset fading. `Turning` decides which way he faces (kept after the drag; walking sets it too).
- `PetWindow` only forwards the mouse events and moves the window.
