# Bubbling Bubble: Art style and visual identity

Decided in the grilling session for issue #13. Role agents (especially the 3D/Technical Artist) are bound by this sheet.

## Style

- **Toon with outlines.** Friendly, chunky, rounded shape language. Shared URP toon materials, palette-based, no textures beyond a palette atlas.
- **Tone:** playful with a bit of mischief. Saturated and friendly, never scary, sharp, dark or violent. Fire is lava candy and cartoon embers.
- The outline drawing technique is a Technical Director / performance-budget decision, not an art decision.

## Environments

| Environment | Planet look | Bubble material | Weather |
|---|---|---|---|
| Grass | Rolling green meadow, soft hills, flowers | Glossy rubber ball, bright colors | Drifting leaves, gentle clouds |
| Earth | Dirt, rock and clay, canyon ridges | Dirt-clod or clay with a rocky rim | Dust puffs, small rocks |
| Wind | Pale sky-island, grass and cloud tufts, windmills | Translucent soap bubble | Wind lines, spinning leaves |
| Water | Blue ocean planet, tiny islands (snow and ice variants allowed) | Water droplet or glassy bubble; snow and ice variants | Rain, ripples, splashes |
| Fire | Warm lava-candy terrain, glowing cracks | Molten-candy or ember-glow | Sparks, rising smoke puffs |
| Final | Patchwork Planet with a region of each Environment | Mix of all five | Rotating mix |

## Bubbles

- The bubble material changes per Environment (see table).
- Every distinct bubble behavior gets a visually distinct material; no two behaviors share a look. The Game Designer decides which materials signal gameplay rules.
- Cheap implementation: no real refraction or sorting-heavy transparency.

## Readability

- A bubble must stay clearly visible against its own Planet.
- **No unintended occlusion:** relief must never hide a live bubble or the player from the gameplay camera by accident.

## Topography

- Relief is authored as height data per Planet and is a level-design tool (deep valleys and ridges are allowed).
- Relief that blocks or bounces gameplay objects must look different from decorative relief.
- Exact relief height cap and terrain representation: decided by the Technical Director with the planet prototype (Blender-displaced mesh is the likely default).
- Which gameplay objects terrain affects: the player and bubbles (bubbles bounce off terrain, the player walks on it). Detailed rules belong to the Game Designer.

## Character and skins

- Any humanoid. Rigged with Mixamo, imported as a Unity Generic rig: all skins share one skeleton, so Humanoid retargeting is not needed and its extra CPU cost is avoided. Small committed clip set: idle, walk, fire, hit, win, lose.
- Bubbles and props are rigid or procedural, not skeletal.
- All skins share one skeleton and body proportions; a skin is a mesh, accessory, color or material swap. No skin may require a new rig. A default skin ships in the free part.
- Mixamo terms checked in #16: selling skins looks allowed as add-on content inside the game, never as raw files; keep local copies of every rig and animation. Details: `docs/monetization.md`.

## UI tone

- Chunky, rounded, high-contrast, icon-driven buttons with minimal text (pre-readers).
- Level select is a small map of the six Planets.
- The parental gate has its own plainer, more adult-looking style so children do not tap through it by habit.
- Fonts and screen flow wait for the UI/UX ticket.

## Limits and deferred decisions

- Pipeline limits are qualitative only: no textures beyond a palette atlas, a shared material set per Environment. Triangle and material numbers wait for the performance-budget ticket.
- First 3D/Technical Artist ticket: a Blender and Unity reference scene that every new asset is checked against.
