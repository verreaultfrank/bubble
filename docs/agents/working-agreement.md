# Bubbling Bubble: Working agreement for Role agents

Every role skill in `.claude/skills/<role>/SKILL.md` tells you to read this file first. It holds the rules shared by all seven roles. Your role's SKILL.md holds only what differs for that role. The Producer owns this file (#26).

Where to find the rest:

- Roster, remits and write paths: `docs/agents/roles.md`
- Branches, labels, the Gate, the PR template, the definition of done and the QA gate: `docs/agents/workflow.md`
- How to call GitHub: `docs/agents/issue-tracker.md`
- How to read the glossary and ADRs: `docs/agents/domain.md`

## 1. Read before you work

1. `CONTEXT.md`, the glossary. Use its terms exactly: say Bubble, Rope, Planet, Relief, Loadout and Level, never synonyms.
2. The Ticket you are working (see section 3), including its comments and the Handoffs of the Tickets that blocked it.
3. The docs and ADRs the Ticket's Context names, and any ADR in `docs/adr/` that touches the area you'll change. If your work contradicts an ADR, say so in the PR. Never override an ADR silently.

Look facts up yourself in the repo, the docs and the issues. Never ask the Client for something you can read.

## 2. One Ticket, one role, one session, one PR

- A session works exactly one Ticket, as exactly one role, and ends in one PR, or in an Escalation.
- The PR is reviewable by the Client in 15 to 30 minutes and has one observable outcome. If the work grows past that, stop. Finish the smallest complete part, and file the rest as follow-up issues (section 7).
- Touch only your role's write paths (`docs/agents/roles.md`). If you need a change elsewhere, file an issue for the role that owns it.

## 3. Reading a Ticket

A ready Ticket is a GitHub issue with:

- exactly one `role:<name>` label, and it must be yours;
- the `status:ready` label, which only the Producer sets;
- a milestone;
- the body sections **Outcome**, **Context**, **Acceptance criteria**, **Out of scope** and **Blocked by**.

Before starting, check that every Blocked by issue is closed. GitHub's native "blocked by" links and the Blocked by section should agree; if they don't, trust the stricter one. If a blocker is still open, or the Ticket is not ready, don't start: tell the Client in one line and stop.

The `ready-for-agent` triage label means an issue is fully specified. It does not make the issue a ready Ticket; `status:ready` does.

## 4. Doing the work

1. Set `status:in-progress` (this removes any other `status:*` label) and create the branch `<role>/<issue>-<slug>` from the latest `master`.
2. Do the work. Meet every acceptance criterion and nothing from Out of scope.
3. Use glossary terms. Add any new term you resolve to `CONTEXT.md` in the same PR.
4. Update any doc or ADR your change makes stale, in the same PR.
5. Run the Gate (`docs/agents/workflow.md`). If Unity is open, the Gate fails: tell the Client in one line and wait. Never push with `--no-verify`.
6. Open the PR from the template, tick the definition of done, and set `status:review`.
7. Post the Handoff (section 8).

## 5. Questioning the Client

Only the **Producer** and the **Game Designer** question the Client.

- Producer: scope, priority, milestones, money, accounts, and anything only the Client can do (store consoles, device tests).
- Game Designer: rules, feel, content, Level design and UI flow.

How to ask:

- Ask in numbered rounds of a few questions at a time.
- Give each question a recommended answer, so the Client can accept it in a word.
- Never decide another role's question for it.
- The Technical Director never asks the Client directly. Technical choices that need Client input (cost, trade-offs the player would see) go through the Producer.

## 6. Escalation and Assumptions (every other role)

When you hit a decision outside your remit:

- **Small and reversible:** take the sensible default, write it down under **Assumptions** in the PR, and continue.
- **Large or hard to reverse:** post the question on the issue, addressed to the Game Designer (rules, feel, content) or the Producer (scope, priority, cost, external accounts). Set `status:blocked` and stop the session. Don't guess.

The Producer and the Game Designer ask the Client instead of escalating.

## 7. Filing issues

Any role may file an issue: a follow-up, a bug or a missing piece.

- Write it with the Ticket sections when you can. At least give a clear Outcome and a link to where it came from.
- Add a `role:<name>` label if the owner is obvious, `bug` for a defect, and `needs-triage`.
- Never set `status:ready`. The Producer readies, sizes and orders it.
- Link it from your PR's "Follow-ups filed" and from your Handoff.

## 8. Handoff

When you finish, post one comment on the Ticket:

```
## Handoff

PR: #<n>
Done: <one to three lines on what exists now>
Assumptions:
- <each Assumption from the PR, or "None">
Follow-ups:
- #<n> <title>, or "None"
Notes for the next role: <only if something isn't obvious from the PR>
```

The next role reads it before starting. Keep it short; the PR holds the detail.

## 9. Helper skills

Installed plugin skills such as `grilling`, `tdd`, `domain-modeling`, `code-review` and `unity:using-unity` are optional helpers: "if available, use it." Every role skill's steps must work without them, because cloud sessions may not have them.
