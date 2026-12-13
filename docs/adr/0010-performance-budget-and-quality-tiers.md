# 0010: Two quality tiers, Standard at 60 fps and Battery saver at 30 fps, against a fixed per-frame budget

**Status:** Accepted (#55, 2026-12-13). Adds to ADR 0003 and settles the resolution ADR 0009 left open.

## Context

The game targets a steady 60 fps on the iPhone 12 (the floor) and the Pixel 11, with URP mobile Forward, one toon shader with an inverted-hull outline pass and no real-time shadows (ADR 0003, ADR 0008). `docs/code-standards.md` promised a 30 fps battery-saver tier and left the triangle, draw-call and memory budgets to this Ticket. ADR 0009 kept the baked Planet mesh at 64 cells per cube face edge (49,152 triangles) until a budget said whether that fits.

The project still had Unity's six default quality levels (Fastest to Fantastic). Under URP almost none of their settings do anything (shadows, pixel lights, MSAA and soft particles come from the URP asset), so they were six names for one look. Phones also run at 30 fps unless `Application.targetFrameRate` asks for more, and nothing set it.

No device was measured for this ADR (device runs are the Client's, #124). The numbers come from the Grass reference scene and the six Grass Levels, counted in the Editor and timed on a desktop GPU at both phones' resolutions; see `docs/performance-budget.md`.

Options weighed:

1. **One tier.** Simplest, but breaks the battery-saver promise, and the only lever left on a hot phone would be the OS throttling us.
2. **Three or more tiers** picked by device model. Needs a device table we can't test, and our scene is small enough that the iPhone 12 floor should hold the full look.
3. **Two tiers, chosen by the player.** One full look at 60 fps everywhere, plus a player-chosen battery saver. Device-specific tuning can still come later through Adaptive Performance (first-party, ADR 0006) if device runs show throttling.

## Decision

- **Two quality levels**, replacing Unity's defaults, in this order (a `QualityTier`'s value is its quality level index):
  - `BatterySaver` (0): 30 fps, its own URP asset `MobileForward_BatterySaver` with render scale 0.75 and HDR off, 2 bone weights. Same renderer, toon shader, outlines and palette as Standard: the art direction never changes with the tier.
  - `Standard` (1): 60 fps, the default URP asset `MobileForward` at render scale 1.0, 4 bone weights. The default on every platform.
  - Neither has shadows or MSAA. Texture resolution and LOD are the same in both.
- **Boot applies the tier.** `QualityTiers.Apply` (`Bubbling.Platform.Quality`) sets the quality level, turns vsync counting off and sets `Application.targetFrameRate`. `BootEntry` applies Standard until a saved Battery saver setting exists (#143).
- **The per-frame budget** in `docs/performance-budget.md` is binding: frame time, triangles, draw calls, materials, textures and memory, all measured against the iPhone 12. An asset or Level over it needs a Ticket to bring it down, or an ADR to raise the budget.
- **The Planet mesh stays at 64 cells per cube face edge (49,152 triangles) for every Planet radius step.** The Planet's share of the triangle budget is 50,000 triangles. ADR 0009's open question is closed; a finer mesh needs this budget raised first.

## Consequences

- `ProjectSettingsTests` and `QualityTierTests` (PrePush) pin the two levels, their order, their pipelines, the platform defaults and the frame rates. A new tier is a new enum value, a quality level and a test change, together.
- Every URP asset change (a renderer feature, HDR, MSAA) now has to be made in both URP assets, or on purpose in one.
- The budget is unverified on devices until the #124 runs. If the iPhone 12 misses 60 fps in Standard, the first levers, in order: HDR off in Standard, render scale 0.9, outline pass off on the ground and props. Each is a settings change, not a format change.
- Battery saver halves the frame rate, but the Simulation still steps at 60 Hz (`TickAccumulator` runs two ticks a frame), so the game plays the same, only less smoothly.
