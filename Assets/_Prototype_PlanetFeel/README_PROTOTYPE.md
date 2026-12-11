# PROTOTYPE: Planet gameplay feel (issue #9)

Throwaway code. It answers one question and is never built on:

> On a spherical planet with radial gravity, how should the aim angle be adjusted on a touch screen
> (alongside drag-to-move and a fire button), how should the camera follow, and how do we keep
> bubbles readable and avoidable?

Lives only on the `prototype/9-planet-feel` branch. Only the verdict goes to master (CONTEXT.md / issue #9).

## Run

1. Open the project in Unity 6.3 (6000.3.30f1).
2. Open `Assets/_Prototype_PlanetFeel/PlanetFeel_PROTOTYPE.unity`. If it is missing, use the menu
   **Prototype > Build PlanetFeel scene**.
3. Press Play. Set the Game view to a landscape phone ratio (e.g. 2400x1080).

Everything (planet, player, bubbles, camera, HUD) is built in code by `PlanetFeel.cs`.

## Controls

- Touch: left half = floating move stick; right half = aim/fire/jump, depending on the **Aim** variant.
- Editor (mouse + keyboard): the mouse acts as one finger, so use **WASD** to move and the mouse on
  the right half for aiming. Also: Space = jump, F = fire, Q/E = aim angle, R = restart.

## Variants (buttons on the top bar)

| Bar button | Options |
|---|---|
| Aim | **DragRelease**: drag up/down on the right half sets the angle, release fires; separate Jump button. **SliderButton**: angle slider on the right edge, tap Fire. **HoldSweep**: hold Fire, the angle sweeps horizon to up and back, release fires. **SwipeJump**: like DragRelease, but a quick upward flick jumps (no Jump button): tests the jump-vs-aim conflict. |
| Cam | **Chase** (behind, slowly realigns to facing), **Side** (Bubble Trouble-style side view, never auto-rotates), **TopDown** (high, map-like), **LegacyLeash** (the legacy prototype's orbit: camera on a high sphere, follows only past a leash). |
| Arrows | Off / Nearest (the #10 rule: arrow to nearest bubble only when none on screen) / All off-screen bubbles |
| Shadow, Tether, Glow, Hills, Guide | Bubble ground shadow, vertical tether line, proximity glow, hide hills that occlude the player or a bubble, aim guide line |
| R, Speed, Lvl | Planet radius 12/20/30, bubble speed, starting bubble set |

Hills are decorative only (no collision), there to test occlusion.
