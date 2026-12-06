using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtScreenshotCapture
    {
        private const int Width = 1920;
        private const int Height = 1080;
        private const string ScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string OutputDirectory = "docs/evidence/phase1-village-art-integration";
        private const string ManifestPath = OutputDirectory + "/SCREENSHOT_CAPTURE.tsv";

        [MenuItem("Tools/Hearthvale/Capture Village Screenshots")]
        public static void CaptureAll()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().Length == 1 ? scene.GetRootGameObjects()[0].transform : null;
            if (root == null || root.name != "Village")
            {
                throw new InvalidOperationException("Village scene must contain exactly one root named Village.");
            }

            var mainCamera = root.Find("Camera/VillageCamera")?.GetComponent<Camera>();
            if (mainCamera == null)
            {
                throw new InvalidOperationException("Village/Camera/VillageCamera is missing or has no Camera component.");
            }

            Directory.CreateDirectory(OutputDirectory);
            var rows = new List<string>
            {
                "file\tresolution\tview\tposition\trotation_euler\tfield_of_view\tsha256\tcaptured_at"
            };

            CaptureWithCamera(mainCamera, "village-overview.png", "game-view-camera", rows);
            CaptureArea(scene, mainCamera, "market.png", "oblique-area-camera",
                new Vector3(15f, 16f, -15f), new Vector3(0f, 0.8f, 0f), rows);
            CaptureArea(scene, mainCamera, "farm.png", "oblique-area-camera",
                new Vector3(-11f, 16f, 31f), new Vector3(-24f, 0.8f, 18f), rows);
            CaptureArea(scene, mainCamera, "smithy.png", "oblique-area-camera",
                new Vector3(30f, 16f, 27f), new Vector3(17f, 0.8f, 14f), rows);
            CaptureArea(scene, mainCamera, "tavern.png", "oblique-area-camera",
                new Vector3(-7f, 16f, -28f), new Vector3(-19f, 0.8f, -16f), rows);
            CaptureArea(scene, mainCamera, "residences.png", "oblique-area-camera",
                new Vector3(30f, 15f, -35f), new Vector3(18f, 0.8f, -21f), rows);
            CaptureArea(scene, mainCamera, "woodland-and-roads.png", "oblique-wide-area-camera",
                new Vector3(50f, 42f, -55f), new Vector3(0f, 0.6f, -4f), rows);

            File.WriteAllText(ManifestPath, string.Join("\n", rows) + "\n", new UTF8Encoding(false));
            Debug.Log($"Village screenshots captured: 7 files under {OutputDirectory}");
        }

        private static void CaptureArea(
            Scene scene,
            Camera sourceCamera,
            string fileName,
            string view,
            Vector3 position,
            Vector3 target,
            ICollection<string> rows)
        {
            var cameraObject = new GameObject("__VillageArtScreenshotCamera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(sourceCamera);
                camera.transform.position = position;
                camera.transform.rotation = Quaternion.LookRotation((target - position).normalized, Vector3.up);
                camera.aspect = (float)Width / Height;
                camera.fieldOfView = 45f;
                CaptureWithCamera(camera, fileName, view, rows);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static void CaptureWithCamera(Camera camera, string fileName, string view, ICollection<string> rows)
        {
            var outputPath = Path.Combine(OutputDirectory, fileName);
            var previousTargetTexture = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply(false, false);
                var png = texture.EncodeToPNG();
                File.WriteAllBytes(outputPath, png);

                using (var sha = SHA256.Create())
                {
                    var hash = BitConverter.ToString(sha.ComputeHash(png)).Replace("-", string.Empty);
                    rows.Add(string.Join("\t", new[]
                    {
                        fileName,
                        Width + "x" + Height,
                        view,
                        Format(camera.transform.position),
                        Format(camera.transform.eulerAngles),
                        camera.fieldOfView.ToString("F1", CultureInfo.InvariantCulture),
                        hash,
                        DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)
                    }));
                }
            }
            finally
            {
                camera.targetTexture = previousTargetTexture;
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static string Format(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:F3},{1:F3},{2:F3})", value.x, value.y, value.z);
        }
    }
}