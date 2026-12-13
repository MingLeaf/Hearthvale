using System;
using System.Collections.Generic;
using Hearthvale.Core.Events;

namespace Hearthvale.Core.WorldTime
{
    public sealed class WorldTimeController
    {
        private readonly WorldClock _clock;
        private readonly TypedEventBus _eventBus;
        private bool _isAdvancingOrPublishing;

        public WorldTimeController(WorldClock clock, TypedEventBus eventBus)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        public WorldTimeSnapshot CurrentSnapshot => _clock.CurrentSnapshot;

        public IEventSubscription Subscribe<TEvent>(Action<TEvent> handler)
        {
            return _eventBus.Subscribe(handler);
        }

        public void Advance(double realDeltaSeconds)
        {
            if (_isAdvancingOrPublishing)
            {
                throw new InvalidOperationException(
                    "World time cannot be advanced or mutated while an advance is publishing boundaries.");
            }

            _isAdvancingOrPublishing = true;
            var failures = new List<Exception>();
            try
            {
                var result = _clock.Advance(realDeltaSeconds);
                foreach (var boundary in result.Boundaries)
                {
                    PublishBoundary(boundary, failures);
                }

                if (failures.Count > 0)
                {
                    throw new TimePublicationException(failures);
                }
            }
            finally
            {
                _isAdvancingOrPublishing = false;
            }
        }

        public bool SetPaused(bool isPaused)
        {
            if (_isAdvancingOrPublishing)
            {
                throw new InvalidOperationException(
                    "World time pause state cannot change while an advance is publishing boundaries.");
            }

            _isAdvancingOrPublishing = true;
            try
            {
                if (!_clock.SetPaused(isPaused))
                {
                    return false;
                }

                PublishControlChange();
                return true;
            }
            finally
            {
                _isAdvancingOrPublishing = false;
            }
        }

        public bool SetTimeScale(WorldTimeScale timeScale)
        {
            if (_isAdvancingOrPublishing)
            {
                throw new InvalidOperationException(
                    "World time scale cannot change while an advance is publishing boundaries.");
            }

            _isAdvancingOrPublishing = true;
            try
            {
                if (!_clock.SetTimeScale(timeScale))
                {
                    return false;
                }

                PublishControlChange();
                return true;
            }
            finally
            {
                _isAdvancingOrPublishing = false;
            }
        }

        private void PublishBoundary(TimeBoundary boundary, List<Exception> failures)
        {
            try
            {
                switch (boundary.Kind)
                {
                    case TimeBoundaryKind.Minute:
                        _eventBus.Publish(new GameMinuteChanged(boundary.Snapshot));
                        break;
                    case TimeBoundaryKind.Hour:
                        _eventBus.Publish(new GameHourChanged(boundary.Snapshot));
                        break;
                    case TimeBoundaryKind.Day:
                        _eventBus.Publish(new GameDayChanged(boundary.Snapshot));
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(boundary), boundary.Kind, "Unknown boundary kind.");
                }
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        private void PublishControlChange()
        {
            try
            {
                _eventBus.Publish(new WorldTimeControlChanged(CurrentSnapshot));
            }
            catch (Exception exception)
            {
                throw new TimePublicationException(new[] { exception });
            }
        }
    }
}
