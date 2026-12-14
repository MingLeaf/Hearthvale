using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    public readonly struct CameraPlanarBasis
    {
        public CameraPlanarBasis(Vector3 forward, Vector3 right)
        {
            Forward = forward;
            Right = right;
        }

        public Vector3 Forward { get; }
        public Vector3 Right { get; }
    }

    public static class PlayerLocomotionMath
    {
        private const float MinimumPlanarMagnitudeSquared = 0.0001f;
        private const float MinimumInputMagnitudeSquared = 0.000001f;

        public static bool TryCreateCameraPlanarBasis(
            Vector3 cameraForward,
            Vector3 cameraRight,
            out CameraPlanarBasis basis)
        {
            basis = default;
            if (!IsFinite(cameraForward) || !IsFinite(cameraRight))
            {
                return false;
            }

            var planarForward = Vector3.ProjectOnPlane(cameraForward, Vector3.up);
            if (planarForward.sqrMagnitude < MinimumPlanarMagnitudeSquared)
            {
                return false;
            }

            planarForward.Normalize();
            var derivedRight = Vector3.Cross(Vector3.up, planarForward);
            if (derivedRight.sqrMagnitude < MinimumPlanarMagnitudeSquared)
            {
                return false;
            }

            derivedRight.Normalize();
            if (Vector3.Dot(derivedRight, cameraRight) < 0f)
            {
                derivedRight = -derivedRight;
            }

            basis = new CameraPlanarBasis(planarForward, derivedRight);
            return IsFinite(basis.Forward) && IsFinite(basis.Right);
        }

        public static Vector2 ClampInput(Vector2 input)
        {
            if (!IsFinite(input))
            {
                return Vector2.zero;
            }

            return Vector2.ClampMagnitude(input, 1f);
        }

        public static Vector3 ResolveWorldDirection(Vector2 input, CameraPlanarBasis basis)
        {
            input = ClampInput(input);
            return basis.Right * input.x + basis.Forward * input.y;
        }

        public static float ResolveTargetSpeed(Vector2 input, bool sprint, PlayerMovementConfig config)
        {
            if (config == null || ClampInput(input).sqrMagnitude <= MinimumInputMagnitudeSquared)
            {
                return 0f;
            }

            return sprint ? config.SprintSpeed : config.WalkSpeed;
        }

        public static Vector3 StepHorizontalVelocity(
            Vector3 currentVelocity,
            Vector3 desiredDirection,
            float targetSpeed,
            float deltaTime,
            PlayerMovementConfig config)
        {
            if (config == null || !IsFinite(currentVelocity) || !IsFinite(desiredDirection) || !IsFinite(targetSpeed) || !IsFinite(deltaTime))
            {
                return Vector3.zero;
            }

            deltaTime = Mathf.Max(0f, deltaTime);
            targetSpeed = Mathf.Max(0f, targetSpeed);
            desiredDirection.y = 0f;
            if (desiredDirection.sqrMagnitude < MinimumInputMagnitudeSquared || targetSpeed <= 0f)
            {
                desiredDirection = Vector3.zero;
                targetSpeed = 0f;
            }
            else
            {
                desiredDirection.Normalize();
            }

            var targetVelocity = desiredDirection * targetSpeed;
            var rate = targetVelocity.sqrMagnitude < currentVelocity.sqrMagnitude
                ? config.Deceleration
                : config.Acceleration;
            return Vector3.MoveTowards(currentVelocity, targetVelocity, rate * deltaTime);
        }

        public static Quaternion RotateTowardsDirection(
            Quaternion currentRotation,
            Vector3 desiredDirection,
            float turnSpeedDegrees,
            float deltaTime)
        {
            if (!IsFinite(desiredDirection) || !IsFinite(turnSpeedDegrees) || !IsFinite(deltaTime))
            {
                return currentRotation;
            }

            desiredDirection.y = 0f;
            if (desiredDirection.sqrMagnitude < MinimumInputMagnitudeSquared || turnSpeedDegrees <= 0f || deltaTime <= 0f)
            {
                return currentRotation;
            }

            var targetRotation = Quaternion.LookRotation(desiredDirection.normalized, Vector3.up);
            return Quaternion.RotateTowards(currentRotation, targetRotation, turnSpeedDegrees * deltaTime);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        public static bool IsFinite(Vector2 value)
        {
            return IsFinite(value.x) && IsFinite(value.y);
        }
    }
}