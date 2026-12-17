using System.Collections.Generic;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using Bubbling.Simulation.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class RopeTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly TickInput _fire = new TickInput(Vector3.zero, true);

        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void Rope_DefaultWeapon_Fires45Degrees_At12MetresPerSecond_Under20MetresPerSecondSquared_UpTo13Metres()
        {
            RopeTuning tuning = RopeTuning.Default;

            Assert.That(tuning.FireHeight, Is.EqualTo(1.2f));
            Assert.That(tuning.AimDegrees, Is.EqualTo(45f));
            Assert.That(tuning.LaunchSpeed, Is.EqualTo(12f));
            Assert.That(tuning.Gravity, Is.EqualTo(20f));
            Assert.That(tuning.MaxLength, Is.EqualTo(13f));
            Assert.That(tuning.HitRadius, Is.EqualTo(0.15f));
        }

        [Test]
        [Category("PrePush")]
        public void Rope_IsLaunchedAt45Degrees_TowardThePlayersFacing_FromAboveTheirFeet()
        {
            RopeTuning tuning = RopeTuning.Default;
            var player = new PlayerState(TangentFrame.Create(Vector3.up, Vector3.right), 0f, 0f);

            RopeState rope = RopeMotion.Fire(player, tuning, 20f, new RopeTrail(tuning.MaxTrailPoints), 7, 1);

            Assert.That(rope.IsActive, Is.True);
            Assert.That(rope.PointCount, Is.EqualTo(1));
            Assert.That(Vector3.Distance(rope.Origin, Vector3.up * (20f + tuning.FireHeight)), Is.LessThan(Tolerance));
            Assert.That(rope.TipVelocity.magnitude, Is.EqualTo(tuning.LaunchSpeed).Within(Tolerance));
            Assert.That(Vector3.Angle(rope.TipVelocity, Vector3.right), Is.EqualTo(45f).Within(1e-2f), "45° above the horizon, toward the facing");
            Assert.That(rope.TipVelocity.y, Is.GreaterThan(0f));
            Assert.That(rope.Seed, Is.EqualTo(7));
        }

        [Test]
        [Category("PrePush")]
        public void Rope_TipGainsTheRopeGravityTowardThePlanetsCentre_ThenMovesByItsNewVelocity()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            float dt = SimulationClock.SecondsPerTick;

            simulation.Step(_fire);
            for (int tick = 0; tick < 30; tick++)
            {
                RopeState before = simulation.Ropes[0];
                simulation.Step(default);
                RopeState after = simulation.Ropes[0];

                Vector3 expectedVelocity = before.TipVelocity - (before.Tip.normalized * (RopeTuning.Default.Gravity * dt));
                Assert.That(Vector3.Distance(after.TipVelocity, expectedVelocity), Is.LessThan(Tolerance));
                Assert.That(Vector3.Distance(after.Tip, before.Tip + (expectedVelocity * dt)), Is.LessThan(Tolerance));
                Assert.That(after.Origin, Is.EqualTo(before.Origin), "the fire point stays where it was fired");
                Assert.That(after.PointCount, Is.EqualTo(before.PointCount + 1), "one trail point a tick");
            }

            Object.DestroyImmediate(definition);
        }

        [TestCase(PlanetRadiusStep.Small, 6.7f, 78, 3.7f)]
        [TestCase(PlanetRadiusStep.Medium, 7.6f, 73, 3.5f)]
        [TestCase(PlanetRadiusStep.Large, 7.9f, 69, 3.3f)]
        [Category("PrePush")]
        public void Rope_OnFlatGround_ArcsDownToTheGroundAhead_AndRetractsThere(PlanetRadiusStep step, float landsAt, int flightTicks, float highest)
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(step);
            var simulation = new LevelSimulation(definition);
            float planetRadius = simulation.PlanetRadius;
            float top = 0f;

            simulation.Step(_fire);
            int ticks = 1;
            while (simulation.Ropes[0].IsActive)
            {
                top = Mathf.Max(top, simulation.Ropes[0].Tip.magnitude - planetRadius);
                simulation.Step(default);
                ticks++;
            }

            Vector3 landing = simulation.PreviousRopes[0].Tip;
            Assert.That(ticks, Is.EqualTo(flightTicks).Within(2));
            Assert.That(SphereMath.ArcDegrees(Vector3.up, landing) * Mathf.Deg2Rad * planetRadius, Is.EqualTo(landsAt).Within(0.2f), "lands ahead, along the surface");
            Assert.That(Mathf.Abs(landing.x), Is.LessThan(Tolerance), "on the player's facing");
            Assert.That(landing.z, Is.GreaterThan(0f));
            Assert.That(top, Is.EqualTo(highest).Within(0.2f));
            Assert.That(simulation.PreviousRopes[0].Length, Is.LessThan(RopeTuning.Default.MaxLength), "it lands before the trail reaches 13 m");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_RetractsWhenItsTrailReachesTheMaximumLength()
        {
            // With no Rope gravity the tip never comes down; only the 22 m cap ends the shot.
            var weightless = new RopeTuning(1.2f, 45f, 17f, 0f, 22f, 0.15f);
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition, PlayerTuning.Default, weightless);
            float perTick = 17f * SimulationClock.SecondsPerTick;

            simulation.Step(_fire);
            while (simulation.Ropes[0].IsActive)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.PreviousRopes[0].Length, Is.LessThan(22f));
            Assert.That(simulation.PreviousRopes[0].Length, Is.GreaterThanOrEqualTo(22f - perTick - Tolerance));
            Assert.That(simulation.ElapsedTicks, Is.EqualTo(Mathf.CeilToInt(22f / perTick)).Within(1));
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
            Assert.That(Vector3.Distance(simulation.Events[0].Position, simulation.Ropes[0].Origin), Is.LessThan(Tolerance));

            simulation.Step(_fire);
            Assert.That(simulation.Events.Count, Is.EqualTo(0), "firing again while the Rope is out fires nothing");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_FiringAgainWithinTheCooldown_DoesNothing()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            simulation.Step(_fire);
            Vector3 origin = simulation.Ropes[0].Origin;

            simulation.Step(new TickInput(Vector3.right, true));

            Assert.That(simulation.Ropes[0].Origin, Is.EqualTo(origin), "the trail stays where it was drawn while the player walks on");
            Assert.That(simulation.Ropes[0].PointCount, Is.EqualTo(3));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_CanFireAgain_OnceItHasRetracted()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            simulation.Step(_fire);
            while (simulation.Ropes[0].IsActive)
            {
                simulation.Step(_fire);
            }

            simulation.Step(_fire);

            Assert.That(simulation.Ropes[0].IsActive, Is.True);
            Assert.That(simulation.Ropes[0].PointCount, Is.EqualTo(2));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_PopsABubbleThatRollsIntoItsTrail_WhileTheTipFliesOn_AndRetracts()
        {
            // A Giant 5 m ahead, rolling toward the player, falls from its apex onto Rope the tip drew 5 m ahead a few ticks before.
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Large,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, MetresAhead(5f, PlanetRadiusStep.Large), 0f, 180f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            RopeTouch hit = RopeTouch.None;
            Vector3 popped = Vector3.zero;
            while (simulation.Ropes[0].IsActive)
            {
                simulation.Step(default);
                if (simulation.RopeHits[0].IsTouch)
                {
                    hit = simulation.RopeHits[0];
                    popped = simulation.Events[0].Position;
                }
            }

            Assert.That(hit.IsTouch, Is.True, "popped");
            Assert.That(simulation.Events[0].Type, Is.EqualTo(LevelEventType.BubblePopped));
            Assert.That(simulation.BubblesRemaining, Is.EqualTo(2), "the Giant split");
            Assert.That(hit.IsTipHit, Is.False, "touched on Rope drawn on an earlier tick");
            Assert.That(hit.RopeVelocity, Is.EqualTo(Vector3.zero), "the trail lies still");
            Assert.That(hit.DistanceAlong, Is.LessThan(simulation.PreviousRopes[0].Length - 1f), "well behind the tip");
            Assert.That(Vector3.Distance(hit.Point, popped), Is.LessThanOrEqualTo(BubbleRadii.For(BubbleSize.Giant) + 0.15f + Tolerance), "the hit point is where it touched");
            Assert.That(simulation.PreviousRopes[0].Length, Is.LessThan(17f), "retracted on the pop, before it landed");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_RopeHit_IsNoneOnTicksThatPopNothing()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);

            Assert.That(simulation.RopeHits[0].IsTouch, Is.False);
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
            while (simulation.Ropes[0].IsActive)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(1));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void FirstTouched_ABubbleBesideTheMiddleOfTheTrail_IsATrailHit_WithinTheHitRadius()
        {
            RopeState rope = FlownRope(40);
            Vector3 middle = rope.Point(20);
            Vector3 side = Vector3.Cross(rope.Point(21) - rope.Point(19), middle).normalized;
            float radius = BubbleRadii.For(BubbleSize.Medium);

            RopeTouch touch = RopeMotion.FirstTouched(rope, Bubbles(BubbleAt(middle + (side * (radius + 0.1f)), BubbleSize.Medium)), 20f, 0.15f);
            RopeTouch miss = RopeMotion.FirstTouched(rope, Bubbles(BubbleAt(middle + (side * (radius + 0.2f)), BubbleSize.Medium)), 20f, 0.15f);

            Assert.That(touch.IsTouch, Is.True, "within the 0.15 m hit radius");
            Assert.That(touch.BubbleIndex, Is.EqualTo(0));
            Assert.That(touch.IsTipHit, Is.False);
            Assert.That(touch.RopeVelocity, Is.EqualTo(Vector3.zero));
            Vector3 centre = middle + (side * (radius + 0.1f));
            Assert.That(Vector3.Distance(touch.Point, centre), Is.LessThanOrEqualTo(radius + 0.15f + Tolerance), "on the trail, within reach");
            Assert.That(touch.DistanceAlong, Is.InRange(rope.LengthAt(20) - 0.5f, rope.LengthAt(20)), "where it first reaches the trail, from the fire point");
            Assert.That(miss.IsTouch, Is.False, "0.05 m beyond the hit radius");
        }

        [Test]
        [Category("PrePush")]
        public void FirstTouched_OnThePieceGrownThisTick_IsATipHit_AtTheTipsVelocity()
        {
            RopeState rope = FlownRope(40);
            Vector3 tip = rope.Tip;
            Vector3 ahead = rope.TipVelocity.normalized;
            float radius = BubbleRadii.For(BubbleSize.Small);

            RopeTouch touch = RopeMotion.FirstTouched(rope, Bubbles(BubbleAt(tip + (ahead * (radius + 0.1f)), BubbleSize.Small)), 20f, 0.15f);

            Assert.That(touch.IsTouch, Is.True);
            Assert.That(touch.IsTipHit, Is.True);
            Assert.That(touch.RopeVelocity, Is.EqualTo(rope.TipVelocity));
            Assert.That(touch.DistanceAlong, Is.EqualTo(rope.Length).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void FirstTouched_TwoBubbles_TheOneNearerTheFirePointAlongTheTrailWins()
        {
            RopeState rope = FlownRope(40);
            BubbleState far = BubbleAt(rope.Point(30), BubbleSize.Small);
            BubbleState near = BubbleAt(rope.Point(10), BubbleSize.Small);

            RopeTouch touch = RopeMotion.FirstTouched(rope, Bubbles(far, near), 20f, 0.15f);

            Assert.That(touch.BubbleIndex, Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void Zigzag_SameShot_DrawsTheSameLine_AndAnotherShotDrawsADifferentOne()
        {
            RopeState rope = FlownRope(60);
            int sameSeed = RopeZigzag.Seed(new LevelId(Environment.Grass, 3), 120);
            int otherTick = RopeZigzag.Seed(new LevelId(Environment.Grass, 3), 121);
            int otherLevel = RopeZigzag.Seed(new LevelId(Environment.Grass, 4), 120);
            var first = new Vector3[RopeZigzag.MaxPoints(RopeTuning.Default)];
            var second = new Vector3[first.Length];
            var other = new Vector3[first.Length];

            int count = RopeZigzag.Draw(WithSeed(rope, sameSeed), rope.Length, first);
            RopeZigzag.Draw(WithSeed(rope, RopeZigzag.Seed(new LevelId(Environment.Grass, 3), 120)), rope.Length, second);
            RopeZigzag.Draw(WithSeed(rope, otherTick), rope.Length, other);

            Assert.That(otherTick, Is.Not.EqualTo(sameSeed));
            Assert.That(otherLevel, Is.Not.EqualTo(sameSeed));
            Assert.That(count, Is.EqualTo(Mathf.CeilToInt(rope.Length / RopeZigzag.Spacing) + 1));
            float difference = 0f;
            for (int i = 0; i < count; i++)
            {
                Assert.That(second[i], Is.EqualTo(first[i]));
                difference = Mathf.Max(difference, Vector3.Distance(first[i], other[i]));
            }

            Assert.That(difference, Is.GreaterThan(0.05f), "two shots look different");
        }

        [Test]
        [Category("PrePush")]
        public void Zigzag_MovesEachPoint005To015MetresSquareOffTheArc_ButNotTheFirePointOrTheEnd()
        {
            RopeState rope = FlownRope(60);
            var points = new Vector3[RopeZigzag.MaxPoints(RopeTuning.Default)];

            int count = RopeZigzag.Draw(rope, rope.Length, points);

            Assert.That(points[0], Is.EqualTo(rope.Origin));
            Assert.That(Vector3.Distance(points[count - 1], rope.Tip), Is.LessThan(Tolerance));
            for (int i = 1; i < count - 1; i++)
            {
                float offArc = DistanceToTrail(rope, points[i]);
                Assert.That(offArc, Is.InRange(RopeZigzag.MinOffset - 0.005f, RopeZigzag.MaxOffset + Tolerance), "point " + i);
            }
        }

        [Test]
        [Category("PrePush")]
        public void Zigzag_PointsKeepTheirOffsets_AsTheRopeFliesOn()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            var simulation = new LevelSimulation(definition);
            var early = new Vector3[RopeZigzag.MaxPoints(RopeTuning.Default)];
            var late = new Vector3[early.Length];
            simulation.Step(_fire);
            LevelFixtures.Run(simulation, 30);
            int earlyCount = RopeZigzag.Draw(simulation.Ropes[0], simulation.Ropes[0].Length, early);

            LevelFixtures.Run(simulation, 20);
            RopeZigzag.Draw(simulation.Ropes[0], simulation.Ropes[0].Length, late);

            for (int i = 0; i < earlyCount - 1; i++)
            {
                Assert.That(Vector3.Distance(late[i], early[i]), Is.LessThan(Tolerance), "point " + i + " does not flicker");
            }

            Object.DestroyImmediate(definition);
        }

        // A default Rope fired from the Medium Planet's player start and flown a number of ticks, still in the air.
        private static RopeState FlownRope(int ticks)
        {
            RopeTuning tuning = RopeTuning.Default;
            var player = new PlayerState(PlayerStart.Frame, 0f, 0f);
            RopeState rope = RopeMotion.Fire(player, tuning, 20f, new RopeTrail(tuning.MaxTrailPoints), 12345, 1);
            for (int i = 0; i < ticks; i++)
            {
                rope = RopeMotion.Fly(rope, tuning);
            }

            return rope;
        }

        private static RopeState WithSeed(in RopeState rope, int seed)
        {
            return new RopeState(rope.Trail, rope.PointCount, rope.TipVelocity, seed, rope.FiredTick);
        }

        // A baseline Bubble whose centre is at a world point above the Medium Planet.
        private BubbleState BubbleAt(Vector3 centre, BubbleSize size)
        {
            float lowest = centre.magnitude - 20f - BubbleRadii.For(size);
            var frame = TangentFrame.Create(centre.normalized, Vector3.ProjectOnPlane(Vector3.forward, centre.normalized).normalized);
            return new BubbleState(new BubbleKindTuning(_baseline), size, frame, lowest, 0f, 0f);
        }

        private static List<BubbleState> Bubbles(params BubbleState[] bubbles)
        {
            return new List<BubbleState>(bubbles);
        }

        private static float DistanceToTrail(in RopeState rope, Vector3 point)
        {
            float nearest = float.MaxValue;
            for (int i = 1; i < rope.PointCount; i++)
            {
                Vector3 from = rope.Point(i - 1);
                Vector3 piece = rope.Point(i) - from;
                float t = Mathf.Clamp01(Vector3.Dot(point - from, piece) / piece.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector3.Distance(point, from + (piece * t)));
            }

            return nearest;
        }

        private static float MetresAhead(float metres, PlanetRadiusStep step)
        {
            return metres / PlanetRadii.For(step) * Mathf.Rad2Deg;
        }
    }
}
