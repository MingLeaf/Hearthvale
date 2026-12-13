using System;
using System.Collections.Generic;

namespace Hearthvale.Core.WorldTime
{
    public sealed class WorldClock
    {
        private readonly double _gameSecondsPerRealSecond;
        private readonly double _maxAdvanceGameSeconds;
        private double _totalGameSeconds;
        private double _kahanCompensation;
        private bool _isPaused;
        private WorldTimeScale _timeScale;

        public WorldClock(double initialTotalGameSeconds, double gameSecondsPerRealSecond,
            WorldTimeScale timeScale = WorldTimeScale.One, bool isPaused = false)
            : this(initialTotalGameSeconds, gameSecondsPerRealSecond, WorldTimeConstants.MaxAdvanceGameSeconds,
                timeScale, isPaused)
        {
        }

        public WorldClock(double initialTotalGameSeconds, double gameSecondsPerRealSecond,
            double maxAdvanceGameSeconds, WorldTimeScale timeScale = WorldTimeScale.One, bool isPaused = false)
        {
            if (double.IsNaN(initialTotalGameSeconds) || double.IsInfinity(initialTotalGameSeconds) ||
                initialTotalGameSeconds < 0d || initialTotalGameSeconds >= WorldTimeConstants.MaxExclusiveTotalGameSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(initialTotalGameSeconds));
            }

            if (double.IsNaN(gameSecondsPerRealSecond) || double.IsInfinity(gameSecondsPerRealSecond) ||
                gameSecondsPerRealSecond <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(gameSecondsPerRealSecond));
            }

            if (double.IsNaN(maxAdvanceGameSeconds) || double.IsInfinity(maxAdvanceGameSeconds) ||
                maxAdvanceGameSeconds <= 0d || maxAdvanceGameSeconds > WorldTimeConstants.MaxAdvanceGameSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAdvanceGameSeconds));
            }

            WorldTimeSnapshot.ValidateScale(timeScale);
            _totalGameSeconds = initialTotalGameSeconds;
            _gameSecondsPerRealSecond = gameSecondsPerRealSecond;
            _maxAdvanceGameSeconds = maxAdvanceGameSeconds;
            _timeScale = timeScale;
            _isPaused = isPaused;
        }

        public WorldTimeSnapshot CurrentSnapshot =>
            WorldTimeSnapshot.FromTotalGameSeconds(_totalGameSeconds, _isPaused, _timeScale);

        public TimeAdvanceResult Advance(double realDeltaSeconds)
        {
            ValidateRealDelta(realDeltaSeconds);

            var scaleMultiplier = (int)_timeScale;
            var gameDeltaSeconds = realDeltaSeconds * _gameSecondsPerRealSecond * scaleMultiplier;
            if (double.IsNaN(gameDeltaSeconds) || double.IsInfinity(gameDeltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), realDeltaSeconds,
                    "The scaled game-time delta overflowed the supported numeric range.");
            }

            if (gameDeltaSeconds > _maxAdvanceGameSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), realDeltaSeconds,
                    "A single advance exceeds the configured game-day limit.");
            }

            if (_isPaused)
            {
                return TimeAdvanceResult.NoChange(CurrentSnapshot);
            }

            var compensatedDelta = gameDeltaSeconds - _kahanCompensation;
            var candidateTotal = _totalGameSeconds + compensatedDelta;
            if (double.IsNaN(candidateTotal) || double.IsInfinity(candidateTotal) ||
                candidateTotal < 0d || candidateTotal >= WorldTimeConstants.MaxExclusiveTotalGameSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), realDeltaSeconds,
                    "The requested advance would exceed the supported date range.");
            }

            var candidateCompensation = (candidateTotal - _totalGameSeconds) - compensatedDelta;
            var boundaries = BuildBoundaries(_totalGameSeconds, candidateTotal, _isPaused, _timeScale);
            _totalGameSeconds = candidateTotal;
            _kahanCompensation = candidateCompensation;
            return new TimeAdvanceResult(CurrentSnapshot, boundaries);
        }

        internal bool SetPaused(bool isPaused)
        {
            if (_isPaused == isPaused)
            {
                return false;
            }

            _isPaused = isPaused;
            return true;
        }

        internal bool SetTimeScale(WorldTimeScale timeScale)
        {
            WorldTimeSnapshot.ValidateScale(timeScale);
            if (_timeScale == timeScale)
            {
                return false;
            }

            _timeScale = timeScale;
            return true;
        }

        private static void ValidateRealDelta(double realDeltaSeconds)
        {
            if (double.IsNaN(realDeltaSeconds) || double.IsInfinity(realDeltaSeconds) || realDeltaSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), realDeltaSeconds,
                    "Real-time delta must be finite and non-negative.");
            }
        }

        private static IReadOnlyList<TimeBoundary> BuildBoundaries(double previousTotal, double nextTotal, bool isPaused, WorldTimeScale timeScale)
        {
            var lastProcessedMinute = (long)Math.Floor(previousTotal / WorldTimeConstants.SecondsPerMinute);
            var nextMinute = (long)Math.Floor(nextTotal / WorldTimeConstants.SecondsPerMinute);
            if (nextMinute <= lastProcessedMinute)
            {
                return Array.Empty<TimeBoundary>();
            }

            var boundaries = new List<TimeBoundary>((int)Math.Min(nextMinute - lastProcessedMinute, 10080) * 2);
            for (var minuteIndex = lastProcessedMinute + 1; minuteIndex <= nextMinute; minuteIndex++)
            {
                var snapshot = WorldTimeSnapshot.FromBoundaryMinute(minuteIndex, isPaused, timeScale);
                boundaries.Add(new TimeBoundary(TimeBoundaryKind.Minute, snapshot));
                if (minuteIndex % 60 == 0)
                {
                    boundaries.Add(new TimeBoundary(TimeBoundaryKind.Hour, snapshot));
                }

                if (minuteIndex % 1440 == 0)
                {
                    boundaries.Add(new TimeBoundary(TimeBoundaryKind.Day, snapshot));
                }
            }

            return boundaries;
        }
    }
}


