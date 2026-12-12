using Bubbling.Game.Boot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Editor
{
    /// <summary>Makes Play in the Editor start from the Boot scene, which then loads the scene that was open on top; Test Runner runs start from their own scene.</summary>
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        /// <summary>The Boot scene's asset path; Boot is also the first scene in the build list.</summary>
        public const string BootScenePath = "Assets/Scenes/Boot.unity";

        /// <summary>The start of the path of the scene the Test Runner saves and opens before it enters Play mode.</summary>
        public const string TestRunnerScenePrefix = "Assets/InitTestScene";

        private static bool _testRunActive;

        static PlayModeStartScene()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new TestRunTracker());
        }

        /// <summary>True when Play is entered for a Test Runner run: the runner reported a run, or the open scene is its test scene.</summary>
        public static bool IsTestRun(bool testRunReported, string openScenePath)
        {
            return testRunReported
                || (!string.IsNullOrEmpty(openScenePath) && openScenePath.StartsWith(TestRunnerScenePrefix));
        }

        /// <summary>The scene Play starts from: Boot when Play is pressed by hand, null (the open scene) for a Test Runner run.</summary>
        public static string StartScenePath(bool isTestRun)
        {
            return isTestRun ? null : BootScenePath;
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

            string openScenePath = SceneManager.GetActiveScene().path;
            string startScenePath = StartScenePath(IsTestRun(_testRunActive, openScenePath));

            // playModeStartScene persists between Plays, so a test run clears what an earlier Play by hand set.
            if (startScenePath == null)
            {
                EditorSceneManager.playModeStartScene = null;
                EditorStartScene.Set(null);
                return;
            }

            var bootScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(startScenePath);
            if (bootScene == null)
            {
                Debug.LogWarning($"Boot scene not found at {startScenePath}; Play starts from the open scene.");
            }

            EditorSceneManager.playModeStartScene = bootScene;
            EditorStartScene.Set(SceneToLoadAfterBoot(openScenePath));
        }

        /// <summary>Tracks whether the Test Runner has a run in progress; it reports the start before it enters Play mode.</summary>
        private sealed class TestRunTracker : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) => _testRunActive = true;

            public void RunFinished(ITestResultAdaptor result) => _testRunActive = false;

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }
        }
    }
}
