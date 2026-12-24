---
name: ronda-screenshot
description: Use in the Ronda repo when you need to see Ronda on screen, to check a change visually (an animation, a pose, where he or the ball ends up, the menu) or when the user asks for a screenshot or to look at him. Captures only the area around Ronda's windows (one shot, or a burst with a contact sheet) and can run a test build next to the user's own Ronda.
---

# Ronda screenshot

`shot.ps1` (next to this file) captures the screen around Ronda's windows (pet, ball, menu) and saves PNGs to open with the Read tool. It captures only that area, not the whole desktop.

To check a change, start the `ronda-visual-check` agent instead of reading shots here: it captures, measures and answers in text, so the images never enter the main conversation. Use this skill directly only when the user wants to see the shots themselves, or the agent isn't available.

## Look at the running Ronda

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/ronda-screenshot/shot.ps1 -Out <scratchpad>/shots
```

- One frame by default. For motion use a burst: `-Frames 16 -Every 62.5` (one 16 fps frame apart) or `-Every 125` for 8 fps clips. A burst also writes `<name>-sheet.png`, every frame in one numbered grid: read that one image instead of each frame.
- `-Margin` px around his windows (default 120; raise it to see where the ball went), `-ProcessId` to pick one Ronda when two run, `-Name` for the file prefix.
- `-Wait` s to wait for a visible window (default 5), so a just-started Ronda needs no sleep first.
- The script prints the captured area and the file paths.

## Test a change in a test build

The user's own Ronda usually runs from `src/App/bin` (locked, and the old build), so a change needs its own copy:

1. Build Debug to a temp folder: `dotnet build src/App -p:OutDir=<scratchpad>/appbuild/`. Always Debug: a Release build writes itself into Windows startup (the Run key) on every start.
2. Tell the user a second Ronda is about to appear, then start it with `--second-copy` and keep its id: `$p = Start-Process <scratchpad>/appbuild/Ronda.exe -ArgumentList '--second-copy' -PassThru; $p.Id`. Without that switch it exits at once, because only one Ronda may run. He appears on the main monitor, mid-screen.
3. Shoot with `-ProcessId <id>`.
4. Stop only that one: `Stop-Process -Id <id>`. Never stop the user's Ronda.

With `--second-copy` the test build starts from the user's `%APPDATA%\Ronda` (`settings.json`, `pet.json`) but never writes it: feeding, buying and changed settings are gone when it closes. The exception is the "Start with Windows" switch, which writes the real Run key: don't flip it. Never start a test build without the switch, even when the user's Ronda is closed: it would save over their files.

## Limits

- It only looks: no clicks or drags, so it can't throw the ball or open the menu. Ask the user to do that, then shoot (a burst can run while they do).
- He's hidden while a fullscreen app (a game, a video) is on top of his monitor; then there's nothing to capture. Ask the user to minimize it, or shoot later.
- Shots go into the conversation. The crop keeps the rest of the desktop out; if one still caught something private, say so and delete it.
