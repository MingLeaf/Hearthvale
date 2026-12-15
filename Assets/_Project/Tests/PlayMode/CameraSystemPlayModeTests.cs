using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class CameraSystemPlayModeTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";



        [UnityTest]
        public IEnumerator DefaultResidentModeGivesMovementAuthorityOnlyToPlayer()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var player = FindPlayer();
            yield return WaitFrames(10);

            Assert.That(controller.IsInitialized, Is.True, controller.InitializationError);
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(player.ControlEnabled, Is.True);
            Assert.That(player.InputReader.InputEnabled, Is.True);
            Assert.That(controller.InputReader.ObserverInputEnabled, Is.False);
            Assert.That(controller.InputReader.ModeControlEnabled, Is.True);
            Assert.That(Object.FindObjectsOfType<CameraSystemController>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<Camera>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<AudioListener>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<EventSystem>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<WorldBootstrap>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<PlayerController>(true), Has.Length.EqualTo(1));
        }



        [UnityTest]
        public IEnumerator WorldTimeControlStateSurvivesTransitionsAndRunningCalendarUsesConsumedDelta()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var world = Object.FindObjectOfType<WorldBootstrap>(true);
            var config = world.WorldTimeConfig;
            var session = world.Session;
            yield return WaitFrames(10);

            Assert.That(session.SetTimeScale(WorldTimeScale.Four), Is.True);
            if (!session.IsPaused)
            {
                Assert.That(session.SetPaused(true), Is.True);
            }

            Assert.That(session.SetPaused(false), Is.True);
            var runningBefore = session.CurrentSnapshot;
            var consumedSimulationSeconds = 0d;
            var lastFrameIndex = session.SimulationFrameIndex;
            Assert.That(controller.RequestToggle(), Is.True);
            var runningDeadline = Time.realtimeSinceStartup + controller.Rig.Config.TransitionDuration + 2f;
            while (controller.Phase != CameraTransitionPhase.StableObserver && Time.realtimeSinceStartup < runningDeadline)
            {
                yield return null;
                if (session.SimulationFrameIndex > lastFrameIndex)
                {
                    consumedSimulationSeconds += session.LastSimulationDeltaSeconds;
                    lastFrameIndex = session.SimulationFrameIndex;
                }
            }

            var runningAfter = session.CurrentSnapshot;
            var expectedCalendarAdvance = consumedSimulationSeconds * config.GameSecondsPerRealSecond;
            var actualCalendarAdvance = runningAfter.TotalGameSeconds - runningBefore.TotalGameSeconds;
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));
            Assert.That(runningAfter.IsPaused, Is.False);
            Assert.That(runningAfter.TimeScale, Is.EqualTo(WorldTimeScale.Four));
            Assert.That(actualCalendarAdvance, Is.GreaterThan(0d));
            Assert.That(actualCalendarAdvance, Is.EqualTo(expectedCalendarAdvance).Within(0.05d));

            Assert.That(session.SetPaused(true), Is.True);
            var pausedBefore = session.CurrentSnapshot;
            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableResident, controller.Rig.Config.TransitionDuration + 0.5f);
            yield return new WaitForSeconds(0.25f);
            var pausedAfter = session.CurrentSnapshot;
            Assert.That(pausedAfter.IsPaused, Is.True);
            Assert.That(pausedAfter.TimeScale, Is.EqualTo(WorldTimeScale.Four));
            Assert.That(pausedAfter.TotalGameSeconds, Is.EqualTo(pausedBefore.TotalGameSeconds));
            Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.0001f));
        }


        [UnityTest]
        public IEnumerator InvalidConfigurationFailsClosedAndCanRecoverWithoutLosingCameraSystem()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var player = FindPlayer();
            var config = controller.Rig.Config;
            var modePanel = GameObject.Find("Village/DebugCanvas/ModePanel");
            var modeStatus = modePanel.transform.Find("ModeStatus").GetComponent<TMPro.TMP_Text>();
            yield return WaitFrames(10);

            var originalFarClip = config.FarClipPlane;
            SetPrivateField(config, "farClipPlane", 0.1f);
            SetPrivateField(controller, "_initialized", false);
            LogAssert.Expect(LogType.Error, new Regex("\\[CameraSystemController\\].*farClipPlane.*"));
            Assert.That(controller.TryInitialize(), Is.False);
            Assert.That(controller.InitializationFailed, Is.True);
            Assert.That(player.ControlEnabled, Is.False);
            Assert.That(controller.InputReader.ObserverInputEnabled, Is.False);
            Assert.That(controller.InputReader.ModeControlEnabled, Is.False);
            Assert.That(modeStatus.text, Does.Contain("UNAVAILABLE"));
            Assert.That(controller.InitializationError, Does.Contain("farClipPlane"));

            controller.InputReader.HandleApplicationFocus(true);
            SetPrivateField(config, "farClipPlane", originalFarClip);
            Assert.That(controller.TryInitialize(), Is.True, controller.InitializationError);
            yield return WaitFrames(5);
            Assert.That(controller.InitializationFailed, Is.False);
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(player.ControlEnabled, Is.True);
            Assert.That(controller.InputReader.ModeControlEnabled, Is.True);
            Assert.That(modeStatus.text, Does.Contain("RESIDENT"));
        }

        [UnityTest]
        public IEnumerator MidTransitionDisableAbortsSafelyAndReenableRestoresSourceAuthority()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var player = FindPlayer();
            yield return WaitFrames(10);
            Assert.That(controller.RequestToggle(), Is.True);
            yield return null;
            yield return null;
            Assert.That(controller.IsTransitioning, Is.True);

            controller.enabled = false;
            yield return null;
            Assert.That(controller.IsTransitioning, Is.False);
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(player.ControlEnabled, Is.False);
            Assert.That(controller.InputReader.ObserverInputEnabled, Is.False);
            Assert.That(controller.InputReader.ModeControlEnabled, Is.False);

            controller.enabled = true;
            yield return WaitFrames(10);
            Assert.That(controller.IsInitialized, Is.True, controller.InitializationError);
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(player.ControlEnabled, Is.True);
            Assert.That(controller.InputReader.ModeControlEnabled, Is.True);
            Assert.That(controller.InputReader.ObserverInputEnabled, Is.False);
        }

        [UnityTest]
        public IEnumerator CameraRequestBeforePlayerInitializationIsNotOverwritten()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            yield return WaitFrames(10);
            player.gameObject.SetActive(false);
            var clone = Object.Instantiate(player.gameObject, player.transform.parent);
            clone.name = "PlayerInitializationOrderTest";
            clone.SetActive(false);
            var cloneController = clone.GetComponent<PlayerController>();
            Assert.That(cloneController, Is.Not.Null);
            cloneController.SetControlEnabled(false);

            clone.SetActive(true);
            yield return WaitFrames(10);
            Assert.That(cloneController.IsInitialized, Is.True, cloneController.InitializationError);
            Assert.That(cloneController.ControlEnabled, Is.False);
            Assert.That(cloneController.InputReader.InputEnabled, Is.False);

            Object.Destroy(clone);
            yield return null;
            player.gameObject.SetActive(true);
            yield return WaitFrames(5);
            Assert.That(player.ControlEnabled, Is.True);
        }

        [UnityTest]
        public IEnumerator ModeButtonUsesSameTogglePathAndSceneReloadRemainsClean()
        {
            yield return LoadVillage();
            var first = FindCameraSystem();
            var button = GameObject.Find("Village/DebugCanvas/ModePanel/ToggleModeButton").GetComponent<Button>();
            yield return WaitFrames(10);
            button.onClick.Invoke();
            yield return WaitForPhase(first, CameraTransitionPhase.StableObserver,
                first.Rig.Config.TransitionDuration + 0.5f);
            Assert.That(first.CurrentMode, Is.EqualTo(CameraMode.Observer));

            yield return LoadVillage();
            var second = FindCameraSystem();
            yield return WaitFrames(10);
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(second.Player.ControlEnabled, Is.True);
            Assert.That(Object.FindObjectsOfType<CameraSystemController>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<CameraInputReader>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<RuntimeModeUI>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<Camera>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<AudioListener>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<EventSystem>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<WorldBootstrap>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<PlayerController>(true), Has.Length.EqualTo(1));
        }

        [UnityTearDown]
        public IEnumerator TearDownVillage()
        {
            yield return UnloadSceneIfLoaded();
        }

        private static IEnumerator LoadVillage()
        {
            yield return UnloadSceneIfLoaded();
            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
        }

        private static IEnumerator UnloadSceneIfLoaded()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("CameraSystemTestHost");
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static IEnumerator WaitForPhase(CameraSystemController controller, CameraTransitionPhase phase,
            float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (controller.Phase != phase && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(controller.Phase, Is.EqualTo(phase));
        }

        private static CameraSystemController FindCameraSystem()
        {
            return Object.FindObjectsOfType<CameraSystemController>(true).Single();
        }

        private static PlayerController FindPlayer()
        {
            return Object.FindObjectsOfType<PlayerController>(true).Single();
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;
            return Vector3.Distance(first, second);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing private field " + fieldName + " on " + target.GetType().Name);
            field.SetValue(target, value);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                yield return null;
            }
        }
    }
}
