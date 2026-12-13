using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Hearthvale.Core.Events;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class WorldRuntimeIntegrationTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string AdditiveFixtureSceneName = "WorldRuntimeAdditiveFixture";
        private const string TestHostSceneName = "WorldRuntimeTestHost";
        private const string RuntimePath = "Village/WorldRuntime";
        private const string DayNightPath = "Village/WorldRuntime/DayNightCycle";
        private const string DebugCanvasPath = "Village/DebugCanvas";
        private const string EventSystemPath = "Village/EventSystem";
        private const string DirectionalLightPath = "Village/Lighting/Directional Light";
        private const string NightFillLightPath = "Village/Lighting/NightFill";
        private const string BonfireLightPath = "Village/Lighting/NightLights/Bonfire Light";
        private const string LanternLightPath = "Village/Lighting/NightLights/Lantern Light";
        private const string RuntimePanelPath = "Village/DebugCanvas/RuntimePanel";

        [UnityTest]
        public IEnumerator VillageRuntimeStartsAtEightAndAdvancesWithUnscaledFrames()
        {
            VillageRuntime runtime = null;
            yield return LoadVillage(scene => runtime = InspectVillageRuntime(scene));

            Assert.That(runtime.Bootstrap.IsInitialized, Is.True, runtime.Bootstrap.InitializationError);
            Assert.That(runtime.Bootstrap.InitializationError, Is.Null);
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.Day, Is.EqualTo(1));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.Minute, Is.Zero);
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.False);
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.One));
            Assert.That(runtime.DebugUi.AuthoritativeStatusText, Is.EqualTo("AUTHORITATIVE | Day 1 | 08:00 | 1x"));
            Assert.That(runtime.DebugUi.PreviewStatusText, Is.EqualTo("PREVIEW | OFF"));
            Assert.That(runtime.DayNight.IsInitialized, Is.True);
            Assert.That(runtime.DayNight.IsPreviewActive, Is.False);
            Assert.That(runtime.NightFillLight.enabled, Is.True);
            Assert.That(runtime.NightFillLight.type, Is.EqualTo(LightType.Directional));
            Assert.That(runtime.NightFillLight.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(runtime.NightFillLight.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(runtime.BonfireLight.enabled, Is.False);
            Assert.That(runtime.LanternLight.enabled, Is.False);

            AssertVisualSampleMatches(runtime.Config, runtime.DayNight, runtime.Config.InitialTotalGameSeconds);
            var initialDirection = runtime.DirectionalLight.transform.localRotation;

            var initialTotalSeconds = runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds;
            var lastUnscaledDelta = 0f;
            for (var frame = 0; frame < 8; frame++)
            {
                yield return null;
                lastUnscaledDelta = Time.unscaledDeltaTime;
            }

            Assert.That(lastUnscaledDelta, Is.GreaterThan(0f),
                "The PlayMode runtime was not driven by a positive unscaled frame delta.");
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds,
                Is.GreaterThan(initialTotalSeconds));
            AssertVisualSampleMatches(runtime.Config, runtime.DayNight,
                runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds);
            Assert.That(Quaternion.Angle(runtime.DirectionalLight.transform.localRotation, initialDirection),
                Is.LessThan(0.01f), "Time advancement must not rotate the fixed main light.");
        }

        [UnityTest]
        public IEnumerator DebugButtonsDrivePauseResumeAndOneTwoFourTimesScale()
        {
            VillageRuntime runtime = null;
            yield return LoadVillage(scene => runtime = InspectVillageRuntime(scene));

            var pauseButton = RequireButton(runtime.Root, "PauseResumeButton");
            var speedOneButton = RequireButton(runtime.Root, "Speed1xButton");
            var speedTwoButton = RequireButton(runtime.Root, "Speed2xButton");
            var speedFourButton = RequireButton(runtime.Root, "Speed4xButton");
            var speedTenButton = RequireButton(runtime.Root, "Speed10xButton");
            Assert.That(speedOneButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("1x"));
            Assert.That(speedTwoButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("2x"));
            Assert.That(speedFourButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("4x"));
            Assert.That(speedTenButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("10x"));

            speedTwoButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.Two));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(2));
            Assert.That(runtime.DebugUi.AuthoritativeStatusText, Does.EndWith("| 2x"));

            speedFourButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.Four));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(4));
            Assert.That(runtime.DebugUi.AuthoritativeStatusText, Does.EndWith("| 4x"));

            speedOneButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.One));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(1));
            Assert.That(runtime.DebugUi.AuthoritativeStatusText, Does.EndWith("| 1x"));

            speedTenButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.Ten));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(10));
            Assert.That(runtime.DebugUi.AuthoritativeStatusText, Does.EndWith("| 10x"));

            speedOneButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.One));

            pauseButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.True);

            Assert.That(RequireTmpText(runtime.Root, "PauseResumeButton/Label").text, Is.EqualTo("Resume"));

            var pausedTotalSeconds = runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds;
            yield return null;
            yield return null;
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds,
                Is.EqualTo(pausedTotalSeconds).Within(1e-9d));

            pauseButton.onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.False);
            Assert.That(RequireTmpText(runtime.Root, "PauseResumeButton/Label").text, Is.EqualTo("Pause"));

            var resumedTotalSeconds = runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds;
            yield return null;
            yield return null;
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds,
                Is.GreaterThan(resumedTotalSeconds));
        }

        [UnityTest]
        public IEnumerator PreviewButtonsReplacePreviewAndPreserveAuthoritativeState()
        {
            VillageRuntime runtime = null;
            yield return LoadVillage(scene => runtime = InspectVillageRuntime(scene));

            var minuteEvents = 0;
            using (runtime.Bootstrap.Session.Subscribe<GameMinuteChanged>(_ => minuteEvents++))
            {
                RequireButton(runtime.Root, "Speed2xButton").onClick.Invoke();
                RequireButton(runtime.Root, "PauseResumeButton").onClick.Invoke();
                Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.True);
                Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.Two));

                var authoritativeSeconds = runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds;
                var authoritativeScale = runtime.Bootstrap.Session.CurrentSnapshot.TimeScale;
                var eventCountAtPreviewStart = minuteEvents;
                var exitPreviewButton = RequireButton(runtime.Root, "ExitPreviewButton");
                Assert.That(exitPreviewButton.interactable, Is.False);

                AssertPreviewButton(runtime, "PreviewMidnightButton", 0);
                AssertPreviewButton(runtime, "PreviewDawnButton", 6);
                AssertPreviewButton(runtime, "PreviewNoonButton", 12);
                AssertPreviewButton(runtime, "PreviewDuskButton", 18);

                Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds,
                    Is.EqualTo(authoritativeSeconds).Within(1e-9d));
                Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.True);
                Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(authoritativeScale));
                Assert.That(minuteEvents, Is.EqualTo(eventCountAtPreviewStart),
                    "Visual preview published a synthetic authoritative time boundary event.");
                Assert.That(exitPreviewButton.interactable, Is.True);

                exitPreviewButton.onClick.Invoke();
                Assert.That(runtime.DayNight.IsPreviewActive, Is.False);
                Assert.That(runtime.DebugUi.PreviewStatusText, Is.EqualTo("PREVIEW | OFF"));
                Assert.That(exitPreviewButton.interactable, Is.False);
                AssertVisualSampleMatches(runtime.Config, runtime.DayNight, authoritativeSeconds);
                Assert.That(runtime.DayNight.LocalLights.All(light => !light.enabled), Is.True);

                yield return null;
                yield return null;
                Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds,
                    Is.EqualTo(authoritativeSeconds).Within(1e-9d));
                Assert.That(minuteEvents, Is.EqualTo(eventCountAtPreviewStart));
            }

            RequireButton(runtime.Root, "PauseResumeButton").onClick.Invoke();
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.False);
            var resumedSeconds = runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds;
            yield return null;
            yield return null;
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds, Is.GreaterThan(resumedSeconds));
        }

        [UnityTest]
        public IEnumerator VillageUnloadReloadDisposesOldSubscriptionsAndRestoresBaseline()
        {
            VillageRuntime firstRuntime = null;
            yield return LoadVillage(scene => firstRuntime = InspectVillageRuntime(scene));

            // Runtime applies Day 1 08:00 during OnEnable. Disable it once so the
            // baseline can be captured from the serialized EditMode scene state,
            // which is the state DayNightCycle owns and must restore on Shutdown.
            firstRuntime.Bootstrap.gameObject.SetActive(false);
            Assert.That(firstRuntime.DayNight.IsInitialized, Is.False);
            var baselines = CaptureBaseline(firstRuntime.DirectionalLight, firstRuntime.DayNight);
            firstRuntime.Bootstrap.gameObject.SetActive(true);
            if (!firstRuntime.Bootstrap.IsInitialized)
            {
                Assert.Fail(firstRuntime.Bootstrap.InitializationError);
            }

            var firstSession = firstRuntime.Bootstrap.Session;
            var firstBus = GetPrivateField<TypedEventBus>(firstSession, "_eventBus");
            var firstUi = firstRuntime.DebugUi;
            var oldEventCalls = 0;
            var oldSubscription = firstSession.Subscribe<GameMinuteChanged>(_ => oldEventCalls++);

            RequireButton(firstRuntime.Root, "PreviewMidnightButton").onClick.Invoke();
            Assert.That(firstRuntime.DayNight.IsPreviewActive, Is.True);
            yield return null;
            Assert.That(Quaternion.Angle(baselines.LightRotation,
                firstRuntime.DirectionalLight.transform.localRotation), Is.LessThan(0.1f),
                "Preview must not rotate the fixed main light.");
            Assert.That(firstRuntime.DayNight.LocalLights.All(light => light.enabled), Is.True);
            var firstLocalLights = firstRuntime.DayNight.LocalLights;
            for (var index = 0; index < firstLocalLights.Length; index++)
            {
                var localLight = firstLocalLights[index];
                localLight.color = new Color(0.17f + index * 0.11f, 0.29f, 0.43f, 1f);
                localLight.intensity = 20f + index;
                localLight.range = 40f + index;
                localLight.shadows = LightShadows.Hard;
                localLight.shadowStrength = 0.64f;
            }

            var firstNightFill = firstRuntime.NightFillLight;
            firstNightFill.enabled = false;
            firstNightFill.type = LightType.Point;
            firstNightFill.transform.localRotation = Quaternion.Euler(12f, 34f, 56f);
            firstNightFill.color = new Color(0.22f, 0.31f, 0.47f, 1f);
            firstNightFill.intensity = 0.91f;
            firstNightFill.shadows = LightShadows.Hard;
            firstNightFill.shadowStrength = 0.58f;

            firstRuntime.Bootstrap.gameObject.SetActive(false);
            Assert.That(firstSession.IsDisposed, Is.True);
            Assert.That(firstUi.IsInitialized, Is.False);
            Assert.That(firstUi.Session, Is.Null);
            Assert.That(firstUi.AuthoritativeStatusText, Is.EqualTo("AUTHORITATIVE | OFFLINE"));
            Assert.That(firstRuntime.DayNight.IsInitialized, Is.False);
            AssertBaselineRestored(firstRuntime.DirectionalLight, firstRuntime.DayNight, baselines);

            firstRuntime.Bootstrap.gameObject.SetActive(true);
            if (!firstRuntime.Bootstrap.IsInitialized)
            {
                Assert.Fail(firstRuntime.Bootstrap.InitializationError);
            }

            var restartedSession = firstRuntime.Bootstrap.Session;
            Assert.That(restartedSession, Is.Not.SameAs(firstSession));
            Assert.That(firstRuntime.DebugUi.Session, Is.SameAs(restartedSession));
            oldSubscription.Dispose();
            AssertVisualSampleMatches(firstRuntime.Config, firstRuntime.DayNight,
                firstRuntime.Config.InitialTotalGameSeconds);

            var eventCallsBeforeUnload = oldEventCalls;
            yield return UnloadSceneIfLoaded(VillageScenePath);
            Assert.That(firstSession.IsDisposed, Is.True);
            Assert.That(restartedSession.IsDisposed, Is.True);

            VillageRuntime secondRuntime = null;
            yield return LoadVillage(scene => secondRuntime = InspectVillageRuntime(scene));

            Assert.That(secondRuntime.Bootstrap, Is.Not.SameAs(firstRuntime.Bootstrap));
            Assert.That(secondRuntime.DebugUi, Is.Not.SameAs(firstUi));
            Assert.That(secondRuntime.DayNight, Is.Not.SameAs(firstRuntime.DayNight));
            Assert.That(secondRuntime.Bootstrap.Session, Is.Not.SameAs(restartedSession));
            Assert.That(secondRuntime.Bootstrap.Session.CurrentSnapshot.Day, Is.EqualTo(1));
            Assert.That(secondRuntime.Bootstrap.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
            AssertVisualSampleMatches(secondRuntime.Config, secondRuntime.DayNight,
                secondRuntime.Config.InitialTotalGameSeconds);
            Assert.That(secondRuntime.NightFillLight.enabled, Is.True);
            Assert.That(secondRuntime.NightFillLight.type, Is.EqualTo(LightType.Directional));
            Assert.That(secondRuntime.NightFillLight.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(secondRuntime.NightFillLight.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(secondRuntime.DayNight.LocalLights.All(light => !light.enabled), Is.True);
            Assert.That(Quaternion.Angle(secondRuntime.DirectionalLight.transform.localRotation,
                baselines.LightRotation), Is.LessThan(0.01f),
                "Scene reload must restore the fixed main-light direction.");

            var secondUiText = secondRuntime.DebugUi.AuthoritativeStatusText;
            Assert.Throws<ObjectDisposedException>(() => firstSession.SetPaused(true));
            Assert.Throws<ObjectDisposedException>(() =>
                firstBus.Publish(new GameMinuteChanged(firstSession.CurrentSnapshot)));
            Assert.That(secondRuntime.DebugUi.AuthoritativeStatusText, Is.EqualTo(secondUiText));

            var secondInitialSeconds = secondRuntime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds;
            yield return null;
            yield return null;
            Assert.That(secondRuntime.Bootstrap.Session.CurrentSnapshot.TotalGameSeconds,
                Is.GreaterThan(secondInitialSeconds));
            Assert.That(oldEventCalls, Is.EqualTo(eventCallsBeforeUnload));
        }

        [UnityTest]
        public IEnumerator MissingConfigFailsBeforeSessionAndShowsFieldPath()
        {
            VillageRuntime runtime = null;
            yield return LoadVillage(scene => runtime = InspectVillageRuntime(scene));

            var previousSession = runtime.Bootstrap.Session;
            Assert.That(previousSession, Is.Not.Null);
            SetPrivateField(runtime.Bootstrap, "worldTimeConfig", null);
            runtime.Bootstrap.gameObject.SetActive(false);
            Assert.That(previousSession.IsDisposed, Is.True);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed at 'Village/WorldRuntime', field 'worldTimeConfig': WorldTimeConfig reference is missing\."));
            runtime.Bootstrap.gameObject.SetActive(true);

            Assert.That(runtime.Bootstrap.IsInitialized, Is.False);
            Assert.That(runtime.Bootstrap.Session, Is.Null);
            Assert.That(runtime.Bootstrap.InitializationError, Does.Contain("WorldTimeConfig reference is missing"));
            Assert.That(runtime.DebugUi.IsInitialized, Is.False);
            Assert.That(runtime.DebugUi.Session, Is.Null);
            Assert.That(runtime.DebugUi.AuthoritativeStatusText,
                Is.EqualTo("AUTHORITATIVE | INITIALIZATION FAILED | worldTimeConfig"));
            Assert.That(runtime.DebugUi.PreviewStatusText, Is.EqualTo("PREVIEW | OFF"));
            Assert.That(previousSession.IsDisposed, Is.True);
            Assert.That(runtime.DayNight.IsInitialized, Is.False);
            Assert.That(UnityEngine.Object.FindObjectsOfType<WorldBootstrap>(true), Has.Length.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator AdditiveSceneIsRejectedBeforeCompetingRuntimeOwner()
        {
            VillageRuntime runtime = null;
            yield return LoadVillage(scene => runtime = InspectVillageRuntime(scene));

            var activeSession = runtime.Bootstrap.Session;
            Assert.That(activeSession, Is.Not.Null);
            var additiveScene = SceneManager.CreateScene(AdditiveFixtureSceneName);
            Assert.That(additiveScene.IsValid() && additiveScene.isLoaded, Is.True);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                @"\[WorldBootstrap\] Initialization failed at 'Village/WorldRuntime', field 'unsupported-scene-combination': WorldBootstrap supports one independent Village scene only"));
            yield return null;

            Assert.That(runtime.Bootstrap.IsInitialized, Is.False);
            Assert.That(runtime.Bootstrap.Session, Is.Null);
            Assert.That(runtime.Bootstrap.InitializationError, Does.Contain("one independent Village scene only"));
            Assert.That(activeSession.IsDisposed, Is.True);
            Assert.That(runtime.DebugUi.AuthoritativeStatusText, Is.EqualTo("AUTHORITATIVE | INITIALIZATION FAILED | unsupported-scene-combination"));
            Assert.That(runtime.DayNight.IsInitialized, Is.False);
            Assert.That(UnityEngine.Object.FindObjectsOfType<WorldBootstrap>(true), Has.Length.EqualTo(1));

            yield return SceneManager.UnloadSceneAsync(additiveScene);
            Assert.That(runtime.Bootstrap.TryInitializeRuntime(), Is.True, runtime.Bootstrap.InitializationError);
            Assert.That(runtime.Bootstrap.IsInitialized, Is.True);
            Assert.That(runtime.Bootstrap.Session, Is.Not.SameAs(activeSession));
        }

        [UnityTearDown]
        public IEnumerator TearDownRuntimeScenes()
        {
            yield return UnloadSceneIfLoaded(AdditiveFixtureSceneName);
            yield return UnloadSceneIfLoaded(VillageScenePath);
        }

        private static IEnumerator LoadVillage(Action<Scene> loaded)
        {
            yield return UnloadSceneIfLoaded(AdditiveFixtureSceneName);
            yield return UnloadSceneIfLoaded(VillageScenePath);

            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null, "Village load operation was not created.");
            yield return operation;

            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            loaded(scene);
        }

        private static IEnumerator UnloadSceneIfLoaded(string scenePathOrName)
        {
            var scene = SceneManager.GetSceneByPath(scenePathOrName);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = SceneManager.GetSceneByName(scenePathOrName);
            }

            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    var host = SceneManager.CreateScene(TestHostSceneName);
                    Assert.That(host.IsValid() && host.isLoaded, Is.True,
                        "Could not create the PlayMode scene-isolation host.");
                    SceneManager.SetActiveScene(host);
                }

                var operation = SceneManager.UnloadSceneAsync(scene);
                Assert.That(operation, Is.Not.Null, $"Could not unload scene '{scenePathOrName}'.");
                yield return operation;
            }
        }

        private static VillageRuntime InspectVillageRuntime(Scene scene)
        {
            Assert.That(scene.path, Is.EqualTo(VillageScenePath));
            var roots = scene.GetRootGameObjects();
            Assert.That(roots, Has.Length.EqualTo(1));
            var root = roots[0].transform;
            Assert.That(root.name, Is.EqualTo("Village"));

            var runtimePath = FindRequired(root, RuntimePath);
            var dayNightPath = FindRequired(root, DayNightPath);
            var debugCanvas = FindRequired(root, DebugCanvasPath);
            var eventSystemPath = FindRequired(root, EventSystemPath);
            var directionalLight = FindRequired(root, DirectionalLightPath).GetComponent<Light>();
            var nightFillLight = FindRequired(root, NightFillLightPath).GetComponent<Light>();
            var bonfireLight = FindRequired(root, BonfireLightPath).GetComponent<Light>();
            var lanternLight = FindRequired(root, LanternLightPath).GetComponent<Light>();

            var bootstraps = root.GetComponentsInChildren<WorldBootstrap>(true);
            var cycles = root.GetComponentsInChildren<DayNightCycle>(true);
            var debugViews = root.GetComponentsInChildren<RuntimeDebugUI>(true);
            var eventSystems = root.GetComponentsInChildren<EventSystem>(true);
            var sceneLights = root.GetComponentsInChildren<Light>(true);
            Assert.That(bootstraps, Has.Length.EqualTo(1), "Village must have exactly one WorldBootstrap.");
            Assert.That(cycles, Has.Length.EqualTo(1), "Village must have exactly one DayNightCycle.");
            Assert.That(debugViews, Has.Length.EqualTo(1), "Village must have exactly one RuntimeDebugUI.");
            Assert.That(eventSystems, Has.Length.EqualTo(1), "Village must have exactly one EventSystem.");
            Assert.That(sceneLights, Has.Length.EqualTo(4), "Village must contain exactly four approved Lights.");
            Assert.That(eventSystems[0].GetComponent<InputSystemUIInputModule>(), Is.Not.Null);
            Assert.That(runtimePath.GetComponent<WorldBootstrap>(), Is.SameAs(bootstraps[0]));
            Assert.That(dayNightPath.GetComponent<DayNightCycle>(), Is.SameAs(cycles[0]));
            Assert.That(debugCanvas.GetComponent<RuntimeDebugUI>(), Is.SameAs(debugViews[0]));
            Assert.That(eventSystemPath.GetComponent<EventSystem>(), Is.SameAs(eventSystems[0]));
            Assert.That(directionalLight, Is.Not.Null);
            Assert.That(nightFillLight, Is.Not.Null);
            Assert.That(bonfireLight, Is.Not.Null);
            Assert.That(lanternLight, Is.Not.Null);
            Assert.That(nightFillLight.type, Is.EqualTo(LightType.Directional));
            Assert.That(nightFillLight.enabled, Is.True);
            Assert.That(nightFillLight.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(nightFillLight.intensity, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(bonfireLight.type, Is.EqualTo(LightType.Point));
            Assert.That(lanternLight.type, Is.EqualTo(LightType.Point));
            Assert.That(cycles[0].DirectionalLight, Is.SameAs(directionalLight));
            Assert.That(cycles[0].NightFillLight, Is.SameAs(nightFillLight));
            Assert.That(cycles[0].LocalLights, Has.Length.EqualTo(2));
            Assert.That(cycles[0].LocalLights[0], Is.SameAs(bonfireLight));
            Assert.That(cycles[0].LocalLights[1], Is.SameAs(lanternLight));

            return new VillageRuntime(
                scene,
                root,
                bootstraps[0],
                cycles[0],
                debugViews[0],
                directionalLight,
                nightFillLight,
                bonfireLight,
                lanternLight);
        }

        private static void AssertPreviewButton(VillageRuntime runtime, string buttonName, int expectedHour)
        {
            var button = RequireButton(runtime.Root, buttonName);
            button.onClick.Invoke();
            Assert.That(runtime.DayNight.IsPreviewActive, Is.True);
            Assert.That(runtime.DayNight.PreviewHour, Is.EqualTo(expectedHour));
            Assert.That(runtime.DebugUi.PreviewStatusText,
                Is.EqualTo($"PREVIEW | {expectedHour:00}:00"));
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.IsPaused, Is.True);
            Assert.That(runtime.Bootstrap.Session.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.Two));
            AssertVisualSampleMatches(runtime.Config, runtime.DayNight,
                expectedHour * WorldTimeConstants.SecondsPerHour);
        }

        private static void AssertVisualSampleMatches(
            WorldTimeConfig config,
            DayNightCycle dayNight,
            double totalGameSeconds)
        {
            var expected = config.EvaluateVisualSample(totalGameSeconds);
            var actual = dayNight.CurrentVisualSample;
            Assert.That(actual.Hour, Is.EqualTo(expected.Hour).Within(0.0001f));
            Assert.That(Quaternion.Angle(Quaternion.Euler(actual.SunEuler),
                Quaternion.Euler(expected.SunEuler)), Is.LessThan(0.01f));
            AssertColor(actual.SunColor, expected.SunColor);
            Assert.That(actual.SunIntensity, Is.EqualTo(expected.SunIntensity).Within(0.0001f));
            AssertColor(actual.AmbientSky, expected.AmbientSky);
            AssertColor(actual.AmbientEquator, expected.AmbientEquator);
            AssertColor(actual.AmbientGround, expected.AmbientGround);
            Assert.That(actual.LocalLightIntensity,
                Is.EqualTo(expected.LocalLightIntensity).Within(0.0001f));

            var nightFill = dayNight.NightFillLight;
            Assert.That(nightFill, Is.Not.Null);
            Assert.That(nightFill.enabled, Is.True);
            Assert.That(nightFill.type, Is.EqualTo(LightType.Directional));
            Assert.That(nightFill.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(nightFill.intensity, Is.EqualTo(0.3f).Within(0.0001f));

            var localLights = dayNight.LocalLights;
            Assert.That(localLights, Has.Length.EqualTo(2));
            foreach (var localLight in localLights)
            {
                Assert.That(localLight, Is.Not.Null);
                if (expected.LocalLightIntensity <= 0.001f)
                {
                    Assert.That(localLight.enabled, Is.False);
                }
                else
                {
                    Assert.That(localLight.enabled, Is.True);
                    Assert.That(localLight.intensity, Is.GreaterThan(0f));
                }
            }
        }

        private static RuntimeBaseline CaptureBaseline(Light light, DayNightCycle dayNight)
        {
            Assert.That(light, Is.Not.Null);
            Assert.That(dayNight, Is.Not.Null);
            var nightFillBaseline = NightFillPresentationBaseline.Capture(dayNight.NightFillLight);
            var localLights = dayNight.LocalLights;
            var localLightBaselines = new LocalLightBaseline[localLights.Length];
            for (var index = 0; index < localLights.Length; index++)
            {
                localLightBaselines[index] = LocalLightBaseline.Capture(localLights[index]);
            }

            return new RuntimeBaseline(
                light.transform.localRotation,
                light.color,
                light.intensity,
                light.shadowStrength,
                nightFillBaseline,
                RenderSettings.sun,
                RenderSettings.ambientMode,
                RenderSettings.ambientSkyColor,
                RenderSettings.ambientEquatorColor,
                RenderSettings.ambientGroundColor,
                RenderSettings.reflectionIntensity,
                RenderSettings.fog,
                localLightBaselines);
        }

        private static void AssertBaselineRestored(
            Light light,
            DayNightCycle dayNight,
            RuntimeBaseline baseline)
        {
            Assert.That(light, Is.Not.Null);
            Assert.That(dayNight, Is.Not.Null);
            Assert.That(Quaternion.Angle(light.transform.localRotation, baseline.LightRotation), Is.LessThan(0.01f));
            AssertColor(light.color, baseline.LightColor);
            Assert.That(light.intensity, Is.EqualTo(baseline.LightIntensity).Within(0.0001f));
            Assert.That(light.shadowStrength, Is.EqualTo(baseline.ShadowStrength).Within(0.0001f));
            AssertNightFillMatchesBaseline(dayNight.NightFillLight, baseline.NightFill);
            Assert.That(RenderSettings.sun, Is.SameAs(baseline.RenderSun));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(baseline.AmbientMode));
            AssertColor(RenderSettings.ambientSkyColor, baseline.AmbientSky);
            AssertColor(RenderSettings.ambientEquatorColor, baseline.AmbientEquator);
            AssertColor(RenderSettings.ambientGroundColor, baseline.AmbientGround);
            Assert.That(RenderSettings.reflectionIntensity, Is.EqualTo(baseline.ReflectionIntensity).Within(0.0001f));
            Assert.That(RenderSettings.fog, Is.EqualTo(baseline.Fog));

            var localLights = dayNight.LocalLights;
            Assert.That(localLights, Has.Length.EqualTo(baseline.LocalLights.Length));
            for (var index = 0; index < localLights.Length; index++)
            {
                AssertLocalLightMatchesBaseline(localLights[index], baseline.LocalLights[index]);
            }
        }

        private static void AssertNightFillMatchesBaseline(
            Light light,
            NightFillPresentationBaseline baseline)
        {
            Assert.That(light, Is.Not.Null);
            Assert.That(light.enabled, Is.EqualTo(baseline.Enabled));
            Assert.That(light.type, Is.EqualTo(baseline.Type));
            Assert.That(Quaternion.Angle(light.transform.localRotation, baseline.LocalRotation), Is.LessThan(0.01f));
            AssertColor(light.color, baseline.Color);
            Assert.That(light.intensity, Is.EqualTo(baseline.Intensity).Within(0.0001f));
            Assert.That(light.shadows, Is.EqualTo(baseline.Shadows));
            Assert.That(light.shadowStrength, Is.EqualTo(baseline.ShadowStrength).Within(0.0001f));
        }

        private static void AssertLocalLightMatchesBaseline(Light light, LocalLightBaseline baseline)
        {
            Assert.That(light, Is.Not.Null);
            Assert.That(light.enabled, Is.EqualTo(baseline.Enabled));
            AssertColor(light.color, baseline.Color);
            Assert.That(light.intensity, Is.EqualTo(baseline.Intensity).Within(0.0001f));
            Assert.That(light.range, Is.EqualTo(baseline.Range).Within(0.0001f));
            Assert.That(light.shadows, Is.EqualTo(baseline.Shadows));
            Assert.That(light.shadowStrength, Is.EqualTo(baseline.ShadowStrength).Within(0.0001f));
        }

        private static void AssertColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.0001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.0001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.0001f));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(0.0001f));
        }

        private static Button RequireButton(Transform root, string buttonName)
        {
            var button = FindRequired(root, RuntimePanelPath + "/" + buttonName).GetComponent<Button>();
            Assert.That(button, Is.Not.Null, $"Button '{buttonName}' is missing.");
            return button;
        }

        private static TMP_Text RequireTmpText(Transform root, string relativePath)
        {
            var text = FindRequired(root, RuntimePanelPath + "/" + relativePath).GetComponent<TMP_Text>();
            Assert.That(text, Is.Not.Null, $"TMP text '{relativePath}' is missing.");
            return text;
        }

        private static Transform FindRequired(Transform root, string path)
        {
            var parts = path.Split('/');
            if (parts[0] != root.name)
            {
                Assert.Fail($"Path '{path}' does not start at root '{root.name}'.");
            }

            var current = root;
            for (var index = 1; current != null && index < parts.Length; index++)
            {
                current = current.Find(parts[index]);
            }

            Assert.That(current, Is.Not.Null, $"Required scene path is missing: {path}");
            return current;
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found on {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private sealed class VillageRuntime
        {
            public VillageRuntime(
                Scene scene,
                Transform root,
                WorldBootstrap bootstrap,
                DayNightCycle dayNight,
                RuntimeDebugUI debugUi,
                Light directionalLight,
                Light nightFillLight,
                Light bonfireLight,
                Light lanternLight)
            {
                Scene = scene;
                Root = root;
                Bootstrap = bootstrap;
                DayNight = dayNight;
                DebugUi = debugUi;
                DirectionalLight = directionalLight;
                NightFillLight = nightFillLight;
                BonfireLight = bonfireLight;
                LanternLight = lanternLight;
            }

            public Scene Scene { get; }
            public Transform Root { get; }
            public WorldBootstrap Bootstrap { get; }
            public DayNightCycle DayNight { get; }
            public RuntimeDebugUI DebugUi { get; }
            public Light DirectionalLight { get; }
            public Light NightFillLight { get; }
            public Light BonfireLight { get; }
            public Light LanternLight { get; }
            public WorldTimeConfig Config => Bootstrap.WorldTimeConfig;
        }

        private readonly struct LocalLightBaseline
        {
            private LocalLightBaseline(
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

            public static LocalLightBaseline Capture(Light light)
            {
                return new LocalLightBaseline(
                    light.enabled,
                    light.color,
                    light.intensity,
                    light.range,
                    light.shadows,
                    light.shadowStrength);
            }
        }

        private readonly struct NightFillPresentationBaseline
        {
            private NightFillPresentationBaseline(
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

            public static NightFillPresentationBaseline Capture(Light light)
            {
                Assert.That(light, Is.Not.Null);
                return new NightFillPresentationBaseline(
                    light.enabled,
                    light.type,
                    light.transform.localRotation,
                    light.color,
                    light.intensity,
                    light.shadows,
                    light.shadowStrength);
            }
        }

        private sealed class RuntimeBaseline
        {
            public RuntimeBaseline(
                Quaternion lightRotation,
                Color lightColor,
                float lightIntensity,
                float shadowStrength,
                NightFillPresentationBaseline nightFill,
                Light renderSun,
                AmbientMode ambientMode,
                Color ambientSky,
                Color ambientEquator,
                Color ambientGround,
                float reflectionIntensity,
                bool fog,
                LocalLightBaseline[] localLights)
            {
                LightRotation = lightRotation;
                LightColor = lightColor;
                LightIntensity = lightIntensity;
                ShadowStrength = shadowStrength;
                NightFill = nightFill;
                RenderSun = renderSun;
                AmbientMode = ambientMode;
                AmbientSky = ambientSky;
                AmbientEquator = ambientEquator;
                AmbientGround = ambientGround;
                ReflectionIntensity = reflectionIntensity;
                Fog = fog;
                LocalLights = localLights;
            }

            public Quaternion LightRotation { get; }
            public Color LightColor { get; }
            public float LightIntensity { get; }
            public float ShadowStrength { get; }
            public NightFillPresentationBaseline NightFill { get; }
            public Light RenderSun { get; }
            public AmbientMode AmbientMode { get; }
            public Color AmbientSky { get; }
            public Color AmbientEquator { get; }
            public Color AmbientGround { get; }
            public float ReflectionIntensity { get; }
            public bool Fog { get; }
            public LocalLightBaseline[] LocalLights { get; }
        }
    }
}
