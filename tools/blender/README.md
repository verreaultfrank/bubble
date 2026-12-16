# Blender pipeline

Every model in `Assets/Art/` is rebuilt by a script here, run headless (research #2). No `.blend` is committed.

## Grass kit (#49)

1. Meshes and palette (Blender 4.5, from the repo root):
   ```
   blender -b --factory-startup -P tools/blender/grass_kit.py
   ```
   Writes `Assets/Art/Grass/Grass_Palette.png`, `Assets/Art/Grass/Shaders/GrassPatches.hlsl` (the grass patch layout, #128),
   `Assets/Art/Grass/Models/*.fbx` and `Assets/Art/Reference/Models/Ref_Player.fbx`.
2. Materials, prefabs and the reference scene (Unity): **Bubbling > Art > Rebuild Grass Kit**, or batchmode
   `-executeMethod Bubbling.Art.Editor.GrassKitBuilder.Build`.
3. Screenshots and stats at the iPhone 12 resolution: **Bubbling > Art > Capture Grass Reference Scene**, or batchmode
   (with graphics) `-executeMethod Bubbling.Art.Editor.ReferenceSceneCapture.Run`. Output goes to
   `Assets/Art/Reference/Captures~/`, which Unity does not import.

## Grass patches (#128)

The Grass ground is bare soil with patches of grass. The patches are not meshes: `M_Grass_Ground` (keyword `_GRASS_PATCHES` of
`Bubbling/Toon`) draws them from a field over the Planet's directions, so they drape over any Planet mesh, the Reference Planet
or a Level Planet baked by **Bubbling > Bake Planet Mesh** (#44), with no floating edges or gaps. Blocking Relief is slot 1 of a
baked Planet and uses `M_Grass_PlanetBlocking`, so patches never cover it.

- Layout: `PATCH_KINDS` (count, lobe size and lobes per patch for large, medium and small patches) and `PATCH_SEED` in
  `grass_kit.py`. Each patch is a cluster of soft lobes; at most `PATCH_MAX_LOBES` (56) in all, because the shader loops over
  every lobe per ground pixel. Patch sizes are angles, so they scale with the Planet.
- Look: the swatches and field levels (edge band, core) are set in `GrassKitBuilder` (`M_Grass_Ground`).
- A baked Planet needs no UVs: Planet materials (keyword `_PLANET_SURFACE`) take their colour from one swatch and band blocking
  Relief by height above the Planet centre.

## Player and the default Skin (#50)

1. Mesh, skeleton, clips and palette (Blender 4.5, from the repo root):
   ```
   blender -b --factory-startup -P tools/blender/player.py
   ```
   Writes `Assets/Art/Characters/Player/Player.fbx` (mesh, skeleton and the clips Idle, Run and Fire) and
   `Assets/Art/Characters/Player/Skins/Player_Default_Palette.png`.
2. The default Skin's material, the Animator Controller, the `Player_Default` prefab and the reference scene (Unity):
   **Bubbling > Art > Rebuild Player**, or batchmode `-executeMethod Bubbling.Art.Editor.PlayerBuilder.Build`.
   The capture above then also writes `grass_reference_player.png`, a line-up of the three clips.

- The skeleton has Mixamo's bone names and hierarchy (`mixamorig:Hips` and so on) in Mixamo's T pose, imported as a
  Generic rig by `ArtImportRules` (everything under `Assets/Art/Characters/`). Every Skin shares it.
- Each body part is skinned rigidly to one bone (one influence per vertex). The parts overlap at the joints, so nothing
  tears and no auto-weighting is needed.
- The clips are keyframed by `player.py` (`idle`, `run`, `fire`); Idle and Run loop. A pose gives each bone an absolute
  rotation from the T pose, so a pose reads as "the left arm 75 degrees down, 30 degrees forward".
- The Animator Controller: `Speed` (float, m/s; Run above 0.1) and `Fire` (trigger; plays Fire once, then Idle).
- A colour Skin is another palette with the same slots (`SKIN_SLOTS`) and a copy of `M_Player_Default` that uses it.
  A mesh or accessory Skin is a new mesh skinned to the same skeleton.
- **Mixamo downloads.** None yet: Mixamo needs the Client's Adobe ID. Keep every file downloaded from Mixamo in
  `Assets/Art/Characters/Mixamo/` (Git LFS tracks `*.fbx`) with its source and date in a line here, and never ship
  them as raw files (`docs/monetization.md`).

## Rubber Bubble and its effects (#51)

1. Meshes and palette (Blender 4.5, from the repo root):
   ```
   blender -b --factory-startup -P tools/blender/bubble_kit.py
   ```
   Writes `Assets/Art/Grass/Bubbles/Bubble_Rubber_Palette.png`, `Assets/Art/Grass/Bubbles/Models/Bubble_Rubber.fbx` (the
   ball, 720 triangles) and the effect meshes `Vfx_ShardRed`, `Vfx_ShardStripe` (20 each), `Vfx_Puff` (80) and `Vfx_Ring` (288).
2. Materials, prefabs and the reference scene (Unity): **Bubbling > Art > Rebuild Rubber Bubble**, or batchmode
   `-executeMethod Bubbling.Art.Editor.BubbleKitBuilder.Build`. The capture above then also writes
   `grass_reference_bubbles.png` (the four sizes side on), `grass_reference_vfx.png` (a size-3 split at 0.04, 0.12 and
   0.28 s, then a last pop), `grass_reference_gameplay_split.png` (a split from the GameplayCamera) and
   `grass_reference_blink.png` (the player's flash phase).

- **The Bubble.** One mesh and one material, `M_Bubble_Rubber`, for all four sizes: the Bubble view scales the
  unit-diameter ball to its diameter (`BubbleRadii`), so its origin is at its centre, not on z = 0. The outline is in
  world units, so it is as thick on a size-1 Bubble as on a size-4. Gloss is the toon highlight of `Bubbling/Toon`
  (`_GlossStrength`), off on every other material. A Bubble stays upright in play, so its yellow stripe stays level.
- **The effects.** `Vfx_BubblePop` (children `Shards` and `Ring`) plays on BubblePopped; `Vfx_BubbleSplit` (child
  `Puffs`) plays on BubbleSplit, which comes with the pop of every size 2 to 4. A last pop has no puffs, so a split and a
  last pop read apart. Each is placed once per Level: a pool of world-space particles, always playing, emitting nothing
  of its own. A view plays an effect by placing the pool at the event's position, upright on the Planet, scaled to the
  Bubble's diameter (only the emitter shape scales), then emitting: `ShardsPerSize` shards (6, 8, 10, 12), one ring with
  `startSize` = the diameter, and for a split `PuffsPerSize` puffs (5, 6, 8). `BubbleKitBuilder.Emit` does exactly that,
  for the capture. No gravity (it would point the wrong way off the top of the Planet): drag slows the particles, and
  they shrink to nothing, so the effects are opaque, with no blending or overdraw.
- **The blink.** `_FlashAmount` of `Bubbling/Toon` lerps the lit colour to `_FlashColor` (white). The player's blink
  alternates its flash phase (`BubbleKitBuilder.BlinkFlashAmount`, 0.65) with its normal look, so the player is never
  hidden while invulnerable. Set it on a copy of the Skin's material made once at setup, so every Skin blinks.

## Grass Levels (#52)

1. Layout, Blender and scenes, in one step (Unity): **Bubbling > Art > Dress Grass Levels**, or batchmode
   `-executeMethod Bubbling.Art.Editor.GrassLevelDresser.DressAll`. For each Grass scene it bakes the Planet, gives it
   `M_Grass_Ground_Grass<n>` (a copy of `M_Grass_Ground` with its own `_PatchRotation`, so no two Levels show the same
   patches) and removes the placeholder Stones and Flowers. It lays out the Level's props from a seeded layout in
   `GrassLevelDresser.Layouts` and writes `tools/blender/grass_levels.json` (each prop's kit mesh and its matrix into the
   Planet's unit-diameter space). It then runs Blender on `grass_levels.py`, which rebuilds those props with
   `grass_kit.py`'s builders and joins each Level's into `Assets/Art/Grass/Models/Levels/Grass<n>_Dressing.fbx`. Last, it
   checks each FBX against the mesh the layout makes (triangles and bounds, so an axis slip fails loudly) and puts it on
   the Planet as the child `Dressing`, with `M_Grass_Props`. Blender is found at `BLENDER`, or the default 4.5 install.
   By hand: `blender -b --factory-startup -P tools/blender/grass_levels.py` from the repo root, then dress again.
2. Screenshots and stats (with graphics): **Bubbling > Art > Capture Grass Levels**, or
   `-executeMethod Bubbling.Art.Editor.GrassLevelDresser.CaptureAll`. It writes `grass<n>_dressed.png` (the gameplay
   camera at the player start), `grass<n>_dressed_oblique.png` and `grass_levels_stats.txt` to
   `Assets/Art/Reference/Captures~/`.

- **One renderer per Level.** The dressing is one mesh, so it costs one toon and one outline pass, whatever its prop
  count. `DressingTriangleCap` (30,000) stops a layout before it reaches the 40,000 dressing budget (ADR 0010).
- **Flowers and bushes only.** No Trees: the camera looks straight down on the player and a canopy would hide them. No
  Mushrooms: their red caps read as the player's cap. Props keep clear of the player start, and Grass has no blocking
  Relief, so nothing in the dressing looks blocking.
- **The JSON is generated.** Change a Level's layout in `GrassLevelDresser.Layouts`, never the JSON.

## Rules the scripts follow

- Colour comes only from the palette atlas: each part's UVs sit in the centre of one 8 px swatch (8 x 8 grid). Add a colour by filling a free slot in `PALETTE`; never move an existing one, or every mesh's colours shift.
- Shapes are chunky and smooth-shaded, so the inverted-hull outline of `Bubbling/Toon` does not split at hard edges.
- Static meshes go in `Assets/Art/<Environment>/Models/`, where `ArtImportRules` imports them without materials, cameras, lights or animation. Rigged models go in `Assets/Art/Characters/`, where `ArtImportRules` imports them as Generic rigs and bakes the axis conversion; never use the FBX exporter's `bake_space_transform` with an armature.
- Units are metres; each piece stands on z = 0 in Blender (y = 0 in Unity) and is placed along the Planet's normal. Bubbles and effect meshes are the exception: unit diameter, centred on their origin.
