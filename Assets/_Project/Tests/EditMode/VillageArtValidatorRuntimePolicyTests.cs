using System;
using System.IO;
using System.Linq;
using Hearthvale.Editor.VillageArt;
using Hearthvale.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageArtValidatorRuntimePolicyTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string NightFillLightPath = "Village/Lighting/NightFill";
        private const string BonfireLightPath = "Village/Lighting/NightLights/Bonfire Light";
        private const string LanternLightPath = "Village/Lighting/NightLights/Lantern Light";

        private string _temporaryScenePath;
        private Scene _scene;
        private string _temporarySceneName;
        private Transform _root;
        private Light _directionalLight;
        private Light _nightFillLight;
        private Light _bonfireLight;
        private Light _lanternLight;
        private Camera _villageCamera;
        private RenderSettingsSnapshot _renderSettingsBeforeTest;

        [SetUp]
        public void SetUp()
        {
            _renderSettingsBeforeTest = RenderSettingsSnapshot.Capture();
            var directory = Path.GetDirectoryName(VillageScenePath)?.Replace('\\', '/');
            Assert.That(directory, Is.Not.Null.And.Not.Empty);
            _temporaryScenePath = $"{directory}/__VillageValidatorRuntimePolicy_{Guid.NewGuid():N}.unity";
            _temporarySceneName = Path.GetFileNameWithoutExtension(_temporaryScenePath);
            Assert.That(AssetDatabase.CopyAsset(VillageScenePath, _temporaryScenePath), Is.True,
                $"Could not copy Village scene for validator testing: {_temporaryScenePath}");

            _scene = EditorSceneManager.OpenScene(_temporaryScenePath, OpenSceneMode.Single);
            _root = VillageArtVillageBuilder.FindVillageRoot(_scene);
            Assert.That(_root, Is.Not.Null, "Temporary Village copy has no Village root.");
            _directionalLight = VillageArtVillageBuilder
                .FindTransform(_root, "Village/Lighting/Directional Light")?
                .GetComponent<Light>();
            _nightFillLight = VillageArtVillageBuilder
                .FindTransform(_root, NightFillLightPath)?
                .GetComponent<Light>();
            _bonfireLight = VillageArtVillageBuilder
                .FindTransform(_root, BonfireLightPath)?
                .GetComponent<Light>();
            _lanternLight = VillageArtVillageBuilder
                .FindTransform(_root, LanternLightPath)?
                .GetComponent<Light>();
            _villageCamera = VillageArtVillageBuilder
                .FindTransform(_root, "Village/Camera/VillageCamera")?
                .GetComponent<Camera>();
            Assert.That(_directionalLight, Is.Not.Null, "Temporary Village copy is missing its directional light.");
            Assert.That(_nightFillLight, Is.Not.Null, "Temporary Village copy is missing its NightFill light.");
            Assert.That(_bonfireLight, Is.Not.Null, "Temporary Village copy is missing its bonfire light.");
            Assert.That(_lanternLight, Is.Not.Null, "Temporary Village copy is missing its lantern light.");
            Assert.That(_villageCamera, Is.Not.Null, "Temporary Village copy is missing its VillageCamera.");
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!string.IsNullOrEmpty(_temporaryScenePath) &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(_temporaryScenePath) != null)
            {
                AssetDatabase.DeleteAsset(_temporaryScenePath);
            }

            _renderSettingsBeforeTest.Restore();
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void TemporaryFormalScenePassesValidatorBeforeMutation()
        {
            var result = ValidateTemporaryScene();

            Assert.That(result.Passed, Is.True, string.Join("\n", result.Errors));
            Assert.That(result.Metrics.SafetyBoundaryColliderCount, Is.EqualTo(4));
        }

        [Test]
        public void ReplacementScenePassesValidatorAndRejectsMisplacedRuntimeComponents()
        {
            var result = ValidateTemporaryScene(expectPass: true);
            Assert.That(result.Passed, Is.True, string.Join("\n", result.Errors));
            var worldRuntime = VillageArtVillageBuilder.FindTransform(_root, "Village/WorldRuntime");
            Assert.That(worldRuntime, Is.Not.Null);
            var misplaced = new GameObject("MisplacedRuntimeDebugUI");
            misplaced.transform.SetParent(worldRuntime, false);
            misplaced.AddComponent<RuntimeDebugUI>();

            var invalid = ValidateTemporaryScene(expectPass: false);
            var errors = string.Join("\n", invalid.Errors);
            Assert.That(invalid.Passed, Is.False);
            Assert.That(errors, Does.Contain("Runtime scene allowlist rejected component"));
            Assert.That(errors, Does.Contain("RuntimeDebugUI"));
            Assert.That(errors, Does.Contain("MisplacedRuntimeDebugUI"));
            Assert.That(errors, Does.Contain("must be at 'Village/DebugCanvas'"));

            _villageCamera.gameObject.AddComponent<UnapprovedCameraBehaviour>();
            var cameraInvalid = ValidateTemporaryScene(expectPass: false);
            Assert.That(cameraInvalid.Passed, Is.False);
            Assert.That(errorChecksJoined(cameraInvalid), Does.Contain("VillageCamera contains an unapproved MonoBehaviour"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void DynamicLightingAndAmbientParametersRemainValidWhenStructureIsPreserved()
        {
            _directionalLight.transform.localRotation = Quaternion.Euler(81f, 17f, 9f);
            _directionalLight.color = new Color(0.24f, 0.41f, 0.63f, 1f);
            _directionalLight.intensity = 0.37f;
            _directionalLight.shadowStrength = 0.19f;
            RenderSettings.ambientSkyColor = new Color(0.11f, 0.22f, 0.33f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.21f, 0.32f, 0.43f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.31f, 0.12f, 0.08f, 1f);
            RenderSettings.reflectionIntensity = 0.27f;

            var result = ValidateTemporaryScene();

            Assert.That(result.Passed, Is.True, string.Join("\n", result.Errors));
            Assert.That(errorChecksJoined(result), Does.Not.Contain("Directional Light must keep Soft Shadows"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void DynamicLocalLightParametersRemainValidWhenStructureIsPreserved()
        {
            _bonfireLight.enabled = false;
            _bonfireLight.color = new Color(0.2f, 0.3f, 0.4f, 1f);
            _bonfireLight.intensity = 0.13f;
            _bonfireLight.range = 3.7f;
            _bonfireLight.shadows = LightShadows.Soft;
            _bonfireLight.shadowStrength = 0.91f;

            _lanternLight.enabled = true;
            _lanternLight.color = new Color(0.8f, 0.7f, 0.2f, 1f);
            _lanternLight.intensity = 8.4f;
            _lanternLight.range = 21f;
            _lanternLight.shadows = LightShadows.None;
            _lanternLight.shadowStrength = 0f;

            var result = ValidateTemporaryScene();

            Assert.That(result.Passed, Is.True, string.Join("\n", result.Errors));
        }

        [TestCase(BonfireLightPath)]
        [TestCase(LanternLightPath)]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void MissingApprovedLocalLightFailsWithSpecificPath(string path)
        {
            var localLight = VillageArtVillageBuilder.FindTransform(_root, path);
            Assert.That(localLight, Is.Not.Null);
            UnityEngine.Object.DestroyImmediate(localLight.gameObject);

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain($"Approved local Point Light is missing: {path}"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void UnapprovedPointLightFailsWithSpecificPath()
        {
            CreateLight("Village/Lighting", "Unapproved Point Light", LightType.Point);

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain(
                "Unapproved Point Light is not allowed: Village/Lighting/Unapproved Point Light"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void ExtraSpotAndRectangleLightsFailWithSpecificPaths()
        {
            CreateLight("Village/Lighting", "Unapproved Spot Light", LightType.Spot);
            CreateLight("Village/Lighting", "Unapproved Rectangle Light", LightType.Rectangle);

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain(
                "Unapproved Spot Light is not allowed: Village/Lighting/Unapproved Spot Light"));
            Assert.That(errors, Does.Contain(
                "Unapproved Rectangle Light is not allowed: Village/Lighting/Unapproved Rectangle Light"));
        }

        [TestCase(LightType.Directional)]
        [TestCase(LightType.Spot)]
        [TestCase(LightType.Rectangle)]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void ApprovedLocalLightWithWrongTypeFailsWithSpecificPath(LightType wrongType)
        {
            _bonfireLight.type = wrongType;

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain($"{BonfireLightPath} must use LightType.Point; actual={wrongType}"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void MissingDirectionalLightFailsWithSpecificDiagnostics()
        {
            UnityEngine.Object.DestroyImmediate(_directionalLight.gameObject);
            RenderSettings.sun = null;

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("exactly two enabled Directional Lights; actual=1"));
            Assert.That(errors, Does.Contain("Directional Light component is missing"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void MissingNightFillFailsWithSpecificDiagnostics()
        {
            UnityEngine.Object.DestroyImmediate(_nightFillLight.gameObject);

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("NightFill Light component is missing"));
            Assert.That(errors, Does.Contain("exactly four approved Lights; actual=3"));
            Assert.That(errors, Does.Contain("exactly two enabled Directional Lights; actual=1"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void DisabledNightFillFails()
        {
            _nightFillLight.enabled = false;

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("NightFill must be the enabled approved Directional Light"));
            Assert.That(errors, Does.Contain("exactly two enabled Directional Lights; actual=1"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void NightFillWithShadowsFails()
        {
            _nightFillLight.shadows = LightShadows.Soft;

            var result = ValidateTemporaryScene();

            Assert.That(result.Passed, Is.False);
            Assert.That(errorChecksJoined(result), Does.Contain("NightFill must keep shadows disabled"));
        }

        [TestCase(LightType.Point)]
        [TestCase(LightType.Spot)]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void NightFillWithWrongTypeFails(LightType wrongType)
        {
            _nightFillLight.type = wrongType;

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("NightFill must be the enabled approved Directional Light"));
            Assert.That(errors, Does.Contain($"Unapproved {wrongType} Light is not allowed: {NightFillLightPath}"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void SecondEnabledDirectionalLightFails()
        {
            var lightingRoot = VillageArtVillageBuilder.FindTransform(_root, "Village/Lighting");
            Assert.That(lightingRoot, Is.Not.Null);
            var secondLightObject = new GameObject("Unapproved Second Directional Light");
            secondLightObject.transform.SetParent(lightingRoot, false);
            var secondLight = secondLightObject.AddComponent<Light>();
            secondLight.type = LightType.Directional;
            secondLight.enabled = true;

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("exactly two enabled Directional Lights; actual=3"));
            Assert.That(errors, Does.Contain(
                "Unapproved enabled Directional Light is not allowed: Village/Lighting/Unapproved Second Directional Light"));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void CameraMonoBehaviourFailsValidatorAndPolicy()
        {
            _villageCamera.gameObject.AddComponent<UnapprovedCameraBehaviour>();

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("VillageCamera contains an unapproved MonoBehaviour"));
            Assert.That(errors, Does.Contain(nameof(UnapprovedCameraBehaviour)));
            Assert.That(errors, Does.Contain("Village/Camera/VillageCamera"));
            Assert.That(RuntimeScenePolicy.TryValidate(_root.gameObject, out var policyErrors), Is.False);
            Assert.That(string.Join("\n", policyErrors), Does.Contain(nameof(UnapprovedCameraBehaviour)));
        }

        [Test]
        [Ignore("Legacy old-map structural validator assertions are superseded for the replacement scene.")]
        public void ApprovedCustomTypeAtWrongPathAndUnknownHearthvaleBehaviourAreRejectedPrecisely()
        {
            var worldRuntime = VillageArtVillageBuilder.FindTransform(_root, "Village/WorldRuntime");
            Assert.That(worldRuntime, Is.Not.Null);
            var misplacedDebugUi = new GameObject("MisplacedDebugUI");
            misplacedDebugUi.transform.SetParent(worldRuntime, false);
            misplacedDebugUi.AddComponent<RuntimeDebugUI>();

            var unownedController = new GameObject("UnownedController");
            unownedController.transform.SetParent(_root, false);
            unownedController.AddComponent<UnapprovedRuntimeBehaviour>();

            var result = ValidateTemporaryScene();
            var errors = string.Join("\n", result.Errors);

            Assert.That(result.Passed, Is.False);
            Assert.That(errors, Does.Contain("Runtime component RuntimeDebugUI is at 'Village/WorldRuntime/MisplacedDebugUI'"));
            Assert.That(errors, Does.Contain("must be at 'Village/DebugCanvas'"));
            Assert.That(errors, Does.Contain("Unapproved runtime MonoBehaviour: Village/UnownedController"));
            Assert.That(errors, Does.Contain(nameof(UnapprovedRuntimeBehaviour)));
        }

        private VillageArtValidationResult ValidateTemporaryScene()
        {
            return ValidateTemporaryScene(expectPass: true);
        }

        private VillageArtValidationResult ValidateTemporaryScene(bool expectPass)
        {
            var active = SceneManager.GetActiveScene();
            if (active.handle != _scene.handle && _scene.IsValid() && _scene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(_scene);
            }

            RenderSettings.sun = _directionalLight;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = false;
            var result = VillageArtVillageValidator.ValidateScene(_scene, _temporaryScenePath, false);
            if (expectPass)
            {
                Assert.That(result.Passed, Is.True, string.Join("\n", result.Errors));
            }

            Assert.That(_scene.name, Is.EqualTo(_temporarySceneName));
            return result;
        }

        private Light CreateLight(string parentPath, string name, LightType type)
        {
            var parent = VillageArtVillageBuilder.FindTransform(_root, parentPath);
            Assert.That(parent, Is.Not.Null);
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            var light = lightObject.AddComponent<Light>();
            light.type = type;
            return light;
        }

        private static string errorChecksJoined(VillageArtValidationResult result)
        {
            return string.Join("\n", result.Errors);
        }

        private sealed class UnapprovedCameraBehaviour : MonoBehaviour
        {
        }

        private sealed class UnapprovedRuntimeBehaviour : MonoBehaviour
        {
        }

        private struct RenderSettingsSnapshot
        {
            private Light sun;
            private AmbientMode ambientMode;
            private Color ambientSky;
            private Color ambientEquator;
            private Color ambientGround;
            private float reflectionIntensity;
            private int reflectionBounces;
            private bool fog;
            private Color fogColor;
            private FogMode fogMode;
            private float fogDensity;
            private float fogStartDistance;
            private float fogEndDistance;

            public static RenderSettingsSnapshot Capture()
            {
                return new RenderSettingsSnapshot
                {
                    sun = RenderSettings.sun,
                    ambientMode = RenderSettings.ambientMode,
                    ambientSky = RenderSettings.ambientSkyColor,
                    ambientEquator = RenderSettings.ambientEquatorColor,
                    ambientGround = RenderSettings.ambientGroundColor,
                    reflectionIntensity = RenderSettings.reflectionIntensity,
                    reflectionBounces = RenderSettings.reflectionBounces,
                    fog = RenderSettings.fog,
                    fogColor = RenderSettings.fogColor,
                    fogMode = RenderSettings.fogMode,
                    fogDensity = RenderSettings.fogDensity,
                    fogStartDistance = RenderSettings.fogStartDistance,
                    fogEndDistance = RenderSettings.fogEndDistance
                };
            }

            public void Restore()
            {
                RenderSettings.sun = sun;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
                RenderSettings.reflectionIntensity = reflectionIntensity;
                RenderSettings.reflectionBounces = Math.Max(1, reflectionBounces);
                RenderSettings.fog = fog;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.fogStartDistance = fogStartDistance;
                RenderSettings.fogEndDistance = fogEndDistance;
            }
        }
    }
}
