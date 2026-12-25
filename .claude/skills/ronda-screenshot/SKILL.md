---
name: ronda-screenshot
description: Use when the user asks for a screenshot of Ronda or wants to see the shots. To check a change visually, start the ronda-visual-check agent instead; it uses this skill.
---

# Ronda screenshot

`shot.ps1` captures only the screen around Ronda's windows (pet, ball, menu) and saves PNGs to open with Read.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/ronda-screenshot/shot.ps1 -Out <scratchpad>/shots
```

- One frame by default. Motion: `-Frames 16 -Every 62.5` (16 fps clips) or `-Every 125` (8 fps). A burst also writes `<name>-sheet.png`, all frames in one numbered grid: read only that.
- `-Margin` px around his windows (default 120), `-ProcessId` when two Rondas run, `-Name` file prefix, `-Wait` s for a window to appear (default 5).

## Test build

The user's Ronda runs from `src/App/bin` (locked, the old build), so a change needs its own copy:

1. `dotnet build src/App --nologo -v q -p:OutDir=<scratchpad>/appbuild/`. Always Debug: a Release build adds itself to Windows startup.
2. Tell the user a second Ronda will appear, then `$p = Start-Process <scratchpad>/appbuild/Ronda.exe -ArgumentList '--second-copy' -PassThru; $p.Id`.
3. Shoot with `-ProcessId <id>`, then `Stop-Process -Id <id>`. Never stop the user's Ronda.

- **Always `--second-copy`:** it starts from the user's `%APPDATA%\Ronda` and never writes it. Without it the copy exits at once, or saves over their files when theirs is closed.
- Don't flip "Start with Windows": that changes the user's real startup.

## Limits

- It only looks: no clicks or drags (`ronda-playtest` can click).
- He's hidden while a fullscreen app is on top of his monitor. Ask the user to minimize it.
- If a shot caught something private, say so and delete it.
