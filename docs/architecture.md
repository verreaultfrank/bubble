# Bubbling Bubble: Architecture

Decided in the grilling session for issue #14. The Technical Director owns this doc; hard-to-reverse choices are in `docs/adr/`. Code style and performance rules are in `docs/code-standards.md`.

## Stack

| Area | Choice | ADR |
|---|---|---|
| Engine | Unity 6.3 LTS, pinned at 6000.3.30f1 | 0006 |
| Rendering | URP, mobile Forward renderer, one shared hand-written toon shader (`Bubbling/Toon`) with an inverted-hull outline pass, no real-time shadows | 0003, 0008 |
| Performance | Two quality tiers, Standard (60 fps) and Battery saver (30 fps); budgets in `docs/performance-budget.md` | 0010 |
| Input | Input System package with EnhancedTouch; old Input Manager off | 0004 |
| Gameplay | Our own fixed-tick Simulation in pure C#; no PhysX for gameplay | 0002 |
| Level data | One `LevelDefinition` ScriptableObject per Level; Relief as analytic features; baked Planet meshes binary in Git LFS | 0005, 0009 |
| Data assets | Gameplay data asset types (`LevelDefinition`, `BubbleKind`) live in the Simulation assembly | 0007 |
| Packages | Unity first-party plus Unity IAP; anything else needs an ADR | 0006 |
| Starting point | Legacy prototype tagged `legacy-prototype` and removed | 0001 |

## Project layout and assemblies

```
Assets/
  Art/              3D/Technical Artist: one folder per Environment kit (Art/Grass/, Art/Earth/...), plus Art/Shared/
    Shared/Shaders/ Toon.shader (Bubbling/Toon, ADR 0008)
    Shared/Materials/ Placeholder_Ground, _Flower, _Marker: the placeholder materials every Level scene shares until its Environment kit replaces them
    Editor/         Bubbling.Art.Editor (Editor-only): art import rules, kit builders, reference-scene capture
  Code/
    Simulation/     Bubbling.Simulation
    Game/           Bubbling.Game
    Platform/       Bubbling.Platform
    Editor/         Bubbling.Editor (Editor-only)
  Levels/
    Grass/          Grass1.unity + Grass1.asset (LevelDefinition), ...
    ...
    Test/           dev test Levels (ReliefTest, RopeTest, SplitTest: a scene + its LevelDefinition each); never in the committed build list
  Scenes/           Boot.unity, PlanetMap.unity
  Settings/
    Rendering/      MobileForward.asset (URP asset, Standard) + MobileForward_BatterySaver.asset + MobileForward_Renderer.asset (shared)
  Tests/
    EditMode/       Bubbling.Tests.EditMode
```

| Assembly | Holds | May reference |
|---|---|---|
| `Bubbling.Simulation` | Rules, `SphereMath`, Bubble/Rope/player/Hazard state, the tick and `TickAccumulator`, Bubble kinds' behavior hooks, Level validator logic, and the gameplay data asset types (`LevelDefinition`, `BubbleKind`) | `UnityEngine` math types, plus `ScriptableObject` for data-only assets (ADR 0007). No `MonoBehaviour`, `GameObject`, `Time`, `UnityEngine.Random`, PhysX |
| `Bubbling.Platform` | `SceneLoader`, save, the Planet map rules (`PlanetMap`), quality tiers (`QualityTiers`), IAP, parental gate logic, platform queries | Simulation (for data types) |
| `Bubbling.Game` | Boot and scene entry components, views, input, camera, HUD, Planet map, audio playback, the `Strings` table, dev overlay | Simulation, Platform |
| `Bubbling.Editor` | Relief mesh baking, Level tools, validator menu | All of the above |
| `Bubbling.Art.Editor` | Art import rules, Environment kit builders, the reference-scene capture (3D/Technical Artist, ADR 0008) | None of ours, and none of ours reference it. Anything that needs gameplay types goes in `Bubbling.Editor` |
| `Bubbling.Tests.EditMode` | The `PrePush` suite | Simulation, Platform, Editor (and URP's runtime assembly, for the settings tests) |

References point one way only: Game → Platform → Simulation. Simulation references nothing of ours. Our assemblies are not auto-referenced; a PrePush test (`AssemblyLayoutTests`) fails if a reference points the wrong way, if `Bubbling.Art.Editor` references or is referenced by another of ours, or if an Editor-only assembly stops being Editor-only.

Namespaces match folders under `Bubbling.*` (e.g. `Bubbling.Simulation.Bubbles`).

## The Simulation

- Plain C# objects. One `LevelSimulation` instance per Level attempt, built from a `LevelDefinition`. The `LevelDefinition` type itself sits in Simulation (`Bubbling.Simulation.Levels`) so EditMode tests and the Level validator load the assets without the Game assembly (ADR 0005, ADR 0007); the Simulation reads it only while building, never during play.
- Steps at a fixed **60 Hz** (`SimulationClock`). The accumulator that turns frame time into whole ticks is `TickAccumulator`, a plain class in Simulation so the PrePush suite tests it; it runs at most 5 ticks per frame and drops the rest of a longer hitch, and gives the interpolation alpha. The Game layer owns and runs the instance: `LevelEntry` feeds it the frame's time and calls `Step(input)` as many times as it says. Views interpolate between the previous and current state by its alpha. Pause stops stepping and builds up no time, so there is no catch-up on resume.
- Input arrives as a small struct per tick (move vector, fire pressed). The Simulation never reads devices, clocks or scenes.
- Output is state the views read (positions, sizes, Lives, Bubbles remaining, elapsed ticks) plus events (Rope fired, Bubble popped, split, player hit, Level cleared, Level failed) for VFX, audio and HUD.
- Repeatable on the same device for the same input; no cross-device determinism.

### Spherical-world math

- The Planet's centre is the world origin.
- A position is a **unit direction from the centre plus a height** above the surface.
- Surface motion rotates the direction about an axis, so paths follow great circles. Each object carries a tangent frame (up, forward, right); "up" is always the direction away from the centre.
- A Bubble's motion is sideways travel (angular velocity along a great circle) plus a vertical bounce with its apex fixed by its Bubble kind.
- Surface height at a direction = Planet radius + Relief height function (ADR 0005).
- All of it lives in a static `SphereMath` class with full test coverage. No latitude/longitude anywhere.

### Collisions

Simple shape tests inside the Simulation: Rope (a segment along the Aim angle) against Bubble spheres, Bubble against the player's capsule, objects against blocking Relief via the height function. The Rope pops the first Bubble hit along its length.

- **Relief** (`Bubbling.Simulation.Planets.Relief`) is built once from the `LevelDefinition`'s features, placed from `PlayerStart` like Bubble spawns. `HeightAt(direction)` is the sum of the features; heights of the player's feet and of a Bubble's lowest point are measured from the Planet radius, so they include the Relief under them.
- A Bubble lands on the surface under its centre and bounces to its apex above that spot. Before it moves, its underside is tested against blocking Relief under its centre and at 0.5 and 0.87 of its radius ahead; if any point is inside, it turns back along its great circle instead of moving.
- The Rope is tested every 0.2 m along its length: the first point inside blocking Relief (on a blocking feature and below the surface) retracts it, unless a Bubble is touched nearer the origin. Non-blocking Relief never stops the Rope.

## Extension hooks: Bubbles, Hazards, items

New Environments add data plus small classes, never a central switch.

- **Bubble kind:** a `BubbleKind` asset in Simulation with the tuning (apex per size, speed, split count), a Game-side asset keyed by it with the material and VFX references (ADR 0007), plus an optional behavior class in Simulation implementing hooks such as `OnTick`, `OnLand`, `OnPopped` and `OnSplit` (Clay rolling, Droplet splitting into 3, Ember growing). The Level 1 baseline Bubble is a kind with no behavior class.
- **Hazard:** a zone shape (on the sphere) plus an effect hook (push, slow, block, redirect). Hazards never touch Lives.
- **Loadout item:** a modifier the Simulation applies to the player or Weapon (speed, slope penalty, Rope range). The Weapon owns Rope range.

## Levels

- Every Level is its own scene with its own Planet (#12), paired with one `LevelDefinition` in the same folder.
- Dev test Levels (walk tests, feature sandboxes) go in `Assets/Levels/Test/`, paired the same way. They are never in the committed build list (only a Development build adds them, see Dev overlay), and the Level validator skips them for content rules (Bubbles, winnable Loadout) but still checks the scene and asset are paired.
- The scene holds art only, plus one `LevelEntry` component referencing its `LevelDefinition`.
- Relief: a list of features in the `LevelDefinition` (hill, ridge along an arc, valley, crater), each with position, size, height and a `blocking` flag. An Editor tool bakes the Planet mesh from them; the Environment kit gives blocking features a distinct look.
- **Planet mesh bake** (`Bubbling.Editor.Levels.PlanetMeshBaker`): **Bubbling > Bake Planet Mesh** bakes the open Level scene, **Bubbling > Bake Planet Meshes of All Levels With Relief** every Level scene whose definition has features (also `-executeMethod` in batchmode). It writes `<Level>_Planet.asset` next to the `LevelDefinition` and puts its Mesh on the scene's Planet. The file is binary and in Git LFS (ADR 0009): a `BakedPlanetMesh` container with the Mesh as a sub-asset, 64 cells per cube face edge (49,152 triangles); a rebake keeps the Mesh's GUID and file ID. The mesh is in the unit-diameter space of Unity's sphere, so `PlanetView` still scales it by twice the Planet radius. Submesh 0 is ground, submesh 1 is blocking Relief: material slot 1 takes the blocking look. Grid triangles that the blocking outline crosses are cut along it, with the cut vertices shared by both submeshes, so the border between the two slots follows the feature's outline instead of the grid (#132); this adds a few hundred vertices and triangles to Planets with blocking Relief. Re-bake after changing features; the Simulation never reads the mesh. The Grass Levels are all baked, with Relief or not, by **Bubbling > Art > Dress Grass Levels** (`GrassLevelDresser`, #52), so every Grass Planet draws the kit's Planet materials on the same mesh.
- **Level validator:** Simulation logic, run as a PrePush test over every `LevelDefinition` and from an Editor menu. It checks at least: a finite number of Bubbles (counting splits), spawns clear of the player start, a player start off blocking Relief and no spawn turned back by blocking Relief on its first tick (a spawn trapped inside a blocking crater or valley passes), no Bubble touching a still player in the first 8 s, a Loadout that allows a win, a campaign Environment and Level number 1 to 6 that no other `LevelDefinition` shares (test Levels keep Environment None and skip it), and that each scene and asset are paired.

## Scene flow and services

- **Boot** (`Assets/Scenes/Boot.unity`, first in the build list) loads first and stays loaded. Its one component, `BootEntry`, applies the quality tier (`QualityTiers.Apply`: the quality level and `Application.targetFrameRate`, since phones otherwise run at 30 fps; ADR 0010), turns on EnhancedTouch and creates the services into one `BootServices` object: `SceneLoader`, `ProgressService` and `SettingsService` (plain C#, sharing one loaded save from `SaveService`), and `AudioService`, which owns the two `AudioSource`s on a child of Boot and plays clips from the `AudioLibrary` asset; `PurchaseService` (Unity IAP, behind the parental gate) joins as its Ticket lands.
- The **Planet map** scene and each **Level** scene are loaded additively on top and swapped by `SceneLoader` (Platform). It unloads only the scene it loaded, never Boot, and keeps only the latest request made while loading. The loaded scene becomes the active scene.
- Each scene has one entry component (`PlanetMapEntry`, `LevelEntry`) on a root object that implements `ISceneEntry`. Once the scene is loaded, `BootEntry` calls its `Init(BootServices)`, and the entry passes the services it needs down explicitly (constructor or `Init` method).
- In a build, Boot loads the scene at build index 1, the Planet map (`Assets/Scenes/PlanetMap.unity`, `GameScenes.PlanetMap`).
- **Planet map:** `PlanetMapEntry` shows the six Environment Planets and the shown Environment's six Level nodes, and opens on the last Environment played. Its rules (node state Locked, Open or Cleared, best Stars per node, open Environments, the Star total, which tap plays) are the plain `PlanetMap` class (`Bubbling.Platform.Map`) over `ProgressService`, with PrePush tests. The scene holds a table from each `LevelId` to its scene path; a Level with no scene yet shows but plays nothing, and a build plays only scenes in the build list. Back to map, on the pause menu and on both end screens, loads the Planet map.
- No other singletons, no `DontDestroyOnLoad` objects besides Boot, no `FindObjectOfType` or `Find`.
- In the Editor, pressing Play in any scene other than Boot starts from Boot, which then loads that scene on top (`PlayModeStartScene` in `Bubbling.Editor` sets `EditorSceneManager.playModeStartScene`). A Test Runner PlayMode run is the exception: the hook clears the start scene, so tests start from their own scene (#96). The open scene is loaded from disk, so unsaved changes are not in Play.

## Save data

- One JSON file in `Application.persistentDataPath`, with a `version` field: unlocked Levels, Stars, equipped Loadout and Skin, settings.
- Written atomically: write a temp file, then replace the old one.
- `SaveService` (`Bubbling.Platform.Saves`) reads and writes `save.json`; `SaveMigrations` upgrades older versions on load. A missing or unreadable file loads as empty progress. Version 1 holds each cleared Level's best Stars, keyed by Environment name and Level number, and the last Environment played (`_lastEnvironment`, by name; a file without it reads as Grass).
- `ProgressService` (same namespace) owns the progress rules and the last Environment played (`RecordPlayed`, set when the Planet map starts a Level, so the map opens on it): linear unlocks in campaign order (Grass 1 always open; a Level opens once the one before it is cleared, so an Environment's Level 6 opens the next Environment's Level 1), the best-Stars merge (a worse replay never lowers Stars) and the Star total. Boot creates both; `LevelEntry` records the Stars when `LevelCleared` fires.
- Each `LevelDefinition` names its Environment and Level number (`LevelId`). Dev test Levels have Environment None and save nothing.
- Migration functions upgrade old versions on load; each one has a test.
- Purchases are never trusted from the save: entitlement always comes from Unity IAP and Restore.
- No cloud save, no accounts (kids rules, #3).

## Text

- English only at launch. Every player-facing string lives in one `Strings` table (`Bubbling.Game.Text.Strings`, a static class of constants); nothing hard-coded in scenes or prefabs. If a second language is decided (ADR 0006), the table's constants become keys into the Localization package.
- Icons first, text only when truly needed (#12).

## Testing

- One EditMode test assembly; every test in it carries the `PrePush` category and runs in the pre-push hook (#6).
- Unity Test Framework `com.unity.test-framework` 1.6.0, the version bundled with 6000.3.30f1, pinned in `Packages/manifest.json` (#21). `Bubbling.Tests.EditMode` is Editor-only, uses the NUnit that ships with the package and compiles only with `UNITY_INCLUDE_TESTS`.
- Covered: `SphereMath`; Simulation rules (split, fixed apex, first-pop Rope, Lives and invulnerability, Stars, Par time); the Level validator over every `LevelDefinition`; save migration, and the progress rules (unlocks, best Stars, Star total) through `SaveService` and `ProgressService` with a temp folder.
- Simulation code is written test-first.
- No PlayMode tests in the gate. Feel and visuals are checked by QA in the Editor and on the Pixel 11. PlayMode tests are added only when a real regression calls for one.

## Dev overlay

A debug overlay (level select, pop all, slow motion, tick counter, FPS), compiled only into Editor and Development builds with `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. It never ships in a store build.

- `DevOverlay` (`Bubbling.Game.Dev`) is IMGUI. It creates itself the first time a `LevelEntry` attaches and lives on with Boot. `LevelEntry` exposes the attempt, a `DevSlowMotion` that scales the frame time fed to `TickAccumulator`, and pop all, all inside the same `#if`.
- Testable parts sit in `Bubbling.Simulation.Dev`: `DevCommands.PopAll` (pops Bubble 0 until the Level is cleared) and `DevSlowMotion`.
- Level select reads `DevLevelList.cs`, generated by `DevLevelListWriter` (Editor) from every scene under `Assets/Levels/`, because a Development build has no AssetDatabase. It is rewritten when a Level scene is added, moved or deleted (menu: Bubbling > Dev > Refresh Level list), and a PrePush test fails if it is out of step. Loading a Level in a build also needs the scene in the build list: `BuildScenes` (`Bubbling.Editor.Build`) registers the Editor's build handler, and a Development build gets the committed list (Boot, the Planet map, the campaign Levels) plus every test Level under `Assets/Levels/Test/`. `EditorBuildSettings.asset` is never changed, and a store build ships only the committed list. A PrePush test checks the committed list. A scripted `BuildPipeline.BuildPlayer` call (the GameCI store build) skips the handler, so it never gets the test Levels.
- `ReleaseBuildTests` compiles the player scripts with and without `DevelopmentBuild` and checks that no overlay type name is in the release assemblies.
