# Bubbling Bubble: Grass Level specs 1-6

Written for Ticket #47. The Game Designer owns this doc. Each section below is one Grass Level, built against its approved row in `docs/level-framework.md` (The 36 Levels) and the Level template. The Gameplay Programmer turns each section into a `LevelDefinition` in #48 (ADR 0005); QA checks play against the **Checks** lines.

Grass is the baseline Environment: no new Bubble kind, no Hazards, no earned item. Every Level uses the default Loadout and only these Difficulty levers: Bubble count and starting sizes, Bubble speed, Planet radius step and Relief. Bounce apex is not turned in Grass; every Bubble uses the baseline apex for its size.

## Numbers the Grass Levels are tuned against

These come from prototype #9 (`prototype/9-planet-feel`, `PlanetFeel.cs`), the only played tuning so far. Distances are in metres (Unity units), times in seconds. #48 may retune them from real runs; if it does, it changes this doc in the same PR.

### Planet radius steps

Halved in #183. The Client, after the #163 changes: "Again diminish the world size by half for each level".

| Step | Radius | Circumference | 1° of arc | Was (before #183) | Biggest starting Bubble (Planet fit) |
|---|---|---|---|---|---|
| Small | 6 m | 37.7 m | 0.105 m | 12 m | Medium (size 2) |
| Medium | 10 m | 62.8 m | 0.175 m | 20 m | Large (size 3) |
| Large | 15 m | 94.2 m | 0.262 m | 30 m | Giant (size 4) |

- **Planet fit** (new in #183): a Level's biggest starting Bubble is at most 8 % of its Planet's circumference across: 3.0 m on the Small Planet, 5.0 m on the Medium, 7.5 m on the Large. With the doubled radii (`docs/design/bubbles.md`, 1.1) that allows Mediums on the Small Planet, Larges on the Medium and Giants on the Large. A Giant (6.4 m across) on the Medium Planet would be 10 % of its circumference, 37° of arc, and its top at apex (14.4 m) would stand 1.4 Planet radii above the ground.
- **Grass 6 moves from Medium to Large** to keep that rule. Every other Grass Level keeps its step: Large for Grass 1 and 2, Small for Grass 3, Medium for Grass 4 and 5.
- **What stays:** positions are placed in degrees of arc (Positions, below), so every spawn and Relief feature keeps its arc, bearing and heading; the metres in brackets shrink with the radius. The Bubble speed steps and the player's speed stay: they are set against the player's 2.0 m body, which does not shrink. Bubbles therefore lap the Planets twice as fast (`docs/design/bubbles.md`, 1.3), and the Levels below change spawns or speeds only where that breaks a fairness check.

### Baseline Bubble

Every Grass Bubble is the baseline Bubble kind. Its sizes, radius, apex, pops to clear, speed steps, spawn, split and overlap rules, and how apex is measured over Relief are in the Bubble behavior catalog, `docs/design/bubbles.md` (sections 1 and 3). Grass uses only the **Slow** and **Normal** speed steps, never Fast.

### Player and default Loadout

- Player top speed 7 m/s. The default Weapon is the Rope (next section).
- **Winnable:** every Grass Bubble comes back to the ground at least every 2.14 s (a Giant's bounce), so its lowest point passes through the Rope's arc on every bounce. Between the player and its landing point, 6.7 to 7.9 m ahead, the arc crosses every height from the ground up to 3.3 m or more on every Planet step; the player walks to put a Bubble's path 3 to 6 m ahead and fires. The player (7 m/s) outruns every Bubble, including split children, which can reach 4.5 m/s (`docs/design/bubbles.md`, 1.5.2). Every Grass Level is therefore winnable with the default Loadout.
- **Loadout rules for all six Levels:** no item forced, none locked, none introduced. The Level is winnable with the Rope alone; no Level relies on the default Boots or the default Skill (#59).

### The Rope (default Weapon)

Rewritten in #163; it replaces the Rope of prototype #9 (14 m long, 30 m/s, Aim angle 80°, a straight line). The Client: "The grapplin is shooting too fast and to much a straight angle it should be more at 45 degree so that the player can shoot bubble far from him, we should see the grapplin make an arc toward the ground in the direction the player shooted. Also the rope should not make a straight line it should zigzag with some randomness and if a bubble hit the rope not just the tip of it it would explode."

The Rope is a thrown line: its **tip** flies like a thrown ball, and the **trail** behind it, from the fire point to the tip, is the Rope.

Retuned in #183 for the half-size Planets: the #163 Rope landed 12 to 14 m ahead, a third of the way round the new Small Planet. The shape of the shot is the same (45°, a visible arc to the ground); it is half as long and a little quicker.

| Number | Value | Was (#163) |
|---|---|---|
| Fire point | 1.2 m above the player's feet, where the player stands when they fire | same |
| Aim angle | 45° above the horizon, toward the player's facing | same |
| Launch speed | 12 m/s | 17 m/s |
| Rope gravity | 20 m/s², toward the Planet's centre, on the tip only | 22 m/s² |
| Max length | 13 m along the trail | 22 m |
| Hit radius | 0.15 m around the smooth arc | same |

#### Flight

- Each tick (60 Hz) the tip's velocity gains the Rope gravity toward the Planet's centre, then the tip moves by its new velocity (semi-implicit Euler). The trail is the line through every tip position since the shot, starting at the fire point.
- **The trail stays where it is drawn.** The fire point does not follow the player: the player can walk on while the Rope flies, as before.
- On flat ground of each Planet step (numbers from a 60 Hz run of this rule):

| Planet | Lands at (along the surface) | Flight | Highest point above the ground | Trail length | Arc height 1 / 2 / 3 / 4 / 5 / 6 m ahead |
|---|---|---|---|---|---|
| Small (6 m) | 6.7 m (64° of arc) | 78 ticks (1.30 s) | 3.7 m | 11.6 m | 2.5 / 3.5 / 3.7 / 2.9 / 1.8 / 0.5 m |
| Medium (10 m) | 7.6 m (44°) | 73 ticks (1.22 s) | 3.5 m | 11.4 m | 2.3 / 3.1 / 3.5 / 3.3 / 2.5 / 1.5 m |
| Large (15 m) | 7.9 m (30°) | 69 ticks (1.15 s) | 3.3 m | 11.0 m | 2.3 / 3.0 / 3.3 / 3.2 / 2.7 / 1.9 m |

- The tip moves 9 to 10 m/s along the surface for its whole flight (the speed the impact split reads, `docs/design/bubbles.md`, 1.5.2).
- **Why these numbers:**
  - The landing point, 6.7 to 7.9 m ahead, is about twice the largest touch distance (a Giant touches at 3.6 m, `docs/design/bubbles.md`, 1.1), so the player can always pop a Bubble from outside its reach.
  - On the Small Planet it lands 64° round, about where the #163 Rope landed on the old Small Planet (59°), so the shot looks the same on screen.
  - The landing range scales with launch speed squared over gravity and the flight time with launch speed over gravity. 12 m/s and 20 m/s² halve the range of the #163 Rope while keeping a flight of 1.15 to 1.30 s: slower than the 0.47 s of prototype #9, which the Client found too fast, and long enough to watch the arc.
  - The 13 m cap is just above the longest flat-ground trail (11.6 m), as before.

#### Retracting

The Rope retracts on the first tick that one of these happens:

1. **A Bubble touches it** (Hits, below). That Bubble pops.
2. **The tip reaches the ground:** its height above the surface under it, Relief included, is 0 or less. Any Relief stops it, blocking or not, so a hill between the player and a Bubble shortens the shot; the player walks round or onto it.
3. **The trail reaches 13 m.** On flat ground every Planet's Rope lands first (trail 11.0 to 11.6 m); the cap only ends a shot fired from a hilltop down into a valley.

- A retracted Rope is gone on that tick and touches nothing more. The view may reel it in over 0.15 s, drawn only.
- **Two live Ropes** (#183). The Client: "The player can now have two grapplin shots live at the same time". It replaces "one Rope at a time".
  - **Up to two Ropes are out at once.** Each is its own shot, with its own fire point, trail, zigzag and retract, and each follows every rule in this section.
  - **Fire cooldown:** 15 ticks (0.25 s) from one shot to the next, whether or not the first Rope is still out. A press inside the cooldown does nothing. **Why:** a quick double tap would otherwise throw two Ropes almost on top of each other, wasting the second. 0.25 s puts the second tip about 2.5 m behind the first, so the two arcs read as two shots. The cooldown is short against a flight of 1.15 to 1.30 s, so the second Rope still comes as soon as the player wants it.
  - **A third press while two Ropes are out does nothing:** no queue, no buffered shot, and the older Rope is not recalled. As soon as one retracts, the next press (outside the cooldown) fires. **Why:** a press either throws a Rope at once or does nothing, which a 6-8 year old can read; a buffered shot would fly later from wherever the player had walked.
  - **Each Rope pops at most one Bubble** and retracts when it does (Retracting, 1). Two Ropes can pop two different Bubbles on the same tick.
  - **Both Ropes touching the same Bubble on the same tick:** the Bubble pops once, by the **older Rope** (the one fired first). That Rope's touch drives the impact split (`docs/design/bubbles.md`, 1.5.1) and that Rope retracts. The younger Rope popped nothing, so it stays out. If it still touches one of the children on the next tick, it pops that child. **Why:** deterministic and easy to state, and two Ropes through one Bubble then give two pops, which is what the player expects to see.
  - **Fairness:** a second Rope only helps the player. The standing-still checks involve no shots, the pops to clear are unchanged, and every Level stays winnable with one Rope. Fast-run targets may come down once timed (#124).
  - **Checks:** two presses 15 ticks apart throw two Ropes that are both out; a press 10 ticks after a shot throws nothing; a third press while two are out throws nothing; two Ropes hitting one Bubble on the same tick give one pop, split by the older Rope's hit.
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
  - A Rope fired on flat ground of the Large Planet lands 7.9 m ahead (±0.2 m) after 69 ticks (±2); on the Small Planet, 6.7 m ahead after 78 ticks.
  - A Bubble that rolls into the middle of a Rope still flying pops, and the Rope retracts.
  - A Rope fired at a hill 4 m ahead stops on the hill's slope.
  - Two shots fired on the same tick of two runs draw the same zigzag; the zigzag never moves more than 0.15 m from the arc.

### Relief in Grass: the Relief ramp

Rewritten in #163. The Client: "There is no actual hills on any grass level, they should all have some sort of topology like from the relief test except for level 1 and it should be more and more accentuated as the levels goes on". Before #163 only Grass 2 and 4 had Relief: two or three 1.0 m hills, 6 m across their footprint radius, a few small bumps on a big Planet.

- **Grass 1 stays flat.** It is the Introduce Level: nothing distracts from move and fire.
- **Grass 2 to 6 roll all over,** like `Assets/Levels/Test/ReliefTest.unity`: several broad hills, ridges and valleys spread around the whole Planet, overlapping in places, so the ground is never one flat sphere. Each Level is higher, steeper and more covered than the one before. Every Level's features are listed in its section.
- **The ramp** (rescaled in #183 for the half-size Planets):

| Level | Planet | Features | Highest hill / deepest valley | Steepest slope (limit) | Ground covered | Nearest feature to the start |
|---|---|---|---|---|---|---|
| Grass 1 | Large (15 m) | none | flat | 0° | 0 % | |
| Grass 2 | Large (15 m) | 8 | 0.5 m / 0.3 m | 8.5° (9°) | 22 % | 4.2 m |
| Grass 3 | Small (6 m) | 4 | 0.6 m / 0.5 m | 12.9° (13°) | 35 % | 2.8 m |
| Grass 4 | Medium (10 m) | 6 | 0.9 m / 0.6 m | 16.4° (17°) | 34 % | 2.6 m |
| Grass 5 | Medium (10 m) | 6 | 1.2 m / 0.7 m | 19.7° (20°) | 33 % | 3.0 m |
| Grass 6 | Large (15 m) | 6 | 2.25 m / 1.6 m | 23.2° (24°) | 53 % | 4.1 m |

  - "Ground covered" is the share of the Planet's surface raised or sunk by more than 0.05 m. Heights and slopes are of the summed Relief, overlaps included, from a sample of the whole sphere. A change to a Level's Relief must keep its limits: highest hill 0.5 / 0.6 / 0.9 / 1.2 / 2.25 m and steepest slope 9 / 13 / 17 / 20 / 24° for Grass 2 to 6.
  - **How it was rescaled:** every feature keeps its arc, bearing and heading, so each Planet keeps its layout. Footprint radii, half-widths and lengths scale with the Planet radius (× 0.5; × 0.75 for Grass 6, which moved from the 20 m to the 15 m Planet). Heights scale by 0.6 (× 0.9 for Grass 6).
  - **Why heights shrink less than footprints:** halving both would keep the slopes but leave 0.3 to 1.25 m bumps under a 2.0 m player and 1.8 to 6.4 m Bubbles, which reads as flat again, the Client's #163 complaint. Keeping the old heights on half-size footprints would double the slopes, to 40° in Grass 6. At 0.6 the slopes rise by about a fifth, and the ramp still climbs every Level: 9° to 24°. Measured against the Planet, the Relief is more marked than before: Grass 6's hills are 15 % of its Planet's radius (they were 12.5 %).
- **Shapes:** hills, ridges and valleys, with the feature fields of the `LevelDefinition` (shape, arc, bearing, heading, length, radius or half-width, height or depth; ADR 0005). Every feature falls to 0 with the (1 − t²)³ profile, whose steepest slope is atan(1.72 x height / radius).
- **Blocking: none in Grass.** Every Grass feature has `blocking` off. **Why:** blocking ridges and trapping valleys are Earth's Signature mechanic (`docs/level-framework.md`), taught from Earth 1. And a blocking ridge Grass-sized (2.5 m at most) would turn a Bubble back only when it happened to land against it, low in its bounce, which reads as random. ReliefTest's blocking ridge and crater are an Earth preview, not a Grass rule. Since #163 the Rope stops on any ground, so blocking would change nothing for the Rope either.
- **The player start is flat:** no feature reaches within 2.5 m of it (5 m before #183; it halves with the Planets), so the player starts on level ground and the start of the first shot is never cut short. The validator's rule (no player start on blocking Relief) still holds trivially.
- **Gameplay of Relief in Grass:**
  - Bubbles land on the slopes, and their apex follows the ground they landed on (`docs/design/bubbles.md`, 1.2): a Bubble that lands on a 2.25 m hilltop bounces 2.25 m higher than on the flat.
  - The Rope stops on any ground, so a hill between the player and a Bubble shortens a shot; from a hilltop the player throws further. That is the difficulty Relief adds in Grass: choosing where to stand.
  - Walking up or down a slope never slows the player in Grass. If the item catalogue (#59) adds a slope penalty, it starts above 24°, the steepest Grass slope.
  - At most 2.25 m high, no hill hides a Bubble or the player from the Leash camera (26 m or more above the surface, `docs/level-framework.md`, Leash camera).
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

- Every spawn is at least 45° of arc and at least 6 m along the surface from the player start (on the Small Planet, 6 m is 57°). Before #183 the 45° alone gave at least 9.4 m.
- If the player never moves, no Bubble touches the player in the first 8 s (the Level validator's check).
- A Bubble whose great circle passes the start passes at least 1.3 m clear of its touch distance (radius + 0.4 m).
- No Relief feature reaches within 2.5 m of the player start. Features may overlap each other (their heights add), within the Level's height and slope limits (Relief ramp).
- Kept from #47 and restated for #183: standing still, no Bubble touches the player in 60 s in Grass 1, 2, 4 and 6. In Grass 3 and 5 one Bubble comes straight at the start and first touches it 8.3 to 10.5 s (Grass 3) or 8.6 to 10.5 s (Grass 5) after the start (it was 8.5 to 12 s). On the half-size Planets the far side is only 18.8 m (Small) or 31.4 m (Medium) away, so that Bubble starts 170° round, almost at the far point.

## Summary

| Level | Slot | Planet | Relief | Bubbles at start | Speed | Pops | Fast-run target | Par time |
|---|---|---|---|---|---|---|---|---|
| Grass 1 | Introduce | Large (15 m) | Flat | 1 x size 2 | Slow | 3 | 20 s | 30 s |
| Grass 2 | Practice | Large (15 m) | Rolling, up to 0.5 m | 2 x size 2 | Slow | 6 | 25 s | 40 s |
| Grass 3 | Twist | Small (6 m) | Rolling, up to 0.6 m | 2 x size 2 | Slow | 6 | 30 s | 45 s |
| Grass 4 | Remix | Medium (10 m) | Hilly, up to 0.9 m | size 3, size 2, size 1 | Normal | 11 | 40 s | 60 s |
| Grass 5 | Pressure | Medium (10 m) | Hilly, up to 1.2 m | 4 x size 2 | Normal | 12 | 45 s | 70 s |
| Grass 6 | Finale | Large (15 m) | Steep hills, up to 2.25 m | 1 x size 4 | Normal | 15 | 60 s | 90 s |

Difficulty rises through the ladder: pops 3, 6, 6, 11, 12, 15; most Bubbles alive at once 2, 4, 4, 7, 8, 8; speed slow, then normal from Grass 4; Relief flat, then steeper each Level. Grass 6 is the Grass peak: the biggest Bubble, the most pops, the full split chain and the steepest Relief.

- **Grass 3 is now Slow** (it was Normal). On the 6 m Planet a Slow Bubble laps in 20 s, faster than a Normal one lapped the old 12 m Small Planet (24 s), so the Twist, "Bubbles come round fast", is kept, and the Bubble coming at the player's back can start far enough away for the 8 s check.
- **Fast-run targets are kept from #47.** The half-size Planets mean less walking and the Rope flies 1.15 to 1.30 s instead of about 1.5 s, but Bubbles come round twice as often; they are still untimed (#124).

## Grass 1: Introduce

**Framework row:** One medium Bubble on a large flat Planet; slow, starting far from the player. Practically unfailable. Teaches: move and fire.

- **Planet:** Large (15 m). **Relief:** none (flat).
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (15.7 m) | 0° | 90° (crosswise) | Slow |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 3. **Fast-run target:** 20 s. **Par time:** 30 s.
- **What the player sees:** one Bubble far ahead, rolling slowly across the view from left to right. The player walks toward it and throws the Rope in an arc in front of them. Its splits fan out ahead of it. Nothing ever comes at the player unless they walk into its path.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit, and Bubble A never comes closer than 60° of arc (15.7 m).
  - The only way to lose a Life is to walk into a Bubble.
  - A practised run clears in 20 s or less.

## Grass 2: Practice

**Framework row:** Two Bubbles, gently rolling Relief. Teaches: line up on a Bubble using its Bubble shadow (since #163 the player throws the Rope from a few metres away rather than from under it).

- **Planet:** Large (15 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 35° (9.2 m) | 0° | | | 5 m | 0.35 m |
| H2 | Hill | 60° (15.7 m) | 315° | | | 6 m | 0.5 m |
| H3 | Hill | 60° (15.7 m) | 45° | | | 6 m | 0.5 m |
| R1 | Ridge | 95° (24.9 m) | 180° | 90° | 15 m | 4 m | 0.35 m |
| V1 | Valley | 110° (28.8 m) | 90° | 0° | 12.5 m | 4.5 m | 0.3 m |
| V2 | Valley | 110° (28.8 m) | 270° | 0° | 12.5 m | 4.5 m | 0.3 m |
| H4 | Hill | 150° (39.3 m) | 0° | | | 7 m | 0.4 m |
| H5 | Hill | 150° (39.3 m) | 180° | | | 7 m | 0.4 m |

  Gentle and rolling: highest 0.5 m, steepest 8.5°, 22 % of the ground. H1 overlaps H2 and H3 at their feet. Nearest to the start: H1's foot, 4.2 m ahead.

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (15.7 m) | 315° | 270° (crosswise) | Slow |
| B | 2 | 60° (15.7 m) | 45° | 90° (crosswise) | Slow |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 6. **Fast-run target:** 25 s. **Par time:** 40 s.
- **What the player sees:** two Bubbles ahead, one to each side, drifting apart, each starting over a hilltop so its Bubble shadow sits on the slope. The ground rolls gently everywhere. The player crosses H1 on the way, and the shadows ride up and over the hills and dips as Bubbles roll.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; neither Bubble comes closer than 60° of arc (15.7 m).
  - Each Bubble's first landing is on its hill (H2 for A, H3 for B), and its next bounce peaks at the size-2 apex (5.0 m) above the hill surface where it landed (the hilltop is 0.5 m high).
  - Walking over every hill never slows the player.
  - A practised run clears in 25 s or less.

## Grass 3: Twist

**Framework row:** Small Planet: Bubbles come round fast. Teaches: the Planet wraps around; watch behind you.

- **Planet:** Small (6 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 70° (7.3 m) | 90° | | | 4.5 m | 0.6 m |
| H2 | Hill | 70° (7.3 m) | 270° | | | 4.5 m | 0.6 m |
| V1 | Valley | 115° (12.0 m) | 180° | 0° | 5 m | 4 m | 0.5 m |
| H3 | Hill | 150° (15.7 m) | 0° | | | 4.5 m | 0.55 m |

  Highest 0.6 m, steepest 12.9°, 35 % of the ground (a small Planet fills up fast). Nearest to the start: H1 and H2, 2.8 m to each side. Bubble B starts on flat ground near the far point and rolls through valley V1 on its way to the player.

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (6.3 m) | 0° | 90° (crosswise) | Slow |
| B | 2 | 170° (17.8 m) | 180° | 180° (toward the start) | Slow |

  Changed in #183: both Bubbles are Slow (were Normal), and B starts at 170° (was 150°), so it is still far enough away for the 8 s check on the 6 m Planet.

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 6. **Fast-run target:** 30 s. **Par time:** 45 s.
- **What the player sees:** Bubble A in view ahead, crossing. Bubble B starts on the far side behind the player, off screen, so the edge arrow points behind; it comes over the horizon toward the player's back. Even at Slow speed a Bubble laps the Small Planet in about 20 s, so splits that fly away come back round from the other side.
- **Checks:**
  - Standing still at the start, the player is first touched by Bubble B 8.3 to 10.5 s after the Level starts (17.8 m at 1.9 m/s, less the 1.9 m touch distance of a doubled Medium, plus up to one bounce, 1.69 s); Bubble A never comes closer than 60° of arc (6.3 m).
  - Any unpopped Bubble returns to its spawn point about 20 s later.
  - A practised run clears in 30 s or less.

## Grass 4: Remix

**Framework row:** Mixed starting sizes. Teaches: choose which Bubble to pop first. As the Remix, it combines the Grass basics: hills and shadows from Grass 2, a Bubble that passes close from Grass 3.

- **Planet:** Medium (10 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 45° (7.9 m) | 60° | | | 5.25 m | 0.9 m |
| H2 | Hill | 45° (7.9 m) | 300° | | | 5.25 m | 0.9 m |
| R1 | Ridge | 95° (16.6 m) | 0° | 90° | 15 m | 3 m | 0.5 m |
| V1 | Valley | 100° (17.5 m) | 180° | 90° | 15 m | 4 m | 0.6 m |
| H3 | Hill | 150° (26.2 m) | 90° | | | 6 m | 0.7 m |
| H4 | Hill | 150° (26.2 m) | 270° | | | 6 m | 0.7 m |

  Highest 0.9 m, steepest 16.4°, 34 % of the ground. H3 and H4 meet at their feet on the far side. Nearest to the start: H1 and H2, 2.6 m away, ahead-right and ahead-left.

- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 3 | 70° (12.2 m) | 0° | 90° (crosswise) | Normal |
| B | 2 | 70° (12.2 m) | 120° | 150° | Normal |
| C | 1 | 45° (7.9 m) | 240° | 90° (crosswise) | Normal |

  Changed in #183: B's heading is 150° (was 160°). At 160° it would pass 3.3 m from the start, only 1.4 m outside a doubled Medium's touch distance.

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 11. **Fast-run target:** 40 s. **Par time:** 60 s.
- **What the player sees:** three Bubbles of three sizes around the start, over hilly ground: a large one far ahead, a medium one behind and to the right that will swing past close by, and a small one, one Rope away from gone, behind on the left. The two hills ahead are tall enough to catch a Rope thrown at their slope. Popping the large one first fills the Planet with four more Bubbles; clearing the small and medium ones first keeps it calm. Both orders are winnable.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; Bubble B passes about 4.9 m (28° of arc) from the start, 3.0 m outside its touch distance; A and C never come closer than their spawn arc.
  - Bubble C clears with one pop.
  - A practised run clears in 40 s or less.

## Grass 5: Pressure

**Framework row:** Several Bubbles at once, medium Planet. Teaches: manage many Bubbles.

- **Planet:** Medium (10 m).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 50° (8.7 m) | 0° | | | 5.75 m | 1.2 m |
| H2 | Hill | 50° (8.7 m) | 180° | | | 5.75 m | 1.2 m |
| R1 | Ridge | 60° (10.5 m) | 90° | 0° | 8 m | 3.5 m | 0.7 m |
| V1 | Valley | 60° (10.5 m) | 270° | 0° | 8 m | 3.5 m | 0.7 m |
| H3 | Hill | 130° (22.7 m) | 315° | | | 6 m | 1.1 m |
| H4 | Hill | 140° (24.4 m) | 135° | | | 6.5 m | 1.2 m |

  Highest 1.2 m, steepest 19.7°, 33 % of the ground. The start sits in a cross of Relief, a tall hill ahead and behind, a ridge to the right and a valley to the left, each 3.0 m from the start. The Bubble spawns are on flat ground between them. A hill ahead and behind means the player must step off the start to throw at a Bubble beyond them.
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 2 | 60° (10.5 m) | 45° | 90° (crosswise) | Normal |
| B | 2 | 60° (10.5 m) | 135° | 150° | Normal |
| C | 2 | 60° (10.5 m) | 225° | 90° (crosswise) | Normal |
| D | 2 | 170° (29.7 m) | 315° | 180° (toward the start) | Normal |

  Changed in #183: D starts at 170° (was 90°). At 90° on the 10 m Planet it would touch the still player after 4.3 s.

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 12. **Fast-run target:** 45 s. **Par time:** 70 s.
- **What the player sees:** four Bubbles around the start, one in each quarter. One (D) starts near the far point and comes over the horizon straight at the player from ahead-left, another (B) swings past close behind. Up to 8 Bubbles can be alive at once.
- **Checks:**
  - Standing still at the start, the player is first touched by Bubble D 8.6 to 10.5 s after the Level starts (29.7 m at 3.2 m/s, less the 1.9 m touch distance, plus up to one bounce); Bubble B passes about 4.5 m (26° of arc) from the start, 2.6 m outside its touch distance.
  - A practised run clears in 45 s or less.

## Grass 6: Finale

**Framework row:** One giant (size 4) Bubble that floods the Planet with splits. Teaches: the full split chain.

- **Planet:** Large (15 m). Moved from Medium in #183 (Planet fit: a Giant needs the Large Planet).
- **Relief** (all `blocking` off):

| Feature | Shape | Arc | Bearing | Heading | Length | Radius or half-width | Height or depth |
|---|---|---|---|---|---|---|---|
| H1 | Hill | 50° (13.1 m) | 90° | | | 9 m | 2.25 m |
| H2 | Hill | 50° (13.1 m) | 270° | | | 9 m | 2.25 m |
| R1 | Ridge | 100° (26.2 m) | 180° | 90° | 26 m | 6 m | 1.45 m |
| V1 | Valley | 125° (32.7 m) | 0° | 90° | 22 m | 7 m | 1.6 m |
| H3 | Hill | 150° (39.3 m) | 120° | | | 10.5 m | 2.25 m |
| H4 | Hill | 150° (39.3 m) | 240° | | | 10.5 m | 2.25 m |

  The Grass peak: highest 2.25 m, deepest 1.6 m, steepest 23.2°, 53 % of the ground. H3, H4, R1 and V1 run together on the far side into one rough band. Nearest to the start: H1 and H2, 4.1 m to each side. The Giant starts on flat ground between V1 and the start, so its first bounces read clearly.
- **Bubbles:**

| Bubble | Size | Arc | Bearing | Heading | Speed |
|---|---|---|---|---|---|
| A | 4 | 90° (23.6 m) | 0° | 150° | Normal |

- **Loadout:** default; nothing forced, locked or introduced.
- **Pops to clear:** 15 (1 Giant, 2 Large, 4 Medium, 8 Small). **Fast-run target:** 60 s. **Par time:** 90 s.
- **What the player sees:** one Giant Bubble ahead, crossing the view on a line that passes close to the start, over the steepest hills in Grass. Each pop fans two smaller Bubbles out ahead of the one popped, until up to 8 Small Bubbles roam the Planet over hills and through valleys.
- **Checks:**
  - Standing still at the start for 60 s, the player is never hit; the Giant passes about 7.9 m (30° of arc) from the start, and with its 3.6 m touch distance stays 4.3 m clear.
  - The full chain needs exactly 15 pops; the remaining-Bubbles counter reaches 0 only after the 8th Small Bubble.
  - A practised run clears in 60 s or less.

## How QA checks the whole ladder

- Each Level's `LevelDefinition` (#48, Relief from #167) matches its section here: Planet step, Relief features, spawns (size, arc, bearing, heading, speed) and Par time.
- Each Level's Relief keeps its height and slope limits (Relief ramp).
- Every Level passes the Level validator.
- The **Checks** lines above hold in the Editor with the dev overlay (tick counter for timings).
- Fast-run targets: if two of three practised runs miss a target by more than 25 %, the Par time is retuned in #48 and this doc is updated in the same PR.

## Level data

Each Level is `Assets/Levels/Grass/Grass<n>.asset` (its `LevelDefinition`, Environment Grass, Level number n) with its scene `Grass<n>.unity` beside it, built in #48. Since #163, Grass 2 to 6 have Relief, so their scenes use a baked `Grass<n>_Planet.asset` (built in #167, which also moves the scene dressing onto the new ground); flat Grass 1 uses Unity's sphere. #185 rebuilds all six on the #183 Planets.

**Dressing on the half-size Planets** (#183): keep the dressing as dense as it is now, in props per square metre of ground, so a smaller Planet gets fewer props, not a crowded one. A Planet's area goes with its radius squared: Grass 1 to 5 keep about a quarter of their props, and Grass 6, which moves from the 20 m to the 15 m Planet, about 56 %. No prop stands within 2.5 m of the player start or on a Bubble's spawn point, and none is taller than 1.0 m, so on the closer camera none hides a Bubble shadow. The Fast-run targets above are the stored values; no practised runs have been timed yet, so they are untuned (#124 holds the timed runs).
