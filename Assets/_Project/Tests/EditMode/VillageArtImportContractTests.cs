using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Hearthvale.Editor.VillageArt;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageArtImportContractTests
    {
        private const string ThirdPartyRoot = "Assets/ThirdParty/Quaternius";
        private const string ImportReportPath = "docs/evidence/phase1-village-art-integration/ASSET_IMPORT_REPORT.md";
        private const float MaxSceneModelDimensionMeters = 15f;

        private static readonly HashSet<string> TransparentTextureNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Flowers.png",
            "Leaf_Pine_C.png",
            "Leaves.png",
            "Leaves_NormalTree_C.png"
        };

        [Test]
        public void ApprovedModelsUseMeasuredArtImportSettings()
        {
            var modelPaths = EnumerateAssets(".fbx");
            Assert.That(modelPaths.Length, Is.EqualTo(57), "Unity did not resolve the approved 57-model import selection.");

            foreach (var path in modelPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                Assert.That(importer, Is.Not.Null, $"Approved model has no ModelImporter: {path}");
                Assert.That(importer.useFileScale, Is.True, $"Model does not use its authored file scale: {path}");
                Assert.That(importer.globalScale, Is.EqualTo(1f).Within(0.0001f), $"Model global scale is not 1: {path}");
                Assert.That(importer.importAnimation, Is.False, $"Model animation import is enabled: {path}");
                Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.None), $"Model has an animation type: {path}");
                Assert.That(importer.isReadable, Is.False, $"Model Read/Write is enabled: {path}");
                Assert.That(importer.addCollider, Is.False, $"Importer auto-collider is enabled: {path}");
                Assert.That(importer.importBlendShapes, Is.False, $"Blend shape import is enabled: {path}");
                Assert.That(importer.importCameras, Is.False, $"Camera import is enabled: {path}");
                Assert.That(importer.importLights, Is.False, $"Light import is enabled: {path}");
                Assert.That(importer.importVisibility, Is.False, $"Visibility import is enabled: {path}");
                Assert.That(importer.preserveHierarchy, Is.True, $"Model hierarchy preservation is disabled: {path}");
                Assert.That(importer.materialImportMode, Is.EqualTo(ModelImporterMaterialImportMode.ImportViaMaterialDescription), $"Model material import mode is unexpected: {path}");
                Assert.That(importer.meshCompression, Is.EqualTo(ModelImporterMeshCompression.Off), $"Model mesh compression is enabled: {path}");
                Assert.That(importer.importNormals, Is.EqualTo(ModelImporterNormals.Import), $"Model normals are not imported: {path}");
                Assert.That(importer.importTangents, Is.EqualTo(ModelImporterTangents.CalculateMikk), $"Model tangents are not calculated with MikkTSpace: {path}");
                Assert.That(importer.generateSecondaryUV, Is.False, $"Unexpected secondary UV generation: {path}");

                var model = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                Assert.That(model, Is.Not.Null, $"Approved model cannot be parsed as a GameObject: {path}");
                Assert.That(AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Count(), Is.EqualTo(0), $"Animation clips survived import: {path}");

                var instance = Object.Instantiate(model);
                try
                {
                    Assert.That(instance.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(0), $"Imported model contains an automatic Collider: {path}");
                    var renderers = instance.GetComponentsInChildren<Renderer>(true);
                    Assert.That(renderers.Length, Is.GreaterThan(0), $"Imported model contains no renderer: {path}");
                    var bounds = renderers[0].bounds;
                    for (var index = 1; index < renderers.Length; index++)
                    {
                        bounds.Encapsulate(renderers[index].bounds);
                    }

                    Assert.That(bounds.size.x, Is.GreaterThan(0f), $"Imported model has zero-width bounds: {path}");
                    Assert.That(bounds.size.y, Is.GreaterThan(0f), $"Imported model has zero-height bounds: {path}");
                    Assert.That(bounds.size.z, Is.GreaterThan(0f), $"Imported model has zero-depth bounds: {path}");
                    Assert.That(Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)), Is.LessThanOrEqualTo(MaxSceneModelDimensionMeters), $"Imported model exceeds the reviewed 15 m scene-scale bound: {path}");

                    foreach (var material in renderers.SelectMany(renderer => renderer.sharedMaterials))
                    {
                        Assert.That(material, Is.Not.Null, $"Imported model contains an empty material slot: {path}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }

        [Test]
        public void ApprovedTexturesUseExpectedColorAlphaAndSamplingSettings()
        {
            var texturePaths = EnumerateAssets(".png");
            Assert.That(texturePaths.Length, Is.EqualTo(13), "Unity did not resolve the approved 13-texture import selection.");

            foreach (var path in texturePaths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(importer, Is.Not.Null, $"Approved texture has no TextureImporter: {path}");
                var fileName = Path.GetFileName(path);
                var isNormalMap = string.Equals(fileName, "Bark_NormalTree_Normal.png", StringComparison.Ordinal);
                var expectsAlpha = TransparentTextureNames.Contains(fileName);

                Assert.That(importer.textureType, Is.EqualTo(isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default), $"Texture type is unexpected: {path}");
                Assert.That(importer.sRGBTexture, Is.EqualTo(!isNormalMap), $"Texture color space is unexpected: {path}");
                Assert.That(importer.mipmapEnabled, Is.True, $"Texture mipmaps are disabled: {path}");
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Repeat), $"Texture wrap mode is unexpected: {path}");
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear), $"Texture filter mode is unexpected: {path}");
                Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput), $"Texture alpha source is unexpected: {path}");
                Assert.That(importer.alphaIsTransparency, Is.EqualTo(expectsAlpha), $"Texture alpha clipping preparation is unexpected: {path}");
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Compressed), $"Texture compression is unexpected: {path}");
                Assert.That(importer.normalmap, Is.EqualTo(isNormalMap), $"Texture normal-map flag is unexpected: {path}");
                Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(path), Is.Not.Null, $"Texture cannot be loaded: {path}");
            }
        }

        [Test]
        public void ImportedAssetsHaveNoAbsoluteSourcePathsAndResolveDependencies()
        {
            foreach (var sourcePath in EnumerateAssets(".fbx").Concat(EnumerateAssets(".png")))
            {
                var metaPath = ToFullPath(sourcePath + ".meta");
                Assert.That(File.Exists(metaPath), Is.True, $"Unity metadata is missing: {sourcePath}.meta");
                var metadata = File.ReadAllText(metaPath);
                Assert.That(
                    Regex.IsMatch(metadata, @"(?:^|[\s""'])(?:[A-Za-z]:[\\/]|file:///)", RegexOptions.Multiline),
                    Is.False,
                    $"Unity metadata contains an absolute asset path: {sourcePath}.meta");

                foreach (var dependency in AssetDatabase.GetDependencies(sourcePath, true))
                {
                    Assert.That(string.IsNullOrWhiteSpace(AssetDatabase.AssetPathToGUID(dependency)), Is.False, $"Missing dependency GUID for {sourcePath}: {dependency}");
                    Assert.That(AssetDatabase.LoadMainAssetAtPath(dependency), Is.Not.Null, $"Unresolvable dependency for {sourcePath}: {dependency}");
                }
            }
        }

        [Test]
        public void MeasurementReportCoversEveryApprovedModel()
        {
            var reportPath = ToFullPath(ImportReportPath);
            Assert.That(File.Exists(reportPath), Is.True, $"Measurement report is missing: {ImportReportPath}");
            var report = File.ReadAllText(reportPath);
            Assert.That(report, Does.Contain("Pivot/Bounds 偏移"), "Measurement report does not include pivot/bounds measurements.");
            Assert.That(report, Does.Contain("场景 Bounds Size"), "Measurement report does not include scene-scaled bounds measurements.");
            Assert.That(report, Does.Contain("落地偏移 Y"), "Measurement report does not include ground-contact offsets.");
            Assert.That(report, Does.Contain("动画 Clip"), "Measurement report does not include animation audit data.");

            foreach (var modelPath in EnumerateAssets(".fbx"))
            {
                var modelName = Path.GetFileNameWithoutExtension(modelPath);
                Assert.That(report, Does.Contain($"| `{modelName}` |"), $"Measurement report does not cover model: {modelName}");
            }
        }

        private static string[] EnumerateAssets(string extension)
        {
            var paths = extension switch
            {
                ".fbx" => VillageArtBuildManifest.ApprovedModelPaths,
                ".png" => VillageArtBuildManifest.ApprovedTexturePaths,
                _ => throw new ArgumentOutOfRangeException(nameof(extension), extension, "Only approved Village FBX and PNG paths are covered by this contract.")
            };
            return paths.OrderBy(path => path, StringComparer.Ordinal).ToArray();
        }

        private static string ToFullPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath.Replace('/', Path.DirectorySeparatorChar)));

        private static string ToAssetPath(string fullPath)
        {
            var dataPath = Path.GetFullPath(Application.dataPath).Replace('\\', '/').TrimEnd('/');
            var normalized = Path.GetFullPath(fullPath).Replace('\\', '/');
            if (!normalized.StartsWith(dataPath + "/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Path is outside Assets/: {fullPath}");
            }

            return "Assets/" + normalized.Substring(dataPath.Length + 1);
        }
    }
}