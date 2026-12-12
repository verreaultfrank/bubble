# Blender pipeline

Every model in `Assets/Art/` is rebuilt by a script here, run headless (research #2). No `.blend` is committed.

## Grass kit (#49)

1. Meshes and palette (Blender 4.5, from the repo root):
   ```
   blender -b --factory-startup -P tools/blender/grass_kit.py
   ```
   Writes `Assets/Art/Grass/Grass_Palette.png`, `Assets/Art/Grass/Models/*.fbx` and `Assets/Art/Reference/Models/Ref_Player.fbx`.
2. Materials, prefabs and the reference scene (Unity): **Bubbling > Art > Rebuild Grass Kit**, or batchmode
   `-executeMethod Bubbling.Art.Editor.GrassKitBuilder.Build`.
3. Screenshots and stats at the iPhone 12 resolution: **Bubbling > Art > Capture Grass Reference Scene**, or batchmode
   (with graphics) `-executeMethod Bubbling.Art.Editor.ReferenceSceneCapture.Run`. Output goes to
   `Assets/Art/Reference/Captures~/`, which Unity does not import.

## Rules the scripts follow

- Colour comes only from the palette atlas: each part's UVs sit in the centre of one 8 px swatch (8 x 8 grid). Add a colour by filling a free slot in `PALETTE`; never move an existing one, or every mesh's colours shift.
- Shapes are chunky and smooth-shaded, so the inverted-hull outline of `Bubbling/Toon` does not split at hard edges.
- Static meshes go in `Assets/Art/<Environment>/Models/`, where `ArtImportRules` imports them without materials, cameras, lights or animation. Rigged models (the player, #50) need their own folder and rule; never use the FBX exporter's `bake_space_transform` with an armature.
- Units are metres; each piece stands on z = 0 in Blender (y = 0 in Unity) and is placed along the Planet's normal.
