---
name: handle-git
description: Use when the user says "handle git" in the Ronda repo. That is their permission to commit everything and push to main; the git-shipper agent does it.
---

# Handle git

Don't ask whether to commit or push, and don't make a branch or pull request.

1. Start the `git-shipper` agent. Its prompt: one line saying what was done since the last commit, and the `Co-Authored-By:` line from your commit instructions (or "no trailer").
2. Tell the user in one line that it's committing and pushing (about 2 minutes with the build).
3. Relay its report in one or two lines: the message, the short hash, whether the build passed. On a failed build: which step, the error in plain words, the likely cause. Fix nothing without asking.
4. If it returns a `QUESTION:`, ask the user, then start it again with the answer.

If the agent can't be started, follow `.claude/agents/git-shipper.md` yourself.
