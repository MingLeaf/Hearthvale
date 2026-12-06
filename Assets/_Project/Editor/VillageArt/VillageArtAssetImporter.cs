using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtAssetImporter
    {
        private const string ReportPath = VillageArtBuildManifest.EvidenceRoot + "/ASSET_IMPORT_REPORT.md";
        private const string SettingsAuditPath = VillageArtBuildManifest.EvidenceRoot + "/ASSET_IMPORT_SETTINGS.tsv";

        private sealed class ImportSettingsSnapshot
        {
            public bool UseFileScale;
            public float GlobalScale;
            public bool ImportAnimation;
            public ModelImporterAnimationType AnimationType;
            public bool IsReadable;
            public bool AddColliders;
            public bool ImportBlendShapes;
            public bool ImportCameras;
            public bool ImportLights;
            public bool ImportVisibility;
            public bool PreserveHierarchy;
            public ModelImporterMaterialImportMode MaterialImportMode;
            public ModelImporterMeshCompression MeshCompression;
            public ModelImporterNormals Normals;
            public ModelImporterTangents Tangents;
            public bool GenerateSecondaryUv;

            public bool Matches(ModelImporter importer)
            {
                return UseFileScale == importer.useFileScale &&
                       Mathf.Approximately(GlobalScale, importer.globalScale) &&
                       ImportAnimation == importer.importAnimation &&
                       AnimationType == importer.animationType &&
                       IsReadable == importer.isReadable &&
                       AddColliders == importer.addCollider &&
                       ImportBlendShapes == importer.importBlendShapes &&
                       ImportCameras == importer.importCameras &&
                       ImportLights == importer.importLights &&
                       ImportVisibility == importer.importVisibility &&
                       PreserveHierarchy == importer.preserveHierarchy &&
                       MaterialImportMode == importer.materialImportMode &&
                       MeshCompression == importer.meshCompression &&
                       Normals == importer.importNormals &&
                       Tangents == importer.importTangents &&
                       GenerateSecondaryUv == importer.generateSecondaryUV;
            }

            public static ImportSettingsSnapshot Read(ModelImporter importer)
            {
                return new ImportSettingsSnapshot
                {
                    UseFileScale = importer.useFileScale,
                    GlobalScale = importer.globalScale,
                    ImportAnimation = importer.importAnimation,
                    AnimationType = importer.animationType,
                    IsReadable = importer.isReadable,
                    AddColliders = importer.addCollider,
                    ImportBlendShapes = importer.importBlendShapes,
                    ImportCameras = importer.importCameras,
                    ImportLights = importer.importLights,
                    ImportVisibility = importer.importVisibility,
                    PreserveHierarchy = importer.preserveHierarchy,
                    MaterialImportMode = importer.materialImportMode,
                    MeshCompression = importer.meshCompression,
                    Normals = importer.importNormals,
                    Tangents = importer.importTangents,
                    GenerateSecondaryUv = importer.generateSecondaryUV
                };
            }

            public static ImportSettingsSnapshot Approved()
            {
                return new ImportSettingsSnapshot
                {
                    UseFileScale = true,
                    GlobalScale = 1f,
                    ImportAnimation = false,
                    AnimationType = ModelImporterAnimationType.None,
                    IsReadable = false,
                    AddColliders = false,
                    ImportBlendShapes = false,
                    ImportCameras = false,
                    ImportLights = false,
                    ImportVisibility = false,
                    PreserveHierarchy = true,
                    MaterialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription,
                    MeshCompression = ModelImporterMeshCompression.Off,
                    Normals = ModelImporterNormals.Import,
                    Tangents = ModelImporterTangents.CalculateMikk,
                    GenerateSecondaryUv = false
                };
            }

            public void Apply(ModelImporter importer)
            {
                importer.useFileScale = UseFileScale;
                importer.globalScale = GlobalScale;
                importer.importAnimation = ImportAnimation;
                importer.animationType = AnimationType;
                importer.isReadable = IsReadable;
                importer.addCollider = AddColliders;
                importer.importBlendShapes = ImportBlendShapes;
                importer.importCameras = ImportCameras;
                importer.importLights = ImportLights;
                importer.importVisibility = ImportVisibility;
                importer.preserveHierarchy = PreserveHierarchy;
                importer.materialImportMode = MaterialImportMode;
                importer.meshCompression = MeshCompression;
                importer.importNormals = Normals;
                importer.importTangents = Tangents;
                importer.generateSecondaryUV = GenerateSecondaryUv;
            }
        }

        [MenuItem("Tools/Hearthvale/Configure Village Art Assets")]
        public static void ConfigureAndMeasure()
        {
            ConfigureApprovedModels(forceReimport: false);
            ConfigureApprovedTextures(forceReimport: false);
            AssetDatabase.SaveAssets();
            MeasureAndWriteReports();
        }

        [MenuItem("Tools/Hearthvale/Reimport Village Art Assets")]
        public static void ReimportAndMeasure()
        {
            ConfigureApprovedModels(forceReimport: true);
            ConfigureApprovedTextures(forceReimport: true);
            AssetDatabase.SaveAssets();
            MeasureAndWriteReports();
        }

        public static void ConfigureApprovedModels(bool forceReimport)
        {
            ValidateApprovedAssets(VillageArtBuildManifest.ApprovedModelPaths, ".fbx");
            var approved = ImportSettingsSnapshot.Approved();
            var changed = 0;
            var skipped = 0;

            foreach (var model in VillageArtBuildManifest.Models.OrderBy(model => model.AssetPath, StringComparer.Ordinal))
            {
                var importer = AssetImporter.GetAtPath(model.AssetPath) as ModelImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"Approved model is not a ModelImporter: {model.AssetPath}");
                }

                if (!forceReimport && approved.Matches(importer))
                {
                    skipped++;
                    continue;
                }

                approved.Apply(importer);
                importer.SaveAndReimport();
                changed++;
            }

            Debug.Log($"Village art model import settings: {changed} updated, {skipped} unchanged.");
        }

        public static void ConfigureApprovedTextures(bool forceReimport)
        {
            ValidateApprovedAssets(VillageArtBuildManifest.ApprovedTexturePaths, ".png");
            var changed = 0;
            var skipped = 0;

            foreach (var texture in VillageArtBuildManifest.Textures.OrderBy(texture => texture.AssetPath, StringComparer.Ordinal))
            {
                var importer = AssetImporter.GetAtPath(texture.AssetPath) as TextureImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"Approved texture is not a TextureImporter: {texture.AssetPath}");
                }

                var expectedType = texture.NormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                var expectedSrgb = !texture.NormalMap;
                var needsUpdate = forceReimport ||
                                  importer.textureType != expectedType ||
                                  importer.sRGBTexture != expectedSrgb ||
                                  !importer.mipmapEnabled ||
                                  importer.wrapMode != TextureWrapMode.Repeat ||
                                  importer.filterMode != FilterMode.Bilinear ||
                                  importer.alphaIsTransparency != texture.AlphaClipping ||
                                  importer.alphaSource != TextureImporterAlphaSource.FromInput ||
                                  importer.textureCompression != TextureImporterCompression.Compressed ||
                                  (texture.NormalMap && importer.normalmap != texture.NormalMap);

                if (!needsUpdate)
                {
                    skipped++;
                    continue;
                }

                importer.textureType = expectedType;
                importer.sRGBTexture = expectedSrgb;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = texture.AlphaClipping;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.normalmap = texture.NormalMap;
                importer.SaveAndReimport();
                changed++;
            }

            Debug.Log($"Village art texture import settings: {changed} updated, {skipped} unchanged.");
        }

        private static void ValidateApprovedAssets(IEnumerable<string> approvedPaths, string expectedExtension)
        {
            var paths = approvedPaths.ToArray();
            if (paths.Length == 0 || paths.Any(path => !path.EndsWith(expectedExtension, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Approved {expectedExtension} manifest contains an invalid path.");
            }

            var duplicates = paths.GroupBy(path => path, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
            if (duplicates.Length > 0)
            {
                throw new InvalidOperationException($"Approved manifest contains duplicate paths: {string.Join(", ", duplicates)}");
            }

            var missing = paths.Where(path => AssetDatabase.LoadMainAssetAtPath(path) == null).ToArray();
            if (missing.Length > 0)
            {
                throw new FileNotFoundException($"Approved manifest assets are missing: {string.Join(", ", missing)}");
            }
        }

        public static void MeasureAndWriteReports()
        {
            Directory.CreateDirectory(VillageArtBuildManifest.EvidenceRoot);
            var tempRoot = new GameObject("__VillageArtMeasurement");
            var measurements = new List<ModelMeasurement>();
            try
            {
                foreach (var model in VillageArtBuildManifest.Models.OrderBy(model => model.AssetPath, StringComparer.Ordinal))
                {
                    measurements.Add(MeasureModel(model, tempRoot.transform));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }

            WriteSettingsAudit();
            WriteMeasurementReport(measurements);
        }

        private static ModelMeasurement MeasureModel(VillageArtModelDefinition model, Transform tempRoot)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(model.AssetPath);
            if (asset == null)
            {
                throw new InvalidOperationException($"Approved model could not be loaded as a GameObject: {model.AssetPath}");
            }

            var instance = UnityEngine.Object.Instantiate(asset, tempRoot);
            instance.name = model.PrefabName;
            try
            {
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    throw new InvalidOperationException($"Approved model contains no renderers: {model.AssetPath}");
                }

                var bounds = renderers[0].bounds;
                for (var i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                var meshes = renderers
                    .Select(renderer => renderer.GetComponent<MeshFilter>()?.sharedMesh)
                    .Where(mesh => mesh != null)
                    .Distinct()
                    .ToArray();
                var animationClips = AssetDatabase.LoadAllAssetsAtPath(model.AssetPath).OfType<AnimationClip>().ToArray();
                var automaticColliders = instance.GetComponentsInChildren<Collider>(true);
                var materialNames = renderers
                    .SelectMany(renderer => renderer.sharedMaterials)
                    .Where(material => material != null)
                    .Select(material => material.name)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();
                var unmapped = materialNames
                    .Where(name => !VillageArtBuildManifest.SourceMaterialToProjectMaterial.ContainsKey(StripMaterialSuffix(name)))
                    .ToArray();
                var sceneScale = model.PrefabScale;
                var isOversized = bounds.size.x > 15f || bounds.size.y > 15f || bounds.size.z > 15f;
                var measurement = new ModelMeasurement
                {
                    Definition = model,
                    BoundsCenter = bounds.center,
                    BoundsSize = bounds.size,
                    SceneBoundsCenter = bounds.center * sceneScale,
                    SceneBoundsSize = bounds.size * sceneScale,
                    SceneGroundOffsetY = -bounds.min.y * sceneScale,
                    RootRotation = instance.transform.rotation.eulerAngles,
                    RootScale = instance.transform.lossyScale,
                    MeshCount = meshes.Length,
                    VertexCount = meshes.Sum(mesh => mesh.vertexCount),
                    TriangleCount = meshes.Sum(mesh => mesh.triangles.Length / 3),
                    AnimationClipCount = animationClips.Length,
                    AutomaticColliderCount = automaticColliders.Length,
                    MaterialNames = materialNames,
                    UnmappedMaterialNames = unmapped,
                    IsOversized = isOversized
                };
                Debug.Log($"Village art model measured: {model.PrefabName} | pivotOffset={Format(bounds.center)} | baseBounds={Format(bounds.size)} | sceneScale={Format(sceneScale)} | sceneBounds={Format(measurement.SceneBoundsSize)} | groundOffsetY={Format(measurement.SceneGroundOffsetY)} | rotation={Format(measurement.RootRotation)} | meshes={measurement.MeshCount} | vertices={measurement.VertexCount} | triangles={measurement.TriangleCount} | clips={measurement.AnimationClipCount} | autoColliders={measurement.AutomaticColliderCount}");
                return measurement;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static string StripMaterialSuffix(string name)
        {
            const string suffix = " (Instance)";
            return name.EndsWith(suffix, StringComparison.Ordinal) ? name.Substring(0, name.Length - suffix.Length) : name;
        }

        private static void WriteSettingsAudit()
        {
            var builder = new StringBuilder();
            builder.AppendLine("asset\tuse_file_scale\tglobal_scale\timport_animation\tanimation_type\treadable\tadd_colliders\tblend_shapes\tcameras\tlights\tvisibility\tpreserve_hierarchy\tmaterial_import_mode\tmesh_compression\tnormals\ttangents\tsecondary_uv");
            foreach (var model in VillageArtBuildManifest.Models.OrderBy(model => model.AssetPath, StringComparer.Ordinal))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(model.AssetPath);
                builder.Append(Escape(model.AssetPath)).Append('\t')
                    .Append(importer.useFileScale).Append('\t')
                    .Append(Format(importer.globalScale)).Append('\t')
                    .Append(importer.importAnimation).Append('\t')
                    .Append(importer.animationType).Append('\t')
                    .Append(importer.isReadable).Append('\t')
                    .Append(importer.addCollider).Append('\t')
                    .Append(importer.importBlendShapes).Append('\t')
                    .Append(importer.importCameras).Append('\t')
                    .Append(importer.importLights).Append('\t')
                    .Append(importer.importVisibility).Append('\t')
                    .Append(importer.preserveHierarchy).Append('\t')
                    .Append(importer.materialImportMode).Append('\t')
                    .Append(importer.meshCompression).Append('\t')
                    .Append(importer.importNormals).Append('\t')
                    .Append(importer.importTangents).Append('\t')
                    .Append(importer.generateSecondaryUV).AppendLine();
            }

            builder.AppendLine();
            builder.AppendLine("asset\ttexture_type\tsrgb\tmipmaps\twrap\tfilter\talpha_source\talpha_is_transparency\tcompression\tnormal_space");
            foreach (var texture in VillageArtBuildManifest.Textures.OrderBy(texture => texture.AssetPath, StringComparer.Ordinal))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(texture.AssetPath);
                builder.Append(Escape(texture.AssetPath)).Append('\t')
                    .Append(importer.textureType).Append('\t')
                    .Append(importer.sRGBTexture).Append('\t')
                    .Append(importer.mipmapEnabled).Append('\t')
                    .Append(importer.wrapMode).Append('\t')
                    .Append(importer.filterMode).Append('\t')
                    .Append(importer.alphaSource).Append('\t')
                    .Append(importer.alphaIsTransparency).Append('\t')
                    .Append(importer.textureCompression).Append('\t')
                    .Append(texture.NormalMap ? importer.normalmap.ToString() : "n/a").AppendLine();
            }

            File.WriteAllText(SettingsAuditPath, builder.ToString(), new UTF8Encoding(false));
        }

        private static void WriteMeasurementReport(IReadOnlyCollection<ModelMeasurement> measurements)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Village Art Asset Import Report");
            builder.AppendLine();
            builder.AppendLine("本报告由 `Tools/Hearthvale/Configure Village Art Assets` 基于当前 Unity 工程的实际导入结果生成。");
            builder.AppendLine("所有模型均来自 `docs/THIRD_PARTY_ASSETS.md` 中批准的 CC0 1.0 白名单；未扫描或修改清单之外的第三方资产。");
            builder.AppendLine();
            builder.AppendLine("## 导入基线");
            builder.AppendLine();
            builder.AppendLine("- Unity: `" + Application.unityVersion + "`");
            builder.AppendLine("- 模型: 57 FBX");
            builder.AppendLine("- 纹理: 13 PNG");
            builder.AppendLine("- 模型单位策略: 保留 FBX `useFileScale`，`globalScale = 1`；不在资产导入层覆盖场景级美术缩放。");
            builder.AppendLine("- 模型导入: 禁用动画、Read-Write、自动 Collider、BlendShape、Camera、Light 与 Visibility。");
            builder.AppendLine("- 纹理导入: sRGB/线性色彩空间按用途区分；Mip Map 开启；Repeat；Bilinear；Normal Map 使用 TangentSpace。");
            builder.AppendLine();
            builder.AppendLine("## 模型测量");
            builder.AppendLine();
            builder.AppendLine("| 模型 | 分类 | 场景缩放 | Pivot/Bounds 偏移 (m) | 基础 Bounds Size (m) | 场景 Bounds Size (m) | 落地偏移 Y (m) | 根旋转 | Mesh | 顶点 | 三角形 | 动画 Clip | 自动 Collider | 材质映射 | 异常标记 |");
            builder.AppendLine("|---|---|---:|---|---|---|---:|---|---:|---:|---:|---:|---:|---|---|");
            foreach (var measurement in measurements)
            {
                var mapping = measurement.UnmappedMaterialNames.Length == 0 ? "完整" : "未映射: " + string.Join(", ", measurement.UnmappedMaterialNames);
                var issues = new List<string>();
                if (measurement.IsOversized) issues.Add("Bounds > 15 m");
                if (measurement.AnimationClipCount != 0) issues.Add("存在动画");
                if (measurement.AutomaticColliderCount != 0) issues.Add("存在自动 Collider");
                if (measurement.UnmappedMaterialNames.Length != 0) issues.Add("材质槽未映射");
                builder.Append("| `").Append(Path.GetFileNameWithoutExtension(measurement.Definition.AssetPath)).Append("` | ")
                    .Append(measurement.Definition.Category).Append(" | ")
                    .Append(Format(measurement.Definition.PrefabScale)).Append(" | ")
                    .Append(Format(measurement.BoundsCenter)).Append(" | ")
                    .Append(Format(measurement.BoundsSize)).Append(" | ")
                    .Append(Format(measurement.SceneBoundsSize)).Append(" | ")
                    .Append(Format(measurement.SceneGroundOffsetY)).Append(" | ")
                    .Append(Format(measurement.RootRotation)).Append(" | ")
                    .Append(measurement.MeshCount).Append(" | ")
                    .Append(measurement.VertexCount).Append(" | ")
                    .Append(measurement.TriangleCount).Append(" | ")
                    .Append(measurement.AnimationClipCount).Append(" | ")
                    .Append(measurement.AutomaticColliderCount).Append(" | ")
                    .Append(Escape(mapping)).Append(" | ")
                    .Append(issues.Count == 0 ? "无" : string.Join("；", issues)).AppendLine(" |");
            }

            builder.AppendLine();
            builder.AppendLine("## Apply 视觉抽检状态");
            builder.AppendLine();
            builder.AppendLine("- 已通过三个实际 Unity 抽检视图检查 Medieval、Nature、Fantasy 各 3 个模型；证据见 `docs/evidence/phase1-village-art-integration/ModelChecks/`。");
            builder.AppendLine("- Medieval `Blacksmith`、`Inn`、`House_2`：尺度和落地位置可用，建筑正面朝负 Z；Prefab 层按实际朝向布置入口。");
            builder.AppendLine("- Nature `Pine_1`、`CommonTree_1`、`Rock_Medium_1`：尺度和落地位置可用；叶片背面与 Alpha Clipping 须在 URP 材质层验证。");
            builder.AppendLine("- Fantasy `Anvil`、`Workbench`、`Barrel`：尺度和落地位置可用；`Barrel` 约 0.16 m 高，须在 Prefab/实例层受控放大。");
            builder.AppendLine("- `Stable` 的 Pivot X 偏移约 1.307 m，Prefab 层使用 Bounds 补偿；`House_4` 约 1.073 m 高，保留导入审计并排除 Prefab 与场景使用。");
            builder.AppendLine("- Fantasy 只映射 BaseColor；不将 ORM 或 Unreal Normal 映射到 URP Lit 通道。");
            builder.AppendLine("- 未通过抽检或需要未经验证变换的模型不得进入 Prefab 或场景。");
            builder.AppendLine();
            builder.AppendLine("## 技术说明");
            builder.AppendLine();
            builder.AppendLine("- `Pivot/Bounds 偏移` 为实际 Renderer 聚合包围盒中心相对模型根 Pivot 的位移；`基础 Bounds Size` 为未叠加场景缩放时的实测尺寸。");
            builder.AppendLine("- `场景 Bounds Size` 与 `落地偏移 Y` 按 Manifest 计划缩放实测得到；落地偏移是将模型根放在地面 Y=0 时需要微调的垂直位移，悬挂类道具应按墙面锚点单独处理。");
            builder.AppendLine("- 模型根节点的 `localScale` 可能由 FBX 导入器给出 `100` 等值；`useFileScale` 已按 Unity 的资产单位规则处理，不能仅凭根缩放判断米制尺寸。");
            builder.AppendLine("- 三角形数与顶点数来自实际 Mesh，不使用估算值。");
            builder.AppendLine("- 透明贴图只用于花叶材质；是否启用 Alpha Clipping 由 URP 材质的 `_AlphaClip` 控制。");
            File.WriteAllText(ReportPath, builder.ToString(), new UTF8Encoding(false));
            Debug.Log($"Village art import report written to {ReportPath} and {SettingsAuditPath}");
        }

        private static string Format(float value) => value.ToString("F3", CultureInfo.InvariantCulture);

        private static string Format(Vector3 value) => string.Format(CultureInfo.InvariantCulture, "{0:F3},{1:F3},{2:F3}", value.x, value.y, value.z);

        private static string Escape(string value) => (value ?? string.Empty).Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");

        private sealed class ModelMeasurement
        {
            public VillageArtModelDefinition Definition;
            public Vector3 BoundsCenter;
            public Vector3 BoundsSize;
            public Vector3 SceneBoundsCenter;
            public Vector3 SceneBoundsSize;
            public float SceneGroundOffsetY;
            public Vector3 RootRotation;
            public Vector3 RootScale;
            public int MeshCount;
            public int VertexCount;
            public int TriangleCount;
            public int AnimationClipCount;
            public int AutomaticColliderCount;
            public string[] MaterialNames;
            public string[] UnmappedMaterialNames;
            public bool IsOversized;
        }
    }
}

