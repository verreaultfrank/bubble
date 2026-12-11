# Bubbling Bubble: Grass Level specs 1-6

Written for Ticket #47. The Game Designer owns this doc. Each section below is one Grass Level, built against its approved row in `docs/level-framework.md` (The 36 Levels) and the Level template. The Gameplay Programmer turns each section into a `LevelDefinition` in #48 (ADR 0005); QA checks play against the **Checks** lines.

Grass is the baseline Environment: no new Bubble kind, no Hazards, no earned item. Every Level uses the default Loadout and only these Difficulty levers: Bubble count and starting sizes, Bubble speed, Planet radius step and Relief. Bounce apex is not turned in Grass; every Bubble uses the baseline apex for its size.

## Numbers the Grass Levels are tuned against

These come from prototype #9 (`prototype/9-planet-feel`, `PlanetFeel.cs`), the only played tuning so far. Distances are in metres (Unity units), times in seconds. #48 may retune them from real runs; if it does, it changes this doc in the same PR.

### Planet radius steps

| Step | Radius | Circumference | 1° of arc |
|---|---|---|---|
| Small | 12 m | 75 m | 0.21 m |
| Medium | 20 m | 126 m | 0.35 m |
| Large | 30 m | 188 m | 0.52 m |

### Baseline Bubble

| Bubble size | Name | Radius | Apex | Pops to clear |
|---|---|---|---|---|
| 1 | Small | 0.45 m | 3.5 m | 1 |
| 2 | Medium | 0.75 m | 5.0 m | 3 |
| 3 | Large | 1.15 m | 6.5 m | 7 |
| 4 | Giant | 1.6 m | 8.0 m | 15 |

- **Apex** is the height of the Bubble's lowest point at the top of its bounce, measured above the surface under the Bubble when it last landed. It is the same for every bounce of that size (bounce gravity 14 m/s², so a size-2 bounce lasts about 1.7 s).
- **Travel speed** has two steps in Grass: **slow 1.9 m/s** and **normal 3.2 m/s**, along a great circle. A Bubble keeps its speed and its great circle until it is popped.
- **Split:** a popped Bubble of size 2 to 4 becomes two Bubbles one size smaller at the same spot. They travel along the parent's great circle, one forward and one backward, at the parent's speed, hop up briefly and then bounce at their own apex. A popped size-1 Bubble vanishes.
- Bubbles pass through each other; they never collide with one another.
- **Spawn:** every Bubble starts the Level at its apex, falling, with no vertical speed.

### Player and default Loadout

- Player top speed 7 m/s; Rope (default Weapon) 14 m long, 30 m/s, fired at the Aim angle from 1.2 m above the player's feet. It reaches about 15 m above the ground the player stands on.
- The highest point any Grass Bubble reaches is the top of a Giant at apex: 8.0 + 3.2 = 11.2 m above its ground. The Rope reaches every Bubble in every Grass Level, and the player (7 m/s) outruns every Bubble (at most 3.2 m/s). Every Grass Level is therefore winnable with the default Loadout.
- **Loadout rules for all six Levels:** no item forced, none locked, none introduced. The Level is winnable with the Rope alone; no Level relies on the default Boots or the default Skill (#59).

### Relief in Grass

- Grass uses only **hills**, all with `blocking` off. The player walks over them, Bubbles land on them and the Rope passes over them.
- A hill is given by its centre (see Positions), its **footprint radius** (the distance along the surface from its centre to where it meets the flat ground) and its **height** at the centre, falling smoothly to 0 at the footprint edge.
- Grass hills are 1.0 m high with a footprint radius of 6 m, so no slope is steeper than 15°. They never slow the player and never hide a Bubble or the player from the Leash camera.
- Because apex is measured from the ground under the Bubble, a Bubble landing on a hilltop bounces 1.0 m higher than on the flat. The player standing on the same hilltop is raised by the same 1.0 m, so Rope reach is unchanged.

### Positions

No latitude or longitude. Everything is placed from the **player start** and the player's **start facing**:

- **Arc:** the angle at the Planet's centre between the player start and the object (0° is the start, 180° is the far side).
- **Bearing:** the compass direction from the player start, seen from above: 0° is the start facing (ahead), 90° right, 180° behind, 270° left.
- **Heading** (Bubbles only): the Bubble's first travel direction at its spawn, measured from the direction pointing away from the player start: 0° away, 90° to the right (clockwise seen from above), 180° straight toward the start, 270° to the left. A heading of 90° or 270° is **crosswise**: that Bubble, and its splits, never come closer to the start than its spawn arc.

The Leash camera starts centred on the player, looking along the start facing.

### Par time and fast-run target

- **Fast-run target:** the time a practised player takes to clear the Level with the default Loadout, playing for speed. It rises across the ladder from 20 s to 60 s, inside the 30 s to 2 min range for the whole game.
- **Par time** = fast-run target x 1.5, rounded up to the next 5 s. It only decides the third Star and never causes failure.

### Safety rules for every Grass Level

- Every spawn is at least 45° of arc from the player start (at least 9.4 m on a Small Planet).
- If the player never moves, no Bubble touches the player in the first 8 s.
- No hill's footprint covers the player start or another hill.

## Summary

| Level | Slot | Planet | Relief | Bubbles at start | Speed | Pops | Fast-run target | Par time |
|---|---|---|---|---|---|---|---|---|
| Grass 1 | Introduce | Large | Flat | 1 x size 2 | Slow | 3 | 20 s | 30 s |
| Grass 2 | Practice | Large | 3 hills | 2 x size 2 | Slow | 6 | 25 s | 40 s |
| Grass 3 | Twist | Small | Flat | 2 x size 2 | Normal | 6 | 30 s | 45 s |
| Grass 4 | Remix | Medium | 2 hills | size 3, size 2, size 1 | Normal | 11 | 40 s | 60 s |
| Grass 5 | Pressure | Medium | Flat | 4 x size 2 | Normal | 12 | 45 s | 70 s |
| Grass 6 | Finale | Medium | Flat | 1 x size 4 | Normal | 15 | 60 s | 90 s |

Difficulty rises through the ladder: pops 3, 6, 6, 11, 12, 15; most Bubbles alive at once 2, 4, 4, 7, 8, 8; speed slow, then normal from Grass 3. Grass 6 is the Grass peak: the biggest Bubble, the most pops and the full split chain.

## Grass 1: Introduce

**Framework row:** One medium Bubble on a large flat Planet; slow, starting far from the player. Practically unfailable. Teaches: move and fire.

- **Planet:** Large (30 m). **Relief:** none (flat).
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (31 m) | 0° | 90° (crosswise) | Slow |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 3. **Fast-run target:** 20 s. **Par time:** 30 s.
- **What the player sees:** one Bubble far ahead, rolling slowly across the view from left to right. Its splits fly apart along the same line. Nothing ever comes at the player.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit, and Bubble A never comes closer than 60° of arc (31 m).
  - The only way to lose a Life is to walk into a Bubble.
  - A practised run clears in 20 s or less.

## Grass 2: Practice

**Framework row:** Two Bubbles, gentle hills. Teaches: line up under a Bubble using its Bubble shadow.

- **Planet:** Large (30 m).
- **Relief** (all `blocking` off):

| Hill | Arc | Bearing | Footprint radius | Height |
|---|---|---|---|---|
| H1 | 35° (18 m) | 0° | 6 m | 1.0 m |
| H2 | 60° (31 m) | 315° | 6 m | 1.0 m |
| H3 | 60° (31 m) | 45° | 6 m | 1.0 m |

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (31 m) | 315° | 270° (crosswise) | Slow |
| B | 2 | 60° (31 m) | 45° | 90° (crosswise) | Slow |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 6. **Fast-run target:** 25 s. **Par time:** 40 s.
- **What the player sees:** two Bubbles ahead, one to each side, drifting apart, each starting over a hill so its Bubble shadow sits on the slope. The player crosses H1 on the way, and the shadow rides up and over hills as Bubbles roll.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; neither Bubble comes closer than 60° of arc (31 m).
  - Each Bubble's first landing is on its hill (H2 for A, H3 for B), and its next bounce peaks at the size-2 apex (5.0 m) above the hill surface where it landed.
  - Walking over every hill never slows the player.
  - A practised run clears in 25 s or less.

## Grass 3: Twist

**Framework row:** Small Planet: Bubbles come round fast. Teaches: the Planet wraps around; watch behind you.

- **Planet:** Small (12 m). **Relief:** none (flat).
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (12.6 m) | 0° | 90° (crosswise) | Normal |
| B | 2 | 150° (31 m) | 180° | 180° (toward the start) | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 6. **Fast-run target:** 30 s. **Par time:** 45 s.
- **What the player sees:** Bubble A in view ahead, crossing. Bubble B starts on the far side behind the player, off screen, so the edge arrow points behind; it comes over the horizon toward the player's back. At normal speed a Bubble laps the Small Planet in about 24 s, so splits that fly away come back round from the other side.
- **Checks:**
  - Standing still at the start, the player is first touched by Bubble B 9 to 12 s after the Level starts (31 m at 3.2 m/s, plus or minus the bounce timing); Bubble A never comes closer than 60° of arc.
  - Any unpopped Bubble returns to its spawn point about 24 s later.
  - A practised run clears in 30 s or less.

## Grass 4: Remix

**Framework row:** Mixed starting sizes. Teaches: choose which Bubble to pop first. As the Remix, it combines the Grass basics: hills and shadows from Grass 2, a Bubble that passes close from Grass 3.

- **Planet:** Medium (20 m).
- **Relief** (all `blocking` off):

| Hill | Arc | Bearing | Footprint radius | Height |
|---|---|---|---|---|
| H1 | 40° (14 m) | 60° | 6 m | 1.0 m |
| H2 | 40° (14 m) | 300° | 6 m | 1.0 m |

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 3 | 70° (24 m) | 0° | 90° (crosswise) | Normal |
| B | 2 | 70° (24 m) | 120° | 160° | Normal |
| C | 1 | 45° (16 m) | 240° | 90° (crosswise) | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 11. **Fast-run target:** 40 s. **Par time:** 60 s.
- **What the player sees:** three Bubbles of three sizes around the start: a large one far ahead, a medium one behind and to the right that will swing past close by, and a small one, one Rope away from gone, behind on the left. Popping the large one first fills the Planet with four more Bubbles; clearing the small and medium ones first keeps it calm. Both orders are winnable.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; Bubble B and its splits pass about 6.5 m (19° of arc) from the start, A and C never come closer than their spawn arc.
  - Bubble C clears with one pop.
  - A practised run clears in 40 s or less.

## Grass 5: Pressure

**Framework row:** Several Bubbles at once, medium Planet. Teaches: manage many Bubbles.

- **Planet:** Medium (20 m). **Relief:** none (flat), so nothing distracts from tracking Bubbles.
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (21 m) | 45° | 90° (crosswise) | Normal |
| B | 2 | 60° (21 m) | 135° | 150° | Normal |
| C | 2 | 60° (21 m) | 225° | 90° (crosswise) | Normal |
| D | 2 | 90° (31 m) | 315° | 180° (toward the start) | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 12. **Fast-run target:** 45 s. **Par time:** 70 s.
- **What the player sees:** four Bubbles around the start, one in each quarter. One (D) comes straight at the player from ahead-left, another (B) swings past close behind. Up to 8 Bubbles can be alive at once.
- **Checks:**
  - Standing still at the start, the player is first touched by Bubble D 9 to 12 s after the Level starts; Bubble B passes about 9 m (26° of arc) from the start.
  - A practised run clears in 45 s or less.

## Grass 6: Finale

**Framework row:** One giant (size 4) Bubble that floods the Planet with splits. Teaches: the full split chain.

- **Planet:** Medium (20 m). **Relief:** none (flat), so the whole split chain is readable.
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 4 | 90° (31 m) | 0° | 150° | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 15 (1 Giant, 2 Large, 4 Medium, 8 Small). **Fast-run target:** 60 s. **Par time:** 90 s.
- **What the player sees:** one Giant Bubble ahead, crossing the view on a line that passes close to the start. Each pop sends two smaller Bubbles flying apart along that same line, until up to 8 Small Bubbles ring the Planet.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; the Giant and its splits pass about 10.5 m (30° of arc) from the start.
  - The full chain needs exactly 15 pops; the remaining-Bubbles counter reaches 0 only after the 8th Small Bubble.
  - A practised run clears in 60 s or less.

## How QA checks the whole ladder

- Each Level's `LevelDefinition` (#48) matches its section here: Planet step, hills, spawns (size, arc, bearing, heading, speed) and Par time.
- Every Level passes the Level validator.
- The **Checks** lines above hold in the Editor with the dev overlay (tick counter for timings).
- Fast-run targets: if two of three practised runs miss a target by more than 25 %, the Par time is retuned in #48 and this doc is updated in the same PR.
