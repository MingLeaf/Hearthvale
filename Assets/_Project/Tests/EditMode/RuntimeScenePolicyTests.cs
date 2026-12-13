using Hearthvale.Presentation;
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
