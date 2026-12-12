using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class RopeTests
    {
        private const float PlanetRadius = 20f;
        private static readonly TickInput _fire = new TickInput(Vector3.zero, true);

        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void Rope_FiresAlongTheAimAngle_FromAboveThePlayersFeet()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            RopeTuning tuning = RopeTuning.Default;

            simulation.Step(_fire);

            RopeState rope = simulation.Rope;
            Assert.That(rope.IsActive, Is.True);
            Assert.That(Vector3.Distance(rope.Origin, Vector3.up * (PlanetRadius + tuning.FireHeight)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Angle(rope.Direction, Vector3.forward), Is.EqualTo(80f).Within(1e-2f), "80° above the horizon");
            Assert.That(Vector3.Dot(rope.Direction, Vector3.up), Is.EqualTo(Mathf.Sin(80f * Mathf.Deg2Rad)).Within(1e-4f));
            Assert.That(rope.Length, Is.EqualTo(tuning.Speed * SimulationClock.SecondsPerTick).Within(1e-4f));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_Fired_EmitsRopeFired_FromItsOrigin_OnceAShot()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);

            Assert.That(simulation.Events.Count, Is.EqualTo(1));
            Assert.That(simulation.Events[0].Type, Is.EqualTo(LevelEventType.RopeFired));
            Assert.That(Vector3.Distance(simulation.Events[0].Position, simulation.Rope.Origin), Is.LessThan(1e-4f));

            simulation.Step(_fire);
            Assert.That(simulation.Events.Count, Is.EqualTo(0), "firing again while the Rope is out fires nothing");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_DefaultWeapon_Is14MetresLong_At30MetresPerSecond_From1Point2Metres()
        {
            RopeTuning tuning = RopeTuning.Default;

            Assert.That(tuning.MaxLength, Is.EqualTo(14f));
            Assert.That(tuning.Speed, Is.EqualTo(30f));
            Assert.That(tuning.FireHeight, Is.EqualTo(1.2f));
            Assert.That(tuning.AimDegrees, Is.EqualTo(80f));
        }

        [Test]
        [Category("PrePush")]
        public void Rope_RetractsAtTheWeaponsMaximumLength()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            RopeTuning tuning = RopeTuning.Default;
            int ticksToMax = Mathf.CeilToInt(tuning.MaxLength / (tuning.Speed * SimulationClock.SecondsPerTick));

            simulation.Step(_fire);
            LevelFixtures.Run(simulation, ticksToMax - 2);
            Assert.That(simulation.Rope.IsActive, Is.True);
            Assert.That(simulation.Rope.Length, Is.LessThan(tuning.MaxLength));

            simulation.Step(default);

            Assert.That(simulation.Rope.IsActive, Is.False);
            Assert.That(simulation.PreviousRope.IsActive, Is.True);
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_OnlyOneAtATime_FiringAgainWhileItGrowsDoesNothing()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            simulation.Step(_fire);
            RopeState first = simulation.Rope;

            simulation.Step(new TickInput(Vector3.right, true));

            Assert.That(simulation.Rope.Origin, Is.EqualTo(first.Origin));
            Assert.That(simulation.Rope.Direction, Is.EqualTo(first.Direction));
            Assert.That(simulation.Rope.Length, Is.EqualTo(first.Length * 2f).Within(1e-4f));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_CanFireAgain_OnceItHasRetracted()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            simulation.Step(_fire);
            while (simulation.Rope.IsActive)
            {
                simulation.Step(_fire);
            }

            simulation.Step(_fire);

            Assert.That(simulation.Rope.IsActive, Is.True);
            Assert.That(simulation.Rope.Length, Is.EqualTo(RopeTuning.Default.Speed * SimulationClock.SecondsPerTick).Within(1e-4f));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_PopsTheFirstBubbleItTouches_AndRetracts()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                OnTheAimLine(BubbleSize.Giant),
                OnTheAimLine(BubbleSize.Small));
            var simulation = new LevelSimulation(definition);
            Assert.That(simulation.Bubbles.Count, Is.EqualTo(2));

            simulation.Step(_fire);
            while (simulation.Rope.IsActive)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(1), "one Rope pops at most one Bubble");
            Assert.That(simulation.Bubbles[0].Size, Is.EqualTo(BubbleSize.Giant), "the nearer Small Bubble is popped first");
            Assert.That(simulation.PreviousBubbles.Count, Is.EqualTo(1));
            Assert.That(simulation.ElapsedTicks, Is.LessThan(10), "retracted on the pop, long before its maximum length");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_ReachesAGiantAtApex_AndPopsIt_IntoTwoLarge()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, OnTheAimLine(BubbleSize.Giant));
            var simulation = new LevelSimulation(definition);
            int popped = 0;
            int split = 0;

            simulation.Step(_fire);
            while (simulation.Rope.IsActive)
            {
                simulation.Step(default);
                for (int i = 0; i < simulation.Events.Count; i++)
                {
                    popped += simulation.Events[i].Type == LevelEventType.BubblePopped ? 1 : 0;
                    split += simulation.Events[i].Type == LevelEventType.BubbleSplit ? 1 : 0;
                }
            }

            Assert.That(popped, Is.EqualTo(1));
            Assert.That(split, Is.EqualTo(1));
            Assert.That(simulation.BubblesRemaining, Is.EqualTo(2));
            Assert.That(simulation.Bubbles[0].Size, Is.EqualTo(BubbleSize.Large));
            Assert.That(simulation.Bubbles[1].Size, Is.EqualTo(BubbleSize.Large));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_LeavesBubblesItDoesNotTouch()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 45f, 180f, 90f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            while (simulation.Rope.IsActive)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(1));
            Object.DestroyImmediate(definition);
        }

        // A spawn whose centre, at its apex, lies on the Aim line of a Rope fired at the start: ahead of the player, heading away.
        private LevelFixtures.Spawn OnTheAimLine(BubbleSize size)
        {
            RopeTuning tuning = RopeTuning.Default;
            float centreHeight = _baseline.Apex(size) + BubbleRadii.For(size);
            Vector3 origin = Vector3.up * (PlanetRadius + tuning.FireHeight);
            float aim = tuning.AimDegrees * Mathf.Deg2Rad;
            Vector3 direction = Vector3.up * Mathf.Sin(aim) + Vector3.forward * Mathf.Cos(aim);

            // |origin + direction * d| = PlanetRadius + centreHeight, solved for d.
            float b = Vector3.Dot(origin, direction);
            float c = origin.sqrMagnitude - ((PlanetRadius + centreHeight) * (PlanetRadius + centreHeight));
            float distance = -b + Mathf.Sqrt((b * b) - c);
            Vector3 centre = origin + (direction * distance);

            return new LevelFixtures.Spawn(_baseline, size, SphereMath.ArcDegrees(Vector3.up, centre), 0f, 0f, BubbleSpeedStep.Slow);
        }
    }
}
