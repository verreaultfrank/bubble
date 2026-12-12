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
        public void ActiveInputHandling_IsTheInputSystemOnly()
        {
            Object playerSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            int handler = new SerializedObject(playerSettings).FindProperty("activeInputHandler").intValue;
            Assert.That(handler, Is.EqualTo(InputSystemOnly));
        }
    }
}
