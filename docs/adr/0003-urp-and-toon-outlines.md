# 0003: URP with a shared toon shader and inverted-hull outlines

**Status:** Accepted (grilling #14, 2026-12-10). Amended by ADR 0008: the shader is hand-written HLSL, not Shader Graph.

## Context

The project is on the built-in render pipeline, which Unity is phasing out. The art style (#13) calls for toon shading with outlines, Bubble materials per Environment, no real-time shadows in gameplay (Bubble shadows are blob decals), and the iPhone 12 as the performance floor.

## Decision

- Switch to the Universal Render Pipeline with the mobile Forward renderer.
- One shared toon shader (hand-written HLSL with the outline as its own pass, ADR 0008), used by every gameplay material; Environment kits change parameters and palettes, not shaders.
- Outlines are inverted-hull meshes (a second, front-culled pass or shell), not a full-screen edge-detection effect.
- No real-time shadows in gameplay. Bubble shadows are blob decals or quads placed by the views.

## Consequences

- The Technical Artist remaps Blender exports onto the shared toon materials (as the #2 research already assumed).
- Outlines cost one extra pass per outlined mesh; the performance budget Ticket measures it on the iPhone 12 and Pixel 11.
- Moving off URP later would mean rewriting the shader and every material.
