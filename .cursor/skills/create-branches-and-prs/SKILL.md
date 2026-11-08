---
name: create-branches-and-prs
description: >-
  Creates git branches and GitHub pull requests for this Action Platformer
  Roguelite repo: deferred push, implementation commits, and gh pr create into
  main. Use when starting work on an APR Story or Bug, opening a branch after
  plan approval, committing work, opening a PR, or when the user mentions the
  APR git workflow. Branch and PR title naming live in the always-applied
  branch-and-pr-naming rule — follow that rule; do not invent alternate names.
  Automated tests follow no-automated-tests-unless-asked — only add them when
  the user specifically asks.
---

# Create branches and pull requests

One Jira work item (Story or Bug) maps to one branch and one PR into `main`.
Do not open a branch during planning — only after the plan is approved.

Branch names and PR titles follow the always-applied
`.cursor/rules/branch-and-pr-naming.mdc` rule. Read that rule and use its
examples; this skill covers the workflow around those names.

## Project links

| What | Where |
| --- | --- |
| Jira project | `APR` — `https://frenchtr.atlassian.net/browse/APR-<n>` |
| Confluence | Action Roguelite space — `https://frenchtr.atlassian.net/wiki/spaces/AR` |
| Default base branch | `main` |
| Branch / PR title naming | `.cursor/rules/branch-and-pr-naming.mdc` |

## Create the branch (after plan approval)

Name the branch per `branch-and-pr-naming`. Then:

```bash
git fetch origin main
git checkout main
git pull origin main
git checkout -b feature/apr-7-end-the-run
```

Use `bugfix/` instead of `feature/` when the Jira issue type is Bug.

## Commits on the branch

Do not push until the PR is ready.

1. **Implement** — commit the change with a message that names the issue key
   and why the change exists. Do not push.
2. **Tests (only if asked)** — per `.cursor/rules/no-automated-tests-unless-asked.mdc`,
   do not write automated tests unless the user specifically requested them.
   When they did, commit those tests separately after they pass. Do not push.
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

# Only when the user specifically asked for automated tests:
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
3. Title the PR per `branch-and-pr-naming`
4. Do not merge — leave that to review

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
       ├─ commit: tests            (only if user asked; no push)
       └─ push + PR → main         (do not merge)
```

## Checklist

Copy and complete before calling the work ready for review:

```
Branch / PR progress:
- [ ] Plan approved (no branch before this)
- [ ] Branch named per branch-and-pr-naming from latest main
- [ ] Implementation commit names APR-<n> and why
- [ ] Automated tests skipped unless the user specifically asked; if asked, tests pass then committed separately (still no push)
- [ ] Pushed with -u only when opening the PR
- [ ] gh pr create into main; title per branch-and-pr-naming
- [ ] PR body has what changed, Jira link, Confluence test plan, checks run
- [ ] Left unmerged for review
```
