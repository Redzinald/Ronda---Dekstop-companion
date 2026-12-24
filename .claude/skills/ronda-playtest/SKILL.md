---
name: ronda-playtest
description: Use in the Ronda repo to play with Ronda hands-on (click him, press menu buttons, flip switches, send keys) in a test copy, without moving the user's mouse. The tester agents (tester-gamer, tester-newbie, tester-accessibility) work with it. When the user asks for a playtest or reviews, start those agents instead of playing here.
---

# Ronda playtest

`play.ps1` (next to this file) presses things in a test copy of Ronda; `shot.ps1` from the `ronda-screenshot` skill shows what happened. Clicks go straight to his windows, so the user's mouse doesn't move.

## For the main session: starting testers

- First tell the user that a second Ronda will appear, and that opening his menu can take the keyboard away from what they're typing in.
- One tester at a time. Two copies would walk through each other's screenshots.
- Pass on each tester's review as its own, not blended into one.

## Start and stop the test copy

1. `dotnet build src/App -p:OutDir=<scratchpad>/appbuild/` (Debug, never into `src/App/bin`; no scratchpad: a folder in `$env:TEMP`).
2. `$p = Start-Process <scratchpad>/appbuild/Ronda.exe -ArgumentList '--second-copy' -PassThru; $p.Id`, and wait 5 s.
3. When done, always: `Stop-Process -Id <id>`. Only that one, never the user's Ronda.

With `--second-copy` it starts from the user's own progress (bones, clothes, meters) and saves nothing.

## Play

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/ronda-playtest/play.ps1 -ProcessId <id> -Do <action>
```

- `Look` (default): his open windows, and every control on them with its name, state and whether the keyboard reaches it.
- `ClickDog`: a click in the middle of him.
- `Press -Name 'Shop'`: a button or switch by its name, or part of it.
- `Set -Name 'Volume' -Value 30`: a slider.
- `Key -Key Tab`: Tab, Enter, Escape, Space, arrows, to the menu (`-Window` for another one). B is a debug key that adds bones.
- `ClickAt -Window small -X 16 -Y 16`: a point inside a window, in its own units. `small` is anything loose on the desktop, like a ball. For things `Press` can't find.

It refuses the user's own Ronda.

## See

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/ronda-screenshot/shot.ps1 -ProcessId <id> -Out <scratchpad>/shots -Name <name>
```

- `-Frames 12 -Every 250` for motion, then read only the `-sheet.png`. The area is fixed when the burst starts: when he runs, add `-Margin 900`.
- If a shot caught something private, delete it and say so. Delete all shots at the end, except those named in the report.

## Limits

- No dragging and no mouse movement: carrying him, throwing the ball by hand and rubbing his head can't be tried. Say so in the review, never pretend.
- No tray menu.
- The user's mouse and keyboard still count: he follows their cursor, and only falls asleep by himself when they are away.
- `Key` reaches the menu even when it doesn't have the keyboard. `Look` says which window really gets the keyboard.
- Don't press "Start with Windows": it changes the user's real Windows startup.
- Sound can't be heard. Turn Volume down or press Mute if you'll play long.
