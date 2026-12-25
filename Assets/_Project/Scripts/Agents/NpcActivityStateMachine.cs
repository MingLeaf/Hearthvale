using System;
using System.Collections.Generic;

namespace Hearthvale.Agents
{
    public readonly struct NpcActivityDecision
    {
        internal NpcActivityDecision(
            long decisionVersion,
            double totalGameSeconds,
            NpcActivityKind activity,
            AnchorId targetAnchorId,
            AnchorId? approachAnchorId,
            NpcActivityDecisionReason reason,
            bool requiresNavigation)
        {
            DecisionVersion = decisionVersion;
            TotalGameSeconds = totalGameSeconds;
            Activity = activity;
            TargetAnchorId = targetAnchorId;
            ApproachAnchorId = approachAnchorId;
            Reason = reason;
            RequiresNavigation = requiresNavigation;
        }

        public long DecisionVersion { get; }
        public double TotalGameSeconds { get; }
        public NpcActivityKind Activity { get; }
        public AnchorId TargetAnchorId { get; }
        public AnchorId? ApproachAnchorId { get; }
        public NpcActivityDecisionReason Reason { get; }
        public bool RequiresNavigation { get; }
    }

    public sealed class NpcActivityStateMachine
    {
        private const double SecondsPerHour = 3600d;
        private const double SecondsPerDay = 86400d;

        private readonly NpcNeedsUtilityDefinition _definition;
        private readonly NpcId _npcId;
        private readonly AnchorOccupancy _occupancy;
        private NpcActivityOption _currentActivity;
        private AnchorId? _currentTarget;
        private AnchorId? _currentApproach;
        private bool _approachReached;
        private NpcNeeds _needs;
        private double _currentTotalGameSeconds;
        private long _decisionVersion;

        public NpcActivityStateMachine(
            NpcId npcId,
            NpcNeedsUtilityDefinition definition,
            AnchorOccupancy occupancy)
        {
            if (npcId.IsEmpty)
            {
                throw new ArgumentException("NpcId is required.", nameof(npcId));
            }

            _npcId = npcId;
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _occupancy = occupancy ?? throw new ArgumentNullException(nameof(occupancy));
            _needs = definition.InitialNeeds;
            Phase = NpcActivityPhase.Idle;
        }

        public NpcActivityPhase Phase { get; private set; }
        public NpcActivityKind? CurrentActivity => _currentActivity?.Activity;
        public AnchorId? CurrentTarget => _currentTarget;
        public AnchorId? CurrentApproach => _currentApproach;
        public AnchorId? CurrentLegTarget =>
            Phase != NpcActivityPhase.GoTo
                ? (AnchorId?)null
                : (_currentApproach.HasValue && !_approachReached ? _currentApproach : _currentTarget);
        public NpcNeeds Needs => _needs;
        public double CurrentTotalGameSeconds => _currentTotalGameSeconds;
        public long DecisionVersion => _decisionVersion;
        public NpcActivityDecisionReason LastDecisionReason { get; private set; }
        public NpcActivityError Error { get; private set; }

        public bool TryInitialize(double initialTotalGameSeconds, List<NpcActivityDecision> decisions)
        {
            if (!IsValidTime(initialTotalGameSeconds) || initialTotalGameSeconds < _currentTotalGameSeconds)
            {
                return false;
            }

            _currentTotalGameSeconds = initialTotalGameSeconds;
            EvaluateDecision(NpcActivityDecisionReason.Initial, decisions);
            return true;
        }

        public bool TryAdvanceTo(
            double targetTotalGameSeconds,
            List<NpcActivityDecision> decisions)
        {
            return TryAdvanceTo(targetTotalGameSeconds, decisions, assumeImmediateArrival: false);
        }

        public bool TryAdvanceTo(
            double targetTotalGameSeconds,
            List<NpcActivityDecision> decisions,
            bool assumeImmediateArrival)
        {
            if (!IsValidTime(targetTotalGameSeconds) || targetTotalGameSeconds < _currentTotalGameSeconds)
            {
                return false;
            }

            while (_currentTotalGameSeconds < targetTotalGameSeconds)
            {
                var nextTime = targetTotalGameSeconds;
                var reason = NpcActivityDecisionReason.Initial;

                if (_currentActivity != null)
                {
                    var activityEnd = GetNextWindowEnd(_currentTotalGameSeconds, _currentActivity);
                    if (activityEnd > _currentTotalGameSeconds && activityEnd <= targetTotalGameSeconds &&
                        (activityEnd < nextTime || reason == NpcActivityDecisionReason.Initial))
                    {
                        nextTime = activityEnd;
                        reason = NpcActivityDecisionReason.ActivityEnded;
                    }

                    if (Phase == NpcActivityPhase.Doing)
                    {
                        var thresholdTime = GetNextThresholdTime();
                        if (thresholdTime.HasValue)
                        {
                            var threshold = thresholdTime.Value;
                            if (threshold > _currentTotalGameSeconds && threshold <= targetTotalGameSeconds &&
                                (threshold < nextTime || reason == NpcActivityDecisionReason.Initial))
                            {
                                nextTime = threshold;
                                reason = NpcActivityDecisionReason.Threshold;
                            }
                        }
                    }
                }

                var hourBoundary = GetNextHourBoundary(_currentTotalGameSeconds);
                if (hourBoundary > _currentTotalGameSeconds && hourBoundary <= targetTotalGameSeconds &&
                    (hourBoundary < nextTime || reason == NpcActivityDecisionReason.Initial))
                {
                    nextTime = hourBoundary;
                    reason = NpcActivityDecisionReason.HourBoundary;
                }

                if (Phase == NpcActivityPhase.Doing && nextTime > _currentTotalGameSeconds)
                {
                    IntegrateNeeds(nextTime - _currentTotalGameSeconds);
                }

                _currentTotalGameSeconds = nextTime;
                if (reason != NpcActivityDecisionReason.Initial)
                {
                    EvaluateDecision(reason, decisions);
                }
                if (assumeImmediateArrival && Phase == NpcActivityPhase.GoTo && _currentTarget.HasValue)
                {
                    NotifyCommandSubmitted();
                    if (_currentApproach.HasValue && !_approachReached)
                    {
                        NotifyArrived(_currentApproach.Value);
                    }

                    NotifyArrived(_currentTarget.Value);
                }
            }

            return true;
        }

        public void Shutdown()
        {
            ReleaseCurrentTarget();
            _currentActivity = null;
            _currentTarget = null;
            _currentApproach = null;
            _approachReached = false;
            Phase = NpcActivityPhase.Idle;
            Error = NpcActivityError.None;
        }
        public void NotifyCommandSubmitted()
        {
            Phase = NpcActivityPhase.GoTo;
            Error = NpcActivityError.None;
        }

        public void NotifyArrived(AnchorId targetAnchorId)
        {
            if (_currentTarget.HasValue && _currentTarget.Value == targetAnchorId &&
                (!_currentApproach.HasValue || _approachReached))
            {
                Phase = NpcActivityPhase.Doing;
                Error = NpcActivityError.None;
            }
        }

        public bool NotifyApproachArrived(AnchorId approachAnchorId)
        {
            if (_currentApproach.HasValue && !_approachReached && _currentApproach.Value == approachAnchorId)
            {
                _approachReached = true;
                return true;
            }

            return false;
        }

        public void NotifyNavigationFailed()
        {
            ReleaseCurrentTarget();
            Phase = NpcActivityPhase.Blocked;
            LastDecisionReason = NpcActivityDecisionReason.NavigationFailure;
            Error = NpcActivityError.NavigationFailure;
        }

        public void NotifyContextUnavailable()
        {
            ReleaseCurrentTarget();
            Phase = NpcActivityPhase.Blocked;
            LastDecisionReason = NpcActivityDecisionReason.ContextUnavailable;
            Error = NpcActivityError.ContextUnavailable;
        }

        public void NotifyExternalDebugOverride()
        {
            ReleaseCurrentTarget();
            Phase = NpcActivityPhase.Blocked;
            LastDecisionReason = NpcActivityDecisionReason.ExternalDebugOverride;
            Error = NpcActivityError.ExternalDebugOverride;
        }

        private void EvaluateDecision(
            NpcActivityDecisionReason reason,
            List<NpcActivityDecision> decisions)
        {
            _decisionVersion++;
            LastDecisionReason = reason;

            if (!TrySelectActivity(_currentTotalGameSeconds, out var selectedActivity, out var selectedTarget, out var selectedApproach))
            {
                ReleaseCurrentTarget();
                _currentActivity = null;
                _currentTarget = null;
                _currentApproach = null;
                _approachReached = false;
                Phase = NpcActivityPhase.Blocked;
                Error = NpcActivityError.NoAvailableActivity;
                return;
            }

            var sameActivityAndTarget = _currentActivity != null &&
                                        _currentActivity.Activity == selectedActivity.Activity &&
                                        _currentTarget.HasValue &&
                                        _currentTarget.Value == selectedTarget;

            if (sameActivityAndTarget &&
                (Phase == NpcActivityPhase.Doing || Phase == NpcActivityPhase.GoTo))
            {
                Error = NpcActivityError.None;
                return;
            }

            if (!sameActivityAndTarget)
            {
                ReleaseCurrentTarget();
                if (!_occupancy.TryAcquire(selectedTarget, _npcId))
                {
                    _currentActivity = null;
                    _currentTarget = null;
                    _currentApproach = null;
                    _approachReached = false;
                    Phase = NpcActivityPhase.Blocked;
                    Error = NpcActivityError.NoAvailableActivity;
                    return;
                }

                _currentActivity = selectedActivity;
                _currentTarget = selectedTarget;
                _currentApproach = selectedApproach;
                _approachReached = false;
            }

            Phase = NpcActivityPhase.GoTo;
            Error = NpcActivityError.None;
            decisions?.Add(new NpcActivityDecision(
                _decisionVersion,
                _currentTotalGameSeconds,
                selectedActivity.Activity,
                selectedTarget,
                selectedApproach,
                reason,
                requiresNavigation: true));
        }

        private bool TrySelectActivity(
            double totalGameSeconds,
            out NpcActivityOption selectedActivity,
            out AnchorId selectedTarget,
            out AnchorId? selectedApproach)
        {
            selectedActivity = null;
            selectedTarget = default;
            selectedApproach = null;
            var bestScore = float.MinValue;
            var found = false;

            foreach (var activity in _definition.Activities)
            {
                if (!IsWindowActive(totalGameSeconds, activity) ||
                    !IsActivityAvailable(totalGameSeconds, activity) ||
                    !TryResolveTarget(activity, out var target, out var usedFallback))
                {
                    continue;
                }

                var score = CalculateScore(activity);
                if (!found || score > bestScore ||
                    (score == bestScore && activity.Activity < selectedActivity.Activity))
                {
                    found = true;
                    bestScore = score;
                    selectedActivity = activity;
                    selectedTarget = target;
                    selectedApproach = usedFallback ? null : activity.ApproachTarget;
                }
            }

            return found;
        }

        private bool IsActivityAvailable(double totalGameSeconds, NpcActivityOption activity)
        {
            if (activity.Activity != NpcActivityKind.LeaveRest)
            {
                return true;
            }

            if (!_definition.TryGetActivity(NpcActivityKind.Work, out var work))
            {
                return false;
            }

            if (_currentActivity != null &&
                _currentActivity.Activity == NpcActivityKind.LeaveRest &&
                _needs.Fatigue > _definition.LeaveReturnFatigueThreshold)
            {
                return true;
            }

            if (_needs.Fatigue < _definition.LeaveEnterFatigueThreshold)
            {
                return false;
            }

            var workEnd = GetNextWindowEnd(totalGameSeconds, work);
            var remainingSeconds = workEnd - totalGameSeconds;
            return remainingSeconds >= _definition.MaxLeaveAbsenceHours * SecondsPerHour;
        }

        private bool TryResolveTarget(NpcActivityOption activity, out AnchorId target, out bool usedFallback)
        {
            for (var index = 0; index < activity.Targets.Length; index++)
            {
                var candidate = activity.Targets[index];
                if (_occupancy.IsAvailable(candidate, _npcId))
                {
                    target = candidate;
                    usedFallback = false;
                    return true;
                }
            }

            if (activity.FallbackTarget.HasValue && _occupancy.IsAvailable(activity.FallbackTarget.Value, _npcId))
            {
                target = activity.FallbackTarget.Value;
                usedFallback = true;
                return true;
            }

            target = default;
            usedFallback = false;
            return false;
        }

        private float CalculateScore(NpcActivityOption activity)
        {
            var fatigueUrgency = _needs.Fatigue / 100f;
            var socialDeficit = (100f - _needs.Social) / 100f;
            return activity.BaseUtility +
                   activity.FatigueUtilityWeight * fatigueUrgency +
                   activity.SocialDeficitUtilityWeight * socialDeficit;
        }

        private double? GetNextThresholdTime()
        {
            if (_currentActivity == null)
            {
                return null;
            }

            if (_currentActivity.Activity == NpcActivityKind.Work &&
                _needs.Fatigue < _definition.LeaveEnterFatigueThreshold &&
                _currentActivity.FatigueRatePerHour > 0f)
            {
                var hours = (_definition.LeaveEnterFatigueThreshold - _needs.Fatigue) / _currentActivity.FatigueRatePerHour;
                return _currentTotalGameSeconds + hours * SecondsPerHour;
            }

            if (_currentActivity.Activity == NpcActivityKind.LeaveRest &&
                _needs.Fatigue > _definition.LeaveReturnFatigueThreshold &&
                _currentActivity.FatigueRatePerHour < 0f)
            {
                var hours = (_needs.Fatigue - _definition.LeaveReturnFatigueThreshold) / Math.Abs(_currentActivity.FatigueRatePerHour);
                return _currentTotalGameSeconds + hours * SecondsPerHour;
            }

            return null;
        }

        private void IntegrateNeeds(double elapsedSeconds)
        {
            if (_currentActivity == null || elapsedSeconds <= 0d)
            {
                return;
            }

            var elapsedHours = elapsedSeconds / SecondsPerHour;
            var fatigue = _needs.Fatigue + _currentActivity.FatigueRatePerHour * (float)elapsedHours;
            var social = _needs.Social + _currentActivity.SocialRatePerHour * (float)elapsedHours;
            _needs = new NpcNeeds(Clamp(fatigue), Clamp(social));
        }

        private void ReleaseCurrentTarget()
        {
            if (_currentTarget.HasValue)
            {
                _occupancy.TryRelease(_currentTarget.Value, _npcId);
            }
        }

        private static bool IsWindowActive(double totalGameSeconds, NpcActivityOption activity)
        {
            var secondsIntoDay = GetSecondsIntoDay(totalGameSeconds);
            var start = activity.StartHour * SecondsPerHour;
            var end = activity.EndHour * SecondsPerHour;
            return start < end
                ? secondsIntoDay >= start && secondsIntoDay < end
                : secondsIntoDay >= start || secondsIntoDay < end;
        }

        private static double GetNextWindowEnd(double totalGameSeconds, NpcActivityOption activity)
        {
            var day = Math.Floor(totalGameSeconds / SecondsPerDay);
            var secondsIntoDay = GetSecondsIntoDay(totalGameSeconds);
            var end = activity.EndHour * SecondsPerHour;
            if (secondsIntoDay < end)
            {
                return day * SecondsPerDay + end;
            }

            return (day + 1d) * SecondsPerDay + end;
        }

        private static double GetNextHourBoundary(double totalGameSeconds)
        {
            var day = Math.Floor(totalGameSeconds / SecondsPerDay);
            var secondsIntoDay = GetSecondsIntoDay(totalGameSeconds);
            var nextHour = Math.Floor(secondsIntoDay / SecondsPerHour) * SecondsPerHour + SecondsPerHour;
            return day * SecondsPerDay + nextHour;
        }

        private static double GetSecondsIntoDay(double totalGameSeconds)
        {
            var secondsIntoDay = totalGameSeconds - Math.Floor(totalGameSeconds / SecondsPerDay) * SecondsPerDay;
            return secondsIntoDay;
        }

        private static float Clamp(float value)
        {
            if (float.IsNaN(value))
            {
                return 0f;
            }

            return Math.Max(0f, Math.Min(100f, value));
        }

        private static bool IsValidTime(double totalGameSeconds)
        {
            return !double.IsNaN(totalGameSeconds) && !double.IsInfinity(totalGameSeconds) && totalGameSeconds >= 0d;
        }
    }
}









