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
        public void BootScene_IsFirstInTheBuildList()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.That(scenes, Is.Not.Empty);
            Assert.That(scenes[0].path, Is.EqualTo(PlayModeStartScene.BootScenePath));
            Assert.That(scenes[0].enabled, Is.True);
        }
    }
}
