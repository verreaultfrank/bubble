using System.Collections.Generic;
using Bubbling.Editor.Levels;
using Bubbling.Game.Boot;
using Bubbling.Simulation.Levels;
using UnityEditor;

namespace Bubbling.Editor.Build
{
    /// <summary>
    /// The scenes a build holds. The committed build list is Boot, the Planet map, then the campaign Levels, which is what a store build
    /// ships. A Development build made from the Editor also gets every test Level under Assets/Levels/Test/, so the dev overlay's Level
    /// select can load them; EditorBuildSettings.asset is never changed.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildScenes
    {
        /// <summary>The Boot scene, at build index 0.</summary>
        public const string BootScenePath = PlayModeStartScene.BootScenePath;

        /// <summary>The Planet map scene, at build index 1.</summary>
        public const string PlanetMapScenePath = GameScenes.PlanetMap;

        static BuildScenes()
        {
            // The Build Profiles window and File > Build And Run both build through this handler.
            BuildPlayerWindow.RegisterBuildPlayerHandler(Build);
        }

        /// <summary>
        /// The scenes to build: the build list as it is, followed for a Development build by every test Level scene not already in it,
        /// in the order given.
        /// </summary>
        public static string[] ForBuild(IReadOnlyList<string> buildList, IReadOnlyList<string> levelScenePaths, bool development)
        {
            var scenes = new List<string>(buildList);
            if (!development)
            {
                return scenes.ToArray();
            }

            for (int i = 0; i < levelScenePaths.Count; i++)
            {
                if (LevelValidator.IsTestLevel(levelScenePaths[i]) && !scenes.Contains(levelScenePaths[i]))
                {
                    scenes.Add(levelScenePaths[i]);
                }
            }

            return scenes.ToArray();
        }

        /// <summary>The enabled scenes of the committed build list, in order.</summary>
        public static List<string> CommittedBuildList()
        {
            var paths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    paths.Add(scene.path);
                }
            }

            return paths;
        }

        private static void Build(BuildPlayerOptions options)
        {
            bool development = (options.options & BuildOptions.Development) != 0;
            options.scenes = ForBuild(options.scenes, LevelProjectScan.FindLevelScenePaths(), development);
            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
        }
    }
}
