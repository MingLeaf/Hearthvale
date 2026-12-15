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

        public bool IsInitialized => _initialized;
        public bool InputEnabled => _inputEnableRequested;
        public bool GameplayMapEnabled => _gameplayMap != null && _gameplayMap.enabled;
        public bool ApplicationFocused => _applicationFocused;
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

        public PlayerInputIntent ReadIntent()
        {
            if (!_initialized || !_inputEnableRequested || !_gameplayMap.enabled)
            {
                return default;
            }

            return new PlayerInputIntent(
                PlayerLocomotionMath.ClampInput(_moveAction.ReadValue<Vector2>()),
                _sprintAction.IsPressed());
        }

        public void ClearCachedInput()
        {
            // Input is sampled from the current device state on every ReadIntent call.
        }

        private void OnEnable()
        {
            UpdateMapState();
        }

        private void OnDisable()
        {
            DisableAndClear();
        }

        private void OnDestroy()
        {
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

        private void UpdateMapState()
        {
            if (!_initialized)
            {
                return;
            }

            var shouldEnable = _inputEnableRequested && isActiveAndEnabled && _applicationFocused;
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
