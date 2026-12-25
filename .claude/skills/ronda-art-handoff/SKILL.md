---
name: ronda-art-handoff
description: Use when making or changing Ronda's art or sounds, when the user says "put it in the repo", and when a prompt starts with "Ronda art handoff".
---

# Ronda art handoff

Art is redone several times before the user picks one, and every version in the repo wastes his credits. So: draw, show, wait, hand off.

## 1. Draw and show, outside the repo

- Work in a scratch folder and show a preview in the chat (GIF, picture or the player). Nothing for it goes in the repo, also when it's a new version of a clip that's already in. No VS Code prompt yet either.
- End with one line: "Say **put it in the repo** when you're happy with it."

## 2. Wait for the go-ahead

- It has to be about the repo: "put it in the repo", "put it in", "add it to the app". "Nice" or "I pick the second one" isn't it.
- It covers only the art he's talking about.

## 3. Put in the finished files only

- The picked strip or picture, its entry in `ronda_anim.json` or `sounds.json`, the script that draws it, its lines in `docs/clips/`, and for a changed dog clip its clothes (`ClaudeDrawItems/clothes/README.md`) and silver strip (`docs/sprite-spec.md`). A preview GIF only if he asks.
- No C# code, other docs, build, tests, commit or push.
- Can't reach his PC? Send the files and say which folder each goes in.

## 4. Write the VS Code prompt

One code block he can paste, 25 lines at most, nothing after it. Write down what Claude in VS Code would otherwise spend credits finding out: exact paths, frame counts, numbers, names. Look up a path you aren't sure of. Leave out lines that don't apply. Ask him first about anything undecided that changes how it's built.

```
Ronda art handoff: <clip or prop name>
The art is finished and already in the repo. Don't redraw it or open the images.

Files:
- <path>: <frames> frames, <fps> fps, <loops / plays once>, <anchor or offset if needed>

What he does:
- Starts when <trigger>. Plays <clip> -> <clip>, then <state>.
- Stops early when <what interrupts it>.
- RondaSettings: <Name> = <value>.

Read only: <the one feature doc>, <the 1-3 code files to change>.
Change: <file>: <what>.
Test: <the 2-4 behaviours that matter>.

Done when the tests pass, the App builds with no warnings and docs/features/<feature>.md is updated.
Skip the on-screen check, I'll look myself. Don't commit.
```

## When you're the one who gets the prompt

- Trust it. Don't search for what it already says, measure the strips or read docs it doesn't list.
- Do only what it says. If a path or number is wrong, fix that one thing and say so.
- Report in a few lines: what changed, the test result, what to look at on screen.
