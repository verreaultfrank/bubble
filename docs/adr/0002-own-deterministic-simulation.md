# 0002: Our own fixed-tick simulation in pure C#, not PhysX

**Status:** Accepted (grilling #14, 2026-12-10). Amended by ADR 0007: gameplay data asset types (`ScriptableObject`) may also live in Simulation.

## Context

The rules need exact behavior: a fixed-apex bounce, a Rope that pops the first Bubble it touches, Bubble invariants such as "every Level is winnable", Clay that rolls along Relief and settles in valleys. On a Planet, PhysX also needs custom radial gravity on every body and gives frame-rate-dependent, hard-to-tune bounces. Prototype #9 already ran its player, Rope and Bubbles as hand-written motion without Rigidbodies, and the feel was approved. The pre-push gate (#6) runs only EditMode tests, which cannot easily exercise physics.

## Decision

- **Gameplay runs in the Simulation:** plain C# classes in the `Bubbling.Simulation` assembly, with no `MonoBehaviour`, `GameObject`, `Time` or PhysX. It may use `UnityEngine` math types (`Vector3`, `Quaternion`, `Mathf`).
- **Fixed tick:** the Simulation steps at a fixed 60 Hz, driven by an accumulator in the Game layer. Views interpolate between the last two states. Pausing stops stepping. A run repeats exactly on the same device given the same input; cross-device determinism is not a goal.
- **Positions on the Planet** are a unit direction from the Planet's centre plus a height above the surface. Surface motion is rotation of the direction about an axis (great circles). Each object has a tangent frame (up, forward, right). The Planet's centre is the world origin. All of this lives in one static `SphereMath` class with full test coverage. No latitude/longitude.
- A Bubble's motion splits into sideways travel (angular velocity along a great circle) and a vertical bounce whose apex is set by its Bubble kind.
- Relief is a height function the Simulation samples (ADR 0005). Collisions (Rope against Bubble, Bubble against player, against blocking Relief) are simple shape tests in the Simulation.
- Unity physics is not used for gameplay. It may still be used for non-gameplay things (cosmetic props, UI raycasts).

## Consequences

- Simulation rules are testable in EditMode with tick counts ("after 120 ticks the Bubble is at its apex").
- A Level validator and, later, automated replays become possible.
- We write and own our collision and motion code; anything beyond spheres, capsules and the height function needs a new decision.
- Views (MonoBehaviours) only read Simulation state and pass input in; they never change gameplay state themselves.
