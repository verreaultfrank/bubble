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

## Rules the scripts follow

- Colour comes only from the palette atlas: each part's UVs sit in the centre of one 8 px swatch (8 x 8 grid). Add a colour by filling a free slot in `PALETTE`; never move an existing one, or every mesh's colours shift.
- Shapes are chunky and smooth-shaded, so the inverted-hull outline of `Bubbling/Toon` does not split at hard edges.
- Static meshes go in `Assets/Art/<Environment>/Models/`, where `ArtImportRules` imports them without materials, cameras, lights or animation. Rigged models go in `Assets/Art/Characters/`, where `ArtImportRules` imports them as Generic rigs and bakes the axis conversion; never use the FBX exporter's `bake_space_transform` with an armature.
- Units are metres; each piece stands on z = 0 in Blender (y = 0 in Unity) and is placed along the Planet's normal.
