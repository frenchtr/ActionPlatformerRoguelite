---
name: create-branches-and-prs
description: >-
  Creates git branches and GitHub pull requests for this Action Platformer
  Roguelite repo using APR Jira keys, feature/ and bugfix/ prefixes, deferred
  push, and gh pr create into main. Use when starting work on an APR Story or
  Bug, naming a branch, committing implement vs test changes, opening a PR, or
  when the user mentions branch naming, pull requests, or the APR git workflow.
---

# Create branches and pull requests

One Jira work item (Story or Bug) maps to one branch and one PR into `main`.
Do not open a branch during planning — only after the plan is approved.

## Project links

| What | Where |
| --- | --- |
| Jira project | `APR` — `https://frenchtr.atlassian.net/browse/APR-<n>` |
| Confluence | Action Roguelite space — `https://frenchtr.atlassian.net/wiki/spaces/AR` |
| Default base branch | `main` |

## Branch names

```
{prefix}/{issue-key}-{slugified-title}
```

| Issue type | Prefix |
| --- | --- |
| Story | `feature/` |
| Bug | `bugfix/` |

Any other type (`Task`, `Epic`, `Subtask`, …): ask before creating the branch.
Do not invent a new prefix.

### Naming rules

- Everything lowercase
- Issue key lowercased (`APR-7` → `apr-7`)
- Title slug: lowercase; each run of non-alphanumeric characters → one `-`;
  trim leading/trailing dashes

### Examples

```
feature/apr-7-end-the-run
bugfix/apr-32-healthbar-not-updating-when-taking-damage
```

### Create the branch (after plan approval)

```bash
git fetch origin main
git checkout main
git pull origin main
git checkout -b feature/apr-7-end-the-run
```

Use `bugfix/` instead of `feature/` when the Jira issue type is Bug.

## Commits on the branch

Keep implementation and tests as separate commits. Do not push until the PR
is ready.

1. **Implement** — commit the change with a message that names the issue key
   and why the change exists. Do not push.
2. **Test** — commit automated tests on the same branch after they pass.
   Do not push.
3. Push only when opening the PR.

### Commit message shape

```
APR-7 Add run-end summary and return to hub

Bank meta currency and show the summary when the run ends by death or clear.
```

First line: issue key + imperative summary. Body: why the change exists when
that is not obvious from the summary.

```bash
git add <implementation-files>
git commit -m "$(cat <<'EOF'
APR-7 Add run-end summary and return to hub

Bank meta currency and show the summary when the run ends by death or clear.
EOF
)"

# After EditMode / PlayMode checks pass:
git add <test-files>
git commit -m "$(cat <<'EOF'
APR-7 Add EditMode coverage for run-end banking

Lock the bank-on-death and bank-on-clear paths covered by the test plan.
EOF
)"
```

## Pull requests

When the work is ready for review:

1. Push the branch with `-u`
2. Open a PR into `main` with `gh pr create`
3. Do not merge — leave that to review

### Title

`{ISSUE-KEY} {Summary}` — issue key stays uppercase; summary matches the Jira
summary (or a tight edit of it).

Example: `APR-7 End the Run`

### Body

Include all of:

- What changed
- Link to the Jira work item
- Link to the Confluence test plan (Action Roguelite space)
- Checks already run (e.g. EditMode / PlayMode filters that passed)

### Open the PR

```bash
git push -u origin HEAD

gh pr create --base main --title "APR-7 End the Run" --body "$(cat <<'EOF'
## What changed
- Describe the player-visible or system change in a few bullets.

## Jira
https://frenchtr.atlassian.net/browse/APR-7

## Confluence test plan
https://frenchtr.atlassian.net/wiki/spaces/AR/pages/<page-id>/<slug>

## Checks already run
- EditMode: `<filter>` — pass
- PlayMode: `<filter>` — pass (or note N/A)
EOF
)"
```

Do not merge the PR.

## Flow summary

```
main
  └─ feature/apr-7-…  (or bugfix/…)
       ├─ commit: implementation   (no push)
       ├─ commit: tests            (no push)
       └─ push + PR → main         (do not merge)
```

## Checklist

Copy and complete before calling the work ready for review:

```
Branch / PR progress:
- [ ] Plan approved (no branch before this)
- [ ] Branch named {feature|bugfix}/apr-<n>-<slug> from latest main
- [ ] Implementation commit names APR-<n> and why
- [ ] Tests pass, then tests committed separately (still no push)
- [ ] Pushed with -u only when opening the PR
- [ ] gh pr create into main; title is APR-<n> + summary
- [ ] PR body has what changed, Jira link, Confluence test plan, checks run
- [ ] Left unmerged for review
```
