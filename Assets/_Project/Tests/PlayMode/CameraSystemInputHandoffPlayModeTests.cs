using System.Collections;
using System.Linq;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class CameraSystemInputHandoffPlayModeTests : InputTestFixture
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.SetInternalFeatureFlag("PARANOID_READ_VALUE_CACHING_CHECKS", false);
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            if (_mouse != null && _mouse.added)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            base.TearDown();
        }

        [UnityTest]
        public IEnumerator HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var player = FindPlayer();
            var config = controller.Rig.Config;
            yield return WaitFrames(10);
            FocusInputs(controller, player);
            yield return null;

            var residentStart = player.transform.position;
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.25f);
            Assert.That(HorizontalDistance(residentStart, player.transform.position), Is.GreaterThan(0.05f),
                "resident W+Shift movement");

            Assert.That(controller.RequestToggle(), Is.True, "enter observer toggle request");
            var playerAtObserverTransition = player.transform.position;
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                config.TransitionDuration + 0.5f);
            yield return WaitFrames(5);
            Assert.That(player.ControlEnabled, Is.False, "player locked entering observer");
            Assert.That(player.InputReader.InputEnabled, Is.False, "gameplay input disabled entering observer");
            Assert.That(controller.InputReader.ObserverInputEnabled, Is.True, "observer input enabled");
            Assert.That(controller.InputReader.ObserverMapEnabled, Is.True, "observer map enabled");
            Assert.That(HorizontalDistance(playerAtObserverTransition, player.transform.position), Is.LessThan(0.1f));

            var observerStart = controller.Rig.CurrentObserverPose.Pivot;
            yield return new WaitForSeconds(0.25f);
            Assert.That(HorizontalDistance(observerStart, controller.Rig.CurrentObserverPose.Pivot), Is.GreaterThan(2f),
                "held W+Shift drives observer boost");
            Assert.That(HorizontalDistance(playerAtObserverTransition, player.transform.position), Is.LessThan(0.1f),
                "observer mode must not move player horizontally");

            _mouse = InputSystem.AddDevice<Mouse>();
            yield return null;
            Move(_mouse.position, new Vector2(Screen.width * 0.75f, Screen.height * 0.70f));
            yield return null;
            Press(_mouse.rightButton);
            yield return null;
            Assert.That(controller.InputReader.IsRotating, Is.True, "right mouse rotation modifier");
            var yawBefore = controller.Rig.CurrentObserverPose.Yaw;
            var pitchBefore = controller.Rig.CurrentObserverPose.Pitch;
            Set(_mouse.delta, new Vector2(120f, 80f));
            yield return null;
            Release(_mouse.rightButton);
            yield return null;
            Assert.That(controller.Rig.CurrentObserverPose.Yaw, Is.Not.EqualTo(yawBefore).Within(0.1f));
            Assert.That(controller.Rig.CurrentObserverPose.Pitch, Is.Not.EqualTo(pitchBefore).Within(0.1f));

            var distanceBefore = controller.Rig.CurrentObserverPose.Distance;
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            yield return new WaitForSeconds(0.2f);
            var distanceAfterZoomStep = controller.Rig.CurrentObserverPose.Distance;
            Assert.That(distanceAfterZoomStep, Is.LessThan(distanceBefore - 0.1f), "mouse wheel starts smooth zoom");
            Assert.That(distanceAfterZoomStep, Is.GreaterThan(controller.Rig.Config.ObserverMinDistance + 1f),
                "one wheel detent must not jump to the minimum distance");
            yield return new WaitForSeconds(0.4f);
            Assert.That(controller.Rig.CurrentObserverPose.Distance, Is.LessThan(distanceAfterZoomStep),
                "wheel zoom continues smoothly toward its target");

            controller.InputReader.HandleApplicationFocus(false);
            player.InputReader.HandleApplicationFocus(false);
            var pivotAtFocusLoss = controller.Rig.CurrentObserverPose.Pivot;
            Release(_keyboard.wKey);
            yield return null;
            Assert.That(_keyboard.wKey.isPressed, Is.False, "W release is processed before releasing Shift");
            Release(_keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.2f);
            Assert.That(HorizontalDistance(pivotAtFocusLoss, controller.Rig.CurrentObserverPose.Pivot),
                Is.LessThan(0.001f), "focus loss clears residual observer movement");

            Press(_keyboard.vKey);
            yield return null;
            FocusInputs(controller, player);
            yield return new WaitForSeconds(0.2f);
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver), "held V toggle latch after focus restore");
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Observer));
            Release(_keyboard.vKey);
            yield return null;
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Observer));

            var panelRect = GameObject.Find("Village/DebugCanvas/ModePanel").GetComponent<RectTransform>();
            var panelScreenPoint = RectTransformUtility.WorldToScreenPoint(
                null,
                panelRect.TransformPoint(panelRect.rect.center));
            Move(_mouse.position, panelScreenPoint);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.IsPointerOverGameObject(), Is.True, "pointer over mode UI");
            var yawBeforeUiRotation = controller.Rig.CurrentObserverPose.Yaw;
            Press(_mouse.rightButton);
            yield return null;
            Set(_mouse.delta, new Vector2(120f, 80f));
            yield return null;
            Release(_mouse.rightButton);
            yield return null;
            Assert.That(controller.Rig.CurrentObserverPose.Yaw, Is.EqualTo(yawBeforeUiRotation).Within(0.001f),
                "pointer-over UI blocks right-mouse rotation");

            var distanceBeforeUiWheel = controller.Rig.CurrentObserverPose.Distance;
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            Assert.That(controller.Rig.CurrentObserverPose.Distance, Is.EqualTo(distanceBeforeUiWheel).Within(0.001f),
                "pointer-over UI blocks mouse wheel");

            Move(_mouse.position, new Vector2(Screen.width * 0.75f, Screen.height * 0.70f));
            yield return null;
            // The earlier wheel starts a smooth zoom; let it converge so the next assertion
            // measures suppression rather than a leftover animation step.
            yield return WaitForObserverDistanceStable(controller);
            var previousSelection = EventSystem.current.currentSelectedGameObject;
            var inputFieldObject = new GameObject(
                "TextFocusProbe",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TMP_InputField));
            inputFieldObject.transform.SetParent(GameObject.Find("Village/DebugCanvas").transform, false);
            var probeRect = inputFieldObject.GetComponent<RectTransform>();
            probeRect.sizeDelta = new Vector2(200f, 30f);
            var probeTextObject = new GameObject(
                "Text",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            probeTextObject.transform.SetParent(inputFieldObject.transform, false);
            var probeTextField = inputFieldObject.GetComponent<TMP_InputField>();
            var probeText = probeTextObject.GetComponent<TextMeshProUGUI>();
            var residentInput = GameObject.Find("Village/DebugCanvas/NpcRosterPanel/Body/DialogueInput").GetComponent<TMP_InputField>();
            probeText.font = residentInput.textComponent.font;
            probeText.fontSize = 14f;
            probeTextField.textComponent = probeText;
            probeTextField.textViewport = probeRect;
            probeTextField.navigation = new Navigation { mode = Navigation.Mode.None };
            EventSystem.current.SetSelectedGameObject(inputFieldObject);
            yield return null;
            var focusDeadline = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < focusDeadline &&
                   (!controller.InputReader.IsSuppressed || controller.InputReader.ObserverMapEnabled))
            {
                yield return null;
            }

            Assert.That(probeTextField.isFocused, Is.True, "valid TMP focus probe is focused");
            Assert.That(controller.InputReader.IsSuppressed, Is.True, "TMP text focus suppresses observer input");
            Assert.That(controller.InputReader.ObserverMapEnabled, Is.False, "TMP text focus disables the observer input map");
            var distanceBeforeTextFocus = controller.Rig.CurrentObserverPose.Distance;
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            Assert.That(controller.Rig.CurrentObserverPose.Distance, Is.EqualTo(distanceBeforeTextFocus).Within(0.001f),
                "TMP text focus blocks mouse wheel");
            EventSystem.current.SetSelectedGameObject(previousSelection);
            Object.Destroy(inputFieldObject);
            yield return null;

            var distanceBeforeSuppression = controller.Rig.CurrentObserverPose.Distance;
            controller.InputReader.SetExternalTextSuppression(true);
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            Assert.That(controller.Rig.CurrentObserverPose.Distance, Is.EqualTo(distanceBeforeSuppression).Within(0.001f),
                "text focus suppresses mouse wheel");
            controller.InputReader.SetExternalTextSuppression(false);
            Assert.That(controller.InputReader.ExternalTextSuppression, Is.False, "external text suppression cleared");

            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.1f);
            Assert.That(controller.RequestToggle(), Is.True, "return resident toggle request; initialized=" + controller.IsInitialized + " mode=" + controller.CurrentMode + " phase=" + controller.Phase + " transitioning=" + controller.IsTransitioning);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableResident,
                config.TransitionDuration + 0.5f);
            yield return WaitFrames(5);
            Assert.That(player.ControlEnabled, Is.True, "player control restored on return");
            var residentResume = player.transform.position;
            yield return new WaitForSeconds(0.25f);
            Assert.That(HorizontalDistance(residentResume, player.transform.position), Is.GreaterThan(0.05f),
                "held W+Shift resumes player authority after return");
            Release(_keyboard.wKey);
            yield return null;
            Release(_keyboard.leftShiftKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResidentDialogueInputKeepsFocusAndTextWhenTypingWasd()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var player = FindPlayer();
            FocusInputs(controller, player);
            yield return null;
            yield return WaitFrames(5);

            var inputObject = GameObject.Find("Village/DebugCanvas/NpcRosterPanel/Body/DialogueInput");
            Assert.That(inputObject, Is.Not.Null, "DialogueInput exists in Village");
            var inputField = inputObject.GetComponent<TMP_InputField>();
            Assert.That(inputField, Is.Not.Null);
            var interactableDeadline = Time.realtimeSinceStartup + 1f;
            while (!inputField.interactable && Time.realtimeSinceStartup < interactableDeadline)
            {
                yield return null;
            }
            Assert.That(inputField.interactable, Is.True, "resident DialogueInput is interactable");
            inputField.text = string.Empty;
            EventSystem.current.SetSelectedGameObject(inputObject);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(inputObject), "DialogueInput receives selection");
            Assert.That(inputField.isFocused, Is.True, "DialogueInput is focused");
            Assert.That(player.InputReader.IsSuppressed, Is.True, "DialogueInput focus suppresses gameplay input");

            yield return PressDialogueKey(_keyboard.wKey, KeyCode.W, 'w', "w", inputObject, inputField);
            yield return PressDialogueKey(_keyboard.aKey, KeyCode.A, 'a', "wa", inputObject, inputField);
            yield return PressDialogueKey(_keyboard.sKey, KeyCode.S, 's', "was", inputObject, inputField);
            yield return PressDialogueKey(_keyboard.dKey, KeyCode.D, 'd', "wasd", inputObject, inputField);

            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(inputObject), "WASD leaves selection on DialogueInput");
            Assert.That(inputField.isFocused, Is.True, "WASD leaves DialogueInput focused");
            Assert.That(inputField.text, Is.EqualTo("wasd"), "WASD text is entered into DialogueInput");
            Assert.That(player.InputReader.IsSuppressed, Is.True, "DialogueInput focus remains suppressed after typing");
        }

        private IEnumerator PressDialogueKey(
            UnityEngine.InputSystem.Controls.KeyControl key,
            KeyCode keyCode,
            char character,
            string expectedText,
            GameObject inputObject,
            TMP_InputField inputField)
        {
            Press(key);
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(inputObject), "UI Navigate must not steal DialogueInput selection");
            Assert.That(inputField.isFocused, Is.True, "DialogueInput stays focused while key is pressed");

            // InputTestFixture drives InputSystem actions but not the native IMGUI text queue;
            // feed TMP's KeyDown handler with the corresponding typed character.
            inputField.ProcessEvent(new Event
            {
                type = EventType.KeyDown,
                keyCode = keyCode,
                character = character,
                modifiers = EventModifiers.None
            });
            yield return null;
            Assert.That(inputField.text, Is.EqualTo(expectedText), "typed text is retained");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(inputObject), "typed character keeps selection");
            Assert.That(inputField.isFocused, Is.True, "typed character keeps focus");

            Release(key);
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(inputObject), "key release keeps selection");
            Assert.That(inputField.isFocused, Is.True, "key release keeps focus");
        }

        [UnityTearDown]
        public IEnumerator TearDownVillage()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("CameraSystemInputTestHost");
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static IEnumerator LoadVillage()
        {
            var existing = SceneManager.GetSceneByPath(VillageScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(existing);
            }

            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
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

        private static IEnumerator WaitForObserverDistanceStable(CameraSystemController controller)
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            var lastDistance = controller.Rig.CurrentObserverPose.Distance;
            var stableFrames = 0;
            while (Time.realtimeSinceStartup < deadline && stableFrames < 5)
            {
                yield return null;
                var currentDistance = controller.Rig.CurrentObserverPose.Distance;
                if (Mathf.Abs(currentDistance - lastDistance) <= 0.0001f)
                {
                    stableFrames++;
                }
                else
                {
                    stableFrames = 0;
                    lastDistance = currentDistance;
                }
            }
        }

        private static CameraSystemController FindCameraSystem()
        {
            return Object.FindObjectsOfType<CameraSystemController>(true).Single();
        }

        private static PlayerController FindPlayer()
        {
            return Object.FindObjectsOfType<PlayerController>(true).Single();
        }

        private static void FocusInputs(CameraSystemController controller, PlayerController player)
        {
            controller.InputReader.HandleApplicationFocus(true);
            player.InputReader.HandleApplicationFocus(true);
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;
            return Vector3.Distance(first, second);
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
