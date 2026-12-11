# 0004: The Input System package with EnhancedTouch

**Status:** Accepted (grilling #14, 2026-12-10)

## Context

The controls (#9): a floating move stick on the left half of the screen, a fire zone on the right half, no jump, no aim. The prototype read touches with the old Input Manager (`Input.GetTouch`), which Unity is phasing out.

## Decision

- Use the `com.unity.inputsystem` package with EnhancedTouch for the floating stick and the fire zone, and keyboard plus mouse bindings for the Editor.
- Set Active Input Handling to the Input System only; the old Input Manager is turned off.
- Input is read in the Game layer and turned into a small per-tick input struct (move vector, fire pressed) that the Simulation consumes. The Simulation never reads devices.

## Consequences

- Tests and the dev overlay can feed input without a device.
- Any third-party code that calls `UnityEngine.Input` breaks; per ADR 0006 there should be none.
