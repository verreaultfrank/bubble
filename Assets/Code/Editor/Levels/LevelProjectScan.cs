using System.Collections.Generic;
using System.IO;
using Bubbling.Simulation.Levels;
using UnityEditor;

namespace Bubbling.Editor.Levels
{
    /// <summary>Finds every LevelDefinition and Level scene in the project and runs the Level validator over them.</summary>
    public static class LevelProjectScan
    {
        /// <summary>Runs the Level validator over the whole project; empty when every Level passes.</summary>
        public static List<LevelValidationFailure> Validate()
        {
            List<LevelDefinitionEntry> definitions = FindDefinitions();
            return LevelValidator.ValidateProject(definitions, FindLevelScenes(definitions));
        }

        /// <summary>Every LevelDefinition asset in the project.</summary>
        public static List<LevelDefinitionEntry> FindDefinitions()
        {
            var definitions = new List<LevelDefinitionEntry>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(LevelDefinition)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
                if (definition != null)
                {
                    definitions.Add(new LevelDefinitionEntry(path, guid, definition));
                }
            }

            return definitions;
        }

        /// <summary>Every scene under Assets/Levels/, with the LevelDefinitions its text references.</summary>
        public static List<LevelSceneEntry> FindLevelScenes(IReadOnlyList<LevelDefinitionEntry> definitions)
        {
            var scenes = new List<LevelSceneEntry>();
            foreach (string path in FindLevelScenePaths())
            {
                // Scenes are text-serialized, so a LevelEntry's reference to its LevelDefinition is the asset's GUID in the file.
                string text = File.ReadAllText(path);
                var referenced = new List<string>();
                for (int i = 0; i < definitions.Count; i++)
                {
                    if (text.Contains("guid: " + definitions[i].Guid))
                    {
                        referenced.Add(definitions[i].Guid);
                    }
                }

                scenes.Add(new LevelSceneEntry(path, referenced));
            }

            return scenes;
        }

        /// <summary>The path of every scene under Assets/Levels/, in ordinal order.</summary>
        public static List<string> FindLevelScenePaths()
        {
            var paths = new List<string>();
            string levelFolder = LevelValidator.LevelFolder.TrimEnd('/');
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { levelFolder }))
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            paths.Sort(string.CompareOrdinal);
            return paths;
        }
    }
}
