# 0007: Gameplay data assets live in the Simulation assembly

**Status:** Accepted (#100, 2026-12-12). Amends ADR 0002.

## Context

ADR 0002 lets `Bubbling.Simulation` use `UnityEngine` math types only. ADR 0005 makes each Level a `LevelDefinition` ScriptableObject and has EditMode tests, including the Level validator, load those assets directly. The Simulation is built from a `LevelDefinition`, and `Bubbling.Tests.EditMode` does not reference `Bubbling.Game`. So the asset type has to sit in an assembly both can see: Simulation or Platform.

#36 put `LevelDefinition` in `Bubbling.Simulation.Levels`. Platform would also compile, but then the Simulation could not take a `LevelDefinition` without referencing Platform, which reverses the one-way rule (Game → Platform → Simulation). `BubbleKind` (architecture.md, Extension hooks) has the same need.

## Decision

- **Gameplay data asset types live in `Bubbling.Simulation`**, next to the rules that read them: `LevelDefinition` now, `BubbleKind` and Loadout item data later.
- Such a type may derive from `ScriptableObject` and use `[SerializeField]`, `[CreateAssetMenu]` and serializable plain types. It is data only:
  - private serialized fields with read-only properties;
  - no Unity callbacks (`Awake`, `OnEnable`, `OnValidate`), no runtime state, nothing written to it during play;
  - no references to scenes, `GameObject`s, components, or art. Art and VFX references a Bubble kind needs (material, VFX prefab) go in a separate Game-side asset keyed by the kind, so Simulation never references art.
- The Simulation reads an asset only while building a `LevelSimulation` (or a behavior from its kind); after that it holds its own plain state.
- `ScriptableObject` is the only `UnityEngine.Object` type the Simulation may use. `MonoBehaviour`, `GameObject`, `Time`, `UnityEngine.Random`, PhysX and device input stay forbidden.

## Consequences

- EditMode tests and the Level validator load real Level assets without the Game assembly.
- The Simulation still runs without a scene; tests may also build a definition in memory with `ScriptableObject.CreateInstance`.
- A Level's YAML points at a Simulation script; moving the type later means keeping its `.cs.meta` GUID so assets don't lose their script.
- Art references for Bubble kinds need a second, Game-side asset; that is the price of keeping art out of the Simulation.
