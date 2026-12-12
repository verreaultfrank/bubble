using Bubbling.Simulation.Levels;
using UnityEditor;

namespace Bubbling.Editor.Dev
{
    /// <summary>Keeps DevLevelList.cs in step when a Level scene is added, moved or deleted.</summary>
    public sealed class DevLevelListRefresher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (TouchesLevelScene(imported) || TouchesLevelScene(deleted) || TouchesLevelScene(moved) || TouchesLevelScene(movedFrom))
            {
                // Refreshing imports the generated script, so wait until this import pass is over.
                EditorApplication.delayCall += () => DevLevelListWriter.Refresh();
            }
        }

        private static bool TouchesLevelScene(string[] paths)
        {
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i].StartsWith(LevelValidator.LevelFolder, System.StringComparison.Ordinal) && paths[i].EndsWith(".unity", System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
