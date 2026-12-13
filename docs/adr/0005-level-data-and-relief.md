# 0005: Level data in LevelDefinition assets; Relief as analytic features

**Status:** Accepted (grilling #14, 2026-12-10). ADR 0009 adds how the baked Planet mesh is stored: binary, in Git LFS.

## Context

#12 fixed one Unity scene and one unique Planet per Level, with one art kit per Environment. The Simulation (ADR 0002) must load a Level and be tested without opening a scene. Relief is a level-design tool, and blocking Relief must be told apart from decorative Relief (#13). The Game Designer authors Levels as data once the authoring tool exists.

## Decision

- **One `LevelDefinition` ScriptableObject per Level** holds all gameplay data:
  - Environment and Planet radius step (small, medium, large)
  - Relief features (below)
  - Bubble spawns: Bubble kind, size, start direction and height, initial travel direction and speed
  - Hazards and zones
  - Par time
  - Loadout rules: forced and locked items per Slot, and items introduced at the Level's start
- **The Level scene holds art only**, plus one entry component that references its `LevelDefinition`. The Simulation is built from the asset, never from scene objects.
- **Relief is a list of analytic features** in the `LevelDefinition`: hill, ridge along a great-circle arc, valley, crater. Each has a position, size, height and a `blocking` flag. The Planet's height function is the sum of the features. An Editor tool bakes the Planet mesh from it; the art kit gives blocking features a blocking look.
- A painted heightmap may be added later for decorative detail only; it never affects gameplay.

## Consequences

- Level changes are small, reviewable YAML diffs.
- EditMode tests, including the Level validator, load `LevelDefinition` assets directly.
- Relief shapes are limited to the feature types we implement; a new shape is a code change.
- Scene and asset must stay paired; the Level validator checks that each Level scene points at a `LevelDefinition` and vice versa.
