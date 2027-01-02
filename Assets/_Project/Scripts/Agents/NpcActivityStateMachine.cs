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
            bool requiresNavigation,
            bool allowsSharedArrival)
        {
            DecisionVersion = decisionVersion;
            TotalGameSeconds = totalGameSeconds;
            Activity = activity;
            TargetAnchorId = targetAnchorId;
            ApproachAnchorId = approachAnchorId;
            Reason = reason;
            RequiresNavigation = requiresNavigation;
            AllowsSharedArrival = allowsSharedArrival;
        }

        public long DecisionVersion { get; }
        public double TotalGameSeconds { get; }
        public NpcActivityKind Activity { get; }
        public AnchorId TargetAnchorId { get; }
        public AnchorId? ApproachAnchorId { get; }
        public NpcActivityDecisionReason Reason { get; }
        public bool RequiresNavigation { get; }
        public bool AllowsSharedArrival { get; }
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

        private bool _routineHeld;
        public double? SlackUntil { get; private set; }
        public bool SlackChat { get; private set; }
        public bool Slacking => SlackUntil.HasValue || SlackChat;
        private bool Integrating => Phase == NpcActivityPhase.Doing ||
            (SlackChat && _routineHeld && CurrentActivity == NpcActivityKind.Work);

        public bool TryBeginSlackChat(bool travel)
        {
            if (!SlackUntil.HasValue || Phase != NpcActivityPhase.Doing ||
                CurrentActivity != NpcActivityKind.Work) return false;
            if (travel && !TryInterruptRoutine()) return false;
            SlackUntil = null;
            SlackChat = true;
            return true;
        }

        public bool TryBeginSlack(double now)
        {
            if (_routineHeld || Slacking || CurrentActivity != NpcActivityKind.Work ||
                Phase != NpcActivityPhase.Doing || !IsValidTime(now)) return false;
            SlackUntil = now + 30;
            return true;
        }

        public void EndSlack()
        {
            SlackUntil = null;
            SlackChat = false;
        }

        public bool ReachesBoundary(double gameSeconds)
        {
            if (_currentActivity == null) return false;
            var end = GetNextWindowEnd(_currentTotalGameSeconds, _currentActivity);
            if (gameSeconds >= end) return true;
            var threshold = GetNextThresholdTime();
            // A late fatigue threshold cannot trigger leave if fewer than the required hours remain.
            return threshold <= gameSeconds && (CurrentActivity != NpcActivityKind.Work ||
                end - threshold.Value >= _definition.MaxLeaveAbsenceHours * SecondsPerHour);
        }

        public bool RequestHoldEnteredRest { get; private set; }

        public bool TryBeginRequestHold() => TryInterruptRoutine();

        private bool TryInterruptRoutine()
        {
            if (_routineHeld || !CurrentActivity.HasValue ||
                CurrentActivity == NpcActivityKind.HomeRest || CurrentActivity == NpcActivityKind.LeaveRest)
                return false;

            ReleaseCurrentTarget();
            _routineHeld = true;
            RequestHoldEnteredRest = false;
            Phase = NpcActivityPhase.Interrupted;
            return true;
        }

        public void EndRequestHold(List<NpcActivityDecision> decisions, bool resumeNavigation)
        {
            if (!_routineHeld) return;
            _routineHeld = false;
            EndSlack();
            RequestHoldEnteredRest = false;
            if (resumeNavigation)
                EvaluateDecision(NpcActivityDecisionReason.Initial, decisions);
            else
            {
                // The external owner keeps its command until a normal routine decision point.
                Phase = NpcActivityPhase.Blocked;
            }
        }

        public NpcActivityPhase Phase { get; private set; }
        public NpcActivityKind? CurrentActivity => _currentActivity?.Activity;
        public AnchorId? CurrentTarget => _currentTarget;
        public AnchorId? CurrentApproach => _currentApproach;
        public AnchorId? CurrentLegTarget =>
            Phase != NpcActivityPhase.GoTo
                ? (AnchorId?)null
                : (_currentApproach.HasValue && !_approachReached ? _currentApproach : _currentTarget);
        public bool CurrentLegAllowsSharedArrival =>
            _currentActivity != null &&
            CurrentLegTarget.HasValue &&
            IsSharedTavernTarget(_currentActivity, CurrentLegTarget.Value);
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

            if (SlackUntil * 60 <= targetTotalGameSeconds) EndSlack();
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

                    if (Integrating)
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

                if (Integrating && nextTime > _currentTotalGameSeconds)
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

        public bool NotifyArrived(AnchorId targetAnchorId, List<NpcActivityDecision> decisions = null)
        {
            if (_routineHeld || !_currentTarget.HasValue || _currentTarget.Value != targetAnchorId ||
                (_currentApproach.HasValue && !_approachReached))
            {
                return false;
            }

            if (IsDeferredTavernTarget(_currentActivity, targetAnchorId) &&
                !_occupancy.TryAcquire(targetAnchorId, _npcId))
            {
                // The seat is claimed on arrival, not when the route starts. If another NPC
                // reached it first, immediately evaluate the next target instead of waiting
                // for the next hour boundary.
                Phase = NpcActivityPhase.GoTo;
                Error = NpcActivityError.None;
                if (!TryRefreshDynamicTarget(decisions))
                {
                    Phase = NpcActivityPhase.Blocked;
                    Error = NpcActivityError.NoAvailableActivity;
                }

                return false;
            }

            Phase = NpcActivityPhase.Doing;
            Error = NpcActivityError.None;
            return true;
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

        public bool TryRefreshDynamicTarget(List<NpcActivityDecision> decisions = null)
        {
            if (_currentActivity == null || _currentActivity.Activity != NpcActivityKind.TavernSocial ||
                !_currentTarget.HasValue ||
                (Phase != NpcActivityPhase.GoTo && Phase != NpcActivityPhase.Doing))
            {
                return false;
            }

            var currentTarget = _currentTarget.Value;
            if (IsDeferredTavernTarget(_currentActivity, currentTarget) && Phase == NpcActivityPhase.Doing)
            {
                _occupancy.TryAcquire(currentTarget, _npcId);
            }

            if (!TryResolveTarget(_currentActivity, out var preferredTarget, out var usedFallback) ||
                preferredTarget == currentTarget)
            {
                return false;
            }

            var previousLeg = CurrentLegTarget;
            var previousPhase = Phase;
            ReleaseCurrentTarget();
            _currentTarget = preferredTarget;

            if (previousPhase == NpcActivityPhase.Doing || _approachReached)
            {
                _approachReached = true;
                _currentApproach = null;
            }
            else
            {
                _currentApproach = usedFallback ? null : _currentActivity.ApproachTarget;
            }

            Phase = NpcActivityPhase.GoTo;
            Error = NpcActivityError.None;
            var currentLeg = CurrentLegTarget;
            if (previousPhase != NpcActivityPhase.GoTo || previousLeg != currentLeg)
            {
                EmitDecision(
                    NpcActivityDecisionReason.TargetChanged,
                    _currentActivity,
                    preferredTarget,
                    _approachReached ? null : _currentApproach,
                    decisions);
            }

            return true;
        }

        public bool TryRecoverAfterNavigationFailure(List<NpcActivityDecision> decisions = null)
        {
            if (Phase != NpcActivityPhase.Blocked ||
                Error != NpcActivityError.NavigationFailure ||
                _currentActivity == null ||
                _currentActivity.Activity != NpcActivityKind.TavernSocial)
            {
                return false;
            }

            var failedTarget = _currentTarget;
            var failedDuringApproach = _currentApproach.HasValue && !_approachReached;
            if (!failedDuringApproach && failedTarget.HasValue &&
                TryResolveNextTavernTarget(failedTarget.Value, out var nextTarget, out var usedFallback))
            {
                _currentTarget = nextTarget;
                _currentApproach = usedFallback || _approachReached
                    ? null
                    : _currentActivity.ApproachTarget;
                Phase = NpcActivityPhase.GoTo;
                Error = NpcActivityError.None;
                EmitDecision(
                    NpcActivityDecisionReason.NavigationFailure,
                    _currentActivity,
                    nextTarget,
                    _currentApproach,
                    decisions);
                return true;
            }

            if (TrySelectActivity(
                    _currentTotalGameSeconds,
                    out var selectedActivity,
                    out var selectedTarget,
                    out var selectedApproach,
                    NpcActivityKind.TavernSocial) &&
                TryAcquireTargetForDecision(selectedActivity, selectedTarget))
            {
                _currentActivity = selectedActivity;
                _currentTarget = selectedTarget;
                _currentApproach = selectedApproach;
                _approachReached = false;
                Phase = NpcActivityPhase.GoTo;
                Error = NpcActivityError.None;
                EmitDecision(
                    NpcActivityDecisionReason.NavigationFailure,
                    selectedActivity,
                    selectedTarget,
                    selectedApproach,
                    decisions);
                return true;
            }

            _currentActivity = null;
            _currentTarget = null;
            _currentApproach = null;
            _approachReached = false;
            Phase = NpcActivityPhase.Blocked;
            Error = NpcActivityError.NoAvailableActivity;
            return false;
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
            }

            if (_routineHeld)
            {
                _currentActivity = selectedActivity;
                _currentTarget = selectedTarget;
                _currentApproach = selectedApproach;
                _approachReached = false;
                Phase = NpcActivityPhase.Interrupted;
                Error = NpcActivityError.None;
                RequestHoldEnteredRest |= selectedActivity.Activity == NpcActivityKind.HomeRest ||
                                          selectedActivity.Activity == NpcActivityKind.LeaveRest;
                return;
            }

            if (!TryAcquireTargetForDecision(selectedActivity, selectedTarget))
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

            Phase = NpcActivityPhase.GoTo;
            Error = NpcActivityError.None;
            EmitDecision(reason, selectedActivity, selectedTarget, selectedApproach, decisions, incrementVersion: false);
        }

        private bool TrySelectActivity(
            double totalGameSeconds,
            out NpcActivityOption selectedActivity,
            out AnchorId selectedTarget,
            out AnchorId? selectedApproach,
            NpcActivityKind? excludedActivity = null)
        {
            selectedActivity = null;
            selectedTarget = default;
            selectedApproach = null;
            var bestScore = float.MinValue;
            var found = false;

            foreach (var activity in _definition.Activities)
            {
                if (!activity.IsEnabled ||
                    (excludedActivity.HasValue && activity.Activity == excludedActivity.Value) ||
                    !IsWindowActive(totalGameSeconds, activity) ||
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

            if (activity.FallbackTarget.HasValue &&
                (IsSharedTavernTarget(activity, activity.FallbackTarget.Value) ||
                 _occupancy.IsAvailable(activity.FallbackTarget.Value, _npcId)))
            {
                target = activity.FallbackTarget.Value;
                usedFallback = true;
                return true;
            }

            target = default;
            usedFallback = false;
            return false;
        }

        private bool TryResolveNextTavernTarget(
            AnchorId failedTarget,
            out AnchorId nextTarget,
            out bool usedFallback)
        {
            nextTarget = default;
            usedFallback = false;
            var failedIndex = -1;
            for (var index = 0; index < _currentActivity.Targets.Length; index++)
            {
                if (_currentActivity.Targets[index] == failedTarget)
                {
                    failedIndex = index;
                    break;
                }
            }

            if (failedIndex >= 0)
            {
                for (var index = failedIndex + 1; index < _currentActivity.Targets.Length; index++)
                {
                    var candidate = _currentActivity.Targets[index];
                    if (_occupancy.IsAvailable(candidate, _npcId))
                    {
                        nextTarget = candidate;
                        return true;
                    }
                }

                if (_currentActivity.FallbackTarget.HasValue &&
                    (IsSharedTavernTarget(_currentActivity, _currentActivity.FallbackTarget.Value) ||
                     _occupancy.IsAvailable(_currentActivity.FallbackTarget.Value, _npcId)))
                {
                    nextTarget = _currentActivity.FallbackTarget.Value;
                    usedFallback = true;
                    return true;
                }
            }

            return false;
        }

        private bool TryAcquireTargetForDecision(NpcActivityOption activity, AnchorId target)
        {
            if (IsSharedTavernTarget(activity, target) || IsDeferredTavernTarget(activity, target))
            {
                return true;
            }

            return _occupancy.TryAcquire(target, _npcId);
        }

        private void EmitDecision(
            NpcActivityDecisionReason reason,
            NpcActivityOption activity,
            AnchorId target,
            AnchorId? approach,
            List<NpcActivityDecision> decisions,
            bool incrementVersion = true)
        {
            if (incrementVersion)
            {
                _decisionVersion++;
            }

            LastDecisionReason = reason;
            var legTarget = approach ?? target;
            decisions?.Add(new NpcActivityDecision(
                _decisionVersion,
                _currentTotalGameSeconds,
                activity.Activity,
                target,
                approach,
                reason,
                requiresNavigation: true,
                allowsSharedArrival: IsSharedTavernTarget(activity, legTarget)));
        }

        private static bool IsSharedTavernTarget(NpcActivityOption activity, AnchorId target)
        {
            return activity != null &&
                   activity.Activity == NpcActivityKind.TavernSocial &&
                   activity.FallbackTarget.HasValue &&
                   activity.FallbackTarget.Value == target;
        }

        private static bool IsDeferredTavernTarget(NpcActivityOption activity, AnchorId target)
        {
            return activity != null &&
                   activity.Activity == NpcActivityKind.TavernSocial &&
                   !IsSharedTavernTarget(activity, target);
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
            EndSlack();
            if (_currentTarget.HasValue)
            {
                _occupancy.TryRelease(_currentTarget.Value, _npcId);
            }
        }

        private static bool IsWindowActive(double totalGameSeconds, NpcActivityOption activity)
        {
            var secondsIntoDay = GetSecondsIntoDay(totalGameSeconds);
            var start = GetStartSeconds(activity);
            var end = GetEndSeconds(activity);
            return start < end
                ? secondsIntoDay >= start && secondsIntoDay < end
                : secondsIntoDay >= start || secondsIntoDay < end;
        }

        private static double GetNextWindowEnd(double totalGameSeconds, NpcActivityOption activity)
        {
            var day = Math.Floor(totalGameSeconds / SecondsPerDay);
            var secondsIntoDay = GetSecondsIntoDay(totalGameSeconds);
            var end = GetEndSeconds(activity);
            if (secondsIntoDay < end)
            {
                return day * SecondsPerDay + end;
            }

            return (day + 1d) * SecondsPerDay + end;
        }

        private static double GetStartSeconds(NpcActivityOption activity)
        {
            return (activity.StartHour * 60 + activity.StartMinute) * 60d;
        }

        private static double GetEndSeconds(NpcActivityOption activity)
        {
            return (activity.EndHour * 60 + activity.EndMinute) * 60d;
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









