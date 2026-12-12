using System.Collections.Generic;
using System.IO;
using Bubbling.Platform.Map;
using Bubbling.Platform.Saves;
using Bubbling.Simulation.Levels;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class PlanetMapTests
    {
        private readonly HashSet<LevelId> _scenes = new HashSet<LevelId>();
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "BubblingPlanetMapTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _scenes.Clear();
            for (int number = 1; number <= LevelId.LevelsPerEnvironment; number++)
            {
                _scenes.Add(Grass(number));
            }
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
        public void OnAFreshSave_OnlyGrass1IsOpen_AndEveryOtherNodeIsLocked()
        {
            PlanetMap map = NewMap(NewProgress());

            Assert.That(map.NodeState(Grass(1)), Is.EqualTo(MapNodeState.Open));
            Assert.That(map.NodeState(Grass(2)), Is.EqualTo(MapNodeState.Locked));
            Assert.That(map.NodeState(Level(Environment.Earth, 1)), Is.EqualTo(MapNodeState.Locked));
            Assert.That(map.StarTotal, Is.EqualTo(0));
        }

        [Test]
        [Category("PrePush")]
        public void AClearedNode_ShowsItsBestStars_AndOpensTheNext()
        {
            ProgressService progress = NewProgress();
            progress.RecordClear(Grass(1), 2);
            progress.RecordClear(Grass(1), 3);
            progress.RecordClear(Grass(2), 1);

            PlanetMap map = NewMap(progress);

            Assert.That(map.NodeState(Grass(1)), Is.EqualTo(MapNodeState.Cleared));
            Assert.That(map.NodeStars(Grass(1)), Is.EqualTo(3));
            Assert.That(map.NodeStars(Grass(2)), Is.EqualTo(1));
            Assert.That(map.NodeState(Grass(3)), Is.EqualTo(MapNodeState.Open));
            Assert.That(map.NodeStars(Grass(3)), Is.EqualTo(0));
            Assert.That(map.StarTotal, Is.EqualTo(4));
        }

        [Test]
        [Category("PrePush")]
        public void AnEnvironment_IsLocked_UntilItsLevel1Opens()
        {
            ProgressService progress = NewProgress();
            PlanetMap map = NewMap(progress);

            Assert.That(map.IsEnvironmentUnlocked(Environment.Grass), Is.True);
            Assert.That(map.IsEnvironmentUnlocked(Environment.Earth), Is.False);

            for (int number = 1; number <= LevelId.LevelsPerEnvironment; number++)
            {
                progress.RecordClear(Grass(number), 1);
            }

            Assert.That(map.IsEnvironmentUnlocked(Environment.Earth), Is.True);
            Assert.That(map.IsEnvironmentUnlocked(Environment.Wind), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void TappingAnOpenNode_WithAScene_PlaysIt()
        {
            PlanetMap map = NewMap(NewProgress());

            Assert.That(map.CanPlay(Grass(1)), Is.True);
            Assert.That(map.TryPlay(Grass(1)), Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void TappingALockedNode_PlaysNothing()
        {
            PlanetMap map = NewMap(NewProgress());

            Assert.That(map.CanPlay(Grass(2)), Is.False);
            Assert.That(map.TryPlay(Grass(2)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void AnOpenNode_WithNoSceneYet_PlaysNothing()
        {
            _scenes.Remove(Grass(1));
            PlanetMap map = NewMap(NewProgress());

            Assert.That(map.NodeState(Grass(1)), Is.EqualTo(MapNodeState.Open));
            Assert.That(map.CanPlay(Grass(1)), Is.False);
            Assert.That(map.TryPlay(Grass(1)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void OnAFreshSave_TheMapOpensOnGrass()
        {
            PlanetMap map = NewMap(NewProgress());

            Assert.That(map.OpeningEnvironment, Is.EqualTo(Environment.Grass));
        }

        [Test]
        [Category("PrePush")]
        public void TheMap_OpensOnTheLastEnvironmentPlayed_AfterARestart()
        {
            ProgressService progress = NewProgress();
            for (int number = 1; number <= LevelId.LevelsPerEnvironment; number++)
            {
                progress.RecordClear(Grass(number), 1);
            }

            _scenes.Add(Level(Environment.Earth, 1));
            NewMap(progress).TryPlay(Level(Environment.Earth, 1));

            Assert.That(NewMap(progress).OpeningEnvironment, Is.EqualTo(Environment.Earth));
            Assert.That(NewMap(NewProgress()).OpeningEnvironment, Is.EqualTo(Environment.Earth));
        }

        [Test]
        [Category("PrePush")]
        public void ReplayingALevel_InAnEarlierEnvironment_MovesTheOpeningEnvironmentBack()
        {
            ProgressService progress = NewProgress();
            for (int number = 1; number <= LevelId.LevelsPerEnvironment; number++)
            {
                progress.RecordClear(Grass(number), 1);
            }

            _scenes.Add(Level(Environment.Earth, 1));
            PlanetMap map = NewMap(progress);
            map.TryPlay(Level(Environment.Earth, 1));
            map.TryPlay(Grass(3));

            Assert.That(NewMap(NewProgress()).OpeningEnvironment, Is.EqualTo(Environment.Grass));
        }

        [Test]
        [Category("PrePush")]
        public void ALockedTap_LeavesTheOpeningEnvironment()
        {
            PlanetMap map = NewMap(NewProgress());

            map.TryPlay(Level(Environment.Earth, 1));

            Assert.That(map.OpeningEnvironment, Is.EqualTo(Environment.Grass));
            Assert.That(File.Exists(Path.Combine(_folder, SaveService.FileName)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void ASaveFromBeforeTheMap_OpensOnGrass()
        {
            File.WriteAllText(Path.Combine(_folder, SaveService.FileName),
                "{\"_version\":1,\"_levels\":[{\"_environment\":\"Grass\",\"_number\":1,\"_stars\":2}]}");

            PlanetMap map = NewMap(NewProgress());

            Assert.That(map.OpeningEnvironment, Is.EqualTo(Environment.Grass));
            Assert.That(map.NodeStars(Grass(1)), Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void AnUnknownLastEnvironment_InTheSave_OpensOnGrass()
        {
            File.WriteAllText(Path.Combine(_folder, SaveService.FileName), "{\"_version\":1,\"_lastEnvironment\":\"Moon\"}");

            Assert.That(NewMap(NewProgress()).OpeningEnvironment, Is.EqualTo(Environment.Grass));
        }

        private PlanetMap NewMap(ProgressService progress)
        {
            return new PlanetMap(progress, id => _scenes.Contains(id));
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
