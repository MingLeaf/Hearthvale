using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementSpatialDiagnostics
    {
        private const string ScenePath = VillageReplacementSceneInstaller.FormalScenePath;
        private const string FullScenePath = "Village/AuthorLayout/Visual/FullScene";
        private const string EvidenceDirectory = "docs/evidence/phase1-village-scene-replacement";
        private const string NodesReport = EvidenceDirectory + "/FORMAL_SCENE_SPATIAL_NODES.tsv";
        private const string ImagesDirectory = EvidenceDirectory + "/images";

        [MenuItem("Hearthvale/Village Replacement/3.2 Inspect Formal Spatial Layout")]
        public static void InspectFromMenu()
        {
            try
            {
                Inspect();
                EditorUtility.DisplayDialog(
                    "Hearthvale",
                    "Formal village spatial diagnostics completed. See the Console and docs/evidence/phase1-village-scene-replacement/.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_REPLACEMENT_SPATIAL_DIAGNOSTICS_FAILED");
                EditorUtility.DisplayDialog("Hearthvale", exception.Message, "OK");
            }
        }

        public static void InspectFromCommandLine()
        {
            try
            {
                Inspect();
                Debug.Log("VILLAGE_REPLACEMENT_SPATIAL_DIAGNOSTICS_OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_REPLACEMENT_SPATIAL_DIAGNOSTICS_FAILED");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                    return;
                }

                throw;
            }
        }

        public static void Inspect()
        {
            Assert(AssetDatabase.AssetPathToGUID(ScenePath) == VillageReplacementSceneInstaller.FormalSceneGuid,
                "Formal scene GUID does not match the approved contract before spatial diagnostics.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert(scene.IsValid() && scene.isLoaded, "Formal Village scene did not open in Single mode.");
            var root = FindUniqueRoot(scene);
            var fullScene = FindSingle(root, FullScenePath);
            Assert(fullScene.localPosition == Vector3.zero, "FullScene must retain an identity local position.");
            Assert(fullScene.localRotation == Quaternion.identity, "FullScene must retain an identity local rotation.");
            Assert(fullScene.localScale == Vector3.one, "FullScene must retain an identity local scale.");

            WriteNodeReport(fullScene);
            CaptureImages(scene, root, fullScene);
            LogSceneCamera(root);
            Debug.Log("VILLAGE_REPLACEMENT_SPATIAL_DIAGNOSTICS_COMPLETE=" + Path.GetFullPath(Path.Combine(Application.dataPath, "..", EvidenceDirectory)));
        }

        private static void WriteNodeReport(Transform fullScene)
        {
            var output = new List<string>
            {
                "path\tworld_position\tworld_euler\trenderer_bounds_center\trenderer_bounds_size\trenderer_local_bounds_size\tcomponents"
            };
            foreach (var transform in fullScene.GetComponentsInChildren<Transform>(true)
                         .OrderBy(item => GetPath(item, fullScene), StringComparer.Ordinal))
            {
                var renderer = transform.GetComponent<Renderer>();
                var bounds = renderer == null ? default : renderer.bounds;
                output.Add(string.Join("\t", new[]
                {
                    GetPath(transform, fullScene),
                    FormatVector(transform.position),
                    FormatVector(transform.eulerAngles),
                    renderer == null ? string.Empty : FormatVector(bounds.center),
                    renderer == null ? string.Empty : FormatVector(bounds.size),
                    renderer == null ? string.Empty : FormatVector(renderer.localBounds.size),
                    string.Join("|", transform.GetComponents<Component>().Where(component => component != null).Select(component => component.GetType().Name))
                }));
            }

            WriteLines(NodesReport, output);
        }

        private static void CaptureImages(Scene scene, Transform root, Transform fullScene)
        {
            var allRenderers = fullScene.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled).ToArray();
            var wholeBounds = Encapsulate(allRenderers.Select(renderer => renderer.bounds));
            var terrain = FindOptional(fullScene, "ground")?.GetComponent<Renderer>();
            var terrainBounds = terrain == null ? wholeBounds : terrain.bounds;

            Capture(
                "formal-spatial-top-down.png",
                new Vector3(terrainBounds.center.x, 150f, terrainBounds.center.z),
                Quaternion.Euler(90f, 0f, 0f),
                lookTarget: null,
                fieldOfView: 45f,
                orthographicSize: Mathf.Max(terrainBounds.extents.x, terrainBounds.extents.z) * 1.05f);

            Capture(
                "formal-spatial-oblique-south.png",
                new Vector3(10f, 85f, -125f),
                Quaternion.identity,
                new Vector3(12f, 0f, -10f),
                fieldOfView: 52f,
                orthographicSize: 0f);

            var existingCamera = root.Cast<Transform>()
                .SelectMany(child => child.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(camera => camera != null);
            if (existingCamera != null)
            {
                Capture(
                    "formal-spatial-existing-camera.png",
                    existingCamera.transform.position,
                    existingCamera.transform.rotation,
                    lookTarget: null,
                    existingCamera.fieldOfView,
                    orthographicSize: existingCamera.orthographicSize,
                    orthographic: existingCamera.orthographic);
            }

            Debug.Log($"FORMAL_SPATIAL_BOUNDS={FormatVector(wholeBounds.center)};{FormatVector(wholeBounds.size)}");
            Debug.Log($"FORMAL_TERRAIN_BOUNDS={FormatVector(terrainBounds.center)};{FormatVector(terrainBounds.size)}");
        }

        private static void Capture(
            string fileName,
            Vector3 position,
            Quaternion rotation,
            Vector3? lookTarget,
            float fieldOfView,
            float orthographicSize,
            bool orthographic = false)
        {
            const int width = 1600;
            const int height = 1200;
            var cameraObject = new GameObject("__VillageSpatialDiagnosticsCamera");
            var camera = cameraObject.AddComponent<Camera>();
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1,
                name = "__VillageSpatialDiagnosticsRenderTexture"
            };
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.cullingMask = ~0;
                camera.fieldOfView = fieldOfView;
                camera.orthographic = orthographic;
                camera.orthographicSize = orthographicSize;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 1000f;
                camera.transform.position = position;
                camera.transform.rotation = lookTarget.HasValue
                    ? Quaternion.LookRotation(lookTarget.Value - position, Vector3.up)
                    : rotation;
                camera.targetTexture = renderTexture;

                renderTexture.Create();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply(false, false);
                WriteImage(ImagesDirectory + "/" + fileName, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static void LogSceneCamera(Transform root)
        {
            var cameras = root.GetComponentsInChildren<Camera>(true);
            Debug.Log("FORMAL_SCENE_CAMERA_COUNT=" + cameras.Length.ToString(CultureInfo.InvariantCulture));
            foreach (var camera in cameras)
            {
                Debug.Log(
                    "FORMAL_SCENE_CAMERA=" + GetPath(camera.transform, root) +
                    ";position=" + FormatVector(camera.transform.position) +
                    ";euler=" + FormatVector(camera.transform.eulerAngles) +
                    ";fov=" + camera.fieldOfView.ToString("F3", CultureInfo.InvariantCulture));
            }
        }

        private static void WriteLines(string relativePath, IEnumerable<string> lines)
        {
            var fullPath = ToFullPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? throw new InvalidOperationException("Output directory is invalid."));
            File.WriteAllLines(fullPath, lines, new UTF8Encoding(false));
        }

        private static void WriteImage(string relativePath, byte[] bytes)
        {
            var fullPath = ToFullPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? throw new InvalidOperationException("Image directory is invalid."));
            File.WriteAllBytes(fullPath, bytes);
        }

        private static string ToFullPath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
        }

        private static Transform FindUniqueRoot(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            Assert(roots.Length == 1, "Formal Village must have exactly one scene root.");
            Assert(roots[0].name == "Village", "Formal scene root must be named Village.");
            return roots[0].transform;
        }

        private static Transform FindSingle(Transform root, string path)
        {
            var target = FindOptional(root, path);
            Assert(target != null, "Missing required transform: " + path);
            return target;
        }

        private static Transform FindOptional(Transform root, string path)
        {
            var direct = root.Find(path);
            if (direct != null)
            {
                return direct;
            }

            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => string.Equals(GetPath(item, root), path, StringComparison.Ordinal));
        }

        private static string GetPath(Transform transform, Transform root)
        {
            var parts = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
                if (current == root)
                {
                    break;
                }
            }

            return string.Join("/", parts.ToArray());
        }

        private static Bounds Encapsulate(IEnumerable<Bounds> bounds)
        {
            using var enumerator = bounds.GetEnumerator();
            Assert(enumerator.MoveNext(), "Cannot calculate bounds without a renderer.");
            var result = enumerator.Current;
            while (enumerator.MoveNext())
            {
                result.Encapsulate(enumerator.Current);
            }

            return result;
        }

        private static string FormatVector(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:F3},{1:F3},{2:F3})", value.x, value.y, value.z);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
