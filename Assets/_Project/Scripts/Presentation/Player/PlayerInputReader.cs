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

        private InputActionMap _gameplayMap;
        private InputAction _moveAction;
        private InputAction _sprintAction;
        private Vector2 _moveValue;
        private bool _sprintHeld;
        private bool _initialized;
        private bool _inputEnableRequested;
        private bool _callbacksAttached;
        private bool _refreshFromDevicePending = true;

        public bool IsInitialized => _initialized;
        public bool InputEnabled => _inputEnableRequested;
        public InputActionAsset GameplayActions => gameplayActions;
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

            _gameplayMap = gameplayActions.FindActionMap(GameplayMapName, false);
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
            if (_gameplayMap.enabled && _callbacksAttached)
            {
                _refreshFromDevicePending = true;
                return;
            }

            AttachCallbacks();
            _gameplayMap.Enable();
            _moveValue = Vector2.zero;
            _sprintHeld = false;
            _refreshFromDevicePending = true;
        }

        public PlayerInputIntent ReadIntent()
        {
            if (!_initialized || !_inputEnableRequested || !_gameplayMap.enabled)
            {
                return default;
            }

            if (_refreshFromDevicePending)
            {
                _refreshFromDevicePending = false;
                _moveValue = _moveAction.ReadValue<Vector2>();
                _sprintHeld = _sprintAction.IsPressed();
            }

            return new PlayerInputIntent(
                PlayerLocomotionMath.ClampInput(_moveValue),
                _sprintHeld);
        }

        public void ClearCachedInput()
        {
            _moveValue = Vector2.zero;
            _sprintHeld = false;
            _refreshFromDevicePending = true;
        }

        private void OnDisable()
        {
            DisableAndClear();
        }

        private void OnDestroy()
        {
            DisableAndClear();
        }

        private void AttachCallbacks()
        {
            if (_callbacksAttached)
            {
                return;
            }

            _moveAction.performed += HandleMove;
            _moveAction.canceled += HandleMove;
            _sprintAction.performed += HandleSprint;
            _sprintAction.canceled += HandleSprint;
            _callbacksAttached = true;
        }

        private void DetachCallbacks()
        {
            if (!_callbacksAttached)
            {
                return;
            }

            _moveAction.performed -= HandleMove;
            _moveAction.canceled -= HandleMove;
            _sprintAction.performed -= HandleSprint;
            _sprintAction.canceled -= HandleSprint;
            _callbacksAttached = false;
        }

        private void DisableAndClear()
        {
            if (_gameplayMap != null)
            {
                _gameplayMap.Disable();
            }

            DetachCallbacks();
            ClearCachedInput();
        }

        private void HandleMove(InputAction.CallbackContext context)
        {
            _moveValue = PlayerLocomotionMath.ClampInput(context.ReadValue<Vector2>());
            _refreshFromDevicePending = false;
        }

        private void HandleSprint(InputAction.CallbackContext context)
        {
            _sprintHeld = context.ReadValue<float>() > 0.5f;
            _refreshFromDevicePending = false;
        }

        private bool FailInitialization(string field, string message, out string error)
        {
            InitializationError = $"{field}: {message}";
            error = InitializationError;
            return false;
        }
    }
}