using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class BubbleTests
    {
        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void BaselineKind_IsABubbleKindAsset_WithTheCatalogApexesAndGravity()
        {
            Assert.That(_baseline, Is.Not.Null, $"no BubbleKind at {LevelFixtures.BaselinePath}");
            Assert.That(_baseline.Apex(BubbleSize.Small), Is.EqualTo(3.5f));
            Assert.That(_baseline.Apex(BubbleSize.Medium), Is.EqualTo(5f));
            Assert.That(_baseline.Apex(BubbleSize.Large), Is.EqualTo(6.5f));
            Assert.That(_baseline.Apex(BubbleSize.Giant), Is.EqualTo(8f));
            Assert.That(_baseline.BounceGravity, Is.EqualTo(14f));
        }

        [Test]
        [Category("PrePush")]
        public void BubbleKindTuning_CopiesTheAsset_SoPlayNeverReadsIt()
        {
            var kind = Object.Instantiate(_baseline);
            var tuning = new BubbleKindTuning(kind);
            Object.DestroyImmediate(kind);

            Assert.That(tuning.Apex(BubbleSize.Giant), Is.EqualTo(8f));
            Assert.That(tuning.BounceGravity, Is.EqualTo(14f));
            Assert.That(tuning.LaunchSpeed(BubbleSize.Small), Is.EqualTo(Mathf.Sqrt(2f * 14f * 3.5f)).Within(1e-4f));
        }

        [TestCase(BubbleSize.Small, 0.9f)]
        [TestCase(BubbleSize.Medium, 1.5f)]
        [TestCase(BubbleSize.Large, 2.3f)]
        [TestCase(BubbleSize.Giant, 3.2f)]
        [Category("PrePush")]
        public void BubbleSize_HasOneRadiusForEveryKind(BubbleSize size, float radius)
        {
            Assert.That(BubbleRadii.For(size), Is.EqualTo(radius));
        }

        [Test]
        [Category("PrePush")]
        public void ArtReferenceRadii_MatchBubbleRadii()
        {
            // BubbleKitBuilder.Radii sizes the pop and split effects and the reference scene; read by name, as no assembly may reference Bubbling.Art.Editor.
            System.Type builder = System.Type.GetType("Bubbling.Art.Editor.BubbleKitBuilder, Bubbling.Art.Editor");
            Assert.That(builder, Is.Not.Null, "BubbleKitBuilder is missing");
            var radii = (float[])builder.GetField("Radii").GetValue(null);

            Assert.That(radii, Is.EqualTo(new[] { BubbleRadii.For(BubbleSize.Small), BubbleRadii.For(BubbleSize.Medium), BubbleRadii.For(BubbleSize.Large), BubbleRadii.For(BubbleSize.Giant) }));
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_Spawns_AtItsApex_AtItsArcAndBearingFromThePlayerStart()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Large, 60f, 90f, 0f, BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);

            BubbleState bubble = simulation.Bubbles[0];

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(1));
            Assert.That(bubble.Height, Is.EqualTo(6.5f));
            Assert.That(bubble.VerticalSpeed, Is.EqualTo(0f));
            Assert.That(SphereMath.ArcDegrees(Vector3.up, bubble.Frame.Up), Is.EqualTo(60f).Within(1e-3f));
            Assert.That(Vector3.Dot(bubble.Frame.Up, Vector3.right), Is.GreaterThan(0.8f), "bearing 90° is to the start's right");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_Heading0_TravelsAwayFromThePlayerStart_AtItsSpeedStep()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 60f, 0f, 0f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);

            LevelFixtures.Run(simulation, SimulationClock.TicksPerSecond * 2);

            float expectedArc = 60f + (1.9f * 2f / PlanetRadii.Medium * Mathf.Rad2Deg);
            Assert.That(SphereMath.ArcDegrees(Vector3.up, simulation.Bubbles[0].Frame.Up), Is.EqualTo(expectedArc).Within(0.01f));
            Assert.That(simulation.Bubbles[0].TravelSpeed, Is.EqualTo(1.9f));
            Object.DestroyImmediate(definition);
        }

        [TestCase(BubbleSize.Small, 3.5f, 1.41f)]
        [TestCase(BubbleSize.Medium, 5f, 1.69f)]
        [TestCase(BubbleSize.Large, 6.5f, 1.93f)]
        [TestCase(BubbleSize.Giant, 8f, 2.14f)]
        [Category("PrePush")]
        public void Bubble_PeaksAtItsFixedApex_OnEveryBounce(BubbleSize size, float apex, float bounceSeconds)
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Small,
                new LevelFixtures.Spawn(_baseline, size, 90f, 0f, 90f, BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);

            const int Bounces = 5;
            var peaks = new float[Bounces];
            var landingTicks = new int[Bounces + 1];
            int landings = 0;
            float previousSpeed = simulation.Bubbles[0].VerticalSpeed;
            while (landings <= Bounces && simulation.ElapsedTicks < 60 * 60)
            {
                simulation.Step(default);
                BubbleState bubble = simulation.Bubbles[0];
                if (bubble.VerticalSpeed > 0f && previousSpeed <= 0f)
                {
                    landingTicks[landings] = simulation.ElapsedTicks;
                    landings++;
                }
                else if (landings > 0 && landings <= Bounces)
                {
                    peaks[landings - 1] = Mathf.Max(peaks[landings - 1], bubble.Height);
                }

                previousSpeed = bubble.VerticalSpeed;
            }

            Assert.That(landings, Is.EqualTo(Bounces + 1));
            for (int i = 0; i < Bounces; i++)
            {
                Assert.That(peaks[i], Is.EqualTo(apex).Within(0.1f), $"bounce {i + 1}");
                Assert.That(landingTicks[i + 1] - landingTicks[i], Is.EqualTo(bounceSeconds * 60f).Within(2f), $"bounce {i + 1} length in ticks");
            }

            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_SpeedStep_LeavesTheBounceUnchanged()
        {
            LevelDefinition slow = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Medium, 90f, 0f, 0f, BubbleSpeedStep.Slow));
            LevelDefinition normal = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Medium, 90f, 0f, 0f, BubbleSpeedStep.Normal));
            var slowSimulation = new LevelSimulation(slow);
            var normalSimulation = new LevelSimulation(normal);

            for (int i = 0; i < 300; i++)
            {
                slowSimulation.Step(default);
                normalSimulation.Step(default);
                Assert.That(slowSimulation.Bubbles[0].Height, Is.EqualTo(normalSimulation.Bubbles[0].Height), $"tick {i + 1}");
            }

            Assert.That(normalSimulation.Bubbles[0].TravelSpeed, Is.EqualTo(3.2f));
            Object.DestroyImmediate(slow);
            Object.DestroyImmediate(normal);
        }

        [Test]
        [Category("PrePush")]
        public void Step_KeepsThePreviousBubbleState_ForViewsToInterpolate()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 90f, 0f, 0f, BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);
            LevelFixtures.Run(simulation, 10);
            BubbleState before = simulation.Bubbles[0];

            simulation.Step(default);

            Assert.That(simulation.PreviousBubbles.Count, Is.EqualTo(1));
            Assert.That(simulation.PreviousBubbles[0].Height, Is.EqualTo(before.Height));
            Assert.That(simulation.PreviousBubbles[0].Frame.Up, Is.EqualTo(before.Frame.Up));
            Object.DestroyImmediate(definition);
        }
    }
}
