using System;
using System.Collections.Generic;

namespace Hearthvale.Agents
{
    public enum NpcActivityKind
    {
        Work = 0,
        TavernSocial = 1,
        HomeRest = 2,
        LeaveRest = 3
    }

    public enum NpcActivityPhase
    {
        Idle = 0,
        GoTo = 1,
        Doing = 2,
        Blocked = 3,
        Interrupted = 4,
        Completed = 5,
        Failed = 6
    }

    public enum NpcActivityDecisionReason
    {
        Initial = 0,
        HourBoundary = 1,
        ActivityEnded = 2,
        Threshold = 3,
        NavigationFailure = 4,
        ContextUnavailable = 5,
        ExternalDebugOverride = 6,
        NoAvailableActivity = 7,
        TargetChanged = 8
    }

    public enum NpcActivityError
    {
        None = 0,
        NavigationFailure = 1,
        ContextUnavailable = 2,
        NoAvailableActivity = 3,
        ExternalDebugOverride = 4,
        CallbackError = 5
    }

    public readonly struct NpcNeeds : IEquatable<NpcNeeds>
    {
        public NpcNeeds(float fatigue, float social)
        {
            Fatigue = fatigue;
            Social = social;
        }

        public float Fatigue { get; }
        public float Social { get; }

        public bool Equals(NpcNeeds other)
        {
            return Fatigue.Equals(other.Fatigue) && Social.Equals(other.Social);
        }

        public override bool Equals(object obj) => obj is NpcNeeds other && Equals(other);
        public override int GetHashCode() => unchecked(Fatigue.GetHashCode() * 397 ^ Social.GetHashCode());
        public static bool operator ==(NpcNeeds left, NpcNeeds right) => left.Equals(right);
        public static bool operator !=(NpcNeeds left, NpcNeeds right) => !left.Equals(right);
    }

    public sealed class NpcActivityOptionDeclaration
    {
        public NpcActivityOptionDeclaration(
            NpcActivityKind activity,
            int startHour,
            int endHour,
            float fatigueRatePerHour,
            float socialRatePerHour,
            float baseUtility,
            float fatigueUtilityWeight,
            float socialDeficitUtilityWeight,
            IReadOnlyList<string> targetAnchorIds,
            string fallbackAnchorId,
            string approachAnchorId = null,
            bool isEnabled = true,
            int startMinute = 0,
            int endMinute = 0)
        {
            Activity = activity;
            StartHour = startHour;
            EndHour = endHour;
            StartMinute = startMinute;
            EndMinute = endMinute;
            FatigueRatePerHour = fatigueRatePerHour;
            SocialRatePerHour = socialRatePerHour;
            BaseUtility = baseUtility;
            FatigueUtilityWeight = fatigueUtilityWeight;
            SocialDeficitUtilityWeight = socialDeficitUtilityWeight;
            TargetAnchorIds = targetAnchorIds;
            FallbackAnchorId = fallbackAnchorId;
            ApproachAnchorId = approachAnchorId;
            IsEnabled = isEnabled;
        }

        public NpcActivityKind Activity { get; }
        public int StartHour { get; }
        public int EndHour { get; }
        public int StartMinute { get; }
        public int EndMinute { get; }
        public float FatigueRatePerHour { get; }
        public float SocialRatePerHour { get; }
        public float BaseUtility { get; }
        public float FatigueUtilityWeight { get; }
        public float SocialDeficitUtilityWeight { get; }
        public IReadOnlyList<string> TargetAnchorIds { get; }
        public string FallbackAnchorId { get; }
        public string ApproachAnchorId { get; }
        public bool IsEnabled { get; }
    }

    public sealed class NpcNeedsUtilityDeclaration
    {
        public NpcNeedsUtilityDeclaration(
            float initialFatigue,
            float initialSocial,
            float leaveEnterFatigueThreshold,
            float leaveReturnFatigueThreshold,
            float maxLeaveAbsenceHours,
            IReadOnlyList<NpcActivityOptionDeclaration> activities)
        {
            InitialFatigue = initialFatigue;
            InitialSocial = initialSocial;
            LeaveEnterFatigueThreshold = leaveEnterFatigueThreshold;
            LeaveReturnFatigueThreshold = leaveReturnFatigueThreshold;
            MaxLeaveAbsenceHours = maxLeaveAbsenceHours;
            Activities = activities;
        }

        public float InitialFatigue { get; }
        public float InitialSocial { get; }
        public float LeaveEnterFatigueThreshold { get; }
        public float LeaveReturnFatigueThreshold { get; }
        public float MaxLeaveAbsenceHours { get; }
        public IReadOnlyList<NpcActivityOptionDeclaration> Activities { get; }
    }

    public sealed class NpcActivityOption
    {
        internal NpcActivityOption(NpcActivityOptionDeclaration declaration, AnchorId[] targets, AnchorId? fallbackTarget, AnchorId? approachTarget)
        {
            Activity = declaration.Activity;
            StartHour = declaration.StartHour;
            EndHour = declaration.EndHour;
            StartMinute = declaration.StartMinute;
            EndMinute = declaration.EndMinute;
            FatigueRatePerHour = declaration.FatigueRatePerHour;
            SocialRatePerHour = declaration.SocialRatePerHour;
            BaseUtility = declaration.BaseUtility;
            FatigueUtilityWeight = declaration.FatigueUtilityWeight;
            SocialDeficitUtilityWeight = declaration.SocialDeficitUtilityWeight;
            Targets = targets;
            FallbackTarget = fallbackTarget;
            ApproachTarget = approachTarget;
            IsEnabled = declaration.IsEnabled;
        }

        public NpcActivityKind Activity { get; }
        public int StartHour { get; }
        public int EndHour { get; }
        public int StartMinute { get; }
        public int EndMinute { get; }
        public float FatigueRatePerHour { get; }
        public float SocialRatePerHour { get; }
        public float BaseUtility { get; }
        public float FatigueUtilityWeight { get; }
        public float SocialDeficitUtilityWeight { get; }
        public AnchorId[] Targets { get; }
        public AnchorId? FallbackTarget { get; }
        public AnchorId? ApproachTarget { get; }
        public bool IsEnabled { get; }
    }

    public sealed class NpcNeedsUtilityDefinition
    {
        private readonly NpcActivityOption[] _activities;

        internal NpcNeedsUtilityDefinition(
            NpcNeeds initialNeeds,
            float leaveEnterFatigueThreshold,
            float leaveReturnFatigueThreshold,
            float maxLeaveAbsenceHours,
            NpcActivityOption[] activities)
        {
            InitialNeeds = initialNeeds;
            LeaveEnterFatigueThreshold = leaveEnterFatigueThreshold;
            LeaveReturnFatigueThreshold = leaveReturnFatigueThreshold;
            MaxLeaveAbsenceHours = maxLeaveAbsenceHours;
            _activities = activities;
        }

        public NpcNeeds InitialNeeds { get; }
        public float LeaveEnterFatigueThreshold { get; }
        public float LeaveReturnFatigueThreshold { get; }
        public float MaxLeaveAbsenceHours { get; }
        public IReadOnlyList<NpcActivityOption> Activities => _activities;

        public bool TryGetActivity(NpcActivityKind activity, out NpcActivityOption option)
        {
            for (var index = 0; index < _activities.Length; index++)
            {
                if (_activities[index].Activity == activity)
                {
                    option = _activities[index];
                    return true;
                }
            }

            option = null;
            return false;
        }

        public static bool TryCreate(
            NpcNeedsUtilityDeclaration declaration,
            out NpcNeedsUtilityDefinition definition,
            out IReadOnlyList<string> errors)
        {
            var failures = new List<string>();
            if (declaration == null)
            {
                failures.Add("Needs utility declaration is missing.");
                definition = null;
                errors = failures;
                return false;
            }

            if (!IsFiniteInclusive(declaration.InitialFatigue, 0f, 100f))
            {
                failures.Add("Initial fatigue must be within 0..100.");
            }

            if (!IsFiniteInclusive(declaration.InitialSocial, 0f, 100f))
            {
                failures.Add("Initial social must be within 0..100.");
            }

            if (!IsFiniteInclusive(declaration.LeaveEnterFatigueThreshold, 0f, 100f) ||
                !IsFiniteInclusive(declaration.LeaveReturnFatigueThreshold, 0f, 100f) ||
                declaration.LeaveReturnFatigueThreshold >= declaration.LeaveEnterFatigueThreshold)
            {
                failures.Add("Leave thresholds must satisfy 0 <= return < enter <= 100.");
            }

            if (!IsFiniteInclusive(declaration.MaxLeaveAbsenceHours, 0.0001f, 4f))
            {
                failures.Add("Maximum leave absence must be positive and no more than 4 hours.");
            }

            var activityDeclarations = declaration.Activities;
            if (activityDeclarations == null || activityDeclarations.Count != 4)
            {
                failures.Add("Exactly four activity options are required.");
            }
            else
            {
                var seen = new HashSet<NpcActivityKind>();
                for (var index = 0; index < activityDeclarations.Count; index++)
                {
                    var activity = activityDeclarations[index];
                    if (activity == null)
                    {
                        failures.Add($"Activity option [{index}] is missing.");
                        continue;
                    }

                    if (!seen.Add(activity.Activity))
                    {
                        failures.Add($"Activity '{activity.Activity}' is declared more than once.");
                    }
                }

                foreach (NpcActivityKind kind in Enum.GetValues(typeof(NpcActivityKind)))
                {
                    if (!seen.Contains(kind))
                    {
                        failures.Add($"Activity '{kind}' is missing.");
                    }
                }
            }

            var options = new NpcActivityOption[activityDeclarations?.Count ?? 0];
            if (activityDeclarations != null)
            {
                for (var index = 0; index < activityDeclarations.Count; index++)
                {
                    var activity = activityDeclarations[index];
                    if (activity == null)
                    {
                        failures.Add($"Activity option [{index}] is missing.");
                        continue;
                    }

                    if (!TryCreateActivity(activity, out var option, out var activityErrors))
                    {
                        failures.AddRange(activityErrors);
                        continue;
                    }

                    options[index] = option;
                }
            }

            if (failures.Count == 0)
            {
                ValidateActivitySemantics(options, declaration, failures);
            }

            if (failures.Count > 0)
            {
                definition = null;
                errors = failures;
                return false;
            }

            definition = new NpcNeedsUtilityDefinition(
                new NpcNeeds(declaration.InitialFatigue, declaration.InitialSocial),
                declaration.LeaveEnterFatigueThreshold,
                declaration.LeaveReturnFatigueThreshold,
                declaration.MaxLeaveAbsenceHours,
                options);
            errors = Array.Empty<string>();
            return true;
        }

        private static bool TryCreateActivity(
            NpcActivityOptionDeclaration declaration,
            out NpcActivityOption option,
            out IReadOnlyList<string> errors)
        {
            var failures = new List<string>();
            if (declaration.StartHour < 0 || declaration.StartHour > 23 ||
                declaration.EndHour < 0 || declaration.EndHour > 23 ||
                declaration.StartMinute < 0 || declaration.StartMinute > 59 ||
                declaration.EndMinute < 0 || declaration.EndMinute > 59 ||
                ToMinuteOfDay(declaration.StartHour, declaration.StartMinute) ==
                ToMinuteOfDay(declaration.EndHour, declaration.EndMinute))
            {
                failures.Add($"Activity '{declaration.Activity}' has an invalid window.");
            }

            if (!IsFinite(declaration.FatigueRatePerHour) || !IsFinite(declaration.SocialRatePerHour) ||
                !IsFinite(declaration.BaseUtility) || !IsFinite(declaration.FatigueUtilityWeight) ||
                !IsFinite(declaration.SocialDeficitUtilityWeight))
            {
                failures.Add($"Activity '{declaration.Activity}' contains a non-finite numeric value.");
            }

            var targetList = declaration.TargetAnchorIds;
            if (targetList == null || targetList.Count == 0)
            {
                failures.Add($"Activity '{declaration.Activity}' requires at least one target anchor.");
            }
            else
            {
                for (var index = 0; index < targetList.Count; index++)
                {
                    if (!AnchorId.TryCreate(targetList[index], out _, out var targetError))
                    {
                        failures.Add($"Activity '{declaration.Activity}' target [{index}]: {targetError}");
                    }
                    else
                    {
                        for (var previous = 0; previous < index; previous++)
                        {
                            if (string.Equals(targetList[previous], targetList[index], StringComparison.Ordinal))
                            {
                                failures.Add($"Activity '{declaration.Activity}' contains duplicate target '{targetList[index]}'.");
                                break;
                            }
                        }
                    }
                }
            }

            AnchorId? fallback = null;
            if (!string.IsNullOrEmpty(declaration.FallbackAnchorId))
            {
                if (!AnchorId.TryCreate(declaration.FallbackAnchorId, out var fallbackId, out var fallbackError))
                {
                    failures.Add($"Activity '{declaration.Activity}' fallback: {fallbackError}");
                }
                else
                {
                    fallback = fallbackId;
                    if (targetList != null)
                    {
                        for (var index = 0; index < targetList.Count; index++)
                        {
                            if (string.Equals(targetList[index], declaration.FallbackAnchorId, StringComparison.Ordinal))
                            {
                                failures.Add($"Activity '{declaration.Activity}' fallback must not duplicate a target.");
                                break;
                            }
                        }
                    }
                }
            }

            AnchorId? approach = null;
            if (!string.IsNullOrEmpty(declaration.ApproachAnchorId))
            {
                if (!AnchorId.TryCreate(declaration.ApproachAnchorId, out var approachId, out var approachError))
                {
                    failures.Add($"Activity '{declaration.Activity}' approach: {approachError}");
                }
                else
                {
                    approach = approachId;
                    if (targetList != null)
                    {
                        for (var index = 0; index < targetList.Count; index++)
                        {
                            if (string.Equals(targetList[index], declaration.ApproachAnchorId, StringComparison.Ordinal))
                            {
                                failures.Add($"Activity '{declaration.Activity}' approach must not duplicate a target.");
                                break;
                            }
                        }
                    }

                }
            }

            if (failures.Count > 0)
            {
                option = null;
                errors = failures;
                return false;
            }

            var targets = new AnchorId[targetList.Count];
            for (var index = 0; index < targetList.Count; index++)
            {
                targets[index] = AnchorId.Create(targetList[index]);
            }

            option = new NpcActivityOption(declaration, targets, fallback, approach);
            errors = Array.Empty<string>();
            return true;
        }

        private static void ValidateActivitySemantics(
            NpcActivityOption[] options,
            NpcNeedsUtilityDeclaration declaration,
            List<string> failures)
        {
            for (var index = 0; index < options.Length; index++)
            {
                var option = options[index];
                if (option == null)
                {
                    continue;
                }

                switch (option.Activity)
                {
                    case NpcActivityKind.Work:
                        if (option.FatigueRatePerHour <= 0f || option.SocialRatePerHour >= 0f)
                        {
                            failures.Add("Work must raise fatigue and lower social.");
                        }

                        break;
                    case NpcActivityKind.TavernSocial:
                        if (option.FatigueRatePerHour != 0f || option.SocialRatePerHour <= 0f)
                        {
                            failures.Add("TavernSocial must keep fatigue unchanged and restore social.");
                        }

                        if (!option.FallbackTarget.HasValue)
                        {
                            failures.Add("TavernSocial requires a fallback anchor.");
                        }

                        break;
                    case NpcActivityKind.HomeRest:
                    case NpcActivityKind.LeaveRest:
                        if (option.FatigueRatePerHour >= 0f || option.SocialRatePerHour != 0f)
                        {
                            failures.Add($"{option.Activity} must lower fatigue and keep social unchanged.");
                        }

                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            if (!TryGetOption(options, NpcActivityKind.LeaveRest, out var leave) ||
                !TryGetOption(options, NpcActivityKind.Work, out var work))
            {
                return;
            }

            if (!IsWindowWithin(leave, work))
            {
                failures.Add("LeaveRest window must be within the Work window.");
            }

            if (!work.IsEnabled)
            {
                failures.Add("LeaveRest requires its owning Work activity to be enabled.");
            }

            var recoveryHours = (100f - declaration.LeaveReturnFatigueThreshold) / Math.Abs(leave.FatigueRatePerHour);
            if (recoveryHours > declaration.MaxLeaveAbsenceHours)
            {
                failures.Add("Worst-case LeaveRest recovery exceeds the configured maximum absence.");
            }

            for (var hour = 0; hour < 24; hour++)
            {
                var hasBaseActivity = false;
                for (var index = 0; index < options.Length; index++)
                {
                    var option = options[index];
                    if (option == null || option.Activity == NpcActivityKind.LeaveRest || !option.IsEnabled)
                    {
                        continue;
                    }

                    if (IsMinuteInWindow(option, hour * 60))
                    {
                        hasBaseActivity = true;
                        break;
                    }
                }

                if (!hasBaseActivity)
                {
                    failures.Add($"Hour {hour:00} has no base activity candidate.");
                    break;
                }
            }
        }

        private static bool TryGetOption(NpcActivityOption[] options, NpcActivityKind kind, out NpcActivityOption option)
        {
            for (var index = 0; index < options.Length; index++)
            {
                if (options[index] != null && options[index].Activity == kind)
                {
                    option = options[index];
                    return true;
                }
            }

            option = null;
            return false;
        }

        internal static bool IsMinuteInWindow(NpcActivityOption option, int minuteOfDay)
        {
            var start = ToMinuteOfDay(option.StartHour, option.StartMinute);
            var end = ToMinuteOfDay(option.EndHour, option.EndMinute);
            if (start < end)
            {
                return minuteOfDay >= start && minuteOfDay < end;
            }

            return minuteOfDay >= start || minuteOfDay < end;
        }

        private static bool IsWindowWithin(NpcActivityOption inner, NpcActivityOption outer)
        {
            for (var minute = 0; minute < 24 * 60; minute++)
            {
                if (IsMinuteInWindow(inner, minute) && !IsMinuteInWindow(outer, minute))
                {
                    return false;
                }
            }

            return true;
        }

        internal static int ToMinuteOfDay(int hour, int minute)
        {
            return hour * 60 + minute;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFiniteInclusive(float value, float min, float max) =>
            IsFinite(value) && value >= min && value <= max;
    }
}


