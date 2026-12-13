# 0008: The shared toon shader is hand-written HLSL, and Art tooling has its own Editor assembly

**Status:** Accepted (#104, 2026-12-12). Amends ADR 0003.

## Context

ADR 0003 says the one shared toon shader is "authored in Shader Graph", with inverted-hull outlines as "a second, front-culled pass or shell". Shader Graph in URP 17 (Unity 6000.3) builds single-pass Lit or Unlit shaders: it cannot add a second pass with `Cull Front` to the same shader. A Shader Graph outline would need a second outline material on every outlined renderer (or a Renderer Feature that redraws them), which doubles the material slots the Technical Artist manages and the per-renderer setup in every scene.

#49 (PR #105) therefore wrote `Bubbling/Toon` (`Assets/Art/Shared/Shaders/Toon.shader`) by hand in HLSL: a `UniversalForward` toon pass, an `SRPDefaultUnlit` front-culled outline pass that can be turned off per material, and a `DepthOnly` pass. Every property sits in `UnityPerMaterial`, so it stays SRP Batcher compatible, and kits change only its parameters and palette. QA verified it on #49.

#49 also added `Bubbling.Art.Editor` (`Assets/Art/Editor/`): import rules, the Grass kit builder and the reference-scene capture. It is Editor-only and references none of our assemblies. Neither `docs/architecture.md` nor `AssemblyLayoutTests` listed it.

## Decision

- **The shared toon shader is hand-written HLSL**, one shader with the outline as its own front-culled pass. ADR 0003's "authored in Shader Graph" no longer applies; the rest of ADR 0003 stands (one shared shader, kits change parameters and palettes, inverted-hull outlines, no real-time shadows).
- The shader must stay SRP Batcher compatible (every material property in `UnityPerMaterial`), use only the URP shader library, and keep its pass `LightMode` tags (`UniversalForward`, `SRPDefaultUnlit`, `DepthOnly`) so URP's Forward renderer draws it without a Renderer Feature.
- A second shader needs an ADR, as before. Shader Graph stays allowed for one-off VFX shaders that need no outline.
- **`Bubbling.Art.Editor` is a separate Editor-only assembly** owned by the 3D/Technical Artist, for art import rules and art build tools under `Assets/Art/Editor/`. It references none of `Bubbling.Simulation`, `Bubbling.Platform`, `Bubbling.Game` or `Bubbling.Editor`, and none of them reference it. Tools that need gameplay types (Level tools, the Planet mesh bake) stay in `Bubbling.Editor`. `AssemblyLayoutTests` checks both rules.

## Consequences

- Upgrading URP may break the shader where a Shader Graph would have been regenerated; the URP upgrade (ADR 0006 pins the version) includes recompiling and checking it in the reference scene.
- Editing the shader needs HLSL, not a node graph. The Technical Artist owns it as art; its outline technique and pass count are a performance choice the Technical Director owns (the performance budget, #55, measures the outline pass).
- Art tooling stays in the Technical Artist's write path (`Assets/Art/`) and can change without touching gameplay assemblies; it can never use gameplay types, so anything that must read a `LevelDefinition` goes in `Bubbling.Editor`.
