# Issue tracker: GitHub

Issues and PRDs for this repo live as GitHub issues. Use the **gh-axi** CLI for all operations — never raw `gh`.

- Run it as `npx -y gh-axi <command>`. If gh-axi output suggests a follow-up command, run it as `npx -y gh-axi ...` too.
- gh-axi wraps the `gh` CLI; `gh` must be installed and authenticated (`gh auth login`).
- Inside a clone, the repo is inferred from `git remote -v`. Target another repo with `-R owner/name` placed **after** the command (e.g. `npx -y gh-axi issue list -R owner/name`). For GitHub Enterprise, set `GH_HOST` or pass `--hostname <host>` after the command.

## Conventions

- **Create an issue**: `npx -y gh-axi issue create --title "..." --body-file body.md` (write multi-line bodies to a UTF-8 file; inline `--body` works for short text).
- **Read an issue**: `npx -y gh-axi issue view <number> --comments` (add `--full` for the complete body).
- **List issues**: `npx -y gh-axi issue list --state open` with `--label <name>` (repeatable) and `--state` filters.
- **Comment on an issue**: `npx -y gh-axi issue comment <number> --body-file comment.md`
- **Apply / remove labels**: `npx -y gh-axi issue edit <number> --add-label <name>` / `--remove-label <name>` — repeat the flag once per value.
- **Close**: `npx -y gh-axi issue close <number> --reason completed --comment "..."`
- **Comment discipline (mandatory):** every ticket update — body edit, label change, close, reopen, or any status change — is accompanied by a comment explaining what changed and why. Write it self-contained and human- and agent-readable: reason, evidence (test results, build status, manual-test confirmations, commit hashes), and follow-up pointers. Never change a ticket silently.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `pr` command equivalents:

- **Read a PR**: `npx -y gh-axi pr view <number> --comments` and `npx -y gh-axi pr diff <number>` for the diff.
- **List external PRs for triage**: `npx -y gh-axi pr list --state open` and keep only authors who are not the repo owner/collaborators.
- **Comment / label / close**: `npx -y gh-axi pr comment`, `npx -y gh-axi pr edit --add-label`/`--remove-label`, `npx -y gh-axi pr close`.

GitHub shares one number space across issues and PRs, so a bare `#42` may be either — resolve with `npx -y gh-axi pr view 42` and fall back to `npx -y gh-axi issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue with `npx -y gh-axi issue create`.

## When a skill says "fetch the relevant ticket"

Run `npx -y gh-axi issue view <number> --comments`.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body: `npx -y gh-axi issue create --label wayfinder:map`.
- **Child ticket**: an issue linked to the map as a GitHub sub-issue (`npx -y gh-axi issue subissue add <parent> <child>`). Where sub-issues aren't enabled, add the child to a task list in the map body and put `Part of #<map>` at the top of the child body. Labels: `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). Once claimed, the ticket is assigned to the driving dev.
- **Blocking**: GitHub's **native issue dependencies** — the canonical, UI-visible representation. Add an edge with `npx -y gh-axi api POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by --field issue_id=<blocker-db-id>`, where `<blocker-db-id>` is the blocker's numeric **database id** (`npx -y gh-axi api repos/<owner>/<repo>/issues/<n> --jq .id`, _not_ the `#number` or `node_id`). GitHub reports `issue_dependencies_summary.blocked_by` (open blockers only — the live gate). Where dependencies aren't available, fall back to a `Blocked by: #<n>, #<n>` line at the top of the child body. A ticket is unblocked when every blocker is closed.
- **Frontier query**: list the map's open children (`npx -y gh-axi issue list --state open`, scoped to the map's sub-issues / task list), drop any with an open blocker (`issue_dependencies_summary.blocked_by > 0`, or an open issue in the `Blocked by` line) or an assignee; first in map order wins.
- **Claim**: `npx -y gh-axi issue edit <n> --add-assignee @me` — the session's first write.
- **Resolve**: `npx -y gh-axi issue comment <n> --body-file answer.md`, then `npx -y gh-axi issue close <n> --reason completed`, then append a context pointer (gist + link) to the map's Decisions-so-far.
