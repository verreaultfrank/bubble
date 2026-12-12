using Bubbling.Game.Boot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Editor
{
    /// <summary>Makes Play in the Editor start from the Boot scene, which then loads the scene that was open on top.</summary>
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        /// <summary>The Boot scene's asset path; Boot is also the first scene in the build list.</summary>
        public const string BootScenePath = "Assets/Scenes/Boot.unity";

        static PlayModeStartScene()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary>The scene Boot should load on top: the open scene, or null when it is Boot itself or was never saved.</summary>
        public static string SceneToLoadAfterBoot(string openScenePath)
        {
            if (string.IsNullOrEmpty(openScenePath) || openScenePath == BootScenePath)
            {
                return null;
            }

            return openScenePath;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            var bootScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath);
            if (bootScene == null)
            {
                Debug.LogWarning($"Boot scene not found at {BootScenePath}; Play starts from the open scene.");
            }

            EditorSceneManager.playModeStartScene = bootScene;
            EditorStartScene.Set(SceneToLoadAfterBoot(SceneManager.GetActiveScene().path));
        }
    }
}
