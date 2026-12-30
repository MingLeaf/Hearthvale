using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    public enum DialogueApproachState
    {
        Idle = 0,
        Approaching = 1,
        Replanning = 2,
        Arrived = 3,
        Cancelled = 4,
        Failed = 5
    }

    public enum DialogueApproachCancelReason
    {
        None = 0,
        ManualInput = 1,
        ModeSwitch = 2,
        ControlDisabled = 3,
        SelectionChanged = 4,
        NewRequest = 5,
        Disposed = 6
    }

    public enum DialogueApproachFailureReason
    {
        None = 0,
        NoDockingPoint = 1,
        PathIncomplete = 2,
        NavMeshUnavailable = 3,
        Blocked = 4,
        Timeout = 5,
        TargetMoved = 6
    }

    public enum DialogueApproachTickKind
    {
        Idle = 0,
        Moving = 1,
        Paused = 2,
        Arrived = 3,
        ReplanRequested = 4,
        Failed = 5
    }

    public readonly struct DialogueApproachTick
    {
        public DialogueApproachTick(
            DialogueApproachTickKind kind,
            Vector3 desiredVelocity,
            float distanceToTarget,
            int cornerIndex)
        {
            Kind = kind;
            DesiredVelocity = desiredVelocity;
            DistanceToTarget = distanceToTarget;
            CornerIndex = cornerIndex;
        }

        public DialogueApproachTickKind Kind { get; }
        public Vector3 DesiredVelocity { get; }
        public float DistanceToTarget { get; }
        public int CornerIndex { get; }
    }

    public sealed class DialogueApproachSettings
    {
        public float TargetSpeedMetersPerSecond = PlayerMovementConfig.DefaultSprintSpeed;
        public float TalkDistanceMeters = 2.5f;
        public float CornerSwitchToleranceMeters = 0.15f;
        public float TimeoutSimulationSeconds = 30f;
        public float StuckWindowSimulationSeconds = 1f;
        public float StuckProgressRatioThreshold = 0.1f;
        public int MaxReplans = 1;
        public float DockingRingRadiusMeters = 1.75f;
        public int DockingCandidateCount = 8;
    }

    /// <summary>
    /// Pure C# approach state machine. Idle -> Approaching -> (Replanning) -> Arrived | Cancelled | Failed.
    /// All time comes from the caller-supplied simulation delta (pause = 0 freezes everything);
    /// the machine never reads Time.time, never calls NavMesh and never writes any Transform.
    /// The "armed" flag enforces that manual input only cancels after at least one unsuppressed
    /// zero-intent frame (input focus / external suppression never arms it).
    /// </summary>
    public sealed class DialogueApproachStateMachine
    {
        private readonly DialogueApproachSettings _settings;
        private readonly List<Vector3> _corners = new List<Vector3>();
        private int _cornerIndex;
        private float _accumulatedSimulationSeconds;
        private float _windowSeconds;
        private float _windowStartRemaining;
        private bool _windowInitialized;
        private Vector3 _startPosition;
        private bool _startInitialized;

        public DialogueApproachStateMachine(DialogueApproachSettings settings = null)
        {
            _settings = settings ?? new DialogueApproachSettings();
            if (!TryValidateSettings(_settings, out var error))
            {
                throw new ArgumentException(error, nameof(settings));
            }

            State = DialogueApproachState.Idle;
        }

        public DialogueApproachSettings Settings => _settings;
        public DialogueApproachState State { get; private set; }
        public DialogueApproachCancelReason CancelReason { get; private set; }
        public DialogueApproachFailureReason FailureReason { get; private set; }
        public bool IsTerminal =>
            State == DialogueApproachState.Arrived ||
            State == DialogueApproachState.Cancelled ||
            State == DialogueApproachState.Failed;
        public bool IsArmed { get; private set; }
        /// <summary>
        /// True after one unsuppressed zero-intent sample was observed while active. Until then,
        /// manual input is treated as pre-existing/held input rather than a fresh interruption.
        /// </summary>
        public bool HasObservedUnsuppressedIntent { get; private set; }
        public bool IsActive => State == DialogueApproachState.Approaching || State == DialogueApproachState.Replanning;
        public float TargetSpeedMetersPerSecond => _settings.TargetSpeedMetersPerSecond;
        public float AccumulatedSimulationSeconds => _accumulatedSimulationSeconds;
        public int ReplansUsed { get; private set; }
        public int CornerIndex => _cornerIndex;
        public IReadOnlyList<Vector3> Corners => _corners;
        public float LastDistanceToTarget { get; private set; }

        public static bool TryValidateSettings(DialogueApproachSettings settings, out string error)
        {
            if (settings == null)
            {
                error = "Settings are required.";
                return false;
            }

            if (!IsFinitePositive(settings.TargetSpeedMetersPerSecond))
            {
                error = "Target speed must be finite and positive.";
                return false;
            }

            if (!IsFinitePositive(settings.TalkDistanceMeters))
            {
                error = "Talk distance must be finite and positive.";
                return false;
            }

            if (!IsFiniteNonNegative(settings.CornerSwitchToleranceMeters) ||
                settings.CornerSwitchToleranceMeters >= settings.TalkDistanceMeters)
            {
                error = "Corner switch tolerance must be within [0, talk distance).";
                return false;
            }

            if (!IsFinitePositive(settings.TimeoutSimulationSeconds) ||
                !IsFinitePositive(settings.StuckWindowSimulationSeconds) ||
                !IsFinitePositive(settings.StuckProgressRatioThreshold) ||
                settings.StuckProgressRatioThreshold > 1f)
            {
                error = "Timeout, stuck window and progress threshold must be positive (threshold <= 1).";
                return false;
            }

            if (settings.MaxReplans < 0 || settings.MaxReplans > 1)
            {
                error = "MaxReplans must be 0 or 1.";
                return false;
            }

            if (!IsFinitePositive(settings.DockingRingRadiusMeters) ||
                settings.DockingRingRadiusMeters >= settings.TalkDistanceMeters)
            {
                error = "Docking ring radius must be positive and smaller than talk distance.";
                return false;
            }

            if (settings.DockingCandidateCount < 4 || settings.DockingCandidateCount > 32)
            {
                error = "Docking candidate count must be within [4, 32].";
                return false;
            }

            error = null;
            return true;
        }

        public bool Begin(IReadOnlyList<Vector3> corners, int startCornerIndex = 0)
        {
            if (State != DialogueApproachState.Idle || corners == null || corners.Count == 0)
            {
                return false;
            }

            _corners.Clear();
            for (var index = 0; index < corners.Count; index++)
            {
                _corners.Add(corners[index]);
            }

            _cornerIndex = Mathf.Clamp(startCornerIndex, 0, _corners.Count - 1);
            _accumulatedSimulationSeconds = 0f;
            ReplansUsed = 0;
            IsArmed = false;
            HasObservedUnsuppressedIntent = false;
            CancelReason = DialogueApproachCancelReason.None;
            FailureReason = DialogueApproachFailureReason.None;
            LastDistanceToTarget = 0f;
            _startInitialized = false;
            _startPosition = default;
            ResetWindow();
            State = DialogueApproachState.Approaching;
            return true;
        }

        public bool CompleteReplan(IReadOnlyList<Vector3> corners)
        {
            if (State != DialogueApproachState.Replanning || corners == null || corners.Count == 0)
            {
                return false;
            }

            _corners.Clear();
            for (var index = 0; index < corners.Count; index++)
            {
                _corners.Add(corners[index]);
            }

            _cornerIndex = 0;
            ReplansUsed++;
            _startInitialized = false;
            _startPosition = default;
            ResetWindow();
            State = DialogueApproachState.Approaching;
            return true;
        }

        public bool FailReplan(DialogueApproachFailureReason reason)
        {
            if (State != DialogueApproachState.Replanning)
            {
                return false;
            }

            State = DialogueApproachState.Failed;
            FailureReason = reason == DialogueApproachFailureReason.None
                ? DialogueApproachFailureReason.NoDockingPoint
                : reason;
            return true;
        }

        public bool Cancel(DialogueApproachCancelReason reason)
        {
            if (State == DialogueApproachState.Idle || IsTerminal)
            {
                return false;
            }

            State = DialogueApproachState.Cancelled;
            CancelReason = reason;
            return true;
        }

        public bool Fail(DialogueApproachFailureReason reason)
        {
            if (!IsActive)
            {
                return false;
            }

            State = DialogueApproachState.Failed;
            FailureReason = reason;
            return true;
        }

        /// <summary>
        /// Records one sampled intent frame. Manual input cancels only when the machine is armed.
        /// A zero-intent frame arms the machine only when it is not suppressed (text input focused
        /// or external suppression active). Returns true when this frame cancelled the approach.
        /// </summary>
        public bool ObserveIntent(bool hasManualInput, bool suppressed)
        {
            if (!IsActive)
            {
                return false;
            }

            if (hasManualInput)
            {
                // A press is only an interruption once an unsuppressed zero frame proved that the
                // device state was quiescent. This is the requested armed boundary, independent of
                // whether focus or map re-enable happened later in the same frame.
                if (!IsArmed)
                {
                    return false;
                }

                return Cancel(DialogueApproachCancelReason.ManualInput);
            }

            if (!suppressed)
            {
                HasObservedUnsuppressedIntent = true;
                IsArmed = true;
            }

            return false;
        }

        public DialogueApproachTick Tick(float deltaSeconds, Vector3 playerPosition, Vector3 npcPosition)
        {
            if (State != DialogueApproachState.Approaching)
            {
                return new DialogueApproachTick(DialogueApproachTickKind.Idle, Vector3.zero, LastDistanceToTarget, _cornerIndex);
            }

            LastDistanceToTarget = ApproachDockingMath.PlanarDistance(playerPosition, npcPosition);
            if (deltaSeconds <= 0f || !IsFinite(deltaSeconds))
            {
                return new DialogueApproachTick(DialogueApproachTickKind.Paused, Vector3.zero, LastDistanceToTarget, _cornerIndex);
            }

            _accumulatedSimulationSeconds += deltaSeconds;
            if (_accumulatedSimulationSeconds >= _settings.TimeoutSimulationSeconds)
            {
                Fail(DialogueApproachFailureReason.Timeout);
                return new DialogueApproachTick(DialogueApproachTickKind.Failed, Vector3.zero, LastDistanceToTarget, _cornerIndex);
            }

            if (LastDistanceToTarget <= _settings.TalkDistanceMeters)
            {
                State = DialogueApproachState.Arrived;
                return new DialogueApproachTick(DialogueApproachTickKind.Arrived, Vector3.zero, LastDistanceToTarget, _cornerIndex);
            }

            if (!_startInitialized)
            {
                _startPosition = playerPosition;
                _startInitialized = true;
            }

            AdvanceCorners(playerPosition);

            if (ReachedFinalCorner(playerPosition))
            {
                // Reached (or overshot) the final docking corner yet the NPC is still outside talk distance.
                if (ReplansUsed < _settings.MaxReplans)
                {
                    State = DialogueApproachState.Replanning;
                    return new DialogueApproachTick(DialogueApproachTickKind.ReplanRequested, Vector3.zero, LastDistanceToTarget, _cornerIndex);
                }

                Fail(DialogueApproachFailureReason.TargetMoved);
                return new DialogueApproachTick(DialogueApproachTickKind.Failed, Vector3.zero, LastDistanceToTarget, _cornerIndex);
            }

            // Stall detection uses net remaining-path-length progress over the window, so circling or
            // oscillating around a corner does not accumulate phantom progress.
            var remainingPathLength = ComputeRemainingPathLength(playerPosition);
            if (!_windowInitialized)
            {
                _windowInitialized = true;
                _windowStartRemaining = remainingPathLength;
                _windowSeconds = 0f;
            }

            _windowSeconds += deltaSeconds;
            if (_windowSeconds >= _settings.StuckWindowSimulationSeconds)
            {
                var netProgress = Mathf.Max(0f, _windowStartRemaining - remainingPathLength);
                var ratio = ApproachDockingMath.ProgressRatio(
                    netProgress,
                    _settings.TargetSpeedMetersPerSecond,
                    _settings.StuckWindowSimulationSeconds);
                if (ratio < _settings.StuckProgressRatioThreshold)
                {
                    Fail(DialogueApproachFailureReason.Blocked);
                    return new DialogueApproachTick(DialogueApproachTickKind.Failed, Vector3.zero, LastDistanceToTarget, _cornerIndex);
                }

                _windowStartRemaining = remainingPathLength;
                _windowSeconds = 0f;
            }

            var lookaheadPoint = ComputeLookaheadPoint(playerPosition);
            var toLookahead = lookaheadPoint - playerPosition;
            toLookahead.y = 0f;
            var lookaheadDistance = toLookahead.magnitude;
            var desiredVelocity = lookaheadDistance > 0.0001f
                ? toLookahead / lookaheadDistance * _settings.TargetSpeedMetersPerSecond
                : Vector3.zero;
            return new DialogueApproachTick(
                DialogueApproachTickKind.Moving,
                desiredVelocity,
                LastDistanceToTarget,
                _cornerIndex);
        }

        private void ResetWindow()
        {
            _windowSeconds = 0f;
            _windowStartRemaining = 0f;
            _windowInitialized = false;
        }

        private Vector3 PreviousNodeFor(int index)
        {
            return index <= 0 ? _startPosition : _corners[index - 1];
        }

        /// <summary>
        /// Advances past corners the player has reached (within tolerance) or overshot (crossed the
        /// corner plane in the direction of travel). Collinear/duplicate corners are absorbed by the
        /// same rules so the machine never turns back toward a corner it already passed.
        /// </summary>
        private void AdvanceCorners(Vector3 playerPosition)
        {
            while (_cornerIndex < _corners.Count - 1)
            {
                var corner = _corners[_cornerIndex];
                var withinTolerance = ApproachDockingMath.PlanarDistance(playerPosition, corner) <= _settings.CornerSwitchToleranceMeters;
                var hasPassed = ApproachDockingMath.HasPassedCorner(playerPosition, PreviousNodeFor(_cornerIndex), corner);
                var duplicate = ApproachDockingMath.PlanarDistance(corner, _corners[_cornerIndex + 1]) <= 1e-4f;
                if (withinTolerance || hasPassed || duplicate)
                {
                    _cornerIndex++;
                    ResetWindow();
                }
                else
                {
                    break;
                }
            }
        }

        private bool ReachedFinalCorner(Vector3 playerPosition)
        {
            if (_cornerIndex != _corners.Count - 1)
            {
                return false;
            }

            var corner = _corners[_cornerIndex];
            return ApproachDockingMath.PlanarDistance(playerPosition, corner) <= _settings.CornerSwitchToleranceMeters
                || ApproachDockingMath.HasPassedCorner(playerPosition, PreviousNodeFor(_cornerIndex), corner);
        }

        /// <summary>Remaining polyline length from the player's projection on the current segment to the end.</summary>
        private float ComputeRemainingPathLength(Vector3 playerPosition)
        {
            var previous = PreviousNodeFor(_cornerIndex);
            var projection = ApproachDockingMath.ProjectPointOnSegment(playerPosition, previous, _corners[_cornerIndex]);
            var remaining = ApproachDockingMath.PlanarDistance(projection, _corners[_cornerIndex]);
            for (var index = _cornerIndex; index < _corners.Count - 1; index++)
            {
                remaining += ApproachDockingMath.PlanarDistance(_corners[index], _corners[index + 1]);
            }

            return remaining;
        }

        /// <summary>Forward-look point ~DefaultLookaheadMeters along the remaining polyline, used for steering.</summary>
        private Vector3 ComputeLookaheadPoint(Vector3 playerPosition)
        {
            var current = ApproachDockingMath.ProjectPointOnSegment(playerPosition, PreviousNodeFor(_cornerIndex), _corners[_cornerIndex]);
            var remaining = ApproachDockingMath.DefaultLookaheadMeters;
            for (var index = _cornerIndex; index < _corners.Count; index++)
            {
                var target = _corners[index];
                var segmentLength = ApproachDockingMath.PlanarDistance(current, target);
                if (segmentLength >= remaining)
                {
                    if (segmentLength <= 1e-4f)
                    {
                        return target;
                    }

                    var direction = target - current;
                    direction.y = 0f;
                    return current + direction / segmentLength * remaining;
                }

                remaining -= segmentLength;
                current = target;
            }

            return current;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool IsFinitePositive(float value) => IsFinite(value) && value > 0f;
        private static bool IsFiniteNonNegative(float value) => IsFinite(value) && value >= 0f;
    }
}