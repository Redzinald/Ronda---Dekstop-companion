---
name: ronda-playtest
description: How the tester agents click and press things in a test copy of Ronda without moving the user's mouse. When the user asks for a playtest or reviews, start tester-gamer, tester-newbie or tester-accessibility instead of playing here.
---

# Ronda playtest

`play.ps1` presses things in a test copy; `shot.ps1` shows what happened. Clicks go straight to his windows, so the user's mouse doesn't move.

**Main session:** first tell the user a second Ronda will appear and that opening his menu can take the keyboard from what they're typing in. One tester at a time: two copies would walk through each other's shots.

## Start and stop

As in `ronda-screenshot`, Test build: Debug, own `OutDir`, always `--second-copy`. Wait 5 s after starting. At the end always `Stop-Process -Id <id>`, only that one. It starts from the user's own progress and saves nothing.

## Play

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/ronda-playtest/play.ps1 -ProcessId <id> -Do <action>
```

- `Look` (default): his open windows and every control on them: name, state, whether the keyboard reaches it.
- `ClickDog`: a click in the middle of him.
- `Press -Name 'Shop'`: a button or switch by its name, or part of it.
- `Set -Name 'Volume' -Value 30`: a slider.
- `Key -Key Tab`: Tab, Enter, Escape, Space, arrows, to the menu (`-Window` for another one). B is a debug key that adds bones.
- `ClickAt -Window small -X 16 -Y 16`: a point inside a window, in its own units, for things `Press` can't find. `small` is anything loose on the desktop, like a ball.

It refuses the user's own Ronda.

## See

`shot.ps1 -ProcessId <id> -Out <scratchpad>/shots -Name <name>` from `ronda-screenshot`. Motion: `-Frames 12 -Every 250`, then read only the `-sheet.png`; when he runs, add `-Margin 900` (the area is fixed at the start). Delete all shots at the end, except those named in the report.

## Limits

- No dragging and no mouse movement: carrying him, throwing the ball by hand and rubbing his head can't be tried. No tray menu, and sound can't be heard. Say so in the review, never pretend.
- The user's mouse and keyboard still count: he follows their cursor and only falls asleep by himself when they're away.
- `Key` reaches the menu even when it doesn't have the keyboard. `Look` says which window really has it.
- Don't press "Start with Windows". Turn Volume down or press Mute if you'll play long.
