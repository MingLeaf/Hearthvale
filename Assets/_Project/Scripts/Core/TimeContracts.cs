using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Hearthvale.Core.WorldTime
{
    public enum TimeBoundaryKind
    {
        Minute = 0,
        Hour = 1,
        Day = 2
    }

    public readonly struct TimeBoundary
    {
        public TimeBoundary(TimeBoundaryKind kind, WorldTimeSnapshot snapshot)
        {
            Kind = kind;
            Snapshot = snapshot;
        }

        public TimeBoundaryKind Kind { get; }
        public WorldTimeSnapshot Snapshot { get; }
    }

    public sealed class TimeAdvanceResult
    {
        private static readonly IReadOnlyList<TimeBoundary> EmptyBoundaries =
            new ReadOnlyCollection<TimeBoundary>(Array.Empty<TimeBoundary>());

        public TimeAdvanceResult(WorldTimeSnapshot finalSnapshot, IReadOnlyList<TimeBoundary> boundaries)
        {
            FinalSnapshot = finalSnapshot;
            Boundaries = boundaries ?? throw new ArgumentNullException(nameof(boundaries));
        }

        public WorldTimeSnapshot FinalSnapshot { get; }
        public IReadOnlyList<TimeBoundary> Boundaries { get; }

        public static TimeAdvanceResult NoChange(WorldTimeSnapshot snapshot)
        {
            return new TimeAdvanceResult(snapshot, EmptyBoundaries);
        }
    }

    public readonly struct GameMinuteChanged
    {
        public GameMinuteChanged(WorldTimeSnapshot snapshot) => Snapshot = snapshot;
        public WorldTimeSnapshot Snapshot { get; }
    }

    public readonly struct GameHourChanged
    {
        public GameHourChanged(WorldTimeSnapshot snapshot) => Snapshot = snapshot;
        public WorldTimeSnapshot Snapshot { get; }
    }

    public readonly struct GameDayChanged
    {
        public GameDayChanged(WorldTimeSnapshot snapshot) => Snapshot = snapshot;
        public WorldTimeSnapshot Snapshot { get; }
    }

    public readonly struct WorldTimeControlChanged
    {
        public WorldTimeControlChanged(WorldTimeSnapshot snapshot) => Snapshot = snapshot;
        public WorldTimeSnapshot Snapshot { get; }
    }

    public sealed class TimePublicationException : AggregateException
    {
        public TimePublicationException(IEnumerable<Exception> innerExceptions)
            : base("One or more world-time events failed to publish. The authoritative clock remains committed.", innerExceptions)
        {
        }
    }
}
