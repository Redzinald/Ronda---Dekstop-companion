---
name: handle-git
description: Use when the user says "handle git" (or "handle the git") in the Ronda repo. Hands the job to the git-shipper agent, which stages all changes, commits them with a short message saying what was done, pushes straight to main, then waits for the GitHub Actions build and reports whether it passed. Saying it is the user's permission to commit and push to main without a branch or pull request.
---

# Handle git

When the user says **"handle git"**, everything that changed gets committed and pushed to `main`. The phrase itself is the go-ahead: don't ask whether to commit or push, and don't create a branch or pull request.

The `git-shipper` agent (`.claude/agents/git-shipper.md`, Haiku) does the work, so the git commands, diffs and the build wait stay out of this conversation.

1. **Start it** with the Agent tool, `subagent_type: git-shipper`. The prompt gives:
   - one line saying what was done since the last commit (for the commit message);
   - the `Co-Authored-By:` trailer line from your commit attribution instructions, or "no trailer" if you have none.
2. **Tell the user in one line** that it's committing and pushing (about 2 minutes with the build). They can keep talking meanwhile.
3. **Relay its report** in one or two lines: the commit message, the short hash, pushed to `main`, and whether the build passed. On a failed build, say which step failed and the error in plain words, with its read of the cause. Don't fix, commit or push anything without asking: a fix is a new change.
4. **If it returns a `QUESTION:`**, ask the user that question in your own words, then start it again with their answer in the prompt.

If the agent isn't available (it can't be started, or the user asks for it inline), do the steps in `.claude/agents/git-shipper.md` yourself.
