using System;
using System.Collections.Generic;
using Bubbling.Platform.Quality;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Bubbling.Tests.EditMode
{
    public class QualityTierTests
    {
        [Test]
        [Category("PrePush")]
        public void TargetFrameRate_Is60_ForStandard()
        {
            Assert.That(QualityTiers.TargetFrameRate(QualityTier.Standard), Is.EqualTo(60));
        }

        [Test]
        [Category("PrePush")]
        public void TargetFrameRate_Is30_ForBatterySaver()
        {
            Assert.That(QualityTiers.TargetFrameRate(QualityTier.BatterySaver), Is.EqualTo(30));
        }

        [Test]
        [Category("PrePush")]
        public void QualityLevels_AreOnePerTier_InTierOrder()
        {
            string[] tiers = Enum.GetNames(typeof(QualityTier));
            Assert.That(QualitySettings.names, Is.EqualTo(tiers));
            foreach (QualityTier tier in Enum.GetValues(typeof(QualityTier)))
            {
                Assert.That(QualitySettings.names[(int)tier], Is.EqualTo(tier.ToString()), "A tier's value must be its quality level index.");
            }
        }

        [Test]
        [Category("PrePush")]
        public void PhonesAndTheEditor_DefaultToStandard()
        {
            Dictionary<string, int> defaults = PerPlatformDefaultQuality();
            foreach (string platform in new[] { "iPhone", "Android", "Standalone" })
            {
                Assert.That(defaults.ContainsKey(platform), Is.True, $"{platform} has no default quality level.");
                Assert.That(defaults[platform], Is.EqualTo((int)QualityTier.Standard), $"{platform} does not default to Standard.");
            }
        }

        [Test]
        [Category("PrePush")]
        public void EveryTier_RendersWithUrpForward_AndNoShadows()
        {
            foreach (QualityTier tier in Enum.GetValues(typeof(QualityTier)))
            {
                UniversalRenderPipelineAsset pipeline = PipelineOf(tier);
                Assert.That(pipeline, Is.Not.Null, $"{tier} does not render with URP.");
                Assert.That(pipeline.supportsMainLightShadows, Is.False, $"{tier} has main light shadows.");
                Assert.That(pipeline.supportsAdditionalLightShadows, Is.False, $"{tier} has additional light shadows.");
                Assert.That(pipeline.msaaSampleCount, Is.EqualTo(1), $"{tier} uses MSAA.");

                var renderer = new SerializedObject(pipeline).FindProperty("m_RendererDataList").GetArrayElementAtIndex(0)
                    .objectReferenceValue as UniversalRendererData;
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.renderingMode, Is.EqualTo(RenderingMode.Forward), $"{tier}'s renderer is not Forward.");
            }
        }

        [Test]
        [Category("PrePush")]
        public void Standard_RendersAtNativeResolution()
        {
            Assert.That(PipelineOf(QualityTier.Standard).renderScale, Is.EqualTo(1f));
        }

        [Test]
        [Category("PrePush")]
        public void BatterySaver_RendersBelowNativeResolution_WithoutHdr()
        {
            UniversalRenderPipelineAsset pipeline = PipelineOf(QualityTier.BatterySaver);
            Assert.That(pipeline.renderScale, Is.LessThan(1f));
            Assert.That(pipeline.supportsHDR, Is.False);
        }

        private static UniversalRenderPipelineAsset PipelineOf(QualityTier tier)
        {
            RenderPipelineAsset own = QualitySettings.GetRenderPipelineAssetAt((int)tier);
            return (own != null ? own : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        }

        private static Dictionary<string, int> PerPlatformDefaultQuality()
        {
            Object qualitySettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            SerializedProperty map = new SerializedObject(qualitySettings).FindProperty("m_PerPlatformDefaultQuality");
            var defaults = new Dictionary<string, int>();
            for (int i = 0; i < map.arraySize; i++)
            {
                SerializedProperty pair = map.GetArrayElementAtIndex(i);
                defaults[pair.FindPropertyRelative("first").stringValue] = pair.FindPropertyRelative("second").intValue;
            }

            return defaults;
        }
    }
}
