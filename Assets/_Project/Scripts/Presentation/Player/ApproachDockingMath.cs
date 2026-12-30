using System;
using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    public static class ApproachDockingMath
    {
        public const float DefaultDockingRingRadiusMeters = 1.75f;
        public const int DefaultDockingCandidateCount = 8;
        public const float DefaultCornerSwitchToleranceMeters = 0.15f;
        public const float DefaultLookaheadMeters = 1.2f;

        public static float PlanarDistance(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static bool IsWithinTalkDistance(Vector3 a, Vector3 b, float talkDistanceMeters)
        {
            if (float.IsNaN(talkDistanceMeters) || float.IsInfinity(talkDistanceMeters) || talkDistanceMeters <= 0f)
            {
                return false;
            }

            return PlanarDistance(a, b) <= talkDistanceMeters;
        }

        public static Vector3[] BuildRingCandidates(
            Vector3 npcPosition,
            Vector3 playerPosition,
            float ringRadiusMeters = DefaultDockingRingRadiusMeters,
            int candidateCount = DefaultDockingCandidateCount)
        {
            if (candidateCount <= 0)
            {
                return Array.Empty<Vector3>();
            }

            var candidates = new Vector3[candidateCount];
            var radiansPerStep = (2f * Mathf.PI) / candidateCount;
            for (var index = 0; index < candidateCount; index++)
            {
                var angle = index * radiansPerStep;
                candidates[index] = new Vector3(
                    npcPosition.x + Mathf.Cos(angle) * ringRadiusMeters,
                    npcPosition.y,
                    npcPosition.z + Mathf.Sin(angle) * ringRadiusMeters);
            }

            var order = new int[candidateCount];
            var distances = new float[candidateCount];
            for (var index = 0; index < candidateCount; index++)
            {
                order[index] = index;
                distances[index] = PlanarDistance(playerPosition, candidates[index]);
            }

            Array.Sort(order, (left, right) =>
            {
                var byDistance = distances[left].CompareTo(distances[right]);
                return byDistance != 0 ? byDistance : left.CompareTo(right);
            });

            var sorted = new Vector3[candidateCount];
            for (var index = 0; index < candidateCount; index++)
            {
                sorted[index] = candidates[order[index]];
            }

            return sorted;
        }

        public static int AdvanceCornerIndex(
            Vector3 playerPosition,
            Vector3[] corners,
            int currentIndex,
            float switchToleranceMeters)
        {
            if (corners == null || corners.Length == 0)
            {
                return 0;
            }

            var index = Mathf.Clamp(currentIndex, 0, corners.Length - 1);
            while (index < corners.Length - 1 &&
                   PlanarDistance(playerPosition, corners[index]) <= switchToleranceMeters)
            {
                index++;
            }

            return index;
        }

        /// <summary>Projects a point onto the XZ segment a-b, clamped to the segment.</summary>
        public static Vector3 ProjectPointOnSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            ab.y = 0f;
            var ap = point - a;
            ap.y = 0f;
            var lengthSquared = ab.sqrMagnitude;
            if (lengthSquared <= 1e-8f)
            {
                return new Vector3(a.x, a.y, a.z);
            }

            var t = Mathf.Clamp01(Vector3.Dot(ap, ab) / lengthSquared);
            return new Vector3(a.x + ab.x * t, a.y, a.z + ab.z * t);
        }

        /// <summary>
        /// True when the point has crossed the plane through the corner perpendicular to the
        /// incoming segment (reference -> corner) and lies on the outbound side. Detects overshoot
        /// past a corner so the machine advances instead of turning back toward it.
        /// </summary>
        public static bool HasPassedCorner(Vector3 point, Vector3 reference, Vector3 corner)
        {
            var segment = corner - reference;
            segment.y = 0f;
            var length = segment.magnitude;
            if (length <= 1e-4f)
            {
                return false;
            }

            var direction = segment / length;
            var toPoint = point - corner;
            toPoint.y = 0f;
            return Vector3.Dot(toPoint, direction) > 0f;
        }

        public static float ProgressRatio(float progressMeters, float targetSpeedMetersPerSecond, float windowSimulationSeconds)
        {
            if (float.IsNaN(progressMeters) || float.IsInfinity(progressMeters) || progressMeters <= 0f ||
                float.IsNaN(targetSpeedMetersPerSecond) || float.IsInfinity(targetSpeedMetersPerSecond) || targetSpeedMetersPerSecond <= 0f ||
                float.IsNaN(windowSimulationSeconds) || float.IsInfinity(windowSimulationSeconds) || windowSimulationSeconds <= 0f)
            {
                return 0f;
            }

            return progressMeters / (targetSpeedMetersPerSecond * windowSimulationSeconds);
        }
    }
}