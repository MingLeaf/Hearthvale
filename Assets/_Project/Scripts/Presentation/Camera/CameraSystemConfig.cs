using UnityEngine;

namespace Hearthvale.Presentation.CameraSystem
{
    [CreateAssetMenu(fileName = "CameraSystemConfig", menuName = "Hearthvale/Camera System Config")]
    public sealed class CameraSystemConfig : ScriptableObject
    {
        [Header("Resident Mode")]
        [SerializeField, Min(0.1f)] private float residentFollowHeight = 1.15f;
        [SerializeField] private float residentYaw = 320f;
        [SerializeField, Range(0f, 89f)] private float residentPitch = 47f;
        [SerializeField, Min(0.1f)] private float residentDistance = 14f;
        [SerializeField, Min(0.05f)] private float residentMinDistance = 3f;
        [SerializeField, Min(0.01f)] private float residentFollowSmoothTime = 0.12f;
        [SerializeField, Min(0.01f)] private float cameraCollisionRadius = 0.28f;
        [SerializeField, Min(0f)] private float cameraCollisionPadding = 0.12f;
        [SerializeField, Min(0.01f)] private float cameraRecoverySmoothTime = 0.18f;
        [SerializeField, Min(0.01f)] private float fieldOfView = 45f;
        [SerializeField, Min(0.01f)] private float nearClipPlane = 0.3f;
        [SerializeField, Min(1f)] private float farClipPlane = 650f;

        [Header("Observer Mode")]
        [SerializeField, Min(0.1f)] private float observerPanSpeed = 18f;
        [SerializeField, Min(1f)] private float observerBoostMultiplier = 3f;
        [SerializeField, Min(0f)] private float observerRotateDegreesPerPixel = 0.12f;
        [SerializeField, Min(0f)] private float observerZoomSensitivity = 0.12f;
        [SerializeField, Min(0.01f)] private float observerZoomSmoothTime = 0.14f;
        [SerializeField, Range(0f, 89f)] private float observerMinPitch = 25f;
        [SerializeField, Range(0f, 89f)] private float observerMaxPitch = 70f;
        [SerializeField, Min(0.1f)] private float observerMinDistance = 8f;
        [SerializeField, Min(0.1f)] private float observerMaxDistance = 220f;
        [SerializeField] private float observerPivotMinX = -92f;
        [SerializeField] private float observerPivotMaxX = 91f;
        [SerializeField] private float observerPivotMinZ = -105f;
        [SerializeField] private float observerPivotMaxZ = 69f;
        [SerializeField, Min(0.1f)] private float observerMinHeight = 1.5f;
        [SerializeField, Min(0f)] private float observerGroundOffset = 1.5f;
        [SerializeField] private Vector3 observerOverviewPivot = new Vector3(0f, 1.5f, -18f);
        [SerializeField] private float observerOverviewYaw = 320f;
        [SerializeField, Range(0f, 89f)] private float observerOverviewPitch = 50f;
        [SerializeField, Min(0.1f)] private float observerOverviewDistance = 220f;
        // Retained/validated for compatibility only: the observer no longer lifts over buildings
        // (pass-through contract). Kept so existing config validation and serialized assets stay valid.
        [SerializeField, Min(1f)] private float observerCollisionLiftMaxHeight = 24f;
        [SerializeField, Min(0.01f)] private float observerCollisionLiftSmoothTime = 0.14f;

        [Header("Transition")]
        [SerializeField, Min(0.05f)] private float transitionDuration = 0.9f;
        [SerializeField, Min(0f)] private float arrivalTolerance = 0.12f;
        [SerializeField, Min(0.05f)] private float blockedHardLimit = 2.5f;

        [Header("Tree Canopy Fade")]
        [SerializeField] private bool occlusionFadeEnabled = true;
        [SerializeField, Range(0.05f, 0.95f)] private float occludedAlpha = 0.24f;
        [SerializeField, Min(0.01f)] private float fadeDurationSeconds = 0.18f;
        [SerializeField, Min(0f)] private float fadeReleaseDelaySeconds = 0.12f;
        [SerializeField, Min(0.1f)] private float headProbeHeight = 1.62f;
        [SerializeField, Min(0.1f)] private float torsoProbeHeight = 1.02f;
        [SerializeField, Min(1f)] private float maximumOcclusionRayDistance = 260f;

        public float ResidentFollowHeight => residentFollowHeight;
        public float ResidentYaw => residentYaw;
        public float ResidentPitch => residentPitch;
        public float ResidentDistance => residentDistance;
        public float ResidentMinDistance => residentMinDistance;
        public float ResidentFollowSmoothTime => residentFollowSmoothTime;
        public float CameraCollisionRadius => cameraCollisionRadius;
        public float CameraCollisionPadding => cameraCollisionPadding;
        public float CameraRecoverySmoothTime => cameraRecoverySmoothTime;
        public float FieldOfView => fieldOfView;
        public float NearClipPlane => nearClipPlane;
        public float FarClipPlane => farClipPlane;
        public Quaternion ResidentRotation => Quaternion.Euler(residentPitch, residentYaw, 0f);
        public Vector3 ResidentWorldOffset => -(ResidentRotation * Vector3.forward) * residentDistance;

        public float ObserverPanSpeed => observerPanSpeed;
        public float ObserverBoostMultiplier => observerBoostMultiplier;
        public float ObserverRotateDegreesPerPixel => observerRotateDegreesPerPixel;
        public float ObserverZoomSensitivity => observerZoomSensitivity;
        public float ObserverZoomSmoothTime => observerZoomSmoothTime;
        public float ObserverMinPitch => observerMinPitch;
        public float ObserverMaxPitch => observerMaxPitch;
        public float ObserverMinDistance => observerMinDistance;
        public float ObserverMaxDistance => observerMaxDistance;
        public float ObserverPivotMinX => observerPivotMinX;
        public float ObserverPivotMaxX => observerPivotMaxX;
        public float ObserverPivotMinZ => observerPivotMinZ;
        public float ObserverPivotMaxZ => observerPivotMaxZ;
        public float ObserverMinHeight => observerMinHeight;
        public float ObserverGroundOffset => observerGroundOffset;
        public Vector3 ObserverOverviewPivot => observerOverviewPivot;
        public float ObserverOverviewYaw => observerOverviewYaw;
        public float ObserverOverviewPitch => observerOverviewPitch;
        public float ObserverOverviewDistance => observerOverviewDistance;
        public float ObserverCollisionLiftMaxHeight => observerCollisionLiftMaxHeight;
        public float ObserverCollisionLiftSmoothTime => observerCollisionLiftSmoothTime;

        public float TransitionDuration => transitionDuration;
        public float ArrivalTolerance => arrivalTolerance;
        public float BlockedHardLimit => blockedHardLimit;

        public bool OcclusionFadeEnabled => occlusionFadeEnabled;
        public float OccludedAlpha => occludedAlpha;
        public float FadeDurationSeconds => fadeDurationSeconds;
        public float FadeReleaseDelaySeconds => fadeReleaseDelaySeconds;
        public float HeadProbeHeight => headProbeHeight;
        public float TorsoProbeHeight => torsoProbeHeight;
        public float MaximumOcclusionRayDistance => maximumOcclusionRayDistance;

        public ObserverCameraPose CreateOverviewPose()
        {
            return new ObserverCameraPose(
                observerOverviewPivot,
                observerOverviewYaw,
                observerOverviewPitch,
                observerOverviewDistance);
        }

        public bool TryValidate(out string fieldName, out string message)
        {
            if (!ValidateFinitePositive(residentFollowHeight, nameof(residentFollowHeight), out fieldName, out message) ||
                !ValidateFinite(residentYaw, nameof(residentYaw), out fieldName, out message) ||
                !ValidateRange(residentPitch, 0f, 89f, nameof(residentPitch), out fieldName, out message) ||
                !ValidateFinitePositive(residentDistance, nameof(residentDistance), out fieldName, out message) ||
                !ValidateFinitePositive(residentMinDistance, nameof(residentMinDistance), out fieldName, out message) ||
                !ValidateLessThanOrEqual(residentMinDistance, residentDistance, nameof(residentMinDistance), out fieldName, out message) ||
                !ValidateFinitePositive(residentFollowSmoothTime, nameof(residentFollowSmoothTime), out fieldName, out message) ||
                !ValidateFinitePositive(cameraCollisionRadius, nameof(cameraCollisionRadius), out fieldName, out message) ||
                !ValidateFiniteNonNegative(cameraCollisionPadding, nameof(cameraCollisionPadding), out fieldName, out message) ||
                !ValidateFinitePositive(cameraRecoverySmoothTime, nameof(cameraRecoverySmoothTime), out fieldName, out message) ||
                !ValidateRange(fieldOfView, 1f, 179f, nameof(fieldOfView), out fieldName, out message) ||
                !ValidateFinitePositive(nearClipPlane, nameof(nearClipPlane), out fieldName, out message) ||
                !ValidateFinitePositive(farClipPlane, nameof(farClipPlane), out fieldName, out message) ||
                !ValidateGreaterThan(farClipPlane, nearClipPlane, nameof(farClipPlane), out fieldName, out message))
            {
                return false;
            }

            if (!ValidateFinitePositive(observerPanSpeed, nameof(observerPanSpeed), out fieldName, out message) ||
                !ValidateFinitePositive(observerBoostMultiplier, nameof(observerBoostMultiplier), out fieldName, out message) ||
                !ValidateFiniteNonNegative(observerRotateDegreesPerPixel, nameof(observerRotateDegreesPerPixel), out fieldName, out message) ||
                !ValidateFiniteNonNegative(observerZoomSensitivity, nameof(observerZoomSensitivity), out fieldName, out message) ||
                !ValidateFinitePositive(observerZoomSmoothTime, nameof(observerZoomSmoothTime), out fieldName, out message) ||
                !ValidateRange(observerMinPitch, 0f, 89f, nameof(observerMinPitch), out fieldName, out message) ||
                !ValidateRange(observerMaxPitch, 0f, 89f, nameof(observerMaxPitch), out fieldName, out message) ||
                !ValidateLessThan(observerMinPitch, observerMaxPitch, nameof(observerMinPitch), out fieldName, out message) ||
                !ValidateFinitePositive(observerMinDistance, nameof(observerMinDistance), out fieldName, out message) ||
                !ValidateFinitePositive(observerMaxDistance, nameof(observerMaxDistance), out fieldName, out message) ||
                !ValidateLessThan(observerMinDistance, observerMaxDistance, nameof(observerMinDistance), out fieldName, out message))
            {
                return false;
            }

            if (!ValidateFinite(observerPivotMinX, nameof(observerPivotMinX), out fieldName, out message) ||
                !ValidateFinite(observerPivotMaxX, nameof(observerPivotMaxX), out fieldName, out message) ||
                !ValidateFinite(observerPivotMinZ, nameof(observerPivotMinZ), out fieldName, out message) ||
                !ValidateFinite(observerPivotMaxZ, nameof(observerPivotMaxZ), out fieldName, out message) ||
                !ValidateLessThan(observerPivotMinX, observerPivotMaxX, nameof(observerPivotMinX), out fieldName, out message) ||
                !ValidateLessThan(observerPivotMinZ, observerPivotMaxZ, nameof(observerPivotMinZ), out fieldName, out message) ||
                !ValidateFinitePositive(observerMinHeight, nameof(observerMinHeight), out fieldName, out message) ||
                !ValidateFiniteNonNegative(observerGroundOffset, nameof(observerGroundOffset), out fieldName, out message))
            {
                return false;
            }

            if (!ValidateFiniteVector(observerOverviewPivot, nameof(observerOverviewPivot), out fieldName, out message) ||
                !ValidateFinite(observerOverviewYaw, nameof(observerOverviewYaw), out fieldName, out message) ||
                !ValidateRange(observerOverviewPitch, observerMinPitch, observerMaxPitch, nameof(observerOverviewPitch), out fieldName, out message) ||
                !ValidateFinite(observerOverviewDistance, nameof(observerOverviewDistance), out fieldName, out message) ||
                !ValidateRange(observerOverviewDistance, observerMinDistance, observerMaxDistance, nameof(observerOverviewDistance), out fieldName, out message) ||
                !ValidateRange(observerCollisionLiftMaxHeight, 1f, 60f, nameof(observerCollisionLiftMaxHeight), out fieldName, out message) ||
                !ValidateFinitePositive(observerCollisionLiftSmoothTime, nameof(observerCollisionLiftSmoothTime), out fieldName, out message) ||
                !ValidateFinitePositive(transitionDuration, nameof(transitionDuration), out fieldName, out message) ||
                !ValidateFiniteNonNegative(arrivalTolerance, nameof(arrivalTolerance), out fieldName, out message) ||
                !ValidateFinitePositive(blockedHardLimit, nameof(blockedHardLimit), out fieldName, out message) ||
                !ValidateGreaterThanOrEqual(blockedHardLimit, transitionDuration, nameof(blockedHardLimit), out fieldName, out message))
            {
                return false;
            }

            if (!ValidateRange(occludedAlpha, 0.05f, 0.95f, nameof(occludedAlpha), out fieldName, out message) ||
                !ValidateFinitePositive(fadeDurationSeconds, nameof(fadeDurationSeconds), out fieldName, out message) ||
                !ValidateFiniteNonNegative(fadeReleaseDelaySeconds, nameof(fadeReleaseDelaySeconds), out fieldName, out message) ||
                !ValidateFinitePositive(headProbeHeight, nameof(headProbeHeight), out fieldName, out message) ||
                !ValidateFinitePositive(torsoProbeHeight, nameof(torsoProbeHeight), out fieldName, out message) ||
                !ValidateFinitePositive(maximumOcclusionRayDistance, nameof(maximumOcclusionRayDistance), out fieldName, out message))
            {
                return false;
            }

            fieldName = null;
            message = null;
            return true;
        }

        private static bool ValidateFiniteVector(Vector3 value, string candidate, out string fieldName, out string message)
        {
            if (ValidateFinite(value.x, candidate, out fieldName, out message) &&
                ValidateFinite(value.y, candidate, out fieldName, out message) &&
                ValidateFinite(value.z, candidate, out fieldName, out message))
            {
                return true;
            }

            fieldName = candidate;
            message = "Vector components must be finite.";
            return false;
        }

        private static bool ValidateFinitePositive(float value, string candidate, out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value > 0f)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be finite and greater than zero; actual=" + value + ".";
            return false;
        }

        private static bool ValidateFiniteNonNegative(float value, string candidate, out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value >= 0f)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be finite and non-negative; actual=" + value + ".";
            return false;
        }

        private static bool ValidateLessThanOrEqual(float value, float maximum, string candidate,
            out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value <= maximum)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be less than or equal to " + maximum + "; actual=" + value + ".";
            return false;
        }

        private static bool ValidateLessThan(float value, float maximum, string candidate,
            out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value < maximum)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be less than " + maximum + "; actual=" + value + ".";
            return false;
        }

        private static bool ValidateGreaterThan(float value, float minimum, string candidate,
            out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value > minimum)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be greater than " + minimum + "; actual=" + value + ".";
            return false;
        }

        private static bool ValidateGreaterThanOrEqual(float value, float minimum, string candidate,
            out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value >= minimum)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be greater than or equal to " + minimum + "; actual=" + value + ".";
            return false;
        }

        private static bool ValidateRange(float value, float minimum, float maximum, string candidate,
            out string fieldName, out string message)
        {
            if (ValidateFinite(value, candidate, out fieldName, out message) && value >= minimum && value <= maximum)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be within [" + minimum + ", " + maximum + "]; actual=" + value + ".";
            return false;
        }

        private static bool ValidateFinite(float value, string candidate, out string fieldName, out string message)
        {
            if (!float.IsNaN(value) && !float.IsInfinity(value))
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidate;
            message = "Value must be finite; actual=" + value + ".";
            return false;
        }
    }
}
