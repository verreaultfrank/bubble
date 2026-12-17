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

Every Grass Bubble is the baseline Bubble kind. Its sizes, radius, apex, pops to clear, speed steps, spawn, split and overlap rules, and how apex is measured over Relief are in the Bubble behavior catalog, `docs/design/bubbles.md` (sections 1 and 3). Grass uses only the **Slow** and **Normal** speed steps, never Fast.

### Player and default Loadout

- Player top speed 7 m/s. The default Weapon is the Rope (next section).
- **Winnable:** every Grass Bubble comes back to the ground at least every 2.14 s (a Giant's bounce), so its lowest point passes through the Rope's arc on every bounce; the player walks to put it 4 to 10 m ahead, where the arc is 2.2 to 5.8 m high on every Planet step, and fires. The player (7 m/s) outruns every Bubble, including split children, which can reach 4.5 m/s (`docs/design/bubbles.md`, 1.5.2). Every Grass Level is therefore winnable with the default Loadout.
- **Loadout rules for all six Levels:** no item forced, none locked, none introduced. The Level is winnable with the Rope alone; no Level relies on the default Boots or the default Skill (#59).

### The Rope (default Weapon)

Rewritten in #163; it replaces the Rope of prototype #9 (14 m long, 30 m/s, Aim angle 80°, a straight line). The Client: "The grapplin is shooting too fast and to much a straight angle it should be more at 45 degree so that the player can shoot bubble far from him, we should see the grapplin make an arc toward the ground in the direction the player shooted. Also the rope should not make a straight line it should zigzag with some randomness and if a bubble hit the rope not just the tip of it it would explode."

The Rope is a thrown line: its **tip** flies like a thrown ball, and the **trail** behind it, from the fire point to the tip, is the Rope.

| Number | Value | Was |
|---|---|---|
| Fire point | 1.2 m above the player's feet, where the player stands when they fire | same |
| Aim angle | 45° above the horizon, toward the player's facing | 80° |
| Launch speed | 17 m/s | 30 m/s (constant growth) |
| Rope gravity | 22 m/s², toward the Planet's centre, on the tip only | none |
| Max length | 22 m along the trail | 14 m |
| Hit radius | 0.15 m around the smooth arc | 0 |

#### Flight

- Each tick (60 Hz) the tip's velocity gains the Rope gravity toward the Planet's centre, then the tip moves by its new velocity (semi-implicit Euler). The trail is the line through every tip position since the shot, starting at the fire point.
- **The trail stays where it is drawn.** The fire point does not follow the player: the player can walk on while the Rope flies, as before.
- On flat ground of each Planet step (numbers from a 60 Hz run of this rule):

| Planet | Lands at (along the surface) | Flight | Highest point above the ground | Trail length | Arc height 2 / 4 / 6 / 8 / 10 / 12 m ahead |
|---|---|---|---|---|---|
| Small (12 m) | 12.3 m | 96 ticks (1.60 s) | 5.9 m | 19.7 m | 3.5 / 5.4 / 5.8 / 4.5 / 2.2 / 0.1 m |
| Medium (20 m) | 13.6 m | 89 ticks (1.48 s) | 5.4 m | 19.2 m | 3.3 / 4.8 / 5.4 / 4.8 / 3.5 / 1.5 m |
| Large (30 m) | 14.1 m | 84 ticks (1.40 s) | 5.1 m | 18.6 m | 3.2 / 4.5 / 5.1 / 4.7 / 3.7 / 1.9 m |

- The tip moves 12 to 13 m/s along the surface for its whole flight (the speed the impact split reads, `docs/design/bubbles.md`, 1.5.2).
- **Why these numbers:** 45° is the Client's angle and gives the longest throw. 17 m/s and 22 m/s² put the landing point 12 to 14 m ahead, about the old Rope's length, but now in front of the player instead of over their head, and the flight lasts about 1.5 s, slow enough to watch the arc. The old Rope reached its end in 0.47 s. A lower gravity would make the arc taller and slower; a higher one would make it flat and short.

#### Retracting

The Rope retracts on the first tick that one of these happens:

1. **A Bubble touches it** (Hits, below). That Bubble pops.
2. **The tip reaches the ground:** its height above the surface under it, Relief included, is 0 or less. Any Relief stops it, blocking or not, so a hill between the player and a Bubble shortens the shot; the player walks round or onto it.
3. **The trail reaches 22 m.** On flat ground every Planet's Rope lands first (trail 18.6 to 19.7 m); the cap only ends a shot fired from a hilltop down into a valley.

- A retracted Rope is gone on that tick and touches nothing more. The view may reel it in over 0.15 s, drawn only.
- One Rope at a time, as before: Fire pressed while a Rope is out does nothing. The next press after it retracts fires a new one.
- If the tip reaches the ground and a Bubble touches the trail on the same tick, the Bubble pops only if its touch is nearer the fire point, along the trail, than the ground point.
- Blocking Relief no longer differs from other ground for the Rope; it still turns Bubbles back (`docs/design/bubbles.md`, 1.7).

#### Hits

- A Bubble pops when its sphere comes within the hit radius, 0.15 m, of any point of the trail, from the fire point to the tip. Not only the tip: a Bubble that rolls or falls into Rope lying in its way pops too.
- Every Bubble is tested against the whole trail on every tick, because Bubbles keep moving into Rope already drawn.
- Two Bubbles on the same tick: the one whose touch is nearer the fire point, along the trail, pops (`docs/design/bubbles.md`, 1.5).
- **The hit uses the smooth arc, not the zigzag.** The 0.15 m hit radius equals the zigzag's largest offset, so whatever the player sees touching the drawn Rope pops, and a near miss by less than a zigzag also pops. **Why:** the Simulation never reads the view, and the same shot pops the same Bubble on every device; a hit test on the drawn zigzag would tie gameplay to art. A slightly generous Rope suits 6-8 year olds.

#### Look: the zigzag

- The drawn Rope is a zigzag around the smooth arc: a point every **0.5 m** along the trail from the fire point, each moved off the arc, square to it, by **0.05 to 0.15 m**, in a direction around the arc chosen at random. The fire point and the tip are not moved.
- **Seeded:** the random offsets come from a seed made from the Level number and the tick the Rope was fired, so the same shot always draws the same zigzag. The zigzag is drawn only; it never changes gameplay.
- Each point keeps its offset while the Rope is out, so the Rope does not flicker. New points appear as the tip passes them.
- **Checks:**
  - A Rope fired on flat ground of the Large Planet lands 14.1 m ahead (±0.3 m) after 84 ticks (±2).
  - A Bubble that rolls into the middle of a Rope still flying pops, and the Rope retracts.
  - A Rope fired at a hill 8 m ahead stops on the hill's slope.
  - Two shots fired on the same tick of two runs draw the same zigzag; the zigzag never moves more than 0.15 m from the arc.

### Relief in Grass: the Relief ramp

Rewritten in #163. The Client: "There is no actual hills on any grass level, they should all have some sort of topology like from the relief test except for level 1 and it should be more and more accentuated as the levels goes on". Before #163 only Grass 2 and 4 had Relief: two or three 1.0 m hills, 6 m across their footprint radius, a few small bumps on a big Planet.

- **Grass 1 stays flat.** It is the Introduce Level: nothing distracts from move and fire.
- **Grass 2 to 6 roll all over,** like `Assets/Levels/Test/ReliefTest.unity`: several broad hills, ridges and valleys spread around the whole Planet, overlapping in places, so the ground is never one flat sphere. Each Level is higher, steeper and more covered than the one before. Every Level's features are listed in its section.
- **The ramp:**

| Level | Planet | Features | Highest hill / deepest valley | Steepest slope | Ground covered | ReliefTest for reference |
|---|---|---|---|---|---|---|
| Grass 1 | Large | none | flat | 0° | 0 % | |
| Grass 2 | Large | 8 | 0.8 m / 0.5 m | 7.3° (limit 8°) | 25 % | Large, 8 features, 0.6 m / 0.5 m, 9.7°, 19 % |
| Grass 3 | Small | 4 | 1.0 m / 0.8 m | 10.8° (limit 11°) | 39 % | |
| Grass 4 | Medium | 6 | 1.5 m / 1.0 m | 13.8° (limit 14°) | 38 % | |
| Grass 5 | Medium | 6 | 2.0 m / 1.2 m | 16.6° (limit 17°) | 36 % | |
| Grass 6 | Medium | 6 | 2.5 m / 1.8 m | 19.7° (limit 20°) | 53 % | |

  "Ground covered" is the share of the Planet's surface raised or sunk by more than 0.05 m. Heights and slopes are of the summed Relief, overlaps included, from a sample of the whole sphere. A change to a Level's Relief must keep its height and slope limits: highest hill 0.8 / 1.0 / 1.5 / 2.0 / 2.5 m and steepest slope 8 / 11 / 14 / 17 / 20° for Grass 2 to 6.
- **Shapes:** hills, ridges and valleys, with the feature fields of the `LevelDefinition` (shape, arc, bearing, heading, length, radius or half-width, height or depth; ADR 0005). Every feature falls to 0 with the (1 − t²)³ profile, whose steepest slope is atan(1.72 x height / radius).
- **Blocking: none in Grass.** Every Grass feature has `blocking` off. **Why:** blocking ridges and trapping valleys are Earth's Signature mechanic (`docs/level-framework.md`), taught from Earth 1. And a blocking ridge Grass-sized (2.5 m at most) would turn a Bubble back only when it happened to land against it, low in its bounce, which reads as random. ReliefTest's blocking ridge and crater are an Earth preview, not a Grass rule. Since #163 the Rope stops on any ground, so blocking would change nothing for the Rope either.
- **The player start is flat:** no feature reaches within 5 m of it, so the player starts on level ground and the first shot is never cut short. The validator's rule (no player start on blocking Relief) still holds trivially.
- **Gameplay of Relief in Grass:**
  - Bubbles land on the slopes, and their apex follows the ground they landed on (`docs/design/bubbles.md`, 1.2): a Bubble that lands on a 2.5 m hilltop bounces 2.5 m higher than on the flat.
  - The Rope stops on any ground, so a hill between the player and a Bubble shortens a shot; from a hilltop the player throws further. That is the difficulty Relief adds in Grass: choosing where to stand.
  - Walking up or down a slope never slows the player in Grass. If the item catalogue (#59) adds a slope penalty, it starts above 20°, the steepest Grass slope.
  - At most 2.5 m high, no hill hides a Bubble or the player from the Leash camera (28 m or more above the surface).
  - Hills never change a Bubble's great circle or its speed along the surface, so the "standing still" checks of each Level hold with the Relief as they did on the flat.

### Positions

No latitude or longitude. Everything is placed from the **player start** and the player's **start facing**:

- **Arc:** the angle at the Planet's centre between the player start and the object (0° is the start, 180° is the far side).
- **Bearing:** the compass direction from the player start, seen from above: 0° is the start facing (ahead), 90° right, 180° behind, 270° left.
- **Heading** (Bubbles only): the Bubble's first travel direction at its spawn, measured from the direction pointing away from the player start: 0° away, 90° to the right (clockwise seen from above), 180° straight toward the start, 270° to the left. A heading of 90° or 270° is **crosswise**: that Bubble never comes closer to the start than its spawn arc. Since #163 its splits fan off its line (`docs/design/bubbles.md`, 1.5.3), so they can come closer.

The Leash camera starts centred on the player, looking along the start facing.

### Par time and fast-run target

- **Fast-run target:** the time a practised player takes to clear the Level with the default Loadout, playing for speed. It rises across the ladder from 20 s to 60 s, inside the 30 s to 2 min range for the whole game.
- **Par time** = fast-run target x 1.5, rounded up to the next 5 s. It only decides the third Star and never causes failure.

### Safety rules for every Grass Level

- Every spawn is at least 45° of arc from the player start (at least 9.4 m on a Small Planet).
- If the player never moves, no Bubble touches the player in the first 8 s.
- No Relief feature reaches within 5 m of the player start. Features may overlap each other (their heights add), within the Level's height and slope limits (Relief ramp).
- Kept from #47 and restated for the doubled radii and the Relief ramp: standing still, no Bubble touches the player in 60 s in Grass 1, 2, 4 and 6; in Grass 3 and 5 the first touch comes 8.5 to 12 s after the start (it was 9 to 12 s; the bigger radius brings it up to 0.25 s sooner).

## Summary

| Level | Slot | Planet | Relief | Bubbles at start | Speed | Pops | Fast-run target | Par time |
|---|---|---|---|---|---|---|---|---|
| Grass 1 | Introduce | Large | Flat | 1 x size 2 | Slow | 3 | 20 s | 30 s |
| Grass 2 | Practice | Large | Rolling, up to 0.8 m | 2 x size 2 | Slow | 6 | 25 s | 40 s |
| Grass 3 | Twist | Small | Rolling, up to 1.0 m | 2 x size 2 | Normal | 6 | 30 s | 45 s |
| Grass 4 | Remix | Medium | Hilly, up to 1.5 m | size 3, size 2, size 1 | Normal | 11 | 40 s | 60 s |
| Grass 5 | Pressure | Medium | Hilly, up to 2.0 m | 4 x size 2 | Normal | 12 | 45 s | 70 s |
| Grass 6 | Finale | Medium | Steep hills, up to 2.5 m | 1 x size 4 | Normal | 15 | 60 s | 90 s |

Difficulty rises through the ladder: pops 3, 6, 6, 11, 12, 15; most Bubbles alive at once 2, 4, 4, 7, 8, 8; speed slow, then normal from Grass 3; Relief flat, then higher and steeper each Level. Grass 6 is the Grass peak: the biggest Bubble, the most pops, the full split chain and the steepest Relief.

The Fast-run targets are kept from #47. The arcing Rope takes longer per shot (about 1.5 s instead of 0.5 s) but reaches 12 to 14 m ahead and hits twice-as-big Bubbles anywhere along its length; the two roughly cancel. They are still untimed (#124).

## Grass 1: Introduce

**Framework row:** One medium Bubble on a large flat Planet; slow, starting far from the player. Practically unfailable. Teaches: move and fire.

- **Planet:** Large (30 m). **Relief:** none (flat).
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (31 m) | 0° | 90° (crosswise) | Slow |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 3. **Fast-run target:** 20 s. **Par time:** 30 s.
- **What the player sees:** one Bubble far ahead, rolling slowly across the view from left to right. The player walks toward it and throws the Rope in an arc in front of them. Its splits fan out ahead of it. Nothing ever comes at the player unless they walk into its path.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit, and Bubble A never comes closer than 60° of arc (31 m).
  - The only way to lose a Life is to walk into a Bubble.
  - A practised run clears in 20 s or less.

## Grass 2: Practice

**Framework row:** Two Bubbles, gently rolling Relief. Teaches: line up on a Bubble using its Bubble shadow (since #163 the player throws the Rope from a few metres away rather than from under it).

- **Planet:** Large (30 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 35° (18 m) | 0° | | | 10 m | 0.6 m |
| H2 | Hill | 60° (31 m) | 315° | | | 12 m | 0.8 m |
| H3 | Hill | 60° (31 m) | 45° | | | 12 m | 0.8 m |
| R1 | Ridge | 95° (50 m) | 180° | 90° | 30 m | 8 m | 0.6 m |
| V1 | Valley | 110° (58 m) | 90° | 0° | 25 m | 9 m | 0.5 m |
| V2 | Valley | 110° (58 m) | 270° | 0° | 25 m | 9 m | 0.5 m |
| H4 | Hill | 150° (79 m) | 0° | | | 14 m | 0.7 m |
| H5 | Hill | 150° (79 m) | 180° | | | 14 m | 0.7 m |

  Gentle and rolling, a little more than ReliefTest: highest 0.8 m, steepest 7.3°, 25 % of the ground. H1 overlaps H2 and H3 at their feet. Nearest to the start: H1's foot, 8.3 m ahead.

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (31 m) | 315° | 270° (crosswise) | Slow |
| B | 2 | 60° (31 m) | 45° | 90° (crosswise) | Slow |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 6. **Fast-run target:** 25 s. **Par time:** 40 s.
- **What the player sees:** two Bubbles ahead, one to each side, drifting apart, each starting over a hilltop so its Bubble shadow sits on the slope. The ground rolls gently everywhere. The player crosses H1 on the way, and the shadows ride up and over the hills and dips as Bubbles roll.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; neither Bubble comes closer than 60° of arc (31 m).
  - Each Bubble's first landing is on its hill (H2 for A, H3 for B), and its next bounce peaks at the size-2 apex (5.0 m) above the hill surface where it landed (the hilltop is 0.8 m high).
  - Walking over every hill never slows the player.
  - A practised run clears in 25 s or less.

## Grass 3: Twist

**Framework row:** Small Planet: Bubbles come round fast. Teaches: the Planet wraps around; watch behind you.

- **Planet:** Small (12 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 70° (14.7 m) | 90° | | | 9 m | 1.0 m |
| H2 | Hill | 70° (14.7 m) | 270° | | | 9 m | 1.0 m |
| V1 | Valley | 115° (24 m) | 180° | 0° | 10 m | 8 m | 0.8 m |
| H3 | Hill | 150° (31 m) | 0° | | | 9 m | 0.9 m |

  Highest 1.0 m, steepest 10.8°, 39 % of the ground (a small Planet fills up fast). Nearest to the start: H1 and H2, 5.7 m to each side. Bubble B starts in valley V1, 0.6 m down, and rolls up out of it toward the player.

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (12.6 m) | 0° | 90° (crosswise) | Normal |
| B | 2 | 150° (31 m) | 180° | 180° (toward the start) | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 6. **Fast-run target:** 30 s. **Par time:** 45 s.
- **What the player sees:** Bubble A in view ahead, crossing. Bubble B starts on the far side behind the player, off screen, so the edge arrow points behind; it comes over the horizon toward the player's back. At normal speed a Bubble laps the Small Planet in about 24 s, so splits that fly away come back round from the other side.
- **Checks:**
  - Standing still at the start, the player is first touched by Bubble B 8.5 to 12 s after the Level starts (31 m at 3.2 m/s, less the 1.9 m touch distance of a doubled Medium, plus or minus the bounce timing); Bubble A never comes closer than 60° of arc.
  - Any unpopped Bubble returns to its spawn point about 24 s later.
  - A practised run clears in 30 s or less.

## Grass 4: Remix

**Framework row:** Mixed starting sizes. Teaches: choose which Bubble to pop first. As the Remix, it combines the Grass basics: hills and shadows from Grass 2, a Bubble that passes close from Grass 3.

- **Planet:** Medium (20 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 45° (16 m) | 60° | | | 10.5 m | 1.5 m |
| H2 | Hill | 45° (16 m) | 300° | | | 10.5 m | 1.5 m |
| R1 | Ridge | 95° (33 m) | 0° | 90° | 30 m | 6 m | 0.8 m |
| V1 | Valley | 100° (35 m) | 180° | 90° | 30 m | 8 m | 1.0 m |
| H3 | Hill | 150° (52 m) | 90° | | | 12 m | 1.2 m |
| H4 | Hill | 150° (52 m) | 270° | | | 12 m | 1.2 m |

  Highest 1.5 m, steepest 13.8°, 38 % of the ground. H3 and H4 meet at their feet on the far side. Nearest to the start: H1 and H2, 5.2 m away, ahead-right and ahead-left.

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 3 | 70° (24 m) | 0° | 90° (crosswise) | Normal |
| B | 2 | 70° (24 m) | 120° | 160° | Normal |
| C | 1 | 45° (16 m) | 240° | 90° (crosswise) | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 11. **Fast-run target:** 40 s. **Par time:** 60 s.
- **What the player sees:** three Bubbles of three sizes around the start, over hilly ground: a large one far ahead, a medium one behind and to the right that will swing past close by, and a small one, one Rope away from gone, behind on the left. The two hills ahead are tall enough to catch a Rope thrown at their slope. Popping the large one first fills the Planet with four more Bubbles; clearing the small and medium ones first keeps it calm. Both orders are winnable.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; Bubble B passes about 6.5 m (19° of arc) from the start, A and C never come closer than their spawn arc.
  - Bubble C clears with one pop.
  - A practised run clears in 40 s or less.

## Grass 5: Pressure

**Framework row:** Several Bubbles at once, medium Planet. Teaches: manage many Bubbles.

- **Planet:** Medium (20 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 50° (17 m) | 0° | | | 11.5 m | 2.0 m |
| H2 | Hill | 50° (17 m) | 180° | | | 11.5 m | 2.0 m |
| R1 | Ridge | 60° (21 m) | 90° | 0° | 16 m | 7 m | 1.2 m |
| V1 | Valley | 60° (21 m) | 270° | 0° | 16 m | 7 m | 1.2 m |
| H3 | Hill | 130° (45 m) | 315° | | | 12 m | 1.8 m |
| H4 | Hill | 140° (49 m) | 135° | | | 13 m | 2.0 m |

  Highest 2.0 m, steepest 16.6°, 36 % of the ground. The start sits in a cross of Relief, a tall hill ahead and behind, a ridge to the right and a valley to the left, each 5.9 to 6.0 m from the start. The Bubble spawns are on flat ground between them. A hill ahead and behind means the player must step off the start to throw at a Bubble beyond them.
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
  - Standing still at the start, the player is first touched by Bubble D 8.5 to 12 s after the Level starts; Bubble B passes about 9 m (26° of arc) from the start.
  - A practised run clears in 45 s or less.

## Grass 6: Finale

**Framework row:** One giant (size 4) Bubble that floods the Planet with splits. Teaches: the full split chain.

- **Planet:** Medium (20 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 50° (17 m) | 90° | | | 12 m | 2.5 m |
| H2 | Hill | 50° (17 m) | 270° | | | 12 m | 2.5 m |
| R1 | Ridge | 100° (35 m) | 180° | 90° | 35 m | 8 m | 1.6 m |
| V1 | Valley | 125° (44 m) | 0° | 90° | 30 m | 9 m | 1.8 m |
| H3 | Hill | 150° (52 m) | 120° | | | 14 m | 2.5 m |
| H4 | Hill | 150° (52 m) | 240° | | | 14 m | 2.5 m |

  The Grass peak: highest 2.5 m, deepest 1.8 m, steepest 19.7°, 53 % of the ground. H3, H4, R1 and V1 run together on the far side into one rough band. Nearest to the start: H1 and H2, 5.5 m to each side. The Giant starts on flat ground between V1 and the start, so its first bounces read clearly.
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 4 | 90° (31 m) | 0° | 150° | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 15 (1 Giant, 2 Large, 4 Medium, 8 Small). **Fast-run target:** 60 s. **Par time:** 90 s.
- **What the player sees:** one Giant Bubble ahead, crossing the view on a line that passes close to the start, over the steepest hills in Grass. Each pop fans two smaller Bubbles out ahead of the one popped, until up to 8 Small Bubbles roam the Planet over hills and through valleys.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; the Giant passes about 10.5 m (30° of arc) from the start, and with its 3.6 m touch distance stays 6.9 m clear.
  - The full chain needs exactly 15 pops; the remaining-Bubbles counter reaches 0 only after the 8th Small Bubble.
  - A practised run clears in 60 s or less.

## How QA checks the whole ladder

- Each Level's `LevelDefinition` (#48, Relief from #167) matches its section here: Planet step, Relief features, spawns (size, arc, bearing, heading, speed) and Par time.
- Each Level's Relief keeps its height and slope limits (Relief ramp).
- Every Level passes the Level validator.
- The **Checks** lines above hold in the Editor with the dev overlay (tick counter for timings).
- Fast-run targets: if two of three practised runs miss a target by more than 25 %, the Par time is retuned in #48 and this doc is updated in the same PR.

## Level data

Each Level is `Assets/Levels/Grass/Grass<n>.asset` (its `LevelDefinition`, Environment Grass, Level number n) with its scene `Grass<n>.unity` beside it, built in #48. Since #163, Grass 2 to 6 have Relief, so their scenes use a baked `Grass<n>_Planet.asset` (built in #167, which also moves the scene dressing onto the new ground); flat Grass 1 uses Unity's sphere. The Fast-run targets above are the stored values; no practised runs have been timed yet, so they are untuned (#124 holds the timed runs).
