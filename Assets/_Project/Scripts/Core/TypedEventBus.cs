using System;
using System.Collections.Generic;

namespace Hearthvale.Core.Events
{
    public interface IEventErrorReporter
    {
        void Report(Type eventType, Exception exception);
    }

    public interface IEventSubscription : IDisposable
    {
    }

    public sealed class TypedEventBus : IDisposable
    {
        private sealed class SubscriptionEntry
        {
            public SubscriptionEntry(Type eventType, Delegate handler)
            {
                EventType = eventType;
                Handler = handler;
            }

            public Type EventType { get; }
            public Delegate Handler { get; }
            public bool IsActive { get; set; } = true;
        }

        private sealed class Subscription : IEventSubscription
        {
            private TypedEventBus _owner;
            private SubscriptionEntry _entry;
            private int _disposed;

            public Subscription(TypedEventBus owner, SubscriptionEntry entry)
            {
                _owner = owner;
                _entry = entry;
            }

            public void Dispose()
            {
                if (System.Threading.Interlocked.Exchange(ref _disposed, 1) != 0)
                {
                    return;
                }

                var owner = _owner;
                var entry = _entry;
                _owner = null;
                _entry = null;
                owner?.CancelSubscription(entry);
            }
        }

        private readonly Dictionary<Type, List<SubscriptionEntry>> _subscriptions =
            new Dictionary<Type, List<SubscriptionEntry>>();
        private readonly IEventErrorReporter _errorReporter;
        private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;
        private bool _disposed;

        public TypedEventBus(IEventErrorReporter errorReporter = null)
        {
            _errorReporter = errorReporter;
        }

        public bool IsDisposed => _disposed;

        public IEventSubscription Subscribe<TEvent>(Action<TEvent> handler)
        {
            EnsureOwnerThread();
            EnsureNotDisposed();
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var eventType = typeof(TEvent);
            if (!_subscriptions.TryGetValue(eventType, out var entries))
            {
                entries = new List<SubscriptionEntry>();
                _subscriptions.Add(eventType, entries);
            }

            if (entries.Exists(entry => entry.IsActive && entry.Handler.Equals(handler)))
            {
                throw new InvalidOperationException($"Duplicate subscription for event {eventType.Name} is not allowed.");
            }

            var subscriptionEntry = new SubscriptionEntry(eventType, handler);
            entries.Add(subscriptionEntry);
            return new Subscription(this, subscriptionEntry);
        }

        public void Publish<TEvent>(TEvent eventData)
        {
            EnsureOwnerThread();
            EnsureNotDisposed();

            if (!_subscriptions.TryGetValue(typeof(TEvent), out var entries))
            {
                return;
            }

            var snapshot = entries.FindAll(entry => entry.IsActive).ToArray();
            List<Exception> failures = null;
            foreach (var entry in snapshot)
            {
                try
                {
                    ((Action<TEvent>)entry.Handler)(eventData);
                }
                catch (Exception exception)
                {
                    failures ??= new List<Exception>();
                    failures.Add(exception);
                    ReportFailure(typeof(TEvent), exception, failures);
                }
            }

            if (failures != null)
            {
                throw new AggregateException(
                    $"Event publication failed for {typeof(TEvent).Name}; all listeners were attempted.",
                    failures);
            }
        }

        public void Dispose()
        {
            EnsureOwnerThread();
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var entries in _subscriptions.Values)
            {
                foreach (var entry in entries)
                {
                    entry.IsActive = false;
                }
            }

            _subscriptions.Clear();
        }

        private void CancelSubscription(SubscriptionEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            EnsureOwnerThread();
            if (_disposed || !entry.IsActive)
            {
                return;
            }

            entry.IsActive = false;
            if (_subscriptions.TryGetValue(entry.EventType, out var entries))
            {
                entries.Remove(entry);
            }
        }

        private void ReportFailure(Type eventType, Exception listenerFailure, List<Exception> failures)
        {
            if (_errorReporter == null)
            {
                return;
            }

            try
            {
                _errorReporter.Report(eventType, listenerFailure);
            }
            catch (Exception reporterFailure)
            {
                failures.Add(new InvalidOperationException(
                    $"IEventErrorReporter failed while reporting {eventType.Name}.", reporterFailure));
            }
        }

        private void EnsureOwnerThread()
        {
            if (Environment.CurrentManagedThreadId != _ownerThreadId)
            {
                throw new InvalidOperationException(
                    "TypedEventBus may only be used from its owner managed thread.");
            }
        }

        private void EnsureNotDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TypedEventBus));
            }
        }
    }
}
