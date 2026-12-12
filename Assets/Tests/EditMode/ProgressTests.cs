using System.IO;
using Bubbling.Platform.Saves;
using Bubbling.Simulation.Levels;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class ProgressTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "BubblingProgressTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        [Category("PrePush")]
        public void FirstLevel_IsTheOnlyLevelUnlocked_OnAFreshSave()
        {
            ProgressService progress = NewProgress();

            Assert.That(progress.IsUnlocked(Grass(1)), Is.True);
            Assert.That(progress.IsUnlocked(Grass(2)), Is.False);
            Assert.That(progress.IsUnlocked(Level(Environment.Earth, 1)), Is.False);
            Assert.That(progress.StarTotal, Is.EqualTo(0));
        }

        [Test]
        [Category("PrePush")]
        public void ClearingALevel_UnlocksTheNext_AndNothingFurther()
        {
            ProgressService progress = NewProgress();

            progress.RecordClear(Grass(1), 1);

            Assert.That(progress.IsCleared(Grass(1)), Is.True);
            Assert.That(progress.IsUnlocked(Grass(2)), Is.True);
            Assert.That(progress.IsUnlocked(Grass(3)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void ClearingAnEnvironmentsLevel6_OpensTheNextEnvironmentsLevel1()
        {
            ProgressService progress = NewProgress();
            for (int number = 1; number <= LevelId.LevelsPerEnvironment; number++)
            {
                progress.RecordClear(Grass(number), 2);
            }

            Assert.That(progress.IsUnlocked(Level(Environment.Earth, 1)), Is.True);
            Assert.That(progress.IsUnlocked(Level(Environment.Earth, 2)), Is.False);
            Assert.That(progress.IsUnlocked(Level(Environment.Wind, 1)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void ClearedLevel_StaysUnlocked_ForReplay()
        {
            ProgressService progress = NewProgress();
            progress.RecordClear(Grass(1), 3);
            progress.RecordClear(Grass(2), 1);

            Assert.That(progress.IsUnlocked(Grass(1)), Is.True);
            Assert.That(progress.IsUnlocked(Grass(2)), Is.True);
            Assert.That(progress.IsUnlocked(Grass(3)), Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void ABetterReplay_RaisesBestStars()
        {
            ProgressService progress = NewProgress();
            progress.RecordClear(Grass(1), 1);

            bool changed = progress.RecordClear(Grass(1), 3);

            Assert.That(changed, Is.True);
            Assert.That(progress.BestStars(Grass(1)), Is.EqualTo(3));
        }

        [Test]
        [Category("PrePush")]
        public void AWorseReplay_NeverLowersBestStars()
        {
            ProgressService progress = NewProgress();
            progress.RecordClear(Grass(1), 3);

            bool changed = progress.RecordClear(Grass(1), 1);

            Assert.That(changed, Is.False);
            Assert.That(progress.BestStars(Grass(1)), Is.EqualTo(3));
            Assert.That(NewProgress().BestStars(Grass(1)), Is.EqualTo(3));
        }

        [Test]
        [Category("PrePush")]
        public void StarTotal_SumsTheBestStarsOfEveryLevel()
        {
            ProgressService progress = NewProgress();
            progress.RecordClear(Grass(1), 1);
            progress.RecordClear(Grass(1), 3);
            progress.RecordClear(Grass(2), 2);
            progress.RecordClear(Grass(3), 1);

            Assert.That(progress.StarTotal, Is.EqualTo(6));
        }

        [Test]
        [Category("PrePush")]
        public void Progress_SurvivesARestart()
        {
            ProgressService before = NewProgress();
            before.RecordClear(Grass(1), 3);
            before.RecordClear(Grass(2), 2);

            ProgressService after = NewProgress();

            Assert.That(after.BestStars(Grass(1)), Is.EqualTo(3));
            Assert.That(after.BestStars(Grass(2)), Is.EqualTo(2));
            Assert.That(after.IsUnlocked(Grass(3)), Is.True);
            Assert.That(after.IsUnlocked(Grass(4)), Is.False);
            Assert.That(after.StarTotal, Is.EqualTo(5));
        }

        [Test]
        [Category("PrePush")]
        public void ATestLevelsClear_SavesNothing()
        {
            ProgressService progress = NewProgress();

            bool changed = progress.RecordClear(new LevelId(Environment.None, 0), 3);

            Assert.That(changed, Is.False);
            Assert.That(progress.StarTotal, Is.EqualTo(0));
            Assert.That(File.Exists(Path.Combine(_folder, SaveService.FileName)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void RecordedStars_AreClampedTo1To3()
        {
            ProgressService progress = NewProgress();
            progress.RecordClear(Grass(1), 0);
            progress.RecordClear(Grass(2), 7);

            Assert.That(progress.BestStars(Grass(1)), Is.EqualTo(1));
            Assert.That(progress.BestStars(Grass(2)), Is.EqualTo(3));
        }

        [Test]
        [Category("PrePush")]
        public void PreviousLevel_IsInCampaignOrder()
        {
            Assert.That(Grass(1).TryGetPrevious(out _), Is.False);
            Assert.That(Grass(4).TryGetPrevious(out LevelId withinEnvironment), Is.True);
            Assert.That(withinEnvironment, Is.EqualTo(Grass(3)));
            Assert.That(Level(Environment.Wind, 1).TryGetPrevious(out LevelId acrossEnvironments), Is.True);
            Assert.That(acrossEnvironments, Is.EqualTo(Level(Environment.Earth, 6)));
        }

        private ProgressService NewProgress()
        {
            return new ProgressService(new SaveService(_folder));
        }

        private static LevelId Grass(int number)
        {
            return Level(Environment.Grass, number);
        }

        private static LevelId Level(Environment environment, int number)
        {
            return new LevelId(environment, number);
        }
    }
}
