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

- Touch: left half = floating move stick; right half = tap to fire.
- Editor (mouse + keyboard): WASD to move, mouse click on the right half (or Space / F) to fire, R = restart.

## Round 2 (Client feedback on round 1)

Round 1 (commit 59ac3dc) offered 4 aim schemes, 4 cameras and several readability aids. The Client chose:

- **Aim:** no angle adjustment. The Rope fires at a fixed angle almost straight up (80° above the horizon, toward the facing).
- **Camera:** LegacyLeash only (camera on a high sphere looking at the Planet centre, follows past an 18° leash).
- **No jump.**
- **Turning:** instant, no speed-based turn limit, but a sharp direction change (over 20° at once) costs momentum: speed is multiplied by cos(angle), so 90° or a full reversal stops the player.
- **Shadows:** keep the blob shadow straight under each bubble (it helps line up under it); the sun no longer casts real-time shadows (they confused alignment).
- **Hills removed.**

Top-bar options left: off-screen arrows, tether, proximity glow, aim guide, planet radius, bubble speed, level, restart.
