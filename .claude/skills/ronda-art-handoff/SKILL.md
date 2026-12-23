---
name: ronda-art-handoff
description: Use when making or changing Ronda's art or sounds (an animation, sprite, prop, clothes, menu picture, sound), when the user says "put it in the repo", and when a prompt starts with "Ronda art handoff". Nothing goes into the repo until the user says so; then only the finished files go in, with one short prompt for Claude in VS Code to do the rest.
---

# Ronda art handoff

Art is redone several times before the user picks one. Putting every version in the repo, with docs and code, wastes his credits. So: draw, show, wait, hand off.

## 1. Draw and show, outside the repo

- Work in a scratch folder. Show a preview in the chat (GIF, picture or the player).
- Until he says to put it in, nothing for it goes in the repo: no strips, JSON, scripts, preview GIFs, docs or code. This also covers a new version of a clip that's already in.
- Don't write the VS Code prompt yet either.
- End with one line: "Say **put it in the repo** when you're happy with it."

## 2. Wait for the go-ahead

- It has to be about the repo: "put it in the repo", "put it in", "add it to the repo", "add it to the app".
- "Nice", "looks good", "I pick the second one" or a new change request is not the go-ahead.
- It covers only the art he's talking about. The next animation waits for its own.

## 3. Put in the finished files only

- The picked version's strip or picture, its entry in `ronda_anim.json` (or `sounds.json`), its clothes frames if a dog clip changed (`ClaudeDrawItems/clothes/README.md`), and the script that draws it. No other versions, and a preview GIF only if he asks.
- No C# code, docs, build, tests, commit or push. That's the VS Code prompt's job.
- Can't reach his PC? Send the files and say which folder each goes in.

## 4. Write the VS Code prompt

One code block he can paste, 25 lines at most, and nothing after it. You already know the art, so write down what Claude in VS Code would otherwise spend credits finding out: exact paths, frame counts, numbers and names. Look up a path you aren't sure of; don't guess it. Leave out lines that don't apply.

```
Ronda art handoff: <clip or prop name>
The art is finished and already in the repo. Don't redraw it or open the images.

Files:
- <path>: <frames> frames, <fps> fps, <loops / plays once>, <frame size, anchor or offset if needed>

What he does:
- Starts when <trigger>.
- Plays <clip> -> <clip> -> <clip>, then <state>.
- Stops early when <what interrupts it>.
- Numbers for RondaSettings: <Name> = <value>.

Read only: <the one feature doc>, <the 1-3 code files to change>.
Change: <file>: <what>.
Test: <the 2-4 behaviours that matter>.

Done when the tests pass, the App builds with no warnings, and docs/features/<feature>.md and docs/status.md are updated.
Skip the on-screen check, I'll look myself. Don't commit.
```

If something he hasn't decided changes how it's built (when it starts, what interrupts it), ask him before writing the prompt.

## When you're the one who gets the prompt

- Trust it. Don't search the repo for what it already says, measure the strips or read docs it doesn't list.
- Do only what it says. If a path or number in it is wrong, fix that one thing and say so.
- Report in a few lines: what changed, the test result, what to look at on screen.
