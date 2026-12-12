using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class PauseTests
    {
        private const float Frame = 1f / 50f;
        private const float Tick = SimulationClock.SecondsPerTick;

        private LevelDefinition _definition;

        [SetUp]
        public void SetUp()
        {
            BubbleKind baseline = LevelFixtures.LoadBaseline();
            _definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(baseline, BubbleSize.Large, 40f, 30f, 90f, BubbleSpeedStep.Normal),
                new LevelFixtures.Spawn(baseline, BubbleSize.Medium, 70f, 200f, 0f, BubbleSpeedStep.Fast));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_KeepsItsPartTick_AcrossAPause()
        {
            var accumulator = new TickAccumulator();
            accumulator.Advance(Tick * 0.5f);
            accumulator.Paused = true;
            accumulator.Advance(3f);

            accumulator.Paused = false;

            Assert.That(accumulator.Advance(Tick * 0.5f), Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void Simulation_ResumesExactly_WherePauseStoppedIt()
        {
            var uninterrupted = new Run(_definition);
            uninterrupted.Frames(40);

            var paused = new Run(_definition);
            paused.Frames(17);
            paused.Accumulator.Paused = true;
            paused.Frames(300);
            paused.Accumulator.Paused = false;
            paused.Frames(23);

            Assert.That(paused.Simulation.ElapsedTicks, Is.EqualTo(uninterrupted.Simulation.ElapsedTicks));
            Assert.That(paused.Accumulator.Alpha, Is.EqualTo(uninterrupted.Accumulator.Alpha).Within(1e-4f));
            Assert.That(paused.Simulation.Player.Frame.Up, Is.EqualTo(uninterrupted.Simulation.Player.Frame.Up));
            Assert.That(paused.Simulation.BubblesRemaining, Is.EqualTo(uninterrupted.Simulation.BubblesRemaining));
            for (int i = 0; i < uninterrupted.Simulation.BubblesRemaining; i++)
            {
                Assert.That(paused.Simulation.Bubbles[i].Frame.Up, Is.EqualTo(uninterrupted.Simulation.Bubbles[i].Frame.Up));
                Assert.That(paused.Simulation.Bubbles[i].Height, Is.EqualTo(uninterrupted.Simulation.Bubbles[i].Height));
            }
        }

        [Test]
        [Category("PrePush")]
        public void Simulation_StepsNoTick_WhilePaused()
        {
            var run = new Run(_definition);
            run.Frames(10);
            int ticks = run.Simulation.ElapsedTicks;
            Vector3 bubble = run.Simulation.Bubbles[0].Frame.Up;

            run.Accumulator.Paused = true;
            run.Frames(500);

            Assert.That(run.Simulation.ElapsedTicks, Is.EqualTo(ticks));
            Assert.That(run.Simulation.Bubbles[0].Frame.Up, Is.EqualTo(bubble));
        }

        // Drives a Simulation the way LevelEntry does: frame time through a TickAccumulator, walking forward the whole time.
        private sealed class Run
        {
            public Run(LevelDefinition definition)
            {
                Simulation = new LevelSimulation(definition);
            }

            public LevelSimulation Simulation { get; }

            public TickAccumulator Accumulator { get; } = new TickAccumulator();

            public void Frames(int count)
            {
                for (int f = 0; f < count; f++)
                {
                    int steps = Accumulator.Advance(Frame);
                    for (int i = 0; i < steps; i++)
                    {
                        Simulation.Step(new TickInput(Simulation.Player.Frame.Forward, false));
                    }
                }
            }
        }
    }
}
