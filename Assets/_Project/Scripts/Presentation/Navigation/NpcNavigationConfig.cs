using Hearthvale.Agents;
using UnityEngine;

namespace Hearthvale.Presentation.Navigation
{
    [CreateAssetMenu(menuName = "Hearthvale/NPC Navigation Config", fileName = "NpcNavigationConfig")]
    public sealed class NpcNavigationConfig : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = NpcSimulationPolicy.WalkSpeedMetersPerSecond;
        [SerializeField, Min(1f)] private float turnSpeedDegrees = NpcSimulationPolicy.TurnSpeedDegreesPerSecond;
        [SerializeField, Min(0.001f)] private float maxSubstepSeconds = NpcSimulationPolicy.MaxMovementSubstepSeconds;
        [SerializeField, Min(0.1f)] private float maxSimulationSecondsPerFrame = NpcSimulationPolicy.MaxSimulationSecondsPerFrame;
        [SerializeField, Min(0.001f)] private float cornerSwitchTolerance = NpcSimulationPolicy.CornerSwitchToleranceMeters;

        [Header("Standing Safety")]
        [SerializeField, Min(0.03f)] private float navMeshSampleDistance = NpcSimulationPolicy.NavMeshSampleDistanceMeters;
        [SerializeField, Min(0f)] private float maxHorizontalDeviation = NpcSimulationPolicy.MaxHorizontalDeviationMeters;
        [SerializeField, Min(0.01f)] private float maxVerticalDeviation = NpcSimulationPolicy.MaxVerticalDeviationMeters;
        [SerializeField, Min(0.05f)] private float supportProbeUp = NpcSimulationPolicy.SupportProbeUpMeters;
        [SerializeField, Min(0.1f)] private float supportProbeDistance = NpcSimulationPolicy.SupportProbeDistanceMeters;
        [SerializeField, Min(0.01f)] private float supportHeightTolerance = NpcSimulationPolicy.SupportHeightToleranceMeters;
        [SerializeField, Range(1f, 80f)] private float maxSupportSlopeDegrees = NpcSimulationPolicy.MaxSupportSlopeDegrees;

        [Header("Arrival and Recovery")]
        [SerializeField, Min(0.01f)] private float arrivalDistance = NpcSimulationPolicy.ArrivalDistanceMeters;
        [SerializeField, Range(0.1f, 90f)] private float arrivalFacingToleranceDegrees = NpcSimulationPolicy.ArrivalFacingToleranceDegrees;
        [SerializeField, Min(0.05f)] private float stuckWindowSimulationSeconds = (float)NpcSimulationPolicy.StuckWindowSimulationSeconds;
        [SerializeField, Range(0, 3)] private int maxAutomaticReplansPerCommand = NpcSimulationPolicy.MaxAutomaticReplansPerCommand;

        [Header("Character Controller")]
        [SerializeField, Min(0.1f)] private float controllerHeight = 1.8f;
        [SerializeField, Min(0.05f)] private float controllerRadius = 0.32f;
        [SerializeField, Min(0f)] private float controllerCenterY = 0.9f;
        [SerializeField, Min(0f)] private float stepOffset = 0.3f;
        [SerializeField, Range(1f, 89f)] private float slopeLimit = 45f;
        [SerializeField, Min(0.001f)] private float skinWidth = 0.03f;
        [SerializeField] private float gravity = -28f;
        [SerializeField] private float groundedVerticalSpeed = -2f;
        public float WalkSpeed => walkSpeed;
        public float TurnSpeedDegrees => turnSpeedDegrees;
        public float MaxSubstepSeconds => maxSubstepSeconds;
        public float MaxSimulationSecondsPerFrame => maxSimulationSecondsPerFrame;
        public float CornerSwitchTolerance => cornerSwitchTolerance;
        public float NavMeshSampleDistance => navMeshSampleDistance;
        public float MaxHorizontalDeviation => maxHorizontalDeviation;
        public float MaxVerticalDeviation => maxVerticalDeviation;
        public float SupportProbeUp => supportProbeUp;
        public float SupportProbeDistance => supportProbeDistance;
        public float SupportHeightTolerance => supportHeightTolerance;
        public float MaxSupportSlopeDegrees => maxSupportSlopeDegrees;
        public float ArrivalDistance => arrivalDistance;
        public float ArrivalFacingToleranceDegrees => arrivalFacingToleranceDegrees;
        public float StuckWindowSimulationSeconds => stuckWindowSimulationSeconds;
        public int MaxAutomaticReplansPerCommand => maxAutomaticReplansPerCommand;
        public float ControllerHeight => controllerHeight;
        public float ControllerRadius => controllerRadius;
        public float ControllerCenterY => controllerCenterY;
        public float StepOffset => stepOffset;
        public float SlopeLimit => slopeLimit;
        public float SkinWidth => skinWidth;
        public float Gravity => gravity;
        public float GroundedVerticalSpeed => groundedVerticalSpeed;
        public bool TryValidate(out string error)
        {
            if (!IsFinitePositive(walkSpeed) || !IsFinitePositive(turnSpeedDegrees) ||
                !IsFinitePositive(maxSubstepSeconds) || maxSubstepSeconds > 0.1f ||
                !IsFinitePositive(maxSimulationSecondsPerFrame) ||
                maxSimulationSecondsPerFrame < maxSubstepSeconds ||
                !IsFiniteNonNegative(cornerSwitchTolerance) || cornerSwitchTolerance >= arrivalDistance ||
                !IsFinitePositive(navMeshSampleDistance) || navMeshSampleDistance <= maxHorizontalDeviation ||
                !IsFiniteNonNegative(maxHorizontalDeviation) ||
                !IsFinitePositive(maxVerticalDeviation) ||
                !IsFinitePositive(supportProbeUp) || !IsFinitePositive(supportProbeDistance) ||
                supportProbeDistance <= supportProbeUp ||
                !IsFinitePositive(supportHeightTolerance) ||
                !IsFinitePositive(maxSupportSlopeDegrees) || maxSupportSlopeDegrees >= 89f ||
                !IsFinitePositive(arrivalDistance) || arrivalDistance > 1f ||
                !IsFinitePositive(arrivalFacingToleranceDegrees) || arrivalFacingToleranceDegrees >= 180f ||
                !IsFinitePositive(stuckWindowSimulationSeconds) ||
                maxAutomaticReplansPerCommand < 0 || maxAutomaticReplansPerCommand > 3 ||
                !IsFinitePositive(controllerHeight) || !IsFinitePositive(controllerRadius) ||
                controllerRadius >= controllerHeight * 0.5f ||
                !IsFinitePositive(controllerCenterY) ||
                controllerCenterY - controllerHeight * 0.5f < -0.05f ||
                controllerCenterY + controllerHeight * 0.5f > controllerHeight + 0.05f ||
                !IsFiniteNonNegative(stepOffset) || stepOffset >= controllerHeight * 0.5f ||
                !IsFinitePositive(slopeLimit) || slopeLimit >= 90f ||
                !IsFinitePositive(skinWidth) || skinWidth > controllerRadius * 0.2f ||
                gravity >= 0f || float.IsNaN(gravity) || float.IsInfinity(gravity) ||
                groundedVerticalSpeed > 0f || float.IsNaN(groundedVerticalSpeed) || float.IsInfinity(groundedVerticalSpeed))
            {
                error = "NpcNavigationConfig contains an invalid or inconsistent value.";
                return false;
            }

            error = null;
            return true;
        }

        public bool TryValidateSimulationDelta(double simulationDeltaSeconds, out NpcNavigationFailure failure)
        {
            if (double.IsNaN(simulationDeltaSeconds) || double.IsInfinity(simulationDeltaSeconds) || simulationDeltaSeconds < 0d)
            {
                failure = NpcNavigationFailure.InvalidSimulationDelta;
                return false;
            }

            if (simulationDeltaSeconds > maxSimulationSecondsPerFrame)
            {
                failure = NpcNavigationFailure.SimulationDeltaExceeded;
                return false;
            }

            failure = NpcNavigationFailure.None;
            return true;
        }
        private static bool IsFinitePositive(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
        private static bool IsFiniteNonNegative(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
    }
}




