using System.Collections;
using System.Globalization;
using System.IO;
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

        private const string ObserverCollisionEvidenceDirectory = "docs/evidence/phase2-observer-camera-collision-fix";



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

        [UnityTest]
        public IEnumerator ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            yield return WaitFrames(10);
            Assert.That(controller.IsInitialized, Is.True, controller.InitializationError);
            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);

            var rig = controller.Rig;
            var config = rig.Config;
            var root = GameObject.Find("Village").transform;
            var seedPose = CreateFormalBuildingObserverPose(root, out var building, out var wallPoint, out var inward);
            Assert.That(building.bounds.max.y, Is.GreaterThan(10f));
            Assert.That(seedPose.CameraPosition.y, Is.LessThan(building.bounds.max.y));
            rig.SetStableObserver(seedPose);
            rig.TargetCamera.transform.position = seedPose.CameraPosition;
            rig.TargetCamera.transform.rotation = seedPose.Rotation;
            Physics.SyncTransforms();
            Assert.That(building.bounds.Contains(rig.TargetCamera.transform.position), Is.False);
            Assert.That(rig.TargetCamera.transform.position.y, Is.LessThan(building.bounds.max.y));

            var initialPitch = rig.CurrentObserverPose.Pitch;
            var initialDistance = rig.CurrentObserverPose.Distance;
            var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
            var peakLift = 0f;
            var passedBuilding = false;
            var deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline && !passedBuilding)
            {
                yield return null;
                var position = rig.TargetCamera.transform.position;
                Assert.That(OverlapsCollider(building, position, config.CameraCollisionRadius - 0.02f), Is.False,
                    $"Formal observer camera sphere penetrated building at {position:F3}.");
                peakLift = Mathf.Max(peakLift, rig.CurrentObserverLift);
                Assert.That(rig.CurrentObserverPose.Pitch, Is.EqualTo(initialPitch).Within(0.001f));
                Assert.That(rig.CurrentObserverPose.Distance, Is.EqualTo(initialDistance).Within(0.001f));
                passedBuilding = VertexProgress(position, wallPoint, inward) > 19f;
                if (!passedBuilding)
                {
                    rig.SetObserverInput(input);
                }
            }

            Assert.That(passedBuilding, Is.True,
                $"Formal observer camera stayed blocked. pos={rig.TargetCamera.transform.position:F3}, lift={rig.CurrentObserverLift:F3}.");
            Assert.That(peakLift, Is.GreaterThan(0.5f), "Formal observer camera should visibly lift over the roof.");
            Assert.That(peakLift, Is.LessThanOrEqualTo(config.ObserverCollisionLiftMaxHeight + 0.001f));
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));

            var settleDeadline = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < settleDeadline && rig.CurrentObserverLift > 0.05f)
            {
                yield return null;
            }

            Assert.That(rig.CurrentObserverLift, Is.LessThanOrEqualTo(0.05f),
                "Formal observer collision lift should ease back after clearing the building.");
        }

        [UnityTest]
        public IEnumerator CaptureObserverCameraBuildingResponseFrames()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            yield return WaitFrames(10);
            Assert.That(controller.IsInitialized, Is.True, controller.InitializationError);
            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);

            var rig = controller.Rig;
            var config = rig.Config;
            var root = GameObject.Find("Village").transform;
            var seedPose = CreateFormalBuildingObserverPose(root, out var building, out var wallPoint, out var inward);
            rig.SetStableObserver(seedPose);
            rig.TargetCamera.transform.position = seedPose.CameraPosition;
            rig.TargetCamera.transform.rotation = seedPose.Rotation;
            Physics.SyncTransforms();

            var directory = PrepareEvidenceFramesDirectory("building-lift");
            var rows = new System.Collections.Generic.List<string>
            {
                "frame\tcamera_x\tcamera_y\tcamera_z\tlift\tpivot_x\tpivot_y\tpivot_z\tpitch\tdistance\tpenetrating"
            };
            var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
            var frame = 0;
            var peakLift = 0f;
            var passedBuilding = false;
            var nextCaptureAt = Time.realtimeSinceStartup;
            var deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && (!passedBuilding || rig.CurrentObserverLift > 0.05f))
            {
                yield return null;
                var position = rig.TargetCamera.transform.position;
                var penetrating = OverlapsCollider(building, position, config.CameraCollisionRadius - 0.02f);
                Assert.That(penetrating, Is.False,
                    $"Captured observer camera penetrated formal building at {position:F3}.");
                peakLift = Mathf.Max(peakLift, rig.CurrentObserverLift);
                if (!passedBuilding)
                {
                    passedBuilding = VertexProgress(position, wallPoint, inward) > 19f;
                }

                if (!passedBuilding)
                {
                    rig.SetObserverInput(input);
                }

                if (Time.realtimeSinceStartup >= nextCaptureAt && frame < 64)
                {
                    CaptureObserverFrame(rig.TargetCamera, Path.Combine(directory, $"frame-{frame + 1:00}.png"));
                    rows.Add(FormatObserverCaptureRow(frame + 1, rig, penetrating));
                    frame++;
                    nextCaptureAt = Time.realtimeSinceStartup + 0.12f;
                }
            }

            File.WriteAllLines(Path.Combine(directory, "manifest.tsv"), rows);
            Assert.That(passedBuilding, Is.True,
                $"Evidence capture did not clear the formal building. pos={rig.TargetCamera.transform.position:F3}, lift={rig.CurrentObserverLift:F3}.");
            Assert.That(peakLift, Is.GreaterThan(0.5f), "Evidence capture did not show collision lift.");
            Assert.That(frame, Is.GreaterThanOrEqualTo(4), "Evidence capture produced too few frames.");
            Assert.That(rig.CurrentObserverLift, Is.LessThanOrEqualTo(0.05f), "Lift did not settle after clearing the building.");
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

        private static ObserverCameraPose CreateFormalBuildingObserverPose(
            Transform root,
            out Collider building,
            out Vector3 wallPoint,
            out Vector3 inward)
        {
            var buildingObject = root.Find("Landmarks/Farm/Collision/Buildings/Plane.022");
            Assert.That(buildingObject, Is.Not.Null);
            var enabledColliders = buildingObject.GetComponents<Collider>()
                .Where(collider => collider.enabled && !collider.isTrigger)
                .ToArray();
            Assert.That(enabledColliders, Is.Not.Empty, "Formal Farm building proxy has no enabled blocker.");
            var proxyBounds = enabledColliders[0].bounds;
            for (var index = 1; index < enabledColliders.Length; index++)
            {
                proxyBounds.Encapsulate(enabledColliders[index].bounds);
            }

            var rayOrigin = new Vector3(proxyBounds.center.x, 7f, proxyBounds.min.z - 6f);
            Assert.That(Physics.Raycast(rayOrigin, Vector3.forward, out var wallHit, 60f, ~0, QueryTriggerInteraction.Ignore),
                Is.True, "No real wall was found on the formal Farm building.");
            Assert.That(enabledColliders.Contains(wallHit.collider), Is.True,
                "The detected wall must be an enabled Collider owned by the formal Farm building proxy.");
            building = wallHit.collider;
            wallPoint = wallHit.point;
            inward = -new Vector3(wallHit.normal.x, 0f, wallHit.normal.z).normalized;
            var outward = -inward;
            var cameraStart = new Vector3(wallHit.point.x, 7.5f, wallHit.point.z) + outward * 5f;
            const float pitch = 30f;
            const float distance = 12f;
            var horizontal = distance * Mathf.Cos(pitch * Mathf.Deg2Rad);
            var pivotXZ = cameraStart + inward * horizontal;
            var yaw = Mathf.Atan2(inward.x, inward.z) * Mathf.Rad2Deg;
            return new ObserverCameraPose(new Vector3(pivotXZ.x, 1.5f, pivotXZ.z), yaw, pitch, distance);
        }

        private static float VertexProgress(Vector3 cameraPosition, Vector3 wallPoint, Vector3 inward)
        {
            return Vector3.Dot(new Vector3(cameraPosition.x - wallPoint.x, 0f, cameraPosition.z - wallPoint.z), inward);
        }
        private static bool OverlapsCollider(Collider obstacle, Vector3 position, float radius)
        {
            var colliders = Physics.OverlapSphere(position, radius, ~0, QueryTriggerInteraction.Ignore);
            for (var index = 0; index < colliders.Length; index++)
            {
                if (colliders[index] == obstacle)
                {
                    return true;
                }
            }

            return false;
        }
        private static void CaptureObserverFrame(Camera camera, string path)
        {
            const int width = 960;
            const int height = 540;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var renderTexture = RenderTexture.GetTemporary(
                width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
                try
                {
                    texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                    texture.Apply(false, false);
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally
                {
                    Object.Destroy(texture);
                }
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }

        private static string FormatObserverCaptureRow(int frame, CameraRigController rig, bool penetrating)
        {
            var cameraPosition = rig.TargetCamera.transform.position;
            var pivot = rig.CurrentObserverPose.Pivot;
            return string.Join("\t", new[]
            {
                frame.ToString(CultureInfo.InvariantCulture),
                F(cameraPosition.x),
                F(cameraPosition.y),
                F(cameraPosition.z),
                F(rig.CurrentObserverLift),
                F(pivot.x),
                F(pivot.y),
                F(pivot.z),
                F(rig.CurrentObserverPose.Pitch),
                F(rig.CurrentObserverPose.Distance),
                penetrating ? "1" : "0"
            });
        }

        private static string F(float value)
        {
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string PrepareEvidenceFramesDirectory(string name)
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var directory = Path.Combine(root, ObserverCollisionEvidenceDirectory, name);
            if (Directory.Exists(directory))
            {
                foreach (var file in Directory.GetFiles(directory, "*.png"))
                {
                    File.Delete(file);
                }
            }

            Directory.CreateDirectory(directory);
            return directory;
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
