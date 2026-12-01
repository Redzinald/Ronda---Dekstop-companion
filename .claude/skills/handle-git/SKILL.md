---
name: handle-git
description: Use when the user says "handle git" (or "handle the git") in the Ronda repo. Stages all changes, commits them with a short message saying what was done, and pushes straight to main. Saying it is the user's permission to commit and push to main without a branch or pull request.
---

# Handle git

When the user says **"handle git"**, commit everything that changed and push it to `main`. The phrase itself is the go-ahead: don't ask whether to commit or push, and don't create a branch or pull request. Ask only when one of the questions below comes up.

## Steps

1. **Look first.** Run `git status` and `git diff --stat` (and `git diff` on anything unclear) so you know what is being committed.
2. **Check for anything that shouldn't go in.** Stop and ask the user before staging if you see:
   - secrets or local settings: `.env`, keys, tokens, `credentials*.json`, `.claude/settings.local.json`;
   - build output or junk that `.gitignore` missed: `bin/`, `obj/`, `.vs/`, logs, temp files;
   - large binaries or files that look unrelated to the work.

   Say which files and ask whether to commit them, skip them, or add them to `.gitignore`.
3. **Stage everything:** `git add -A`.
4. **Commit with a short message** that says what was done: one line, plain English, imperative, no body. Match the existing history, e.g. `Add icon on screen`, `Remove Ronda. prefix`, `Add handle-git skill`. If the changes cover a few things, name the main ones in one line (`Add timer and reminder settings`).
5. **Push to main:** `git push origin main`.

## Questions to ask instead of guessing

- **Not on `main`?** Ask whether to push this branch, or switch/merge into `main` first.
- **Push rejected because the remote is ahead?** Run `git pull --rebase origin main`, then push again. If the rebase hits conflicts, stop and ask; don't resolve them on your own or force-push.
- **Merge conflict, rebase or detached HEAD already in progress?** Say so and ask before doing anything.
- **Nothing to commit?** Say so. If there are local commits not yet on `origin/main`, push them.

Never force-push, never skip hooks (`--no-verify`), and never rewrite commits that are already pushed.

## After pushing

Tell the user in one or two lines: the commit message, the short hash, and that it is pushed to `main`.
