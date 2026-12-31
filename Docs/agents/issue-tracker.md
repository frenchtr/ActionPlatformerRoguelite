# Issue tracker: Jira

Issues and specs for this repo live in Jira project `APR` at `https://frenchtr.atlassian.net`. Browse an issue at `https://frenchtr.atlassian.net/browse/APR-<n>`.

Design docs stay as local markdown under `Docs/`. They are not the issue tracker.

## Issue types

- **Bug**: a defect.
- **Story**: a new feature, or an enhancement to an existing one.
- **Subtask**: a child of a Story or a Bug.
- **Epic**: coordinates a large body of work. Phrase it as a slice of a player experience, such as "Select a character", or as an effort, such as "Better gamepad UI controls".

Avoid Tasks. Prefer a Story, a Bug, or a Subtask of either.

## Statuses

Current workflow: `To Do`, `In Progress`, `Review`, `Done`. This is likely to change soon. Read the live Jira workflow rather than assuming these names stay fixed.

## Conventions

- **Create an issue**: create a Jira Bug or Story in `APR`. Use a Subtask only under an existing Story or Bug.
- **Read an issue**: open `APR-<n>` and read the summary, description, comments, flags, and links.
- **Blocking**: set a Jira Flag on the blocked issue and add a Comment that names the blocking ticket.
- **Close**: a ticket closes when its PR is merged.
- **Publish from `/to-tickets`**: create one Jira issue per ticket, in dependency order. Apply `ready-for-agent` unless instructed otherwise. Record blocking as a Flag plus a Comment.

One Story or Bug maps to one branch and one PR into `main`. Branch and PR names follow `.cursor/rules/branch-and-pr-naming.mdc`.

## When a skill says "publish to the issue tracker"

Create a Jira issue in `APR`.

## When a skill says "fetch the relevant ticket"

Read the Jira issue `APR-<n>`.
