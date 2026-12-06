using System;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtMaterialFactory
    {
        private const string OwnedMarkerPrefix = "Hearthvale.VillageArt.MaterialFactory.";
        private const string OwnedMarker = OwnedMarkerPrefix + "v4";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
        private const float AlphaCutoff = 0.5f;
        private const int AlphaTestQueue = (int)RenderQueue.AlphaTest;

        [MenuItem("Tools/Hearthvale/Configure Village Art Materials")]
        public static void RebuildAll()
        {
            EnsureMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static Material[] EnsureMaterials()
        {
            var shader = Shader.Find(UrpLitShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Required shader is unavailable: {UrpLitShaderName}");
            }

            EnsureFolder(VillageArtBuildManifest.MaterialRoot);
            ValidateFolderOwnership();

            var result = new Material[VillageArtBuildManifest.Materials.Length];
            for (var index = 0; index < VillageArtBuildManifest.Materials.Length; index++)
            {
                var definition = VillageArtBuildManifest.Materials[index];
                var assetPath = VillageArtBuildManifest.MaterialAssetPath(definition.Name);
                result[index] = EnsureMaterial(definition, assetPath, shader);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        public static Material ResolveSourceMaterial(string sourceMaterialName, Material fallback)
        {
            if (string.IsNullOrWhiteSpace(sourceMaterialName))
            {
                return fallback;
            }

            var normalized = StripMaterialSuffix(sourceMaterialName);
            if (!VillageArtBuildManifest.SourceMaterialToProjectMaterial.TryGetValue(normalized, out var targetName))
            {
                throw new InvalidOperationException($"Source material is not mapped by VillageArtBuildManifest: {sourceMaterialName}");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(VillageArtBuildManifest.MaterialAssetPath(targetName));
            if (material == null)
            {
                throw new InvalidOperationException($"Mapped project material is missing: {targetName}");
            }

            return material;
        }

        public static string StripMaterialSuffix(string materialName)
        {
            if (string.IsNullOrWhiteSpace(materialName))
            {
                return string.Empty;
            }

            var result = materialName.Trim();
            var suffixIndex = result.IndexOf(" (Instance)", StringComparison.Ordinal);
            if (suffixIndex >= 0)
            {
                result = result.Substring(0, suffixIndex);
            }

            const string materialSuffix = ".mat";
            if (result.EndsWith(materialSuffix, StringComparison.OrdinalIgnoreCase))
            {
                result = result.Substring(0, result.Length - materialSuffix.Length);
            }

            return result;
        }

        private static Material EnsureMaterial(VillageArtMaterialDefinition definition, string assetPath, Shader shader)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                AssertOwnedWithoutManualOverride(existing, assetPath);
            }
            else
            {
                existing = new Material(shader) { name = definition.Name };
                AssetDatabase.CreateAsset(existing, assetPath);
            }

            ConfigureMaterial(existing, definition, shader);
            EditorUtility.SetDirty(existing);
            var importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
            {
                throw new InvalidOperationException($"Material asset has no importer: {assetPath}");
            }

            importer.userData = OwnedMarker + "|" + ComputeMaterialState(existing);
            return existing;
        }

        private static void ConfigureMaterial(Material material, VillageArtMaterialDefinition definition, Shader shader)
        {
            material.shader = shader;
            material.SetColor("_BaseColor", definition.BaseColor);
            material.SetFloat("_Metallic", definition.Metallic);
            material.SetFloat("_Smoothness", definition.Smoothness);

            var baseTexture = string.IsNullOrWhiteSpace(definition.BaseTexturePath)
                ? null
                : LoadRequiredTexture(definition.BaseTexturePath, definition.Name, "_BaseMap");
            material.SetTexture("_BaseMap", baseTexture);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);

            var normalTexture = LoadOptionalTexture(definition.NormalTexturePath, definition.Name, "_BumpMap");
            material.SetTexture("_BumpMap", normalTexture);
            material.SetFloat("_BumpScale", 1f);

            if (definition.EmissionColor.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", definition.EmissionColor);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }

            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_Cutoff", AlphaCutoff);
            material.SetFloat("_AlphaClip", definition.AlphaClip ? 1f : 0f);
            material.SetFloat("_Cull", definition.AlphaClip ? 0f : 2f);
            material.SetFloat("_ReceiveShadows", 1f);

            if (definition.AlphaClip)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = AlphaTestQueue;
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = -1;
            }

            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        private static Texture2D LoadRequiredTexture(string assetPath, string materialName, string slot)
        {
            var texture = LoadOptionalTexture(assetPath, materialName, slot);
            if (texture == null)
            {
                throw new InvalidOperationException($"Material '{materialName}' requires a missing {slot} texture: {assetPath}");
            }

            return texture;
        }

        private static Texture2D LoadOptionalTexture(string assetPath, string materialName, string slot)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return null;
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (texture == null)
            {
                throw new InvalidOperationException($"Material '{materialName}' cannot resolve {slot} texture: {assetPath}");
            }

            return texture;
        }

        private static void ValidateFolderOwnership()
        {
            var requiredPaths = VillageArtBuildManifest.Materials
                .Select(definition => VillageArtBuildManifest.MaterialAssetPath(definition.Name))
                .ToHashSet(StringComparer.Ordinal);
            var materialGuids = AssetDatabase.FindAssets("t:Material", new[] { VillageArtBuildManifest.MaterialRoot });
            foreach (var guid in materialGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!requiredPaths.Contains(path))
                {
                    throw new InvalidOperationException($"Unmanifested material occupies the owned Village material root: {path}");
                }
            }
        }

        private static void AssertOwnedWithoutManualOverride(Material material, string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath);
            var userData = importer == null ? string.Empty : importer.userData;
            if (string.IsNullOrEmpty(userData) || !userData.StartsWith(OwnedMarkerPrefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Refusing to overwrite a material not owned by VillageArtMaterialFactory: {assetPath}");
            }

            var currentMarker = OwnedMarker + "|";
            if (!userData.StartsWith(currentMarker, StringComparison.Ordinal))
            {
                // The immediately preceding Apply bootstrap used a non-deterministic v1 fingerprint.
                // It is still tool-owned, so migrate it once to the stable v2 property fingerprint.
                return;
            }

            var expectedHash = userData.Substring(currentMarker.Length);
            var actualHash = ComputeMaterialState(material);
            if (!string.Equals(expectedHash, actualHash, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Refusing to overwrite manually modified owned material: {assetPath} (expected {expectedHash}, actual {actualHash}; state {DescribeMaterialState(material)})");
            }
        }

        private static string ComputeMaterialState(Material material)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(DescribeMaterialState(material)))).Replace("-", string.Empty);
            }
        }

        private static string DescribeMaterialState(Material material)
        {
            var builder = new StringBuilder();
            builder.Append(material.shader == null ? string.Empty : material.shader.name).Append('|')
                .Append(ColorState(material.GetColor("_BaseColor"))).Append('|')
                .Append(Format(material.GetFloat("_Metallic"))).Append('|')
                .Append(Format(material.GetFloat("_Smoothness"))).Append('|')
                .Append(TextureState(material.GetTexture("_BaseMap"))).Append('|')
                .Append(TextureState(material.GetTexture("_BumpMap"))).Append('|')
                .Append(ColorState(material.GetColor("_EmissionColor"))).Append('|')
                .Append(Format(material.GetFloat("_Surface"))).Append('|')
                .Append(Format(material.GetFloat("_Blend"))).Append('|')
                .Append(Format(material.GetFloat("_ZWrite"))).Append('|')
                .Append(Format(material.GetFloat("_Cutoff"))).Append('|')
                .Append(Format(material.GetFloat("_AlphaClip"))).Append('|')
                .Append(Format(material.GetFloat("_Cull"))).Append('|')
                .Append(Format(material.GetFloat("_ReceiveShadows"))).Append('|')
                .Append(material.renderQueue).Append('|')
                .Append((int)material.globalIlluminationFlags);

            return builder.ToString();
        }

        private static string TextureState(Texture texture)
        {
            return texture == null ? string.Empty : AssetDatabase.GetAssetPath(texture) + "@" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(texture));
        }

        private static string ColorState(Color value)
        {
            var color = (Color32)value;
            return $"{color.r},{color.g},{color.b},{color.a}";
        }

        private static string Format(float value)
        {
            return Math.Round(value, 5, MidpointRounding.AwayFromZero).ToString("0.#####", CultureInfo.InvariantCulture);
        }

        private static void EnsureFolder(string folderPath)
        {
            var parts = folderPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }
    }
}
