using Bubbling.Simulation.Levels;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class LeashFramingTests
    {
        [TestCase(PlanetRadiusStep.Small, 32f, 26f)]
        [TestCase(PlanetRadiusStep.Medium, 40f, 30f)]
        [TestCase(PlanetRadiusStep.Large, 50f, 35f)]
        [Category("PrePush")]
        public void LeashCamera_SitsTwoRadiiPlus20MetresFromTheCentre(PlanetRadiusStep step, float fromCentre, float aboveSurface)
        {
            float radius = PlanetRadii.For(step);

            Assert.That(LeashFraming.DistanceFromCentre(radius), Is.EqualTo(fromCentre).Within(0.1f));
            Assert.That(LeashFraming.DistanceFromCentre(radius) - radius, Is.EqualTo(aboveSurface).Within(0.1f));
        }

        [Test]
        [Category("PrePush")]
        public void LeashAngle_Stays18Degrees()
        {
            Assert.That(LeashFraming.LeashDegrees, Is.EqualTo(18f));
        }

        [Test]
        [Category("PrePush")]
        public void LeashCamera_StaysAtLeast18MetresAboveTheTopOfTheHighestGrassBubbleAtApex()
        {
            // A Giant's top at apex is 8.0 + 6.4 = 14.4 m; on the Large Planet, where Grass 6 puts it, the camera is 35 m up.
            Assert.That(LeashFraming.DistanceFromCentre(PlanetRadii.Large) - PlanetRadii.Large - 14.4f, Is.GreaterThanOrEqualTo(18f));
        }
    }
}
