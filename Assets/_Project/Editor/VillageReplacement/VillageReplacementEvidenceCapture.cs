using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementEvidenceCapture
    {
        private const string ScenePath = VillageReplacementSceneInstaller.FormalScenePath;
        private const string EvidenceDirectory = "docs/evidence/phase1-village-scene-replacement";
        private const string ScreenshotDirectory = EvidenceDirectory + "/screenshots";
        private const string SceneViewDirectory = EvidenceDirectory + "/sceneviews";
        private const string ManifestPath = EvidenceDirectory + "/SCREENSHOT_MANIFEST.md";
        private const string SceneViewManifestPath = EvidenceDirectory + "/SCENEVIEW_MANIFEST.md";
        private const string RuntimeEvidencePath = EvidenceDirectory + "/RUNTIME_EVIDENCE.md";
        private const string DirectionalLightPath = "Village/Lighting/Directional Light";
        private const string NightFillLightPath = "Village/Lighting/NightFill";
        private const string BonfireLightPath = "Village/Lighting/NightLights/Bonfire Light";
        private const string LanternLightPath = "Village/Lighting/NightLights/Lantern Light";
        private const string CameraPath = "Village/Camera/VillageCamera";
        private const string RuntimePath = "Village/WorldRuntime";
        private const string ConfigPath = "Assets/_Project/Configs/WorldTimeConfig.asset";
        private const string FullScenePath = "Village/AuthorLayout/Visual/FullScene";
        private static readonly RegionShot[] Regions =
        {
            new RegionShot("market", "Market", new Vector3(20f, 18f, 3f), new Vector3(26f, 1f, 23f)),
            new RegionShot("farm", "Farm", new Vector3(-12f, 20f, -18f), new Vector3(-40f, 1f, -45f)),
            new RegionShot("smithy", "Smithy", new Vector3(23f, 17f, -4f), new Vector3(10f, 1f, -29f)),
            new RegionShot("tavern", "Tavern", new Vector3(19f, 14f, 18f), new Vector3(4f, 1f, -3f)),
            new RegionShot("residences", "Residences", new Vector3(24f, 22f, -48f), new Vector3(59f, 1f, -17f)),
            new RegionShot("woodland", "Woodland", new Vector3(23f, 30f, 10f), new Vector3(-48f, 2f, -14f))
        };

        [MenuItem("Hearthvale/Village Replacement/7.3-7.5 Capture Replacement Evidence")]
        public static void CaptureFromMenu()
        {
            try
            {
                CaptureAll();
                EditorUtility.DisplayDialog(
                    "Hearthvale",
                    "Replacement scene evidence captured. See docs/evidence/phase1-village-scene-replacement/.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_REPLACEMENT_EVIDENCE_CAPTURE_FAILED\n" + exception);
                WriteFailureEvidence(exception);
                EditorUtility.DisplayDialog("Hearthvale", exception.Message, "OK");
            }
        }

        public static void CaptureAll()
        {
            Exception captureFailure = null;
            try
            {
                CaptureCore();
            }
            catch (Exception exception)
            {
                captureFailure = exception;
            }
            finally
            {
                var current = SceneManager.GetSceneByPath(ScenePath);
                if (!current.IsValid() || !current.isLoaded)
                {
                    current = SceneManager.GetActiveScene();
                }

                OpenWorkbenchSceneWithoutSaving(current);
            }

            if (captureFailure != null)
            {
                Debug.LogException(captureFailure);
                Debug.LogError("VILLAGE_REPLACEMENT_EVIDENCE_CAPTURE_FAILED\n" + captureFailure);
                WriteFailureEvidence(captureFailure);
                return;
            }

            Debug.Log("VILLAGE_REPLACEMENT_EVIDENCE_CAPTURE_COMPLETE=" + ToFullPath(EvidenceDirectory));
        }

        private static void CaptureCore()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            Assert(scene.IsValid() && scene.isLoaded, "Formal Village scene did not load additively.");
            var roots = scene.GetRootGameObjects();
            Assert(roots.Length == 1 && roots[0].name == "Village",
                "Formal Village must contain exactly one root named Village.");
            var root = roots[0].transform;
            var fullScene = FindSingle(root, FullScenePath);
            var camera = FindSingle(root, CameraPath).GetComponent<Camera>();
            Assert(camera != null, "VillageCamera is missing a Camera component.");
            var config = AssetDatabase.LoadAssetAtPath<Hearthvale.World.WorldTimeConfig>(ConfigPath);
            Assert(config != null, "WorldTimeConfig is missing from the formal scene configuration.");
            DestroyFormalRuntimeComponents(root);

            Directory.CreateDirectory(ToFullPath(ScreenshotDirectory));
            Directory.CreateDirectory(ToFullPath(SceneViewDirectory));
            var gameRows = new List<string>
            {
                "file\tresolution\tview\tposition\trotation_euler\tfield_of_view\tscene_guid\tcaptured_at\tsha256\tprovenance"
            };
            var sceneRows = new List<string>
            {
                "file\tresolution\tview\tfocus\tcaptured_at\tsha256\tprovenance"
            };

            var renderers = fullScene.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.enabled)
                .ToArray();
            Assert(renderers.Length > 0, "FullScene has no enabled renderers.");
            var bounds = Encapsulate(renderers.Select(renderer => renderer.bounds));
            CaptureGame(
                "village-overview.png",
                "formal-game-camera",
                camera,
                camera.transform.position,
                camera.transform.rotation,
                gameRows);
            CaptureGame(
                "resident-near-ground-temporary.png",
                "temporary-near-ground-camera-not-player-controller",
                camera,
                new Vector3(0.507f, 2.2f, -43.26f),
                Quaternion.Euler(8f, 19.29f, 0f),
                gameRows);

            foreach (var region in Regions)
            {
                CaptureGame(
                    region.FileName + ".png",
                    "oblique-area-camera",
                    camera,
                    region.Position,
                    Quaternion.LookRotation((region.Target - region.Position).normalized, Vector3.up),
                    gameRows);
            }

            var baseline = CapturePresentation(root);
            try
            {
                EnsureStablePreviewState(root, config);
                foreach (var hour in new[] { 0, 6, 8, 12, 18 })
                {
                    ApplyPreviewSample(root, config, hour);
                    CaptureGame(
                        $"time-{hour:00}-00.png",
                        "formal-scene-config-visual-preview",
                        camera,
                        camera.transform.position,
                        camera.transform.rotation,
                        gameRows);
                }
            }
            finally
            {
                baseline.Restore();
            }

            WriteRuntimeEvidence(root, baseline, bounds);
            WriteLines(ManifestPath, gameRows);
            CaptureCollisionSceneView(root, fullScene, bounds, sceneRows);
            CaptureAnchorSceneView(root, fullScene, bounds, sceneRows);
            WriteLines(SceneViewManifestPath, sceneRows);
            DestroyFormalRuntimeComponents(root);
            Assert(!scene.isDirty, "Evidence runtime cleanup did not restore the load-time scene state.");
        }

        private static Scene OpenFormalScene()
        {
            Assert(!EditorApplication.isPlayingOrWillChangePlaymode,
                "Formal scene evidence capture must run in EditMode, not PlayMode.");
            var village = SceneManager.GetSceneByPath(ScenePath);
            if (village.IsValid() && village.isLoaded && !village.isDirty && SceneManager.sceneCount == 1)
            {
                return village;
            }

            for (var index = 0; index < SceneManager.sceneCount; index++)
            {
                var loaded = SceneManager.GetSceneAt(index);
                if (loaded.IsValid() && loaded.isLoaded && loaded.isDirty &&
                    !string.Equals(loaded.path, ScenePath, StringComparison.Ordinal))
                {
                    Debug.LogWarning("EVIDENCE_IGNORED_UNSAVED_NON_FORMAL_SCENE=" + loaded.name);
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Assert(scene.IsValid() && scene.isLoaded, "Saved formal Village scene did not load additively.");
            EditorSceneManager.SetActiveScene(scene);
            return scene;
        }

        private static void DestroyFormalRuntimeComponents(Transform root)
        {
            var runtimeRoot = FindSingle(root, RuntimePath);
            if (runtimeRoot.GetComponent<Hearthvale.World.WorldBootstrap>() == null)
            {
                return;
            }

            var cycle = FindSingle(root, "Village/WorldRuntime/DayNightCycle")
                .GetComponent<Hearthvale.World.DayNightCycle>();
            var debug = FindSingle(root, "Village/DebugCanvas")
                .GetComponent<Hearthvale.Presentation.RuntimeDebugUI>();
            var eventSystem = FindSingle(root, "Village/EventSystem")
                .GetComponent<UnityEngine.EventSystems.EventSystem>();
            Assert(cycle != null && debug != null && eventSystem != null,
                "Formal runtime components are missing before evidence capture.");
            UnityEngine.Object.DestroyImmediate(runtimeRoot.GetComponent<Hearthvale.World.WorldBootstrap>());
            UnityEngine.Object.DestroyImmediate(cycle);
            UnityEngine.Object.DestroyImmediate(debug);
            UnityEngine.Object.DestroyImmediate(eventSystem);
        }

        private static Light FindLight(Transform root, string path)
        {
            var light = FindSingle(root, path).GetComponent<Light>();
            Assert(light != null, "Formal light is missing: " + path);
            return light;
        }

        private static void OpenWorkbenchSceneWithoutSaving(Scene current)
        {
            if (current.IsValid() && current.isLoaded)
            {
                EditorSceneManager.SetActiveScene(current);
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void CaptureCollisionSceneView(
            Transform root,
            Transform fullScene,
            Bounds bounds,
            ICollection<string> rows)
        {
            var cameraObject = new GameObject("__VillageReplacementSceneViewCamera");
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.08f, 0.10f, 0.13f, 1f);
                camera.cullingMask = ~0;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.08f;
                camera.transform.position = new Vector3(bounds.center.x, 150f, bounds.center.z);
                camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                CaptureSceneView(camera, "formal-scene-collider-and-boundary-top-down.png",
                    "full formal scene hierarchy; Scene View Gizmos enabled", rows);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static void CaptureAnchorSceneView(
            Transform root,
            Transform fullScene,
            Bounds bounds,
            ICollection<string> rows)
        {
            var cameraObject = new GameObject("__VillageReplacementAnchorViewCamera");
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.08f, 0.10f, 0.13f, 1f);
                camera.cullingMask = ~0;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.75f;

                camera.transform.position = new Vector3(20f, 35f, -28f);
                camera.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
                CaptureSceneView(camera, "formal-scene-anchors-oblique.png",
                    "17 anchors and area footprints; Scene View Gizmos enabled", rows);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static void CaptureSceneView(Camera camera, string fileName, string focus, ICollection<string> rows)
        {
            const int width = 1600;
            const int height = 1200;
            var outputPath = SceneViewDirectory + "/" + fileName;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            try
            {
                camera.targetTexture = renderTexture;
                renderTexture.Create();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply(false, false);
                var png = texture.EncodeToPNG();
                WriteImage(outputPath, png);
                rows.Add(string.Join("\t", new[]
                {
                    fileName,
                    width + "x" + height,
                    "formal-scene-view",
                    focus,
                    DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture),
                    Hash(png),
                    "actual Unity render from formal Village; not concept art or Demo Scene"
                }));
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void CaptureGame(
            string fileName,
            string view,
            Camera sourceCamera,
            Vector3 position,
            Quaternion rotation,
            ICollection<string> rows)
        {
            const int width = 1920;
            const int height = 1080;
            var cameraObject = new GameObject("__VillageReplacementEvidenceCamera");
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(sourceCamera);
                camera.enabled = false;
                camera.clearFlags = sourceCamera.clearFlags;
                camera.backgroundColor = sourceCamera.backgroundColor;
                camera.cullingMask = sourceCamera.cullingMask;
                camera.transform.position = position;
                camera.transform.rotation = rotation;
                camera.aspect = (float)width / height;
                camera.targetTexture = renderTexture;
                renderTexture.Create();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply(false, false);
                var png = texture.EncodeToPNG();
                WriteImage(ScreenshotDirectory + "/" + fileName, png);
                rows.Add(string.Join("\t", new[]
                {
                    fileName,
                    width + "x" + height,
                    view,
                    Format(position),
                    Format(rotation.eulerAngles),
                    camera.fieldOfView.ToString("F2", CultureInfo.InvariantCulture),
                    VillageReplacementSceneInstaller.FormalSceneGuid,
                    DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture),
                    Hash(png),
                    "actual Unity render from formal Village; not concept art, Demo Scene or old Village"
                }));
            }
            finally
            {
                cameraObject.GetComponent<Camera>().targetTexture = null;
                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static PresentationBaseline CapturePresentation(Transform root)
        {
            var sun = FindSingle(root, DirectionalLightPath).GetComponent<Light>();
            var nightFill = FindSingle(root, NightFillLightPath).GetComponent<Light>();
            var bonfire = FindSingle(root, BonfireLightPath).GetComponent<Light>();
            var lantern = FindSingle(root, LanternLightPath).GetComponent<Light>();
            return new PresentationBaseline(
                sun, nightFill, bonfire, lantern,
                sun.color, sun.intensity, sun.shadowStrength,
                nightFill.enabled, nightFill.type, nightFill.shadows, nightFill.color, nightFill.intensity, nightFill.shadowStrength,
                bonfire.enabled, bonfire.color, bonfire.intensity, bonfire.range, bonfire.shadows, bonfire.shadowStrength,
                lantern.enabled, lantern.color, lantern.intensity, lantern.range, lantern.shadows, lantern.shadowStrength,
                RenderSettings.sun, RenderSettings.ambientMode,
                RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor,
                RenderSettings.reflectionIntensity, RenderSettings.fog);
        }

        private static void ApplyPreviewSample(
            Transform root,
            Hearthvale.World.WorldTimeConfig config,
            int hour)
        {
            var sample = config.EvaluateVisualSample(hour * 60d * 60d);
            var sun = FindSingle(root, DirectionalLightPath).GetComponent<Light>();
            var nightFill = FindSingle(root, NightFillLightPath).GetComponent<Light>();
            sun.color = sample.SunColor;
            sun.intensity = sample.SunIntensity;
            nightFill.enabled = true;
            nightFill.intensity = 0.3f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sample.AmbientSky;
            RenderSettings.ambientEquatorColor = sample.AmbientEquator;
            RenderSettings.ambientGroundColor = sample.AmbientGround;

            foreach (var localLight in new[]
                     {
                         FindSingle(root, BonfireLightPath).GetComponent<Light>(),
                         FindSingle(root, LanternLightPath).GetComponent<Light>()
                     })
            {
                localLight.enabled = sample.LocalLightIntensity > 0.001f;
            }
        }

        private static void EnsureStablePreviewState(Transform root, Hearthvale.World.WorldTimeConfig config)
        {
            var sample = config.EvaluateVisualSample(config.InitialTotalGameSeconds);
            var sun = FindSingle(root, DirectionalLightPath).GetComponent<Light>();
            Assert(
                Quaternion.Angle(sun.transform.localRotation, Quaternion.Euler(sample.SunEuler)) < 0.01f,
                "Formal main light rotation does not match the approved fixed direction; no visual capture was saved.");
        }

        private static void WriteRuntimeEvidence(Transform root, PresentationBaseline baseline, Bounds bounds)
        {
            var sun = baseline.Sun;
            var lines = new[]
            {
                "# Runtime Evidence",
                string.Empty,
                "- Scene: `" + ScenePath + "`; GUID: `" + VillageReplacementSceneInstaller.FormalSceneGuid + "`.",
                "- FullScene renderer bounds: `" + Format(bounds.center) + "` size `" + Format(bounds.size) + "`.",
                "- Main light path: `" + DirectionalLightPath + "`; fixed local rotation: `" + Format(sun.transform.localRotation.eulerAngles) + "`.",
                "- NightFill: enabled=`" + baseline.NightFillEnabled + "`, intensity=`" + baseline.NightFillIntensity.ToString("F2", CultureInfo.InvariantCulture) + "`, shadows=`" + baseline.NightFillShadows + "`.",
                "- Bonfire: enabled=`" + baseline.BonfireEnabled + "`, intensity=`" + baseline.BonfireIntensity.ToString("F2", CultureInfo.InvariantCulture) + "`, range=`" + baseline.BonfireRange.ToString("F2", CultureInfo.InvariantCulture) + "`.",
                "- Lantern: enabled=`" + baseline.LanternEnabled + "`, intensity=`" + baseline.LanternIntensity.ToString("F2", CultureInfo.InvariantCulture) + "`, range=`" + baseline.LanternRange.ToString("F2", CultureInfo.InvariantCulture) + "`.",
                "- The five time captures sample `WorldTimeConfig` on the formal scene after disabling Runtime components in the temporary edit session; they are visual evidence, not authoritative time events or human UI clicks.",
                "- Main light direction is fixed in runtime and configuration; day/night is driven by color, intensity, Trilight ambient and local lights.",
                "- Pause/Resume, 1x/2x/4x, preview UI and scene lifecycle are covered by the target EditMode/PlayMode tests and remain subject to human Game View validation."
            };
            WriteLines(RuntimeEvidencePath, lines);
        }

        private static void WriteLines(string relativePath, IEnumerable<string> lines)
        {
            var fullPath = ToFullPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? throw new InvalidOperationException("Evidence directory is invalid."));
            File.WriteAllLines(fullPath, lines, new UTF8Encoding(false));
        }

        private static void WriteFailureEvidence(Exception exception)
        {
            try
            {
                var path = ToFullPath(EvidenceDirectory + "/logs/evidence-capture-failure.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? throw new InvalidOperationException("Log path is invalid."));
                File.WriteAllText(path, exception.ToString(), new UTF8Encoding(false));
            }
            catch (Exception logFailure)
            {
                Debug.LogException(logFailure);
            }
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

        private static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty);
        }

        private static string Format(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:F3},{1:F3},{2:F3})", value.x, value.y, value.z);
        }

        private static Bounds Encapsulate(IEnumerable<Bounds> source)
        {
            using var enumerator = source.GetEnumerator();
            Assert(enumerator.MoveNext(), "Cannot compute bounds without a renderer.");
            var result = enumerator.Current;
            while (enumerator.MoveNext())
            {
                result.Encapsulate(enumerator.Current);
            }

            return result;
        }

        private static Transform FindSingle(Transform root, string path)
        {
            var transform = VillageReplacementSpatialInstaller.FindOptional(root, path);
            Assert(transform != null, "Missing required transform: " + path);
            return transform;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private readonly struct RegionShot
        {
            public RegionShot(string fileName, string name, Vector3 position, Vector3 target)
            {
                FileName = fileName;
                Name = name;
                Position = position;
                Target = target;
            }

            public string FileName { get; }
            public string Name { get; }
            public Vector3 Position { get; }
            public Vector3 Target { get; }
        }

        private sealed class PresentationBaseline
        {
            public PresentationBaseline(
                Light sun,
                Light nightFill,
                Light bonfire,
                Light lantern,
                Color sunColor,
                float sunIntensity,
                float sunShadowStrength,
                bool nightFillEnabled,
                LightType nightFillType,
                LightShadows nightFillShadows,
                Color nightFillColor,
                float nightFillIntensity,
                float nightFillShadowStrength,
                bool bonfireEnabled,
                Color bonfireColor,
                float bonfireIntensity,
                float bonfireRange,
                LightShadows bonfireShadows,
                float bonfireShadowStrength,
                bool lanternEnabled,
                Color lanternColor,
                float lanternIntensity,
                float lanternRange,
                LightShadows lanternShadows,
                float lanternShadowStrength,
                Light renderSun,
                AmbientMode ambientMode,
                Color ambientSky,
                Color ambientEquator,
                Color ambientGround,
                float reflectionIntensity,
                bool fog)
            {
                Sun = sun;
                NightFill = nightFill;
                Bonfire = bonfire;
                Lantern = lantern;
                SunColor = sunColor;
                SunIntensity = sunIntensity;
                SunShadowStrength = sunShadowStrength;
                NightFillEnabled = nightFillEnabled;
                NightFillType = nightFillType;
                NightFillShadows = nightFillShadows;
                NightFillColor = nightFillColor;
                NightFillIntensity = nightFillIntensity;
                NightFillShadowStrength = nightFillShadowStrength;
                BonfireEnabled = bonfireEnabled;
                BonfireColor = bonfireColor;
                BonfireIntensity = bonfireIntensity;
                BonfireRange = bonfireRange;
                BonfireShadows = bonfireShadows;
                BonfireShadowStrength = bonfireShadowStrength;
                LanternEnabled = lanternEnabled;
                LanternColor = lanternColor;
                LanternIntensity = lanternIntensity;
                LanternRange = lanternRange;
                LanternShadows = lanternShadows;
                LanternShadowStrength = lanternShadowStrength;
                RenderSun = renderSun;
                AmbientMode = ambientMode;
                AmbientSky = ambientSky;
                AmbientEquator = ambientEquator;
                AmbientGround = ambientGround;
                ReflectionIntensity = reflectionIntensity;
                Fog = fog;
            }

            public Light Sun { get; }
            public Light NightFill { get; }
            public Light Bonfire { get; }
            public Light Lantern { get; }
            public Color SunColor { get; }
            public float SunIntensity { get; }
            public float SunShadowStrength { get; }
            public bool NightFillEnabled { get; }
            public LightType NightFillType { get; }
            public LightShadows NightFillShadows { get; }
            public Color NightFillColor { get; }
            public float NightFillIntensity { get; }
            public float NightFillShadowStrength { get; }
            public bool BonfireEnabled { get; }
            public Color BonfireColor { get; }
            public float BonfireIntensity { get; }
            public float BonfireRange { get; }
            public LightShadows BonfireShadows { get; }
            public float BonfireShadowStrength { get; }
            public bool LanternEnabled { get; }
            public Color LanternColor { get; }
            public float LanternIntensity { get; }
            public float LanternRange { get; }
            public LightShadows LanternShadows { get; }
            public float LanternShadowStrength { get; }
            public Light RenderSun { get; }
            public AmbientMode AmbientMode { get; }
            public Color AmbientSky { get; }
            public Color AmbientEquator { get; }
            public Color AmbientGround { get; }
            public float ReflectionIntensity { get; }
            public bool Fog { get; }

            public void Restore()
            {
                Sun.color = SunColor;
                Sun.intensity = SunIntensity;
                Sun.shadowStrength = SunShadowStrength;
                NightFill.enabled = NightFillEnabled;
                NightFill.type = NightFillType;
                NightFill.shadows = NightFillShadows;
                NightFill.color = NightFillColor;
                NightFill.intensity = NightFillIntensity;
                NightFill.shadowStrength = NightFillShadowStrength;
                Bonfire.enabled = BonfireEnabled;
                Bonfire.color = BonfireColor;
                Bonfire.intensity = BonfireIntensity;
                Bonfire.range = BonfireRange;
                Bonfire.shadows = BonfireShadows;
                Bonfire.shadowStrength = BonfireShadowStrength;
                Lantern.enabled = LanternEnabled;
                Lantern.color = LanternColor;
                Lantern.intensity = LanternIntensity;
                Lantern.range = LanternRange;
                Lantern.shadows = LanternShadows;
                Lantern.shadowStrength = LanternShadowStrength;
                RenderSettings.sun = RenderSun;
                RenderSettings.ambientMode = AmbientMode;
                RenderSettings.ambientSkyColor = AmbientSky;
                RenderSettings.ambientEquatorColor = AmbientEquator;
                RenderSettings.ambientGroundColor = AmbientGround;
                RenderSettings.reflectionIntensity = ReflectionIntensity;
                RenderSettings.fog = Fog;
            }
        }
    }
}
