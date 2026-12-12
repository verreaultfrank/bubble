using Bubbling.Simulation;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class TickAccumulatorTests
    {
        private const float Tick = SimulationClock.SecondsPerTick;

        [Test]
        [Category("PrePush")]
        public void Accumulator_StepsOnce_ForOneTickOfFrameTime()
        {
            var accumulator = new TickAccumulator();

            Assert.That(accumulator.Advance(Tick), Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_StepsTwice_ForATwoTickFrame()
        {
            var accumulator = new TickAccumulator();

            Assert.That(accumulator.Advance(Tick * 2f), Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_CarriesPartTicks_AndReportsHowFarIntoTheNextTickTheFrameIs()
        {
            var accumulator = new TickAccumulator();

            Assert.That(accumulator.Advance(Tick * 0.25f), Is.EqualTo(0));
            Assert.That(accumulator.Alpha, Is.EqualTo(0.25f).Within(1e-3f));

            Assert.That(accumulator.Advance(Tick), Is.EqualTo(1));
            Assert.That(accumulator.Alpha, Is.EqualTo(0.25f).Within(1e-3f));
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_StepsAtSixtyHertz_WhateverTheFrameRate()
        {
            var accumulator = new TickAccumulator();
            int steps = 0;

            for (int frame = 0; frame < 144; frame++)
            {
                steps += accumulator.Advance(1f / 144f);
            }

            Assert.That(steps, Is.InRange(59, 60));
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_CapsTheStepsOfOneLongFrame_AndDropsTheRest()
        {
            var accumulator = new TickAccumulator();

            Assert.That(accumulator.Advance(2f), Is.EqualTo(TickAccumulator.MaxStepsPerFrame));
            Assert.That(accumulator.Advance(0f), Is.EqualTo(0));
            Assert.That(accumulator.Alpha, Is.LessThan(1f));
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_StepsNothing_WhilePaused()
        {
            var accumulator = new TickAccumulator();
            accumulator.Advance(Tick * 0.5f);

            accumulator.Paused = true;

            Assert.That(accumulator.Advance(Tick * 10f), Is.EqualTo(0));
            Assert.That(accumulator.Alpha, Is.EqualTo(0.5f).Within(1e-3f));
        }

        [Test]
        [Category("PrePush")]
        public void Accumulator_DoesNotCatchUpThePausedTime_WhenResumed()
        {
            var accumulator = new TickAccumulator();
            accumulator.Paused = true;
            accumulator.Advance(5f);

            accumulator.Paused = false;

            Assert.That(accumulator.Advance(Tick), Is.EqualTo(1));
        }
    }
}
