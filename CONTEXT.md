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
One handcrafted bubble-clearing challenge on a Planet, belonging to one Environment. Numbered 1 to 6 within its Environment; its Environment and number are its `LevelId`, which sets the linear unlock order and keys its saved progress.

**Aim angle**:
The fixed direction the Rope is thrown in: 45° above the horizon, toward the player's facing (#163; it was 80° from prototype #9). The player cannot adjust it; the right thumb only fires (decided in prototype #9, replacing the continuous aim from #10).

**Relief**:
The topography of a Planet (hills, ridges, valleys), authored as height data. A level-design tool, not just decoration. Relief that blocks or bounces gameplay objects must look different from decorative relief.

**Bubble material**:
The look of a bubble, which changes per Environment (rubber, clay, soap, water, ember...). Each distinct bubble behavior gets a distinct material. Style details in `docs/art-style.md`.

**Free levels**:
The 12 Grass and Earth Levels, playable without paying. The paywall sits before Wind Level 1.

**Full game unlock**:
The one-time $2.99 purchase that opens every Level from Wind Level 1 on, including future Environments. Offered once after Earth Level 6, then from the locked Wind planet (#16, `docs/monetization.md`).

**Skin**:
A cosmetic look for the player character. Never affects gameplay. One default skin (free), paid skins ($0.99 each, no bundle) and Earned skins.

**Earned skin**:
A Skin unlocked by Star totals (30 and 90 Stars), never sold.

**Parental gate**:
The check a parent must pass before any purchase, Restore or link-out: a multiplication written in words, answered on a keypad. Asked again for every purchase.

**Parents area**:
The gated screen holding Restore purchases, privacy policy, support contact, Rate us and Reset progress. Sound and music settings stay outside it.

**Legacy prototype**:
The earlier Unity/Netcode experiment in this repo (swords, shotgun, grass). Archived by tag, not built upon.

**Rope**:
The default Weapon: the player's projectile (the "harpoon", the "grapplin"). Its tip is thrown along the Aim angle and falls in an arc to the ground ahead; the trail behind it, drawn as a seeded zigzag, is the Rope. A Bubble touching any part of it pops, and it retracts; it also retracts when the tip reaches any ground or at its maximum length (`docs/design/grass-levels.md`, The Rope). Up to two Ropes at a time, at least 0.25 s apart (#183). Range belongs to the Weapon; Levels do not override it (#12).

**Tip hit** / **Trail hit**:
Where the Rope touched the Bubble it popped. A tip hit is on the piece of Rope grown that tick and carries the tip's velocity; a trail hit is on Rope drawn on an earlier tick, which lies still, so its Rope velocity is zero (`docs/design/bubbles.md`, 1.5.1). The Simulation reports it as a `RopeTouch`, with the hit point on the smooth arc.

**Bubble invariants**:
Rules true for every Bubble in every Environment: the Rope can always pop it (temporary immunity is allowed only with a visible tell), touching the player always costs a life, and every Level is winnable with a finite number of Bubbles. Beyond the Level 1 baseline (4 sizes, 1-to-2 split, fixed-apex bounce), Bubble behavior is open-ended and set per Level or Environment.

**Life**:
The player has 3 per Level attempt, reset at each Level start. A hit gives 1.5 s of invulnerability (not extended by overlap); Bubbles keep moving. At zero, "Try again" restarts the Level with no penalty. No assists, no skipping.

**Loadout**:
The player's equipped item in each of three Slots (Weapon, Boots, Skill), chosen before each Level. Every Slot has a default; items are earned through the campaign, never sold; a Level may force or lock items and introduces new items at its start. Every Level is winnable with the Loadout it allows.

**Star**:
The Level result, shown only at the end, beside the player by the Cleared camera: 1 for clearing, 2 for clearing without losing a life, 3 for that within the Level's Par time. Stars never gate progress.

**Par time**:
The per-Level time target for the third Star. Never causes failure. Set at 1.5 times the Level's Fast-run target, rounded up to 5 s (`docs/design/grass-levels.md`).

**Fast-run target**:
The Game Designer's estimate of how long a practised player takes to clear a Level with its allowed Loadout, playing for speed. It rises from 20 s (Grass 1) toward 2 min (late game) and sets the Par time.

**Bubble size**:
A Bubble's size step, 1 to 4: Small, Medium, Large, Giant, with one radius per size for every Bubble kind. A baseline size-n Bubble takes 2^n − 1 pops to clear (1, 3, 7, 15); other kinds' counts are in `docs/design/bubbles.md`.

**Apex**:
The height of a Bubble's lowest point at the top of its bounce, measured above the surface where it last landed. Fixed per Bubble kind and Bubble size; every bounce peaks at it (`docs/design/bubbles.md`).

**Speed step**:
A Bubble's travel speed along its great circle, set per spawn: Slow 1.9 m/s, Normal 3.2 m/s, Fast 4.5 m/s (Fast never in Grass). It does not change the bounce.

**Split**:
What a popped Bubble of size 2 to 4 does: it becomes children one size smaller of the same kind (2 for baseline, 3 for Droplet), leaving the pop point after a short hop in a fan centred on the parent's travel direction. The Rope's hit sets their speed (Closing speed) and how wide the fan is (Impact offset) (`docs/design/bubbles.md`, 1.5). A popped size-1 Bubble vanishes.

**Pop window**:
The rule that every Bubble kind's apex lifts its lowest point at least 2.5 m above the ground, so the player (2.0 m tall) can stand under any Bubble and pop it without being touched.

**Push factor**:
How strongly a Bubble kind is moved by Hazards that push Bubbles, as a multiple of the push on a baseline Bubble (Clay 0.5, Soap 2.0, others 1.0).

**Playfield**:
The whole Planet surface: reachable by the player and Bubbles. The HUD shows a remaining-Bubbles counter, plus an edge arrow to the nearest Bubble when none is on screen.

**Edge arrow**:
The HUD arrow at the screen's edge shown when no Bubble is on screen. It points along the Planet's surface toward the Bubble nearest the player, measured as the arc between them. A Bubble is on screen when its centre is inside the camera's view and not hidden behind the Planet.

**Pause**:
Stops the Simulation stepping, with no catch-up on resume, so the attempt continues exactly where it stopped. The HUD's pause button (or Escape, the Android back button) opens the pause menu: Resume, Try again and Back to map. The game also pauses when the app goes to the background.

**Cleared camera**:
The camera move when a Level is cleared: it rushes from the Leash view down to the player in 0.9 s, and the Stars appear beside them with the Back to map button (`docs/level-framework.md`, UI flow: Level end).

**Closing speed**:
The part of the Rope's velocity at the hit, along the surface, in the popped Bubble's travel direction: negative head-on, positive when the Rope chases it, zero for a Trail hit. It scales the split children's speed by `clamp(1 + c / 20 m/s, 0.5, 1.5)`, kept between 0.5 and 4.5 m/s (`docs/design/bubbles.md`, 1.5.2).

**Impact offset**:
How far from a Bubble's centre the Rope strikes it, from 0 (dead centre) to 1 (grazing the rim), measured against the Rope's motion relative to the Bubble. A centre hit fans the split children wide; a graze keeps them close to the parent's path (`docs/design/bubbles.md`, 1.5).

**Leash camera**:
The gameplay camera. It sits on a high sphere around the Planet (2.0 x Planet radius + 20 m from its centre since #183), looks at the Planet's centre, and follows the player only once they move past a leash angle (18°). Inherited from the Legacy prototype and chosen in prototype #9 (`docs/level-framework.md`, Leash camera).

**Bubble shadow**:
A blob shadow drawn straight under each Bubble on the Planet surface, so the player can see where it is over the ground and line up a throw at it. There are no real-time light shadows in gameplay; they confuse alignment.

**Signature mechanic**:
The one system an Environment is built around (Grass: baseline rules, Earth: Relief, Wind: gusts and wind zones, Water: water zones and ice, Fire: hazards that hinder, Final: remixes). Each Environment except Grass and Final also adds one new Bubble behavior at its Level 1. Details: `docs/level-framework.md`.

**Level template**:
The 6-step ladder every Environment's Levels follow: Introduce, Practice, Twist, Remix, Pressure, Finale. The Environment's earned item is introduced, forced, at the Twist.

**Difficulty lever**:
A knob a Level designer turns to set difficulty: Bubble count and sizes, Bubble speed and bounce apex, Planet radius (small, medium, large), Relief, and Environment hazards, zones and mechanics. Loadout forcing and Par time are not difficulty levers.

**Hazard**:
An Environment obstacle or zone (gust, water zone, heat vent, lava crack). It only hinders (push, slow, block, redirect) and never costs a Life; only Bubbles do.

**Grip Boots**:
The Earth item (Boots slot): no slowdown on steep Relief, and the player runs faster. The only earned item in the Free levels.

**Dev overlay**:
A debug panel in Editor and Development builds only: FPS, tick counter, pop all, slow motion and level select. Toggle it with its Dev button or the backquote key. Never in a store build and never player-facing.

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

**Tick input**:
The player's input for one Simulation tick (`TickInput`): the move as a world-space direction whose length, 0 to 1, sets the walking speed, and whether the Fire button was pressed. The Game layer builds it from the Move stick, the Fire button and the Leash camera; the Simulation never reads devices.

**Level event**:
Something that happened during one tick of the Simulation, for VFX, audio and the HUD to react to: a Bubble popped, a Bubble split, the Level cleared (the last Bubble popped), the player hit (a Bubble touched the player and cost a Life), the Level failed (that hit cost the last Life), or the Rope fired. Views read a tick's events and never change gameplay state.
_Avoid_: callback, message

**Tangent frame**:
An object's up, forward and right on the Planet (`TangentFrame`). Up points away from the Planet's centre; travel along the surface rotates the whole frame along a great circle, so the facing is carried with it.

**Sharp turn**:
A change of walking direction of more than 20° in one tick. Turning is always instant, but a sharp turn multiplies the player's speed by the cosine of the turn, so a 90° turn or a reversal stops them before they speed up again (prototype #9).

**Move stick**:
The floating stick for walking: a touch (or mouse drag) that starts on the left half of the screen, measured from where it started. Up on the stick walks toward the top of the screen.

**Fire button**:
A touch (or mouse click) that starts on the right half of the screen; it fires the Rope. A press does nothing while two Ropes are out or within 0.25 s of the last shot (`docs/design/grass-levels.md`, The Rope).

**LevelDefinition**:
The data asset holding one Level's gameplay: Planet radius step, Relief features, Bubble spawns, Hazards, Fast-run target (which sets the Par time) and Loadout rules. Paired with the Level's scene, which holds only art (ADR 0005).

**Relief feature**:
One authored piece of Relief in a LevelDefinition: hill, ridge, valley or crater, with a blocking flag. The Planet's height is the sum of its features.

**Blocking Relief**:
Relief features with the blocking flag on. A wall to Bubbles (they turn back); the player still walks over it. The Rope stops on any ground, blocking or not (#163). Baked into its own material slot of the Planet mesh so it gets the blocking look. Non-blocking Relief only shapes the ground.

**Bubble kind**:
A family of Bubble behavior (baseline, Clay, Soap, Droplet, Ice Droplet, Ember, Cooled Ember...): a tuning asset plus optional behavior code in the Simulation. Each kind's rules are in the Bubble behavior catalog, `docs/design/bubbles.md`.

**Cooled Ember**:
The Bubble kind an Ember splits into: it looks dark and unlit and behaves like a baseline Bubble, never growing, so an Ember's split chain stays finite.

**Progress**:
What the save file keeps of the campaign: each cleared Level's best Stars, and the last Environment played. A Level is unlocked once the Level before it is cleared (Grass 1 always is), a worse replay never lowers its Stars, and the Star total is the sum of the best Stars (`ProgressService`).

**Planet map**:
The level select the game opens to: the six Environment Planets in a row and the shown Environment's six Level nodes. A node is Locked (grey, with a lock and no text), Open or Cleared (with its best Stars); the Star total shows at the top. It opens on the last Environment played; Back to map returns to it from a Level.

**Boot scene**:
The first scene loaded, which stays loaded and holds the shared services (save, progress, purchases, audio, scene loading). The Planet map and Level scenes load on top of it.

**Level validator**:
An automated check run on every LevelDefinition before push: finite Bubbles, spawns clear of the player, a player start and spawns clear of blocking Relief (no spawn turned back on its first tick; one trapped inside a blocking crater or valley is allowed), a still player untouched for 8 s, a winnable Loadout, a Par time, an Environment and Level number that no other Level shares, scene and asset paired.

**ADR**:
An architecture decision record in `docs/adr/`: one page for one hard-to-reverse technical choice. Written by the Technical Director.

**Gate**:
The local `pre-push` hook that compiles the project and runs the `PrePush` EditMode tests (Level validator included) in Unity batchmode. Docs-only pushes skip it. Details: `docs/agents/workflow.md` (decided in #15).

**Definition of done**:
The checklist every Ticket's PR meets before the Client merges it: acceptance criteria shown, Gate passed, docs and glossary updated, Assumptions and follow-ups listed, write paths respected, Handoff posted.

**QA verification**:
The QA Engineer's check of a merged code, asset or scene Ticket against its acceptance criteria, posted as a comment on the issue. Failures become new `bug` issues; QA then closes the Ticket.
