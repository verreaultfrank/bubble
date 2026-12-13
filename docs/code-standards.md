# Bubbling Bubble: Code standards

Decided in the grilling session for issue #14. The Technical Director enforces these in review. Architecture is in `docs/architecture.md`; hard-to-reverse choices are in `docs/adr/`.

## C# style

Microsoft C# conventions with Unity adjustments, enforced by `.editorconfig` at the repo root.

- `PascalCase` for types, methods, properties, events, constants and public members.
- `_camelCase` for private fields; `camelCase` for locals and parameters.
- Serialized fields are `[SerializeField] private`, never public fields.
- One type per file; the file is named after the type.
- Namespaces match folders under `Bubbling.*`.
- Interfaces start with `I`.
- `var` when the type is obvious from the right-hand side.
- Braces on their own lines; four-space indentation.
- Names use the `CONTEXT.md` glossary terms (`Bubble`, `Rope`, `Planet`, `Relief`, `Loadout`...), not synonyms.
- Comments explain why, not what. Public Simulation APIs get a one-line `///` summary.

## Architecture rules

- Gameplay state lives only in `Bubbling.Simulation` (ADR 0002). MonoBehaviours read state and pass input in; they never change gameplay state.
- `Bubbling.Simulation` uses no `MonoBehaviour`, `GameObject`, `Time`, `Random` from `UnityEngine`, PhysX or device input. Randomness, if needed, comes from a seeded generator passed in.
- Gameplay data asset types (`LevelDefinition`, `BubbleKind`) are `ScriptableObject`s in Simulation and hold data only: private serialized fields, read-only properties, no Unity callbacks, no scene or art references (ADR 0007).
- Assembly references point one way: Game → Platform → Simulation.
- No singletons besides the Boot services; dependencies are passed explicitly. No `FindObjectOfType`, `GameObject.Find` or `SendMessage`.
- Gameplay data comes from `LevelDefinition` and `BubbleKind` assets, not hard-coded numbers in code or scenes.
- Player-facing strings come from the `Strings` table.
- Debug code sits behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.

## Performance rules

Target: a steady **60 fps on iPhone 12** in the Standard quality tier, with a 30 fps Battery saver tier (ADR 0010). The frame, triangle, draw-call and memory budgets are in `docs/performance-budget.md`; an asset or Level over one needs a Ticket or an ADR.

- No per-frame heap allocations in gameplay code (no LINQ, closures, string building or `new` of reference types in `Update` or `Step`).
- Pool Bubbles, Rope segments and VFX; never `Instantiate`/`Destroy` during play.
- No `Find`, `GetComponent` or `Camera.main` in per-frame code; cache references at setup.
- No real-time shadows in gameplay.
- All Bubbles of an Environment share one material, drawn with GPU instancing; per-Bubble variation goes through instanced properties.
- Profile on a device before claiming a performance fix.

## Dependencies

- Unity first-party packages and Unity IAP only. Anything else needs an ADR (ADR 0006).
- Editor 6000.3.30f1 and all package versions pinned. Manifest changes come only from a Technical Director upgrade Ticket.

## Tests

- Simulation code is written test-first.
- Every test is EditMode, in `Bubbling.Tests.EditMode`, with the `PrePush` category.
- Test names read as behavior: `Bubble_SplitsIntoTwoSmaller_WhenPopped`.
- Tests use tick counts, never wall-clock time.

## Review checklist

The Technical Director checks every code PR against:

- [ ] Follows the architecture rules above; no gameplay state in MonoBehaviours.
- [ ] Assembly references point one way; no new package without an ADR.
- [ ] New Simulation behavior has PrePush tests, and the gate passes.
- [ ] No per-frame allocations or lookups in gameplay code; pooled objects.
- [ ] Data in assets, strings in the `Strings` table, glossary names used.
- [ ] `.editorconfig` produces no warnings.
- [ ] Any hard-to-reverse choice has an ADR; small ones are listed as Assumptions.
