using System;

namespace Hearthvale.Agents
{
    public enum NpcNavigationState
    {
        Idle = 0,
        PathPending = 1,
        Moving = 2,
        Arrived = 3,
        Failed = 4,
        Cancelled = 5
    }

    public enum NpcNavigationFailure
    {
        None = 0,
        MissingAnchor = 1,
        RegistryUnavailable = 2,
        NavMeshUnavailable = 3,
        WorldRuntimeUnavailable = 4,
        OriginOffNavMesh = 5,
        TargetOffNavMesh = 6,
        InvalidStandingSurface = 7,
        PartialPath = 8,
        InvalidPath = 9,
        PathDeviation = 10,
        NavMeshBlocked = 11,
        BlockedByPlayer = 12,
        BlockedByObstacle = 13,
        Stuck = 14,
        SimulationDeltaExceeded = 15,
        InvalidSimulationDelta = 16,
        SceneUnloading = 17,
        InvalidConfiguration = 18,
        OffNavMesh = 19
    }

    public static class NpcSimulationPolicy
    {
        public const int AgentTypeId = 0;
        public const int WalkableAreaIndex = 0;
        public const int WalkableAreaMask = 1 << WalkableAreaIndex;
        public const float WalkSpeedMetersPerSecond = 2.1f;
        public const float TurnSpeedDegreesPerSecond = 360f;
        public const float MaxMovementSubstepSeconds = 0.05f;
        public const float MaxSimulationSecondsPerFrame = 5.0f;
        public const float CornerSwitchToleranceMeters = 0.05f;
        public const float NavMeshSampleDistanceMeters = 0.30f;
        public const float MaxHorizontalDeviationMeters = 0.15f;
        public const float MaxVerticalDeviationMeters = 0.20f;
        public const float SupportProbeUpMeters = 0.60f;
        public const float SupportProbeDistanceMeters = 2.0f;
        public const float SupportHeightToleranceMeters = 0.20f;
        public const float MaxSupportSlopeDegrees = 45f;
        public const float ArrivalDistanceMeters = 0.15f;
        public const float ArrivalFacingToleranceDegrees = 8f;
        public const double StuckWindowSimulationSeconds = 1.0;
        public const int MaxAutomaticReplansPerCommand = 1;
        public const float MinimumMeaningfulPathProgressMeters = 0.005f;

        public static bool TryValidateSimulationDelta(double simulationDeltaSeconds, out NpcNavigationFailure failure)
        {
            if (double.IsNaN(simulationDeltaSeconds) || double.IsInfinity(simulationDeltaSeconds) || simulationDeltaSeconds < 0d)
            {
                failure = NpcNavigationFailure.InvalidSimulationDelta;
                return false;
            }

            if (simulationDeltaSeconds > MaxSimulationSecondsPerFrame)
            {
                failure = NpcNavigationFailure.SimulationDeltaExceeded;
                return false;
            }

            failure = NpcNavigationFailure.None;
            return true;
        }

        public static bool HasMeaningfulPathProgress(float progressMeters, float requestedDistanceMeters)
        {
            if (progressMeters <= 0f || requestedDistanceMeters <= 0f)
            {
                return false;
            }

            var threshold = Math.Max(MinimumMeaningfulPathProgressMeters, requestedDistanceMeters * 0.1f);
            return progressMeters >= threshold;
        }

        public static double AdvanceStuckSeconds(double previousSeconds, double stepSeconds, bool meaningfulProgress)
        {
            if (meaningfulProgress)
            {
                return 0d;
            }

            var next = Math.Max(0d, previousSeconds) + Math.Max(0d, stepSeconds);
            return next;
        }
    }

    public static class NpcHeading
    {
        public static float NormalizeYawDegrees(float yawDegrees)
        {
            var normalized = yawDegrees % 360f;
            return normalized < 0f ? normalized + 360f : normalized;
        }

        public static float ShortestDeltaDegrees(float fromYawDegrees, float toYawDegrees)
        {
            var delta = NormalizeYawDegrees(toYawDegrees) - NormalizeYawDegrees(fromYawDegrees);
            if (delta > 180f)
            {
                delta -= 360f;
            }
            else if (delta < -180f)
            {
                delta += 360f;
            }

            return delta;
        }

        public static float MoveTowardsYaw(float currentYawDegrees, float targetYawDegrees, float maxDeltaDegrees)
        {
            if (maxDeltaDegrees <= 0f || float.IsNaN(maxDeltaDegrees) || float.IsInfinity(maxDeltaDegrees))
            {
                return NormalizeYawDegrees(currentYawDegrees);
            }

            var delta = ShortestDeltaDegrees(currentYawDegrees, targetYawDegrees);
            if (Math.Abs(delta) <= maxDeltaDegrees)
            {
                return NormalizeYawDegrees(targetYawDegrees);
            }

            var sign = delta >= 0f ? 1f : -1f;
            return NormalizeYawDegrees(currentYawDegrees + sign * maxDeltaDegrees);
        }

        public static bool IsWithinTolerance(float fromYawDegrees, float toYawDegrees, float toleranceDegrees)
        {
            return Math.Abs(ShortestDeltaDegrees(fromYawDegrees, toYawDegrees)) <= Math.Max(0f, toleranceDegrees);
        }
    }

    public sealed class NpcNavigationStateMachine
    {
        private readonly int _maxAutomaticReplans;

        public NpcNavigationStateMachine(NpcId npcId, int maxAutomaticReplans = NpcSimulationPolicy.MaxAutomaticReplansPerCommand)
        {
            if (npcId.IsEmpty)
            {
                throw new ArgumentException("NpcId is required.", nameof(npcId));
            }

            if (maxAutomaticReplans < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAutomaticReplans));
            }

            NpcId = npcId;
            _maxAutomaticReplans = maxAutomaticReplans;
            State = NpcNavigationState.Idle;
            Failure = NpcNavigationFailure.None;
        }

        public NpcId NpcId { get; }
        public NpcNavigationState State { get; private set; }
        public NpcNavigationFailure Failure { get; private set; }
        public AnchorId? TargetAnchorId { get; private set; }
        public LocationId? TargetLocationId { get; private set; }
        public long Revision { get; private set; }
        public int AutomaticReplansRemaining { get; private set; }

        public bool TryBeginCommand(AnchorId anchorId, LocationId locationId, bool alreadyAtTarget)
        {
            if (anchorId.IsEmpty || locationId.IsEmpty)
            {
                return false;
            }

            Revision++;
            TargetAnchorId = anchorId;
            TargetLocationId = locationId;
            Failure = NpcNavigationFailure.None;
            AutomaticReplansRemaining = _maxAutomaticReplans;
            State = alreadyAtTarget ? NpcNavigationState.Arrived : NpcNavigationState.PathPending;
            return true;
        }

        public bool TryBeginMoving()
        {
            if (State != NpcNavigationState.PathPending || !TargetAnchorId.HasValue)
            {
                return false;
            }

            State = NpcNavigationState.Moving;
            Failure = NpcNavigationFailure.None;
            return true;
        }

        public bool TryMarkArrived()
        {
            if (State != NpcNavigationState.PathPending && State != NpcNavigationState.Moving)
            {
                return false;
            }

            State = NpcNavigationState.Arrived;
            Failure = NpcNavigationFailure.None;
            return true;
        }

        public bool TryFail(NpcNavigationFailure failure)
        {
            if (failure == NpcNavigationFailure.None)
            {
                throw new ArgumentException("Failure reason is required.", nameof(failure));
            }

            State = NpcNavigationState.Failed;
            Failure = failure;
            return true;
        }

        public bool TryCancel()
        {
            if (State != NpcNavigationState.PathPending && State != NpcNavigationState.Moving)
            {
                return false;
            }

            Revision++;
            State = NpcNavigationState.Cancelled;
            Failure = NpcNavigationFailure.None;
            AutomaticReplansRemaining = 0;
            return true;
        }

        public bool TryConsumeAutomaticReplan()
        {
            if (!TargetAnchorId.HasValue ||
                (State != NpcNavigationState.Moving && State != NpcNavigationState.PathPending) ||
                AutomaticReplansRemaining <= 0)
            {
                return false;
            }

            AutomaticReplansRemaining--;
            State = NpcNavigationState.PathPending;
            Failure = NpcNavigationFailure.None;
            return true;
        }

        public bool TryRetry()
        {
            if (!TargetAnchorId.HasValue ||
                (State != NpcNavigationState.Failed && State != NpcNavigationState.Cancelled))
            {
                return false;
            }

            Revision++;
            State = NpcNavigationState.PathPending;
            Failure = NpcNavigationFailure.None;
            AutomaticReplansRemaining = _maxAutomaticReplans;
            return true;
        }

        public void ResetForRebind()
        {
            Revision++;
            State = NpcNavigationState.Idle;
            Failure = NpcNavigationFailure.None;
            TargetAnchorId = null;
            TargetLocationId = null;
            AutomaticReplansRemaining = 0;
        }
    }
}

