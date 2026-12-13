using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageMaterialContractTests
    {
        private const string MaterialsRoot = "Assets/_Project/Art/Materials/Village";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
        private const string ErrorShaderName = "Hidden/InternalErrorShader";

        private static readonly string[] RequiredMaterials =
        {
            "Banner", "Bark", "BeigePlaster", "BrownRoof", "Cloth", "DarkMetal", "DarkStone", "DarkWood",
            "FantasyFurniture", "FantasyMetal", "FantasyProps", "FarmSoil", "Fire", "Flowers", "Grass",
            "Ground", "Hay", "Leather", "Leaves", "LightWood", "Metal", "Orange", "PathRock",
            "PineNeedles", "Plaster", "RedRoof", "Road", "Rock", "Soup", "Stone", "Window", "Wood"
        };

        private static readonly string[] TexturedMaterials =
        {
            "Banner", "Bark", "FantasyFurniture", "FantasyMetal", "FantasyProps", "Flowers",
            "Grass", "Leaves", "PathRock", "PineNeedles", "Rock"
        };

        private static readonly string[] AlphaClippedMaterials = { "Flowers", "Leaves", "PineNeedles" };
        private static readonly string[] FantasyTexturedMaterials = { "Banner", "FantasyFurniture", "FantasyMetal", "FantasyProps" };

        [Test]
        public void MaterialFolderContainsExactlyTheApprovedUrpMaterials()
        {
            var guids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsRoot });
            var paths = guids.Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            var expectedPaths = RequiredMaterials.Select(name => $"{MaterialsRoot}/{name}.mat").OrderBy(path => path, StringComparer.Ordinal).ToArray();
            Assert.That(paths, Is.EqualTo(expectedPaths), "Village material folder does not match the approved manifest or contains an unknown material.");

            foreach (var materialName in RequiredMaterials)
            {
                var material = Load(materialName);
                Assert.That(material, Is.Not.Null, $"Missing formal village material: {materialName}");
                Assert.That(material.shader, Is.Not.Null, $"Material '{materialName}' has no shader.");
                Assert.That(material.shader.name, Is.EqualTo(UrpLitShaderName), $"Material '{materialName}' must use URP Lit.");
                Assert.That(material.shader.name, Is.Not.EqualTo(ErrorShaderName), $"Material '{materialName}' is an error fallback.");
                Assert.That(material.shader.isSupported, Is.True, $"Shader for '{materialName}' is not supported by this project.");
                Assert.That(material.HasProperty("_BaseColor"), Is.True, $"Material '{materialName}' lacks _BaseColor.");
                Assert.That(material.GetColor("_BaseColor").a, Is.GreaterThan(0f), $"Material '{materialName}' is transparent by default.");
                Assert.That(material.HasProperty("_Smoothness"), Is.True, $"Material '{materialName}' lacks _Smoothness.");
                Assert.That(material.HasProperty("_Metallic"), Is.True, $"Material '{materialName}' lacks _Metallic.");
            }
        }

        [Test]
        public void TexturedMaterialsResolveExistingBaseMaps()
        {
            foreach (var materialName in TexturedMaterials)
            {
                var material = Load(materialName);
                Assert.That(material, Is.Not.Null, $"Missing formal village material: {materialName}");
                var baseMap = material.GetTexture("_BaseMap");
                Assert.That(baseMap, Is.Not.Null, $"Material '{materialName}' is missing _BaseMap.");
                Assert.That(AssetDatabase.Contains(baseMap), Is.True, $"Material '{materialName}' uses a non-persistent _BaseMap.");
                Assert.That(AssetDatabase.GetAssetPath(baseMap), Does.StartWith("Assets/ThirdParty/Quaternius/"), $"Material '{materialName}' does not reference an approved third-party texture.");
            }
        }

        [Test]
        public void LeafFlowerMaterialsUseOpaqueAlphaClippingAndTwoSidedRendering()
        {
            foreach (var materialName in AlphaClippedMaterials)
            {
                var material = Load(materialName);
                Assert.That(material.GetFloat("_AlphaClip"), Is.EqualTo(1f), $"Material '{materialName}' does not enable URP alpha clipping.");
                Assert.That(material.GetFloat("_Cutoff"), Is.GreaterThan(0f), $"Material '{materialName}' has no alpha cutoff.");
                Assert.That(material.GetFloat("_Cull"), Is.EqualTo(0f), $"Material '{materialName}' must render both faces.");
                Assert.That(material.IsKeywordEnabled("_ALPHATEST_ON"), Is.True, $"Material '{materialName}' lacks the URP alpha-test keyword.");
                Assert.That(material.renderQueue, Is.EqualTo((int)UnityEngine.Rendering.RenderQueue.AlphaTest), $"Material '{materialName}' does not use the alpha-test render queue.");
            }

            foreach (var materialName in RequiredMaterials.Except(AlphaClippedMaterials, StringComparer.Ordinal))
            {
                var material = Load(materialName);
                Assert.That(material.GetFloat("_AlphaClip"), Is.EqualTo(0f), $"Opaque material '{materialName}' unexpectedly enables alpha clipping.");
                Assert.That(material.IsKeywordEnabled("_ALPHATEST_ON"), Is.False, $"Opaque material '{materialName}' unexpectedly enables the alpha-test keyword.");
            }
        }

        [Test]
        public void FantasyAssetsUseBaseColorOnlyWithoutOrmOrUnrealNormalMaps()
        {
            foreach (var materialName in FantasyTexturedMaterials)
            {
                var material = Load(materialName);
                var basePath = AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")).ToLowerInvariant();
                Assert.That(basePath, Does.EndWith("_basecolor.png"), $"Fantasy material '{materialName}' does not use a BaseColor texture.");
                Assert.That(basePath, Does.Not.Contain("orm"), $"Fantasy material '{materialName}' incorrectly maps an ORM texture.");
                Assert.That(material.GetTexture("_BumpMap"), Is.Null, $"Fantasy material '{materialName}' must not map the unapproved Unreal normal set.");
                Assert.That(material.GetTexture("_MetallicGlossMap"), Is.Null, $"Fantasy material '{materialName}' must not map an unapproved ORM metallic channel.");
                Assert.That(material.GetTexture("_OcclusionMap"), Is.Null, $"Fantasy material '{materialName}' must not map an unapproved ORM occlusion channel.");
            }
        }

        private static Material Load(string materialName) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsRoot}/{materialName}.mat");
    }
}
