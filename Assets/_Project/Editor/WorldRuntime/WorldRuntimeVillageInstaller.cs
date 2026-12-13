using System;
using Hearthvale.Editor.VillageReplacement;
using Hearthvale.Presentation;
using Hearthvale.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hearthvale.Editor.WorldRuntime
{
    public static class WorldRuntimeVillageInstaller
    {
        public const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string WorldTimeConfigPath = "Assets/_Project/Configs/WorldTimeConfig.asset";
        public const string InstallMenuPath = "Tools/Hearthvale/Install World Runtime in Village";

        private const string VillageRootName = "Village";
        private const string WorldRuntimePath = "Village/WorldRuntime";
        private const string DayNightCyclePath = "Village/WorldRuntime/DayNightCycle";
        private const string DebugCanvasPath = "Village/DebugCanvas";
        private const string EventSystemPath = "Village/EventSystem";
        private const string DirectionalLightPath = "Village/Lighting/Directional Light";
        private const string NightFillPath = "Village/Lighting/NightFill";
        private const string BonfireLightPath = "Village/Lighting/NightLights/Bonfire Light";
        private const string LanternLightPath = "Village/Lighting/NightLights/Lantern Light";
        private const string BonfireSocketPath = "Village/Lighting/NightSockets/Bonfire";
        private const string LanternSocketPath = "Village/Lighting/NightSockets/Lantern";
        private const string BonfireAnchorPath = "Village/Landmarks/Market/Art/HV_Market_Bonfire";
        private const string LanternAnchorPath = "Village/Landmarks/Tavern/Art/HV_Tavern_Lantern";
        private const string ReplacementBonfireAnchorPath = "Village/Landmarks/Market/Anchors/MarketBonfire";
        private const string ReplacementLanternAnchorPath = "Village/Landmarks/Tavern/Anchors/TavernTable01";

        [MenuItem(InstallMenuPath)]
        public static void InstallFromMenu()
        {
            InstallVillageRuntime();
            EditorUtility.DisplayDialog(
                "Hearthvale World Runtime",
                $"World Runtime installed in {VillageScenePath}.",
                "OK");
        }

        public static void InstallVillageRuntime()
        {
            NormalizeTmpSettings();

            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Could not open Village scene '{VillageScenePath}'.");
            }

            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != VillageRootName)
            {
                throw new InvalidOperationException(
                    $"Village scene must contain exactly one root object named '{VillageRootName}'; actual={DescribeRoots(roots)}.");
            }

            var villageRoot = roots[0];
            var config = EnsureWorldTimeConfig();
            var worldRuntime = EnsureGameObject(villageRoot.transform, "WorldRuntime");
            var bootstrap = EnsureSingleComponent<WorldBootstrap>(worldRuntime);
            var dayNightObject = EnsureGameObject(worldRuntime.transform, "DayNightCycle");
            var dayNightCycle = EnsureSingleComponent<DayNightCycle>(dayNightObject);

            var directionalLightTransform = FindRequiredTransform(villageRoot.transform, DirectionalLightPath);
            var directionalLight = directionalLightTransform.GetComponent<Light>();
            if (directionalLight == null)
            {
                throw new InvalidOperationException($"'{DirectionalLightPath}' must have a Light component.");
            }

            var nightFillLight = EnsureNightFillLight(villageRoot);
            var localLights = EnsureNightLocalLights(villageRoot);
            var debugCanvas = EnsureDebugCanvas(villageRoot);
            var runtimeDebugUi = EnsureSingleComponent<RuntimeDebugUI>(debugCanvas);
            var uiReferences = EnsureRuntimeDebugUiHierarchy(debugCanvas.transform);
            EnsureEventSystem(villageRoot);

            SetObjectReference(dayNightCycle, "directionalLight", directionalLight);
            SetObjectReference(dayNightCycle, "nightFillLight", nightFillLight);
            SetObjectReferences(dayNightCycle, "localLights", localLights);
            SetObjectReference(bootstrap, "worldTimeConfig", config);
            SetObjectReference(bootstrap, "dayNightCycle", dayNightCycle);
            SetObjectReference(bootstrap, "runtimeDebugView", runtimeDebugUi);

            SetObjectReference(runtimeDebugUi, "authoritativeStatusText", uiReferences.AuthoritativeStatusText);
            SetObjectReference(runtimeDebugUi, "previewStatusText", uiReferences.PreviewStatusText);
            SetObjectReference(runtimeDebugUi, "pauseResumeButton", uiReferences.PauseResumeButton);
            SetObjectReference(runtimeDebugUi, "pauseResumeLabel", uiReferences.PauseResumeLabel);
            SetObjectReference(runtimeDebugUi, "speedOneButton", uiReferences.SpeedOneButton);
            SetObjectReference(runtimeDebugUi, "speedTwoButton", uiReferences.SpeedTwoButton);
            SetObjectReference(runtimeDebugUi, "speedFourButton", uiReferences.SpeedFourButton);
            SetObjectReference(runtimeDebugUi, "speedTenButton", uiReferences.SpeedTenButton);
            SetObjectReference(runtimeDebugUi, "previewMidnightButton", uiReferences.PreviewMidnightButton);
            SetObjectReference(runtimeDebugUi, "previewDawnButton", uiReferences.PreviewDawnButton);
            SetObjectReference(runtimeDebugUi, "previewNoonButton", uiReferences.PreviewNoonButton);
            SetObjectReference(runtimeDebugUi, "previewDuskButton", uiReferences.PreviewDuskButton);
            SetObjectReference(runtimeDebugUi, "exitPreviewButton", uiReferences.ExitPreviewButton);

            ApplyEditModeBaseline(config, directionalLight);

            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(dayNightCycle);
            EditorUtility.SetDirty(runtimeDebugUi);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, VillageScenePath, false))
            {
                throw new InvalidOperationException($"Failed to save Village scene '{VillageScenePath}'.");
            }

            AssetDatabase.Refresh();
            Debug.Log($"[WorldRuntimeVillageInstaller] Installed World Runtime into '{VillageScenePath}'.");
        }

        private static void ApplyEditModeBaseline(WorldTimeConfig config, Light directionalLight)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (directionalLight == null)
            {
                throw new ArgumentNullException(nameof(directionalLight));
            }

            var initialSample = config.EvaluateVisualSample(config.InitialTotalGameSeconds);
            directionalLight.transform.localRotation = Quaternion.Euler(initialSample.SunEuler);
            directionalLight.color = initialSample.SunColor;
            directionalLight.intensity = initialSample.SunIntensity;

            RenderSettings.sun = directionalLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = initialSample.AmbientSky;
            RenderSettings.ambientEquatorColor = initialSample.AmbientEquator;
            RenderSettings.ambientGroundColor = initialSample.AmbientGround;
            RenderSettings.fog = false;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = initialSample.AmbientSky;
            RenderSettings.fogDensity = 0.001f;
        }

        private static WorldTimeConfig EnsureWorldTimeConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<WorldTimeConfig>(WorldTimeConfigPath);
            if (config != null)
            {
                return config;
            }

            var directory = System.IO.Path.GetDirectoryName(WorldTimeConfigPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException($"Could not determine config directory for '{WorldTimeConfigPath}'.");
            }

            EnsureAssetFolder(directory);
            config = ScriptableObject.CreateInstance<WorldTimeConfig>();
            config.ResetToDefaults();
            AssetDatabase.CreateAsset(config, WorldTimeConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static GameObject EnsureDebugCanvas(GameObject villageRoot)
        {
            var existing = FindOptional(villageRoot.transform, DebugCanvasPath);
            if (existing != null)
            {
                EnsureComponent<RectTransform>(existing.gameObject);
                EnsureComponent<Canvas>(existing.gameObject);
                EnsureComponent<CanvasScaler>(existing.gameObject);
                EnsureComponent<GraphicRaycaster>(existing.gameObject);
                return existing.gameObject;
            }

            var canvasObject = new GameObject(
                "DebugCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(villageRoot.transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject;
        }

        private static Light[] EnsureNightLocalLights(GameObject villageRoot)
        {
            var lightingRoot = FindRequiredTransform(villageRoot.transform, "Village/Lighting");
            var nightLightsRoot = EnsureGameObject(lightingRoot, "NightLights");
            var nightSocketsRoot = EnsureGameObject(lightingRoot, "NightSockets");
            var replacementScene = FindOptional(villageRoot.transform, "Village/AuthorLayout/Visual/FullScene") != null;
            var bonfireFromNightSocket = TryResolveNightSocketPosition(
                villageRoot.transform,
                replacementScene,
                true,
                out var bonfirePosition,
                out var bonfireFailure);
            var lanternFromNightSocket = TryResolveNightSocketPosition(
                villageRoot.transform,
                replacementScene,
                false,
                out var lanternPosition,
                out var lanternFailure);
            if (!bonfireFromNightSocket)
            {
                throw new InvalidOperationException(bonfireFailure);
            }

            if (!lanternFromNightSocket)
            {
                throw new InvalidOperationException(lanternFailure);
            }

            EnsureNightSocket(nightSocketsRoot.transform, "Bonfire", bonfirePosition);
            EnsureNightSocket(nightSocketsRoot.transform, "Lantern", lanternPosition);

            var bonfireLight = EnsurePointLight(
                nightLightsRoot.transform,
                "Bonfire Light",
                bonfirePosition,
                new Color(1f, 0.38f, 0.12f),
                1.8f,
                12f);
            var lanternLight = EnsurePointLight(
                nightLightsRoot.transform,
                "Lantern Light",
                lanternPosition,
                new Color(1f, 0.72f, 0.36f),
                1.2f,
                8f);

            ValidateApprovedLocalLightPath(nightLightsRoot.transform, bonfireLight, BonfireLightPath);
            ValidateApprovedLocalLightPath(nightLightsRoot.transform, lanternLight, LanternLightPath);
            ValidateNightSocketPath(villageRoot.transform, BonfireSocketPath, bonfirePosition);
            ValidateNightSocketPath(villageRoot.transform, LanternSocketPath, lanternPosition);
            return new[] { bonfireLight, lanternLight };
        }

        private static void ValidateNightSocketPath(Transform root, string expectedPath, Vector3 expectedPosition)
        {
            var socket = FindRequiredTransform(root, expectedPath);
            if (socket.GetComponents<Component>().Length != 1)
            {
                throw new InvalidOperationException(
                    $"NightSocket '{expectedPath}' must contain only its Transform.");
            }

            if ((socket.position - expectedPosition).sqrMagnitude > 0.000001f)
            {
                throw new InvalidOperationException(
                    $"NightSocket '{expectedPath}' does not match its approved light position.");
            }
        }

        public static void EnsureNightSocket(Transform parent, string name, Vector3 position)
        {
            var existing = parent.Find(name);
            if (existing == null)
            {
                existing = new GameObject(name).transform;
                existing.SetParent(parent, false);
                existing.position = position;
                EditorUtility.SetDirty(existing);
                return;
            }

            if (existing.GetComponents<Component>().Length != 1)
            {
                throw new InvalidOperationException(
                    $"NightSocket '{GetPath(existing)}' must contain only its Transform.");
            }

            if ((existing.position - position).sqrMagnitude > 0.000001f)
            {
                existing.position = position;
                EditorUtility.SetDirty(existing);
            }
        }

        private static Transform FindAnchor(
            Transform root,
            bool replacementScene,
            string legacyPath,
            string replacementPath)
        {
            // Replacement scenes use semantic anchors even when approved decorative
            // prefabs occupy the legacy HV_* visual paths. Those paths are not anchors.
            var requiredPath = replacementScene ? replacementPath : legacyPath;
            return FindRequiredTransform(root, requiredPath);
        }

        public static bool TryResolveNightSocketPosition(
            Transform root,
            bool replacementScene,
            bool bonfire,
            out Vector3 position,
            out string failure)
        {
            try
            {
                var anchor = FindAnchor(
                    root,
                    replacementScene,
                    bonfire ? BonfireAnchorPath : LanternAnchorPath,
                    bonfire ? ReplacementBonfireAnchorPath : ReplacementLanternAnchorPath);
                position = replacementScene && !bonfire
                    ? VillageReplacementSpatialInstaller.TavernLanternLightWorldPosition
                    : anchor.position + Vector3.up * (bonfire ? 1.4f : 2.4f);
                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                position = default;
                failure = exception.Message;
                return false;
            }
        }

        private static Light EnsureNightFillLight(GameObject villageRoot)
        {
            var lightingRoot = FindRequiredTransform(villageRoot.transform, "Village/Lighting");
            var existing = FindOptional(lightingRoot, "NightFill") ??
                FindOptional(lightingRoot, "NightLights/Directional Light ");
            if (existing == null)
            {
                var legacy = FindLegacyNightFillObject(lightingRoot);
                existing = legacy == null ? null : legacy.transform;
            }

            var created = existing == null;
            if (created)
            {
                existing = new GameObject("NightFill").transform;
                existing.SetParent(lightingRoot, false);
                existing.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            if (!string.Equals(existing.name, "NightFill", StringComparison.Ordinal))
            {
                existing.name = "NightFill";
            }

            if (existing.transform.parent != lightingRoot)
            {
                existing.transform.SetParent(lightingRoot, false);
            }

            var lights = existing.GetComponents<Light>();
            if (lights.Length > 1)
            {
                throw new InvalidOperationException(
                    $"Object '{GetPath(existing.transform)}' has multiple Light components.");
            }

            var light = lights.Length == 1 ? lights[0] : existing.gameObject.AddComponent<Light>();
            if (created || lights.Length == 0)
            {
                light.type = LightType.Directional;
                light.color = new Color(0.5679245f, 0.5943169f, 0.8113208f, 1f);
            }

            light.enabled = true;
            light.type = LightType.Directional;
            light.intensity = 0.3f;
            light.shadows = LightShadows.None;
            light.shadowStrength = 0f;
            EditorUtility.SetDirty(light);

            var actualPath = GetPath(light.transform);
            if (!string.Equals(actualPath, NightFillPath, StringComparison.Ordinal) ||
                light.transform.parent != lightingRoot)
            {
                throw new InvalidOperationException(
                    $"NightFill must be created at '{NightFillPath}'; actual='{actualPath}'.");
            }

            return light;
        }

        private static GameObject FindLegacyNightFillObject(Transform lightingRoot)
        {
            var nightLightsRoot = lightingRoot.Find("NightLights");
            if (nightLightsRoot == null)
            {
                return null;
            }

            foreach (var candidate in nightLightsRoot.GetComponentsInChildren<Transform>(true))
            {
                var candidateLight = candidate.GetComponent<Light>();
                if (candidateLight != null &&
                    candidateLight.type == LightType.Directional &&
                    string.Equals(candidate.name.Trim(), "Directional Light", StringComparison.Ordinal))
                {
                    return candidate.gameObject;
                }
            }

            return null;
        }

        private static Light EnsurePointLight(
            Transform parent,
            string name,
            Vector3 worldPosition,
            Color color,
            float intensity,
            float range)
        {
            var existing = parent.Find(name);
            var created = existing == null;
            GameObject lightObject;
            if (existing == null)
            {
                lightObject = new GameObject(name);
                lightObject.transform.SetParent(parent, false);
            }
            else
            {
                lightObject = existing.gameObject;
            }

            var lights = lightObject.GetComponents<Light>();
            if (lights.Length > 1)
            {
                throw new InvalidOperationException(
                    $"Object '{GetPath(lightObject.transform)}' has multiple Light components.");
            }

            var addedLight = lights.Length == 0;
            var light = addedLight ? lightObject.AddComponent<Light>() : lights[0];
            if (created || addedLight)
            {
                lightObject.transform.position = worldPosition;
                light.type = LightType.Point;
                light.color = color;
                light.intensity = intensity;
                light.range = range;
                light.shadows = LightShadows.None;
                light.shadowStrength = 0f;
                light.enabled = false;
            }
            else if (light.type != LightType.Point)
            {
                throw new InvalidOperationException(
                    $"Approved local light '{GetPath(light.transform)}' must remain a Point Light.");
            }

            if (!created && !addedLight &&
                (lightObject.transform.position - worldPosition).sqrMagnitude > 0.000001f)
            {
                lightObject.transform.position = worldPosition;
                EditorUtility.SetDirty(lightObject);
            }

            EditorUtility.SetDirty(light);
            return light;
        }

        private static void ValidateApprovedLocalLightPath(Transform nightLightsRoot, Light light, string expectedPath)
        {
            var actualPath = GetPath(light.transform);
            if (!string.Equals(actualPath, expectedPath, StringComparison.Ordinal) ||
                light.transform.parent != nightLightsRoot)
            {
                throw new InvalidOperationException(
                    $"Local light must be created at '{expectedPath}'; actual='{actualPath}'.");
            }
        }

        private static UiReferences EnsureRuntimeDebugUiHierarchy(Transform debugCanvasTransform)
        {
            var panel = EnsureRectObject(debugCanvasTransform, "RuntimePanel", typeof(Image));
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(24f, -24f);
            panelRect.sizeDelta = new Vector2(548f, 318f);
            var panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(0.055f, 0.07f, 0.095f, 0.9f);
            panelImage.raycastTarget = true;

            var authoritative = EnsureText(panel.transform, "AuthoritativeStatus", new Vector2(18f, -16f), new Vector2(384f, 34f), 20f);
            var preview = EnsureText(panel.transform, "PreviewStatus", new Vector2(18f, -54f), new Vector2(384f, 28f), 17f);
            preview.color = new Color(0.72f, 0.84f, 0.98f, 1f);

            var pause = EnsureButton(panel.transform, "PauseResumeButton", "Pause", new Vector2(18f, -94f), new Vector2(384f, 36f));
            var speedOne = EnsureButton(panel.transform, "Speed1xButton", "1x", new Vector2(18f, -140f), new Vector2(87f, 38f));
            var speedTwo = EnsureButton(panel.transform, "Speed2xButton", "2x", new Vector2(117f, -140f), new Vector2(87f, 38f));
            var speedFour = EnsureButton(panel.transform, "Speed4xButton", "4x", new Vector2(216f, -140f), new Vector2(87f, 38f));
            var speedTen = EnsureButton(panel.transform, "Speed10xButton", "10x", new Vector2(315f, -140f), new Vector2(87f, 38f));
            var midnight = EnsureButton(panel.transform, "PreviewMidnightButton", "00:00", new Vector2(18f, -190f), new Vector2(87f, 38f));
            var dawn = EnsureButton(panel.transform, "PreviewDawnButton", "06:00", new Vector2(117f, -190f), new Vector2(87f, 38f));
            var noon = EnsureButton(panel.transform, "PreviewNoonButton", "12:00", new Vector2(216f, -190f), new Vector2(87f, 38f));
            var dusk = EnsureButton(panel.transform, "PreviewDuskButton", "18:00", new Vector2(315f, -190f), new Vector2(87f, 38f));
            var exitPreview = EnsureButton(panel.transform, "ExitPreviewButton", "Exit Preview", new Vector2(18f, -240f), new Vector2(384f, 38f));

            return new UiReferences
            {
                AuthoritativeStatusText = authoritative,
                PreviewStatusText = preview,
                PauseResumeButton = pause.GetComponent<Button>(),
                PauseResumeLabel = pause.transform.Find("Label")?.GetComponent<TMP_Text>(),
                SpeedOneButton = speedOne.GetComponent<Button>(),
                SpeedTwoButton = speedTwo.GetComponent<Button>(),
                SpeedFourButton = speedFour.GetComponent<Button>(),
                SpeedTenButton = speedTen.GetComponent<Button>(),
                PreviewMidnightButton = midnight.GetComponent<Button>(),
                PreviewDawnButton = dawn.GetComponent<Button>(),
                PreviewNoonButton = noon.GetComponent<Button>(),
                PreviewDuskButton = dusk.GetComponent<Button>(),
                ExitPreviewButton = exitPreview.GetComponent<Button>()
            };
        }

        private static void EnsureEventSystem(GameObject villageRoot)
        {
            var existing = FindOptional(villageRoot.transform, EventSystemPath);
            GameObject eventSystemObject;
            if (existing == null)
            {
                eventSystemObject = new GameObject(
                    "EventSystem",
                    typeof(EventSystem),
                    typeof(InputSystemUIInputModule));
                eventSystemObject.transform.SetParent(villageRoot.transform, false);
            }
            else
            {
                eventSystemObject = existing.gameObject;
                EnsureSingleComponent<EventSystem>(eventSystemObject);
                EnsureSingleComponent<InputSystemUIInputModule>(eventSystemObject);
            }

            var module = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null)
            {
                module.AssignDefaultActions();
            }

            EditorUtility.SetDirty(module);
        }

        private static GameObject EnsureGameObject(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var created = new GameObject(name);
            created.transform.SetParent(parent, false);
            return created;
        }

        private static GameObject EnsureRectObject(Transform parent, string name, params Type[] componentTypes)
        {
            var existing = parent.Find(name);
            if (existing == null)
            {
                var created = new GameObject(name, typeof(RectTransform));
                created.transform.SetParent(parent, false);
                existing = created.transform;
            }

            EnsureComponent<RectTransform>(existing.gameObject);
            for (var index = 0; index < componentTypes.Length; index++)
            {
                EnsureComponent(existing.gameObject, componentTypes[index]);
            }

            return existing.gameObject;
        }

        private static TMP_Text EnsureText(
            Transform parent,
            string name,
            Vector2 anchoredPosition,
            Vector2 size,
            float fontSize)
        {
            var textObject = EnsureRectObject(parent, name, typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = new Color(0.96f, 0.95f, 0.9f, 1f);
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            return text;
        }

        private static GameObject EnsureButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            var buttonObject = EnsureRectObject(parent, name, typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.18f, 0.28f, 0.37f, 1f);
            image.raycastTarget = true;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            var labelText = EnsureText(buttonObject.transform, "Label", Vector2.zero, size, 16f);
            var labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = Vector2.zero;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.raycastTarget = false;
            labelText.text = label;
            return buttonObject;
        }

        private static Transform FindRequiredTransform(Transform root, string path)
        {
            var found = FindOptional(root, path);
            if (found == null)
            {
                throw new InvalidOperationException($"Required scene object '{path}' is missing.");
            }

            return found;
        }

        private static Transform FindOptional(Transform root, string path)
        {
            var relative = path.StartsWith(VillageRootName + "/", StringComparison.Ordinal)
                ? path.Substring(VillageRootName.Length + 1)
                : path;
            return root.Find(relative);
        }

        private static T EnsureSingleComponent<T>(GameObject target) where T : Component
        {
            var components = target.GetComponents<T>();
            if (components.Length > 1)
            {
                throw new InvalidOperationException(
                    $"Object '{GetPath(target.transform)}' has multiple {typeof(T).Name} components.");
            }

            if (components.Length == 1)
            {
                return components[0];
            }

            return target.AddComponent<T>();
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            return target.GetComponent<T>() ?? target.AddComponent<T>();
        }

        private static Component EnsureComponent(GameObject target, Type componentType)
        {
            return target.GetComponent(componentType) ?? target.AddComponent(componentType);
        }

        private static void SetObjectReference(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (value == null)
            {
                throw new ArgumentNullException(nameof(value), $"Cannot assign null to '{fieldName}' on {target.GetType().Name}.");
            }

            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(fieldName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    $"Serialized field '{fieldName}' was not found on {target.GetType().Name}.");
            }

            property.objectReferenceValue = value;
            if (serializedObject.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(target);
            }
        }

        private static void SetObjectReferences(
            UnityEngine.Object target,
            string fieldName,
            UnityEngine.Object[] values)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (values == null)
            {
                throw new ArgumentNullException(nameof(values),
                    $"Cannot assign null to '{fieldName}' on {target.GetType().Name}.");
            }

            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(fieldName);
            if (property == null || !property.isArray)
            {
                throw new InvalidOperationException(
                    $"Serialized array field '{fieldName}' was not found on {target.GetType().Name}.");
            }

            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
            {
                var value = values[index];
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(values),
                        $"Cannot assign a null element to '{fieldName}' on {target.GetType().Name}.");
                }

                property.GetArrayElementAtIndex(index).objectReferenceValue = value;
            }

            if (serializedObject.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(target);
            }
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            var segments = assetFolder.Split('/');
            var current = segments[0];
            for (var index = 1; index < segments.Length; index++)
            {
                var next = current + "/" + segments[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, segments[index]);
                }

                current = next;
            }
        }

        private static void NormalizeTmpSettings()
        {
            const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath);
            if (settings == null)
            {
                throw new InvalidOperationException(
                    $"Minimal TextMeshPro settings are missing at '{settingsPath}'. Import the audited Essential Resources subset first.");
            }

            var serializedObject = new SerializedObject(settings);
            var spriteProperty = serializedObject.FindProperty("m_defaultSpriteAsset");
            var emojiProperty = serializedObject.FindProperty("m_enableEmojiSupport");
            if (spriteProperty == null || emojiProperty == null)
            {
                throw new InvalidOperationException("TMP Settings does not expose the expected sprite/emoji fields.");
            }

            spriteProperty.objectReferenceValue = null;
            emojiProperty.boolValue = false;
            if (serializedObject.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        private static string DescribeRoots(GameObject[] roots)
        {
            if (roots == null)
            {
                return "<null>";
            }

            var names = new string[roots.Length];
            for (var index = 0; index < roots.Length; index++)
            {
                names[index] = roots[index] == null ? "<null>" : roots[index].name;
            }

            return string.Join(", ", names);
        }

        private static string GetPath(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }

        private sealed class UiReferences
        {
            public TMP_Text AuthoritativeStatusText { get; set; }
            public TMP_Text PreviewStatusText { get; set; }
            public Button PauseResumeButton { get; set; }
            public TMP_Text PauseResumeLabel { get; set; }
            public Button SpeedOneButton { get; set; }
            public Button SpeedTwoButton { get; set; }
            public Button SpeedFourButton { get; set; }
            public Button SpeedTenButton { get; set; }
            public Button PreviewMidnightButton { get; set; }
            public Button PreviewDawnButton { get; set; }
            public Button PreviewNoonButton { get; set; }
            public Button PreviewDuskButton { get; set; }
            public Button ExitPreviewButton { get; set; }
        }
    }
}
