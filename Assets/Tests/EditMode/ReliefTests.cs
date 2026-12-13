using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class ReliefTests
    {
        private const float PlanetRadius = 20f;
        private const float Tolerance = 1e-3f;
        private static readonly TickInput _fire = new TickInput(Vector3.zero, true);

        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void Relief_IsFlat_WithNoFeatures()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
            Relief relief = Relief.For(definition);

            Assert.That(relief.HeightAt(Vector3.up), Is.EqualTo(0f));
            Assert.That(relief.HeightAt(new Vector3(0.3f, -0.8f, 0.2f)), Is.EqualTo(0f));
            Assert.That(relief.IsBlockingAt(Vector3.forward), Is.False);
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Relief_Hill_IsFullHeightAtItsCentre_AndMeetsTheGroundAtItsRadius()
        {
            Relief relief = Make(Hill(30f, 5f, 2f, false));

            Assert.That(relief.HeightAt(OnBearingLine(30f)), Is.EqualTo(2f).Within(Tolerance));
            Assert.That(relief.HeightAt(OnBearingLine(30f, 2.5f)), Is.EqualTo(2f * 0.75f * 0.75f * 0.75f).Within(Tolerance), "(1 - t²)³ at half its radius");
            Assert.That(relief.HeightAt(OnBearingLine(30f, -2.5f)), Is.EqualTo(2f * 0.75f * 0.75f * 0.75f).Within(Tolerance), "round: the same on both sides");
            Assert.That(relief.HeightAt(OnBearingLine(30f, 5f)), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(relief.HeightAt(OnBearingLine(30f, 6f)), Is.EqualTo(0f));
        }

        [Test]
        [Category("PrePush")]
        public void Relief_Heights_AddUp_WhereFeaturesOverlap()
        {
            Relief relief = Make(Hill(30f, 5f, 2f, false), Hill(30f, 5f, 1.5f, true), new ReliefFeature(ReliefShape.Crater, 30f, 0f, 0f, 0f, 5f, 1f, false));

            Assert.That(relief.HeightAt(OnBearingLine(30f)), Is.EqualTo(2f + 1.5f - 1f).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Relief_RidgeAndValley_FollowTheirArc_AndEndRounded()
        {
            // Both run across the bearing line (heading 90), 12 m long and 2 m either side of the arc.
            Relief ridge = Make(new ReliefFeature(ReliefShape.Ridge, 30f, 0f, 90f, 12f, 2f, 3f, false));
            Relief valley = Make(new ReliefFeature(ReliefShape.Valley, 30f, 0f, 90f, 12f, 2f, 3f, false));
            Vector3 centre = OnBearingLine(30f);

            Assert.That(ridge.HeightAt(AlongTheArc(centre, 0f)), Is.EqualTo(3f).Within(Tolerance));
            Assert.That(ridge.HeightAt(AlongTheArc(centre, 5.5f)), Is.EqualTo(3f).Within(Tolerance), "full height all along the arc");
            Assert.That(ridge.HeightAt(AlongTheArc(centre, -5.5f)), Is.EqualTo(3f).Within(Tolerance));
            Assert.That(ridge.HeightAt(AlongTheArc(centre, 7f)), Is.EqualTo(3f * 0.75f * 0.75f * 0.75f).Within(Tolerance), "a rounded end, 1 m past it");
            Assert.That(ridge.HeightAt(AlongTheArc(centre, 8.5f)), Is.EqualTo(0f));
            Assert.That(ridge.HeightAt(OnBearingLine(30f, 1f)), Is.EqualTo(3f * 0.75f * 0.75f * 0.75f).Within(Tolerance), "1 m across the arc");
            Assert.That(ridge.HeightAt(OnBearingLine(30f, 2.5f)), Is.EqualTo(0f));
            Assert.That(valley.HeightAt(AlongTheArc(centre, 5.5f)), Is.EqualTo(-3f).Within(Tolerance), "a valley is a sunken ridge");
            Assert.That(valley.HeightAt(OnBearingLine(30f, 1f)), Is.EqualTo(-3f * 0.75f * 0.75f * 0.75f).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Relief_Crater_SinksToItsDepth_InsideARaisedRim()
        {
            Relief relief = Make(new ReliefFeature(ReliefShape.Crater, 30f, 0f, 0f, 0f, 6f, 2f, true));

            Assert.That(relief.HeightAt(OnBearingLine(30f)), Is.EqualTo(-2f).Within(Tolerance));
            Assert.That(relief.HeightAt(OnBearingLine(30f, 6f)), Is.EqualTo(Relief.CraterRimShare * 2f).Within(Tolerance), "the rim top at its radius");
            Assert.That(relief.HeightAt(OnBearingLine(30f, 8f)), Is.EqualTo(0f).Within(Tolerance), "the rim reaches a third further out");
            Assert.That(relief.IsBlockingAt(OnBearingLine(30f, 7.9f)), Is.True);
            Assert.That(relief.IsBlockingAt(OnBearingLine(30f, 8.1f)), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void Relief_IsInsideBlocking_OnlyBelowABlockingFeaturesSurface()
        {
            Relief blocking = Make(Hill(30f, 5f, 2f, true));
            Relief decorative = Make(Hill(30f, 5f, 2f, false));
            Vector3 top = OnBearingLine(30f);

            Assert.That(blocking.IsInsideBlocking(top, 1.9f), Is.True);
            Assert.That(blocking.IsInsideBlocking(top, 2.1f), Is.False, "above the surface");
            Assert.That(blocking.IsInsideBlocking(OnBearingLine(30f, 6f), -1f), Is.False, "off the feature");
            Assert.That(decorative.IsInsideBlocking(top, 1.9f), Is.False, "non-blocking Relief never blocks");
        }

        [Test]
        [Category("PrePush")]
        public void Player_StandsOnTheRelief_AndFollowsItWhileWalking()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium), Hill(0f, 5f, 1.5f, false));
            var simulation = new LevelSimulation(definition);

            Assert.That(simulation.Player.Height, Is.EqualTo(1.5f).Within(Tolerance));
            Assert.That(simulation.Player.WorldPosition(simulation.PlanetRadius).magnitude, Is.EqualTo(PlanetRadius + 1.5f).Within(Tolerance));

            bool onTheSlope = false;
            for (int i = 0; i < 120; i++)
            {
                simulation.Step(new TickInput(SphereMath.ProjectOnTangent(Vector3.forward, simulation.Player.Frame.Up).normalized, false));
                float ground = simulation.Relief.HeightAt(simulation.Player.Frame.Up);
                Assert.That(simulation.Player.Height, Is.EqualTo(ground).Within(Tolerance), $"tick {i + 1}");
                onTheSlope |= ground > 0.1f && ground < 1.4f;
            }

            Assert.That(onTheSlope, Is.True);
            Assert.That(simulation.Player.Height, Is.EqualTo(0f), "walked off the hill");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_SpawnsAtItsApex_AboveTheReliefUnderIt()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, new LevelFixtures.Spawn(_baseline, BubbleSize.Large, 60f, 0f, 0f, BubbleSpeedStep.Slow)),
                Hill(60f, 6f, 2f, false));
            var simulation = new LevelSimulation(definition);

            Assert.That(simulation.Bubbles[0].Height, Is.EqualTo(2f + _baseline.Apex(BubbleSize.Large)).Within(Tolerance));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_LandsOnTheRelief_AndPeaksAtItsApexAboveWhereItLanded()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 52f, 0f, 0f, BubbleSpeedStep.Slow)),
                Hill(60f, 12f, 2f, false));
            var simulation = new LevelSimulation(definition);
            float apex = _baseline.Apex(BubbleSize.Small);
            float landedOn = float.NaN;
            float peak = float.MinValue;
            int checkedBounces = 0;
            bool landedOnTheSlope = false;

            for (int i = 0; i < 600; i++)
            {
                simulation.Step(default);
                BubbleState bubble = simulation.Bubbles[0];
                float ground = simulation.Relief.HeightAt(bubble.Frame.Up);
                Assert.That(bubble.Height, Is.GreaterThanOrEqualTo(ground - Tolerance), $"tick {i + 1}: never below the ground");
                if (simulation.PreviousBubbles[0].VerticalSpeed < 0f && bubble.VerticalSpeed > 0f)
                {
                    if (!float.IsNaN(landedOn))
                    {
                        Assert.That(peak - landedOn, Is.EqualTo(apex).Within(0.05f), $"bounce ending at tick {i + 1}");
                        checkedBounces++;
                    }

                    landedOn = ground;
                    landedOnTheSlope |= ground > 0.2f && ground < 1.8f;
                    peak = float.MinValue;
                }

                peak = Mathf.Max(peak, bubble.Height);
            }

            Assert.That(checkedBounces, Is.GreaterThanOrEqualTo(3));
            Assert.That(landedOnTheSlope, Is.True);
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_TurnsBack_AtBlockingRelief_AtTheSameSpeed()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, new LevelFixtures.Spawn(_baseline, BubbleSize.Medium, 60f, 0f, 0f, BubbleSpeedStep.Normal)),
                Wall(70f, true));
            var simulation = new LevelSimulation(definition);
            float farthest = 0f;
            int reversals = 0;

            for (int i = 0; i < 300; i++)
            {
                simulation.Step(default);
                BubbleState bubble = simulation.Bubbles[0];
                farthest = Mathf.Max(farthest, SphereMath.ArcDegrees(Vector3.up, bubble.Frame.Up));
                reversals += Vector3.Dot(simulation.PreviousBubbles[0].Frame.Forward, bubble.Frame.Forward) < 0f ? 1 : 0;
                Assert.That(bubble.TravelSpeed, Is.EqualTo(BubbleSpeeds.For(BubbleSpeedStep.Normal)));
            }

            Assert.That(reversals, Is.EqualTo(1));
            Assert.That(farthest, Is.LessThan(70f - (1f / PlanetRadius * Mathf.Rad2Deg)), "it never reaches the wall's foot");
            Assert.That(SphereMath.ArcDegrees(Vector3.up, simulation.Bubbles[0].Frame.Up), Is.LessThan(50f), "on its way back");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_TravelsOver_NonBlockingRelief()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, new LevelFixtures.Spawn(_baseline, BubbleSize.Medium, 60f, 0f, 0f, BubbleSpeedStep.Normal)),
                new ReliefFeature(ReliefShape.Ridge, 70f, 0f, 90f, 30f, 2f, 1f, false));
            var simulation = new LevelSimulation(definition);

            LevelFixtures.Run(simulation, 300);

            Assert.That(SphereMath.ArcDegrees(Vector3.up, simulation.Bubbles[0].Frame.Up), Is.GreaterThan(75f));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_PassesOverBlockingRelief_WhenItsUndersideIsAboveTheSurface()
        {
            Relief relief = Make(Hill(30f, 3f, 1f, true));
            var frame = TangentFrame.Create(OnBearingLine(30f, -1f), Vector3.forward);
            float radius = BubbleRadii.For(BubbleSize.Small);

            Assert.That(BubbleMotion.IsBlocked(frame, 1.2f, radius, relief, PlanetRadius), Is.False);
            Assert.That(BubbleMotion.IsBlocked(frame, 0.5f, radius, relief, PlanetRadius), Is.True);
            Assert.That(BubbleMotion.IsBlocked(frame, 0.5f, radius, Make(Hill(30f, 3f, 1f, false)), PlanetRadius), Is.False, "non-blocking: it lands instead");
        }

        [Test]
        [Category("PrePush")]
        public void Rope_RetractsOnBlockingRelief_WithoutPoppingTheBubbleBehindIt()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, OnTheAimLine(BubbleSize.Giant)),
                Pillar(true));
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            int ticks = 1;
            while (simulation.Rope.IsActive)
            {
                Assert.That(RopeMotion.FirstBlockedDistance(simulation.Rope, simulation.Relief, PlanetRadius), Is.LessThan(0f), "still clear of the Relief while out");
                simulation.Step(default);
                ticks++;
            }

            Assert.That(simulation.PreviousRope.Length, Is.LessThan(5f), "stopped at the pillar, short of the Bubble");
            Assert.That(ticks, Is.LessThan(Mathf.CeilToInt(RopeTuning.Default.MaxLength / (RopeTuning.Default.Speed * SimulationClock.SecondsPerTick))));
            Assert.That(simulation.Bubbles.Count, Is.EqualTo(1));
            Assert.That(simulation.Bubbles[0].Size, Is.EqualTo(BubbleSize.Giant), "not popped");
            Assert.That(simulation.Events.Count, Is.EqualTo(0));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_GoesThroughNonBlockingRelief_AndPopsTheBubbleBehindIt()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, OnTheAimLine(BubbleSize.Giant)),
                Pillar(false));
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            while (simulation.Rope.IsActive)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(2), "the Giant split");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Rope_FiresFromAboveThePlayersFeet_OnTheRelief()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium), Hill(0f, 5f, 1.5f, false));
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);

            Assert.That(simulation.Rope.Origin.magnitude, Is.EqualTo(PlanetRadius + 1.5f + RopeTuning.Default.FireHeight).Within(Tolerance));
            Object.DestroyImmediate(definition);
        }

        private static Relief Make(params ReliefFeature[] features)
        {
            return new Relief(features, PlayerStart.Frame, PlanetRadius);
        }

        private static ReliefFeature Hill(float arcDegrees, float radius, float height, bool blocking)
        {
            return new ReliefFeature(ReliefShape.Hill, arcDegrees, 0f, 0f, 0f, radius, height, blocking);
        }

        // A tall ridge across the bearing line: a wall a Bubble cannot clear.
        private static ReliefFeature Wall(float arcDegrees, bool blocking)
        {
            return new ReliefFeature(ReliefShape.Ridge, arcDegrees, 0f, 90f, 30f, 1f, 20f, blocking);
        }

        // A thin tall hill 0.8 m ahead of the player start, across the Rope's Aim line and short of a Bubble on it.
        private static ReliefFeature Pillar(bool blocking)
        {
            return new ReliefFeature(ReliefShape.Hill, 0.8f / PlanetRadius * Mathf.Rad2Deg, 0f, 0f, 0f, 0.4f, 12f, blocking);
        }

        // A direction on the great circle from the player start along bearing 0, an arc from it, plus metres along the surface.
        private static Vector3 OnBearingLine(float arcDegrees, float metres = 0f)
        {
            return SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, arcDegrees + (metres / PlanetRadius * Mathf.Rad2Deg));
        }

        // A direction metres along the surface from a centre on the bearing line, across it (heading 90).
        private static Vector3 AlongTheArc(Vector3 centre, float metres)
        {
            return SphereMath.AlongGreatCircle(centre, Vector3.right, metres / PlanetRadius * Mathf.Rad2Deg);
        }

        // A spawn whose centre, at its apex, lies on the Aim line of a Rope fired at the start: ahead of the player, heading away.
        private LevelFixtures.Spawn OnTheAimLine(BubbleSize size)
        {
            RopeTuning tuning = RopeTuning.Default;
            float centreHeight = _baseline.Apex(size) + BubbleRadii.For(size);
            Vector3 origin = Vector3.up * (PlanetRadius + tuning.FireHeight);
            float aim = tuning.AimDegrees * Mathf.Deg2Rad;
            Vector3 direction = Vector3.up * Mathf.Sin(aim) + Vector3.forward * Mathf.Cos(aim);
            float b = Vector3.Dot(origin, direction);
            float c = origin.sqrMagnitude - ((PlanetRadius + centreHeight) * (PlanetRadius + centreHeight));
            float distance = -b + Mathf.Sqrt((b * b) - c);
            Vector3 centre = origin + (direction * distance);

            return new LevelFixtures.Spawn(_baseline, size, SphereMath.ArcDegrees(Vector3.up, centre), 0f, 0f, BubbleSpeedStep.Slow);
        }
    }
}
