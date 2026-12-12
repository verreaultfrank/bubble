using Bubbling.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Bubbling.Tests.EditMode
{
    public class PlayModeStartSceneTests
    {
        [Test]
        [Category("PrePush")]
        public void SceneToLoadAfterBoot_IsTheOpenScene_WhenALevelIsOpen()
        {
            const string level = "Assets/Levels/Grass/Grass1.unity";
            Assert.That(PlayModeStartScene.SceneToLoadAfterBoot(level), Is.EqualTo(level));
        }

        [Test]
        [Category("PrePush")]
        public void SceneToLoadAfterBoot_IsNone_WhenBootIsOpen()
        {
            Assert.That(PlayModeStartScene.SceneToLoadAfterBoot(PlayModeStartScene.BootScenePath), Is.Null);
        }

        [Test]
        [Category("PrePush")]
        public void SceneToLoadAfterBoot_IsNone_WhenTheOpenSceneWasNeverSaved()
        {
            Assert.That(PlayModeStartScene.SceneToLoadAfterBoot(string.Empty), Is.Null);
        }

        [Test]
        [Category("PrePush")]
        public void StartScene_IsBoot_WhenPlayIsPressedByHand()
        {
            bool isTestRun = PlayModeStartScene.IsTestRun(false, "Assets/Levels/Grass/Grass1.unity");
            Assert.That(isTestRun, Is.False);
            Assert.That(PlayModeStartScene.StartScenePath(isTestRun), Is.EqualTo(PlayModeStartScene.BootScenePath));
        }

        [Test]
        [Category("PrePush")]
        public void StartScene_IsBoot_WhenPlayIsPressedByHandInAnUnsavedScene()
        {
            bool isTestRun = PlayModeStartScene.IsTestRun(false, string.Empty);
            Assert.That(PlayModeStartScene.StartScenePath(isTestRun), Is.EqualTo(PlayModeStartScene.BootScenePath));
        }

        [Test]
        [Category("PrePush")]
        public void StartScene_IsNone_WhenTheTestRunnerReportedARun()
        {
            bool isTestRun = PlayModeStartScene.IsTestRun(true, "Assets/Levels/Grass/Grass1.unity");
            Assert.That(isTestRun, Is.True);
            Assert.That(PlayModeStartScene.StartScenePath(isTestRun), Is.Null);
        }

        [Test]
        [Category("PrePush")]
        public void StartScene_IsNone_WhenTheTestRunnersSceneIsOpen()
        {
            const string testScene = "Assets/InitTestScene0b4c2d1e-9f3a-4b6c-8d2e-1a2b3c4d5e6f.unity";
            bool isTestRun = PlayModeStartScene.IsTestRun(false, testScene);
            Assert.That(isTestRun, Is.True);
            Assert.That(PlayModeStartScene.StartScenePath(isTestRun), Is.Null);
        }

        [Test]
        [Category("PrePush")]
        public void BootScene_IsFirstInTheBuildList()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.That(scenes, Is.Not.Empty);
            Assert.That(scenes[0].path, Is.EqualTo(PlayModeStartScene.BootScenePath));
            Assert.That(scenes[0].enabled, Is.True);
        }
    }
}
