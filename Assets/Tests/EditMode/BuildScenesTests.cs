using System.Collections.Generic;
using System.Linq;
using Bubbling.Editor.Build;
using Bubbling.Editor.Levels;
using Bubbling.Simulation.Levels;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class BuildScenesTests
    {
        private static readonly string[] BuildList =
        {
            BuildScenes.BootScenePath,
            BuildScenes.PlanetMapScenePath,
            "Assets/Levels/Grass/Grass1.unity",
        };

        private static readonly string[] LevelScenes =
        {
            "Assets/Levels/Grass/Grass1.unity",
            "Assets/Levels/Test/RopeTest.unity",
            "Assets/Levels/Test/SplitTest.unity",
        };

        [Test]
        [Category("PrePush")]
        public void CommittedBuildList_IsBoot_ThenThePlanetMap_ThenEveryCampaignLevel()
        {
            List<string> committed = BuildScenes.CommittedBuildList();
            List<string> campaign = LevelProjectScan.FindLevelScenePaths().Where(p => !LevelValidator.IsTestLevel(p)).ToList();

            Assert.That(campaign, Is.Not.Empty, "no campaign Level scenes found, so this check proves nothing");
            Assert.That(committed.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(committed[0], Is.EqualTo(BuildScenes.BootScenePath), "Boot must be build index 0");
            Assert.That(committed[1], Is.EqualTo(BuildScenes.PlanetMapScenePath), "the Planet map must be build index 1");
            Assert.That(committed.Skip(2), Is.EquivalentTo(campaign), "after Boot and the Planet map come exactly the campaign Level scenes");
            Assert.That(committed.Where(LevelValidator.IsTestLevel), Is.Empty, "a test Level is in the committed build list, so it would ship");
        }

        [Test]
        [Category("PrePush")]
        public void ForBuild_DevelopmentBuild_AddsTheTestLevelsAfterTheBuildList()
        {
            string[] scenes = BuildScenes.ForBuild(BuildList, LevelScenes, development: true);

            Assert.That(scenes, Is.EqualTo(BuildList.Concat(new[] { "Assets/Levels/Test/RopeTest.unity", "Assets/Levels/Test/SplitTest.unity" })));
        }

        [Test]
        [Category("PrePush")]
        public void ForBuild_StoreBuild_IsTheBuildListUnchanged()
        {
            string[] scenes = BuildScenes.ForBuild(BuildList, LevelScenes, development: false);

            Assert.That(scenes, Is.EqualTo(BuildList));
        }

        [Test]
        [Category("PrePush")]
        public void ForBuild_DevelopmentBuild_IncludesEveryTestLevelInTheProject()
        {
            List<string> levels = LevelProjectScan.FindLevelScenePaths();
            string[] scenes = BuildScenes.ForBuild(BuildScenes.CommittedBuildList(), levels, development: true);

            Assert.That(levels.Where(LevelValidator.IsTestLevel), Is.Not.Empty, "no test Level scenes found, so this check proves nothing");
            Assert.That(scenes, Is.SupersetOf(levels), "a Development build must hold every Level scene, test Levels included");
            Assert.That(scenes, Is.Unique);
        }
    }
}
