using System.Collections.Generic;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Players;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    /// <summary>What the pop and split effects play for the Simulation's Level events (#51's emit contract, #147), and the flash blink.</summary>
    public class BubbleEffectsTests
    {
        [TestCase(BubbleSize.Small, 6)]
        [TestCase(BubbleSize.Medium, 8)]
        [TestCase(BubbleSize.Large, 10)]
        [TestCase(BubbleSize.Giant, 12)]
        [Category("PrePush")]
        public void BubblePopped_PlaysThePop_AtTheBubble_ScaledToItsDiameter(BubbleSize size, int shards)
        {
            var position = new Vector3(3f, 18f, -4f);

            Assert.That(BubbleEffects.TryFor(new LevelEvent(LevelEventType.BubblePopped, size, position), out BubbleEffect effect), Is.True);

            Assert.That(effect.Kind, Is.EqualTo(BubbleEffectKind.Pop));
            Assert.That(effect.Position, Is.EqualTo(position));
            Assert.That(effect.Diameter, Is.EqualTo(2f * BubbleRadii.For(size)));
            Assert.That(effect.Count, Is.EqualTo(shards), "shards");
            Assert.That(BubbleEffects.RingsPerPop, Is.EqualTo(1));
        }

        [TestCase(BubbleSize.Medium, 5)]
        [TestCase(BubbleSize.Large, 6)]
        [TestCase(BubbleSize.Giant, 8)]
        [Category("PrePush")]
        public void BubbleSplit_PlaysTheSplit_WithPuffsForItsSize(BubbleSize size, int puffs)
        {
            var position = new Vector3(0f, -20f, 1f);

            Assert.That(BubbleEffects.TryFor(new LevelEvent(LevelEventType.BubbleSplit, size, position), out BubbleEffect effect), Is.True);

            Assert.That(effect.Kind, Is.EqualTo(BubbleEffectKind.Split));
            Assert.That(effect.Position, Is.EqualTo(position));
            Assert.That(effect.Diameter, Is.EqualTo(2f * BubbleRadii.For(size)));
            Assert.That(effect.Count, Is.EqualTo(puffs), "puffs");
        }

        [TestCase(LevelEventType.RopeFired)]
        [TestCase(LevelEventType.PlayerHit)]
        [TestCase(LevelEventType.LevelCleared)]
        [TestCase(LevelEventType.LevelFailed)]
        [Category("PrePush")]
        public void OtherEvents_PlayNoEffect(LevelEventType type)
        {
            Assert.That(BubbleEffects.TryFor(new LevelEvent(type, BubbleSize.Giant, Vector3.up * 20f), out _), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void Effect_StandsUpright_OnThePlanet()
        {
            var positions = new[] { Vector3.up * 20f, Vector3.down * 20f, new Vector3(5f, -3f, 12f), new Vector3(-0.001f, 0f, 30f) };
            foreach (Vector3 position in positions)
            {
                BubbleEffects.TryFor(new LevelEvent(LevelEventType.BubblePopped, BubbleSize.Large, position), out BubbleEffect effect);

                Assert.That(Vector3.Angle(effect.Upright * Vector3.up, position), Is.LessThan(0.01f), $"up at {position}");
            }
        }

        [Test]
        [Category("PrePush")]
        public void PoppingALargeBubble_PlaysOnePop_AndOneSplit_InItsTick()
        {
            BubbleKind baseline = LevelFixtures.LoadBaseline();
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(baseline, BubbleSize.Large, 10f, 0f, 90f, BubbleSpeedStep.Normal),
                new LevelFixtures.Spawn(baseline, BubbleSize.Small, 10f, 90f, 90f, BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);
            LevelFixtures.Run(simulation, 5);
            Vector3 large = simulation.Bubbles[0].Centre(simulation.PlanetRadius);

            simulation.PopBubble(1);
            simulation.PopBubble(0);

            List<BubbleEffect> effects = EffectsOf(simulation.Events);
            Assert.That(effects.Count, Is.EqualTo(3), "a pop for each Bubble and a split for the Large one");
            Assert.That(effects[0].Kind, Is.EqualTo(BubbleEffectKind.Pop));
            Assert.That(effects[0].Count, Is.EqualTo(6));
            Assert.That(effects[1].Kind, Is.EqualTo(BubbleEffectKind.Pop));
            Assert.That(effects[1].Count, Is.EqualTo(10));
            Assert.That(effects[2].Kind, Is.EqualTo(BubbleEffectKind.Split));
            Assert.That(effects[2].Count, Is.EqualTo(6));
            Assert.That(Vector3.Distance(effects[2].Position, large), Is.LessThan(1e-4f), "at the Large Bubble's centre");
            Assert.That(Vector3.Distance(effects[0].Position, large), Is.GreaterThan(1f), "each pop at its own Bubble");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Effects_HoldStill_WhilePaused_AndFollowSlowMotion()
        {
            Assert.That(BubbleEffects.Seconds(1f / 60f, true), Is.EqualTo(0f));
            Assert.That(BubbleEffects.Seconds(0.25f / 60f, false), Is.EqualTo(0.25f / 60f));
            Assert.That(BubbleEffects.Seconds(-1f, false), Is.EqualTo(0f));
        }

        [Test]
        [Category("PrePush")]
        public void Blink_FlashesEverySixTicks_StartingAndEndingNormal()
        {
            Assert.That(PlayerBlink.FlashFor(0), Is.EqualTo(0f), "not invulnerable");
            Assert.That(PlayerBlink.FlashFor(-3), Is.EqualTo(0f));
            for (int ticks = 1; ticks < 6; ticks++)
            {
                Assert.That(PlayerBlink.FlashFor(ticks), Is.EqualTo(0f), "the last phase is normal, so the blink ends normal");
            }

            for (int ticks = 6; ticks < 12; ticks++)
            {
                Assert.That(PlayerBlink.FlashFor(ticks), Is.EqualTo(0.65f));
            }

            Assert.That(PlayerBlink.FlashFor(12), Is.EqualTo(0f));
            Assert.That(PlayerBlink.FlashFor(18), Is.EqualTo(0.65f));
        }

        private static List<BubbleEffect> EffectsOf(IReadOnlyList<LevelEvent> events)
        {
            var effects = new List<BubbleEffect>();
            for (int i = 0; i < events.Count; i++)
            {
                if (BubbleEffects.TryFor(events[i], out BubbleEffect effect))
                {
                    effects.Add(effect);
                }
            }

            return effects;
        }
    }
}
