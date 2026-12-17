# Bubbling Bubble: Bubble behavior catalog

Written for Ticket #86. The Game Designer owns this doc. It holds the rules every Bubble follows and the rules of each Bubble kind. Level specs (`docs/design/grass-levels.md` and later Environments) place Bubbles; this doc says how they behave. The Gameplay Programmer builds each kind as a `BubbleKind` asset plus an optional behavior class (`docs/architecture.md`, Extension hooks); QA checks play against the **Checks** lines.

Distances are in metres (Unity units), times in seconds, and the Simulation ticks at 60 Hz, so 1 s is 60 ticks. "Height" is measured straight up from the Planet surface, "up" being away from the Planet's centre. The baseline numbers come from prototype #9 (`prototype/9-planet-feel`, `PlanetFeel.cs`), the only played tuning so far; the kind numbers are new and untested. If a build retunes a number, it updates this doc in the same PR.

## 1. Rules for every Bubble

These hold for every kind unless a kind's section below says otherwise. They put numbers on the Bubble invariants in `CONTEXT.md`.

### 1.1 Sizes

A Bubble has a Bubble size from 1 to 4: Small, Medium, Large, Giant. Its radius depends only on its size, for every kind:

| Bubble size | Name | Radius | Was (before #163) |
|---|---|---|---|
| 1 | Small | 0.9 m | 0.45 m |
| 2 | Medium | 1.5 m | 0.75 m |
| 3 | Large | 2.3 m | 1.15 m |
| 4 | Giant | 3.2 m | 1.6 m |

The player tells sizes apart by how big the Bubble is; the Bubble material tells the kind (section 1.10).

**Doubled in #163.** The Client, after playing the Grass slice: "Double all the bubble sizes, because the smaller ones are way to difficult to pop". Every radius is exactly twice the old one, so the size ratios, and the look of a split, are unchanged. What the bigger radii change, and what they leave alone:

- **Apex is unchanged.** Apex is the height of the Bubble's lowest point (1.2), so every bounce height, bounce time and the pop window (1.9) stay as they were. Only the top of the Bubble at apex rises, by the extra radius (section 3 table).
- **Touches come sooner.** A Bubble now touches the player when its centre is within its radius + 0.4 m of the player's capsule (1.8): 1.3 / 1.9 / 2.7 / 3.6 m for sizes 1-4. A Bubble walking straight at a still player touches them about 0.1 to 0.8 s earlier than before (the extra radius, 0.45 to 1.6 m, over the travel speed). The Grass first-hit windows are restated for it (`docs/design/grass-levels.md`, Grass 3 and Grass 5).
- **Fit on the Planet** (restated in #183 for the half-size Planets, 6 / 10 / 15 m): a Level's biggest starting Bubble is at most 8 % of its Planet's circumference across (`docs/design/grass-levels.md`, Planet radius steps). That allows Mediums (3.0 m across) on the Small Planet, Larges (4.6 m) on the Medium and Giants (6.4 m) on the Large. So Grass 6's Giant moves to the Large Planet, where it is 6.8 % of the 94 m circumference and its top at apex (14.4 m) stays under one Planet radius. Eight Smalls (1.8 m across) fill 14.4 m of that great circle, so they still spread out with gaps. The Leash camera is 26 to 35 m above the surface (`docs/level-framework.md`, Leash camera), at least 18 m above the top of any Grass Bubble at apex, so it never clips one.
- **The Rope hits more easily.** The Rope's trail and the bigger spheres overlap over twice the height and width, which is the Client's point. 
- **Apex stays on the half-size Planets too** (#183): apex is measured from the player's body (the 2.5 m pop window over a 2.0 m player), not from the Planet, so it does not shrink with the Planets. Bounce times are unchanged.
- **Rope reach and the Giant: apex stays, the rule changes.** A doubled Giant at apex has its top at 8.0 + 6.4 = 14.4 m. That is still just under the old 14.5 m limit, but the limit is retired anyway: it measured a Rope fired almost straight up, which the 45° arcing Rope (#165) replaces. The arcing Rope reaches a Bubble low in its bounce, near the ground, not at its top. The new Rope reach rule in 1.9 is that every kind lands at least once every 4.0 s. A Giant lands every 2.14 s, so no apex is lowered. The doubled Soap Giant, whose top is 17.4 m, passes for the same reason.
- **One set of radii everywhere.** Everything sized to a Bubble uses the radii in this table: the Simulation (`BubbleRadii`), the Bubble view and shadow, and the pop and split effects with the Art reference scene (`BubbleKitBuilder.Radii` in `Assets/Art/Editor`, which copies them). So #164 doubles the Art copy too, and the effects grow with the Bubbles they burst from.
- **Checks:** each size's radius in a test Level matches this table within 0.01 m; its bounce peaks at the same apex as before (section 3).

### 1.2 Bounce and apex

- A Bubble falls under its kind's **bounce gravity** and bounces when its lowest point reaches the surface directly under its centre.
- Each bounce leaves the ground with the vertical speed that carries its lowest point to its **apex**: the height of the Bubble's lowest point at the top of the bounce, set by its kind and size. The bounce never loses or gains height: every bounce of a given Bubble peaks at the same apex.
- **Apex over Relief:** the apex is measured above the surface where the Bubble last landed. A Bubble that lands on a 1.0 m hilltop peaks 1.0 m higher, in world terms, than one that lands on the flat; one that lands in a 2.0 m deep valley peaks 2.0 m lower.
- If the surface under the Bubble rises to meet it while it is in the air (it travels onto a slope), it lands at that moment, on that higher ground.

### 1.3 Travel and speed steps

- A Bubble travels sideways along a great circle at a constant **travel speed**, measured along the surface. It keeps its speed and great circle until it is popped, unless its kind or blocking Relief changes them.
- Travel speed does not change the bounce: a fast Bubble bounces at the same apex and rhythm as a slow one.
- A Level sets each spawn's travel speed to one of three **speed steps**:

| Speed step | Travel speed | Used from |
|---|---|---|
| Slow | 1.9 m/s | Grass |
| Normal | 3.2 m/s | Grass |
| Fast | 4.5 m/s | Earth onward, never in Grass |

Time for a Bubble to lap the Planet (`docs/design/grass-levels.md` gives the radius steps, halved in #183; the speed steps are not, as they are set against the player's 7 m/s and 2.0 m body):

| Planet | Circumference | Slow | Normal | Fast |
|---|---|---|---|---|
| Small (6 m) | 37.7 m | 20 s | 12 s | 8 s |
| Medium (10 m) | 62.8 m | 33 s | 20 s | 14 s |
| Large (15 m) | 94.2 m | 50 s | 29 s | 21 s |

The player's top speed is 7 m/s, so the player outruns every Bubble at every step.

### 1.4 Spawn

- Every Bubble placed by a Level starts at its apex, with its lowest point at its apex height above the surface under it and no vertical speed, so it falls first.
- It travels from the first tick, at its spawn's speed step and heading.
- Where Bubbles may be placed (distance from the player start, safe time) is a per-Environment Level rule, written in each Environment's Level spec doc.

### 1.5 Pop and split

Rewritten in #163 for the **impact-driven split**. The Client: "The direction of the bubble after a pop should depend on the impact between the bubble and the grapplin. [...] if a bubble is hit while it's coming directly at the grapplin when it divide it should lose momentum like two cars that make a face to face. But if the grapplin is travelling in the same direction as the bubble when it hit it it should give the divided bubbles more speed. And also the place of impact has importance: if you hit a bubble near its periphery the divided bubble will tend to follow a closer trajectory than if you would have hit the bubble straight in the middle."

- **Pop.** A Bubble pops when it touches any part of the Rope, not only its tip (`docs/design/grass-levels.md`, The Rope, Hits). One Rope pops at most one Bubble: if two touch it on the same tick, the one whose touch is nearer the fire point, measured along the Rope, pops. Since #183 two Ropes can be out at once. If both touch the same Bubble on the same tick, the older Rope pops it and its touch drives the split (`docs/design/grass-levels.md`, The Rope, Two live Ropes). A popped Bubble is gone at once.
- **Split:** a popped Bubble of size 2 to 4 becomes children one size smaller, of the same kind. Baseline: 2 children. A kind may change the count (Droplet: 3).
  - Each child starts with its centre where the parent's centre was.
  - The children's travel speed and directions come from the impact (1.5.1 to 1.5.3). Each child then travels along its own great circle, through the split point, in its own direction.
  - **Hop:** each child starts moving upward, fast enough to rise 0.4 times its own apex above the split point, then falls, lands and bounces at its own apex. The impact does not change the hop.
- A popped size-1 Bubble vanishes; nothing replaces it, and the impact does nothing.
- Children get no invulnerability and no grace time: they can touch the player from their first tick.

#### 1.5.1 Reading the impact

All read on the tick of the hit, before the parent is removed. "Along the surface" means projected onto the plane tangent to the Planet under the parent's centre.

- **Parent travel:** its travel speed `s` and travel direction `d` (a unit vector along the surface). A settled Clay Bubble uses its spawn's speed step and its last travel direction (section 4).
- **Rope velocity at the hit, `u`:**
  - **Tip hit**, the touch is on the piece of Rope grown this tick: `u` is the tip's velocity. Fired at 12 m/s and 45° (#183), the tip moves about 9 to 10 m/s along the surface for its whole flight (`docs/design/grass-levels.md`, The Rope).
  - **Trail hit**, the touch is on Rope drawn on an earlier tick: `u` is zero. The trail lies still where the tip drew it; only the tip moves.
- **Closing speed `c`:** the part of `u` along the surface in the parent's travel direction, `c = u · d`. Positive: the Rope moves the same way as the Bubble. Negative: head-on, the Bubble was coming at the Rope.
- **Impact offset `b`,** from 0 (dead centre) to 1 (grazing the rim):
  - `w = u − v`, the Rope's velocity relative to the parent, where `v` is the parent's full velocity (its travel plus the vertical speed of its bounce).
  - `n` is the unit direction from the parent's centre to the nearest point of the touching Rope piece.
  - `b = √(1 − (n · ŵ)²)`, the sine of the angle between the Rope's relative motion and the line to the parent's centre. A hit driven straight at the centre gives 0; one that only skims the side gives close to 1.
  - If `w` is shorter than 0.1 m/s, `b` is 0.

#### 1.5.2 Children's speed

```
f           = clamp(1 + c / 20 m/s, 0.5, 1.5)
child speed = clamp(f × s, 0.5 m/s, 4.5 m/s)
```

- **Head-on loses speed:** a full head-on tip hit (`c` about −10 m/s) halves the speed, like two cars meeting face to face.
- **Same direction gains speed:** a tip hit from behind (`c` about +10 m/s) multiplies it by 1.5.
- **Crosswise tip hits and every trail hit** have `c` near 0 and keep the parent's speed.
- **Limits:** the factor stays between 0.5 and 1.5; the speed never goes under 0.5 m/s, so children always move on, and never over 4.5 m/s, the Fast step and the Outrun limit (1.9). In Grass a child can therefore move faster than Normal, up to 4.5 m/s: Grass never spawns a Fast Bubble, but a well-aimed chase shot may make one. The player's 7 m/s still outruns it.
- **Every generation** applies the rule to its own parent's speed, so speed builds up or dies away along a chain; the two clamps bound it. A Giant's chain has only three splits.
- **Why a factor and 20 m/s:** a factor changes Slow and Normal Bubbles in proportion, so the effect reads the same on both. 20 m/s is twice the tip's speed along the surface, so a clean tip hit lands right at the limits and weaker hits fall in between. It was 24 m/s in #163, twice the faster tip of the 17 m/s Rope; #183 lowers both together, so every factor and worked example below is unchanged.

#### 1.5.3 Children's directions

```
fan half-angle α  = 75° − 55° × b     (2 children)
fan half-angle α₃ = 120° − 60° × b    (3 children)
```

- **2 children:** one leaves at `d` turned `α` clockwise, the other at `d` turned `α` anticlockwise, seen from above. A centre hit (`b` = 0) gives a wide fan, 150° between them; a grazing hit (`b` = 1) gives a narrow one, 40°, so both children keep close to the parent's old path. That is the Client's "closer trajectory" for a hit near the periphery.
- **3 children (Droplet):** one leaves along `d`, the other two at `d` turned `α₃` each way. A centre hit gives the even three-pointed star (0°, ±120°); a graze gives a tight one (0°, ±60°).
- **The fan is always centred on the parent's travel direction.** The Rope's velocity changes only the speed. A crosswise hit does not turn the fan aside. **Why:** children then always fly on the way the player watched the parent going, so the result can be read from what was on screen. A sideways push on top of the speed change would be a second rule a 6-8 year old has to learn.
- **What changed:** before #163 the two children left in opposite directions along the parent's line, at the parent's speed. Now both leave ahead of the parent, spread by the fan.

#### 1.5.4 Worked examples

A Normal parent (3.2 m/s), size 2, so `α` is used. Tip speed along the surface 10 m/s.

| Case | `c` | `f` | Child speed | `b` | `α` | What the player sees |
|---|---|---|---|---|---|---|
| A. Head-on, dead centre: the Bubble rolls at the player, the tip hits the middle of its front | −10 m/s | 0.5 | 1.6 m/s | 0 | 75° | Two slow children peel off wide, 150° apart, drifting gently toward the player's sides |
| B. Same direction, dead centre: the tip catches a Bubble rolling away | +10 m/s | 1.5 | 4.8 → **4.5 m/s** (clamped) | 0 | 75° | Two children shoot off fast, wide apart, away from the player |
| C. Crosswise, near the rim: the tip skims a Bubble crossing in front | 0 | 1.0 | 3.2 m/s | 0.9 | 25.5° | Two children carry on almost along the parent's line, 51° apart |
| D. Head-on, near the rim | −10 m/s | 0.5 | 1.6 m/s | 0.8 | 31° | Two slow children keep coming roughly at the player, close together; easy to step aside from |
| E. Trail hit: the Bubble falls onto the Rope lying under it, falling at 10 m/s and travelling at 3.2 m/s | 0 | 1.0 | 3.2 m/s | 0.305 | 58° | Two children leave at the parent's speed in a fairly wide fan |
| F. A Slow parent (1.9 m/s) hit head-on, dead centre | −10 m/s | 0.5 | 0.95 m/s | 0 | 75° | Very slow children |
| G. Case A's child (1.6 m/s) hit head-on again, then its child too | −10 m/s | 0.5 | 0.8 m/s, then **0.5 m/s** (floor) | | | Each head-on generation crawls more slowly, but never stops |

Case E worked out: `w = −v` is 3.2 m/s backward and 10 m/s up (10.5 m/s long); `n` points straight down to the Rope under the Bubble; `n · ŵ = −10 / 10.5 = −0.952`, so `(n · ŵ)² = 0.907`, `b = √(1 − 0.907) = 0.305` and `α = 75° − 55° × 0.305 = 58.2°`, which rounds to 58°.

#### 1.5.5 Checks

- Fired from straight ahead of a Normal Bubble rolling at the player, a tip hit through its centre gives two children at 1.6 m/s (±0.05), 150° apart (±3°), centred on the parent's travel direction.
- The same hit on a Bubble rolling away gives children at 4.5 m/s, never more.
- A Bubble walking into Rope lying on the ground (a trail hit) gives children at the parent's speed.
- A grazing tip hit gives children closer together than a centre hit on the same Bubble.
- No child is ever slower than 0.5 m/s or faster than 4.5 m/s.
- A Droplet hit dead centre splits into three at 0° and ±120°.

**Pops to clear** a Bubble of size n, counting its own pop and every descendant:

| Bubble size | 2-way split (baseline) | 3-way split (Droplet) |
|---|---|---|
| 1 | 1 | 1 |
| 2 | 3 | 4 |
| 3 | 7 | 13 |
| 4 | 15 | 40 (not allowed, see Droplet) |

That is 2^n − 1 for a 2-way split and (3^n − 1) / 2 for a 3-way split. The most Bubbles one starting Bubble can put on the Planet at once is 2^(n−1) (2-way) or 3^(n−1) (3-way).

### 1.6 Bubbles and other Bubbles

Bubbles pass through each other and never collide, whatever their kind. Two overlapping Bubbles are popped one at a time: the Rope takes the one it touches first.

### 1.7 Bubbles and Relief

- **Non-blocking Relief** (hills, valleys, craters with `blocking` off) only changes the ground: Bubbles land on it and their apex follows it (1.2).
- **Blocking Relief** is a wall to Bubbles. When a Bubble's sphere would move into a blocking feature, below that feature's surface, its travel direction reverses: it goes back along its own great circle at the same speed. Its bounce does not change. A Bubble whose lowest point is above the feature's surface passes over it and may land on it.
- A Bubble in a blocking valley or crater whose apex is lower than the valley's depth can never leave it.
- **Spawn rules** (decided in #149; the Level validator's `SpawnsClearOfRelief` check):
  - **A Bubble spawn inside a blocking crater or valley is allowed**, trapped there on purpose, as long as it is clear of the walls. It stays poppable: the player walks over all Relief, so they can walk in and fire from the floor, and the Fairness limits (1.9) are measured from the ground it lands on, the floor. Its splits start at the pop point, so they are trapped too. What the player sees: a Bubble bouncing back and forth between the walls of a blocking crater, never leaving it.
  - **A Bubble spawn that blocking Relief turns back on its first tick fails** the validator: it starts wedged against a wall, below the feature's surface.
  - **A player start on blocking Relief fails** the validator, even though the player walks over all Relief. The player never begins on a wall's slope. (Since #163 any ground stops the Rope; Grass keeps all Relief 5 m from the start so the first shot is never cut short, `docs/design/grass-levels.md`.) Move the feature off the start, or turn its blocking off.
- How the Rope meets Relief is in `docs/design/grass-levels.md` (The Rope): since #163 it stops on any ground, blocking or not. Player slopes: the item catalogue, #59.

### 1.8 Touching the player

- A Bubble touches the player when its sphere overlaps the player's capsule: a line from 0.4 m to 1.6 m above the player's feet, thickened by 0.4 m (the player is 2.0 m tall). The capsule comes from prototype #9.
- A touch costs a Life and starts 1.5 s of invulnerability (`CONTEXT.md`, Life). The Bubble keeps moving; it is not popped or pushed.

### 1.9 Fairness limits for every kind

Every kind's numbers must keep these, so the Bubble invariants hold. The Level validator (#43) may check them on `BubbleKind` assets.

- **Pop window:** at apex, the Bubble's lowest point is at least 2.5 m above the ground it landed on, 0.5 m clear of the player's head. The player can then walk under any Bubble at the top of its bounce without being touched. (Since #163 the Rope fires at 45°, so the player no longer pops a Bubble from straight under it; they step back and fire.)
- **Rope reach** (restated in #163 for the arcing Rope): the Rope's arc ends on the ground 6.7 to 7.9 m ahead and is at most 3.7 m high (#183) (`docs/design/grass-levels.md`, The Rope), so it reaches a Bubble low in its bounce, not at its top. Every kind must therefore bring its lowest point back to the ground at least once every 4.0 s (the longest is a Giant Soap, 3.55 s) and must not stay off the ground at its apex. Ice Droplets, which slide on the ground, keep this too. Then every Bubble inside the Rope's range passes through the arc's height on every bounce. The old limit (top at apex under 14.5 m) is dropped: it was set for a Rope fired almost straight up.
- **No hiding:** a Bubble is never immune to the Rope. A future kind that needs temporary immunity must show a visible tell for the whole immune time.
- **Finite:** every starting Bubble leads to a bounded number of pops. The validator counts the worst case listed per kind.
- **Outrun:** no Bubble travels faster than the Fast step (4.5 m/s), whatever its kind, and split children included (1.5.2).

### 1.10 Look

Each kind has its own Bubble material (`docs/art-style.md`), and no two behaviors share a material. Every Bubble casts a Bubble shadow straight under it on the surface, whatever its kind.

### 1.11 Push factor

Wind gusts and other Hazards that push Bubbles give a push for a baseline Bubble. Each kind multiplies it by its **push factor**: Clay 0.5, baseline, Droplet, Ice Droplet and Ember 1.0, Soap 2.0. The gust strengths are set in the Wind design, not here.

## 2. The kinds at a glance

| Kind | Environment (introduced at Level 1) | Apex, sizes 1 / 2 / 3 / 4 | Bounce gravity | Split | Sizes allowed | Push factor | Material |
|---|---|---|---|---|---|---|---|
| Baseline | Grass | 3.5 / 5.0 / 6.5 / 8.0 m | 14 m/s² | 2 | 1-4 | 1.0 | Glossy rubber ball, bright colors |
| Clay | Earth | 2.5 / 3.0 / 3.5 / 4.0 m | 14 m/s² | 2 | 1-4 | 0.5 | Dirt clod with a rocky rim |
| Soap | Wind | 5.5 / 7.5 / 9.5 / 11.0 m | 7 m/s² | 2 | 1-4 | 2.0 | Translucent soap bubble |
| Droplet | Water | 3.5 / 5.0 / 6.5 m | 14 m/s² | 3 | 1-3 | 1.0 | Water droplet |
| Ice Droplet | Water | 3.5 / 5.0 / 6.5 m | 14 m/s² | 3 | 1-3 | 1.0 | Frosted ice droplet |
| Ember | Fire | 3.5 / 5.0 / 6.5 / 8.0 m | 14 m/s² | 2, into Cooled Embers | 1-4 | 1.0 | Molten candy with an ember glow |
| Cooled Ember | Fire (from Ember splits only) | 3.5 / 5.0 / 6.5 m | 14 m/s² | 2 | 1-3 | 1.0 | Dark candy crust, no glow |

All kinds use the radii in 1.1 and the speed steps in 1.3.

## 3. Baseline

The Grass Bubble and the Level 1 baseline of the Bubble invariants. A `BubbleKind` with no behavior class.

| Bubble size | Apex | Top at apex | Bounce lasts | Pops to clear |
|---|---|---|---|---|
| 1 | 3.5 m | 5.3 m | 1.41 s | 1 |
| 2 | 5.0 m | 8.0 m | 1.69 s | 3 |
| 3 | 6.5 m | 11.1 m | 1.93 s | 7 |
| 4 | 8.0 m | 14.4 m | 2.14 s | 15 |

- Bounce gravity 14 m/s². "Bounce lasts" is the time between two landings on flat ground.
- Everything else is section 1.
- "Top at apex" is apex + 2 x radius, with the radii doubled in #163.
- **What the player sees:** a glossy rubber ball bouncing at a steady height and rolling along one line around the Planet; popped, it bursts into two smaller balls that fan out ahead of it, wide for a hit in the middle, narrow for a hit on the side, slower after a head-on hit and faster after a hit from behind (1.5).
- **Checks:**
  - On flat ground, each size peaks at its apex (lowest point) within 0.1 m, on every bounce, and the time between landings matches "Bounce lasts" within 2 ticks.
  - A Bubble that lands on a 1.0 m hilltop peaks at its apex above the hilltop.
  - Changing a spawn from Slow to Normal changes its travel speed and leaves the bounce timing unchanged.
  - Popping a size-n Bubble gives two size-(n−1) Bubbles with the speed and fan of 1.5.2 and 1.5.3; their first rise peaks 0.4 x their apex above the split point.
  - Clearing one Giant takes exactly 15 pops.
  - Two Bubbles crossing each other pass through without changing course.

## 4. Clay (Earth)

Heavy: it bounces low, cannot climb slopes, rolls downhill and settles in valleys. The Earth Signature mechanic is Relief; Clay is the Bubble that reads it.

- **Apex:** 2.5 / 3.0 / 3.5 / 4.0 m for sizes 1-4, bounce gravity 14 m/s², so bounces last 1.20 / 1.31 / 1.41 / 1.51 s. Even a Small Clay keeps the 2.5 m pop window, so the player can stand under it, but only for about half a second per bounce.
- **Rolling.** At every landing, take the slope of the surface where it landed:
  - **Under 5°:** it travels on like a baseline Bubble, keeping its direction and speed.
  - **5° or more:** its travel direction turns to point straight downhill. If that turn is more than 90° (it was heading uphill), its travel speed halves, but never below 0.5 m/s.
- **Settling.** A Clay Bubble travelling at 0.5 m/s that lands on ground under 5° stops travelling. It then bounces in place at its apex until popped. From Normal speed it settles after its third uphill turn; from Slow after its second; from Fast after its fourth.
- **Split:** 2 children, as in 1.5, except that the impact rules (1.5.2) start from the speed step the Level gave the Clay spawn (never from a halved or zero speed), and the fan is centred on the parent's last travel direction. They then follow the rolling rules, so children of a settled Clay roll back down and settle again.
- Blocking Relief reverses a Clay Bubble as in 1.7; that reversal does not halve its speed.
- **Pops to clear:** as baseline (1, 3, 7, 15).
- **What the player sees:** a dirt clod that thuds low and fast, can't get up hills, rolls back down them and ends up bouncing on the spot at the bottom of a valley. Small Clay Bubbles are too low to walk under for most of their bounce.
- **Checks:**
  - On flat ground a Clay Bubble travels exactly like a baseline Bubble at the same speed step, with the Clay apex.
  - A Clay Bubble heading straight at a hill steeper than 5° turns back, at half speed, on its first landing where the slope is 5° or more.
  - A Clay Bubble spawned at Normal speed on a valley's rim ends bouncing in place on the valley floor (slope under 5°) and never travels again until popped.
  - Popping a settled Clay with a trail hit gives two children that travel at the spawn's speed step.
  - At its apex, a size-1 Clay Bubble's lowest point is 2.5 m above the ground.

## 5. Soap (Wind)

Light: it floats high and slowly, and gusts push it hardest.

- **Apex:** 5.5 / 7.5 / 9.5 / 11.0 m for sizes 1-4, bounce gravity 7 m/s² (half the baseline), so bounces last 2.51 / 2.93 / 3.29 / 3.55 s. A Giant Soap's top at apex is 17.4 m; it comes back to the ground every 3.55 s, inside the 4.0 s Rope reach limit (1.9).
- **Push factor 2.0:** a gust moves a Soap Bubble twice as far as a baseline Bubble.
- **Split:** 2 children, as in 1.5; the hop uses the Soap gravity, so it is slow too.
- **Pops to clear:** as baseline (1, 3, 7, 15).
- **What the player sees:** a see-through soap bubble that drifts high and hangs at the top of each bounce, giving lots of time to get under it, until the wind carries it away.
- **Checks:**
  - On flat ground each size peaks at its Soap apex within 0.1 m, and the time between landings matches within 2 ticks.
  - In the same gust, a Soap Bubble is pushed twice as far as a baseline Bubble (needs Wind Hazards).
  - A Giant Soap can be popped low in its bounce by a Rope fired from flat ground 5 m in front of it.

## 6. Droplet and Ice Droplet (Water)

A Droplet splits into 3. Its ice variant also slides along the ground after each landing.

### 6.1 Droplet

- **Sizes 1-3 only.** A Giant Droplet would need 40 pops and put 27 Bubbles on the Planet at once.
- **Apex and gravity:** baseline (3.5 / 5.0 / 6.5 m, 14 m/s²).
- **Split:** 3 children, leaving along the parent's travel direction and `α₃` either side of it (1.5.3: ±120° for a centre hit, down to ±60° for a graze), at the speed of 1.5.2, with the baseline hop.
- **Pops to clear:** 1, 4, 13. At most 1, 3, 9 alive at once from one starting Droplet.
- **What the player sees:** a water droplet that bursts into three smaller droplets flying out in a three-pointed star, tighter when it is hit on the side.
- **Checks:**
  - Popping a size-n Droplet with a trail hit through its centre gives three size-(n−1) Droplets, 120° apart, at the parent's speed.
  - Clearing one size-3 Droplet takes exactly 13 pops.
  - A `LevelDefinition` with a size-4 Droplet fails the Level validator.

### 6.2 Ice Droplet

- Everything in 6.1, with one change: **it slides after each landing.** When it lands, it stays on the ground, its lowest point touching the surface, and slides on along its great circle at its travel speed for 1.0 s (60 ticks). Then it bounces up to its apex as usual. It slides after every landing, including the first one after its spawn or its split hop.
- While sliding it can still be popped and still touches the player as usual. The player cannot get under it then, so it must be popped in the air or avoided.
- **Split:** 3 Ice Droplets, as in 6.1.
- **Pops to clear:** 1, 4, 13.
- **What the player sees:** a frosted droplet that skids along the ground after every landing, leaving a short frost trail, then hops back up.
- **Checks:**
  - After every landing, an Ice Droplet stays on the ground for 60 ticks (within 1 tick), moving at its travel speed, then bounces to its apex.
  - A Rope that touches a sliding Ice Droplet pops it.
  - Popping a size-n Ice Droplet gives three size-(n−1) Ice Droplets.

## 7. Ember and Cooled Ember (Fire)

An Ember grows one size if it is left alone, after a glow that warns the player.

### 7.1 Ember

- **Apex and gravity:** baseline (3.5 / 5.0 / 6.5 / 8.0 m, 14 m/s²).
- **Growth timer:** 10 s (600 ticks) from the moment the Ember appears (Level start) or last grew.
- **Tell:** for the last 3 s of the timer (from tick 420), the Ember's glow builds steadily from none to full. The glow is the only warning; there is no sound required by this doc.
- **Growth:** when the timer ends, the Ember becomes one size bigger: its radius becomes the next size's at once, its lowest point stays at the same height, and its next bounce uses the next size's apex. Its travel speed and direction do not change. Its timer restarts.
- **Size cap:** an Ember stops growing at size 4. A Giant Ember never glows.
- **Split:** popping an Ember of size 2 to 4 gives 2 **Cooled Embers** one size smaller (1.5). Popping a size-1 Ember makes it vanish.
- **Pops to clear:** at least 2^n − 1 for a size-n Ember, at most 15 (if it grows to Giant before the first pop). The Level validator counts 15 for every Ember spawn.
- **What the player sees:** a candy ember that slowly starts to glow brighter and brighter; if the player doesn't pop it in time, it puffs up one size. Popping it breaks it into dark, cooled pieces that no longer glow.

### 7.2 Cooled Ember

- A Cooled Ember behaves exactly like a baseline Bubble of its size: no timer, no glow, no growth. It only exists as a child of an Ember or another Cooled Ember.
- It has its own material, a dark candy crust with no glow, so the player can tell it will never grow.
- **Why:** if split children could grow back, a slow player could keep the Bubble count rising forever, which breaks the finite-Bubbles invariant.

### 7.3 Checks

- An Ember left alone grows one size after exactly 600 ticks, and again 600 ticks later, until size 4.
- Its glow starts at tick 420 of each timer and is at full strength at tick 600.
- A Giant Ember never glows and never grows.
- Popping a size-n Ember gives two size-(n−1) Cooled Embers, which never glow or grow, however long they are left.
- A size-1 Ember left until Giant then cleared takes exactly 15 pops; popped at once, 1 pop.

## 8. How QA checks the catalog

- Use the dev overlay (#42) and its tick counter. Heights and apex are read as the Bubble's lowest point above the surface where it landed.
- Each kind's **Checks** are run in a test Level (or a PrePush EditMode test on the Simulation) once that kind exists: baseline with #37 and #38, Clay with #62, the others with their Environments.
- Numbers match when within 0.1 m for heights, 2 ticks for timings, and 0.05 m/s for speeds, unless a check says otherwise.
- If a check fails because the number feels wrong in play rather than because the code is wrong, file it for the Game Designer, who retunes this doc.
