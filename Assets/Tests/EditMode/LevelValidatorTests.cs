using System.Collections.Generic;
using Bubbling.Editor.Levels;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Players;
using Bubbling.Simulation.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class LevelValidatorTests
    {
        private const string LevelPath = "Assets/Levels/Grass/Grass6.asset";

        private readonly List<Object> _created = new List<Object>();
        private BubbleKind _baseline;

        [SetUp]
        public void SetUp()
        {
            _baseline = LevelFixtures.LoadBaseline();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        [Category("PrePush")]
        public void EveryLevelDefinition_InTheProject_PassesTheLevelValidator()
        {
            List<LevelDefinitionEntry> definitions = LevelProjectScan.FindDefinitions();
            Assert.That(definitions, Is.Not.Empty, "the scan finds the project's LevelDefinitions");

            List<LevelValidationFailure> failures = LevelProjectScan.Validate();

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        [Category("PrePush")]
        public void ProjectScan_PairsEachTestLevelScene_WithItsLevelDefinition()
        {
            List<LevelDefinitionEntry> definitions = LevelProjectScan.FindDefinitions();
            List<LevelSceneEntry> scenes = LevelProjectScan.FindLevelScenes(definitions);

            LevelSceneEntry split = scenes.Find(scene => scene.Path == "Assets/Levels/Test/SplitTest.unity");
            string splitGuid = AssetDatabase.AssetPathToGUID("Assets/Levels/Test/SplitTest.asset");
            Assert.That(split.DefinitionGuids, Is.EqualTo(new[] { splitGuid }));
        }

        [Test]
        [Category("PrePush")]
        public void GrassStyleDefinition_PassesEveryContentCheck()
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Medium, Spawn(_baseline, BubbleSize.Giant, 90f, BubbleSpeedStep.Normal));

            Assert.That(Content(definition), Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void PopsToClear_Is2PowNMinus1_PerSpawnOfSizeN()
        {
            LevelDefinition definition = Make(
                PlanetRadiusStep.Medium,
                Spawn(_baseline, BubbleSize.Large, 70f, BubbleSpeedStep.Normal),
                Spawn(_baseline, BubbleSize.Medium, 70f, BubbleSpeedStep.Normal),
                Spawn(_baseline, BubbleSize.Small, 45f, BubbleSpeedStep.Normal));

            Assert.That(LevelValidator.PopsToClear(definition), Is.EqualTo(7 + 3 + 1), "Grass 4 takes 11 pops");
        }

        [Test]
        [Category("PrePush")]
        public void Definition_WithNoBubbles_FailsFiniteBubbles()
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Large);

            AssertFailsOnly(Content(definition), LevelCheck.FiniteBubbles);
        }

        [Test]
        [Category("PrePush")]
        public void Spawn_WithNoBubbleKind_FailsFiniteBubbles()
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Large, Spawn(null, BubbleSize.Medium, 60f, BubbleSpeedStep.Slow));

            AssertFailsOnly(Content(definition), LevelCheck.FiniteBubbles);
        }

        [TestCase(0)]
        [TestCase(5)]
        [Category("PrePush")]
        public void Spawn_WithASizeOutside1To4_FailsFiniteBubbles(int size)
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Large, Spawn(_baseline, BubbleSize.Medium, 60f, BubbleSpeedStep.Slow));
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_bubbleSpawns").GetArrayElementAtIndex(0).FindPropertyRelative("_size").intValue = size;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssertFailsOnly(Content(definition), LevelCheck.FiniteBubbles);
        }

        [TestCase(0f)]
        [TestCase(44.9f)]
        [TestCase(180.1f)]
        [Category("PrePush")]
        public void Spawn_OutsideTheAllowedArc_FailsSpawnsClearOfPlayer(float arcDegrees)
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Large, Spawn(_baseline, BubbleSize.Medium, arcDegrees, BubbleSpeedStep.Slow));

            AssertFailsOnly(Content(definition), LevelCheck.SpawnsClearOfPlayer);
        }

        [TestCase(45f)]
        [TestCase(180f)]
        [Category("PrePush")]
        public void Spawn_AtTheEdgesOfTheAllowedArc_IsClearOfPlayer(float arcDegrees)
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Large, Spawn(_baseline, BubbleSize.Medium, arcDegrees, BubbleSpeedStep.Slow));

            Assert.That(Content(definition), Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_WhoseTopAtApexIsAboveTheRopesReach_FailsWinnableLoadout()
        {
            // A Giant at 14 m apex tops out at 17.2 m, above the default Rope's reach of about 15 m; its children stay under it.
            BubbleKind tall = MakeKind(3.5f, 5f, 6.5f, 14f);
            LevelDefinition definition = Make(PlanetRadiusStep.Large, Spawn(tall, BubbleSize.Giant, 90f, BubbleSpeedStep.Slow));

            List<LevelValidationFailure> failures = Content(definition);

            AssertFailsOnly(failures, LevelCheck.WinnableLoadout);
            Assert.That(failures.Count, Is.EqualTo(1), "only the Giant is out of reach");
        }

        [Test]
        [Category("PrePush")]
        public void Bubble_AsFastAsThePlayer_FailsWinnableLoadout()
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Large, Spawn(_baseline, BubbleSize.Medium, 60f, BubbleSpeedStep.Normal));
            var slowBoots = new PlayerTuning(3f, 30f, 40f, 20f);

            var failures = new List<LevelValidationFailure>();
            LevelValidator.CheckContent(definition, LevelPath, slowBoots, RopeTuning.Default, failures);

            AssertFailsOnly(failures, LevelCheck.WinnableLoadout);
        }

        [Test]
        [Category("PrePush")]
        public void DefaultRope_ReachesAbout15MetresAboveTheGround()
        {
            Assert.That(LevelValidator.RopeReach(RopeTuning.Default), Is.EqualTo(15f).Within(0.05f));
        }

        [Test]
        [Category("PrePush")]
        public void SceneAndAsset_InOneFolder_ThatReferenceEachOther_ArePaired()
        {
            List<LevelValidationFailure> failures = Pairing(Definition("Assets/Levels/Grass/Grass1.asset", "g1"), Scene("Assets/Levels/Grass/Grass1.unity", "g1"));

            Assert.That(failures, Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void Definition_WithNoScene_FailsSceneAssetPairing()
        {
            List<LevelValidationFailure> failures = Pairing(Definition("Assets/Levels/Grass/Grass1.asset", "g1"), Scene("Assets/Levels/Grass/Grass2.unity", "g2"), Definition("Assets/Levels/Grass/Grass2.asset", "g2"));

            AssertFailsOnly(failures, LevelCheck.SceneAssetPairing);
            Assert.That(failures[0].Path, Is.EqualTo("Assets/Levels/Grass/Grass1.asset"));
        }

        [Test]
        [Category("PrePush")]
        public void Definition_ReferencedByASceneInAnotherFolder_FailsSceneAssetPairing()
        {
            List<LevelValidationFailure> failures = Pairing(Definition("Assets/Levels/Grass/Grass1.asset", "g1"), Scene("Assets/Levels/Earth/Grass1.unity", "g1"));

            AssertFailsOnly(failures, LevelCheck.SceneAssetPairing);
        }

        [Test]
        [Category("PrePush")]
        public void Definition_ReferencedByTwoScenes_FailsSceneAssetPairing()
        {
            List<LevelValidationFailure> failures = Pairing(Definition("Assets/Levels/Grass/Grass1.asset", "g1"), Scene("Assets/Levels/Grass/Grass1.unity", "g1"), Scene("Assets/Levels/Grass/Copy.unity", "g1"));

            AssertFailsOnly(failures, LevelCheck.SceneAssetPairing);
        }

        [Test]
        [Category("PrePush")]
        public void LevelScene_WithNoDefinition_FailsSceneAssetPairing()
        {
            List<LevelValidationFailure> failures = Pairing(Scene("Assets/Levels/Grass/Empty.unity"));

            AssertFailsOnly(failures, LevelCheck.SceneAssetPairing);
            Assert.That(failures[0].Path, Is.EqualTo("Assets/Levels/Grass/Empty.unity"));
        }

        [Test]
        [Category("PrePush")]
        public void SceneOutsideTheLevelsFolder_IsNotALevelScene()
        {
            List<LevelValidationFailure> failures = Pairing(Scene("Assets/Scenes/Boot.unity"));

            Assert.That(failures, Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void TestLevel_SkipsTheContentChecks_ButIsStillPaired()
        {
            LevelDefinition empty = Make(PlanetRadiusStep.Large);
            var definitions = new[] { new LevelDefinitionEntry("Assets/Levels/Test/Sandbox.asset", "t1", empty) };

            Assert.That(LevelValidator.ValidateProject(definitions, new[] { Scene("Assets/Levels/Test/Sandbox.unity", "t1") }), Is.Empty);
            AssertFailsOnly(LevelValidator.ValidateProject(definitions, new LevelSceneEntry[0]), LevelCheck.SceneAssetPairing);
        }

        [Test]
        [Category("PrePush")]
        public void Level_WithNoFastRunTarget_FailsParTime()
        {
            LevelDefinition definition = LevelFixtures.WithFastRunTarget(Make(PlanetRadiusStep.Medium, Spawn(_baseline, BubbleSize.Giant, 90f, BubbleSpeedStep.Normal)), 0);

            AssertFailsOnly(Content(definition), LevelCheck.ParTime);
        }

        [Test]
        [Category("PrePush")]
        public void StillPlayer_IsUntouchedFor8Seconds_ByABubbleCrossingFarFromTheStart()
        {
            // Heading across the start's bearing at 90° of arc, the Giant's great circle stays 90° from the player.
            LevelDefinition definition = Make(PlanetRadiusStep.Medium, Spawn(_baseline, BubbleSize.Giant, 90f, BubbleSpeedStep.Normal));

            var failures = new List<LevelValidationFailure>();
            LevelValidator.CheckStillPlayer(definition, LevelPath, PlayerTuning.Default, RopeTuning.Default, failures);

            Assert.That(failures, Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void BubbleThatLandsOnAStillPlayerWithin8Seconds_FailsStillPlayerUntouched_NamingTheBubbleAndTick()
        {
            // Spawn 1 is a legal 45° from the start but heads straight back over it: 15.7 m at 3.2 m/s, falling onto the player about 5 s in.
            LevelDefinition definition = Make(
                PlanetRadiusStep.Medium,
                Spawn(_baseline, BubbleSize.Giant, 90f, BubbleSpeedStep.Normal),
                new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 45f, 0f, 180f, BubbleSpeedStep.Normal));
            int hitTick = FirstPlayerHitTick(definition);
            Assert.That(hitTick, Is.InRange(1, LevelValidator.StillPlayerUntouchedTicks), "the Giant lands on the still player inside 8 s");

            List<LevelValidationFailure> failures = Content(definition);

            AssertFailsOnly(failures, LevelCheck.StillPlayerUntouched);
            Assert.That(failures.Count, Is.EqualTo(1), "only the first touch is reported");
            Assert.That(failures[0].Path, Is.EqualTo(LevelPath));
            Assert.That(failures[0].Message, Does.StartWith("Bubble spawn 1 touches a player who never moves on tick " + hitTick + " "));
        }

        [Test]
        [Category("PrePush")]
        public void StillPlayerCheck_Steps480Ticks()
        {
            Assert.That(LevelValidator.StillPlayerUntouchedTicks, Is.EqualTo(480), "8 s at 60 Hz");
        }

        [Test]
        [Category("PrePush")]
        public void TestLevel_SkipsTheStillPlayerCheck()
        {
            LevelDefinition definition = Make(PlanetRadiusStep.Medium, new LevelFixtures.Spawn(_baseline, BubbleSize.Giant, 45f, 0f, 180f, BubbleSpeedStep.Normal));
            var definitions = new[] { new LevelDefinitionEntry("Assets/Levels/Test/Sandbox.asset", "t1", definition) };

            Assert.That(LevelValidator.ValidateProject(definitions, new[] { Scene("Assets/Levels/Test/Sandbox.unity", "t1") }), Is.Empty);
        }

        private static int FirstPlayerHitTick(LevelDefinition definition)
        {
            var simulation = new LevelSimulation(definition);
            for (int tick = 1; tick <= 1200; tick++)
            {
                simulation.Step(default);
                if (simulation.Lives < 3)
                {
                    return tick;
                }
            }

            return -1;
        }

        private static void AssertFailsOnly(List<LevelValidationFailure> failures, LevelCheck check)
        {
            Assert.That(failures, Is.Not.Empty, "the " + check + " check fails");
            foreach (LevelValidationFailure failure in failures)
            {
                Assert.That(failure.Check, Is.EqualTo(check), failure.ToString());
            }
        }

        private static List<LevelValidationFailure> Content(LevelDefinition definition)
        {
            var failures = new List<LevelValidationFailure>();
            LevelValidator.CheckContent(definition, LevelPath, PlayerTuning.Default, RopeTuning.Default, failures);
            return failures;
        }

        private static List<LevelValidationFailure> Pairing(params object[] entries)
        {
            var definitions = new List<LevelDefinitionEntry>();
            var scenes = new List<LevelSceneEntry>();
            foreach (object entry in entries)
            {
                if (entry is LevelDefinitionEntry definition)
                {
                    definitions.Add(definition);
                }
                else
                {
                    scenes.Add((LevelSceneEntry)entry);
                }
            }

            var failures = new List<LevelValidationFailure>();
            LevelValidator.CheckPairing(definitions, scenes, failures);
            return failures;
        }

        private static LevelDefinitionEntry Definition(string path, string guid)
        {
            return new LevelDefinitionEntry(path, guid, null);
        }

        private static LevelSceneEntry Scene(string path, params string[] definitionGuids)
        {
            return new LevelSceneEntry(path, definitionGuids);
        }

        private static LevelFixtures.Spawn Spawn(BubbleKind kind, BubbleSize size, float arcDegrees, BubbleSpeedStep speedStep)
        {
            return new LevelFixtures.Spawn(kind, size, arcDegrees, 0f, 90f, speedStep);
        }

        // A Grass 6 Fast-run target, so only the check under test fails.
        private LevelDefinition Make(PlanetRadiusStep step, params LevelFixtures.Spawn[] spawns)
        {
            LevelDefinition definition = LevelFixtures.WithFastRunTarget(LevelFixtures.MakeDefinition(step, spawns), 60);
            _created.Add(definition);
            return definition;
        }

        private BubbleKind MakeKind(params float[] apex)
        {
            var kind = ScriptableObject.CreateInstance<BubbleKind>();
            var serialized = new SerializedObject(kind);
            SerializedProperty list = serialized.FindProperty("_apex");
            list.arraySize = apex.Length;
            for (int i = 0; i < apex.Length; i++)
            {
                list.GetArrayElementAtIndex(i).floatValue = apex[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(kind);
            return kind;
        }
    }
}
