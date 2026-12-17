# Bubbling Bubble: Level framework

Decided in the grilling session for issue #12. The Game Designer authors Levels against this sheet; exact layouts, Bubble counts and Par times are Game Designer Tickets.

**Scope for now:** Grass is designed in full and gets built and polished first. The other Environments have their identity and template fixed here; their Level-by-Level ladders are settled only once Grass is polished.

## Audience and teaching

- **Age band:** 6–8 (Apple Kids category).
- **Teaching is by Level design.** A new thing first appears where it cannot hurt the player yet. No coach character, no tutorial cards.
- **Text only when it is truly necessary**, and then very short. Icons first.

## Structure

- 6 Environments x 6 Levels = 36. Grass and Earth (12 Levels) are the Free levels.
- **Unlock:** linear. Clearing a Level unlocks the next; clearing an Environment's Level 6 opens the next Environment. Any cleared Level can be replayed at any time. No skipping ahead. Stars never gate progress.
- **Paywall:** just before Wind Level 1. On the Planet map, Wind is visible but locked.
- **Scenes:** every Level is its own Unity scene with its own Planet (radius, Relief, prop layout), so each Level has its own identity. Each Environment shares one art kit (palette, materials, props, Bubble materials): 6 kits, not 36.

## Signature mechanics

Each Environment is built around one signature system and introduces exactly one new Bubble behavior at its Level 1, with its own Bubble material.

| Environment | Signature mechanic | New Bubble behavior | Earned item |
|---|---|---|---|
| Grass | The baseline rules (move, fire, split, Bubble shadow, round Planet) | None: baseline Bubble (4 sizes, 1-to-2 split, fixed-apex bounce) | None: defaults only |
| Earth | Relief as gameplay: blocking ridges, valleys that trap Bubbles, hills that change bounces | **Clay:** heavy, low apex, rolls along Relief and settles in valleys | **Grip Boots** (Boots): no slowdown on steep Relief, and the player runs faster |
| Wind | Gusts and wind zones that push Bubbles and the player and change bounce heights | **Soap:** light, very high apex, pushed most by gusts | To brainstorm |
| Water | Water zones that slow the player, floating Bubbles, ice that slides | **Droplet:** splits into 3; ice variant slides instead of bouncing | To brainstorm |
| Fire | Hazards that hinder: heat vents, lava cracks | **Ember:** grows one size if left alone, with a visible glow building up first | To brainstorm |
| Final | Remixes only: patchwork Planet | None | None |

## Hazards and zones

- Hazards and zones **never cost a life**. They only hinder: push, slow, block or redirect.
- Only touching a Bubble costs a life, so "what hurt me?" always has one answer.

## Items

- One new item per Environment from Earth to Fire (4 in total), each tied to its Environment's signature mechanic.
- Each is introduced, forced in the Loadout, at its Environment's Level 3 (Twist), and free to choose afterwards.
- Grass uses the default Loadout only; the Final Environment adds no item. The Free levels therefore hold one earned item: Grip Boots.
- The Wind, Water and Fire items and the default Skill are left to a later item brainstorm.

## Level template

Every Environment except Final follows the same 6-step ladder:

| Slot | Name | Purpose |
|---|---|---|
| 1 | Introduce | The Environment's new thing appears where it is safe |
| 2 | Practice | Use it in a plain setting |
| 3 | Twist | A variation of it; the Environment's item is introduced here |
| 4 | Remix | Combine it with earlier Environments (Grass: combine the Grass basics) |
| 5 | Pressure | More Bubbles, more at once |
| 6 | Finale | A showpiece Level and the Environment's difficulty peak |

The Final Environment's structure is open (see Deferred).

## Difficulty

- **Curve:** a sawtooth. Each Environment's Level 1 is a breather easier than the previous Level 6, but each Environment's peak is higher than the last. Mechanics from later Environments bring the bigger challenges. The Final Environment's Level 6 is the hardest Level in the game.
- **Level length:** a fast run takes 30 s (early Grass) to 2 min (late game).
- **Difficulty levers** (the only knobs a Level designer turns to set difficulty):
  - Bubble count and starting sizes
  - Bubble speed and bounce apex
  - Planet radius, in a few steps (small, medium, large); a small Planet brings Bubbles round faster
  - Relief
  - Environment hazards, zones and mechanics
- **Not difficulty levers:** Loadout forcing (used to introduce items) and Par time (only sets the third Star). Levels have no Rope-length override: range belongs to the equipped Weapon.

## Cameras and UI flow

### Leash camera

Restated in #183 for the half-size Planets (6 / 10 / 15 m). The Leash camera (`CONTEXT.md`) sits on a sphere around the Planet's centre, looks at the centre, and follows the player once they pass the leash angle.

- **Distance from the Planet's centre:** 2.0 x Planet radius + 20 m. It was 2.5 x radius + 10 m.

| Planet | Camera from the centre | Above the surface | Was (before #183) | Highest Bubble top at apex in Grass | Clear above it |
|---|---|---|---|---|---|
| Small (6 m) | 32 m | 26 m | 28 m | 8.0 m (Medium, Grass 3) | 18 m |
| Medium (10 m) | 40 m | 30 m | 40 m | 11.1 m (Large, Grass 4) | 18.9 m |
| Large (15 m) | 50 m | 35 m | 55 m | 14.4 m (Giant, Grass 6) | 20.6 m |

- **Why:** halving the old formula's numbers would put the camera 10 to 25 m from the centre: under 5 m above the top of a Giant at apex, which would fill half the screen as it bounced under the camera. The new heights keep at least 18 m between the camera and the top of any Grass Bubble, so a Bubble bouncing right under the camera covers at most about a third of the view. The camera also sits closer to the surface than before, so the 2.0 m player is a little bigger on screen (4.4° of the 60° view on the Small Planet, 3.3° on the Large; it was 2.1° to 4.1°). On the Small Planet the whole Planet, 12 m across, fills about a third of the screen's height, which is the "smaller world" the Client asked for.
- **Leash angle:** stays 18°. On the half-size Planets that is 1.9 / 3.1 / 4.7 m of walking before the camera follows (it was twice that), which keeps the player near the middle of the closer view.
- Field of view 60°, unchanged.
- **Checks:** on each Planet step the camera is at the distance in the table (±0.1 m); in Grass 6 the Giant at apex, passing straight under the camera, never touches the near clip plane.

## UI flow: Level end

### Level cleared: the Cleared camera

Added in #163. The Client: "When a level is completed the camera should rush towards the player show the star results next to him." It replaces the flat "Level cleared" screen over the Leash view (#46). The Cleared camera is the camera move; the Stars it shows are the same 1 to 3 Stars as before (`CONTEXT.md`, Star).

**From the clear tick** (the tick whose event is Level cleared, the last Bubble popped):

- The Simulation stops stepping, as today. No Bubbles are left. A Rope still out vanishes on that tick. The last pop's burst and sound play out.
- **Input:** the Move stick and the Fire button do nothing from that tick; the player stops where they are and stands idle, facing as they were. The pause button, the Lives and Bubbles-left counters and the edge arrow hide on the clear tick.
- The Stars are saved on the clear tick, as today (Progress), so leaving at any point keeps them.

**Timeline** (seconds after the clear tick):

| Time | What happens |
|---|---|
| 0 to 0.25 s | **Hold.** The Leash camera stays still, so the last pop reads. |
| 0.25 to 1.15 s | **Rush.** The camera flies from its Leash spot to the end framing in 0.9 s, fast at first and settling softly (ease-out cubic on position and on the point it looks at). |
| 1.15 s | The "Level cleared" title appears at the top of the screen. |
| 1.15 to 1.75 s | **Stars.** The three Star slots appear beside the player one at a time, 0.3 s apart, each growing from nothing to full size in 0.2 s with a small overshoot. Earned Stars are lit, the others dim (as today). Each lit Star plays a chime. |
| 2.05 s | **Back to map** appears at the bottom centre of the screen; it, Space and Enter work only from now on. |

- **Skip:** a tap anywhere (or Space or Enter) before 2.05 s jumps to the end state: camera framed, all Stars shown, Back to map shown. That tap never presses Back to map itself.
- After 2.05 s nothing moves until Back to map is pressed, which returns to the Planet map as today.

**End framing:**

- The camera looks at the player from in front, along their facing, so the player faces the screen.
- It is 5.5 m from the player's chest (1.0 m above their feet), 20° above the player's horizon, with the Planet's up at the top of the screen. The Leash camera's field of view (60°) is kept: the 2.0 m tall player fills about a third of the screen's height.
- **The Stars beside the player:** a row of three Stars, each 0.7 m across with 0.2 m gaps (2.5 m wide), in the world and always turned to face the camera.
  - **Landscape:** centred 2.0 m to the player's left (screen right) and 1.6 m above their feet. The camera looks at the point midway between the player's chest and the row's centre, so both are framed: the player in the left half, the Stars in the right half.
  - **Portrait:** the row is too wide to sit beside the player, so it is centred 1.0 m above the player's head (3.0 m above their feet) and the camera looks at the point midway between the chest and the row.
- **Relief in the way:** if the ground rises above the line from the camera to the player's chest, the camera's height above the horizon goes up in 5° steps, to 60° at most, until it clears. The rush path never goes below 1.0 m above the ground; if the straight path would, that part of it is lifted to 1.0 m.
- **What the player sees:** the last Bubble bursts, the camera swoops down from high above to the player standing on the Planet, and three Stars pop up beside them, lit for each Star won.
- **Checks:**
  - From the clear tick, Move and Fire change nothing and the pause button is gone.
  - The camera reaches the end framing 1.15 s (±1 frame) after the clear tick and the Back to map button appears at 2.05 s.
  - The number of lit Stars beside the player matches the Stars saved for the attempt.
  - A tap during the rush shows the end state at once and does not leave the Level.
  - On the steepest Grass Relief (Grass 6), the player and the Stars are never hidden by a hill.
- **On the half-size Planets** (#183): the timeline and the end framing are unchanged, as they are set by the player's size, not the Planet's. On the 6 m Planet the ground curves away fast: the end camera ends 4.3 m above the ground under it, and the ground under the Stars is only 0.3 m below the flat. Behind the player the view goes past the Planet's horizon into the sky, which frames the player. The rush starts from the new Leash heights (26 to 35 m above the surface) and still lasts 0.9 s.

### Level failed

Unchanged: "Try again" shows over the Leash view (`CONTEXT.md`, Life).

## The 36 Levels

| Level | Slot | Challenge or mechanic | What it teaches |
|---|---|---|---|
| Grass 1 | Introduce | One medium Bubble on a large flat Planet; slow, starting far from the player. Practically unfailable | Move and fire |
| Grass 2 | Practice | Two Bubbles, gently rolling Relief (from here on, Relief rises Level by Level: #163) | Line up on a Bubble using its Bubble shadow |
| Grass 3 | Twist | Small Planet: Bubbles come round fast | The Planet wraps around; watch behind you |
| Grass 4 | Remix | Mixed starting sizes | Choose which Bubble to pop first |
| Grass 5 | Pressure | Several Bubbles at once, medium Planet | Manage many Bubbles |
| Grass 6 | Finale | One giant (size 4) Bubble that floods the Planet with splits | The full split chain |
| Earth 1 | Introduce | Deferred | Clay Bubble |
| Earth 2 | Practice | Deferred | Relief |
| Earth 3 | Twist | Deferred; Grip Boots forced | Grip Boots |
| Earth 4 | Remix | Deferred (with Grass) | |
| Earth 5 | Pressure | Deferred | |
| Earth 6 | Finale | Deferred | |
| Wind 1 | Introduce | Deferred | Soap Bubble |
| Wind 2 | Practice | Deferred | Gusts and wind zones |
| Wind 3 | Twist | Deferred; Wind item forced | Wind item |
| Wind 4 | Remix | Deferred | |
| Wind 5 | Pressure | Deferred | |
| Wind 6 | Finale | Deferred | |
| Water 1 | Introduce | Deferred | Droplet Bubble |
| Water 2 | Practice | Deferred | Water zones and ice |
| Water 3 | Twist | Deferred; Water item forced | Water item |
| Water 4 | Remix | Deferred | |
| Water 5 | Pressure | Deferred | |
| Water 6 | Finale | Deferred | |
| Fire 1 | Introduce | Deferred | Ember Bubble |
| Fire 2 | Practice | Deferred | Hazards that hinder |
| Fire 3 | Twist | Deferred; Fire item forced | Fire item |
| Fire 4 | Remix | Deferred | |
| Fire 5 | Pressure | Deferred | |
| Fire 6 | Finale | Deferred | |
| Final 1–6 | Deferred | Combinations of earlier Environments; Level 6 uses all five | Nothing new |

## Deferred

These wait until Grass is built and polished:

- The Level ladders for Earth, Wind, Water, Fire and Final, and whether the Final Environment drops the template for combinations that escalate.
- The item brainstorm: the Wind, Water and Fire items and the default Skill.

**Unapproved drafts from the session**, a starting point only:

- **Earth:**
  1. Clay Bubble rolls into an easy valley.
  2. Blocking ridges.
  3. Grip Boots, steep valleys.
  4. Baseline and Clay Bubbles together.
  5. Canyon network.
  6. Giant Clay Bubble in a crater.
- **Wind:**
  1. Soap Bubbles on a light breeze.
  2. Rhythmic gusts warned by wind lines.
  3. Strong gust zones.
  4. Gusts push Clay Bubbles over ridges.
  5. Moving wind zones.
  6. Giant Soap Bubble on a circling wind.
- **Water:**
  1. Droplet Bubbles on an island Planet.
  2. Slowing water zones.
  3. Swarm of small Droplets.
  4. Ice Droplets pushed by gusts.
  5. Scattered islands.
  6. Giant Droplet.
- **Fire:**
  1. One Ember.
  2. Heat vents and lava cracks.
  3. Several Embers at once.
  4. Wind fans Embers, ridges split the Planet.
  5. Many Embers.
  6. Giant Ember on a small Planet.
- **Final:**
  1. Grass + Earth.
  2. Wind + Water.
  3. Earth + Fire.
  4. Wind + Water + Fire.
  5. Earth + Water + Fire.
  6. All five.
