using Hearthvale.Presentation;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Unity.AI.Navigation;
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
        public void ApprovedNpcAndNavigationHierarchyPasses()
        {
            var root = CreateApprovedRuntimeHierarchy();
            CreateApprovedNpcAndNavigation(root.transform);

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void NpcAndNavigationTypesAtWrongPathsFail()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var misplaced = new GameObject("MisplacedNpc");
            misplaced.transform.SetParent(root.transform, false);
            misplaced.AddComponent<NpcSimulationCoordinator>();
            var misplacedRoutine = new GameObject("MisplacedRoutine");
            misplacedRoutine.transform.SetParent(root.transform, false);
            misplacedRoutine.AddComponent<NpcRoutineDriver>();
            var misplacedNavigation = new GameObject("MisplacedNavigation");
            misplacedNavigation.transform.SetParent(root.transform, false);
            misplacedNavigation.AddComponent<LocationRegistryScene>();
            misplacedNavigation.AddComponent<VillageNavMeshLoader>();
            misplacedNavigation.AddComponent<NavMeshSurface>();

            Assert.That(RuntimeScenePolicy.TryValidate(root, out var errors), Is.False);
            var message = string.Join("\n", errors);
            Assert.That(message, Does.Contain("NpcSimulationCoordinator"));
            Assert.That(message, Does.Contain("NpcRoutineDriver"));
            Assert.That(message, Does.Contain("Village/Npcs"));
            Assert.That(message, Does.Contain("LocationRegistryScene"));
            Assert.That(message, Does.Contain("NavMeshSurface"));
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
        public void PlayerApproachControllerIsOnlyAllowedOnPlayerAndNewUiTypesOnlyUnderDebugCanvas()
        {
            var root = CreateApprovedRuntimeHierarchy();
            CreateApprovedPlayer(root.transform);
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var okErrors), Is.True, string.Join("\n", okErrors));

            var misplaced = new GameObject("MisplacedApproach");
            misplaced.transform.SetParent(root.transform, false);
            misplaced.AddComponent<PlayerApproachController>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var misplacedErrors), Is.False);
            Assert.That(string.Join("\n", misplacedErrors), Does.Contain("PlayerApproachController"));
            UnityEngine.Object.DestroyImmediate(misplaced);

            var history = new GameObject("NpcDialogueHistoryPanel", typeof(RectTransform), typeof(CanvasRenderer));
            history.transform.SetParent(root.transform.Find("DebugCanvas"), false);
            history.AddComponent<TMP_InputField>();
            history.AddComponent<ScrollRect>();
            history.AddComponent<RectMask2D>();
            history.AddComponent<ContentSizeFitter>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var historyErrors), Is.True, string.Join("\n", historyErrors));

            var stray = new GameObject("StrayScroll", typeof(RectTransform));
            stray.transform.SetParent(root.transform, false);
            stray.AddComponent<ScrollRect>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var strayErrors), Is.False);
            Assert.That(string.Join("\n", strayErrors), Does.Contain("ScrollRect"));
            UnityEngine.Object.DestroyImmediate(stray);

            var strayInput = new GameObject("StrayInput", typeof(RectTransform));
            strayInput.transform.SetParent(root.transform, false);
            strayInput.AddComponent<TMP_InputField>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var strayInputErrors), Is.False);
            Assert.That(string.Join("\n", strayInputErrors), Does.Contain("TMP_InputField"));
            UnityEngine.Object.DestroyImmediate(strayInput);
        }

        [Test]
        public void RuntimeGeneratedTmpHelperObjectsAreIgnoredButSerializedOnesAreRejected()
        {
            var root = CreateApprovedRuntimeHierarchy();
            var canvas = root.transform.Find("DebugCanvas");

            var generated = new GameObject("TMP SubMeshUI [Generated]", typeof(RectTransform), typeof(CanvasRenderer));
            generated.transform.SetParent(canvas, false);
            generated.hideFlags = HideFlags.DontSave;
            generated.AddComponent<LayoutElement>().ignoreLayout = true;
            generated.AddComponent<TMP_SubMeshUI>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var generatedErrors), Is.True,
                string.Join("\n", generatedErrors));
            UnityEngine.Object.DestroyImmediate(generated);

            var serialized = new GameObject("TMP SubMeshUI [Serialized]", typeof(RectTransform), typeof(CanvasRenderer));
            serialized.transform.SetParent(canvas, false);
            serialized.AddComponent<LayoutElement>().ignoreLayout = true;
            serialized.AddComponent<TMP_SubMeshUI>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var serializedErrors), Is.False);
            var serializedMessage = string.Join("\n", serializedErrors);
            Assert.That(serializedMessage, Does.Contain("TMP_SubMeshUI"));
            Assert.That(serializedMessage, Does.Contain("LayoutElement"));
            UnityEngine.Object.DestroyImmediate(serialized);

            var generatedCaret = new GameObject("Caret", typeof(RectTransform), typeof(CanvasRenderer));
            generatedCaret.transform.SetParent(canvas, false);
            generatedCaret.hideFlags = HideFlags.DontSave;
            generatedCaret.AddComponent<LayoutElement>().ignoreLayout = true;
            generatedCaret.AddComponent<TMP_SelectionCaret>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var caretErrors), Is.True,
                string.Join("\n", caretErrors));
            UnityEngine.Object.DestroyImmediate(generatedCaret);

            var serializedCaret = new GameObject("SerializedCaret", typeof(RectTransform), typeof(CanvasRenderer));
            serializedCaret.transform.SetParent(canvas, false);
            serializedCaret.AddComponent<TMP_SelectionCaret>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var serializedCaretErrors), Is.False);
            Assert.That(string.Join("\n", serializedCaretErrors), Does.Contain("TMP_SelectionCaret"));
            UnityEngine.Object.DestroyImmediate(serializedCaret);

            var strayLayout = new GameObject("StrayLayout", typeof(RectTransform));
            strayLayout.transform.SetParent(canvas, false);
            strayLayout.AddComponent<LayoutElement>();
            Assert.That(RuntimeScenePolicy.TryValidate(root, out var layoutErrors), Is.False);
            Assert.That(string.Join("\n", layoutErrors), Does.Contain("LayoutElement"));
            UnityEngine.Object.DestroyImmediate(strayLayout);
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

        private static void CreateApprovedNpcAndNavigation(Transform root)
        {
            var navigation = new GameObject("Navigation");
            navigation.transform.SetParent(root, false);
            navigation.AddComponent<LocationRegistryScene>();
            navigation.AddComponent<VillageNavMeshLoader>();
            navigation.AddComponent<NavMeshSurface>();

            var npcs = new GameObject("Npcs");
            npcs.transform.SetParent(root, false);
            npcs.AddComponent<NpcSimulationCoordinator>();
            var npc = new GameObject("FarmerMira", typeof(CharacterController));
            npc.transform.SetParent(npcs.transform, false);
            npc.AddComponent<NpcMotor>();
            npc.AddComponent<NpcAnimationDriver>();
            npc.AddComponent<NpcNavigationRuntime>();
            npc.AddComponent<NpcRuntimeAgent>();
            npc.AddComponent<NpcRoutineDriver>();

            var panel = new GameObject("NpcNavigationPanel", typeof(RectTransform));
            panel.transform.SetParent(root.Find("DebugCanvas"), false);
            panel.AddComponent<NpcNavigationDebugView>();
        }
        private static PlayerController CreateApprovedPlayer(Transform root)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(root, false);
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerMotor>();
            player.AddComponent<PlayerAnimationDriver>();
            player.AddComponent<PlayerApproachController>();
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


