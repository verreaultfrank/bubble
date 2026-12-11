using Bubbling.Simulation;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class SimulationClockTests
    {
        [Test]
        [Category("PrePush")]
        public void Clock_Steps60TimesPerSecond()
        {
            Assert.That(SimulationClock.TicksPerSecond, Is.EqualTo(60));
        }

        [TestCase(1.5f, 90)]
        [TestCase(1f, 60)]
        [TestCase(0.1f, 6)]
        [TestCase(0f, 0)]
        [Category("PrePush")]
        public void SecondsToTicks_ReturnsNearestWholeTick(float seconds, int expectedTicks)
        {
            Assert.That(SimulationClock.SecondsToTicks(seconds), Is.EqualTo(expectedTicks));
        }
    }
}
