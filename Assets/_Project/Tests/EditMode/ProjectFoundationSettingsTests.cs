using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hearthvale.Tests.EditMode
{
    public sealed class ProjectFoundationSettingsTests
    {
        private const string UrpPackagePath = "Packages/com.unity.render-pipelines.universal/package.json";
        private const string InputSystemPackagePath = "Packages/com.unity.inputsystem/package.json";
        private const string PipelinePath = "Assets/_Project/Settings/Rendering/Hearthvale-URP.asset";
        private const string RendererPath = "Assets/_Project/Settings/Rendering/Hearthvale-URP-Renderer.asset";

        [Test]
        public void EngineVersionIsPinnedToApprovedBaseline()
        {
            Assert.That(Application.unityVersion, Is.EqualTo("2022.3.62f3c1"));
        }

        [Test]
        public void UrpPackageVersionIsPinned()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(UrpPackagePath);
            Assert.That(package, Is.Not.Null, "URP package was not found at the expected asset path.");
            Assert.That(package.version, Is.EqualTo("14.0.12"));
        }

        [Test]
        public void InputSystemPackageVersionIsPinned()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(InputSystemPackagePath);
            Assert.That(package, Is.Not.Null, "Input System package was not found at the expected asset path.");
            Assert.That(package.version, Is.EqualTo("1.14.2"));
        }

        [Test]
        public void ActiveInputHandlerIsInputSystemOnly()
        {
            var playerSettingsObjects = Resources.FindObjectsOfTypeAll<PlayerSettings>();
            Assert.That(playerSettingsObjects, Is.Not.Empty, "PlayerSettings object was not found.");
            var activeInputHandler = new SerializedObject(playerSettingsObjects[0]).FindProperty("activeInputHandler");
            Assert.That(activeInputHandler, Is.Not.Null, "PlayerSettings.activeInputHandler was not found.");
            Assert.That(activeInputHandler.intValue, Is.EqualTo(1), "Active Input Handling must be Input System only.");
        }

        [Test]
        public void UniversalRendererIsValidForwardRendererWithoutCustomFeatures()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            Assert.That(rendererData, Is.Not.Null);
            Assert.That(rendererData.renderingMode, Is.EqualTo(RenderingMode.Forward));
            Assert.That(rendererData.rendererFeatures, Is.Empty);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            Assert.That(pipeline, Is.Not.Null);
            Assert.That(GetPrimaryRendererData(pipeline), Is.SameAs(rendererData));
        }

        [Test]
        public void GraphicsAndEveryQualityLevelUseTheSameUrpAsset()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            Assert.That(pipeline, Is.Not.Null);
            Assert.That(GraphicsSettings.renderPipelineAsset, Is.SameAs(pipeline));

            var originalQualityLevel = QualitySettings.GetQualityLevel();
            try
            {
                for (var i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    Assert.That(
                        QualitySettings.renderPipeline,
                        Is.SameAs(pipeline),
                        $"Quality level '{QualitySettings.names[i]}' does not use the Hearthvale URP asset.");
                }
            }
            finally
            {
                QualitySettings.SetQualityLevel(originalQualityLevel, false);
            }
        }

        [Test]
        public void TextSerializationAndVisibleMetaFilesAreEnabled()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
            Assert.That(VersionControlSettings.mode, Is.EqualTo("Visible Meta Files"));
        }

        private static ScriptableRendererData GetPrimaryRendererData(UniversalRenderPipelineAsset pipeline)
        {
            var field = typeof(UniversalRenderPipelineAsset).GetField(
                "m_RendererDataList",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "URP primary renderer field was not found.");

            var renderers = field.GetValue(pipeline) as ScriptableRendererData[];
            Assert.That(renderers, Is.Not.Null.And.Not.Empty);
            return renderers[0];
        }
    }
}


