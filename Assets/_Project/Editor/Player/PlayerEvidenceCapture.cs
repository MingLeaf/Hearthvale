using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Hearthvale.Presentation.CameraSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.Player
{
    public static class PlayerEvidenceCapture
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const string ScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string EvidenceDirectory = "docs/evidence/phase1-player-controller";
        private const string ScreenshotDirectory = EvidenceDirectory + "/screenshots";
        private const string ManifestPath = EvidenceDirectory + "/PLAYER_SCREENSHOT_MANIFEST.tsv";
        private const string PlayerPath = "Village/Player";
        private const string PlayerVisualPath = "Village/Player/Visual";
        private const string CameraPath = "Village/Camera/VillageCamera";

        [MenuItem("Tools/Hearthvale/Capture Player Visual Evidence")]
        public static void CaptureFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != "Village")
            {
                throw new InvalidOperationException("Formal Village must contain exactly one Village root.");
            }

            var root = roots[0].transform;
            var player = Find(root, PlayerPath);
            var visual = Find(root, PlayerVisualPath);
            var sourceCamera = Find(root, CameraPath)?.GetComponent<Camera>();
            if (player == null || visual == null || sourceCamera == null)
            {
                throw new InvalidOperationException("Player, Visual, or VillageCamera is missing.");
            }

            var animator = visual.GetComponentInChildren<Animator>(true);
            var renderer = visual.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (animator == null || renderer == null)
            {
                throw new InvalidOperationException("Player Animator or SkinnedMeshRenderer is missing.");
            }

            Directory.CreateDirectory(ToFullPath(ScreenshotDirectory));
            var rows = new List<string>
            {
                "file\tresolution\tstate\tanimator_speed\tbounds_center\tbounds_size\tcamera_position\tcamera_rotation_euler\tcamera_fov\tsha256\tprovenance"
            };

            var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(PlayerVillageInstaller.IdleClipPath);
            var walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(PlayerVillageInstaller.WalkClipPath);
            var runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(PlayerVillageInstaller.RunClipPath);
            if (idleClip == null || walkClip == null || runClip == null)
            {
                throw new InvalidOperationException("One or more project-owned locomotion clips are missing.");
            }

            animator.enabled = false;
            renderer.updateWhenOffscreen = true;
            renderer.forceMatrixRecalculationPerRender = true;
            AnimationMode.StartAnimationMode();
            var cameraConfig = AssetDatabase.LoadAssetAtPath<CameraSystemConfig>("Assets/_Project/Configs/CameraSystemConfig.asset");
            if (cameraConfig == null)
            {
                throw new InvalidOperationException("CameraSystemConfig is missing.");
            }

            var followPosition = player.position + cameraConfig.ResidentWorldOffset;
            var followRotation = cameraConfig.ResidentRotation;
            AnimationMode.SampleAnimationClip(animator.gameObject, idleClip, 0.5f);
            Capture(renderer, animator, sourceCamera, followPosition, followRotation,
                "player-idle-follow.png", "Idle", 0f, "automated sampled render of formal Player Idle clip; gameplay movement still requires manual Play Mode acceptance", rows);

            AnimationMode.SampleAnimationClip(animator.gameObject, walkClip, 0.45f);
            Capture(renderer, animator, sourceCamera, followPosition, followRotation,
                "player-walk-state.png", "Walk", 2.1f, "automated sampled render of formal Player Walk clip; not runtime input evidence", rows);

            AnimationMode.SampleAnimationClip(animator.gameObject, runClip, 0.30f);
            Capture(renderer, animator, sourceCamera, followPosition, followRotation,
                "player-run-state.png", "Run", 4.8f, "automated sampled render of formal Player Run clip; not runtime input evidence", rows);

            AnimationMode.SampleAnimationClip(animator.gameObject, idleClip, 0.5f);
            var frontPosition = player.position + player.forward * 3.2f + Vector3.up * 1.35f;
            var frontTarget = player.position + Vector3.up * 0.9f;
            Capture(renderer, animator, sourceCamera, frontPosition,
                Quaternion.LookRotation((frontTarget - frontPosition).normalized, Vector3.up),
                "player-front-footing.png", "Idle front/footing diagnostic", 0f, "automated sampled Idle render of formal Player for facing and footing inspection", rows);

            AnimationMode.StopAnimationMode();
            animator.enabled = true;
            animator.Rebind();
            File.WriteAllText(ToFullPath(ManifestPath), string.Join("\n", rows) + "\n", new UTF8Encoding(false));
            if (scene.IsValid() && scene.isLoaded)
            {
                var current = scene;
                if (SceneManager.sceneCount == 1)
                {
                    var workbench = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    SceneManager.SetActiveScene(workbench);
                }

                EditorSceneManager.CloseScene(current, true);
            }

            Debug.Log("PLAYER_EVIDENCE_CAPTURE_COMPLETE=" + ToFullPath(ScreenshotDirectory));
        }

        private static void Capture(
            Renderer renderer,
            Animator animator,
            Camera sourceCamera,
            Vector3 position,
            Quaternion rotation,
            string fileName,
            string state,
            float speed,
            string provenance,
            ICollection<string> rows)
        {
            var cameraObject = new GameObject("__PlayerEvidenceCamera");
            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(sourceCamera);
                camera.enabled = false;
                camera.clearFlags = sourceCamera.clearFlags;
                camera.backgroundColor = sourceCamera.backgroundColor;
                camera.cullingMask = sourceCamera.cullingMask;
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.aspect = (float)Width / Height;
                camera.fieldOfView = sourceCamera.fieldOfView;
                camera.targetTexture = renderTexture;
                renderTexture.Create();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply(false, false);
                var png = texture.EncodeToPNG();
                var outputPath = ToFullPath(ScreenshotDirectory + "/" + fileName);
                File.WriteAllBytes(outputPath, png);
                var bounds = renderer.bounds;
                rows.Add(string.Join("\t", new[]
                {
                    fileName,
                    Width + "x" + Height,
                    state,
                    speed.ToString("F2", CultureInfo.InvariantCulture),
                    Format(bounds.center),
                    Format(bounds.size),
                    Format(camera.transform.position),
                    Format(camera.transform.eulerAngles),
                    camera.fieldOfView.ToString("F2", CultureInfo.InvariantCulture),
                    Sha256(png),
                    provenance
                }));
                Debug.Log($"Captured {fileName}; animator speed={animator.GetFloat("Speed"):F2}; bounds={Format(bounds.size)}");
            }
            finally
            {
                if (cameraObject != null)
                {
                    var camera = cameraObject.GetComponent<Camera>();
                    if (camera != null)
                    {
                        camera.targetTexture = null;
                    }
                }

                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static Transform Find(Transform root, string path)
        {
            var parts = path.Split('/');
            if (parts.Length == 0 || root.name != parts[0])
            {
                return null;
            }

            var current = root;
            for (var index = 1; index < parts.Length && current != null; index++)
            {
                current = current.Find(parts[index]);
            }

            return current;
        }

        private static string ToFullPath(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath.Replace('/', Path.DirectorySeparatorChar)));
        }

        private static string Format(Vector3 value)
        {
            return FormattableString.Invariant($"{value.x:F4},{value.y:F4},{value.z:F4}");
        }

        private static string Sha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty);
            }
        }
    }
}