using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using UnityEditor;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    /// <summary>Builds LevelDefinitions with Bubble spawns for Simulation tests.</summary>
    internal static class LevelFixtures
    {
        public const string BaselinePath = "Assets/Bubbles/Baseline.asset";

        public static BubbleKind LoadBaseline()
        {
            return AssetDatabase.LoadAssetAtPath<BubbleKind>(BaselinePath);
        }

        public static LevelDefinition MakeDefinition(PlanetRadiusStep step, params Spawn[] spawns)
        {
            var definition = ScriptableObject.CreateInstance<LevelDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_planetRadiusStep").enumValueIndex = (int)step;
            SerializedProperty list = serialized.FindProperty("_bubbleSpawns");
            list.arraySize = spawns.Length;
            for (int i = 0; i < spawns.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_kind").objectReferenceValue = spawns[i].Kind;
                element.FindPropertyRelative("_size").enumValueIndex = (int)spawns[i].Size - 1;
                element.FindPropertyRelative("_arcDegrees").floatValue = spawns[i].ArcDegrees;
                element.FindPropertyRelative("_bearingDegrees").floatValue = spawns[i].BearingDegrees;
                element.FindPropertyRelative("_headingDegrees").floatValue = spawns[i].HeadingDegrees;
                element.FindPropertyRelative("_speedStep").enumValueIndex = (int)spawns[i].SpeedStep;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        public static LevelDefinition WithFastRunTarget(LevelDefinition definition, int seconds)
        {
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_fastRunTargetSeconds").intValue = seconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        public static LevelDefinition WithId(LevelDefinition definition, Environment environment, int number)
        {
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_environment").intValue = (int)environment;
            serialized.FindProperty("_levelNumber").intValue = number;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        public static LevelDefinition WithRelief(LevelDefinition definition, params ReliefFeature[] features)
        {
            var serialized = new SerializedObject(definition);
            SerializedProperty list = serialized.FindProperty("_reliefFeatures");
            list.arraySize = features.Length;
            for (int i = 0; i < features.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_shape").enumValueIndex = (int)features[i].Shape;
                element.FindPropertyRelative("_arcDegrees").floatValue = features[i].ArcDegrees;
                element.FindPropertyRelative("_bearingDegrees").floatValue = features[i].BearingDegrees;
                element.FindPropertyRelative("_headingDegrees").floatValue = features[i].HeadingDegrees;
                element.FindPropertyRelative("_length").floatValue = features[i].Length;
                element.FindPropertyRelative("_radius").floatValue = features[i].Radius;
                element.FindPropertyRelative("_height").floatValue = features[i].Height;
                element.FindPropertyRelative("_blocking").boolValue = features[i].Blocking;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        public static void Run(LevelSimulation simulation, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                simulation.Step(default);
            }
        }

        internal readonly struct Spawn
        {
            public Spawn(BubbleKind kind, BubbleSize size, float arcDegrees, float bearingDegrees, float headingDegrees, BubbleSpeedStep speedStep)
            {
                Kind = kind;
                Size = size;
                ArcDegrees = arcDegrees;
                BearingDegrees = bearingDegrees;
                HeadingDegrees = headingDegrees;
                SpeedStep = speedStep;
            }

            public BubbleKind Kind { get; }

            public BubbleSize Size { get; }

            public float ArcDegrees { get; }

            public float BearingDegrees { get; }

            public float HeadingDegrees { get; }

            public BubbleSpeedStep SpeedStep { get; }
        }
    }
}
