using Hearthvale.Presentation;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEditor.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class RuntimeScenePolicyTests
    {
        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void ApprovedRuntimeHierarchyPassesExactAllowlist()
        {
            var root = CreateApprovedRuntimeHierarchy();

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void ApprovedPlayerAndCameraSystemHierarchyPasses()
        {
            var root = CreateApprovedRuntimeHierarchy();
            CreateApprovedPlayer(root.transform);
            CreateApprovedCameraSystem(root.transform);

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void MisplacedPlayerComponentFails()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var misplaced = new GameObject("MisplacedPlayer", typeof(CharacterController));
            misplaced.transform.SetParent(root.transform, false);
            misplaced.AddComponent<PlayerController>();

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain("PlayerController"));
            Assert.That(string.Join("\n", errors), Does.Contain("Village/Player"));
        }

        [Test]
        public void CameraSystemComponentsOutsideExactPathsFail()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var misplacedCamera = new GameObject("MisplacedCamera", typeof(Camera));
            misplacedCamera.transform.SetParent(root.transform, false);
            misplacedCamera.AddComponent<CameraRigController>();
            misplacedCamera.AddComponent<CameraOcclusionFade>();

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.False);
            var message = string.Join("\n", errors);
            Assert.That(message, Does.Contain("CameraRigController"));
            Assert.That(message, Does.Contain("CameraOcclusionFade"));
            Assert.That(message, Does.Contain("Village/Camera/VillageCamera"));
        }
        [Test]
        public void CustomRuntimeTypeAtWrongPathFails()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var misplaced = new GameObject("MisplacedDebugUI");
            misplaced.transform.SetParent(root.transform, false);
            misplaced.AddComponent<RuntimeDebugUI>();

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain("RuntimeDebugUI"));
            Assert.That(string.Join("\n", errors), Does.Contain("Village/DebugCanvas"));
        }

        [Test]
        public void StandardUiOutsideApprovedSubtreesFails()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var strayUi = new GameObject("StrayCanvas", typeof(RectTransform), typeof(Canvas));
            strayUi.transform.SetParent(root.transform, false);

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain("Standard UI component Canvas"));
        }

        [Test]
        public void ArbitraryMonoBehaviourIsNeverBroadlyExempted()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var stray = new GameObject("TemporaryBehaviour");
            stray.transform.SetParent(root.transform, false);
            stray.AddComponent<TemporaryBehaviour>();

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain(nameof(TemporaryBehaviour)));
        }

        private static PlayerController CreateApprovedPlayer(Transform root)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(root, false);
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerMotor>();
            player.AddComponent<PlayerAnimationDriver>();
            return player.AddComponent<PlayerController>();
        }

        private static void CreateApprovedCameraSystem(Transform root)
        {
            var cameraRoot = new GameObject("Camera");
            cameraRoot.transform.SetParent(root, false);
            cameraRoot.AddComponent<CameraInputReader>();
            cameraRoot.AddComponent<CameraSystemController>();

            var cameraObject = new GameObject("VillageCamera", typeof(Camera));
            cameraObject.transform.SetParent(cameraRoot.transform, false);
            cameraObject.AddComponent<CameraRigController>();
            cameraObject.AddComponent<CameraOcclusionFade>();

            var modePanel = new GameObject("ModePanel", typeof(RectTransform));
            modePanel.transform.SetParent(root.Find("DebugCanvas"), false);
            modePanel.AddComponent<RuntimeModeUI>();
        }
        private static GameObject CreateApprovedRuntimeHierarchy()
        {
            var root = new GameObject("Village");
            root.SetActive(false);

            var worldRuntime = new GameObject("WorldRuntime");
            worldRuntime.transform.SetParent(root.transform, false);
            worldRuntime.AddComponent<WorldBootstrap>();

            var dayNight = new GameObject("DayNightCycle");
            dayNight.transform.SetParent(worldRuntime.transform, false);
            dayNight.AddComponent<DayNightCycle>();

            var canvasObject = new GameObject("DebugCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root.transform, false);
            canvasObject.AddComponent<RuntimeDebugUI>();

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
            labelObject.transform.SetParent(panel.transform, false);
            labelObject.AddComponent<TextMeshProUGUI>();
            var buttonObject = new GameObject("Pause", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(panel.transform, false);

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.transform.SetParent(root.transform, false);
            return root;
        }

        private sealed class TemporaryBehaviour : MonoBehaviour
        {
        }
    }
}
