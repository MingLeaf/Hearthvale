using System;
using System.Collections;
using System.Reflection;
using System.Linq;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class PlayerControllerPlayModeTests : InputTestFixture
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string TestHostSceneName = "PlayerControllerTestHost";
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            base.TearDown();
        }

        [UnityTest]
        public IEnumerator FormalPlayerInitializesAtSpawnAndRemainsGrounded()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            yield return WaitFrames(20);

            Assert.That(player.IsInitialized, Is.True, player.InitializationError);
            Assert.That(Object.FindObjectsOfType<PlayerController>(true), Has.Length.EqualTo(1));
            Assert.That(player.InputReader.InputEnabled, Is.True);
            Assert.That(player.Motor.IsGrounded, Is.True);
            Assert.That(player.transform.position.y, Is.InRange(0.0f, 0.35f));
            Assert.That(player.AnimationDriver.CurrentSpeed, Is.EqualTo(0f).Within(0.01f));

            var cameraSystem = FindTransform("Village/Camera").GetComponent<CameraSystemController>();
            Assert.That(cameraSystem, Is.Not.Null);
            Assert.That(cameraSystem.IsInitialized, Is.True, cameraSystem.InitializationError);
            Assert.That(cameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(cameraSystem.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(cameraSystem.Player, Is.SameAs(player));
            Assert.That(player.ControlEnabled, Is.True);
        }

        [UnityTest]
        public IEnumerator ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            yield return WaitFrames(20);
            Assert.That(player.TryResetToSpawn(), Is.True, player.InitializationError);
            yield return WaitFrames(5);

            var start = player.transform.position;
            var camera = player.GetComponent<PlayerController>().MovementConfig != null
                ? Camera.main
                : Camera.main;
            Assert.That(PlayerLocomotionMath.TryCreateCameraPlanarBasis(
                camera.transform.forward, camera.transform.right, out var basis), Is.True);
            var expectedDirection = PlayerLocomotionMath.ResolveWorldDirection(Vector2.up, basis);

            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            var end = player.transform.position;
            var horizontalDisplacement = end - start;
            horizontalDisplacement.y = 0f;

            Assert.That(horizontalDisplacement.magnitude, Is.GreaterThan(0.25f));
            Assert.That(Vector3.Dot(horizontalDisplacement.normalized, expectedDirection), Is.GreaterThan(0.75f));
            Assert.That(player.CurrentHorizontalSpeed, Is.GreaterThan(0.25f));
            Assert.That(player.AnimationDriver.CurrentSpeed, Is.GreaterThan(0.1f));

            Release(_keyboard.wKey);
            yield return new WaitForSeconds(0.25f);
            Assert.That(player.CurrentHorizontalVelocity.magnitude, Is.LessThan(0.15f));
            Assert.That(player.CurrentHorizontalSpeed, Is.LessThan(0.2f));
            Assert.That(player.AnimationDriver.CurrentSpeed, Is.LessThan(0.35f));
        }

        [UnityTest]
        public IEnumerator SprintControlDisableAndHeldKeyRestoreAreDeterministic()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            yield return WaitFrames(20);

            Assert.That(player.TryResetToSpawn(), Is.True, player.InitializationError);
            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            var walkIntentSpeed = player.CurrentHorizontalVelocity.magnitude;
            Release(_keyboard.wKey);
            yield return new WaitForSeconds(0.25f);

            Assert.That(player.TryResetToSpawn(), Is.True, player.InitializationError);
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.5f);
            var sprintIntentSpeed = player.CurrentHorizontalVelocity.magnitude;

            Assert.That(walkIntentSpeed, Is.GreaterThan(1.5f));
            Assert.That(sprintIntentSpeed, Is.GreaterThan(walkIntentSpeed * 1.5f));

            player.SetControlEnabled(false);
            var disabledPosition = player.transform.position;
            yield return new WaitForSeconds(0.2f);
            var disabledDisplacement = player.transform.position - disabledPosition;
            disabledDisplacement.y = 0f;

            Assert.That(player.InputReader.InputEnabled, Is.False);
            Assert.That(player.CurrentHorizontalVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(disabledDisplacement.magnitude, Is.LessThan(0.05f));

            player.SetControlEnabled(true);
            yield return new WaitForSeconds(0.3f);
            var restoredDisplacement = player.transform.position - disabledPosition;
            restoredDisplacement.y = 0f;

            Assert.That(player.InputReader.InputEnabled, Is.True);
            Assert.That(restoredDisplacement.magnitude, Is.GreaterThan(0.05f));
            Assert.That(player.CurrentHorizontalVelocity.magnitude, Is.GreaterThan(1f));

            for (var cycle = 0; cycle < 3; cycle++)
            {
                player.SetControlEnabled(false);
                Assert.That(player.InputReader.InputEnabled, Is.False);
                yield return null;
                player.SetControlEnabled(true);
                Assert.That(player.InputReader.InputEnabled, Is.True);
                yield return null;
            }
            Release(_keyboard.leftShiftKey);
            Release(_keyboard.wKey);
        }

        [UnityTest]
        public IEnumerator SpawnGaitsUseMetresPerRealSecondAtOneX()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            foreach (var sprint in new[] { true, false })
            {
                Assert.That(player.TryResetToSpawn(), Is.True);
                InputSystem.QueueStateEvent(_keyboard, sprint
                    ? new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.W, Key.LeftShift)
                    : new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.W));
                var expected = sprint ? player.MovementConfig.SprintSpeed : player.MovementConfig.WalkSpeed;
                var elapsed = 0d;
                var start = player.transform.position;
                var calendar = player.WorldRuntime.Session.CurrentSnapshot.TotalGameSeconds;
                while (player.CurrentHorizontalVelocity.magnitude < expected - 0.01f && elapsed < 1d)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                }
                Assert.That(player.CurrentHorizontalVelocity.magnitude, Is.EqualTo(expected).Within(0.01f));
                var origin = player.transform.position;
                var seconds = 0d;
                while (seconds < 0.5 && Vector3.Distance(origin, player.transform.position) < 2.5f)
                {
                    yield return null;
                    seconds += Time.unscaledDeltaTime;
                }
                var distance = Vector3.ProjectOnPlane(player.transform.position - origin, Vector3.up).magnitude;
                var rate = distance / seconds;
                TestContext.WriteLine($"GAIT sprint={sprint} start={start} end={player.transform.position} distance={distance:F5} realSeconds={seconds:F6} mps={rate:F3} calendarRate={(player.WorldRuntime.Session.CurrentSnapshot.TotalGameSeconds-calendar)/(elapsed+seconds):F3}");
                Assert.That(rate, Is.EqualTo(expected).Within(0.08d));
                InputSystem.QueueStateEvent(_keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator WorldClockPauseAndScaleDrivePlayerMovementAndAnimation()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            var runtime = Object.FindObjectOfType<WorldBootstrap>();
            Assert.That(runtime, Is.Not.Null);
            yield return WaitFrames(20);
            Assert.That(player.TryResetToSpawn(), Is.True, player.InitializationError);
            Assert.That(player.CurrentSimulationTimeScale, Is.EqualTo(1f).Within(0.001f));

            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            Assert.That(player.CurrentHorizontalSpeed, Is.GreaterThan(0.25f));
            Assert.That(player.AnimationDriver.PlaybackScale, Is.EqualTo(1f).Within(0.001f));

            Assert.That(runtime.Session.SetPaused(true), Is.True);
            var pausedPosition = player.transform.position;
            yield return new WaitForSeconds(0.3f);
            var pausedDisplacement = player.transform.position - pausedPosition;

            Assert.That(runtime.Session.IsPaused, Is.True);
            Assert.That(player.CurrentSimulationTimeScale, Is.EqualTo(0f));
            Assert.That(player.CurrentSimulationDelta, Is.EqualTo(0f).Within(0.000001f));
            Assert.That(runtime.Session.LastSimulationDeltaSeconds, Is.EqualTo(0d).Within(1e-12));
            Assert.That(player.AnimationDriver.PlaybackScale, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(pausedDisplacement.magnitude, Is.LessThan(0.001f));

            Assert.That(runtime.Session.SetPaused(false), Is.True);
            Release(_keyboard.wKey);
            yield return null;

            float oneX = 0f, twoX = 0f, fourX = 0f, tenX = 0f;
            yield return MeasureForwardDistance(runtime, player, WorldTimeScale.One, value => oneX = value);
            yield return MeasureForwardDistance(runtime, player, WorldTimeScale.Two, value => twoX = value);
            yield return MeasureForwardDistance(runtime, player, WorldTimeScale.Four, value => fourX = value);
            yield return MeasureForwardDistance(runtime, player, WorldTimeScale.Ten, value => tenX = value);

            TestContext.WriteLine($"TIME_SCALE_DISTANCES 1x={oneX:F4}; 2x={twoX:F4}; 4x={fourX:F4}; 10x={tenX:F4}");
            Assert.That(twoX, Is.GreaterThan(oneX * 1.3f), $"1x={oneX:F3}; 2x={twoX:F3}");
            Assert.That(fourX, Is.GreaterThan(twoX * 1.3f), $"2x={twoX:F3}; 4x={fourX:F3}");
            Assert.That(tenX, Is.GreaterThan(fourX * 1.5f), $"4x={fourX:F3}; 10x={tenX:F3}");

            runtime.Session.SetTimeScale(WorldTimeScale.One);
            Release(_keyboard.wKey);
            Release(_keyboard.leftShiftKey);
        }

        private IEnumerator MeasureForwardDistance(
            WorldBootstrap runtime,
            PlayerController player,
            WorldTimeScale scale,
            Action<float> capture)
        {
            Release(_keyboard.leftShiftKey);
            Release(_keyboard.wKey);
            yield return null;
            runtime.Session.SetPaused(false);
            runtime.Session.SetTimeScale(scale);
            Assert.That(player.TryResetToSpawn(), Is.True, player.InitializationError);
            yield return null;
            Assert.That(player.CurrentSimulationTimeScale, Is.EqualTo((float)scale).Within(0.001f));
            yield return null;
            Assert.That(player.CurrentSimulationDelta, Is.EqualTo((float)runtime.Session.LastSimulationDeltaSeconds).Within(0.0001f));
            Assert.That(player.AnimationDriver.PlaybackScale, Is.EqualTo((float)scale).Within(0.001f));

            var start = player.transform.position;
            Press(_keyboard.wKey);
            yield return null;
            yield return new WaitForSeconds(0.25f);
            var displacement = player.transform.position - start;
            displacement.y = 0f;
            capture(displacement.magnitude);
            Release(_keyboard.wKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DebugUiButtonInvocationDoesNotInjectPlayerMovement()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            var debugUi = Object.FindObjectOfType<RuntimeDebugUI>();
            Assert.That(debugUi, Is.Not.Null);
            yield return WaitFrames(20);

            var field = typeof(RuntimeDebugUI).GetField("pauseResumeButton", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var button = field.GetValue(debugUi) as Button;
            Assert.That(button, Is.Not.Null);
            var before = player.transform.position;
            button.onClick.Invoke();
            yield return new WaitForSeconds(0.2f);
            var displacement = player.transform.position - before;
            displacement.y = 0f;

            Assert.That(displacement.magnitude, Is.LessThan(0.01f));
            Assert.That(player.CurrentHorizontalVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(player.InputReader.InputEnabled, Is.True);
        }
        [UnityTest]
        public IEnumerator CharacterControllerCannotPassThroughARepresentativeBlocker()
        {
            yield return LoadVillage();
            var player = FindPlayer();
            yield return WaitFrames(20);
            Assert.That(player.TryResetToSpawn(), Is.True, player.InitializationError);
            yield return WaitFrames(5);

            var camera = Camera.main;
            Assert.That(PlayerLocomotionMath.TryCreateCameraPlanarBasis(
                camera.transform.forward, camera.transform.right, out var basis), Is.True);
            var direction = PlayerLocomotionMath.ResolveWorldDirection(Vector2.up, basis);
            var start = player.transform.position;
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "PlayerControllerTestBlocker";
            blocker.transform.SetPositionAndRotation(
                start + direction * 1.5f + Vector3.up * 0.5f,
                Quaternion.LookRotation(direction, Vector3.up));
            blocker.transform.localScale = new Vector3(2f, 2f, 0.2f);
            yield return null;

            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.6f);
            var displacement = player.transform.position - start;
            displacement.y = 0f;
            Release(_keyboard.wKey);

            Assert.That(Vector3.Dot(displacement, direction), Is.LessThan(1.1f));
            Assert.That(float.IsNaN(displacement.x) || float.IsInfinity(displacement.x), Is.False);
            Object.Destroy(blocker);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CharacterControllerCannotCrossRebuiltRiverBankAtFormerEntryGaps()
        {
            yield return LoadVillage();
            yield return WaitFrames(10);

            // Former east-side access gaps near SmithyAnvilWork, MarketStall01 and MarketBonfire.
            var cases = new[]
            {
                new { Z = -9.724827f, StartX = 1.0f, WallX = -2.953f },
                new { Z = 21.301981f, StartX = 3.0f, WallX = 0.845f },
                new { Z = 32.067066f, StartX = 4.0f, WallX = 1.438f }
            };
            var root = new GameObject("RiverBankCollisionProbe");
            try
            {
                foreach (var probe in cases)
                {
                    var groundHits = Physics.RaycastAll(
                        new Vector3(probe.StartX, 20f, probe.Z),
                        Vector3.down,
                        50f,
                        ~0,
                        QueryTriggerInteraction.Ignore);
                    var ground = groundHits.FirstOrDefault(hit => hit.collider.gameObject.name == "ground");
                    Assert.That(ground.collider, Is.Not.Null, $"Missing ground at river-bank probe z={probe.Z}.");

                    var probeObject = new GameObject($"RiverBankProbe_{probe.Z:F3}");
                    probeObject.transform.SetParent(root.transform, false);
                    var controller = probeObject.AddComponent<CharacterController>();
                    controller.radius = 0.32f;
                    controller.height = 1.8f;
                    controller.center = new Vector3(0f, 0.9f, 0f);
                    controller.slopeLimit = 45f;
                    controller.stepOffset = 0.3f;
                    controller.skinWidth = 0.03f;
                    controller.minMoveDistance = 0f;
                    probeObject.transform.position = new Vector3(probe.StartX, ground.point.y + 0.1f, probe.Z);
                    Physics.SyncTransforms();
                    yield return null;

                    for (var step = 0; step < 65; step++)
                    {
                        controller.Move(Vector3.left * 0.1f);
                        Physics.SyncTransforms();
                        if (step % 5 == 0)
                        {
                            yield return null;
                        }
                    }

                    var finalX = probeObject.transform.position.x;
                    Assert.That(
                        finalX,
                        Is.GreaterThan(probe.WallX + 0.15f),
                        $"CharacterController crossed the rebuilt east bank wall at z={probe.Z}; finalX={finalX:F3}, wallX={probe.WallX:F3}.");
                    Assert.That(
                        probe.StartX - finalX,
                        Is.LessThan(5.0f),
                        $"CharacterController was not stopped within the expected bank approach distance at z={probe.Z}.");
                }
            }
            finally
            {
                Object.Destroy(root);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneReloadCreatesExactlyOneCleanPlayer()
        {
            yield return LoadVillage();
            var first = FindPlayer();
            yield return WaitFrames(20);
            Assert.That(first.IsInitialized, Is.True, first.InitializationError);

            yield return LoadVillage();
            yield return WaitFrames(20);
            var second = FindPlayer();

            Assert.That(second, Is.Not.Null);
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.IsInitialized, Is.True, second.InitializationError);
            Assert.That(Object.FindObjectsOfType<PlayerController>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<PlayerInputReader>(true), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<CameraSystemController>(true), Has.Length.EqualTo(1));
            Assert.That(second.transform.position.y, Is.InRange(0.0f, 0.35f));
        }

        [UnityTearDown]
        public IEnumerator TearDownPlayerScenes()
        {
            yield return UnloadSceneIfLoaded(VillageScenePath);
        }

        private static IEnumerator LoadVillage()
        {
            yield return UnloadSceneIfLoaded(VillageScenePath);

            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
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
                    Assert.That(host.IsValid() && host.isLoaded, Is.True);
                    SceneManager.SetActiveScene(host);
                }

                var operation = SceneManager.UnloadSceneAsync(scene);
                Assert.That(operation, Is.Not.Null);
                yield return operation;
            }
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                yield return null;
            }
        }

        private static PlayerController FindPlayer()
        {
            var player = Object.FindObjectsOfType<PlayerController>(true).SingleOrDefault();
            Assert.That(player, Is.Not.Null, "Expected exactly one PlayerController in the formal Village.");
            return player;
        }

        private static Transform FindTransform(string path)
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1)
            {
                return null;
            }

            var parts = path.Split('/');
            var current = roots[0].transform;
            if (current.name != parts[0])
            {
                return null;
            }

            for (var index = 1; index < parts.Length && current != null; index++)
            {
                current = current.Find(parts[index]);
            }

            return current;
        }
    }
}