using System;
using System.Collections.Generic;
using System.Globalization;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Players;
using Bubbling.Simulation.Weapons;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>
    /// The Level validator (docs/architecture.md, Levels): finite Bubbles counting splits, spawns clear of the player start,
    /// a still player untouched for 8 s, a Loadout that allows a win, a Par time, and each scene and LevelDefinition paired. The PrePush suite and the Editor menu run it.
    /// </summary>
    public static class LevelValidator
    {
        /// <summary>The folder every Level scene and its LevelDefinition live under.</summary>
        public const string LevelFolder = "Assets/Levels/";

        /// <summary>The folder of dev test Levels: they skip the content checks, but their scene and asset must still be paired.</summary>
        public const string TestLevelFolder = "Assets/Levels/Test/";

        /// <summary>The smallest arc in degrees between the player start and a Bubble spawn (docs/design/grass-levels.md, Safety rules).</summary>
        public const float MinSpawnArcDegrees = 45f;

        /// <summary>The largest arc in degrees a spawn can have: the far side of the Planet.</summary>
        public const float MaxSpawnArcDegrees = 180f;

        /// <summary>How long a player who never moves must go untouched: 8 s at 60 Hz (docs/design/grass-levels.md, Safety rules).</summary>
        public const int StillPlayerUntouchedTicks = 8 * SimulationClock.TicksPerSecond;

        private const int MaxBubbleSize = (int)BubbleSize.Giant;

        /// <summary>True for a dev test Level, which the content checks skip.</summary>
        public static bool IsTestLevel(string path)
        {
            return path.StartsWith(TestLevelFolder, StringComparison.Ordinal);
        }

        /// <summary>Runs every check over the project's LevelDefinitions and Level scenes with the default Loadout; empty when all pass.</summary>
        public static List<LevelValidationFailure> ValidateProject(IReadOnlyList<LevelDefinitionEntry> definitions, IReadOnlyList<LevelSceneEntry> scenes)
        {
            var failures = new List<LevelValidationFailure>();
            for (int i = 0; i < definitions.Count; i++)
            {
                if (!IsTestLevel(definitions[i].Path))
                {
                    CheckContent(definitions[i].Definition, definitions[i].Path, PlayerTuning.Default, RopeTuning.Default, failures);
                }
            }

            CheckPairing(definitions, scenes, failures);
            return failures;
        }

        /// <summary>
        /// Adds the content failures of one LevelDefinition: finite Bubbles, spawns clear of the player start, a still player
        /// untouched for 8 s, a win with the Loadout given as its Boots and Weapon tunings, and a Fast-run target that sets the Par time.
        /// </summary>
        public static void CheckContent(LevelDefinition definition, string path, PlayerTuning boots, RopeTuning weapon, List<LevelValidationFailure> failures)
        {
            if (definition.FastRunTargetSeconds <= 0)
            {
                failures.Add(new LevelValidationFailure(path, LevelCheck.ParTime, "the Level has no Fast-run target, so it has no Par time and no third Star"));
            }

            IReadOnlyList<BubbleSpawn> spawns = definition.BubbleSpawns;
            if (spawns.Count == 0)
            {
                failures.Add(new LevelValidationFailure(path, LevelCheck.FiniteBubbles, "the Level has no Bubbles, so there is nothing to clear"));
            }

            float ropeReach = RopeReach(weapon);
            bool allFinite = true;
            for (int i = 0; i < spawns.Count; i++)
            {
                BubbleSpawn spawn = spawns[i];
                string name = "Bubble spawn " + i;
                if (spawn.ArcDegrees < MinSpawnArcDegrees || spawn.ArcDegrees > MaxSpawnArcDegrees)
                {
                    failures.Add(new LevelValidationFailure(
                        path,
                        LevelCheck.SpawnsClearOfPlayer,
                        name + " is at an arc of " + spawn.ArcDegrees + "°; it must be " + MinSpawnArcDegrees + "° to " + MaxSpawnArcDegrees + "° from the player start"));
                }

                if (!IsFinite(spawn, name, path, failures))
                {
                    allFinite = false;
                    continue;
                }

                CheckWinnable(spawn, name, path, boots.TopSpeed, ropeReach, failures);
            }

            // A spawn with no kind or no split rule cannot be simulated; FiniteBubbles has already failed it.
            if (spawns.Count > 0 && allFinite)
            {
                CheckStillPlayer(definition, path, boots, weapon, failures);
            }
        }

        /// <summary>
        /// Adds a failure if a Bubble touches a player who never moves within the first 8 s: steps a LevelSimulation with no input
        /// for <see cref="StillPlayerUntouchedTicks"/> ticks and names the Bubble and tick of the first player hit.
        /// </summary>
        public static void CheckStillPlayer(LevelDefinition definition, string path, PlayerTuning boots, RopeTuning weapon, List<LevelValidationFailure> failures)
        {
            var simulation = new LevelSimulation(definition, boots, weapon);
            for (int tick = 1; tick <= StillPlayerUntouchedTicks; tick++)
            {
                simulation.Step(default);
                if (!HasPlayerHit(simulation.Events))
                {
                    continue;
                }

                // With no input no Rope fires and nothing splits, so each Bubble's index is still its spawn's.
                int bubble = PlayerCapsule.FirstTouching(simulation.Player, simulation.Bubbles, simulation.PlanetRadius);
                failures.Add(new LevelValidationFailure(
                    path,
                    LevelCheck.StillPlayerUntouched,
                    "Bubble spawn " + bubble + " touches a player who never moves on tick " + tick + " (" + (tick * SimulationClock.SecondsPerTick).ToString("0.00", CultureInfo.InvariantCulture) +
                    " s); no Bubble may touch them in the first " + StillPlayerUntouchedTicks / SimulationClock.TicksPerSecond + " s"));
                return;
            }
        }

        /// <summary>The pops that clear a Level: 2^n − 1 for each baseline spawn of size n, which splits 2 ways (docs/design/bubbles.md, 1.5).</summary>
        public static int PopsToClear(LevelDefinition definition)
        {
            IReadOnlyList<BubbleSpawn> spawns = definition.BubbleSpawns;
            int pops = 0;
            for (int i = 0; i < spawns.Count; i++)
            {
                pops += (1 << (int)spawns[i].Size) - 1;
            }

            return pops;
        }

        /// <summary>
        /// Adds the pairing failures: each LevelDefinition is referenced by exactly one Level scene in its own folder, and each
        /// scene under Assets/Levels/ references exactly one LevelDefinition.
        /// </summary>
        public static void CheckPairing(IReadOnlyList<LevelDefinitionEntry> definitions, IReadOnlyList<LevelSceneEntry> scenes, List<LevelValidationFailure> failures)
        {
            for (int d = 0; d < definitions.Count; d++)
            {
                LevelDefinitionEntry definition = definitions[d];
                int sceneCount = 0;
                string scenePath = null;
                for (int s = 0; s < scenes.Count; s++)
                {
                    if (References(scenes[s], definition.Guid))
                    {
                        sceneCount++;
                        scenePath = scenes[s].Path;
                    }
                }

                if (sceneCount == 0)
                {
                    failures.Add(new LevelValidationFailure(definition.Path, LevelCheck.SceneAssetPairing, "no Level scene references this LevelDefinition"));
                }
                else if (sceneCount > 1)
                {
                    failures.Add(new LevelValidationFailure(definition.Path, LevelCheck.SceneAssetPairing, sceneCount + " Level scenes reference this LevelDefinition; it pairs with one"));
                }
                else if (FolderOf(scenePath) != FolderOf(definition.Path))
                {
                    failures.Add(new LevelValidationFailure(definition.Path, LevelCheck.SceneAssetPairing, "its Level scene " + scenePath + " is in another folder"));
                }
            }

            for (int s = 0; s < scenes.Count; s++)
            {
                LevelSceneEntry scene = scenes[s];
                if (!scene.Path.StartsWith(LevelFolder, StringComparison.Ordinal))
                {
                    continue;
                }

                int definitionCount = 0;
                for (int d = 0; d < definitions.Count; d++)
                {
                    if (References(scene, definitions[d].Guid))
                    {
                        definitionCount++;
                    }
                }

                if (definitionCount == 0)
                {
                    failures.Add(new LevelValidationFailure(scene.Path, LevelCheck.SceneAssetPairing, "this Level scene references no LevelDefinition"));
                }
                else if (definitionCount > 1)
                {
                    failures.Add(new LevelValidationFailure(scene.Path, LevelCheck.SceneAssetPairing, "this Level scene references " + definitionCount + " LevelDefinitions; it pairs with one"));
                }
            }
        }

        /// <summary>How high above the ground the player stands on a Weapon's Rope reaches, in metres.</summary>
        public static float RopeReach(RopeTuning weapon)
        {
            return weapon.FireHeight + weapon.MaxLength * Mathf.Sin(weapon.AimDegrees * Mathf.Deg2Rad);
        }

        // Without a kind or with a size outside 1 to 4 there is no split rule, so the pops to clear are unknown.
        private static bool IsFinite(BubbleSpawn spawn, string name, string path, List<LevelValidationFailure> failures)
        {
            bool finite = true;
            if (spawn.Kind == null)
            {
                failures.Add(new LevelValidationFailure(path, LevelCheck.FiniteBubbles, name + " has no Bubble kind"));
                finite = false;
            }

            int size = (int)spawn.Size;
            if (size < 1 || size > MaxBubbleSize)
            {
                failures.Add(new LevelValidationFailure(path, LevelCheck.FiniteBubbles, name + " has size " + size + "; sizes are 1 to " + MaxBubbleSize));
                finite = false;
            }

            return finite;
        }

        // The spawn and every child it splits into must be under the Rope's reach at apex, and slower than the player.
        private static void CheckWinnable(BubbleSpawn spawn, string name, string path, float playerTopSpeed, float ropeReach, List<LevelValidationFailure> failures)
        {
            for (int size = 1; size <= (int)spawn.Size; size++)
            {
                var bubbleSize = (BubbleSize)size;
                float top = spawn.Kind.Apex(bubbleSize) + 2f * BubbleRadii.For(bubbleSize);
                if (top > ropeReach)
                {
                    failures.Add(new LevelValidationFailure(
                        path,
                        LevelCheck.WinnableLoadout,
                        name + ": a size-" + size + " Bubble's top at apex is " + top + " m, above the Rope's reach of " + ropeReach + " m"));
                }
            }

            float speed = BubbleSpeeds.For(spawn.SpeedStep);
            if (speed >= playerTopSpeed)
            {
                failures.Add(new LevelValidationFailure(
                    path,
                    LevelCheck.WinnableLoadout,
                    name + " travels at " + speed + " m/s; the player's top speed of " + playerTopSpeed + " m/s cannot outrun it"));
            }
        }

        private static bool HasPlayerHit(IReadOnlyList<LevelEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == LevelEventType.PlayerHit)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool References(LevelSceneEntry scene, string guid)
        {
            IReadOnlyList<string> guids = scene.DefinitionGuids;
            for (int i = 0; i < guids.Count; i++)
            {
                if (guids[i] == guid)
                {
                    return true;
                }
            }

            return false;
        }

        private static string FolderOf(string path)
        {
            int slash = path.LastIndexOf('/');
            return slash < 0 ? string.Empty : path.Substring(0, slash);
        }
    }
}
