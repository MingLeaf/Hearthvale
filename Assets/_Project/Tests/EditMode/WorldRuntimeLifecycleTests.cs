using System;
using System.Reflection;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation;
using Hearthvale.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;

namespace Hearthvale.Tests.EditMode
{
    public sealed class WorldRuntimeLifecycleTests
    {
        private WorldTimeConfig _config;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _config = ScriptableObject.CreateInstance<WorldTimeConfig>();
            _config.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            if (_config != null)
            {
                UnityEngine.Object.DestroyImmediate(_config);
            }

            RenderSettings.sun = null;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = false;
        }

        [Test]
        public void SessionSeparatesCalendarCompressionFromEntityTime()
        {
            var session = CreateFixture("Village").Bootstrap.Session;
            var advance = typeof(WorldRuntimeSession).GetMethod("Advance", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(advance, Is.Not.Null);
            foreach (var scale in new[] { WorldTimeScale.One, WorldTimeScale.Two, WorldTimeScale.Four, WorldTimeScale.Ten })
            {
                session.SetTimeScale(scale);
                var before = session.CurrentSnapshot.TotalGameSeconds;
                advance.Invoke(session, new object[] { 0.25d });
                Assert.That(session.LastSimulationDeltaSeconds, Is.EqualTo(0.25d * (int)scale).Within(1e-9));
                Assert.That(session.CurrentSnapshot.TotalGameSeconds - before,
                    Is.EqualTo(_config.GameSecondsPerRealSecond * 0.25d * (int)scale).Within(1e-9));
            }
            session.SetPaused(true);
            advance.Invoke(session, new object[] { 1d });
            Assert.That(session.LastSimulationDeltaSeconds, Is.Zero);
        }

        [Test]
        public void DefaultConfigValidatesAndStartsAtDayOneEightAm()
        {
            Assert.That(_config.TryValidate(out var field, out var message), Is.True, $"{field}: {message}");
            Assert.That(_config.InitialTotalGameSeconds, Is.EqualTo(8d * 3600d).Within(0.000001d));

            var fixture = CreateFixture("Village");
            if (!fixture.Bootstrap.IsInitialized)
            {
                Assert.Fail(
                    $"InitializationError={fixture.Bootstrap.InitializationError}; sceneCount={SceneManager.sceneCount}; " +
                    $"scene={SceneManager.GetActiveScene().name}; config={fixture.Bootstrap.WorldTimeConfig != null}; " +
                    $"dayNight={fixture.Bootstrap.DayNightCycle != null}; sessionNull={fixture.Bootstrap.Session == null}; sessionDisposed={fixture.Bootstrap.Session?.IsDisposed}; path={fixture.Bootstrap.transform.parent?.name}/{fixture.Bootstrap.name}");
            }
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Day, Is.EqualTo(1));
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Minute, Is.Zero);
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(1));
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.False);
        }

        [Test]
        public void InvalidConfigFailsBeforeSessionCreation()
        {
            SetPrivateField(_config, "initialHour", 24);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed .* field 'initialHour'"));
            var bootstrap = CreateBootstrapWithReferences(_config, null, true);

            Assert.That(bootstrap.IsInitialized, Is.False);
            Assert.That(bootstrap.Session, Is.Null);
            Assert.That(bootstrap.InitializationError != null && bootstrap.InitializationError.Contains("Initial time"), Is.True, bootstrap.InitializationError);
        }

        [Test]
        public void MissingDayNightReferenceFailsWithoutSession()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed .* field 'dayNightCycle'"));
            var bootstrap = CreateBootstrapWithReferences(_config, null, true);

            Assert.That(bootstrap.IsInitialized, Is.False);
            Assert.That(bootstrap.Session, Is.Null);
            Assert.That(bootstrap.InitializationError != null && bootstrap.InitializationError.Contains("DayNightCycle reference is missing"), Is.True, bootstrap.InitializationError);
        }

        [Test]
        public void DisableAndReenableCreatesDisposedOldSessionAndFreshConfiguredSession()
        {
            var fixture = CreateFixture("Village");
            var firstSession = fixture.Bootstrap.Session;
            Assert.That(firstSession.SetPaused(true), Is.True);
            Assert.That(firstSession.CurrentSnapshot.IsPaused, Is.True);

            InvokePrivate(fixture.Bootstrap, "OnDisable");
            fixture.Bootstrap.gameObject.SetActive(false);
            Assert.That(firstSession.IsDisposed, Is.True);
            Assert.That(fixture.Bootstrap.IsInitialized, Is.False);

            fixture.Bootstrap.gameObject.SetActive(true);
            fixture.Bootstrap.TryInitializeRuntime();
            if (!fixture.Bootstrap.IsInitialized)
            {
                Assert.Fail(
                    $"InitializationError={fixture.Bootstrap.InitializationError}; sceneCount={SceneManager.sceneCount}; " +
                    $"scene={SceneManager.GetActiveScene().name}; config={fixture.Bootstrap.WorldTimeConfig != null}; " +
                    $"dayNight={fixture.Bootstrap.DayNightCycle != null}; sessionNull={fixture.Bootstrap.Session == null}; sessionDisposed={fixture.Bootstrap.Session?.IsDisposed}; path={fixture.Bootstrap.transform.parent?.name}/{fixture.Bootstrap.name}");
            }
            Assert.That(fixture.Bootstrap.Session, Is.Not.SameAs(firstSession));
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.False);
        }

        [Test]
        public void DuplicateBootstrapIsRejectedWhileStableOwnerContinues()
        {
            var fixture = CreateFixture("Village");
            var ownerSession = fixture.Bootstrap.Session;

            var duplicateRoot = new GameObject("ZWorldRuntime");
            duplicateRoot.transform.SetParent(fixture.VillageRoot.transform, false);
            duplicateRoot.SetActive(false);
            var duplicate = duplicateRoot.AddComponent<WorldBootstrap>();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed .* field 'owner': Duplicate WorldBootstrap"));
            duplicateRoot.SetActive(true);
            duplicate.TryInitializeRuntime();

            Assert.That(fixture.Bootstrap.IsInitialized, Is.True);
            Assert.That(fixture.Bootstrap.Session, Is.SameAs(ownerSession));
            Assert.That(duplicate.IsInitialized, Is.False);
            Assert.That(duplicate.InitializationError != null && duplicate.InitializationError.Contains("Duplicate WorldBootstrap"), Is.True, duplicate.InitializationError);
        }

        [Test]
        public void AdditiveSceneStopsAdvancementAndCanRecoverAfterSingletonScene()
        {
            var fixture = CreateFixture("Village");
            var originalSession = fixture.Bootstrap.Session;
            var additiveScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Village.unity", OpenSceneMode.Additive);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(2));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed .* field 'unsupported-scene-combination'"));

            InvokePrivate(fixture.Bootstrap, "Update");
            Assert.That(fixture.Bootstrap.IsInitialized, Is.False);
            Assert.That(originalSession.IsDisposed, Is.True);
            Assert.That(fixture.Bootstrap.InitializationError != null && fixture.Bootstrap.InitializationError.Contains("one independent Village scene only"), Is.True, fixture.Bootstrap.InitializationError);

            EditorSceneManager.CloseScene(additiveScene, true);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(1));
            Assert.That(fixture.Bootstrap.TryInitializeRuntime(), Is.True, fixture.Bootstrap.InitializationError);
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
        }

        [Test]
        public void SessionRejectsConfiguredDisallowedScale()
        {
            SetPrivateField(_config, "allowedTimeScales", new[] { WorldTimeScale.One });
            var fixture = CreateFixture("Village");
            Assert.That(() => fixture.Bootstrap.Session.SetTimeScale(WorldTimeScale.Two),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(1));
        }

        [Test]
        public void FailedInitializationReleasesOwnerSlotForValidBootstrap()
        {
            SetPrivateField(_config, "initialHour", 24);
            var invalidRoot = new GameObject("ZWorldRuntime");
            invalidRoot.SetActive(false);
            var invalid = invalidRoot.AddComponent<WorldBootstrap>();
            SetPrivateField(invalid, "worldTimeConfig", _config);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed .* field 'initialHour'"));
            invalidRoot.SetActive(true);
            invalid.TryInitializeRuntime();

            Assert.That(invalid.IsInitialized, Is.False);
            Assert.That(invalid.InitializationError != null && invalid.InitializationError.Contains("Initial time"), Is.True, invalid.InitializationError);

            _config.ResetToDefaults();
            var fixture = CreateFixture("Village");

            if (!fixture.Bootstrap.IsInitialized)
            {
                Assert.Fail(
                    $"InitializationError={fixture.Bootstrap.InitializationError}; sceneCount={SceneManager.sceneCount}; " +
                    $"scene={SceneManager.GetActiveScene().name}; config={fixture.Bootstrap.WorldTimeConfig != null}; " +
                    $"dayNight={fixture.Bootstrap.DayNightCycle != null}; sessionNull={fixture.Bootstrap.Session == null}; sessionDisposed={fixture.Bootstrap.Session?.IsDisposed}; path={fixture.Bootstrap.transform.parent?.name}/{fixture.Bootstrap.name}");
            }
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Day, Is.EqualTo(1));
            Assert.That(fixture.Bootstrap.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
        }

        private WorldFixture CreateFixture(string sceneRootName)
        {
            var villageRoot = new GameObject(sceneRootName);
            var worldRuntime = new GameObject("WorldRuntime");
            worldRuntime.transform.SetParent(villageRoot.transform, false);
            var dayNightObject = new GameObject("DayNightCycle");
            dayNightObject.transform.SetParent(worldRuntime.transform, false);
            var dayNightCycle = dayNightObject.AddComponent<DayNightCycle>();

            var lightingRoot = new GameObject("Lighting");
            lightingRoot.transform.SetParent(villageRoot.transform, false);
            var lightObject = new GameObject("Directional Light");
            lightObject.transform.SetParent(lightingRoot.transform, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            light.transform.localEulerAngles = new Vector3(50f, 330f, 0f);
            light.color = new Color(1f, 0.93f, 0.82f);
            light.intensity = 1.25f;
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.67f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.31f, 0.24f);
            RenderSettings.reflectionIntensity = 0.65f;
            RenderSettings.fog = false;

            var nightFillObject = new GameObject("NightFill");
            nightFillObject.transform.SetParent(lightingRoot.transform, false);
            var nightFillLight = nightFillObject.AddComponent<Light>();
            nightFillLight.type = LightType.Directional;
            nightFillLight.shadows = LightShadows.None;
            nightFillLight.intensity = 0.42f;

            var nightLightsRoot = new GameObject("NightLights");
            nightLightsRoot.transform.SetParent(lightingRoot.transform, false);
            var bonfireLight = CreateLocalLight(nightLightsRoot.transform, "Bonfire Light", 12f);
            var lanternLight = CreateLocalLight(nightLightsRoot.transform, "Lantern Light", 8f);
            SetPrivateField(dayNightCycle, "directionalLight", light);
            SetPrivateField(dayNightCycle, "nightFillLight", nightFillLight);
            SetPrivateField(dayNightCycle, "localLights", new[] { bonfireLight, lanternLight });
            var debugCanvas = new GameObject("DebugCanvas");
            debugCanvas.transform.SetParent(villageRoot.transform, false);
            var debugView = debugCanvas.AddComponent<LifecycleDebugView>();
            var bootstrap = CreateBootstrapWithReferences(
                _config,
                dayNightCycle,
                true,
                worldRuntime.transform,
                debugView);
            return new WorldFixture(villageRoot, bootstrap, dayNightCycle, light, debugView);
        }

        private static Light CreateLocalLight(Transform parent, string name, float range)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        private static WorldBootstrap CreateBootstrapWithReferences(
            WorldTimeConfig config,
            DayNightCycle dayNightCycle,
            bool activate,
            Transform parent = null,
            MonoBehaviour runtimeDebugView = null)
        {
            var root = new GameObject("WorldRuntime");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.name = "WorldRuntimeBootstrap";
            }

            root.SetActive(false);
            var bootstrap = root.AddComponent<WorldBootstrap>();
            SetPrivateField(bootstrap, "worldTimeConfig", config);
            SetPrivateField(bootstrap, "dayNightCycle", dayNightCycle);
            SetPrivateField(bootstrap, "runtimeDebugView", runtimeDebugView);
            if (activate)
            {
                root.SetActive(true);
                bootstrap.TryInitializeRuntime();
            }

            return bootstrap;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException($"Field '{fieldName}' was not found on {target.GetType().Name}.");
            }

            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
            {
                throw new InvalidOperationException($"Method '{methodName}' was not found on {target.GetType().Name}.");
            }

            method.Invoke(target, null);
        }

        private sealed class WorldFixture
        {
            public WorldFixture(
                GameObject villageRoot,
                WorldBootstrap bootstrap,
                DayNightCycle dayNightCycle,
                Light light,
                LifecycleDebugView debugView)
            {
                VillageRoot = villageRoot;
                Bootstrap = bootstrap;
                DayNightCycle = dayNightCycle;
                Light = light;
                DebugView = debugView;
            }

            public GameObject VillageRoot { get; }
            public WorldBootstrap Bootstrap { get; }
            public DayNightCycle DayNightCycle { get; }
            public Light Light { get; }
            public LifecycleDebugView DebugView { get; }
        }

        private sealed class LifecycleDebugView : MonoBehaviour, IWorldRuntimeDebugView
        {
            public WorldRuntimeSession InitializedSession { get; private set; }
            public bool ConfigurationValid { get; set; } = true;
            public bool FailInitialize { get; set; }
            public bool IsShutdown { get; private set; }
            public string FailureField { get; private set; }

            public bool TryValidateConfiguration(out string fieldName, out string message)
            {
                if (ConfigurationValid)
                {
                    fieldName = null;
                    message = null;
                    return true;
                }

                fieldName = "authoritativeStatusText";
                message = "RuntimeDebugUI reference 'authoritativeStatusText' is missing.";
                return false;
            }

            public void Initialize(WorldRuntimeSession session, DayNightCycle dayNightCycle)
            {
                if (FailInitialize)
                {
                    throw new InvalidOperationException("Synthetic debug view initialization failure.");
                }

                InitializedSession = session;
                IsShutdown = false;
            }

            public void Shutdown()
            {
                InitializedSession = null;
                IsShutdown = true;
            }

            public void ShowInitializationFailure(string fieldName, string message)
            {
                FailureField = fieldName;
                IsShutdown = true;
            }
        }
    }
}






