using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtAssetPreviewInspector
    {
        private const string OutputRoot = VillageArtBuildManifest.EvidenceRoot + "/ModelChecks";
        private const string MaterialOutputRoot = VillageArtBuildManifest.EvidenceRoot + "/MaterialChecks";
        private const int Width = 1920;
        private const int Height = 1080;

        private sealed class PreviewGroup
        {
            public string FileName;
            public string Title;
            public string[] ModelNames;
            public Vector3[] Positions;
            public Vector3 CameraPosition;
            public Vector3 CameraTarget;
        }

        private static readonly PreviewGroup[] Groups =
        {
            new PreviewGroup
            {
                FileName = "medieval-model-check.png",
                Title = "Medieval buildings",
                ModelNames = new[] { "Blacksmith", "Inn", "House_2" },
                Positions = new[] { new Vector3(-4.6f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(4.6f, 0f, 0f) },
                CameraPosition = new Vector3(0f, 9.5f, -17f),
                CameraTarget = new Vector3(0f, 2.2f, 0f)
            },
            new PreviewGroup
            {
                FileName = "nature-model-check.png",
                Title = "Nature models",
                ModelNames = new[] { "Pine_1", "CommonTree_1", "Rock_Medium_1" },
                Positions = new[] { new Vector3(-6f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(6f, 0f, 0f) },
                CameraPosition = new Vector3(0f, 8f, -20f),
                CameraTarget = new Vector3(0f, 3.2f, 0f)
            },
            new PreviewGroup
            {
                FileName = "fantasy-model-check.png",
                Title = "Fantasy interaction props",
                ModelNames = new[] { "Anvil", "Workbench", "Barrel" },
                Positions = new[] { new Vector3(-2.6f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(2.6f, 0f, 0f) },
                CameraPosition = new Vector3(0f, 3.3f, -7.5f),
                CameraTarget = new Vector3(0f, 0.75f, 0f)
            }
        };

        [MenuItem("Tools/Hearthvale/Inspect Village Art Models")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputRoot);
            var report = new StringBuilder();
            report.AppendLine("# Unity Model Visual Check");
            report.AppendLine();
            report.AppendLine("- Unity: `2022.3.62f3c1`");
            report.AppendLine("- 视图: 使用当前工程中的临时 Unity Scene、相机和方向光渲染，不使用外部参考图。");
            report.AppendLine("- 每个模型的右侧放置一个 `1 × 1 × 1 m` 蓝色参考方块；模型根置于 `Y = 0`，未额外修正落地偏移。");
            report.AppendLine("- 相机从负 Z 方向看向正 Z；报告中的朝向判断以此视图和模型正面关系为准。");
            report.AppendLine();

            foreach (var group in Groups)
            {
                var outputPath = Path.Combine(OutputRoot, group.FileName);
                RenderGroup(group, outputPath);
                report.AppendLine($"## {group.Title}");
                report.AppendLine();
                report.AppendLine($"![{group.Title}]({group.FileName})");
                report.AppendLine();
                for (var i = 0; i < group.ModelNames.Length; i++)
                {
                    var model = VillageArtBuildManifest.GetModel(group.ModelNames[i]);
                    report.AppendLine($"- `{model.PrefabName}`: `{model.AssetPath}`，场景缩放 `{model.PrefabScale:F2}`，位置 `{Format(group.Positions[i])}`。");
                }
                report.AppendLine();
            }

            File.WriteAllText(Path.Combine(OutputRoot, "MODEL_PREVIEW_CHECK.md"), report.ToString(), new UTF8Encoding(false));
            Debug.Log($"Village art model visual check written to {OutputRoot}");
        }

        [MenuItem("Tools/Hearthvale/Inspect Village Art Materials")]
        public static void CaptureMaterials()
        {
            VillageArtMaterialFactory.EnsureMaterials();
            Directory.CreateDirectory(MaterialOutputRoot);
            var report = new StringBuilder();
            report.AppendLine("# Unity Material Visual Check");
            report.AppendLine();
            report.AppendLine("- Unity: `2022.3.62f3c1`");
            report.AppendLine("- 本报告与图片由当前工程中的正式 URP 材质和临时 Unity Scene 实际渲染生成，不是概念参考图。");
            report.AppendLine("- 图片使用 `Universal Render Pipeline/Lit`、暖色方向光、Soft Shadows 与 FOV 45。");
            report.AppendLine("- 树叶、松针与花材质使用 Alpha Clipping、双面渲染和 AlphaTest 队列。");
            report.AppendLine();

            foreach (var group in Groups)
            {
                var fileName = group.FileName.Replace("model-check", "material-check");
                var outputPath = Path.Combine(MaterialOutputRoot, fileName);
                RenderGroup(group, outputPath, true);
                report.AppendLine($"## {group.Title}");
                report.AppendLine();
                report.AppendLine($"![{group.Title}]({fileName})");
                report.AppendLine();
                foreach (var modelName in group.ModelNames)
                {
                    AppendModelMaterialAudit(report, modelName);
                }
                report.AppendLine();
            }

            File.WriteAllText(Path.Combine(MaterialOutputRoot, "MATERIAL_PREVIEW_CHECK.md"), report.ToString(), new UTF8Encoding(false));
            Debug.Log($"Village art material visual check written to {MaterialOutputRoot}");
        }

        private static void AppendModelMaterialAudit(StringBuilder report, string modelName)
        {
            var definition = VillageArtBuildManifest.GetModel(modelName);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(definition.AssetPath);
            if (model == null)
            {
                throw new InvalidOperationException($"Cannot load approved model: {definition.AssetPath}");
            }

            var instance = UnityEngine.Object.Instantiate(model);
            try
            {
                instance.transform.localScale = Vector3.one * definition.PrefabScale;
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                var triangles = instance.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.sharedMesh != null)
                    .Sum(filter => filter.sharedMesh.triangles.Length / 3);
                var sourceMaterials = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Select(material => material.name).Distinct().OrderBy(name => name).ToArray();
                var targetMaterials = sourceMaterials.Select(VillageArtMaterialFactory.StripMaterialSuffix).Distinct().Select(name =>
                {
                    var targetName = VillageArtBuildManifest.SourceMaterialToProjectMaterial[name];
                    return AssetDatabase.LoadAssetAtPath<Material>(VillageArtBuildManifest.MaterialAssetPath(targetName));
                }).OrderBy(material => material.name).ToArray();
                var textures = targetMaterials.Select(material => material.GetTexture("_BaseMap")).Where(texture => texture != null).Distinct().Select(AssetDatabase.GetAssetPath).OrderBy(path => path).ToArray();
                report.AppendLine($"- `{modelName}`: `{renderers.Length}` Renderer，`{triangles}` 三角形，源材质 `{string.Join(", ", sourceMaterials)}`，正式材质 `{string.Join(", ", targetMaterials.Select(material => material.name))}`，BaseMap `{(textures.Length == 0 ? "无（纯色）" : string.Join(", ", textures))}`。");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void RenderGroup(PreviewGroup group, string outputPath, bool useProjectMaterials = false)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cleanup = new List<UnityEngine.Object>();
            var tempMaterials = new List<Material>();

            try
            {
                var groundMaterial = MakeLitMaterial(new Color(0.75f, 0.78f, 0.65f), tempMaterials);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                cleanup.Add(ground);
                ground.name = "PreviewGround";
                ground.transform.position = new Vector3(0f, -0.01f, 0f);
                ground.transform.localScale = new Vector3(8f, 1f, 8f);
                ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
                UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>());

                var markerMaterial = MakeLitMaterial(new Color(0.10f, 0.42f, 0.92f), tempMaterials);
                var axisMaterial = MakeLitMaterial(new Color(0.90f, 0.18f, 0.12f), tempMaterials);

                for (var i = 0; i < group.ModelNames.Length; i++)
                {
                    var definition = VillageArtBuildManifest.GetModel(group.ModelNames[i]);
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(definition.AssetPath);
                    if (asset == null)
                    {
                        throw new InvalidOperationException($"Cannot load approved model: {definition.AssetPath}");
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                    cleanup.Add(instance);
                    instance.name = definition.PrefabName;
                    instance.transform.position = group.Positions[i];
                    instance.transform.rotation = Quaternion.identity;

                    var wrapper = new GameObject(definition.PrefabName + "_ScaleReference");
                    cleanup.Add(wrapper);
                    wrapper.transform.position = group.Positions[i];
                    wrapper.transform.localScale = Vector3.one * definition.PrefabScale;
                    instance.transform.SetParent(wrapper.transform, true);
                    if (useProjectMaterials)
                    {
                        ApplyProjectMaterials(instance);
                    }

                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cleanup.Add(marker);
                    marker.name = "OneMeterReference";
                    marker.transform.position = group.Positions[i] + new Vector3(2.4f, 0.5f, 1.1f);
                    marker.transform.localScale = Vector3.one;
                    marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
                    UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());

                    var axis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cleanup.Add(axis);
                    axis.name = "PositiveZDirection";
                    axis.transform.position = group.Positions[i] + new Vector3(0f, 0.015f, 1.9f);
                    axis.transform.localScale = new Vector3(0.05f, 0.03f, 1.8f);
                    axis.GetComponent<Renderer>().sharedMaterial = axisMaterial;
                    UnityEngine.Object.DestroyImmediate(axis.GetComponent<Collider>());

                    AddLabel(definition.PrefabName, group.Positions[i] + new Vector3(0f, 0.05f, -2.2f), cleanup);
                }

                var lightObject = new GameObject("PreviewDirectionalLight");
                cleanup.Add(lightObject);
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.93f, 0.78f);
                light.intensity = 1.35f;
                light.shadows = LightShadows.Soft;
                lightObject.transform.rotation = Quaternion.Euler(48f, 35f, 0f);

                var cameraObject = new GameObject("PreviewCamera");
                cleanup.Add(cameraObject);
                var camera = cameraObject.AddComponent<Camera>();
                camera.fieldOfView = 45f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.63f, 0.78f, 0.88f);
                camera.transform.position = group.CameraPosition;
                camera.transform.LookAt(group.CameraTarget);

                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.58f, 0.61f, 0.58f);
                RenderSettings.fog = false;

                RenderToPng(camera, outputPath, cleanup);
                Debug.Log($"Village model visual check captured: {outputPath}");
            }
            finally
            {
                foreach (var material in tempMaterials)
                {
                    UnityEngine.Object.DestroyImmediate(material);
                }
                foreach (var item in cleanup.Where(item => item != null))
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void ApplyProjectMaterials(GameObject instance)
        {
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var sourceMaterials = renderer.sharedMaterials;
                var mappedMaterials = new Material[sourceMaterials.Length];
                for (var index = 0; index < sourceMaterials.Length; index++)
                {
                    var source = sourceMaterials[index];
                    if (source == null)
                    {
                        continue;
                    }

                    mappedMaterials[index] = VillageArtMaterialFactory.ResolveSourceMaterial(source.name, source);
                    if (mappedMaterials[index].shader.name == "Hidden/InternalErrorShader")
                    {
                        throw new InvalidOperationException($"Mapped material '{mappedMaterials[index].name}' is an error shader for renderer '{renderer.name}'.");
                    }
                }

                renderer.sharedMaterials = mappedMaterials;
            }
        }

        private static void AddLabel(string text, Vector3 position, ICollection<UnityEngine.Object> cleanup)        {
            var label = new GameObject("Label_" + text);
            cleanup.Add(label);
            label.transform.position = position;
            label.transform.rotation = Quaternion.Euler(75f, 0f, 0f);
            var mesh = label.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 48;
            mesh.characterSize = 0.09f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(0.12f, 0.12f, 0.10f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                mesh.font = font;
                label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }

        private static Material MakeLitMaterial(Color color, ICollection<Material> cleanup)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("Universal Render Pipeline/Lit shader is unavailable.");
            }

            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            cleanup.Add(material);
            return material;
        }

        private static void RenderToPng(Camera camera, string outputPath, ICollection<UnityEngine.Object> cleanup)
        {
            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            cleanup.Add(renderTexture);
            cleanup.Add(texture);
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply(false, false);
                File.WriteAllBytes(outputPath, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previousActive;
            }
        }

        private static string Format(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2}, {2:F2})", value.x, value.y, value.z);
        }
    }
}
