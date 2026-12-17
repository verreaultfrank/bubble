using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    /// <summary>Two live Ropes (docs/design/grass-levels.md, The Rope, Two live Ropes), counted in ticks.</summary>
    public class TwoRopesTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly TickInput _fire = new TickInput(Vector3.zero, true);
        private static readonly TickInput _walkRightAndFire = new TickInput(Vector3.right, true);
        private static readonly TickInput _walkRight = new TickInput(Vector3.right, false);

        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void TwoPresses15TicksApart_ThrowTwoRopes_BothOut_TheSecondFromWhereThePlayerIsNow()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Large);
            var simulation = new LevelSimulation(definition);

            simulation.Step(_walkRightAndFire);
            Vector3 firstOrigin = simulation.Ropes[0].Origin;
            Run(simulation, _walkRight, RopeTuning.FireCooldownTicks - 1);
            simulation.Step(_walkRightAndFire);

            Assert.That(simulation.LiveRopes, Is.EqualTo(2));
            Assert.That(simulation.Events.Count, Is.EqualTo(1));
            Assert.That(simulation.Events[0].Type, Is.EqualTo(LevelEventType.RopeFired));
            Assert.That(simulation.Ropes[0].Origin, Is.EqualTo(firstOrigin), "the first Rope stays where it was drawn");
            Vector3 expected = SphereMath.ToWorld(simulation.Player.Frame.Up, simulation.Player.Height + RopeTuning.Default.FireHeight, simulation.PlanetRadius);
            Assert.That(Vector3.Distance(simulation.Ropes[1].Origin, expected), Is.LessThan(Tolerance), "from the player's current position");
            Assert.That(Vector3.Distance(simulation.Ropes[1].Origin, firstOrigin), Is.GreaterThan(1f));
            Assert.That(Vector3.Dot(simulation.Ropes[1].TipVelocity.normalized, simulation.Player.Frame.Forward), Is.GreaterThan(0.6f), "toward their facing now");
            Assert.That(simulation.Ropes[1].Seed, Is.Not.EqualTo(simulation.Ropes[0].Seed), "each its own zigzag");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void APress10TicksAfterAShot_ThrowsNothing()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Large);
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            Run(simulation, default, 9);
            simulation.Step(_fire);

            Assert.That(simulation.LiveRopes, Is.EqualTo(1));
            Assert.That(simulation.Events.Count, Is.EqualTo(0));

            Run(simulation, default, 4);
            simulation.Step(_fire);
            Assert.That(simulation.LiveRopes, Is.EqualTo(2), "15 ticks after the shot it fires");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void AThirdPressWhileTwoAreOut_ThrowsNothing_AndTheNextPressAfterOneRetractsFires()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Large);
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            Run(simulation, default, RopeTuning.FireCooldownTicks - 1);
            simulation.Step(_fire);
            Run(simulation, default, RopeTuning.FireCooldownTicks - 1);
            simulation.Step(_fire);

            Assert.That(simulation.LiveRopes, Is.EqualTo(2));
            Assert.That(simulation.Events.Count, Is.EqualTo(0), "no third Rope, and none queued");

            int guard = 0;
            while (simulation.LiveRopes == 2 && guard++ < 200)
            {
                simulation.Step(default);
            }

            Assert.That(simulation.LiveRopes, Is.EqualTo(1), "the older Rope landed first");
            simulation.Step(_fire);
            Assert.That(simulation.LiveRopes, Is.EqualTo(2));
            Assert.That(simulation.Events[0].Type, Is.EqualTo(LevelEventType.RopeFired));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void EachRope_FliesAndRetracts_OnItsOwn()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Large);
            var simulation = new LevelSimulation(definition);
            int[] landed = { -1, -1 };

            simulation.Step(_fire);
            Run(simulation, default, RopeTuning.FireCooldownTicks - 1);
            simulation.Step(_fire);
            for (int tick = 0; tick < 200 && simulation.LiveRopes > 0; tick++)
            {
                simulation.Step(default);
                for (int slot = 0; slot < 2; slot++)
                {
                    if (landed[slot] < 0 && !simulation.Ropes[slot].IsActive && simulation.PreviousRopes[slot].IsActive)
                    {
                        landed[slot] = simulation.ElapsedTicks;
                    }
                }
            }

            Assert.That(landed[0], Is.EqualTo(69).Within(2), "the doc's flight on the Large Planet");
            Assert.That(landed[1] - landed[0], Is.EqualTo(RopeTuning.FireCooldownTicks), "the same flight, 15 ticks later");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void BothRopesOnOneBubbleOnTheSameTick_PopItOnce_ByTheOlderRope_AndTheYoungerStaysOut()
        {
            // Two Ropes fired from the same spot lay down the same points; a Giant 3 m ahead falls onto Rope both have drawn.
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Large,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 3f / PlanetRadii.Large * Mathf.Rad2Deg, 0f, 0f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);

            simulation.Step(_fire);
            Run(simulation, default, RopeTuning.FireCooldownTicks - 1);
            simulation.Step(_fire);
            Assert.That(simulation.LiveRopes, Is.EqualTo(2));

            int pops = 0;
            int guard = 0;
            BubbleState giant = simulation.Bubbles[0];
            while (pops == 0 && guard++ < 200)
            {
                giant = simulation.Bubbles[0];
                simulation.Step(default);
                pops = Count(simulation, LevelEventType.BubblePopped);
            }

            // The Giant as it was on the pop tick, before it split: the younger Rope touched it too.
            BubbleState touched = BubbleMotion.Step(giant, simulation.Relief, simulation.PlanetRadius);
            var giantOnly = new System.Collections.Generic.List<BubbleState> { touched };
            Assert.That(RopeMotion.FirstTouched(simulation.Ropes[1], giantOnly, simulation.PlanetRadius, RopeTuning.Default.HitRadius).IsTouch, Is.True, "both Ropes touched it");

            Assert.That(pops, Is.EqualTo(1), "popped once");
            Assert.That(simulation.BubblesRemaining, Is.EqualTo(2), "split once, into two Larges");
            Assert.That(simulation.RopeHits[0].IsTouch, Is.True, "by the older Rope");
            Assert.That(simulation.RopeHits[1].IsTouch, Is.False);
            Assert.That(simulation.Ropes[0].IsActive, Is.False, "the older Rope retracts");
            Assert.That(simulation.Ropes[1].IsActive, Is.True, "the younger popped nothing and stays out");
            Object.DestroyImmediate(definition);
        }

        private static void Run(LevelSimulation simulation, in TickInput input, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                simulation.Step(input);
            }
        }

        private static int Count(LevelSimulation simulation, LevelEventType type)
        {
            int count = 0;
            for (int i = 0; i < simulation.Events.Count; i++)
            {
                count += simulation.Events[i].Type == type ? 1 : 0;
            }

            return count;
        }
    }
}
