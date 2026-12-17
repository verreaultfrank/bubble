using System.Collections.Generic;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class LivesTests
    {
        private const float PlanetRadius = 20f;
        private const int Guard = 1200;

        private BubbleKind _baseline;
        private LevelDefinition _definition;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();

            // A slow Giant just ahead of the start, heading back over it: it lands on the standing player about a second in.
            _definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 5f, 0f, 180f, BubbleSpeedStep.Slow));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [Test]
        [Category("PrePush")]
        public void Player_Has3Lives_AtEachLevelStart()
        {
            var simulation = new LevelSimulation(_definition);

            Assert.That(simulation.Lives, Is.EqualTo(3));
            Assert.That(simulation.IsInvulnerable, Is.False);
            Assert.That(simulation.IsFailed, Is.False);
        }

        [TestCase(1.95f, true)]
        [TestCase(2.05f, false)]
        [Category("PrePush")]
        public void Bubble_TouchesThePlayer_WhenItsSphereReachesTheCapsuleTop(float lowestPoint, bool touches)
        {
            // Capsule top 1.6 m + 0.4 m: a Bubble straight above touches while its lowest point is under 2.0 m.
            PlayerState player = StandingPlayer();
            BubbleState bubble = SmallBubbleAt(Vector3.up, lowestPoint);

            Assert.That(PlayerCapsule.Touches(player, bubble, PlanetRadius), Is.EqualTo(touches));
        }

        [TestCase(1.25f, true)]
        [TestCase(1.35f, false)]
        [Category("PrePush")]
        public void Bubble_TouchesThePlayer_WhenItsSphereReachesTheCapsuleSide(float gap, bool touches)
        {
            // A Small Bubble (0.9 m) beside the capsule line, centre 1.25 m up: it touches within 0.9 + 0.4 = 1.3 m of the line.
            PlayerState player = StandingPlayer();
            float centreRadius = PlanetRadius + 0.35f + BubbleRadii.For(BubbleSize.Small);
            float degrees = Mathf.Asin(gap / centreRadius) * Mathf.Rad2Deg;
            Vector3 up = Quaternion.AngleAxis(degrees, Vector3.right) * Vector3.up;
            BubbleState bubble = SmallBubbleAt(up, 0.35f);

            Assert.That(PlayerCapsule.Touches(player, bubble, PlanetRadius), Is.EqualTo(touches));
        }

        [Test]
        [Category("PrePush")]
        public void Touch_CostsExactlyOneLife_AndStartsInvulnerability_AndTheBubbleKeepsMoving()
        {
            var simulation = new LevelSimulation(_definition);

            int hitTick = StepUntilHit(simulation);

            Assert.That(hitTick, Is.GreaterThan(0), "the Giant lands on the player");
            Assert.That(simulation.Lives, Is.EqualTo(2));
            Assert.That(simulation.IsInvulnerable, Is.True);
            Assert.That(simulation.InvulnerableTicksLeft, Is.EqualTo(90), "1.5 s at 60 Hz");
            Assert.That(Types(simulation.Events), Is.EqualTo(new[] { LevelEventType.PlayerHit }));
            Assert.That(simulation.Events[0].Size, Is.EqualTo(BubbleSize.Giant));

            BubbleState bubble = simulation.Bubbles[0];
            Assert.That(simulation.Bubbles.Count, Is.EqualTo(1), "the Bubble is not popped");
            Assert.That(bubble.Size, Is.EqualTo(BubbleSize.Giant));
            Assert.That(bubble.TravelSpeed, Is.EqualTo(BubbleSpeeds.For(BubbleSpeedStep.Slow)), "the Bubble is not pushed");
            simulation.Step(default);
            Assert.That(Vector3.Distance(simulation.Bubbles[0].Frame.Up, bubble.Frame.Up), Is.GreaterThan(0f), "Bubbles keep moving");
        }

        [Test]
        [Category("PrePush")]
        public void Invulnerability_Lasts90Ticks_AndIsNotExtendedByOverlap()
        {
            var simulation = new LevelSimulation(_definition);
            StepUntilHit(simulation);
            int overlappingTicks = 0;

            for (int i = 1; i < 90; i++)
            {
                simulation.Step(default);
                overlappingTicks += PlayerCapsule.Touches(simulation.Player, simulation.Bubbles[0], PlanetRadius) ? 1 : 0;
                Assert.That(simulation.IsInvulnerable, Is.True, $"still invulnerable {i} ticks after the hit");
                Assert.That(simulation.InvulnerableTicksLeft, Is.EqualTo(90 - i), "the countdown never restarts");
                Assert.That(simulation.Lives, Is.EqualTo(2), "a touch while invulnerable costs no Life");
                Assert.That(simulation.Events.Count, Is.EqualTo(0));
            }

            simulation.Step(default);

            Assert.That(overlappingTicks, Is.GreaterThan(0), "the Bubble still overlapped the player while invulnerable");
            Assert.That(simulation.IsInvulnerable, Is.False, "90 ticks after the hit, the invulnerability is over");
            Assert.That(simulation.Lives, Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void LosingTheLastLife_FailsTheLevel_Once()
        {
            var simulation = new LevelSimulation(_definition);
            var hitTicks = new List<int>();
            var hitEvents = new List<LevelEventType[]>();

            // The player stays under the Giant, so every bounce lands on them.
            for (int i = 0; i < Guard && !simulation.IsFailed; i++)
            {
                simulation.Step(new TickInput(Chase(simulation)));
                if (simulation.Events.Count > 0)
                {
                    hitTicks.Add(simulation.ElapsedTicks);
                    hitEvents.Add(Types(simulation.Events));
                    Assert.That(simulation.Lives, Is.EqualTo(3 - hitTicks.Count), "each hit costs exactly one Life");
                }
            }

            Assert.That(simulation.IsFailed, Is.True);
            Assert.That(simulation.Lives, Is.EqualTo(0));
            Assert.That(hitTicks.Count, Is.EqualTo(3));
            Assert.That(hitTicks[1] - hitTicks[0], Is.GreaterThanOrEqualTo(90));
            Assert.That(hitTicks[2] - hitTicks[1], Is.GreaterThanOrEqualTo(90));
            Assert.That(hitEvents[0], Is.EqualTo(new[] { LevelEventType.PlayerHit }));
            Assert.That(hitEvents[1], Is.EqualTo(new[] { LevelEventType.PlayerHit }));
            Assert.That(hitEvents[2], Is.EqualTo(new[] { LevelEventType.PlayerHit, LevelEventType.LevelFailed }));

            for (int i = 0; i < 300; i++)
            {
                simulation.Step(new TickInput(Chase(simulation)));
                Assert.That(simulation.Events.Count, Is.EqualTo(0), "Level failed is emitted once and no more hits follow");
            }

            Assert.That(simulation.Lives, Is.EqualTo(0));
        }

        [Test]
        [Category("PrePush")]
        public void FailedLevel_FiresNoRope()
        {
            var simulation = new LevelSimulation(_definition);
            for (int i = 0; i < Guard && !simulation.IsFailed; i++)
            {
                simulation.Step(new TickInput(Chase(simulation)));
            }

            simulation.Step(new TickInput(Vector3.zero, true));

            Assert.That(simulation.IsFailed, Is.True);
            Assert.That(simulation.Ropes[0].IsActive, Is.False);
        }

        // Steps until a Bubble touches the player; returns the tick it happened on, or -1.
        private static int StepUntilHit(LevelSimulation simulation)
        {
            for (int i = 0; i < Guard; i++)
            {
                simulation.Step(default);
                if (simulation.Events.Count > 0 && simulation.Events[0].Type == LevelEventType.PlayerHit)
                {
                    return simulation.ElapsedTicks;
                }
            }

            return -1;
        }

        // A full stick push toward the spot under the first Bubble.
        private static Vector3 Chase(LevelSimulation simulation)
        {
            Vector3 up = simulation.Player.Frame.Up;
            Vector3 toward = SphereMath.ProjectOnTangent(simulation.Bubbles[0].Frame.Up - up, up);
            return toward.sqrMagnitude < 1e-8f ? Vector3.zero : toward.normalized;
        }

        private static PlayerState StandingPlayer()
        {
            return new PlayerState(TangentFrame.Create(Vector3.up, Vector3.forward), 0f);
        }

        private BubbleState SmallBubbleAt(Vector3 up, float lowestPoint)
        {
            return new BubbleState(
                new BubbleKindTuning(_baseline), BubbleSize.Small, TangentFrame.Create(up, Vector3.forward), lowestPoint, 0f, 0f);
        }

        private static LevelEventType[] Types(IReadOnlyList<LevelEvent> events)
        {
            var types = new LevelEventType[events.Count];
            for (int i = 0; i < events.Count; i++)
            {
                types[i] = events[i].Type;
            }

            return types;
        }
    }
}
