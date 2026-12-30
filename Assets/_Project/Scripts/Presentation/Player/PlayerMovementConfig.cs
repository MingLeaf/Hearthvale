using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Hearthvale/Player/Movement Config")]
    public sealed class PlayerMovementConfig : ScriptableObject
    {
        public const float DefaultSprintSpeed = 4.8f;
        [Header("Locomotion")]
        [SerializeField, Min(0.01f)] private float walkSpeed = 2.1f;
        [SerializeField, Min(0.01f)] private float sprintSpeed = 4.8f;
        [SerializeField, Min(0f)] private float acceleration = 14f;
        [SerializeField, Min(0f)] private float deceleration = 20f;
        [SerializeField, Min(0f)] private float turnSpeedDegrees = 540f;

        [Header("Vertical")]
        [SerializeField] private float gravity = -28f;
        [SerializeField] private float groundedVerticalSpeed = -2f;

        [Header("Character Controller")]
        [SerializeField, Min(0.1f)] private float controllerHeight = 1.8f;
        [SerializeField, Min(0.05f)] private float controllerRadius = 0.32f;
        [SerializeField, Min(0f)] private float controllerCenterY = 0.9f;
        [SerializeField, Min(0f)] private float stepOffset = 0.3f;
        [SerializeField, Range(1f, 89f)] private float slopeLimit = 45f;
        [SerializeField, Min(0.001f)] private float skinWidth = 0.03f;
        [SerializeField, Min(0.001f)] private float motorSubstepSeconds = 0.05f;

        [Header("Animation")]
        [SerializeField, Min(0f)] private float animationDamping = 0.08f;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float TurnSpeedDegrees => turnSpeedDegrees;
        public float Gravity => gravity;
        public float GroundedVerticalSpeed => groundedVerticalSpeed;
        public float ControllerHeight => controllerHeight;
        public float ControllerRadius => controllerRadius;
        public float ControllerCenterY => controllerCenterY;
        public float StepOffset => stepOffset;
        public float SlopeLimit => slopeLimit;
        public float SkinWidth => skinWidth;
        public float MotorSubstepSeconds => motorSubstepSeconds;
        public float AnimationDamping => animationDamping;

        public bool TryValidate(out string fieldName, out string message)
        {
            return ValidatePositive(walkSpeed, nameof(walkSpeed), out fieldName, out message)
                   && ValidatePositive(sprintSpeed, nameof(sprintSpeed), out fieldName, out message)
                   && sprintSpeed > walkSpeed
                   && ValidateNonNegative(acceleration, nameof(acceleration), out fieldName, out message)
                   && ValidateNonNegative(deceleration, nameof(deceleration), out fieldName, out message)
                   && ValidatePositive(turnSpeedDegrees, nameof(turnSpeedDegrees), out fieldName, out message)
                   && gravity < 0f
                   && ValidateNonPositive(groundedVerticalSpeed, nameof(groundedVerticalSpeed), out fieldName, out message)
                   && ValidatePositive(controllerHeight, nameof(controllerHeight), out fieldName, out message)
                   && ValidatePositive(controllerRadius, nameof(controllerRadius), out fieldName, out message)
                   && controllerRadius < controllerHeight * 0.5f
                   && controllerCenterY > 0f
                   && controllerCenterY - controllerHeight * 0.5f >= -0.05f
                   && controllerCenterY + controllerHeight * 0.5f <= controllerHeight + 0.05f
                   && ValidateNonNegative(stepOffset, nameof(stepOffset), out fieldName, out message)
                   && stepOffset < controllerHeight * 0.5f
                   && slopeLimit > 0f
                   && slopeLimit < 90f
                   && ValidatePositive(skinWidth, nameof(skinWidth), out fieldName, out message)
                   && skinWidth <= controllerRadius * 0.2f
                   && ValidatePositive(motorSubstepSeconds, nameof(motorSubstepSeconds), out fieldName, out message)
                   && motorSubstepSeconds <= 0.1f
                   && ValidateNonNegative(animationDamping, nameof(animationDamping), out fieldName, out message);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool ValidatePositive(float value, string candidate, out string fieldName, out string message)
        {
            if (IsFinite(value) && value > 0f)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = $"Value must be finite and greater than zero; actual={value}.";
            return false;
        }

        private static bool ValidateNonNegative(float value, string candidate, out string fieldName, out string message)
        {
            if (IsFinite(value) && value >= 0f)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = $"Value must be finite and non-negative; actual={value}.";
            return false;
        }

        private static bool ValidateNonPositive(float value, string candidate, out string fieldName, out string message)
        {
            if (IsFinite(value) && value <= 0f)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = $"Value must be finite and non-positive; actual={value}.";
            return false;
        }
    }
}