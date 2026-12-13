using System.Collections.Generic;
using Bubbling.Editor.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Tests.EditMode
{
    /// <summary>Every Level scene shows the player as the Player_Default prefab, not the capsule placeholder (#137).</summary>
    public class LevelScenePlayerTests
    {
        // Matched by name: this test assembly does not reference Bubbling.Game.
        private const string PlayerViewTypeName = "Bubbling.Game.Players.PlayerView";

        [Test]
        [Category("PrePush")]
        public void EveryLevelScene_ShowsThePlayer_AsOnePlayerDefaultInstance_AtLocalOrigin()
        {
            List<string> paths = LevelProjectScan.FindLevelScenePaths();
            Assert.That(paths, Is.Not.Empty, "no Level scenes found, so this check proves nothing");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerClipsTests.PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null, PlayerClipsTests.PlayerPrefabPath);

            var problems = new List<string>();
            foreach (string path in paths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    CheckScene(path, scene, prefab, problems);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            Assert.That(problems, Is.Empty, "Level scenes whose player is not Player_Default:\n" + string.Join("\n", problems));
        }

        private static void CheckScene(string path, Scene scene, GameObject prefab, List<string> problems)
        {
            Transform player = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && behaviour.GetType().FullName == PlayerViewTypeName)
                    {
                        player = behaviour.transform;
                    }
                }
            }

            if (player == null)
            {
                problems.Add($"{path}: no PlayerView");
                return;
            }

            if (player.childCount != 1)
            {
                problems.Add($"{path}: the player has {player.childCount} children, expected only the Player_Default instance");
                return;
            }

            GameObject child = player.GetChild(0).gameObject;
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(child) || PrefabUtility.GetCorrespondingObjectFromSource(child) != prefab)
            {
                problems.Add($"{path}: {child.name} is not a Player_Default instance");
                return;
            }

            Transform t = child.transform;
            if (t.localPosition != Vector3.zero || t.localRotation != Quaternion.identity || t.localScale != Vector3.one)
            {
                problems.Add($"{path}: Player_Default is not at local origin");
            }
        }
    }
}
