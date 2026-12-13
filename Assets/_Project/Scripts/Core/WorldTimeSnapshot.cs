using System;

namespace Hearthvale.Core.WorldTime
{
    public static class WorldTimeConstants
    {
        public const double SecondsPerMinute = 60d;
        public const double SecondsPerHour = 3600d;
        public const double SecondsPerDay = 86400d;
        public const int MinDay = 1;
        public const int MaxDay = 1_000_000;
        public const double MaxAdvanceGameSeconds = 7d * SecondsPerDay;
        public const double MaxExclusiveTotalGameSeconds = MaxDay * SecondsPerDay;
    }

    public enum WorldTimeScale
    {
        One = 1,
        Two = 2,
        Four = 4,
        Ten = 10
    }

    public readonly struct WorldTimeSnapshot : IEquatable<WorldTimeSnapshot>
    {
        private WorldTimeSnapshot(
            double totalGameSeconds,
            int day,
            int hour,
            int minute,
            int second,
            double fractionalSecond,
            bool isPaused,
            WorldTimeScale timeScale)
        {
            TotalGameSeconds = totalGameSeconds;
            Day = day;
            Hour = hour;
            Minute = minute;
            Second = second;
            FractionalSecond = fractionalSecond;
            IsPaused = isPaused;
            TimeScale = timeScale;
        }

        public double TotalGameSeconds { get; }
        public int Day { get; }
        public int Hour { get; }
        public int Minute { get; }
        public int Second { get; }
        public double FractionalSecond { get; }
        public bool IsPaused { get; }
        public WorldTimeScale TimeScale { get; }
        public int ScaleMultiplier => (int)TimeScale;
        public long TotalWholeMinutes => (long)Math.Floor(TotalGameSeconds / WorldTimeConstants.SecondsPerMinute);

        public static WorldTimeSnapshot FromTotalGameSeconds(
            double totalGameSeconds,
            bool isPaused,
            WorldTimeScale timeScale)
        {
            if (double.IsNaN(totalGameSeconds) || double.IsInfinity(totalGameSeconds) || totalGameSeconds < 0d ||
                totalGameSeconds >= WorldTimeConstants.MaxExclusiveTotalGameSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(totalGameSeconds), totalGameSeconds,
                    "Total game seconds must be finite and within the supported day range.");
            }

            ValidateScale(timeScale);
            var wholeDays = Math.Floor(totalGameSeconds / WorldTimeConstants.SecondsPerDay);
            var day = (int)wholeDays + WorldTimeConstants.MinDay;
            var secondsIntoDay = totalGameSeconds - wholeDays * WorldTimeConstants.SecondsPerDay;
            var hour = (int)Math.Floor(secondsIntoDay / WorldTimeConstants.SecondsPerHour);
            secondsIntoDay -= hour * WorldTimeConstants.SecondsPerHour;
            var minute = (int)Math.Floor(secondsIntoDay / WorldTimeConstants.SecondsPerMinute);
            secondsIntoDay -= minute * WorldTimeConstants.SecondsPerMinute;
            var second = (int)Math.Floor(secondsIntoDay);
            if (second >= 60)
            {
                second = 59;
            }

            var fractionalSecond = secondsIntoDay - second;
            return new WorldTimeSnapshot(
                totalGameSeconds,
                day,
                hour,
                minute,
                second,
                fractionalSecond,
                isPaused,
                timeScale);
        }

        public static WorldTimeSnapshot FromBoundaryMinute(
            long wholeMinuteIndex,
            bool isPaused,
            WorldTimeScale timeScale)
        {
            if (wholeMinuteIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(wholeMinuteIndex));
            }

            return FromTotalGameSeconds(
                wholeMinuteIndex * WorldTimeConstants.SecondsPerMinute,
                isPaused,
                timeScale);
        }

        public static void ValidateScale(WorldTimeScale timeScale)
        {
            if (timeScale != WorldTimeScale.One && timeScale != WorldTimeScale.Two &&
                timeScale != WorldTimeScale.Four && timeScale != WorldTimeScale.Ten)
            {
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale, "Only 1x, 2x, 4x and 10x are supported.");
            }
        }

        public bool Equals(WorldTimeSnapshot other)
        {
            return TotalGameSeconds.Equals(other.TotalGameSeconds) &&
                   Day == other.Day &&
                   Hour == other.Hour &&
                   Minute == other.Minute &&
                   Second == other.Second &&
                   FractionalSecond.Equals(other.FractionalSecond) &&
                   IsPaused == other.IsPaused &&
                   TimeScale == other.TimeScale;
        }

        public override bool Equals(object obj) => obj is WorldTimeSnapshot other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = TotalGameSeconds.GetHashCode();
                hash = (hash * 397) ^ Day;
                hash = (hash * 397) ^ Hour;
                hash = (hash * 397) ^ Minute;
                hash = (hash * 397) ^ Second;
                hash = (hash * 397) ^ FractionalSecond.GetHashCode();
                hash = (hash * 397) ^ IsPaused.GetHashCode();
                hash = (hash * 397) ^ (int)TimeScale;
                return hash;
            }
        }

        public static bool operator ==(WorldTimeSnapshot left, WorldTimeSnapshot right) => left.Equals(right);
        public static bool operator !=(WorldTimeSnapshot left, WorldTimeSnapshot right) => !left.Equals(right);
    }
}
