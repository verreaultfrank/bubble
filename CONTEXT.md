# Bubbling Bubble

A simple, polished, single-player 3D mobile arcade game in the spirit of the classic Miniclip "Bubble Trouble": the player pops splitting bubbles with a projectile fired straight up. Published on the Apple App Store and Google Play.

## Language

**Bubbling Bubble**:
The title of the game. An original name; the game is a spiritual successor to Bubble Trouble, not a clone of its name, art or characters.

**Client**:
The human product owner. Only the Producer and Game Designer Role agents question the Client; the Client merges every PR.

**Role agent**:
An AI agent that acts as one game-industry role (e.g. Producer, Game Designer) using that role's skill in `.claude/skills/<role>/`. One role per session, one Ticket per session. Roster and remits: `docs/agents/roles.md` (decided in #11).

**Planet**:
The spherical world a level is played on. The player walks on its surface; gravity pulls everything toward its centre, so "up" is always away from the Planet's centre.

**Environment**:
A themed set of levels with its own Planet look and rules: Grass, Earth, Wind, Water, Fire, then a final Environment mixing them all.

**Level**:
One handcrafted bubble-clearing challenge on a Planet, belonging to one Environment.

**Aim angle**:
The adjustable direction the player fires in, relative to local "up" on the Planet.

**Relief**:
The topography of a Planet (hills, ridges, valleys), authored as height data. A level-design tool, not just decoration. Relief that blocks or bounces gameplay objects must look different from decorative relief.

**Bubble material**:
The look of a bubble, which changes per Environment (rubber, clay, soap, water, ember...). Each distinct bubble behavior gets a distinct material. Style details in `docs/art-style.md`.

**Free levels**:
The first few Levels, playable without paying.

**Full game unlock**:
The one-time purchase that opens every Level.

**Skin**:
A purchasable cosmetic look for the player character. Never affects gameplay.

**Legacy prototype**:
The earlier Unity/Netcode experiment in this repo (swords, shotgun, grass). Archived by tag, not built upon.

**Ticket**:
A ready GitHub issue: one `role:<name>` label and the sections Outcome, Context, Acceptance criteria, Out of scope and Blocked by. Any role may file an issue; only the Producer makes it a ready Ticket. One Ticket is one role, one session, one PR.

**Handoff**:
The comment a role posts on its finished Ticket: what was done, its Assumptions, and follow-up Tickets filed. The next role reads it.

**Assumption**:
A small, reversible decision a role took outside its remit instead of escalating, listed in its PR for the Client to review.

**Escalation**:
How a role other than the Producer or Game Designer handles a large decision outside its remit: it asks on the issue (rules, feel, content to the Game Designer; anything else to the Producer), marks the Ticket blocked and stops.

**Simulation**:
The game's rules running as plain C# code at a fixed 60 Hz tick, separate from Unity scenes and physics. It holds all gameplay state; scene objects only display it and pass input in. Details: `docs/architecture.md`, ADR 0002.

**LevelDefinition**:
The data asset holding one Level's gameplay: Planet radius step, Relief features, Bubble spawns, Hazards, Par time and Loadout rules. Paired with the Level's scene, which holds only art (ADR 0005).

**Relief feature**:
One authored piece of Relief in a LevelDefinition: hill, ridge, valley or crater, with a blocking flag. The Planet's height is the sum of its features.

**Bubble kind**:
A family of Bubble behavior (baseline, Clay, Soap, Droplet, Ember...): a tuning asset plus optional behavior code in the Simulation.

**Boot scene**:
The first scene loaded, which stays loaded and holds the shared services (save, progress, purchases, audio, scene loading). The Planet map and Level scenes load on top of it.

**Level validator**:
An automated check run on every LevelDefinition before push: finite Bubbles, spawns clear of the player, a winnable Loadout, scene and asset paired.

**ADR**:
An architecture decision record in `docs/adr/`: one page for one hard-to-reverse technical choice. Written by the Technical Director.

**Gate**:
The local `pre-push` hook that compiles the project and runs the `PrePush` EditMode tests (Level validator included) in Unity batchmode. Docs-only pushes skip it. Details: `docs/agents/workflow.md` (decided in #15).

**Definition of done**:
The checklist every Ticket's PR meets before the Client merges it: acceptance criteria shown, Gate passed, docs and glossary updated, Assumptions and follow-ups listed, write paths respected, Handoff posted.

**QA verification**:
The QA Engineer's check of a merged code, asset or scene Ticket against its acceptance criteria, posted as a comment on the issue. Failures become new `bug` issues; QA then closes the Ticket.
