# Bubbling Bubble: Performance budget and quality tiers

Set in #55, recorded in ADR 0010. The Technical Director owns this doc. The performance rules for code are in `docs/code-standards.md`.

The **iPhone 12** (A14, 1170 x 2532) is the floor: every budget below is for it, in the Standard tier. The **Pixel 11** (about 1080 x 2400) is faster and must meet the same budget. A Level or asset over a budget needs a Ticket to bring it down, or an ADR to raise the budget.

## Quality tiers

Two quality levels, in this order. `QualityTier` (`Bubbling.Platform.Quality`) names them; its value is the quality level index. Boot applies one with `QualityTiers.Apply`.

| | `BatterySaver` (0) | `Standard` (1) |
|---|---|---|
| Target frame rate | 30 fps | 60 fps |
| URP asset | `MobileForward_BatterySaver` | `MobileForward` (the default pipeline) |
| Render scale | 0.75 (878 x 1899 on the iPhone 12) | 1.0 |
| HDR | Off | On |
| Bone weights | 2 | 4 |
| Default on | Nothing; the player picks it | Every platform |

Both tiers keep the same renderer (Forward), the toon shader with its outline pass, the palettes, texture resolution and LOD. Neither has real-time shadows or MSAA. The Simulation steps at 60 Hz in both; at 30 fps the frame runs two ticks.

Battery saver turns off, compared with Standard: half the frames, 44% of the pixels (render scale 0.75), the HDR colour buffer, and the third and fourth bone weight on the player. The look is the same, only softer.

## Frame budget (iPhone 12, Standard)

| | Budget | Notes |
|---|---|---|
| Frame | 16.7 ms (60 fps) | Held for a 10-minute session, after the phone warms up |
| CPU main thread | ≤ 10 ms | Simulation step ≤ 1 ms for the 1 to 5 ticks of a frame; views, animation, HUD and audio ≤ 5 ms |
| CPU render thread | ≤ 6 ms | |
| GPU | ≤ 12 ms | Leaves about 4 ms for thermal throttling |
| Per-frame GC allocation | 0 bytes in gameplay | `docs/code-standards.md` |
| Level load (Planet map to first frame) | ≤ 2 s | |

## Scene budget (one Level on screen)

Triangles count each mesh once ("one pass"). The outline pass draws an outlined mesh a second time, so "drawn" counts it twice.

| | Budget |
|---|---|
| **Triangles, one pass** | **≤ 150,000** |
| Triangles drawn, outline passes included | ≤ 250,000 |
| Planet mesh (ground and blocking Relief) | ≤ 50,000: the baked Planet is 49,152 at 64 cells per cube face edge, for every Planet radius step (ADR 0009, ADR 0010) |
| Environment dressing (grass patches, props, Stones, Flowers, Relief pieces) | ≤ 40,000 |
| Player | ≤ 8,000 triangles, ≤ 40 bones, 4 bone weights |
| One Bubble | ≤ 1,000 triangles; one shared mesh per Bubble kind, GPU instanced |
| All Bubbles | ≤ 24,000 (24 at once) |
| VFX and HUD | ≤ 10,000 |
| Draw passes in the world (toon + outline), Bubbles included | ≤ 100 |
| HUD draw calls | ≤ 20 |
| Materials | ≤ 10 per Level; one shader (`Bubbling/Toon`) plus VFX shaders |
| Transparent layers | At most 2 over any pixel (Bubbles and VFX); no full-screen transparent quads |
| Real-time lights | One directional light; no additional lights |

## Memory and size budget

| | Budget |
|---|---|
| App resident memory, in a Level | ≤ 400 MB (the iPhone 12 has 4 GB) |
| Textures | ≤ 64 MB; palette textures and atlases ≤ 1024 x 1024, ASTC on both platforms |
| Meshes | ≤ 32 MB |
| Audio | ≤ 32 MB in memory; music streams |
| Download size | ≤ 150 MB per store (under the App Store's 200 MB cellular limit) |

## Measured (documented profile, 2026-12-13)

No device was measured yet; device runs are the Client's (#124). These numbers come from the Editor: triangles and draw passes counted per renderer on master e251a08, timed on a desktop RTX 3060 at each phone's resolution (camera render, 300 frames).

| Scene | Triangles, one pass | Drawn with outlines | World draw passes | Materials | Most Bubbles at once |
|---|---|---|---|---|---|
| Grass reference scene (`Assets/Art/Reference/GrassReference.unity`) | 129,652 | 172,874 | 43 | 5 | none |
| Grass 1, 3, 5, 6 (Unity sphere Planet, placeholder dressing) | 23,832 | 23,832 | 85 | 7 | 2 to 8 |
| Grass 2, 4 (baked Relief Planet) | 72,216 | 72,216 | 86 | 7 | 4 and 7 |

- The reference scene shows two Planets (the baked ReliefTest Planet, 49,152, and the kit's reference Planet, 20,480), five copies of the player (5,692 each, 23 bones) and the Grass kit (11,080). One gameplay view of it (one baked Planet, the kit, one player) is about 66,000 triangles, under half the budget.
- In the Grass Levels the placeholder dressing (about 80 primitives: Stones as cubes, Flowers as spheres) adds about 21,400 triangles on top of the Planet. The Bubbles are still Unity spheres (768 triangles, under the Bubble budget), and the placeholder materials draw no outline. Once the Grass art lands (#52) the outline pass adds about a third.
- Every scene is within every budget. The Grass Levels are the closest, on world draw passes: 85 before Bubbles, 93 with Grass 5's eight. Almost all of them are the placeholder dressing, one renderer each; #52, which dresses these scenes, has the budget note to keep the world under about 50 passes before Bubbles.
- Desktop timing is a sanity check only. The reference scene took 1.9 ms per frame on an idle machine (#50). On this run, with other Unity instances sharing the GPU, every scene took 2.5 to 10 ms in Standard and 2.5 to 7 ms in Battery saver. Nothing points to a GPU cost that the iPhone 12 can't carry, but only a device run can say so.

### Grass Levels dressed (#52, 2026-12-16)

Counted in the Editor by **Bubbling > Art > Capture Grass Levels** (`Assets/Art/Reference/Captures~/grass_levels_stats.txt`), before Bubbles spawn. Each Grass Planet is now a baked mesh (49,152 triangles), and its dressing is one renderer of Grass kit flowers and bushes.

| Level | Triangles, one pass | Of them dressing | World draw passes | Materials |
|---|---|---|---|---|
| Grass 1 | 83,816 | 28,172 | 9 | 5 |
| Grass 2 | 83,380 | 27,736 | 9 | 5 |
| Grass 3 | 69,456 | 13,812 | 9 | 5 |
| Grass 4 | 80,528 | 24,884 | 9 | 5 |
| Grass 5 | 70,988 | 15,344 | 9 | 5 |
| Grass 6 | 83,928 | 28,284 | 9 | 5 |

- World draw passes went from 85 to 9 before Bubbles (the budget note on #52 asked for under about 50). The whole dressing is 2 of them, its toon pass and its outline, however many props it has.
- Every dressing is under `GrassLevelDresser.DressingTriangleCap` (30,000), which stops a layout well inside the 40,000 dressing budget. A kit flower is about 550 triangles and a bush 1,150, so the Levels are sparse; a lower-poly Level flower would allow denser drifts.

## How to measure on a device

Used for #124, and again whenever an Environment's art lands.

1. Build a Development build (with the Profiler on) for the phone. On iOS, Xcode's GPU report gives the GPU time; on Android, Android GPU Inspector or the Profiler's GPU module.
2. Play Grass 2 (baked Relief, most triangles) and Grass 5 (most Bubbles) for 10 minutes each in Standard, with the Unity Profiler attached.
3. Record, after the first minute and at the tenth: CPU main and render thread time, GPU time, frame rate, SRP batches and triangles from the Rendering module, and total resident memory from the Memory Profiler.
4. Switch to Battery saver (the setting or the Dev overlay, #143) and repeat step 3 for one minute.
5. Post the numbers on #124, against the tables above. Any figure over budget becomes a Ticket.

## If a device misses the budget

Levers, cheapest first, each a settings or data change:

1. HDR off in Standard.
2. Render scale 0.9 in Standard.
3. Outline pass off on the ground and small props (it stays on the player, Bubbles and blocking Relief).
4. Fewer dressing renderers (shared materials, instancing, combined meshes), or a lower Planet resolution for the smallest Planet radius steps (a constant and a rebake, ADR 0009).
