using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hearthvale.Presentation.CameraSystem
{
    [DisallowMultipleComponent]
    public sealed class RuntimeModeUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text modeStatusText;
        [SerializeField] private TMP_Text instructionsText;
        [SerializeField] private Button toggleModeButton;
        [SerializeField] private TMP_Text toggleModeLabel;

        private CameraSystemController _controller;
        private bool _initialized;
        private bool _buttonListenerAttached;
        private string _lastModeText;
        private string _lastInstructionsText;
        private string _lastButtonText;

        public bool IsInitialized => _initialized;
        public string ModeStatusText => modeStatusText == null ? null : modeStatusText.text;
        public string InstructionsText => instructionsText == null ? null : instructionsText.text;
        public Button ToggleModeButton => toggleModeButton;
        public string ToggleModeLabelText => toggleModeLabel == null ? null : toggleModeLabel.text;

        public bool TryValidateConfiguration(out string fieldName, out string message)
        {
            if (modeStatusText == null || instructionsText == null || toggleModeButton == null || toggleModeLabel == null)
            {
                fieldName = modeStatusText == null ? nameof(modeStatusText) : instructionsText == null ? nameof(instructionsText) : toggleModeButton == null ? nameof(toggleModeButton) : nameof(toggleModeLabel);
                message = "RuntimeModeUI text and button references are required.";
                return false;
            }

            fieldName = null;
            message = null;
            return true;
        }

        public void Initialize(CameraSystemController controller)
        {
            if (!TryValidateConfiguration(out var fieldName, out var message))
            {
                throw new InvalidOperationException(fieldName + ": " + message);
            }

            if (_controller != controller)
            {
                Detach();
                _controller = controller;
            }

            if (_controller != null)
            {
                _controller.StateChanged -= HandleStateChanged;
                _controller.StateChanged += HandleStateChanged;
            }

            if (toggleModeButton != null)
            {
                toggleModeButton.onClick.RemoveListener(HandleToggleMode);
                toggleModeButton.onClick.AddListener(HandleToggleMode);
                _buttonListenerAttached = true;
            }

            _initialized = true;
            Refresh(_controller.CurrentMode, _controller.Phase);
        }

        public void ShowUnavailable(string detail)
        {
            _initialized = false;
            SetButtonInteractable(false);
            SetTextIfChanged(modeStatusText, "MODE | CAMERA UNAVAILABLE", ref _lastModeText);
            SetTextIfChanged(instructionsText, string.IsNullOrEmpty(detail) ? "Camera initialization failed." : "Camera initialization failed: " + detail, ref _lastInstructionsText);
            SetTextIfChanged(toggleModeLabel, "Unavailable", ref _lastButtonText);
        }

        public void Shutdown()
        {
            Detach();
            _initialized = false;
        }

        private void HandleStateChanged(CameraMode mode, CameraTransitionPhase phase)
        {
            if (!_initialized)
            {
                return;
            }

            Refresh(mode, phase);
        }

        private void HandleToggleMode()
        {
            if (_controller == null || !_controller.IsInitialized || _controller.IsTransitioning)
            {
                return;
            }

            _controller.RequestToggle();
        }

        private void Refresh(CameraMode mode, CameraTransitionPhase phase)
        {
            string modeText;
            string instructions;
            string buttonText;
            bool interactable = phase == CameraTransitionPhase.StableResident || phase == CameraTransitionPhase.StableObserver;

            if (phase == CameraTransitionPhase.EnteringObserver)
            {
                modeText = "MODE | SWITCHING TO OBSERVER";
                instructions = "Switch in progress. Player and observer movement are locked.";
                buttonText = "Switching...";
            }
            else if (phase == CameraTransitionPhase.ReturningResident)
            {
                modeText = "MODE | RETURNING TO RESIDENT";
                instructions = "Switch in progress. Player and observer movement are locked.";
                buttonText = "Switching...";
            }
            else if (mode == CameraMode.Observer)
            {
                modeText = "MODE | OBSERVER";
                instructions = "WASD Move  |  Shift Boost  |  Right Mouse Rotate  |  Scroll Zoom  |  V Resident";
                buttonText = "Resident (V)";
            }
            else
            {
                modeText = "MODE | RESIDENT";
                instructions = "WASD Move  |  Shift Run  |  V Observer";
                buttonText = "Observe (V)";
            }

            SetTextIfChanged(modeStatusText, modeText, ref _lastModeText);
            SetTextIfChanged(instructionsText, instructions, ref _lastInstructionsText);
            SetTextIfChanged(toggleModeLabel, buttonText, ref _lastButtonText);
            SetButtonInteractable(interactable);
        }

        private void Detach()
        {
            if (_controller != null)
            {
                _controller.StateChanged -= HandleStateChanged;
                _controller = null;
            }

            if (_buttonListenerAttached && toggleModeButton != null)
            {
                toggleModeButton.onClick.RemoveListener(HandleToggleMode);
            }

            _buttonListenerAttached = false;
        }

        private void SetButtonInteractable(bool interactable)
        {
            if (toggleModeButton != null)
            {
                toggleModeButton.interactable = interactable;
            }
        }

        private static void SetTextIfChanged(TMP_Text target, string value, ref string previous)
        {
            if (target == null || string.Equals(previous, value, StringComparison.Ordinal))
            {
                return;
            }

            previous = value;
            target.text = value;
        }

        private void OnDisable()
        {
            Detach();
        }

        private void OnDestroy()
        {
            Detach();
        }
    }
}
