using System.Collections.Generic;
using Bubbling.Editor.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Tests.EditMode
{
    /// <summary>
    /// Every Level scene must enter Play from Boot without a NullReferenceException in LevelEntry.Init, so every reference LevelEntry
    /// serializes has to be set in every scene under Assets/Levels/ (#109: WalkTest kept only its first four views).
    /// </summary>
    public class LevelSceneWiringTests
    {
        // Matched by name: this test assembly does not reference Bubbling.Game, and the check needs no member of LevelEntry.
        private const string LevelEntryTypeName = "Bubbling.Game.Levels.LevelEntry";

        [Test]
        [Category("PrePush")]
        public void EveryLevelScene_HasOneLevelEntry_WithEverySerializedReferenceSet()
        {
            List<string> paths = LevelProjectScan.FindLevelScenePaths();
            Assert.That(paths, Is.Not.Empty, "no Level scenes found, so this check proves nothing");

            var problems = new List<string>();
            foreach (string path in paths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    CheckScene(path, scene, problems);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            Assert.That(problems, Is.Empty, "Level scenes with unset LevelEntry references:\n" + string.Join("\n", problems));
        }

        private static void CheckScene(string path, Scene scene, List<string> problems)
        {
            var entries = new List<MonoBehaviour>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && behaviour.GetType().FullName == LevelEntryTypeName)
                    {
                        entries.Add(behaviour);
                    }
                }
            }

            if (entries.Count != 1)
            {
                problems.Add($"{path}: {entries.Count} LevelEntry components, expected 1");
                return;
            }

            var serialized = new SerializedObject(entries[0]);
            SerializedProperty property = serialized.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script")
                {
                    continue;
                }

                if (property.objectReferenceValue == null)
                {
                    string state = property.objectReferenceInstanceIDValue != 0 ? "missing" : "unset";
                    problems.Add($"{path}: LevelEntry.{property.propertyPath} is {state}");
                }
            }
        }
    }
}
