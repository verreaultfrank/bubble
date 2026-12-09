# Research: Blender automation pipeline for agent-made 3D assets

Issue: verreaultfrank/bubble#2 (child of wayfinder map #1). Researched 2026-12-08.
Target: Unity 6.3 LTS (6000.3), mobile, iPhone 12 perf floor, no Mac, kids stylized low-poly.

## Bottom line

- Blender can be driven headless by an agent: `blender -b -P script.py` (bpy). Agent writes Python, runs it, exports, and can render previews to look at its own output. This is the recommended primary path.
- Export **FBX** for anything rigged or animated; **glTF/GLB via glTFast** is viable for static props. Unity natively reads FBX, not glTF.
- Do **not** commit `.blend` files for Unity to import directly. Unity shells out to an installed Blender, which breaks CI and the no-Mac/Windows-only machines that lack Blender.
- Realistic quality: good for stylized low-poly props, planets/terrain pieces, bubbles, simple toon materials. Weak for organic characters, auto-rigging and hand-quality animation (see Limits).
- Blender MCP is a convenience layer for interactive iteration, not required. Headless scripts are more reproducible and safer.

## 1. Driving Blender headless

- `-b` / `--background` runs without UI; `-P` / `--python <file>` runs a script; `-X` / `--factory-startup` skips the user startup file so local config does not change script behavior. Arguments run in the order given, so put the `.blend` file before options that depend on it (loading a file overwrites earlier settings). Source: Blender manual, Command Line Arguments (docs.blender.org/manual/en/latest/advanced/command_line/arguments.html) and Python API quickstart/tips pages.
- Blender can also be imported as a Python module (`bpy`), per "Blender as a Python Module" (docs.blender.org/api/current/info_advanced_blender_as_bpy.html); that module also ignores user startup/preferences by default.
- Practical agent loop: write script -> `blender -b --factory-startup -P gen.py -- <args>` -> export FBX/GLB -> render a PNG preview (headless render) -> inspect -> iterate.

## 2. Blender MCP (community)

Source: github.com/ahujasid/blender-mcp README.
- Blender add-on runs a JSON-over-TCP socket server inside a live Blender session (default `localhost:9876`); a separate MCP server relays tool calls. Needs Blender 3.0+, Python 3.10+, `uv`.
- Tools include `execute_blender_code` (arbitrary Python in Blender), `look`, `get_scene_info`, `generate_3d` (Hyper3D Rodin, Hunyuan3D, others), `search_assets`/`import_asset` (Poly Haven CC0, Sketchfab, Poly Pizza).
- Caveats from the README: not affiliated with Blender Foundation; `execute_blender_code` runs arbitrary code; the socket has no authentication or encryption (keep on localhost); optional `BLENDER_MCP_SAFE_MODE=1`; telemetry is opt-in; relicensed to GPL-3.0 at v2.4.0 (earlier MIT); complex tasks may time out and should be split; needs a GUI Blender session running.
- AI 3D generators and Sketchfab assets bring their own licensing/terms and typically output dense, un-retopologized meshes: check licenses and poly counts before shipping to kids' mobile.

## 3. Unity 6.3 import formats

- Unity natively reads `.fbx`, `.dae`, `.dxf`, `.obj`. Source: Unity 6.3 manual, 3D formats (docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-types/models/creating-dccassets/3d-formats). glTF is not listed as native.
- `.blend` is supported only as a proprietary format: "fail to import unless you have the corresponding 3D modeling software installed". Manual recommends FBX for production. Same page.
- glTF via package **Unity glTFast** (`com.unity.cloud.gltfast`, Unity-official; renamed from `com.atteneder.gltfast` at 5.2.0). Registers as default importer for `.gltf`/`.glb`; imports to prefabs. Sources: docs.unity3d.com/Packages/com.unity.cloud.gltfast@6.10/manual/ (features, ImportEditor).
  - Skins supported (max 4 joints/weights per vertex); morph targets import (no export); KHR_materials: clearcoat/unlit supported, several others partial or missing; Draco import/export via separate package, meshopt import only, KTX/Basis import via KtxUnity.
  - Animation imports through the **legacy Animation system**; Mecanim is only partial (clips are Mecanim-compatible but not assigned/played without extra work). This is the main reason to prefer FBX for animated characters.
  - A glTFast page excerpt says editor import does not yet support default Lit (URP/HDRP) / Standard materials in some form; verify against the exact installed version with a test import.
  - I could not confirm iOS/IL2CPP support from the features page (it does not mention them). Verify with a device build.
  - I did not find a 6.3-specific glTFast page; docs read were versions 6.10 and nearby.
- Unity Model Import (docs.unity.com .../importing/fbximporter-model): Scale Factor, Convert Units, Bake Axis Conversion exist (defaults not stated on that page); Read/Write off by default; Optimize Mesh default Everything; Weld Vertices on by default; Mesh Compression Off/Low/Medium/High; blend shapes import optional.
- Unity "Creating models for animation" (docs.unity.com .../creating-dccassets/using-humanoid-chars): FBX recommended; test-import against a 1 m cube to check scale; character feet on origin; weld/cap holes before skinning; limit to 4 skin influences per vertex (Unity default; Skin Weights importer setting raises it).

## 4. Blender export settings (FBX vs glTF)

Note: docs.blender.org returned HTTP 403 to the fetch tool; the Blender facts below come from search-result excerpts of the official manual/API pages, not full page reads. Re-verify option names against the installed Blender version's `bpy.ops.export_scene.fbx.get_rna_type()`.
- FBX exporter (docs.blender.org/manual/en/4.4/addons/import_export/scene_fbx.html; API: bpy.ops.export_scene): "Apply Scalings" modes include "FBX Units Scale" and default "All Local"; Forward/Up axes are configurable (manual: for Y-up apps use -Z Forward, Y Up); "Bake Animation" / "Key All Bones" options exist; the Apply Transform option is documented as experimental and "known to be broken with armatures/animations": avoid for rigged assets.
- Because axis/scale conversion is a classic source of rotated/100x-scaled models, the pipeline should include an automated import smoke test in Unity (scale vs 1 m cube, orientation) rather than trusting defaults.
- glTF exporter (docs.blender.org/manual/en/latest/addons/scene_gltf2.html): supports Principled BSDF and unlit/"shadeless" materials, shape keys as morph targets, skinning, keyframe animation (object transforms, pose bones, shape key values; material/light/camera animation-pointer support is experimental). Apply Modifiers prevents shape keys from exporting. glTF is Y-up natively.
- Materials: neither format carries Blender shader graphs. Expect only base color/metal/rough/normal/emission to survive; recreate toon/stylized shading as Unity URP materials/Shader Graph, bound by name after import. Bake or use flat vertex colors/small palette textures for low-poly style (design choice, not from docs).

## 5. Rigging and animation limits

- Unity Humanoid needs a >=15-bone, human-shaped skeleton with required bones mapped (Unity manual, Humanoid Avatar / creating models for animation); T-pose recommended; Generic rig only needs a root bone.
- Unity's mobile art tips (unity.com/how-to/mobile-game-optimization-tips-part-2): a Humanoid rig consumes 30-50% more CPU than an equivalent Generic rig; only use SkinnedMeshRenderer where needed (BakeMesh to freeze poses). For a kids' game with cute non-human or simple characters, prefer **Generic** rigs; use Humanoid only if retargeting shared animations is required.
- Blender scripting can build armatures and keyframes programmatically (bpy), so simple rigs (spine chain, wobble, squash/stretch, bone-parented bobbing) and procedural idle/walk loops are feasible for agents. Auto-weighting (`parent_set` with automatic weights) works on clean closed meshes but is not reliably production quality; expect artifacts at joints on organic shapes. (Agent-capability assessment: judgment, not a documented guarantee.)
- Realistic split: agents are strong at geometric/procedural assets (planets, rocks, trees, bubbles, props, vehicles, stylized creatures from primitives with modifiers). Organic characters with good topology, facial animation and nuanced animation need human artists or licensed/CC0 base assets (e.g. Poly Haven, Sketchfab, subject to license). Animation can also be done in Unity (Animator, procedural bone motion, shader-based wobble) which avoids Blender animation export limits.
- Shape keys/blend shapes: FBX and glTF both export them; glTFast imports but cannot export them. Unity importing blend shape normals needs smoothing groups in the FBX.

## 6. Mobile budgets (iPhone 12)

Official Unity sources give principles but **no authoritative per-asset triangle or bone budgets**.
- Unity says there is no fixed on-screen triangle maximum; more objects on screen means fewer triangles each (Unity Learn, 3D art optimization for mobile: triangle and polygon usage). Android's geometry guide cites a ~210k triangles/frame demo at ~30 fps as one reference point (developer.android.com/games/optimize/geometry); different hardware than iPhone 12.
- Frame budget: 33.3 ms at 30 fps, 16.6 ms at 60 fps (Unity mobile tips part 2).
- Draw calls: Unity 6.3 URP guidance prefers SRP Batcher and, where supported, GPU Resident Drawer (requires Forward+ and compute-capable APIs, not OpenGL ES); dynamic batching is no longer recommended (Unity 6.3 manual, "Choose a method for optimizing draw calls"). Use few shader variants and shared materials, so the SRP Batcher batches well. Prefer opaque materials; transparency (bubbles!) multiplies overdraw (Unity tips part 2), so keep bubble transparency cheap and screen coverage limited.
- Skin weights default 4 bones/vertex. No official bone count limit found.
- Working targets for the pipeline (heuristic, my recommendation, NOT from a primary source; validate by profiling on an actual iPhone 12): props 300-2k tris, characters 2k-8k tris with 20-40 bones, one shared atlas/palette texture (<=1024 px) per asset family, <=1-2 materials per asset, Read/Write off, and a whole-scene budget of a few hundred thousand tris. A test scene on device is needed to firm these up; iPhone 12 GPU specifics were not verified from Apple sources here.
- No Mac: iOS builds need a Mac/cloud build (e.g. Unity Build Automation) regardless; this does not affect the Blender->Unity asset path, but on-device profiling of the iPhone 12 floor requires such a build. Not researched here.

## 7. Recommended pipeline

1. Repo holds generator scripts (`tools/blender/*.py`), not just binaries; deterministic output given params.
2. Run `blender -b --factory-startup -P tools/blender/<asset>.py -- --out Assets/Art/<asset>.fbx`.
3. Export FBX (rigged/animated) or GLB (static props, if glTFast is adopted); apply modifiers, apply transforms outside FBX's experimental option, forward -Z / up Y, 4 influences max, no Blender-only materials.
4. Unity side: an AssetPostprocessor (or ModelImporter presets) enforcing scale, Read/Write off, compression, rig type Generic, URP material remap to shared toon material/palette.
5. Automated gates: triangle count, bone count, material count, bounds-vs-1m-cube check, and a headless Blender preview render for agent self-review.
6. Keep Blender MCP optional for interactive exploration only.

## Open questions / not verified

- Blender manual pages 403'd under the fetch tool; option-level facts rest on search excerpts. Verify with the installed Blender version (Blender 4.2 LTS vs 5.x have different FBX/glTF exporter details).
- glTFast exact 6.3 behavior with URP Lit materials, iOS/IL2CPP.
- Real iPhone 12 budgets: need an on-device profiling spike.
- Agent-produced auto-rig/animation quality: needs a prototype with a sample character.
