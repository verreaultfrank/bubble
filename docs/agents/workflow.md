# Bubbling Bubble: GitHub workflow, definition of done and QA gate

Decided in the grilling session for issue #15. The Producer owns this doc. Every role skill links here instead of repeating it. Roles, remits and the Ticket contract are in `docs/agents/roles.md`.

## Flow of one Ticket

1. The Producer makes an issue a ready Ticket: `role:<name>`, `status:ready`, a milestone and the Ticket contract sections.
2. The role starts its session, sets `status:in-progress` and creates the branch.
3. The role does the work, runs the Gate and opens a PR from the template. The Ticket becomes `status:review`.
4. Optional: a Technical Director review (see [Review](#review)).
5. The Client squash-merges the PR.
6. Code, asset or scene Tickets move to `status:verify`, and the QA Engineer verifies them, then closes the issue. Docs-only Tickets close on merge.

If the role escalates, it sets `status:blocked`, asks on the issue and stops (see roles.md).

## Branches

- One branch per Ticket: `<role>/<issue>-<slug>`, e.g. `gameplay-programmer/42-bubble-split`. The role part is the skill name from roles.md.
- Wayfinder tickets keep their type prefix: `grilling/15-github-workflow`, `research/6-unity-test-gate`, `prototype/9-planet-feel`.
- Branch from the latest `master`. Merged branches are deleted automatically.

## `master` and merging

- A repository ruleset on `master` requires a PR and blocks force-pushes and deletion. No approval is required, because GitHub doesn't let the Client approve their own PR. The Client merging is the review. The Client is the only bypass actor, for emergencies.
- **Squash merge only.** The PR title becomes the commit message, so each Ticket is one commit on `master`, which makes reverting it a single step.

## Commit and PR titles

- Imperative and short, ending with the issue number: `Split Bubbles on pop (#42)`. The squash adds the PR number.
- No Conventional Commits prefixes.
- Commits inside a branch are free-form; only the PR title reaches `master`.

## Labels

| Label | Meaning |
|---|---|
| `role:producer`, `role:game-designer`, `role:technical-director`, `role:gameplay-programmer`, `role:technical-artist`, `role:qa-engineer`, `role:release-engineer` | The one role that works the Ticket. |
| `status:ready` | Ready to start, set only by the Producer. |
| `status:in-progress` | A session is working it. |
| `status:blocked` | Waiting on an Escalation answer or a blocking Ticket. |
| `status:review` | PR open, waiting for the Client. |
| `status:verify` | Merged, waiting for QA verification. |
| `priority:next` | Jumps the queue in its milestone. |
| `bug` | A defect, often filed by QA. |
| `wayfinder:*` | Planning tickets on the map (#1). |

`status:*` labels are mutually exclusive: setting one removes the other. Closed issues carry no status label.

**Ordering:** GitHub milestones hold the phases. Within a milestone, `priority:next` Tickets come first, then the oldest first. The Producer picks from the earliest open milestone.

## PR template

`.github/pull_request_template.md` has these sections:

- **Ticket**: `Refs #n` for code, asset and scene work (QA closes it), or `Closes #n` for docs-only Tickets.
- **Role**
- **What changed**: one to three lines.
- **How to check it**: the steps the Client follows in the Editor, in 15 to 30 minutes.
- **Assumptions**
- **Gate**: the hook's summary line (pass or fail, test count, time), or `skipped: docs-only`.
- **Checklist**: the definition of done below, plus the Technical Director checklist from `docs/code-standards.md` for code PRs.
- **Follow-ups filed**

The Handoff comment on the issue links to the PR and repeats only the Assumptions and the follow-ups.

## The Gate

A committed git `pre-push` hook in `tools/githooks/pre-push`, turned on with `git config core.hooksPath tools/githooks` (research #6).

1. **Docs-only skip:** if every changed file is under `docs/`, `.github/` or `.claude/`, or is a `*.md` file, the hook passes without starting Unity.
2. **LFS pointers:** before Unity starts, the hook fails if `git lfs ls-files` shows any Git LFS file still as a pointer instead of its binary (#141). Run `git lfs pull` and push again.
3. **Compile:** Unity 6000.3.30f1 in batchmode (`-batchmode -nographics`). A compile error exits with 1 and fails the push.
4. **Tests:** `-runTests -testPlatform EditMode -testCategory PrePush`, never with `-quit`. The hook parses the NUnit results XML and fails on any failure, or when the XML is missing.
5. **Level validator:** EditMode tests in the same `PrePush` category that check every `LevelDefinition`, once the validator exists.

- **Time budget:** under 2 minutes with a warm Library. If the Gate goes over, the QA Engineer files a Ticket to trim it.
- **Editor open:** batchmode can't open a project the Editor already has open, so the hook fails with "close Unity and push again". The agent tells the Client in one line and waits. It never skips the Gate.
- **No CI on PRs.** `--no-verify` bypasses the hook, so the PR's Gate line is the proof. The PrePush suite also runs in GitHub Actions, but only as the first job of the manual Android build (`.github/workflows/android-play.yml`, #56), never on push or PR.

Owners: the Release Engineer owns `tools/githooks/` and `.gitattributes`. The Technical Director owns the Test Framework package and the `Bubbling.Tests.EditMode` assembly. The QA Engineer owns the health of the `PrePush` suite.

## Binary assets and merging Unity files

- Git LFS tracks binary art and audio (`*.fbx`, `*.blend`, `*.png`, `*.psd`, `*.tga`, `*.wav`, `*.ogg`, `*.mp3` and similar), configured in `.gitattributes` before any art lands.
- UnityYAMLMerge (Smart Merge) is the merge driver for `.unity`, `.prefab` and `.asset` files.
- One Ticket at a time owns a given scene or prefab. Smart Merge helps with conflicts, but it doesn't make concurrent edits safe.

## Concurrent sessions on the Client's PC

- Only one session that touches Unity runs at a time, in the main checkout. Unity opens a project only once, and each worktree would need its own `Library/`.
- Docs-only sessions may run alongside it in their own worktrees, or in cloud sessions.
- **New worktree or clone:** run `git lfs pull` before you open it in Unity or run the Gate. A checkout without LFS has pointer files in place of the binaries, and Unity imports them and rewrites their `.meta` files (it stripped `Player.fbx.meta` of its animation clips, #141). If that happens, `git checkout -- <file>.meta` and pull LFS; never commit the rewritten `.meta`.

## Definition of done

A Ticket is done when:

- [ ] Every acceptance criterion is met and shown under "How to check it".
- [ ] The Gate passes, or is skipped for a docs-only change.
- [ ] Glossary terms are used, and new terms are added to `CONTEXT.md`.
- [ ] Docs, ADRs or design docs touched by the change are updated in the same PR.
- [ ] Assumptions are listed, and follow-up Tickets are filed and linked.
- [ ] Only the role's write paths are touched.
- [ ] The PR is reviewable in 15 to 30 minutes.
- [ ] The Handoff comment is posted.

The Ticket is then **merged**. It is **closed** after QA verification, or at merge for docs-only Tickets.

## Review

- The author ticks the definition of done and, for code PRs, the Technical Director checklist in `docs/code-standards.md`.
- The Client runs a Technical Director review session (`/technical-director review #<PR>`) only when the PR touches the Simulation's architecture, the assembly layout or `Packages/manifest.json`. The review is posted as PR comments before the merge.

## QA gate

After the Client merges a code, asset or scene Ticket (`status:verify`):

1. The QA Engineer checks each acceptance criterion in the Editor: in Play mode, in the reference scene for assets, or by running the tests.
2. QA posts a **verification comment** on the issue that ticks each criterion with how it was checked.
3. Each criterion that fails becomes a new `bug` issue, labelled with the role that did the work and linked to the original Ticket. The original Ticket still closes.
4. If the merge broke `master` (compile errors, a failing Gate, or the game unplayable), QA opens a PR that reverts the squash commit, for the Client to merge, instead of filing a bug.
5. QA closes the Ticket.

Checks on real devices (Pixel 11, iPhone) are not part of every Ticket. They run once per milestone as a playtest checklist with the Client.
