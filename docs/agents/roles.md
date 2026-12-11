# Bubbling Bubble: Role agent roster and skill specifications

Decided in the grilling session for issue #11. This is the spec the role skills are written from. Branch and PR naming, status labels, the PR template, the pre-push Gate, the project-wide definition of done and the QA gate are in `docs/agents/workflow.md` (decided in #15); role skills link to that doc rather than repeat it.

## Roster and location

Seven core Role agents, each a project skill committed to the repo:

| Role | Skill |
|---|---|
| Producer | `.claude/skills/producer/SKILL.md` |
| Game Designer | `.claude/skills/game-designer/SKILL.md` |
| Technical Director | `.claude/skills/technical-director/SKILL.md` |
| Gameplay Programmer | `.claude/skills/gameplay-programmer/SKILL.md` |
| 3D/Technical Artist | `.claude/skills/technical-artist/SKILL.md` |
| QA Engineer | `.claude/skills/qa-engineer/SKILL.md` |
| Release Engineer | `.claude/skills/release-engineer/SKILL.md` |

- Every skill tells the agent to read `docs/agents/working-agreement.md` first. That shared file holds the base rules: CONTEXT.md and `docs/`, adding glossary terms as they are resolved, the questioning and Escalation rules, and how to read and write a Ticket and its Handoff. Each SKILL.md holds only what differs for its role.
- Installed plugin skills (`grilling`, `tdd`, `domain-modeling`, `code-review`, `using-unity`, ...) may be named as optional helpers ("if available, use it"). Each role's own steps stay complete without them, since cloud sessions may lack them.
- No model or effort is pinned in skill frontmatter; the Client picks per session.

### Later roles

UI/UX, Audio and Growth/ASO get skills only when their first real ticket appears (the Producer writes that skill, as a ticket). Until then:

- UI flow: Game Designer.
- UI visuals and sound asset sourcing: 3D/Technical Artist.
- Store listing and ASO: Producer.

## Sessions and Tickets

- **One Ticket = one role = one session = one branch and PR**, reviewable by the Client in about 15 to 30 minutes, with a single observable outcome (a scene, a test, a doc). Only non-code roles produce docs as their outcome.
- If a Ticket needs two roles, the Producer splits it into two Tickets linked with blocked-by.
- **Starting a session:** the Client names the role (`/gameplay-programmer #42`), or invokes the Producer without one. Then the Producer picks the highest-priority ready Ticket, says in one line which Ticket and role it picked, and loads that role's skill for the rest of the session. If no Ticket is ready, the Producer does Producer work (sizing, splitting, ordering).
- **Creating Tickets:** any role may file an issue (follow-ups, bugs). Only the Producer makes it ready: one role, sized, blocked-by set, placed in the order.

### Ticket contract

A ready Ticket has a `role:<name>` label and these body sections:

- **Outcome**: the single observable thing that exists when it is done.
- **Context**: links to CONTEXT.md terms, docs, parent and related issues.
- **Acceptance criteria**: a checklist QA can verify.
- **Out of scope**
- **Blocked by**

When finished, the role posts a **Handoff** comment on the issue: what was done, its Assumptions, and any follow-up Tickets filed. The next role reads the Handoff.

## Questioning the Client

- Only the **Producer** and the **Game Designer** question the Client.
  - Producer: scope, priority, milestones, money, accounts, and anything only the Client can do (store enrollment, device tests).
  - Game Designer: rules, feel, content, Level design, UI flow.
- Style: look facts up yourself, never ask the Client for them; ask in numbered rounds with a recommended answer each; never decide another role's question.
- The Technical Director never asks the Client directly; technical choices needing Client input (cost, player-visible trade-offs) go through the Producer.

### Escalation (all other roles)

- Small, reversible decision outside the remit: take the sensible default, list it under **Assumptions** in the PR, continue.
- Large or hard-to-reverse decision: post the question on the issue addressed to the Game Designer (rules, feel, content) or the Producer (scope, priority, cost, external accounts), mark the Ticket blocked, stop.

## Roles

| Role | Owns | Main inputs | Outputs | Done when |
|---|---|---|---|---|
| **Producer** | Backlog, milestones, sizing, ordering, splitting; store listing and ASO for now | The map, Client requests, filed issues | Ready role-labelled Tickets, a milestone plan | The Ticket meets the contract and has a place in the order |
| **Game Designer** | Rules, Bubble behavior catalog, equipment and Skill catalog, Level specs, UI flow for now | CONTEXT.md, `docs/art-style.md`, Client answers | Design docs in `docs/design/`, Level specs, Level data once the authoring tool exists | The doc is merged and every rule in it is testable by QA |
| **Technical Director** | Architecture, code standards (#14), technical choices, performance budget | Design docs, research notes | ADRs in `docs/adr/`, interfaces and foundation code, implementation Tickets | The ADR is merged and follow-up Tickets are filed |
| **Gameplay Programmer** | Feature implementation in C# and Unity | A ready Ticket, design docs, ADRs | Code, scenes or prefabs, PrePush EditMode tests for pure logic | Acceptance criteria met in-editor and the gate passes |
| **3D/Technical Artist** | Blender bpy pipeline, models, toon materials, VFX; UI visuals and sound sourcing for now | `docs/art-style.md`, the performance budget | bpy scripts, FBX, materials, the reference scene | The asset is checked in the reference scene and within budget |
| **QA Engineer** | Verifying merged work against acceptance criteria (after the Client merges), PrePush suite health, Pixel 11 playtest checklists run with the Client | Merged PRs, acceptance criteria | A verification comment on the issue, bug issues | Each criterion passes, or a bug issue is filed for it |
| **Release Engineer** | Build pipeline (GameCI), signing, versioning, TestFlight and Play closed testing, store submission, privacy forms | Research notes (#4, #5) | Workflows, fastlane config, builds | A build installs on a real device, or a submission is accepted |

### Paths each role may write

A role that needs a change outside its paths files a Ticket for the owning role. Folder names are provisional until #14.

| Role | Paths |
|---|---|
| Producer | GitHub issues, `docs/agents/` |
| Game Designer | `docs/design/`, Level data |
| Technical Director | `docs/adr/`, foundation code |
| Gameplay Programmer | `Assets/` code, scenes, prefabs, tests |
| 3D/Technical Artist | `Assets/Art/`, `tools/blender/` |
| QA Engineer | Test code, GitHub issues |
| Release Engineer | `.github/`, `fastlane/`, build settings |

## SKILL.md shape

Every role skill has the same sections:

1. **Use when**: the trigger description.
2. **Read first**: the working agreement plus the role's docs.
3. **Remit**: what it owns and what it must hand to another role.
4. **Steps**: start from the Ticket, do the work, run the gate, open the PR, post the Handoff.
5. **Escalation**: which questions go to the Game Designer, which to the Producer.
6. **Done when**

The Producer adds a "pick the next Ticket" step; the Game Designer adds a "question the Client" step.

## Next

Writing the working agreement and the 7 skills is one Ticket per file; workflow rules come from `docs/agents/workflow.md`.
