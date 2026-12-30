using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hearthvale.Presentation.Player
{
    public readonly struct PlayerInputIntent
    {
        public PlayerInputIntent(Vector2 move, bool sprint)
        {
            Move = move;
            Sprint = sprint;
        }

        public Vector2 Move { get; }
        public bool Sprint { get; }
    }

    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public const string GameplayMapName = "Gameplay";
        public const string MoveActionName = "Move";
        public const string SprintActionName = "Sprint";

        [SerializeField] private InputActionAsset gameplayActions;

        private InputActionAsset _runtimeActions;
        private InputActionMap _gameplayMap;
        private InputAction _moveAction;
        private InputAction _sprintAction;
        private bool _initialized;
        private bool _inputEnableRequested;
        private bool _applicationFocused = true;
        private bool _textInputFocused;
        private bool _externalTextSuppression;
        private bool _hadManualInput;

        public bool IsInitialized => _initialized;
        public bool InputEnabled => _inputEnableRequested;
        public bool GameplayMapEnabled => _gameplayMap != null && _gameplayMap.enabled;
        public bool ApplicationFocused => _applicationFocused;
        /// <summary>
        /// True while text input focus or external suppression is active. Public read-only so
        /// PlayerController can decide whether a zero-intent frame may arm manual-input cancellation.
        /// </summary>
        public bool IsSuppressed => _textInputFocused || _externalTextSuppression;
        /// <summary>
        /// True only when the latest ReadIntent sample was taken with the Gameplay map already
        /// enabled at entry, unsuppressed, and with zero move/sprint intent. The first frame that
        /// re-enables the map after text focus is not an arming frame: device state can still be
        /// resolving, so treating its temporary zero as intent would let a held key cancel an
        /// approach immediately after blur.
        /// </summary>
        public bool IsReadyForApproachArming { get; private set; }
        /// <summary>
        /// True only when the latest unsuppressed ReadIntent observed a rising edge from the previous
        /// sampled Move/Sprint state. A key held through focus/blur is therefore not a fresh interrupt.
        /// </summary>
        public bool HasFreshManualInput { get; private set; }
        public bool ExternalTextSuppression => _externalTextSuppression;
        public bool TextInputFocused => _textInputFocused;
        public InputActionAsset GameplayActions => _runtimeActions != null ? _runtimeActions : gameplayActions;
        public string InitializationError { get; private set; }

        public bool TryInitialize(out string error)
        {
            if (_initialized)
            {
                error = null;
                return true;
            }

            if (gameplayActions == null)
            {
                return FailInitialization("gameplayActions", "Gameplay Input Action Asset reference is missing.", out error);
            }

            _runtimeActions = UnityEngine.Object.Instantiate(gameplayActions);
            _gameplayMap = _runtimeActions.FindActionMap(GameplayMapName, false);
            if (_gameplayMap == null)
            {
                return FailInitialization("gameplayMap", $"Gameplay action map '{GameplayMapName}' is missing.", out error);
            }

            _moveAction = _gameplayMap.FindAction(MoveActionName, false);
            if (_moveAction == null || _moveAction.type != InputActionType.Value)
            {
                return FailInitialization("moveAction", $"Gameplay action '{MoveActionName}' must exist as a Value action.", out error);
            }

            _sprintAction = _gameplayMap.FindAction(SprintActionName, false);
            if (_sprintAction == null || _sprintAction.type != InputActionType.Button)
            {
                return FailInitialization("sprintAction", $"Gameplay action '{SprintActionName}' must exist as a Button action.", out error);
            }

            _initialized = true;
            InitializationError = null;
            error = null;
            return true;
        }

        public void SetInputEnabled(bool enabled)
        {
            if (!enabled)
            {
                _inputEnableRequested = false;
                DisableAndClear();
                return;
            }

            if (!_initialized && !TryInitialize(out _))
            {
                _inputEnableRequested = false;
                return;
            }

            _inputEnableRequested = true;
            UpdateMapState();
        }

        /// <summary>
        /// Test hook: forces text-input suppression even when no UI input field has focus.
        /// Cleared automatically when this component is disabled or destroyed.
        /// </summary>
        public void SetExternalTextSuppression(bool suppressed)
        {
            if (_externalTextSuppression == suppressed)
            {
                return;
            }

            _externalTextSuppression = suppressed;
            if (suppressed)
            {
                DisableAndClear();
            }

            UpdateMapState();
        }

        public PlayerInputIntent ReadIntent()
        {
            var mapEnabledAtEntry = _gameplayMap != null && _gameplayMap.enabled;
            UpdateMapState();
            IsReadyForApproachArming = false;
            HasFreshManualInput = false;
            if (!_initialized || !_inputEnableRequested || !_gameplayMap.enabled || IsSuppressed)
            {
                return default;
            }

            var intent = new PlayerInputIntent(
                PlayerLocomotionMath.ClampInput(_moveAction.ReadValue<Vector2>()),
                _sprintAction.IsPressed());
            var moveControlHeld = false;
            for (var index = 0; index < _moveAction.controls.Count; index++)
            {
                if (_moveAction.controls[index].IsPressed())
                {
                    moveControlHeld = true;
                    break;
                }
            }

            var sprintControlHeld = false;
            for (var index = 0; index < _sprintAction.controls.Count; index++)
            {
                if (_sprintAction.controls[index].IsPressed())
                {
                    sprintControlHeld = true;
                    break;
                }
            }

            var controlHeld = moveControlHeld || sprintControlHeld;
            HasFreshManualInput = controlHeld && !_hadManualInput;
            _hadManualInput = controlHeld;
            IsReadyForApproachArming = mapEnabledAtEntry && !controlHeld;
            return intent;
        }

        public void ClearCachedInput()
        {
            _hadManualInput = false;
            HasFreshManualInput = false;
            IsReadyForApproachArming = false;
        }

        private void Update()
        {
            // Poll focus changes so the Gameplay map state follows text focus even while paused
            // or while player control is disabled (ReadIntent may not be called then).
            UpdateTextFocusState();
        }

        private void OnEnable()
        {
            UpdateMapState();
        }

        private void OnDisable()
        {
            _externalTextSuppression = false;
            DisableAndClear();
        }

        private void OnDestroy()
        {
            _externalTextSuppression = false;
            DisableAndClear();
            ReleaseRuntimeActions();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            HandleApplicationFocus(hasFocus);
        }

        public void HandleApplicationFocus(bool hasFocus)
        {
            _applicationFocused = hasFocus;
            if (!hasFocus)
            {
                DisableAndClear();
                return;
            }

            UpdateMapState();
        }

        private void UpdateTextFocusState()
        {
            var focused = IsTextInputFocused();
            if (focused == _textInputFocused)
            {
                return;
            }

            _textInputFocused = focused;
            if (focused)
            {
                DisableAndClear();
            }

            UpdateMapState();
        }

        private void UpdateMapState()
        {
            if (!_initialized)
            {
                return;
            }

            var shouldEnable = _inputEnableRequested && isActiveAndEnabled && _applicationFocused && !IsSuppressed;
            if (!shouldEnable)
            {
                DisableAndClear();
                return;
            }

            if (!_gameplayMap.enabled)
            {
                _gameplayMap.Enable();
            }
        }

        private static bool IsTextInputFocused()
        {
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            var selected = eventSystem == null ? null : eventSystem.currentSelectedGameObject;
            return selected != null &&
                   (selected.GetComponent<TMPro.TMP_InputField>() != null || selected.GetComponent<UnityEngine.UI.InputField>() != null);
        }



        private void DisableAndClear()
        {
            if (_gameplayMap != null)
            {
                _gameplayMap.Disable();
            }

            ClearCachedInput();
        }



        private void ReleaseRuntimeActions()
        {
            _gameplayMap = null;
            _moveAction = null;
            _sprintAction = null;
            if (_runtimeActions != null)
            {
                UnityEngine.Object.Destroy(_runtimeActions);
                _runtimeActions = null;
            }
        }

        private bool FailInitialization(string field, string message, out string error)
        {
            InitializationError = $"{field}: {message}";
            error = InitializationError;
            ReleaseRuntimeActions();
            return false;
        }
    }
}
