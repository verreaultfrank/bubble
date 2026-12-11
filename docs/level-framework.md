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

## The 36 Levels

| Level | Slot | Challenge or mechanic | What it teaches |
|---|---|---|---|
| Grass 1 | Introduce | One medium Bubble on a large flat Planet; slow, starting far from the player. Practically unfailable | Move and fire |
| Grass 2 | Practice | Two Bubbles, gentle hills | Line up under a Bubble using its Bubble shadow |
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
