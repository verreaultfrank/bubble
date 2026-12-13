# 0009: Baked Planet meshes are binary files in Git LFS, at 64 cells per cube face

**Status:** Accepted (#122, 2026-12-13). Adds to ADR 0005. ADR 0010 confirms the 64-cell resolution against the performance budget.

## Context

ADR 0005 has an Editor tool bake each Level's Planet mesh from its Relief features. `PlanetMeshBaker` (#44) writes `<Level>_Planet.asset` next to the `LevelDefinition`: a cube-sphere with 64 cells along each cube face edge, 25,350 vertices and 49,152 triangles. The project forces text serialization, so each file was about 1.8 MB of YAML whose vertex and index data are long hex strings. A rebake rewrites the whole file, the diff tells a reviewer nothing, Smart Merge can't merge it, and 30+ Levels would add tens of megabytes to the Git history on every rebake round.

Options weighed (#122):

1. **Lower the resolution.** Shrinks the file but not the problem, and makes the sawtooth edge on blocking Relief (#132) worse.
2. **Generate the mesh at load** from the Relief (it is deterministic). No file at all, but every Level load on the phone pays about 125k height evaluations, the Editor scene shows Unity's sphere until Play unless the Planet also builds itself in edit mode, and the reference scene and Grass patches would need a runtime hook. It moves the bake from an Editor tool into `Bubbling.Game`.
3. **A different mesh format** (`.obj` or `.fbx` from the baker). Needs a writer and an importer pass, and Unity's model importer would recompute or reorder data we bake on purpose (two submeshes, slope normals that hide the cube seams).
4. **Binary serialization of the same Unity Mesh, in Git LFS.** Keeps the bake, the edit-time preview and every reference; about half the bytes, and none of them in the Git history.

## Decision

- **The baked Planet mesh is stored binary.** Its file holds a `BakedPlanetMesh` ScriptableObject (`Bubbling.Game.Levels`), marked `[PreferBinarySerialization]`, with the Mesh as a sub-asset. Unity then writes the whole file binary even though the project forces text. Scenes and tools reference the Mesh, never the container; `AssetDatabase.LoadAssetAtPath<Mesh>(path)` still finds it.
- **The path stays** `<Level>_Planet.asset` next to the `LevelDefinition`. A rebake overwrites the Mesh in place, so the file's GUID and the Mesh's file ID never change after the first bake.
- **Git LFS stores it:** `.gitattributes` routes `Assets/Levels/**/*_Planet.asset` to LFS, without text or eol conversion and without UnityYAMLMerge. Its `.meta` file stays text.
- **Resolution stays 64 cells per cube face edge** (`PlanetMeshBaker.DefaultResolution`) for every Planet radius step: 25,350 vertices (16-bit indices) and 49,152 triangles, in one draw call per submesh. It keeps the blocking edge fine enough for #132 to smooth. The performance-budget Ticket may lower it per radius step; that is a constant and a rebake, not a format change.
- A baked mesh is still a build product of the `LevelDefinition`: rebake it after changing Relief features (ADR 0005). The Simulation never reads it.

## Consequences

- Each Planet mesh is about 0.9 MB in LFS instead of 1.8 MB of YAML in Git, and a rebake adds no bytes to the Git history. Every clone and CI checkout needs Git LFS, as it already does for art (the Android workflow checks out with `lfs: true`).
- A Planet mesh diff is no longer readable. Review the `LevelDefinition` diff instead; the mesh follows from it.
- Two branches that rebake the same Level conflict on a binary file: take either side and rebake. One Ticket at a time owns a Level, as for its scene.
- Moving from the text Mesh changed the Mesh's file ID once, so the Level scenes and the Grass reference scene were rewired in #122.
- Generating the mesh at load stays possible later, if many Planets or per-device resolution make storage the bigger cost.
