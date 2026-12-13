using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Editor.VillageArt;
using Hearthvale.Editor.VillageReplacement;
using Hearthvale.Editor.WorldRuntime;
using Hearthvale.Presentation;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hearthvale.Tests.EditMode
{
    public sealed class WorldRuntimeSceneIntegrityTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string ConfigPath = "Assets/_Project/Configs/WorldTimeConfig.asset";
        private const string VillageSceneGuid = "48d50c9e36743b5478872439d8aacf31";
        private const string ConfigGuid = "22c0587ea65229b4895fc801f43ab3e3";
        private const string BonfirePrefabGuid = "76c62c22d5506f84f991994070552c56";
        private const string LanternPrefabGuid = "a90091c2537b4a44bb46fa26e20d37f0";

        [Test]
        public void VillageClosesReopensAndRetainsAllRuntimeReferences()
        {
            var previousActive = SceneManager.GetActiveScene();
            var preexisting = SceneManager.GetSceneByPath(VillageScenePath);
            var scene = preexisting.IsValid() && preexisting.isLoaded
                ? preexisting
                : EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
            try
            {
                InspectRuntimeScene(scene);

                Assert.That(EditorSceneManager.CloseScene(scene, true), Is.True,
                    "Could not close Village before reopen inspection.");
                scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
                InspectRuntimeScene(scene);
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                if (previousActive.IsValid() && previousActive.isLoaded)
                {
                    EditorSceneManager.SetActiveScene(previousActive);
                }
            }
        }

        [Test]
        public void ReplacementSceneNightSocketsResolveToApprovedAnchors()
        {
            var previousActive = SceneManager.GetActiveScene();
            var preexisting = SceneManager.GetSceneByPath(VillageScenePath);
            var scene = preexisting.IsValid() && preexisting.isLoaded
                ? preexisting
                : EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots, Has.Length.EqualTo(1));
                var root = roots[0].transform;
                Assert.That(
                    VillageReplacementSpatialInstaller.FindOptional(root, VillageReplacementSpatialInstaller.FullScenePath),
                    Is.Not.Null,
                    "Formal scene is not the approved replacement scene.");

                Assert.That(WorldRuntimeVillageInstaller.TryResolveNightSocketPosition(
                        root, true, true, out var bonfirePosition, out var bonfireFailure),
                    Is.True, bonfireFailure);
                Assert.That(WorldRuntimeVillageInstaller.TryResolveNightSocketPosition(
                        root, true, false, out var lanternPosition, out var lanternFailure),
                    Is.True, lanternFailure);
                var bonfireAnchor = VillageArtVillageBuilder.FindTransform(
                    root, "Village/Landmarks/Market/Anchors/MarketBonfire");
                var lanternAnchor = VillageArtVillageBuilder.FindTransform(
                    root, "Village/Landmarks/Tavern/Anchors/TavernTable01");
                Assert.That(bonfireAnchor, Is.Not.Null);
                Assert.That(lanternAnchor, Is.Not.Null);
                Assert.That(bonfirePosition, Is.EqualTo(bonfireAnchor.position + Vector3.up * 1.4f));
                Assert.That(lanternPosition, Is.EqualTo(VillageReplacementSpatialInstaller.TavernLanternLightWorldPosition));

                var nightSockets = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightSockets");
                Assert.That(nightSockets, Is.Not.Null,
                    "Formal replacement scene must provide the approved NightSockets hierarchy.");
                Assert.That(nightSockets.GetComponents<Component>().Length, Is.EqualTo(1));
                Assert.That(nightSockets.Find("Bonfire"), Is.Not.Null);
                Assert.That(nightSockets.Find("Lantern"), Is.Not.Null);
                Assert.That(nightSockets.Find("Bonfire").position, Is.EqualTo(bonfirePosition));
                Assert.That(nightSockets.Find("Lantern").position, Is.EqualTo(lanternPosition));

                var bonfireVisual = VillageArtVillageBuilder.FindTransform(
                    root, VillageReplacementSpatialInstaller.BonfireVisualPath);
                var lanternVisual = VillageArtVillageBuilder.FindTransform(
                    root, VillageReplacementSpatialInstaller.LanternVisualPath);
                Assert.That(bonfireVisual, Is.Not.Null);
                Assert.That(lanternVisual, Is.Not.Null);
                Assert.That(PrefabUtility.IsPartOfPrefabInstance(bonfireVisual.gameObject), Is.True);
                Assert.That(PrefabUtility.IsPartOfPrefabInstance(lanternVisual.gameObject), Is.True);
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(bonfireVisual.gameObject),
                    Is.EqualTo(VillageReplacementSpatialInstaller.BonfirePrefabPath));
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(lanternVisual.gameObject),
                    Is.EqualTo(VillageReplacementSpatialInstaller.LanternPrefabPath));
                Assert.That(bonfireVisual.position, Is.EqualTo(bonfireAnchor.position));
                Assert.That(lanternVisual.position, Is.EqualTo(VillageReplacementSpatialInstaller.TavernLanternWorldPosition));
                Assert.That(Quaternion.Angle(
                        lanternVisual.rotation,
                        VillageReplacementSpatialInstaller.TavernLanternWorldRotation),
                    Is.LessThan(0.01f));
                Assert.That(bonfireVisual.GetComponentsInChildren<Collider>(true).All(collider => !collider.enabled), Is.True);
                Assert.That(lanternVisual.GetComponentsInChildren<Collider>(true).All(collider => !collider.enabled), Is.True);
                Assert.That(bonfireVisual.GetComponentsInChildren<Light>(true), Is.Empty);
                Assert.That(lanternVisual.GetComponentsInChildren<Light>(true), Is.Empty);
                Assert.That(bonfireVisual.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                Assert.That(lanternVisual.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                Assert.That(bonfireVisual.GetComponentsInChildren<Camera>(true), Is.Empty);
                Assert.That(lanternVisual.GetComponentsInChildren<Camera>(true), Is.Empty);
                Assert.That(bonfireVisual.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(lanternVisual.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(bonfireVisual.GetComponentsInChildren<CharacterController>(true), Is.Empty);
                Assert.That(lanternVisual.GetComponentsInChildren<CharacterController>(true), Is.Empty);
                Assert.That(VillageReplacementSpatialInstaller.EnsureNightLandmarkVisuals(root), Is.False,
                    "Repeated landmark installation must be idempotent.");
                Assert.That(VillageReplacementSpatialInstaller.EnsureNightLandmarkVisuals(root), Is.False,
                    "Repeated landmark installation must remain idempotent.");

                var before = CaptureRuntimeSocketState(root);
                WorldRuntimeVillageInstaller.EnsureNightSocket(nightSockets, "Bonfire", bonfirePosition);
                WorldRuntimeVillageInstaller.EnsureNightSocket(nightSockets, "Lantern", lanternPosition);
                Assert.That(CaptureRuntimeSocketState(root), Is.EqualTo(before),
                    "NightSocket installation must be idempotent.");

                Assert.That(WorldRuntimeVillageInstaller.TryResolveNightSocketPosition(
                        root, true, true, out var stableBonfire, out var bonfireResolveFailure),
                    Is.True, bonfireResolveFailure);
                Assert.That(WorldRuntimeVillageInstaller.TryResolveNightSocketPosition(
                        root, true, false, out var stableLantern, out var lanternResolveFailure),
                    Is.True, lanternResolveFailure);
                Assert.That(stableBonfire, Is.EqualTo(bonfirePosition));
                Assert.That(stableLantern, Is.EqualTo(lanternPosition));
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                if (previousActive.IsValid() && previousActive.isLoaded)
                {
                    EditorSceneManager.SetActiveScene(previousActive);
                }
            }
        }

        private static string CaptureRuntimeSocketState(Transform root)
        {
            var sockets = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightSockets");
            var bonfire = sockets.Find("Bonfire");
            var lantern = sockets.Find("Lantern");
            return string.Join("|", new[]
            {
                bonfire.GetInstanceID().ToString(),
                lantern.GetInstanceID().ToString(),
                bonfire.position.ToString("F6"),
                lantern.position.ToString("F6"),
                bonfire.GetComponents<Component>().Length.ToString(),
                lantern.GetComponents<Component>().Length.ToString()
            });
        }

        private static void InspectRuntimeScene(Scene scene)
        {
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            Assert.That(scene.path, Is.EqualTo(VillageScenePath));
            Assert.That(AssetDatabase.AssetPathToGUID(VillageScenePath), Is.EqualTo(VillageSceneGuid));
            Assert.That(AssetDatabase.AssetPathToGUID(ConfigPath), Is.EqualTo(ConfigGuid));

            var enabledScenes = EditorBuildSettings.scenes.Where(entry => entry.enabled).ToArray();
            Assert.That(enabledScenes, Has.Length.EqualTo(1));
            Assert.That(enabledScenes[0].path, Is.EqualTo(VillageScenePath));

            var roots = scene.GetRootGameObjects();
            Assert.That(roots, Has.Length.EqualTo(1));
            Assert.That(roots[0].name, Is.EqualTo("Village"));
            var root = roots[0].transform;

            var runtime = VillageArtVillageBuilder.FindTransform(root, "Village/WorldRuntime");
            var dayNightObject = VillageArtVillageBuilder.FindTransform(root, "Village/WorldRuntime/DayNightCycle");
            var debugCanvas = VillageArtVillageBuilder.FindTransform(root, "Village/DebugCanvas");
            var eventSystemObject = VillageArtVillageBuilder.FindTransform(root, "Village/EventSystem");
            var directionalLight = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/Directional Light")?
                .GetComponent<Light>();
            var nightFillLight = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightFill")?
                .GetComponent<Light>();
            var bonfireLight = VillageArtVillageBuilder.FindTransform(
                root,
                "Village/Lighting/NightLights/Bonfire Light")?
                .GetComponent<Light>();
            var lanternLight = VillageArtVillageBuilder.FindTransform(
                root,
                "Village/Lighting/NightLights/Lantern Light")?
                .GetComponent<Light>();
            Assert.That(runtime, Is.Not.Null);
            Assert.That(dayNightObject, Is.Not.Null);
            Assert.That(debugCanvas, Is.Not.Null);
            Assert.That(eventSystemObject, Is.Not.Null);
            Assert.That(directionalLight, Is.Not.Null);
            Assert.That(nightFillLight, Is.Not.Null);
            Assert.That(bonfireLight, Is.Not.Null);
            Assert.That(lanternLight, Is.Not.Null);
            Assert.That(directionalLight.type, Is.EqualTo(LightType.Directional));
            Assert.That(nightFillLight.type, Is.EqualTo(LightType.Directional));
            Assert.That(nightFillLight.enabled, Is.True);
            Assert.That(nightFillLight.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(nightFillLight.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(bonfireLight.type, Is.EqualTo(LightType.Point));
            Assert.That(lanternLight.type, Is.EqualTo(LightType.Point));
            Assert.That(lanternLight.transform.position,
                Is.EqualTo(VillageReplacementSpatialInstaller.TavernLanternLightWorldPosition));
            Assert.That(root.GetComponentsInChildren<Light>(true), Has.Length.EqualTo(4));

            var bootstraps = root.GetComponentsInChildren<WorldBootstrap>(true);
            var cycles = root.GetComponentsInChildren<DayNightCycle>(true);
            var debugViews = root.GetComponentsInChildren<RuntimeDebugUI>(true);
            var eventSystems = root.GetComponentsInChildren<EventSystem>(true);
            Assert.That(bootstraps, Has.Length.EqualTo(1));
            Assert.That(cycles, Has.Length.EqualTo(1));
            Assert.That(debugViews, Has.Length.EqualTo(1));
            Assert.That(eventSystems, Has.Length.EqualTo(1));
            Assert.That(eventSystems[0].GetComponent<InputSystemUIInputModule>(), Is.Not.Null);

            var config = AssetDatabase.LoadAssetAtPath<WorldTimeConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(config.TryValidate(out var configField, out var configError), Is.True,
                $"{configField}: {configError}");
            Assert.That(bootstraps[0].WorldTimeConfig, Is.SameAs(config));
            Assert.That(bootstraps[0].DayNightCycle, Is.SameAs(cycles[0]));
            Assert.That(bootstraps[0].RuntimeDebugView, Is.SameAs(debugViews[0]));
            Assert.That(cycles[0].DirectionalLight, Is.SameAs(directionalLight));
            Assert.That(cycles[0].NightFillLight, Is.SameAs(nightFillLight));
            Assert.That(cycles[0].LocalLights, Is.EqualTo(new[] { bonfireLight, lanternLight }));

            AssertNoMissingReferenceFields(bootstraps[0],
                "worldTimeConfig", "dayNightCycle", "runtimeDebugView");
            AssertNoMissingReferenceFields(cycles[0], "directionalLight", "nightFillLight");
            AssertReferenceArray(cycles[0], "localLights", 2, bonfireLight, lanternLight);
            AssertNoMissingReferenceFields(debugViews[0],
                "authoritativeStatusText", "previewStatusText",
                "pauseResumeButton", "pauseResumeLabel",
                "speedOneButton", "speedTwoButton", "speedFourButton",
                "speedTenButton",
                "previewMidnightButton", "previewDawnButton", "previewNoonButton",
                "previewDuskButton", "exitPreviewButton");

            var serializedDebugView = new SerializedObject(debugViews[0]);
            AssertReferenceType<TMP_Text>(serializedDebugView, "authoritativeStatusText");
            AssertReferenceType<TMP_Text>(serializedDebugView, "previewStatusText");
            AssertReferenceType<TMP_Text>(serializedDebugView, "pauseResumeLabel");
            var buttonNames = new[]
            {
                "pauseResumeButton", "speedOneButton", "speedTwoButton", "speedFourButton",
                "speedTenButton",
                "previewMidnightButton", "previewDawnButton", "previewNoonButton",
                "previewDuskButton", "exitPreviewButton"
            };
            foreach (var buttonName in buttonNames)
            {
                AssertReferenceType<Button>(serializedDebugView, buttonName);
            }

            Assert.That(root.GetComponentsInChildren<Component>(true).Any(component => component == null), Is.False,
                "Village contains a missing serialized component reference.");
            Assert.That(RuntimeScenePolicy.TryValidate(root.gameObject, out var policyErrors), Is.True,
                string.Join("\n", policyErrors));

            var previousActive = SceneManager.GetActiveScene();
            try
            {
                EditorSceneManager.SetActiveScene(scene);
                Assert.That(RenderSettings.sun, Is.SameAs(directionalLight));
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded)
                {
                    EditorSceneManager.SetActiveScene(previousActive);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(VillageScenePath), Is.Not.Null,
                "Village scene could not be loaded after AssetDatabase refresh.");
            Assert.That(AssetDatabase.LoadAssetAtPath<WorldTimeConfig>(ConfigPath), Is.Not.Null,
                "WorldTimeConfig could not be loaded after AssetDatabase refresh.");
        }

        private static void AssertNoMissingReferenceFields(UnityEngine.Object target, params string[] fieldNames)
        {
            var serializedObject = new SerializedObject(target);
            foreach (var fieldName in fieldNames)
            {
                var property = serializedObject.FindProperty(fieldName);
                Assert.That(property, Is.Not.Null, $"{target.GetType().Name}.{fieldName} is not serialized.");
                Assert.That(property.objectReferenceValue, Is.Not.Null,
                    $"{target.GetType().Name}.{fieldName} is missing.");
            }
        }

        private static void AssertReferenceType<T>(SerializedObject serializedObject, string propertyName)
            where T : UnityEngine.Object
        {
            var property = serializedObject.FindProperty(propertyName);
            Assert.That(property, Is.Not.Null, $"{serializedObject.targetObject.GetType().Name}.{propertyName} is not serialized.");
            Assert.That(property.objectReferenceValue, Is.Not.Null,
                $"{serializedObject.targetObject.GetType().Name}.{propertyName} is missing.");
            Assert.That(property.objectReferenceValue, Is.InstanceOf<T>(),
                $"{serializedObject.targetObject.GetType().Name}.{propertyName} has the wrong reference type.");
        }

        private static void AssertReferenceArray(
            UnityEngine.Object target,
            string propertyName,
            int expectedLength,
            params UnityEngine.Object[] expectedValues)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            Assert.That(property, Is.Not.Null, $"{target.GetType().Name}.{propertyName} is not serialized.");
            Assert.That(property.isArray, Is.True, $"{target.GetType().Name}.{propertyName} is not an array.");
            Assert.That(property.arraySize, Is.EqualTo(expectedLength));
            for (var index = 0; index < expectedValues.Length; index++)
            {
                Assert.That(property.GetArrayElementAtIndex(index).objectReferenceValue,
                    Is.SameAs(expectedValues[index]),
                    $"{target.GetType().Name}.{propertyName}[{index}] has the wrong reference.");
            }
        }
    }
}
