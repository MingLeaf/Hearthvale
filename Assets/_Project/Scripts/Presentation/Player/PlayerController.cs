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

        private Vector3 _horizontalVelocity;
        private bool _initialized;
        private bool _controlEnabled = true;
        private bool _hasControlAuthorityRequest;
        private bool _cameraBasisFailureLogged;
        private WorldRuntimeSession _lastSession;
        private long _lastConsumedSimulationFrameIndex = -1;

        public bool IsInitialized => _initialized;
        public bool ControlEnabled => _controlEnabled;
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