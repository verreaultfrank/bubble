using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class StarsTests
    {
        // Grass 1's numbers: a 20 s Fast-run target gives a 30 s Par time, 1800 ticks.
        private const int FastRunTargetSeconds = 20;
        private const int ParTimeTicks = 30 * 60;
        private const int Guard = 1200;

        private BubbleKind _baseline;
        private LevelDefinition _calm;
        private LevelDefinition _hitting;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();

            // A slow Small crossing far from the start on a Large Planet: it never comes closer than its spawn arc, so the player is never hit.
            _calm = LevelFixtures.WithFastRunTarget(
                LevelFixtures.MakeDefinition(
                    PlanetRadiusStep.Large,
                    new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 90f, 0f, 90f, BubbleSpeedStep.Slow)),
                FastRunTargetSeconds);

            // A slow Giant just ahead of the start, heading back over it: it lands on the standing player about a second in.
            _hitting = LevelFixtures.WithFastRunTarget(
                LevelFixtures.MakeDefinition(
                    PlanetRadiusStep.Medium,
                    new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 5f, 0f, 180f, BubbleSpeedStep.Slow)),
                FastRunTargetSeconds);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_calm);
            Object.DestroyImmediate(_hitting);
        }

        [TestCase(20, 30)]
        [TestCase(25, 40)]
        [TestCase(30, 45)]
        [TestCase(40, 60)]
        [TestCase(45, 70)]
        [TestCase(60, 90)]
        [Category("PrePush")]
        public void ParTime_Is1Point5TimesTheFastRunTarget_RoundedUpTo5Seconds(int fastRunTargetSeconds, int parTimeSeconds)
        {
            Assert.That(StarRules.ParTimeSeconds(fastRunTargetSeconds), Is.EqualTo(parTimeSeconds));
        }

        [Test]
        [Category("PrePush")]
        public void LevelSimulation_TakesItsParTime_FromTheLevelDefinition()
        {
            var simulation = new LevelSimulation(_calm);

            Assert.That(_calm.ParTimeSeconds, Is.EqualTo(30));
            Assert.That(simulation.ParTimeTicks, Is.EqualTo(ParTimeTicks));
        }

        [Test]
        [Category("PrePush")]
        public void Clearing_WithoutLosingALife_WithinParTime_Earns3Stars()
        {
            var simulation = new LevelSimulation(_calm);
            LevelFixtures.Run(simulation, 600);

            ClearAll(simulation);

            Assert.That(simulation.ClearTicks, Is.EqualTo(600));
            Assert.That(simulation.Stars, Is.EqualTo(3));
        }

        [Test]
        [Category("PrePush")]
        public void Clearing_OnTheLastTickOfParTime_IsWithinIt()
        {
            var simulation = new LevelSimulation(_calm);
            LevelFixtures.Run(simulation, ParTimeTicks);

            ClearAll(simulation);

            Assert.That(simulation.Stars, Is.EqualTo(3));
        }

        [Test]
        [Category("PrePush")]
        public void Clearing_WithoutLosingALife_AfterParTime_Earns2Stars()
        {
            var simulation = new LevelSimulation(_calm);
            LevelFixtures.Run(simulation, ParTimeTicks + 1);

            ClearAll(simulation);

            Assert.That(simulation.Lives, Is.EqualTo(3));
            Assert.That(simulation.Stars, Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void Clearing_AfterLosingALife_WithinParTime_Earns1Star()
        {
            var simulation = new LevelSimulation(_hitting);
            StepUntilHit(simulation);

            ClearAll(simulation);

            Assert.That(simulation.ClearTicks, Is.LessThan(ParTimeTicks));
            Assert.That(simulation.LivesLost, Is.EqualTo(1));
            Assert.That(simulation.Stars, Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void Clearing_AfterLosingALife_AfterParTime_Earns1Star()
        {
            Assert.That(StarRules.StarsFor(true, 2, ParTimeTicks + 1, ParTimeTicks), Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void NoStars_UntilTheLevelIsCleared()
        {
            var simulation = new LevelSimulation(_calm);
            LevelFixtures.Run(simulation, 60);

            Assert.That(simulation.IsCleared, Is.False);
            Assert.That(simulation.Stars, Is.EqualTo(0));
        }

        [Test]
        [Category("PrePush")]
        public void RunningPastParTime_NeverFailsTheLevel()
        {
            var simulation = new LevelSimulation(_calm);
            for (int i = 0; i < ParTimeTicks * 3; i++)
            {
                simulation.Step(default);
                for (int e = 0; e < simulation.Events.Count; e++)
                {
                    Assert.That(simulation.Events[e].Type, Is.Not.EqualTo(LevelEventType.LevelFailed));
                }
            }

            Assert.That(simulation.IsFailed, Is.False);
            Assert.That(simulation.Lives, Is.EqualTo(3));
            Assert.That(simulation.BubblesRemaining, Is.EqualTo(1));
        }

        // Pops every Bubble, as the dev overlay's pop-all will, until the Level is cleared.
        private static void ClearAll(LevelSimulation simulation)
        {
            for (int i = 0; i < 64 && !simulation.IsCleared; i++)
            {
                simulation.PopBubble(0);
            }

            Assert.That(simulation.IsCleared, Is.True);
        }

        private static void StepUntilHit(LevelSimulation simulation)
        {
            for (int i = 0; i < Guard && simulation.Lives == 3; i++)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.Lives, Is.EqualTo(2), "the Giant lands on the standing player");
        }
    }
}
