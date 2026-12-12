using System.IO;
using System.Linq;
using Bubbling.Editor.Dev;
using Bubbling.Editor.Levels;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Dev;
using Bubbling.Simulation.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class DevOverlayTests
    {
        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void PopAll_ClearsTheLevel_AndRaisesLevelCleared()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 10f, 0f, 90f, BubbleSpeedStep.Normal),
                new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 90f, 180f, 150f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);
            LevelFixtures.Run(simulation, 30);

            int pops = DevCommands.PopAll(simulation);

            Assert.That(pops, Is.EqualTo(15 + 1), "2^n - 1 pops per spawn of size n, as the Rope would need");
            Assert.That(simulation.IsCleared, Is.True);
            Assert.That(simulation.BubblesRemaining, Is.EqualTo(0));
            Assert.That(simulation.ClearTicks, Is.EqualTo(30), "the clear time is the tick it was popped on");
            Assert.That(simulation.Events.Count(e => e.Type == LevelEventType.LevelCleared), Is.EqualTo(1));
            Assert.That(simulation.Events.Count(e => e.Type == LevelEventType.BubblePopped), Is.EqualTo(pops));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void PopAll_DoesNothing_OnceTheLevelIsCleared()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Medium, 10f, 0f, 90f, BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);
            DevCommands.PopAll(simulation);

            Assert.That(DevCommands.PopAll(simulation), Is.EqualTo(0));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void SlowMotion_StepsThroughHalfQuarterAndTenthSpeed_ThenBackToFullSpeed()
        {
            var slowMotion = new DevSlowMotion();
            Assert.That(slowMotion.Scale, Is.EqualTo(1f));
            Assert.That(slowMotion.IsSlowed, Is.False);

            float[] seen = new float[4];
            for (int i = 0; i < seen.Length; i++)
            {
                slowMotion.Next();
                seen[i] = slowMotion.Scale;
            }

            Assert.That(seen, Is.EqualTo(new[] { 0.5f, 0.25f, 0.1f, 1f }));
            Assert.That(slowMotion.IsSlowed, Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void SlowMotion_AtQuarterSpeed_StepsAQuarterOfTheTicks()
        {
            var slowMotion = new DevSlowMotion();
            slowMotion.Next();
            slowMotion.Next();
            var accumulator = new TickAccumulator();

            int ticks = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                ticks += accumulator.Advance(slowMotion.FrameSeconds(SimulationClock.SecondsPerTick));
            }

            Assert.That(ticks, Is.EqualTo(30));
        }

        [Test]
        [Category("PrePush")]
        public void LevelSelect_ListsEveryLevelScene()
        {
            Assert.That(
                DevLevelList.ScenePaths,
                Is.EqualTo(LevelProjectScan.FindLevelScenePaths()),
                "DevLevelList.cs is out of step with Assets/Levels/: run Bubbling > Dev > Refresh Level list.");
            Assert.That(
                File.ReadAllText(DevLevelListWriter.OutputPath),
                Is.EqualTo(DevLevelListWriter.Source(DevLevelList.ScenePaths)),
                "DevLevelList.cs was edited by hand: run Bubbling > Dev > Refresh Level list.");
        }
    }
}
