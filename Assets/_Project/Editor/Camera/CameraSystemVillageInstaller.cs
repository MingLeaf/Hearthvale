using System;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hearthvale.Editor.CameraSystem
{
    public static class CameraSystemVillageInstaller
    {
        public const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string InputActionsPath = "Assets/_Project/Input/HearthvaleGameplay.inputactions";
        public const string ConfigPath = "Assets/_Project/Configs/CameraSystemConfig.asset";
        public const string CameraRootPath = "Village/Camera";
        public const string CameraPath = "Village/Camera/VillageCamera";
        public const string DebugCanvasPath = "Village/DebugCanvas";
        public const string ModePanelPath = "Village/DebugCanvas/ModePanel";

        [MenuItem("Tools/Hearthvale/Camera/Install Camera System in Village")]
        public static void InstallFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Install();
        }

        public static void InstallFromCommandLine()
        {
            Install();
        }

        // Minimal, idempotent wiring used by this change: it only registers the optional
        // NpcSimulationCoordinator reference on the existing Village/Camera CameraSystemController so
        // the all-mode occlusion fade can reach the five NPC transforms. It does not add objects or
        // rebuild the camera UI, and preserves the existing scene GUIDs/references.
        [MenuItem("Tools/Hearthvale/Camera/Wire NPC Occlusion Targets")]
        public static void WireNpcCoordinatorFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            WireNpcCoordinator();
        }

        public static void WireNpcCoordinatorFromCommandLine()
        {
            WireNpcCoordinator();
        }

        private static void WireNpcCoordinator()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != "Village")
            {
                throw new InvalidOperationException("Village scene must have exactly one Village root.");
            }

            var root = roots[0].transform;
            var cameraRoot = root.Find("Camera");
            var controller = cameraRoot == null ? null : cameraRoot.GetComponent<CameraSystemController>();
            var coordinators = root.GetComponentsInChildren<NpcSimulationCoordinator>(true);
            if (controller == null)
            {
                throw new InvalidOperationException("Village/Camera must contain exactly one CameraSystemController.");
            }

            if (coordinators == null || coordinators.Length != 1)
            {
                throw new InvalidOperationException("Village must contain exactly one NpcSimulationCoordinator.");
            }

            SetReference(controller, "npcSimulationCoordinator", coordinators[0]);
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void Install()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            var config = CreateOrUpdateConfig();
            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != "Village")
            {
                throw new InvalidOperationException("Village scene must have exactly one Village root.");
            }

            var root = roots[0].transform;
            var cameraRoot = root.Find("Camera");
            var cameraTransform = root.Find("Camera/VillageCamera");
            var debugCanvas = root.Find("DebugCanvas") as RectTransform;
            var player = root.Find("Player");
            var worldRuntime = root.Find("WorldRuntime");
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var playerController = player == null ? null : player.GetComponent<PlayerController>();
            if (cameraRoot == null || cameraTransform == null || debugCanvas == null ||
                player == null || playerController == null || worldRuntime == null || inputAsset == null)
            {
                throw new InvalidOperationException("Formal Village Camera/Player/WorldRuntime/Input Actions path is incomplete.");
            }

            var camera = cameraTransform.GetComponent<UnityEngine.Camera>();
            if (camera == null || UnityEngine.Camera.main != camera)
            {
                throw new InvalidOperationException("VillageCamera must be the unique enabled main Camera.");
            }

            camera.fieldOfView = config.FieldOfView;
            camera.nearClipPlane = config.NearClipPlane;
            camera.farClipPlane = config.FarClipPlane;
            EditorUtility.SetDirty(camera);

            RemoveComponentsNamed(cameraTransform.gameObject, "TemporaryPlayerFollowCamera");

            var inputReader = GetOrAdd<CameraInputReader>(cameraRoot.gameObject);
            var controller = GetOrAdd<CameraSystemController>(cameraRoot.gameObject);
            var rig = GetOrAdd<CameraRigController>(cameraTransform.gameObject);
            var fade = GetOrAdd<CameraOcclusionFade>(cameraTransform.gameObject);
            var modePanel = CreateModePanel(debugCanvas);
            var modeUi = GetOrAdd<RuntimeModeUI>(modePanel.gameObject);
            var modeText = modePanel.Find("ModeStatus").GetComponent<TMP_Text>();
            var instructions = modePanel.Find("Instructions").GetComponent<TMP_Text>();
            var toggleButton = modePanel.Find("ToggleModeButton").GetComponent<Button>();
            var toggleLabel = toggleButton.transform.Find("Label").GetComponent<TMP_Text>();

            SetReference(inputReader, "actions", inputAsset);
            SetReference(rig, "targetCamera", camera);
            SetReference(rig, "followTarget", player);
            SetReference(rig, "config", config);
            SetReference(rig, "occlusionFade", fade);
            SetReference(controller, "cameraRig", rig);
            SetReference(controller, "cameraInputReader", inputReader);
            SetReference(controller, "playerController", playerController);
            SetReference(controller, "runtimeModeUI", modeUi);
            SetReference(modeUi, "modeStatusText", modeText);
            SetReference(modeUi, "instructionsText", instructions);
            SetReference(modeUi, "toggleModeButton", toggleButton);
            SetReference(modeUi, "toggleModeLabel", toggleLabel);

            // Register the optional occlusion-fade target source so a full reinstall does not silently
            // degrade to player-only fading. The idempotent WireNpcCoordinator entry point is kept for
            // lightweight re-wiring without rebuilding the camera UI.
            var npcCoordinators = root.GetComponentsInChildren<NpcSimulationCoordinator>(true);
            if (npcCoordinators != null && npcCoordinators.Length == 1)
            {
                SetReference(controller, "npcSimulationCoordinator", npcCoordinators[0]);
            }
            else
            {
                Debug.LogWarning("[CameraSystemVillageInstaller] Expected exactly one NpcSimulationCoordinator; occlusion fade degrades to player-only until wired.");
            }

            MarkDirtyIfNotNull(config);
            MarkDirtyIfNotNull(inputReader);
            MarkDirtyIfNotNull(controller);
            MarkDirtyIfNotNull(rig);
            MarkDirtyIfNotNull(fade);
            MarkDirtyIfNotNull(modeUi);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[CameraSystemVillageInstaller] Camera System installed in Village.");
        }

        private static CameraSystemConfig CreateOrUpdateConfig()
        {
            EnsureFolder("Assets/_Project/Configs");
            var config = AssetDatabase.LoadAssetAtPath<CameraSystemConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<CameraSystemConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            return config;
        }

        private static RectTransform CreateModePanel(RectTransform debugCanvas)
        {
            var existing = debugCanvas.Find("ModePanel") as RectTransform;
            if (existing != null)
            {
                return existing;
            }

            var panelObject = new GameObject("ModePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RuntimeModeUI));
            var panel = panelObject.GetComponent<RectTransform>();
            panel.SetParent(debugCanvas, false);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 0f);
            panel.pivot = new Vector2(0f, 0f);
            panel.anchoredPosition = new Vector2(24f, 24f);
            panel.sizeDelta = new Vector2(660f, 142f);
            var image = panelObject.GetComponent<Image>();
            image.color = new Color(0.08f, 0.09f, 0.10f, 0.92f);
            image.raycastTarget = true;

            var referenceText = debugCanvas.Find("RuntimePanel/AuthoritativeStatus").GetComponent<TMP_Text>();
            var modeText = CreateText(panel, "ModeStatus", new Vector2(18f, -14f), new Vector2(620f, 28f), 20f, referenceText);
            var instructions = CreateText(panel, "Instructions", new Vector2(18f, -48f), new Vector2(620f, 42f), 15f, referenceText);
            var buttonObject = new GameObject("ToggleModeButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(panel, false);
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(0f, 1f);
            buttonRect.pivot = new Vector2(0f, 1f);
            buttonRect.anchoredPosition = new Vector2(18f, -98f);
            buttonRect.sizeDelta = new Vector2(190f, 34f);
            buttonObject.GetComponent<Image>().color = new Color(0.28f, 0.22f, 0.12f, 0.95f);
            var button = buttonObject.GetComponent<Button>();
            var label = CreateText(buttonRect, "Label", Vector2.zero, new Vector2(190f, 34f), 15f, referenceText);
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;

            var modeUi = panelObject.GetComponent<RuntimeModeUI>();
            SetReference(modeUi, "modeStatusText", modeText);
            SetReference(modeUi, "instructionsText", instructions);
            SetReference(modeUi, "toggleModeButton", button);
            SetReference(modeUi, "toggleModeLabel", label);
            return panel;
        }

        private static TMP_Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, float fontSize, TMP_Text reference)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = reference == null ? null : reference.font;
            text.fontSize = fontSize;
            text.color = new Color(0.88f, 0.82f, 0.68f, 1f);
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.Left;
            text.enableWordWrapping = true;
            return text;
        }

        private static void RemoveComponentsNamed(GameObject gameObject, string typeName)
        {
            var components = gameObject.GetComponents<MonoBehaviour>();
            for (var index = 0; index < components.Length; index++)
            {
                var component = components[index];
                if (component != null && string.Equals(component.GetType().Name, typeName, StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(component);
                }
            }
        }

        private static void MarkDirtyIfNotNull(UnityEngine.Object target)
        {
            if (target != null)
            {
                EditorUtility.SetDirty(target);
            }
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            return component == null ? gameObject.AddComponent<T>() : component;
        }

        private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name}.{propertyName} is not serialized.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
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
