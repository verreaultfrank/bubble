using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bubbling.Tests.EditMode
{
    public class ProjectSettingsTests
    {
        private const int InputSystemOnly = 1;

        [Test]
        [Category("PrePush")]
        public void RenderPipeline_IsUrpForward_WithRealTimeShadowsOff()
        {
            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            Assert.That(pipeline, Is.Not.Null, "The default render pipeline is not URP.");
            Assert.That(pipeline.supportsMainLightShadows, Is.False);
            Assert.That(pipeline.supportsAdditionalLightShadows, Is.False);

            var renderer = new SerializedObject(pipeline).FindProperty("m_RendererDataList").GetArrayElementAtIndex(0)
                .objectReferenceValue as UniversalRendererData;
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.renderingMode, Is.EqualTo(RenderingMode.Forward));
        }

        [Test]
        [Category("PrePush")]
        public void EveryQualityLevel_UsesTheDefaultPipeline()
        {
            for (int level = 0; level < QualitySettings.count; level++)
            {
                Assert.That(QualitySettings.GetRenderPipelineAssetAt(level), Is.Null, $"Quality level {level} overrides the render pipeline.");
            }
        }

        [Test]
        [Category("PrePush")]
        public void CommittedSettings_AreInTheFormUrpSavesThem()
        {
            Assert.That(GraphicsSettings.lightsUseColorTemperature, Is.True, "URP turns on m_LightsUseColorTemperature on open.");

            // URP copies the pipeline asset's MSAA into the active quality level (1x is saved as 0).
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            int urpAntiAliasing = pipeline.msaaSampleCount == 1 ? 0 : pipeline.msaaSampleCount;
            Object qualitySettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            SerializedProperty levels = new SerializedObject(qualitySettings).FindProperty("m_QualitySettings");
            for (int level = 0; level < levels.arraySize; level++)
            {
                int antiAliasing = levels.GetArrayElementAtIndex(level).FindPropertyRelative("antiAliasing").intValue;
                Assert.That(antiAliasing, Is.EqualTo(urpAntiAliasing), $"Quality level {level}'s MSAA differs from the pipeline asset's; URP rewrites it on open.");
            }
        }

        [Test]
        [Category("PrePush")]
        public void ActiveInputHandling_IsTheInputSystemOnly()
        {
            Object playerSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            int handler = new SerializedObject(playerSettings).FindProperty("activeInputHandler").intValue;
            Assert.That(handler, Is.EqualTo(InputSystemOnly));
        }
    }
}
