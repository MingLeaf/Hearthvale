using System;
using System.Collections.Generic;

namespace Hearthvale.Agents
{
    public enum NpcRoutineIntentKind
    {
        StayAtAnchor = 0,
        MoveToAnchor = 1,
        StayInPlace = 2
    }

    public readonly struct NpcRoutineIntent : IEquatable<NpcRoutineIntent>
    {
        private NpcRoutineIntent(NpcRoutineIntentKind kind, AnchorId? targetAnchorId)
        {
            Kind = kind;
            TargetAnchorId = targetAnchorId;
        }

        public NpcRoutineIntentKind Kind { get; }
        public AnchorId? TargetAnchorId { get; }

        public static NpcRoutineIntent StayAtAnchor(AnchorId anchorId)
        {
            return new NpcRoutineIntent(NpcRoutineIntentKind.StayAtAnchor, anchorId);
        }

        public static NpcRoutineIntent MoveToAnchor(AnchorId anchorId)
        {
            return new NpcRoutineIntent(NpcRoutineIntentKind.MoveToAnchor, anchorId);
        }

        public static NpcRoutineIntent StayInPlace()
        {
            return new NpcRoutineIntent(NpcRoutineIntentKind.StayInPlace, null);
        }

        public bool Equals(NpcRoutineIntent other)
        {
            return Kind == other.Kind && Equals(TargetAnchorId, other.TargetAnchorId);
        }

        public override bool Equals(object obj) => obj is NpcRoutineIntent other && Equals(other);
        public override int GetHashCode() => unchecked((int)Kind * 397 ^ (TargetAnchorId?.GetHashCode() ?? 0));
        public override string ToString() => TargetAnchorId.HasValue
            ? $"{Kind}:{TargetAnchorId.Value}"
            : Kind.ToString();
        public static bool operator ==(NpcRoutineIntent left, NpcRoutineIntent right) => left.Equals(right);
        public static bool operator !=(NpcRoutineIntent left, NpcRoutineIntent right) => !left.Equals(right);
    }

    public readonly struct NpcRoutinePeriod
    {
        internal NpcRoutinePeriod(int startHour, NpcRoutineIntent intent)
        {
            StartHour = startHour;
            Intent = intent;
        }

        public int StartHour { get; }
        public NpcRoutineIntent Intent { get; }
    }

    public sealed class NpcRoutineDefinition
    {
        private readonly NpcRoutinePeriod[] _periods;

        internal NpcRoutineDefinition(NpcRoutinePeriod[] periods)
        {
            _periods = periods ?? throw new ArgumentNullException(nameof(periods));
        }

        public IReadOnlyList<NpcRoutinePeriod> Periods => _periods;

        public NpcRoutineIntent Evaluate(int hour)
        {
            if (_periods.Length == 0)
            {
                throw new InvalidOperationException("Routine definition has no periods.");
            }

            if (hour < 0 || hour > 23)
            {
                throw new ArgumentOutOfRangeException(nameof(hour), hour, "Hour must be within 0..23.");
            }

            var index = _periods.Length - 1;
            for (var candidate = 0; candidate < _periods.Length; candidate++)
            {
                if (_periods[candidate].StartHour <= hour)
                {
                    index = candidate;
                    // Continue scanning so the latest period at or before this hour wins;
                }
            }

            return _periods[index].Intent;
        }

        public bool TryGetPeriod(int hour, out NpcRoutinePeriod period)
        {
            if (hour < 0 || hour > 23)
            {
                throw new ArgumentOutOfRangeException(nameof(hour), hour, "Hour must be within 0..23.");
            }

            var index = _periods.Length - 1;
            for (var candidate = 0; candidate < _periods.Length; candidate++)
            {
                if (_periods[candidate].StartHour <= hour)
                {
                    index = candidate;
                    // Continue scanning so the latest period at or before this hour wins;
                }
            }

            period = _periods[index];
            return true;
        }
    }

    public static class NpcRoutineSchedule
    {
        public static bool TryCreate(
            IReadOnlyList<NpcRoutinePeriodDeclaration> declarations,
            out NpcRoutineDefinition definition,
            out IReadOnlyList<string> errors)
        {
            var failures = new List<string>();
            if (declarations == null || declarations.Count == 0)
            {
                failures.Add("Routine must contain at least one period.");
            }
            else if (declarations.Count > 24)
            {
                failures.Add("Routine must not contain more than 24 periods.");
            }

            var periods = new NpcRoutinePeriod[declarations?.Count ?? 0];
            if (failures.Count == 0)
            {
                for (var index = 0; index < declarations.Count; index++)
                {
                    var declaration = declarations[index];
                    if (declaration.StartHour < 0 || declaration.StartHour > 23)
                    {
                        failures.Add($"Period [{index}] has invalid start hour {declaration.StartHour}; hour must be 0..23.");
                        continue;
                    }

                    if (index > 0 && declaration.StartHour <= declarations[index - 1].StartHour)
                    {
                        failures.Add($"Period [{index}] start hour {declaration.StartHour} is not after {declarations[index - 1].StartHour}.");
                        continue;
                    }

                    if (!Enum.IsDefined(typeof(NpcRoutineIntentKind), declaration.IntentKind))
                    {
                        failures.Add($"Period [{index}] has invalid intent kind '{declaration.IntentKind}'.");
                        continue;
                    }

                    AnchorId? target = null;
                    var requiresAnchor = declaration.IntentKind == NpcRoutineIntentKind.StayAtAnchor ||
                                          declaration.IntentKind == NpcRoutineIntentKind.MoveToAnchor;
                    if (requiresAnchor)
                    {
                        if (string.IsNullOrEmpty(declaration.TargetAnchorId))
                        {
                            failures.Add($"Period [{index}] intent '{declaration.IntentKind}' requires a target anchor.");
                            continue;
                        }

                        if (!AnchorId.TryCreate(declaration.TargetAnchorId, out var anchorId, out var anchorError))
                        {
                            failures.Add($"Period [{index}] target anchor is invalid: {anchorError}");
                            continue;
                        }

                        target = anchorId;
                    }
                    else if (!string.IsNullOrEmpty(declaration.TargetAnchorId))
                    {
                        failures.Add($"Period [{index}] intent '{declaration.IntentKind}' must not define a target anchor.");
                        continue;
                    }

                    periods[index] = new NpcRoutinePeriod(declaration.StartHour, CreateIntent(declaration.IntentKind, target));
                }
            }

            if (failures.Count > 0)
            {
                definition = null;
                errors = failures;
                return false;
            }

            definition = new NpcRoutineDefinition(periods);
            errors = Array.Empty<string>();
            return true;
        }

        public static bool TryCreateMiraRoutine(out NpcRoutineDefinition definition, out IReadOnlyList<string> errors)
        {
            return TryCreate(new[]
            {
                new NpcRoutinePeriodDeclaration(8, NpcRoutineIntentKind.StayAtAnchor, "anchor.farm.field_work"),
                new NpcRoutinePeriodDeclaration(17, NpcRoutineIntentKind.MoveToAnchor, "anchor.farm.house_entrance")
            }, out definition, out errors);
        }

        private static NpcRoutineIntent CreateIntent(NpcRoutineIntentKind kind, AnchorId? target)
        {
            return kind switch
            {
                NpcRoutineIntentKind.StayAtAnchor when target.HasValue => NpcRoutineIntent.StayAtAnchor(target.Value),
                NpcRoutineIntentKind.MoveToAnchor when target.HasValue => NpcRoutineIntent.MoveToAnchor(target.Value),
                NpcRoutineIntentKind.StayInPlace => NpcRoutineIntent.StayInPlace(),
                _ => throw new InvalidOperationException($"Intent kind '{kind}' is incompatible with its target.")
            };
        }
    }

    public sealed class NpcRoutinePeriodDeclaration
    {
        public NpcRoutinePeriodDeclaration(int startHour, NpcRoutineIntentKind intentKind, string targetAnchorId)
        {
            StartHour = startHour;
            IntentKind = intentKind;
            TargetAnchorId = targetAnchorId;
        }

        public int StartHour { get; }
        public NpcRoutineIntentKind IntentKind { get; }
        public string TargetAnchorId { get; }
    }
}


