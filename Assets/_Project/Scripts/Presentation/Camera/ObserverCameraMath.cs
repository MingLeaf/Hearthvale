using UnityEngine;

namespace Hearthvale.Presentation.CameraSystem
{
    public readonly struct ObserverCameraPose
    {
        public ObserverCameraPose(Vector3 pivot, float yaw, float pitch, float distance)
        {
            Pivot = pivot;
            Yaw = yaw;
            Pitch = pitch;
            Distance = distance;
        }

        public Vector3 Pivot { get; }
        public float Yaw { get; }
        public float Pitch { get; }
        public float Distance { get; }

        public Quaternion Rotation => Quaternion.Euler(Pitch, Yaw, 0f);
        public Vector3 CameraPosition => Pivot - Rotation * Vector3.forward * Distance;
    }

    public static class ObserverCameraMath
    {
        public const float MouseScrollUnitsPerStep = 120f;

        public static float NormalizeZoomDelta(float rawDelta)
        {
            if (!IsFinite(rawDelta))
            {
                return 0f;
            }

            return Mathf.Clamp(rawDelta / MouseScrollUnitsPerStep, -3f, 3f);
        }

        public static Vector2 ClampInput(Vector2 input)
        {
            if (!IsFinite(input))
            {
                return Vector2.zero;
            }

            return Vector2.ClampMagnitude(input, 1f);
        }

        public static bool TryCreatePlanarBasis(float yaw, out Vector3 forward, out Vector3 right)
        {
            if (!IsFinite(yaw))
            {
                forward = Vector3.forward;
                right = Vector3.right;
                return false;
            }

            forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
                right = Vector3.right;
                return false;
            }

            forward.Normalize();
            right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            right.y = 0f;
            right.Normalize();
            return true;
        }

        public static Vector3 ResolvePlanarDirection(Vector2 input, float yaw)
        {
            input = ClampInput(input);
            TryCreatePlanarBasis(yaw, out var forward, out var right);
            return right * input.x + forward * input.y;
        }

        public static float WrapYaw(float yaw)
        {
            if (!IsFinite(yaw))
            {
                return 0f;
            }

            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }

        public static float ClampPitch(float pitch, float minimum, float maximum)
        {
            if (!IsFinite(pitch) || !IsFinite(minimum) || !IsFinite(maximum))
            {
                return 0f;
            }

            return Mathf.Clamp(pitch, minimum, maximum);
        }

        public static float ClampDistance(float distance, float minimum, float maximum)
        {
            if (!IsFinite(distance) || !IsFinite(minimum) || !IsFinite(maximum))
            {
                return minimum;
            }

            return Mathf.Clamp(distance, minimum, maximum);
        }

        public static Vector3 ClampPivot(Vector3 pivot, float minX, float maxX, float minZ, float maxZ, float minY)
        {
            if (!IsFinite(pivot))
            {
                return Vector3.zero;
            }

            return new Vector3(
                Mathf.Clamp(pivot.x, minX, maxX),
                Mathf.Max(pivot.y, minY),
                Mathf.Clamp(pivot.z, minZ, maxZ));
        }

        public static ObserverCameraPose ClampPose(ObserverCameraPose pose, CameraSystemConfig config)
        {
            if (config == null)
            {
                return pose;
            }

            return new ObserverCameraPose(
                ClampPivot(
                    pose.Pivot,
                    config.ObserverPivotMinX,
                    config.ObserverPivotMaxX,
                    config.ObserverPivotMinZ,
                    config.ObserverPivotMaxZ,
                    config.ObserverMinHeight),
                WrapYaw(pose.Yaw),
                ClampPitch(pose.Pitch, config.ObserverMinPitch, config.ObserverMaxPitch),
                ClampDistance(pose.Distance, config.ObserverMinDistance, config.ObserverMaxDistance));
        }

        /// <summary>
        /// Builds a one-shot observer focus pose from an external world point (for example an NPC's
        /// ground position) using the resident camera's framing parameters. The pivot is the world
        /// point plus the resident follow (target) height, clamped to the observer map bounds on X/Z
        /// only so the resident target height is preserved; yaw/pitch/distance come from the resident
        /// view clamped to the observer's valid ranges. No new camera parameters are introduced.
        /// Returns false for a null config or a non-finite world point.
        /// </summary>
        public static bool TryCreateFocusPose(Vector3 worldPoint, CameraSystemConfig config, out ObserverCameraPose pose)
        {
            pose = default(ObserverCameraPose);
            if (config == null || !IsFinite(worldPoint))
            {
                return false;
            }

            var pivot = worldPoint + Vector3.up * config.ResidentFollowHeight;
            pivot = new Vector3(
                Mathf.Clamp(pivot.x, config.ObserverPivotMinX, config.ObserverPivotMaxX),
                pivot.y,
                Mathf.Clamp(pivot.z, config.ObserverPivotMinZ, config.ObserverPivotMaxZ));
            if (!IsFinite(pivot))
            {
                return false;
            }

            pose = new ObserverCameraPose(
                pivot,
                WrapYaw(config.ResidentYaw),
                ClampPitch(config.ResidentPitch, config.ObserverMinPitch, config.ObserverMaxPitch),
                ClampDistance(config.ResidentDistance, config.ObserverMinDistance, config.ObserverMaxDistance));
            return true;
        }

        /// <summary>
        /// Projects a horizontal displacement onto the plane perpendicular to a blocking wall normal.
        /// Collision response uses this to slide along building walls without crossing them.
        /// </summary>
        public static Vector3 SlideAlongWall(Vector3 displacement, Vector3 wallNormal)
        {
            if (!IsFinite(displacement) || !IsFinite(wallNormal))
            {
                return Vector3.zero;
            }

            displacement.y = 0f;
            var normal = new Vector3(wallNormal.x, 0f, wallNormal.z);
            if (displacement.sqrMagnitude <= 0.000001f || normal.sqrMagnitude <= 0.000001f)
            {
                return Vector3.zero;
            }

            normal.Normalize();
            var slide = displacement - normal * Vector3.Dot(displacement, normal);
            slide.y = 0f;
            var maximum = displacement.magnitude;
            if (slide.sqrMagnitude > maximum * maximum)
            {
                slide = slide.normalized * maximum;
            }

            return slide;
        }
        public static Quaternion CalculateRotation(float yaw, float pitch)
        {
            return Quaternion.Euler(pitch, yaw, 0f);
        }

        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static bool IsFinite(Vector2 value) => IsFinite(value.x) && IsFinite(value.y);
        public static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }
}
