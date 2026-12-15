using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hearthvale.Presentation.CameraSystem
{
    public readonly struct ObserverCameraInput
    {
        public ObserverCameraInput(Vector2 move, bool boost, Vector2 rotateDelta, float zoomDelta)
        {
            Move = move;
            Boost = boost;
            RotateDelta = rotateDelta;
            ZoomDelta = zoomDelta;
        }

        public Vector2 Move { get; }
        public bool Boost { get; }
        public Vector2 RotateDelta { get; }
        public float ZoomDelta { get; }
    }

    [DisallowMultipleComponent]
    public sealed class CameraInputReader : MonoBehaviour
    {
        public const string ObserverMapName = "ObserverCamera";
        public const string ModeMapName = "ModeControl";
        public const string MoveActionName = "Move";
        public const string BoostActionName = "Boost";
        public const string RotateActionName = "Rotate";
        public const string RotateModifierActionName = "RotateModifier";
        public const string ZoomActionName = "Zoom";
        public const string ToggleActionName = "ToggleObserver";

        [SerializeField] private InputActionAsset actions;

        private InputActionAsset _runtimeActions;
        private InputActionMap _observerMap;
        private InputActionMap _modeMap;
        private InputAction _moveAction;
        private InputAction _boostAction;
        private InputAction _rotateAction;
        private InputAction _rotateModifierAction;
        private InputAction _zoomAction;
        private InputAction _toggleAction;

        private bool _initialized;
        private bool _observerInputEnabled;
        private bool _modeControlEnabled;
        private bool _applicationFocused = true;
        private bool _externalTextSuppression;
        private bool _textInputFocused;
        private bool _toggleCallbacksAttached;
        private bool _toggleReleaseRequired;
        private bool _toggleRequested;
        private bool _rotating;
        private Vector2 _moveValue;
        private bool _boostHeld;
        private Vector2 _rotateAccumulator;
        private float _zoomAccumulator;
        private Vector2 _lastMoveDeviceValue;
        private bool _lastBoostDeviceValue;
        private Vector2 _lastRotateDeviceValue;
        private float _lastZoomDeviceValue;

        public event Action<bool> ApplicationFocusChanged;

        public bool IsInitialized => _initialized;
        public bool ObserverInputEnabled => _observerInputEnabled;
        public bool ObserverMapEnabled => _observerMap != null && _observerMap.enabled;
        public bool ModeControlEnabled => _modeControlEnabled;
        public bool ModeMapEnabled => _modeMap != null && _modeMap.enabled;
        public bool ApplicationFocused => _applicationFocused;
        public bool ExternalTextSuppression => _externalTextSuppression;
        public bool IsSuppressed => !_applicationFocused || _textInputFocused || _externalTextSuppression;
        public bool IsRotating => _rotating;
        public string InitializationError { get; private set; }

        public bool TryInitialize(out string error)
        {
            if (_initialized)
            {
                error = null;
                return true;
            }

            if (actions == null)
            {
                return Fail("actions", "InputActionAsset reference is missing.", out error);
            }

            _runtimeActions = UnityEngine.Object.Instantiate(actions);
            _observerMap = _runtimeActions.FindActionMap(ObserverMapName, false);
            _modeMap = _runtimeActions.FindActionMap(ModeMapName, false);
            if (_observerMap == null || _modeMap == null)
            {
                return Fail("maps", "ObserverCamera and ModeControl action maps are required.", out error);
            }

            _moveAction = RequireAction(_observerMap, MoveActionName, InputActionType.Value, out error);
            _boostAction = RequireAction(_observerMap, BoostActionName, InputActionType.Button, out error);
            _rotateAction = RequireAction(_observerMap, RotateActionName, InputActionType.Value, out error);
            _rotateModifierAction = RequireAction(_observerMap, RotateModifierActionName, InputActionType.Button, out error);
            _zoomAction = RequireAction(_observerMap, ZoomActionName, InputActionType.Value, out error);
            _toggleAction = RequireAction(_modeMap, ToggleActionName, InputActionType.Button, out error);
            if (_moveAction == null || _boostAction == null || _rotateAction == null ||
                _rotateModifierAction == null || _zoomAction == null || _toggleAction == null)
            {
                ReleaseRuntimeActions();
                return false;
            }

            _initialized = true;
            InitializationError = null;
            error = null;
            return true;
        }

        public void SetObserverInputEnabled(bool enabled)
        {
            _observerInputEnabled = enabled;
            UpdateMapStates();
        }

        public void SetModeControlEnabled(bool enabled)
        {
            _modeControlEnabled = enabled;
            UpdateMapStates();
        }

        public void SetExternalTextSuppression(bool suppressed)
        {
            if (_externalTextSuppression == suppressed)
            {
                return;
            }

            _externalTextSuppression = suppressed;
            _toggleReleaseRequired = IsTogglePhysicallyPressed();
            if (suppressed)
            {
                ClearCachedInput();
            }
            else
            {
                ResampleCurrentDeviceState();
            }

            UpdateMapStates();
        }

        public void ClearCachedInput()
        {
            _toggleRequested = false;
            _rotating = false;
            _moveValue = Vector2.zero;
            _lastMoveDeviceValue = Vector2.zero;
            _boostHeld = false;
            _lastBoostDeviceValue = false;
            _rotateAccumulator = Vector2.zero;
            _lastRotateDeviceValue = Vector2.zero;
            _zoomAccumulator = 0f;
            _lastZoomDeviceValue = 0f;
        }

        public bool TryConsumeToggleRequest()
        {
            if (!_toggleRequested)
            {
                return false;
            }

            _toggleRequested = false;
            return true;
        }

        public ObserverCameraInput ReadObserverInput()
        {
            if (!_initialized || !_observerInputEnabled || !_observerMap.enabled || IsSuppressed)
            {
                return default;
            }

            var pointerOverUi = IsPointerOverUi();
            var move = ObserverCameraMath.ClampInput(_moveAction.ReadValue<Vector2>());
            var boost = _boostAction.IsPressed();
            var rotateModifier = _rotateModifierAction.IsPressed();
            if (!rotateModifier)
            {
                _rotating = false;
            }
            else if (!_rotating && !pointerOverUi)
            {
                _rotating = true;
            }

            if (_rotating)
            {
                var delta = _rotateAction.ReadValue<Vector2>();
                if (ObserverCameraMath.IsFinite(delta))
                {
                    _rotateAccumulator += delta;
                }
            }

            if (!pointerOverUi && _zoomAction.enabled)
            {
                var zoom = _zoomAction.ReadValue<float>();
                if (ObserverCameraMath.IsFinite(zoom))
                {
                    _zoomAccumulator += ObserverCameraMath.NormalizeZoomDelta(zoom);
                }
            }

            var result = new ObserverCameraInput(move, boost, _rotateAccumulator, _zoomAccumulator);
            _rotateAccumulator = Vector2.zero;
            _zoomAccumulator = 0f;
            return result;
        }

        public void HandleApplicationFocus(bool hasFocus)
        {
            _applicationFocused = hasFocus;
            if (!hasFocus)
            {
                ClearCachedInput();
            }
            else
            {
                _toggleReleaseRequired = IsTogglePhysicallyPressed();
                ResampleCurrentDeviceState();
            }

            UpdateMapStates();
            ApplicationFocusChanged?.Invoke(hasFocus);
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            var textFocused = IsTextInputFocused();
            if (textFocused != _textInputFocused)
            {
                _textInputFocused = textFocused;
                _toggleReleaseRequired = IsTogglePhysicallyPressed();
                if (_textInputFocused)
                {
                    ClearCachedInput();
                }
                else
                {
                    ResampleCurrentDeviceState();
                }

                UpdateMapStates();
            }

            if (!IsSuppressed && _modeMap.enabled && _toggleReleaseRequired && !_toggleAction.IsPressed())
            {
                _toggleReleaseRequired = false;
            }

            if (_observerMap != null && _observerMap.enabled)
            {
                _moveValue = _moveAction.ReadValue<Vector2>();
                _boostHeld = _boostAction.IsPressed();
            }
        }

        private void OnEnable()
        {
            UpdateMapStates();
        }

        private void OnDisable()
        {
            DisableAllInput();
        }

        private void OnDestroy()
        {
            DisableAllInput();
            ReleaseRuntimeActions();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            HandleApplicationFocus(hasFocus);
        }

        private void UpdateMapStates()
        {
            if (!_initialized)
            {
                return;
            }

            var active = isActiveAndEnabled && _applicationFocused && !IsSuppressed;
            var observerShouldEnable = active && _observerInputEnabled;
            var modeShouldEnable = active && _modeControlEnabled;

            if (observerShouldEnable)
            {
                if (!_observerMap.enabled)
                {
                    _observerMap.Enable();
                    ResampleCurrentDeviceState();
                }
            }
            else
            {
                if (_observerMap.enabled)
                {
                    _observerMap.Disable();
                }

                _rotating = false;
                _moveValue = Vector2.zero;
                _boostHeld = false;
                _rotateAccumulator = Vector2.zero;
                _zoomAccumulator = 0f;
            }

            if (modeShouldEnable)
            {
                AttachToggleCallback();
                if (!_modeMap.enabled)
                {
                    _modeMap.Enable();
                }
            }
            else
            {
                if (_modeMap.enabled)
                {
                    _modeMap.Disable();
                }

                DetachToggleCallback();
                _toggleRequested = false;
            }
        }

        private bool IsTogglePhysicallyPressed()
        {
            if (_toggleAction == null)
            {
                return false;
            }

            var controls = _toggleAction.controls;
            for (var index = 0; index < controls.Count; index++)
            {
                var control = controls[index];
                if (control != null && control.IsPressed())
                {
                    return true;
                }
            }

            return false;
        }

        private void ResampleCurrentDeviceState()
        {
            if (!_initialized)
            {
                return;
            }

            _moveValue = _observerMap.enabled ? ObserverCameraMath.ClampInput(_moveAction.ReadValue<Vector2>()) : Vector2.zero;
            _boostHeld = _observerMap.enabled && _boostAction.IsPressed();
            _lastMoveDeviceValue = _moveValue;
            _lastBoostDeviceValue = _boostHeld;
            _lastRotateDeviceValue = _observerMap.enabled ? _rotateAction.ReadValue<Vector2>() : Vector2.zero;
            _lastZoomDeviceValue = _observerMap.enabled ? _zoomAction.ReadValue<float>() : 0f;
            _rotateAccumulator = Vector2.zero;
            _zoomAccumulator = 0f;
            _rotating = false;
        }

        private void DisableAllInput()
        {
            if (_observerMap != null)
            {
                _observerMap.Disable();
            }

            if (_modeMap != null)
            {
                _modeMap.Disable();
            }

            DetachToggleCallback();
            ClearCachedInput();
        }

        private void AttachToggleCallback()
        {
            if (_toggleCallbacksAttached || _toggleAction == null)
            {
                return;
            }

            _toggleAction.performed += HandleTogglePerformed;
            _toggleCallbacksAttached = true;
        }

        private void DetachToggleCallback()
        {
            if (!_toggleCallbacksAttached || _toggleAction == null)
            {
                return;
            }

            _toggleAction.performed -= HandleTogglePerformed;
            _toggleCallbacksAttached = false;
        }

        private void HandleTogglePerformed(InputAction.CallbackContext context)
        {
            if (IsSuppressed || !_modeMap.enabled || _toggleReleaseRequired)
            {
                return;
            }

            _toggleRequested = true;
        }

        private static InputAction RequireAction(InputActionMap map, string actionName, InputActionType type, out string error)
        {
            var action = map.FindAction(actionName, false);
            if (action == null || action.type != type)
            {
                error = $"Action '{actionName}' on map '{map.name}' must exist as {type}.";
                return null;
            }

            error = null;
            return action;
        }

        private void ReleaseRuntimeActions()
        {
            _observerMap = null;
            _modeMap = null;
            _moveAction = null;
            _boostAction = null;
            _rotateAction = null;
            _rotateModifierAction = null;
            _zoomAction = null;
            _toggleAction = null;
            _toggleCallbacksAttached = false;
            if (_runtimeActions != null)
            {
                UnityEngine.Object.Destroy(_runtimeActions);
                _runtimeActions = null;
            }
        }

        private bool Fail(string field, string message, out string error)
        {
            InitializationError = field + ": " + message;
            error = InitializationError;
            _initialized = false;
            ReleaseRuntimeActions();
            return false;
        }

        private bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private bool IsTextInputFocused()
        {
            if (_externalTextSuppression)
            {
                return true;
            }

            var selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            return selected != null &&
                   (selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null);
        }
    }
}
