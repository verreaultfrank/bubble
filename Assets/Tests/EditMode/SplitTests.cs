using System.Collections.Generic;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class SplitTests
    {
        private const float PlanetRadius = PlanetRadii.Medium;

        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_PoppedWithoutARope_SplitsIntoTwoOneSizeSmaller_AtTheParentsCentre_InTheWidestFanAhead()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, Giant(BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);
            LevelFixtures.Run(simulation, 10);
            BubbleState parent = simulation.Bubbles[0];

            simulation.PopBubble(0);

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(2));
            Assert.That(simulation.PreviousBubbles.Count, Is.EqualTo(2));
            BubbleState first = simulation.Bubbles[0];
            BubbleState second = simulation.Bubbles[1];
            foreach (BubbleState child in new[] { first, second })
            {
                Assert.That(child.Size, Is.EqualTo(BubbleSize.Large));
                Assert.That(child.Kind, Is.SameAs(parent.Kind), "children are of the same kind");
                Assert.That(Vector3.Distance(child.Centre(PlanetRadius), parent.Centre(PlanetRadius)), Is.LessThan(1e-4f));
                Assert.That(child.TravelSpeed, Is.EqualTo(parent.TravelSpeed), "no Rope, no speed change");
                Assert.That(child.VerticalSpeed, Is.GreaterThan(0f), "children hop upward");
            }

            Assert.That(Vector3.Angle(first.Frame.Forward, parent.Frame.Forward), Is.EqualTo(75f).Within(1e-2f), "75° to one side of the parent's travel");
            Assert.That(Vector3.Angle(second.Frame.Forward, parent.Frame.Forward), Is.EqualTo(75f).Within(1e-2f), "75° to the other side");
            Assert.That(Vector3.Angle(first.Frame.Forward, second.Frame.Forward), Is.EqualTo(150f).Within(1e-2f), "a 150° fan, both ahead");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void SplitChild_HopsToPoint4OfItsApex_AboveTheSplitPoint_ThenBouncesAtItsApex()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, Giant(BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);
            simulation.PopBubble(0);
            float splitHeight = simulation.Bubbles[0].Height;
            float apex = _baseline.Apex(BubbleSize.Large);

            float hopPeak = PeakOfNextRise(simulation);
            Assert.That(hopPeak - splitHeight, Is.EqualTo(0.4f * apex).Within(0.05f));

            float bouncePeak = PeakOfNextRise(simulation);
            Assert.That(bouncePeak, Is.EqualTo(apex).Within(0.1f), "after landing it bounces at its own apex");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void SmallestBubble_VanishesWhenPopped()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 90f, 0f, 150f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);

            simulation.PopBubble(0);

            Assert.That(simulation.Bubbles.Count, Is.EqualTo(0));
            Assert.That(simulation.BubblesRemaining, Is.EqualTo(0));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void GiantBubble_TakesExactly15Pops_WithAtMost8OnThePlanet()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, Giant(BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);
            int pops = 0;
            int most = simulation.BubblesRemaining;
            var sizesPopped = new int[5];

            // Largest first, so every Bubble of a size is out before any of them is popped: the most at once.
            while (simulation.BubblesRemaining > 0 && pops < 100)
            {
                int largest = Largest(simulation.Bubbles);
                sizesPopped[(int)simulation.Bubbles[largest].Size]++;
                simulation.PopBubble(largest);
                pops++;
                most = Mathf.Max(most, simulation.BubblesRemaining);
                simulation.Step(default);
            }

            Assert.That(pops, Is.EqualTo(15), "1 Giant, 2 Large, 4 Medium, 8 Small");
            Assert.That(sizesPopped, Is.EqualTo(new[] { 0, 8, 4, 2, 1 }));
            Assert.That(most, Is.EqualTo(8));
            Assert.That(simulation.MaxBubbles, Is.EqualTo(8), "the view pool covers the most at once");
            Assert.That(simulation.IsCleared, Is.True);
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Pop_EmitsPoppedThenSplit_ForViews()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium, Giant(BubbleSpeedStep.Normal));
            var simulation = new LevelSimulation(definition);
            Vector3 centre = simulation.Bubbles[0].Centre(PlanetRadius);

            simulation.PopBubble(0);

            Assert.That(Types(simulation.Events), Is.EqualTo(new[] { LevelEventType.BubblePopped, LevelEventType.BubbleSplit }));
            foreach (LevelEvent levelEvent in simulation.Events)
            {
                Assert.That(levelEvent.Size, Is.EqualTo(BubbleSize.Giant), "the popped Bubble's size");
                Assert.That(Vector3.Distance(levelEvent.Position, centre), Is.LessThan(1e-4f));
            }

            simulation.Step(default);
            Assert.That(simulation.Events.Count, Is.EqualTo(0), "events last one tick");
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void PoppingTheLastBubble_ClearsTheLevel_Once()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(
                PlanetRadiusStep.Medium,
                new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 90f, 0f, 150f, BubbleSpeedStep.Slow),
                new LevelFixtures.Spawn(_baseline, BubbleSize.Small, 90f, 180f, 150f, BubbleSpeedStep.Slow));
            var simulation = new LevelSimulation(definition);

            simulation.PopBubble(0);
            Assert.That(simulation.IsCleared, Is.False, "one Bubble left");
            Assert.That(Types(simulation.Events), Is.EqualTo(new[] { LevelEventType.BubblePopped }));

            simulation.Step(default);
            simulation.PopBubble(0);

            Assert.That(simulation.IsCleared, Is.True);
            Assert.That(Types(simulation.Events), Is.EqualTo(new[] { LevelEventType.BubblePopped, LevelEventType.LevelCleared }));

            simulation.Step(default);
            Assert.That(simulation.Events.Count, Is.EqualTo(0), "Level cleared is emitted once");
            Assert.That(simulation.IsCleared, Is.True);
            Object.DestroyImmediate(definition);
        }

        private LevelFixtures.Spawn Giant(BubbleSpeedStep speedStep)
        {
            // Straight ahead of the start, crossing in front of the player, like Grass 6.
            return new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 10f, 0f, 90f, speedStep);
        }

        // Steps until the first Bubble stops rising, and returns the highest its lowest point got.
        private static float PeakOfNextRise(LevelSimulation simulation)
        {
            int guard = 0;
            while (simulation.Bubbles[0].VerticalSpeed <= 0f && guard++ < 600)
            {
                simulation.Step(default);
            }

            float peak = simulation.Bubbles[0].Height;

            while (simulation.Bubbles[0].VerticalSpeed > 0f && guard++ < 1200)
            {
                simulation.Step(default);
                peak = Mathf.Max(peak, simulation.Bubbles[0].Height);
            }

            return peak;
        }

        private static int Largest(IReadOnlyList<BubbleState> bubbles)
        {
            int largest = 0;
            for (int i = 1; i < bubbles.Count; i++)
            {
                largest = bubbles[i].Size > bubbles[largest].Size ? i : largest;
            }

            return largest;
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
