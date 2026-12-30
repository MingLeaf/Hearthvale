using Hearthvale.World;
using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerAnimationDriver animationDriver;
        [SerializeField] private PlayerMovementConfig movementConfig;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private UnityEngine.Camera movementCamera;
        [SerializeField] private WorldBootstrap worldRuntime;
        [SerializeField] private PlayerApproachController approachController;

        private Vector3 _horizontalVelocity;
        private bool _initialized;
        private bool _controlEnabled = true;
        private bool _hasControlAuthorityRequest;
        private bool _cameraBasisFailureLogged;
        private WorldRuntimeSession _lastSession;
        private long _lastConsumedSimulationFrameIndex = -1;
        private bool _approachActive;

        public bool IsInitialized => _initialized;
        public bool ControlEnabled => _controlEnabled;
        public bool IsApproachActive => _approachActive;
        public bool IsApproachArmed => approachController != null && approachController.IsArmed;
        public float CurrentHorizontalSpeed => motor != null ? motor.ActualHorizontalSpeed : 0f;
        public Vector3 CurrentHorizontalVelocity => _horizontalVelocity;
        public PlayerInputReader InputReader => inputReader;
        public PlayerMotor Motor => motor;
        public PlayerAnimationDriver AnimationDriver => animationDriver;
        public PlayerMovementConfig MovementConfig => movementConfig;
        public WorldBootstrap WorldRuntime => worldRuntime;
        public float CurrentSimulationTimeScale { get; private set; } = 1f;
        public float CurrentSimulationDelta { get; private set; }
        public string InitializationError { get; private set; }

        private void Awake()
        {
            TryInitialize();
        }

        private void OnEnable()
        {
            if (!_initialized)
            {
                return;
            }

            animationDriver.ResetSpeed();
            inputReader.SetInputEnabled(_controlEnabled);
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            var deltaTime = ResolveSimulationDelta();
            if (_approachActive)
            {
                UpdateApproach(deltaTime);
                return;
            }

            if (deltaTime <= 0f || !IsFinite(deltaTime))
            {
                _horizontalVelocity = Vector3.zero;
                motor.StopHorizontalImmediately();
                animationDriver.SetSimulationTimeScale(0f);
                return;
            }

            if (!_controlEnabled)
            {
                motor.SetHorizontalVelocity(Vector3.zero);
                motor.Tick(deltaTime);
                animationDriver.Tick(motor.ActualHorizontalSpeed, deltaTime, CurrentSimulationTimeScale);
                return;
            }

            var intent = inputReader.ReadIntent();
            var hasInput = intent.Move.sqrMagnitude > 0.000001f;
            var desiredDirection = Vector3.zero;
            if (hasInput &&
                PlayerLocomotionMath.TryCreateCameraPlanarBasis(
                    movementCamera.transform.forward,
                    movementCamera.transform.right,
                    out var cameraBasis))
            {
                desiredDirection = PlayerLocomotionMath.ResolveWorldDirection(intent.Move, cameraBasis);
                _cameraBasisFailureLogged = false;
            }
            else if (hasInput && !_cameraBasisFailureLogged)
            {
                _cameraBasisFailureLogged = true;
                Debug.LogWarning("[PlayerController] Camera has no usable horizontal movement basis; movement input is ignored.", this);
            }

            var targetSpeed = PlayerLocomotionMath.ResolveTargetSpeed(intent.Move, intent.Sprint, movementConfig);
            _horizontalVelocity = PlayerLocomotionMath.StepHorizontalVelocity(
                _horizontalVelocity,
                desiredDirection,
                targetSpeed,
                deltaTime,
                movementConfig);

            if (desiredDirection.sqrMagnitude > 0.000001f)
            {
                transform.rotation = PlayerLocomotionMath.RotateTowardsDirection(
                    transform.rotation,
                    desiredDirection,
                    movementConfig.TurnSpeedDegrees,
                    deltaTime);
            }

            motor.SetHorizontalVelocity(_horizontalVelocity);
            motor.Tick(deltaTime);
            animationDriver.Tick(motor.ActualHorizontalSpeed, deltaTime, CurrentSimulationTimeScale);
        }

        private void UpdateApproach(float deltaTime)
        {
            if (approachController == null)
            {
                EndApproach();
                return;
            }

            if (!TrySampleApproachIntent(out var manualInput, out var paused))
            {
                CancelActiveApproach(DialogueApproachCancelReason.ControlDisabled);
                return;
            }

            if (manualInput)
            {
                CancelActiveApproach(DialogueApproachCancelReason.ManualInput);
                if (!paused)
                {
                    // Same frame: fall back to normal input handling so held input moves immediately.
                    Update();
                }

                return;
            }

            if (paused)
            {
                _horizontalVelocity = Vector3.zero;
                motor.StopHorizontalImmediately();
                animationDriver.SetSimulationTimeScale(0f);
                return;
            }

            if (!approachController.TryGetStepVelocity(deltaTime, out var desiredVelocity))
            {
                EndApproach();
                return;
            }

            var hasDesired = desiredVelocity.sqrMagnitude > 0.000001f;
            var desiredDirection = hasDesired ? desiredVelocity.normalized : Vector3.zero;
            var targetSpeed = hasDesired ? desiredVelocity.magnitude : 0f;
            _horizontalVelocity = PlayerLocomotionMath.StepHorizontalVelocity(
                _horizontalVelocity,
                desiredDirection,
                targetSpeed,
                deltaTime,
                movementConfig);

            if (desiredDirection.sqrMagnitude > 0.000001f)
            {
                transform.rotation = PlayerLocomotionMath.RotateTowardsDirection(
                    transform.rotation,
                    desiredDirection,
                    movementConfig.TurnSpeedDegrees,
                    deltaTime);
            }

            motor.SetHorizontalVelocity(_horizontalVelocity);
            motor.Tick(deltaTime);
            animationDriver.Tick(motor.ActualHorizontalSpeed, deltaTime, CurrentSimulationTimeScale);
        }

        /// <summary>
        /// Shared approach-frame sampling. Returns false when the approach must end (control lost,
        /// controller missing). Manual input only counts after an unsuppressed zero-intent frame has
        /// armed the approach; suppressed zero-intent frames (text input focused) never arm it.
        /// </summary>
        private bool TrySampleApproachIntent(out bool manualInput, out bool paused)
        {
            manualInput = false;
            // Paused frames still sample intent so manual input can cancel an approach, but the
            // motor never ticks while paused, so cancellation cannot move the player.
            paused = CurrentSimulationDelta <= 0f || !IsFinite(CurrentSimulationDelta);
            if (!_initialized || !_controlEnabled || approachController == null)
            {
                return false;
            }

            inputReader.ReadIntent();
            // Suppressed samples and the first map-reenabled sample never arm/cancel. Once the machine
            // has seen an unsuppressed zero frame, a fresh rising edge is a deliberate interruption.
            var suppressionActive = inputReader.IsSuppressed || !inputReader.IsReadyForApproachArming;
            manualInput = approachController.ObserveIntent(inputReader.HasFreshManualInput, suppressionActive);
            return true;
        }

        public bool TryBeginApproach()
        {
            if (!_initialized || !_controlEnabled || _approachActive)
            {
                return false;
            }

            _approachActive = true;
            _horizontalVelocity = Vector3.zero;
            motor.StopHorizontalImmediately();
            animationDriver.ResetSpeed();
            return true;
        }

        public void EndApproach()
        {
            if (!_approachActive)
            {
                return;
            }

            _approachActive = false;
            _horizontalVelocity = Vector3.zero;
            if (motor != null)
            {
                motor.StopHorizontalImmediately();
            }

            if (animationDriver != null)
            {
                animationDriver.ResetSpeed();
            }
        }

        /// <summary>
        /// Cancels the active approach through its controller so the dialogue owner receives the
        /// terminal outcome (status line + pending request cleanup), then clears local approach state.
        /// </summary>
        private void CancelActiveApproach(DialogueApproachCancelReason reason)
        {
            if (approachController != null && approachController.IsActive)
            {
                approachController.CancelApproach(reason);
            }

            EndApproach();
        }

        public bool TryInitialize()
        {
            if (_initialized)
            {
                return true;
            }

            if (inputReader == null || motor == null || animationDriver == null ||
                movementConfig == null || spawnPoint == null || movementCamera == null || worldRuntime == null)
            {
                return FailInitialization(
                    "Missing reference: PlayerInputReader, PlayerMotor, PlayerAnimationDriver, PlayerMovementConfig, PlayerSpawn, MainCamera, and WorldRuntime are required.");
            }

            if (!movementConfig.TryValidate(out var configField, out var configError))
            {
                return FailInitialization($"PlayerMovementConfig field '{configField}' is invalid: {configError}");
            }

            if (!inputReader.TryInitialize(out var inputError))
            {
                return FailInitialization(inputError);
            }

            if (!motor.TryConfigure(movementConfig, out var motorError))
            {
                return FailInitialization(motorError);
            }

            if (!motor.TrySnapToSpawn(spawnPoint, out var spawnError))
            {
                return FailInitialization(spawnError);
            }

            if (!animationDriver.TryInitialize(movementConfig, out var animationError))
            {
                return FailInitialization(animationError);
            }

            _horizontalVelocity = Vector3.zero;
            if (!_hasControlAuthorityRequest)
            {
                _controlEnabled = true;
            }

            InitializationError = null;
            _initialized = true;
            inputReader.SetInputEnabled(_controlEnabled);
            animationDriver.ResetSpeed();
            CurrentSimulationTimeScale = 1f;
            CurrentSimulationDelta = 0f;
            _lastSession = worldRuntime.Session;
            _lastConsumedSimulationFrameIndex = _lastSession?.SimulationFrameIndex ?? -1;
            return true;
        }

        private float ResolveSimulationDelta()
        {
            if (worldRuntime == null || !worldRuntime.IsInitialized || worldRuntime.Session == null)
            {
                CurrentSimulationTimeScale = 0f;
                CurrentSimulationDelta = 0f;
                return 0f;
            }

            var session = worldRuntime.Session;
            var snapshot = session.CurrentSnapshot;
            CurrentSimulationTimeScale = snapshot.IsPaused ? 0f : snapshot.ScaleMultiplier;
            if (session == _lastSession && session.SimulationFrameIndex <= _lastConsumedSimulationFrameIndex)
            {
                CurrentSimulationDelta = 0f;
                return 0f;
            }

            _lastSession = session;
            _lastConsumedSimulationFrameIndex = session.SimulationFrameIndex;
            CurrentSimulationDelta = (float)session.LastSimulationDeltaSeconds;
            return CurrentSimulationDelta;
        }
        public void SetControlEnabled(bool enabled)
        {
            _hasControlAuthorityRequest = true;
            if (!enabled)
            {
                CancelActiveApproach(DialogueApproachCancelReason.ControlDisabled);
            }

            if (!_initialized)
            {
                _controlEnabled = enabled;
                return;
            }

            if (_controlEnabled == enabled)
            {
                inputReader.SetInputEnabled(enabled);
                return;
            }

            _controlEnabled = enabled;
            if (enabled)
            {
                animationDriver.ResetSpeed();
                inputReader.SetInputEnabled(true);
                return;
            }

            inputReader.SetInputEnabled(false);
            _horizontalVelocity = Vector3.zero;
            motor.StopHorizontalImmediately();
            animationDriver.ResetSpeed();
        }

        public bool TryResetToSpawn()
        {
            if (!_initialized)
            {
                return false;
            }

            CancelActiveApproach(DialogueApproachCancelReason.Disposed);
            if (!motor.TrySnapToSpawn(spawnPoint, out var error))
            {
                return FailInitialization(error);
            }

            _horizontalVelocity = Vector3.zero;
            animationDriver.ResetSpeed();
            inputReader.ClearCachedInput();
            return true;
        }

        private void OnDisable()
        {
            CancelActiveApproach(DialogueApproachCancelReason.Disposed);
            if (inputReader != null)
            {
                inputReader.SetInputEnabled(false);
            }

            if (motor != null)
            {
                motor.StopHorizontalImmediately();
            }

            if (animationDriver != null)
            {
                animationDriver.ResetSpeed();
            }
        }

        private void OnDestroy()
        {
            OnDisable();
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private bool FailInitialization(string message)
        {
            InitializationError = message;
            _initialized = false;
            Debug.LogError($"[PlayerController] Initialization failed at '{name}': {message}", this);
            return false;
        }
    }
}
