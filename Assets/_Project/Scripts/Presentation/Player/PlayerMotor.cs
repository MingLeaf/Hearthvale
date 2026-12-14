using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        private const float SpawnProbeHeight = 2f;
        private const float SpawnProbeDistance = 8f;
        private const float SpawnGroundOffset = 0.04f;

        [SerializeField] private CharacterController controller;

        private PlayerMovementConfig _config;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _actualHorizontalSpeed;
        private bool _grounded;
        private bool _configured;

        public CharacterController Controller => controller;
        public bool IsConfigured => _configured;
        public bool IsGrounded => _grounded;
        public Vector3 HorizontalVelocity => _horizontalVelocity;
        public float VerticalVelocity => _verticalVelocity;
        public float ActualHorizontalSpeed => _actualHorizontalSpeed;

        public bool TryConfigure(PlayerMovementConfig config, out string error)
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            if (controller == null)
            {
                error = "CharacterController reference is missing.";
                return false;
            }

            if (config == null)
            {
                error = "PlayerMovementConfig reference is missing.";
                return false;
            }

            if (!config.TryValidate(out var fieldName, out var configError))
            {
                error = $"PlayerMovementConfig field '{fieldName}' is invalid: {configError}";
                return false;
            }

            _config = config;
            controller.enabled = true;
            controller.height = config.ControllerHeight;
            controller.radius = config.ControllerRadius;
            controller.center = Vector3.up * config.ControllerCenterY;
            controller.stepOffset = config.StepOffset;
            controller.slopeLimit = config.SlopeLimit;
            controller.skinWidth = config.SkinWidth;
            controller.minMoveDistance = 0f;
            ResetMotion();
            _configured = true;
            error = null;
            return true;
        }

        public bool TrySnapToSpawn(Transform spawnPoint, out string error)
        {
            if (!_configured)
            {
                error = "PlayerMotor must be configured before spawn initialization.";
                return false;
            }

            if (spawnPoint == null)
            {
                error = "PlayerSpawn Transform is missing.";
                return false;
            }

            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            var probeOrigin = spawnPoint.position + Vector3.up * SpawnProbeHeight;
            var probeRadius = Mathf.Max(0.05f, controller.radius * 0.75f);
            if (!Physics.SphereCast(
                    probeOrigin,
                    probeRadius,
                    Vector3.down,
                    out var hit,
                    SpawnProbeDistance,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                transform.position = spawnPoint.position;
                controller.enabled = true;
                error = $"No supporting surface found below PlayerSpawn '{spawnPoint.name}' from {probeOrigin}.";
                return false;
            }

            transform.SetPositionAndRotation(
                hit.point + Vector3.up * SpawnGroundOffset,
                spawnPoint.rotation);
            controller.enabled = true;
            ResetMotion();
            controller.Move(Vector3.down * 0.01f);
            _grounded = controller.isGrounded;
            error = null;
            return true;
        }

        public void SetHorizontalVelocity(Vector3 velocity)
        {
            velocity.y = 0f;
            _horizontalVelocity = PlayerLocomotionMath.IsFinite(velocity) ? velocity : Vector3.zero;
        }

        public void StopHorizontalImmediately()
        {
            _horizontalVelocity = Vector3.zero;
            _actualHorizontalSpeed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!_configured || controller == null || !controller.enabled || deltaTime <= 0f || !IsFinite(deltaTime))
            {
                return;
            }

            var before = transform.position;
            var remaining = deltaTime;
            while (remaining > 0.000001f)
            {
                var step = Mathf.Min(remaining, _config.MotorSubstepSeconds);
                if (controller.isGrounded && _verticalVelocity <= 0f)
                {
                    _verticalVelocity = _config.GroundedVerticalSpeed;
                }
                else
                {
                    _verticalVelocity += _config.Gravity * step;
                }

                var motion = _horizontalVelocity + Vector3.up * _verticalVelocity;
                controller.Move(motion * step);
                _grounded = controller.isGrounded;
                if (_grounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = _config.GroundedVerticalSpeed;
                }

                remaining -= step;
            }

            var displacement = transform.position - before;
            displacement.y = 0f;
            _actualHorizontalSpeed = displacement.magnitude / Mathf.Max(deltaTime, 0.0001f);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public void ResetMotion()
        {
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _actualHorizontalSpeed = 0f;
            _grounded = controller != null && controller.enabled && controller.isGrounded;
        }
    }
}