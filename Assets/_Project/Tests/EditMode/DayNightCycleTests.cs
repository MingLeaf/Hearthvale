using System.Reflection;
using Hearthvale.Core.WorldTime;
using Hearthvale.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class DayNightCycleTests
    {
        private WorldTimeConfig _config;
        private Light _light;
        private Light _nightFill;
        private Light[] _localLights;
        private LocalLightSnapshot[] _localLightBaselines;
        private NightFillSnapshot _nightFillBaseline;
        private DayNightCycle _cycle;
        private Quaternion _baselineRotation;
        private Color _baselineColor;
        private float _baselineIntensity;
        private float _baselineShadowStrength;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _config = ScriptableObject.CreateInstance<WorldTimeConfig>();
            _config.ResetToDefaults();

            var villageRoot = new GameObject("Village");
            var lightingRoot = new GameObject("Lighting");
            lightingRoot.transform.SetParent(villageRoot.transform, false);

            var lightObject = new GameObject("Directional Light");
            lightObject.transform.SetParent(lightingRoot.transform, false);
            _light = lightObject.AddComponent<Light>();
            _light.type = LightType.Directional;
            _light.shadows = LightShadows.Soft;
            _light.shadowStrength = 0.72f;
            _light.transform.localEulerAngles = new Vector3(50f, 330f, 0f);
            _light.color = new Color(1f, 0.93f, 0.82f);
            _light.intensity = 1.25f;
            _baselineRotation = _light.transform.localRotation;
            _baselineColor = _light.color;
            _baselineIntensity = _light.intensity;
            _baselineShadowStrength = _light.shadowStrength;

            var nightFillObject = new GameObject("NightFill");
            nightFillObject.transform.SetParent(lightingRoot.transform, false);
            _nightFill = nightFillObject.AddComponent<Light>();
            _nightFill.type = LightType.Directional;
            _nightFill.enabled = true;
            _nightFill.shadows = LightShadows.None;
            _nightFill.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _nightFill.color = new Color(0.57f, 0.59f, 0.81f, 1f);
            _nightFill.intensity = 0.42f;
            _nightFill.shadowStrength = 0f;
            _nightFillBaseline = NightFillSnapshot.Capture(_nightFill);

            var nightLightsRoot = new GameObject("NightLights");
            nightLightsRoot.transform.SetParent(lightingRoot.transform, false);
            _localLights = new[]
            {
                CreateLocalLight(
                    nightLightsRoot.transform,
                    "Bonfire Light",
                    true,
                    new Color(1f, 0.38f, 0.12f, 1f),
                    1.8f,
                    12f,
                    LightShadows.None,
                    0.12f),
                CreateLocalLight(
                    nightLightsRoot.transform,
                    "Lantern Light",
                    false,
                    new Color(1f, 0.72f, 0.36f, 1f),
                    1.2f,
                    8f,
                    LightShadows.Hard,
                    0.37f)
            };
            _localLightBaselines = new[]
            {
                LocalLightSnapshot.Capture(_localLights[0]),
                LocalLightSnapshot.Capture(_localLights[1])
            };

            RenderSettings.sun = _light;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.67f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.31f, 0.24f);
            RenderSettings.reflectionIntensity = 0.65f;
            RenderSettings.fog = false;

            var cycleObject = new GameObject("DayNightCycle");
            _cycle = cycleObject.AddComponent<DayNightCycle>();
            SetPrivateField(_cycle, "directionalLight", _light);
            SetPrivateField(_cycle, "nightFillLight", _nightFill);
            SetPrivateField(_cycle, "localLights", _localLights);
        }

        [TearDown]
        public void TearDown()
        {
            if (_cycle != null)
            {
                _cycle.Shutdown();
            }

            if (_config != null)
            {
                Object.DestroyImmediate(_config);
            }

            RenderSettings.sun = null;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = false;
        }

        [Test]
        public void RequiredPreviewTimesHaveDistinctLightingAndMidnightIsContinuous()
        {
            Assert.That(_cycle.Initialize(_config, out var error), Is.True, error);

            var midnight = SampleAtHour(0);
            _cycle.ApplyAuthoritative(midnight);
            Assert.That(_cycle.NightFillLight, Is.SameAs(_nightFill));
            Assert.That(_nightFill.enabled, Is.True);
            Assert.That(_nightFill.type, Is.EqualTo(LightType.Directional));
            Assert.That(_nightFill.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(_nightFill.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            var midnightIntensity = _light.intensity;
            var midnightDirection = _light.transform.forward;
            Assert.That(_cycle.CurrentVisualSample.LocalLightIntensity, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(_localLights[0].enabled, Is.True);
            Assert.That(_localLights[1].enabled, Is.True);
            Assert.That(_localLights[0].intensity,
                Is.EqualTo(_localLightBaselines[0].Intensity).Within(0.0001f));
            Assert.That(_localLights[1].intensity,
                Is.EqualTo(_localLightBaselines[1].Intensity).Within(0.0001f));
            Assert.That(RenderSettings.ambientSkyColor.maxColorComponent, Is.GreaterThanOrEqualTo(0.18f));
            Assert.That(RenderSettings.ambientEquatorColor.maxColorComponent, Is.GreaterThanOrEqualTo(0.17f));

            _cycle.ApplyAuthoritative(SampleAtHour(6));
            var dawnIntensity = _light.intensity;
            Assert.That(_localLights[0].enabled, Is.True);
            Assert.That(_localLights[1].enabled, Is.True);
            Assert.That(_localLights[0].intensity,
                Is.EqualTo(_localLightBaselines[0].Intensity * 0.2f).Within(0.0001f));

            _cycle.ApplyAuthoritative(SampleAtHour(8));
            Assert.That(_light.intensity, Is.EqualTo(1.25f).Within(0.0001f));
            Assert.That(_light.color.r, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(_light.color.g, Is.EqualTo(0.93f).Within(0.0001f));
            Assert.That(_light.color.b, Is.EqualTo(0.82f).Within(0.0001f));
            Assert.That(_localLights[0].enabled, Is.False);
            Assert.That(_localLights[1].enabled, Is.False);
            var morningDirection = _light.transform.forward;

            _cycle.ApplyAuthoritative(SampleAtHour(12));
            var noonIntensity = _light.intensity;
            var noonDirection = _light.transform.forward;
            Assert.That(_localLights[0].enabled, Is.False);
            Assert.That(_localLights[1].enabled, Is.False);

            _cycle.ApplyAuthoritative(SampleAtHour(18));
            var duskColor = _light.color;
            var duskDirection = _light.transform.forward;
            Assert.That(_localLights[0].enabled, Is.True);
            Assert.That(_localLights[1].enabled, Is.True);
            Assert.That(_localLights[0].intensity,
                Is.EqualTo(_localLightBaselines[0].Intensity * 0.35f).Within(0.0001f));

            Assert.That(midnightIntensity, Is.LessThan(dawnIntensity));
            Assert.That(noonIntensity, Is.GreaterThan(1.25f));
            Assert.That(duskColor.r, Is.GreaterThan(duskColor.g));
            Assert.That(Vector3.Angle(morningDirection, noonDirection), Is.LessThan(0.1f),
                "The approved day/night presentation must keep the main light direction fixed.");
            Assert.That(Vector3.Angle(midnightDirection, duskDirection), Is.LessThan(0.1f),
                "The approved day/night presentation must keep the main light direction fixed.");

            var beforeMidnight = WorldTimeSnapshot.FromTotalGameSeconds(
                WorldTimeConstants.SecondsPerDay - 0.001d,
                false,
                WorldTimeScale.One);
            var atMidnight = WorldTimeSnapshot.FromTotalGameSeconds(
                WorldTimeConstants.SecondsPerDay,
                false,
                WorldTimeScale.One);
            _cycle.ApplyAuthoritative(beforeMidnight);
            var beforeMidnightDirection = _light.transform.forward;
            _cycle.ApplyAuthoritative(atMidnight);
            var afterMidnightDirection = _light.transform.forward;
            Assert.That(Vector3.Angle(beforeMidnightDirection, afterMidnightDirection), Is.LessThan(0.1f));
        }

        [Test]
        public void PreviewOnlyChangesPresentationAndExitRestoresAuthoritativeSample()
        {
            Assert.That(_cycle.Initialize(_config, out var error), Is.True, error);
            var authoritative = SampleAtHour(18);
            _cycle.ApplyAuthoritative(authoritative);
            var authoritativeDirection = _light.transform.forward;
            var authoritativeBonfireIntensity = _localLights[0].intensity;

            _cycle.SetPreview(0);
            Assert.That(_cycle.IsPreviewActive, Is.True);
            Assert.That(_cycle.PreviewHour, Is.Zero);
            Assert.That(_nightFill.enabled, Is.True);
            Assert.That(_nightFill.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(Vector3.Angle(authoritativeDirection, _light.transform.forward), Is.LessThan(0.1f),
                "Preview must change light color/intensity, not the fixed main-light direction.");
            Assert.That(_localLights[0].enabled, Is.True);
            Assert.That(_localLights[1].enabled, Is.True);

            _cycle.SetPreview(12);
            Assert.That(_nightFill.enabled, Is.True);
            Assert.That(_nightFill.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(_localLights[0].enabled, Is.False);
            Assert.That(_localLights[1].enabled, Is.False);

            _cycle.ClearPreview(authoritative);
            Assert.That(_cycle.IsPreviewActive, Is.False);
            Assert.That(_nightFill.enabled, Is.True);
            Assert.That(_nightFill.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(Vector3.Angle(authoritativeDirection, _light.transform.forward), Is.LessThan(0.1f));
            Assert.That(_localLights[0].enabled, Is.True);
            Assert.That(_localLights[1].enabled, Is.True);
            Assert.That(_localLights[0].intensity,
                Is.EqualTo(authoritativeBonfireIntensity).Within(0.0001f));
        }

        [Test]
        public void ShutdownRestoresOwnedDirectionalAndLocalLightBaselinesAndIsIdempotent()
        {
            Assert.That(_cycle.Initialize(_config, out var error), Is.True, error);
            _cycle.ApplyAuthoritative(SampleAtHour(0));

            _cycle.Shutdown();
            Assert.That(_light.transform.localRotation, Is.EqualTo(_baselineRotation));
            Assert.That(_light.color, Is.EqualTo(_baselineColor));
            Assert.That(_light.intensity, Is.EqualTo(_baselineIntensity));
            Assert.That(_light.shadowStrength, Is.EqualTo(_baselineShadowStrength));
            AssertNightFillMatchesBaseline(_nightFill, _nightFillBaseline);
            AssertLocalLightMatchesBaseline(_localLights[0], _localLightBaselines[0]);
            AssertLocalLightMatchesBaseline(_localLights[1], _localLightBaselines[1]);
            Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(new Color(0.56f, 0.67f, 0.84f)));

            _localLights[0].intensity = 99f;
            _cycle.Shutdown();
            Assert.That(_localLights[0].intensity, Is.EqualTo(99f));
        }

        [Test]
        public void InitializeRejectsIncompleteLocalLightSetWithoutMutatingLights()
        {
            SetPrivateField(_cycle, "localLights", new[] { _localLights[0] });

            Assert.That(_cycle.Initialize(_config, out var error), Is.False);
            Assert.That(error, Does.Contain("Exactly two approved local Point Lights"));
            Assert.That(_localLights[0].enabled, Is.EqualTo(_localLightBaselines[0].Enabled));
            Assert.That(_localLights[1].enabled, Is.EqualTo(_localLightBaselines[1].Enabled));
        }

        [Test]
        public void InitializeRejectsMissingNightFill()
        {
            SetPrivateField(_cycle, "nightFillLight", null);

            Assert.That(_cycle.Initialize(_config, out var error), Is.False);
            Assert.That(error, Does.Contain("NightFill Light reference is missing"));
        }

        [Test]
        public void InitializeRejectsNightFillAtWrongPath()
        {
            _nightFill.transform.SetParent(_localLights[0].transform.parent, false);

            Assert.That(_cycle.Initialize(_config, out var error), Is.False);
            Assert.That(error, Does.Contain("NightFill Light must be at 'Village/Lighting/NightFill'"));
            Assert.That(error, Does.Contain("Village/Lighting/NightLights/NightFill"));
        }

        [TestCase(false, LightType.Directional, LightShadows.None)]
        [TestCase(true, LightType.Point, LightShadows.None)]
        [TestCase(true, LightType.Directional, LightShadows.Hard)]
        public void InitializeRejectsInvalidNightFillApproval(
            bool enabled,
            LightType type,
            LightShadows shadows)
        {
            _nightFill.enabled = enabled;
            _nightFill.type = type;
            _nightFill.shadows = shadows;

            Assert.That(_cycle.Initialize(_config, out var error), Is.False);
            Assert.That(error, Does.Contain("NightFill must reference the enabled approved Directional Light"));
        }

        [Test]
        public void InitializeRejectsNightFillReferenceReuse()
        {
            SetPrivateField(_cycle, "nightFillLight", _light);

            Assert.That(_cycle.Initialize(_config, out var error), Is.False);
            Assert.That(error, Does.Contain("must not reuse the primary directional or local light reference"));
        }

        [Test]
        public void SceneBaselineLeavesFogDisabledUntilRuntimePresentationStarts()
        {
            Assert.That(RenderSettings.fog, Is.False,
                "The serialized EditMode baseline must remain visible without a full-screen fog layer.");
            Assert.That(_cycle.Initialize(_config, out var error), Is.True, error);
            Assert.That(RenderSettings.fog, Is.False);
            _cycle.ApplyAuthoritative(SampleAtHour(12));
            Assert.That(RenderSettings.fog, Is.True);
            _cycle.Shutdown();
            Assert.That(RenderSettings.fog, Is.False);
        }


        private static Light CreateLocalLight(
            Transform parent,
            string name,
            bool enabled,
            Color color,
            float intensity,
            float range,
            LightShadows shadows,
            float shadowStrength)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.enabled = enabled;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            light.shadowStrength = shadowStrength;
            return light;
        }

        private static void AssertLocalLightMatchesBaseline(Light light, LocalLightSnapshot baseline)
        {
            Assert.That(light.enabled, Is.EqualTo(baseline.Enabled));
            Assert.That(light.color, Is.EqualTo(baseline.Color));
            Assert.That(light.intensity, Is.EqualTo(baseline.Intensity).Within(0.0001f));
            Assert.That(light.range, Is.EqualTo(baseline.Range).Within(0.0001f));
            Assert.That(light.shadows, Is.EqualTo(baseline.Shadows));
            Assert.That(light.shadowStrength, Is.EqualTo(baseline.ShadowStrength).Within(0.0001f));
        }

        private static void AssertNightFillMatchesBaseline(Light light, NightFillSnapshot baseline)
        {
            Assert.That(light.enabled, Is.EqualTo(baseline.Enabled));
            Assert.That(light.type, Is.EqualTo(baseline.Type));
            Assert.That(light.transform.localRotation, Is.EqualTo(baseline.LocalRotation));
            Assert.That(light.color, Is.EqualTo(baseline.Color));
            Assert.That(light.intensity, Is.EqualTo(baseline.Intensity).Within(0.0001f));
            Assert.That(light.shadows, Is.EqualTo(baseline.Shadows));
            Assert.That(light.shadowStrength, Is.EqualTo(baseline.ShadowStrength).Within(0.0001f));
        }

        private static WorldTimeSnapshot SampleAtHour(int hour)
        {
            return WorldTimeSnapshot.FromTotalGameSeconds(hour * WorldTimeConstants.SecondsPerHour,
                false,
                WorldTimeScale.One);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new System.InvalidOperationException($"Field '{fieldName}' was not found on {target.GetType().Name}.");
            }

            field.SetValue(target, value);
        }

        private readonly struct LocalLightSnapshot
        {
            private LocalLightSnapshot(
                bool enabled,
                Color color,
                float intensity,
                float range,
                LightShadows shadows,
                float shadowStrength)
            {
                Enabled = enabled;
                Color = color;
                Intensity = intensity;
                Range = range;
                Shadows = shadows;
                ShadowStrength = shadowStrength;
            }

            public bool Enabled { get; }
            public Color Color { get; }
            public float Intensity { get; }
            public float Range { get; }
            public LightShadows Shadows { get; }
            public float ShadowStrength { get; }

            public static LocalLightSnapshot Capture(Light light)
            {
                return new LocalLightSnapshot(
                    light.enabled,
                    light.color,
                    light.intensity,
                    light.range,
                    light.shadows,
                    light.shadowStrength);
            }
        }

        private readonly struct NightFillSnapshot
        {
            private NightFillSnapshot(
                bool enabled,
                LightType type,
                Quaternion localRotation,
                Color color,
                float intensity,
                LightShadows shadows,
                float shadowStrength)
            {
                Enabled = enabled;
                Type = type;
                LocalRotation = localRotation;
                Color = color;
                Intensity = intensity;
                Shadows = shadows;
                ShadowStrength = shadowStrength;
            }

            public bool Enabled { get; }
            public LightType Type { get; }
            public Quaternion LocalRotation { get; }
            public Color Color { get; }
            public float Intensity { get; }
            public LightShadows Shadows { get; }
            public float ShadowStrength { get; }

            public static NightFillSnapshot Capture(Light light)
            {
                return new NightFillSnapshot(
                    light.enabled,
                    light.type,
                    light.transform.localRotation,
                    light.color,
                    light.intensity,
                    light.shadows,
                    light.shadowStrength);
            }
        }
    }
}
