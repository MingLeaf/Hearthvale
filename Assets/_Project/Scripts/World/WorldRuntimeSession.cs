using System;
using Hearthvale.Core.Events;
using Hearthvale.Core.WorldTime;
using UnityEngine;

namespace Hearthvale.World
{
    public sealed class WorldRuntimeSession : IDisposable
    {
        private readonly WorldTimeConfig _config;
        private readonly TypedEventBus _eventBus;
        private readonly WorldTimeController _controller;
        private readonly double _calendarSecondsPerSimulationSecond;
        private bool _disposed;
        private double _lastSimulationDeltaSeconds;
        private long _simulationFrameIndex;

        internal WorldRuntimeSession(WorldTimeConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            if (!config.TryValidate(out var fieldName, out var message))
            {
                throw new ArgumentException($"Invalid world time config field '{fieldName}': {message}", nameof(config));
            }

            _eventBus = new TypedEventBus(new UnityEventErrorReporter());
            _calendarSecondsPerSimulationSecond = config.GameSecondsPerRealSecond;
            var clock = new WorldClock(
                config.InitialTotalGameSeconds,
                _calendarSecondsPerSimulationSecond,
                config.MaxAdvanceGameSeconds,
                config.InitialTimeScale,
                false);
            _controller = new WorldTimeController(clock, _eventBus);
        }

        public bool IsDisposed => _disposed;
        public double LastSimulationDeltaSeconds => _lastSimulationDeltaSeconds;
        public long SimulationFrameIndex => _simulationFrameIndex;
        public WorldTimeConfig Config => _config;
        public WorldTimeSnapshot CurrentSnapshot =>
            _disposed ? throw new ObjectDisposedException(nameof(WorldRuntimeSession)) : _controller.CurrentSnapshot;
        public bool IsPaused => CurrentSnapshot.IsPaused;
        public WorldTimeScale TimeScale => CurrentSnapshot.TimeScale;

        public IEventSubscription Subscribe<TEvent>(Action<TEvent> handler)
        {
            EnsureActive();
            return _controller.Subscribe(handler);
        }

        public bool SetPaused(bool isPaused)
        {
            EnsureActive();
            return _controller.SetPaused(isPaused);
        }

        public bool SetTimeScale(WorldTimeScale timeScale)
        {
            EnsureActive();
            if (!_config.IsTimeScaleAllowed(timeScale))
            {
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale,
                    "The requested time scale is not allowed by WorldTimeConfig.");
            }

            return _controller.SetTimeScale(timeScale);
        }

        internal void Advance(double realDeltaSeconds)
        {
            EnsureActive();
            var before = CurrentSnapshot.TotalGameSeconds;
            try
            {
                _controller.Advance(realDeltaSeconds);
            }
            finally
            {
                // Calendar compression is separate from the selected gameplay multiplier.
                _lastSimulationDeltaSeconds = (CurrentSnapshot.TotalGameSeconds - before)
                    / _calendarSecondsPerSimulationSecond;
                _simulationFrameIndex++;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _eventBus.Dispose();
        }

        private void EnsureActive()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(WorldRuntimeSession));
            }
        }
    }

    public sealed class UnityEventErrorReporter : IEventErrorReporter
    {
        public void Report(Type eventType, Exception exception)
        {
            if (eventType == null)
            {
                throw new ArgumentNullException(nameof(eventType));
            }

            if (exception == null)
            {
                throw new ArgumentNullException(nameof(exception));
            }

            Debug.LogError(
                $"[WorldEvent] Event '{eventType.Name}' failed: {exception.GetType().Name}: {exception.Message}",
                null);
        }
    }
}
