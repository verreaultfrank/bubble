using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    /// <summary>The impact-driven split: docs/design/bubbles.md 1.5.1 to 1.5.5, with the worked examples A to G of 1.5.4.</summary>
    public class ImpactSplitTests
    {
        private const float PlanetRadius = 20f;
        private const float Normal = 3.2f;
        private const float Slow = 1.9f;
        private const float TipSpeed = 10f;
        private static readonly TickInput _fire = new TickInput(Vector3.zero, true);

        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void A_HeadOnDeadCentre_HalvesTheSpeed_InAWide150DegreeFan()
        {
            BubbleState parent = Parent(Normal, 0f);
            var impact = new BubbleImpact(-Forward * TipSpeed, Centre(parent) + (Forward * parent.Radius));

            AssertSplit(parent, impact, closing: -10f, factor: 0.5f, speed: 1.6f, offset: 0f, halfAngle: 75f);
        }

        [Test]
        [Category("PrePush")]
        public void B_SameDirectionDeadCentre_SpeedsUp_ToThe4Point5Limit()
        {
            BubbleState parent = Parent(Normal, 0f);
            var impact = new BubbleImpact(Forward * TipSpeed, Centre(parent) - (Forward * parent.Radius));

            AssertSplit(parent, impact, closing: 10f, factor: 1.5f, speed: 4.5f, offset: 0f, halfAngle: 75f);
        }

        [Test]
        [Category("PrePush")]
        public void C_CrosswiseNearTheRim_KeepsTheSpeed_InANarrowFan()
        {
            BubbleState parent = Parent(Normal, 0f);
            Vector3 relative = ((Vector3.right * TipSpeed) - (Forward * Normal)).normalized;
            Vector3 toHit = (-0.4359f * relative) + (0.9f * Vector3.up);
            var impact = new BubbleImpact(Vector3.right * TipSpeed, Centre(parent) + (toHit * parent.Radius));

            AssertSplit(parent, impact, closing: 0f, factor: 1f, speed: 3.2f, offset: 0.9f, halfAngle: 25.5f);
        }

        [Test]
        [Category("PrePush")]
        public void D_HeadOnNearTheRim_HalvesTheSpeed_InANarrowFan()
        {
            BubbleState parent = Parent(Normal, 0f);
            Vector3 toHit = (0.6f * Forward) + (0.8f * Vector3.up);
            var impact = new BubbleImpact(-Forward * TipSpeed, Centre(parent) + (toHit * parent.Radius));

            AssertSplit(parent, impact, closing: -10f, factor: 0.5f, speed: 1.6f, offset: 0.8f, halfAngle: 31f);
        }

        [Test]
        [Category("PrePush")]
        public void E_TrailHit_UnderAFallingBubble_KeepsTheSpeed_InAFairlyWideFan()
        {
            // w = −v is 3.2 m/s back and 10 m/s up; n points straight down; b = √(1 − (10 / 10.5)²) = 0.305, α = 58.2°.
            // (bubbles.md rounds (n · ŵ)² to 0.907 and gets b = 0.29, α = 59°.)
            BubbleState parent = Parent(Normal, -10f);
            var impact = new BubbleImpact(Vector3.zero, Centre(parent) - (Vector3.up * parent.Radius));

            AssertSplit(parent, impact, closing: 0f, factor: 1f, speed: 3.2f, offset: 0.305f, halfAngle: 58.2f);
        }

        [Test]
        [Category("PrePush")]
        public void F_SlowParentHeadOn_GivesVerySlowChildren()
        {
            BubbleState parent = Parent(Slow, 0f);
            var impact = new BubbleImpact(-Forward * TipSpeed, Centre(parent) + (Forward * parent.Radius));

            AssertSplit(parent, impact, closing: -10f, factor: 0.5f, speed: 0.95f, offset: 0f, halfAngle: 75f);
        }

        [Test]
        [Category("PrePush")]
        public void G_EachHeadOnGeneration_IsSlower_ButNeverUnderHalfAMetrePerSecond()
        {
            float first = BubbleMotion.ChildSpeed(Normal, -TipSpeed);
            float second = BubbleMotion.ChildSpeed(first, -TipSpeed);
            float third = BubbleMotion.ChildSpeed(second, -TipSpeed);

            Assert.That(first, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(second, Is.EqualTo(0.8f).Within(1e-4f));
            Assert.That(third, Is.EqualTo(0.5f).Within(1e-4f), "the floor");
        }

        [Test]
        [Category("PrePush")]
        public void ChildSpeed_StaysWithinHalfAndFourAndAHalfMetresPerSecond_ForAnyHit()
        {
            for (float parent = 0.5f; parent <= 4.5f; parent += 0.25f)
            {
                for (float closing = -40f; closing <= 40f; closing += 2f)
                {
                    float speed = BubbleMotion.ChildSpeed(parent, closing);
                    Assert.That(speed, Is.InRange(BubbleMotion.MinChildSpeed, BubbleMotion.MaxChildSpeed), parent + " m/s, c = " + closing);
                }
            }
        }

        [Test]
        [Category("PrePush")]
        public void GrazingHit_GivesChildrenCloserTogether_ThanACentreHit_OnTheSameBubble()
        {
            BubbleState parent = Parent(Normal, 0f);
            var centre = new BubbleImpact(-Forward * TipSpeed, Centre(parent) + (Forward * parent.Radius));
            var graze = new BubbleImpact(-Forward * TipSpeed, Centre(parent) + (Vector3.right * parent.Radius));

            Assert.That(Spread(parent, graze), Is.LessThan(Spread(parent, centre)));
            Assert.That(BubbleMotion.ImpactOffset(parent, graze, PlanetRadius), Is.EqualTo(1f).Within(1e-3f), "a hit square to the Rope's motion grazes the rim");
        }

        [Test]
        [Category("PrePush")]
        public void SlowRelativeMotion_ReadsAsADeadCentreHit()
        {
            BubbleState parent = Parent(Normal, 0f);
            var impact = new BubbleImpact(Forward * (Normal + 0.05f), Centre(parent) + (Vector3.right * parent.Radius));

            Assert.That(BubbleMotion.ImpactOffset(parent, impact, PlanetRadius), Is.EqualTo(0f));
        }

        [Test]
        [Category("PrePush")]
        public void RopeHitHeadOn_SlowsTheChildren_InTheSimulation()
        {
            // A Medium Bubble 8 m ahead rolls at the player; the first shot's tip meets it on its way down, about 6 m out.
            float parentSpeed = PopWithTheRope(BubbleSize.Medium, 8f, 180f, BubbleSpeedStep.Normal, out LevelSimulation simulation, out RopeTouch hit);

            Assert.That(hit.IsTipHit, Is.True);
            for (int i = 0; i < simulation.BubblesRemaining; i++)
            {
                Assert.That(simulation.Bubbles[i].TravelSpeed, Is.LessThan(parentSpeed - 0.5f), "head-on: slower than a plain split");
                Assert.That(simulation.Bubbles[i].TravelSpeed, Is.GreaterThanOrEqualTo(BubbleMotion.MinChildSpeed));
            }
        }

        [Test]
        [Category("PrePush")]
        public void RopeHitFromBehind_SpeedsTheChildrenUp_InTheSimulation()
        {
            // A Medium Bubble 4.5 m ahead rolls away from the player; the first shot's tip catches it from behind.
            float parentSpeed = PopWithTheRope(BubbleSize.Medium, 4.5f, 0f, BubbleSpeedStep.Slow, out LevelSimulation simulation, out RopeTouch hit);

            Assert.That(hit.IsTipHit, Is.True);
            for (int i = 0; i < simulation.BubblesRemaining; i++)
            {
                Assert.That(simulation.Bubbles[i].TravelSpeed, Is.GreaterThan(parentSpeed + 0.5f), "same direction: faster than a plain split");
                Assert.That(simulation.Bubbles[i].TravelSpeed, Is.LessThanOrEqualTo(BubbleMotion.MaxChildSpeed));
            }
        }

        private static Vector3 Forward => Vector3.forward;

        // A Normal or Slow Medium Bubble travelling along Forward, its lowest point 2 m up, falling at the given speed.
        private BubbleState Parent(float travelSpeed, float verticalSpeed)
        {
            var frame = TangentFrame.Create(Vector3.up, Forward);
            return new BubbleState(new BubbleKindTuning(_baseline), BubbleSize.Medium, frame, 2f, verticalSpeed, travelSpeed);
        }

        private static Vector3 Centre(in BubbleState bubble)
        {
            return bubble.Centre(PlanetRadius);
        }

        private static void AssertSplit(in BubbleState parent, in BubbleImpact impact, float closing, float factor, float speed, float offset, float halfAngle)
        {
            Assert.That(BubbleMotion.ClosingSpeed(parent, impact), Is.EqualTo(closing).Within(1e-3f), "c");
            Assert.That(BubbleMotion.SpeedFactor(closing), Is.EqualTo(factor).Within(1e-3f), "f");
            Assert.That(BubbleMotion.ImpactOffset(parent, impact, PlanetRadius), Is.EqualTo(offset).Within(0.01f), "b");

            BubbleMotion.Split(parent, impact, PlanetRadius, out BubbleState clockwise, out BubbleState anticlockwise);

            foreach (BubbleState child in new[] { clockwise, anticlockwise })
            {
                Assert.That(child.Size, Is.EqualTo(BubbleSize.Small));
                Assert.That(child.TravelSpeed, Is.EqualTo(speed).Within(1e-3f), "child speed");
                Assert.That(Vector3.Angle(child.Frame.Forward, parent.Frame.Forward), Is.EqualTo(halfAngle).Within(0.6f), "α");
                Assert.That(child.VerticalSpeed, Is.GreaterThan(0f), "the hop is unchanged");
                Assert.That(Vector3.Distance(child.Centre(PlanetRadius), parent.Centre(PlanetRadius)), Is.LessThan(1e-4f));
            }

            Vector3 middle = (clockwise.Frame.Forward + anticlockwise.Frame.Forward).normalized;
            Assert.That(Vector3.Angle(middle, parent.Frame.Forward), Is.LessThan(0.01f), "the fan is centred on the parent's travel direction");
            Assert.That(Vector3.Angle(clockwise.Frame.Forward, anticlockwise.Frame.Forward), Is.EqualTo(2f * halfAngle).Within(1.2f));
        }

        private static float Spread(in BubbleState parent, in BubbleImpact impact)
        {
            BubbleMotion.Split(parent, impact, PlanetRadius, out BubbleState clockwise, out BubbleState anticlockwise);
            return Vector3.Angle(clockwise.Frame.Forward, anticlockwise.Frame.Forward);
        }

        private static RopeTouch FirstHit(LevelSimulation simulation)
        {
            for (int i = 0; i < simulation.RopeHits.Count; i++)
            {
                if (simulation.RopeHits[i].IsTouch)
                {
                    return simulation.RopeHits[i];
                }
            }

            return RopeTouch.None;
        }

        // Fires the Rope on the Large Planet at a Bubble placed metres ahead with a heading, firing again whenever a shot misses, until it
        // pops; returns the parent's travel speed. The simulation is left on the pop's tick.
        private float PopWithTheRope(BubbleSize size, float metresAhead, float heading, BubbleSpeedStep step, out LevelSimulation simulation, out RopeTouch hit)
        {
            float arc = metresAhead / PlanetRadii.For(PlanetRadiusStep.Large) * Mathf.Rad2Deg;
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Large, new LevelFixtures.Spawn(_baseline, size, arc, 0f, heading, step));
            simulation = new LevelSimulation(definition);
            float parentSpeed = simulation.Bubbles[0].TravelSpeed;
            for (int tick = 0; tick < 600; tick++)
            {
                simulation.Step(_fire);
                hit = FirstHit(simulation);
                if (hit.IsTouch)
                {
                    Object.DestroyImmediate(definition);
                    return parentSpeed;
                }
            }

            Object.DestroyImmediate(definition);
            hit = RopeTouch.None;
            Assert.Fail("the Rope never popped the Bubble");
            return parentSpeed;
        }
    }
}
