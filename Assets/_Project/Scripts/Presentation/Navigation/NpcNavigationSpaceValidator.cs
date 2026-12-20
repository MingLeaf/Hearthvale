using Hearthvale.Agents;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Presentation.Navigation
{
    public enum StandingValidationFailure
    {
        None = 0,
        NavMeshMissing = 1,
        HorizontalDeviation = 2,
        HeightDeviation = 3,
        NoSupportSurface = 4,
        SupportHeightMismatch = 5,
        SupportSlopeExceeded = 6
    }

    public readonly struct StandingCheckResult
    {
        public StandingCheckResult(
            StandingValidationFailure failure,
            Vector3 requestedPosition,
            Vector3 navMeshPosition,
            Vector3 supportPosition,
            float horizontalDeviation,
            float verticalDeviation,
            float supportSlopeDegrees)
        {
            Failure = failure;
            RequestedPosition = requestedPosition;
            NavMeshPosition = navMeshPosition;
            SupportPosition = supportPosition;
            HorizontalDeviation = horizontalDeviation;
            VerticalDeviation = verticalDeviation;
            SupportSlopeDegrees = supportSlopeDegrees;
        }

        public StandingValidationFailure Failure { get; }
        public bool IsValid => Failure == StandingValidationFailure.None;
        public Vector3 RequestedPosition { get; }
        public Vector3 NavMeshPosition { get; }
        public Vector3 SupportPosition { get; }
        public float HorizontalDeviation { get; }
        public float VerticalDeviation { get; }
        public float SupportSlopeDegrees { get; }
    }

    public sealed class NpcNavigationSpaceValidator
    {
        private const int RaycastCapacity = 32;
        private const int StepProbeDirectionCount = 8;
        private const float StepProbeRadiusFactor = 0.25f;
        private const float StepProbeMaxRadius = 0.08f;
        private const float SlopeToleranceDegrees = 0.5f;

        private readonly RaycastHit[] _raycastHits = new RaycastHit[RaycastCapacity];

        public bool TryEvaluateStanding(Vector3 requestedPosition, NpcNavigationConfig config, out StandingCheckResult result)
        {
            if (config == null ||
                !NavMesh.SamplePosition(requestedPosition, out var navHit,
                    config.NavMeshSampleDistance, NpcSimulationPolicy.WalkableAreaMask))
            {
                result = new StandingCheckResult(StandingValidationFailure.NavMeshMissing, requestedPosition,
                    requestedPosition, requestedPosition, float.PositiveInfinity, float.PositiveInfinity, 0f);
                return false;
            }

            var horizontalDeviation = Vector2.Distance(
                new Vector2(requestedPosition.x, requestedPosition.z),
                new Vector2(navHit.position.x, navHit.position.z));
            var verticalDeviation = Mathf.Abs(navHit.position.y - requestedPosition.y);
            if (horizontalDeviation > config.MaxHorizontalDeviation)
            {
                result = new StandingCheckResult(StandingValidationFailure.HorizontalDeviation, requestedPosition,
                    navHit.position, requestedPosition, horizontalDeviation, verticalDeviation, 0f);
                return false;
            }

            if (verticalDeviation > config.MaxVerticalDeviation)
            {
                result = new StandingCheckResult(StandingValidationFailure.HeightDeviation, requestedPosition,
                    navHit.position, requestedPosition, horizontalDeviation, verticalDeviation, 0f);
                return false;
            }

            var origin = new Vector3(navHit.position.x, navHit.position.y + config.SupportProbeUp, navHit.position.z);
            var hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _raycastHits,
                config.SupportProbeDistance, ~0, QueryTriggerInteraction.Ignore);
            var maxWalkableSlope = config.MaxSupportSlopeDegrees + SlopeToleranceDegrees;
            var foundWalkableSupport = false;
            var walkableSupportY = float.NegativeInfinity;
            var walkableSupportPosition = Vector3.zero;
            var walkableSupportSlope = 180f;
            var foundSteepSupport = false;
            var steepSupportY = float.NegativeInfinity;
            var steepSupportPosition = Vector3.zero;
            var steepSupportSlope = 180f;

            for (var index = 0; index < hitCount; index++)
            {
                var hit = _raycastHits[index];
                if (!IsAllowedSupportCollider(hit.collider))
                {
                    continue;
                }

                var slope = Vector3.Angle(hit.normal, Vector3.up);
                if (slope > maxWalkableSlope)
                {
                    if (!foundSteepSupport || hit.point.y > steepSupportY)
                    {
                        foundSteepSupport = true;
                        steepSupportY = hit.point.y;
                        steepSupportPosition = hit.point;
                        steepSupportSlope = slope;
                    }

                    continue;
                }

                if (!foundWalkableSupport || hit.point.y > walkableSupportY)
                {
                    foundWalkableSupport = true;
                    walkableSupportY = hit.point.y;
                    walkableSupportPosition = hit.point;
                    walkableSupportSlope = slope;
                }
            }

            if (foundWalkableSupport &&
                Mathf.Abs(walkableSupportY - navHit.position.y) <= config.SupportHeightTolerance)
            {
                result = new StandingCheckResult(StandingValidationFailure.None, requestedPosition,
                    navHit.position, walkableSupportPosition, horizontalDeviation, verticalDeviation, walkableSupportSlope);
                return true;
            }

            // Bridge decks and stone paths are built from stepped slabs. A single center probe can hit a
            // climbable riser face instead of the slab top, so resolve a small step by probing a tiny ring
            // around the navmesh point. The steep face must itself sit near the navmesh height, and the
            // resolved walkable surface must be within one controller step (not a cliff or wall).
            if (TryResolveClimbableStep(navHit.position, config, foundSteepSupport, steepSupportY, maxWalkableSlope,
                    out var stepSupportPosition, out var stepSupportSlope))
            {
                result = new StandingCheckResult(StandingValidationFailure.None, requestedPosition,
                    navHit.position, stepSupportPosition, horizontalDeviation, verticalDeviation, stepSupportSlope);
                return true;
            }

            var failure = foundWalkableSupport
                ? StandingValidationFailure.SupportHeightMismatch
                : foundSteepSupport
                    ? StandingValidationFailure.SupportSlopeExceeded
                    : StandingValidationFailure.NoSupportSurface;
            var failurePosition = foundWalkableSupport
                ? walkableSupportPosition
                : foundSteepSupport
                    ? steepSupportPosition
                    : requestedPosition;
            var failureSlope = foundWalkableSupport
                ? walkableSupportSlope
                : foundSteepSupport
                    ? steepSupportSlope
                    : 0f;
            result = new StandingCheckResult(failure, requestedPosition, navHit.position, failurePosition,
                horizontalDeviation, verticalDeviation, failureSlope);
            return false;
        }

        public bool TryCheckSegment(Vector3 from, Vector3 to, out NpcNavigationFailure failure)
        {
            var segment = to - from;
            segment.y = 0f;
            var distance = segment.magnitude;
            if (distance <= 0.04f)
            {
                failure = NpcNavigationFailure.None;
                return true;
            }

            var samples = Mathf.Max(1, Mathf.CeilToInt(distance / 0.20f));
            for (var index = 1; index < samples; index++)
            {
                var point = Vector3.Lerp(from, to, index / (float)samples);
                if (!NavMesh.SamplePosition(point, out var hit, 2.0f, NpcSimulationPolicy.WalkableAreaMask))
                {
                    failure = NpcNavigationFailure.NavMeshBlocked;
                    return false;
                }

                var horizontal = Vector2.Distance(new Vector2(point.x, point.z), new Vector2(hit.position.x, hit.position.z));
                if (horizontal > 0.15f)
                {
                    failure = NpcNavigationFailure.NavMeshBlocked;
                    return false;
                }
            }

            failure = NpcNavigationFailure.None;
            return true;
        }

        public static bool IsAllowedSupportCollider(Collider collider)
        {
            if (collider == null || collider.isTrigger)
            {
                return false;
            }

            var path = GetPath(collider.transform);
            return path.StartsWith("Village/Environment/Collision/Ground/", System.StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/Paths/", System.StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/Bridges/", System.StringComparison.Ordinal);
        }

        public static string GetPath(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }

        private bool TryResolveClimbableStep(
            Vector3 navPosition,
            NpcNavigationConfig config,
            bool hasSteepSupport,
            float steepSupportY,
            float maxWalkableSlope,
            out Vector3 supportPosition,
            out float supportSlope)
        {
            supportPosition = Vector3.zero;
            supportSlope = 0f;
            if (!hasSteepSupport ||
                Mathf.Abs(steepSupportY - navPosition.y) > config.SupportHeightTolerance)
            {
                return false;
            }

            var radius = Mathf.Min(config.ControllerRadius * StepProbeRadiusFactor, StepProbeMaxRadius);
            if (radius <= 0.001f)
            {
                return false;
            }

            var found = false;
            var bestHeightDelta = float.PositiveInfinity;
            for (var directionIndex = 0; directionIndex < StepProbeDirectionCount; directionIndex++)
            {
                var angle = directionIndex * (2f * Mathf.PI / StepProbeDirectionCount);
                var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                var origin = new Vector3(
                    navPosition.x + offset.x,
                    navPosition.y + config.SupportProbeUp,
                    navPosition.z + offset.z);
                var hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _raycastHits,
                    config.SupportProbeDistance, ~0, QueryTriggerInteraction.Ignore);
                for (var index = 0; index < hitCount; index++)
                {
                    var hit = _raycastHits[index];
                    if (!IsAllowedSupportCollider(hit.collider))
                    {
                        continue;
                    }

                    var slope = Vector3.Angle(hit.normal, Vector3.up);
                    if (slope > maxWalkableSlope)
                    {
                        continue;
                    }

                    var heightDelta = Mathf.Abs(hit.point.y - navPosition.y);
                    if (heightDelta > config.SupportHeightTolerance ||
                        Mathf.Abs(hit.point.y - steepSupportY) > config.StepOffset)
                    {
                        continue;
                    }

                    if (found && heightDelta >= bestHeightDelta)
                    {
                        continue;
                    }

                    found = true;
                    bestHeightDelta = heightDelta;
                    supportPosition = hit.point;
                    supportSlope = slope;
                }
            }

            return found;
        }
    }
}
