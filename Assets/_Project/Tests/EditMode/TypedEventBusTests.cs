using System;
using System.Collections.Generic;
using System.Threading;
using Hearthvale.Core.Events;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class TypedEventBusTests
    {
        private readonly struct AlphaEvent { }
        private readonly struct BetaEvent { }

        [Test]
        public void RoutesConcreteTypesAndKeepsInstancesIsolated()
        {
            var first = new TypedEventBus();
            var second = new TypedEventBus();
            var alpha = 0;
            var beta = 0;
            var isolated = 0;
            using var alphaSubscription = first.Subscribe<AlphaEvent>(_ => alpha++);
            using var betaSubscription = first.Subscribe<BetaEvent>(_ => beta++);
            using var isolatedSubscription = second.Subscribe<AlphaEvent>(_ => isolated++);

            first.Publish(new AlphaEvent());

            Assert.That(alpha, Is.EqualTo(1));
            Assert.That(beta, Is.Zero);
            Assert.That(isolated, Is.Zero);
        }

        [Test]
        public void DuplicateDelegateIsRejectedAndOriginalRemainsOnce()
        {
            var bus = new TypedEventBus();
            var calls = 0;
            Action<AlphaEvent> handler = _ => calls++;
            using var original = bus.Subscribe(handler);

            Assert.Throws<InvalidOperationException>(() => bus.Subscribe(handler));
            bus.Publish(new AlphaEvent());

            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void NonOwnerThreadOperationsAreRejected()
        {
            var bus = new TypedEventBus();
            var calls = 0;
            var subscription = bus.Subscribe<AlphaEvent>(_ => calls++);
            Exception captured = null;

            var thread = new Thread(() =>
            {
                try
                {
                    bus.Publish(new AlphaEvent());
                }
                catch (Exception exception)
                {
                    captured = exception;
                }
            });
            thread.Start();
            thread.Join();

            Assert.That(captured, Is.TypeOf<InvalidOperationException>());
            Assert.That(calls, Is.Zero);

            captured = null;
            thread = new Thread(() =>
            {
                try
                {
                    subscription.Dispose();
                }
                catch (Exception exception)
                {
                    captured = exception;
                }
            });
            thread.Start();
            thread.Join();
            Assert.That(captured, Is.TypeOf<InvalidOperationException>());
            subscription.Dispose();
        }

        [Test]
        public void AddAndCancelDuringPublicationAffectOnlyLaterPublications()
        {
            var bus = new TypedEventBus();
            var order = new List<string>();
            var added = false;
            IDisposable cancelable = null;
            bus.Subscribe<AlphaEvent>(_ =>
            {
                order.Add("A");
                cancelable.Dispose();
                if (!added)
                {
                    added = true;
                    bus.Subscribe<AlphaEvent>(_ => order.Add("C"));
                }
            });
            cancelable = bus.Subscribe<AlphaEvent>(_ => order.Add("B"));

            bus.Publish(new AlphaEvent());
            bus.Publish(new AlphaEvent());

            Assert.That(order, Is.EqualTo(new[] { "A", "B", "A", "C" }));
        }

        [Test]
        public void NestedPublishIsSynchronousDepthFirst()
        {
            var bus = new TypedEventBus();
            var order = new List<string>();
            bus.Subscribe<AlphaEvent>(_ =>
            {
                order.Add("A1");
                bus.Publish(new BetaEvent());
                order.Add("A2");
            });
            bus.Subscribe<BetaEvent>(_ =>
            {
                order.Add("B1");
                order.Add("B2");
            });

            bus.Publish(new AlphaEvent());

            Assert.That(order, Is.EqualTo(new[] { "A1", "B1", "B2", "A2" }));
        }

        [Test]
        public void ListenerAndReporterFailuresAreVisibleAndDoNotBlockRemainingListeners()
        {
            var reporter = new RecordingReporter { ThrowOnReport = true };
            var bus = new TypedEventBus(reporter);
            var remaining = 0;
            bus.Subscribe<AlphaEvent>(_ => throw new InvalidOperationException("listener"));
            bus.Subscribe<AlphaEvent>(_ => remaining++);

            var exception = Assert.Throws<AggregateException>(() => bus.Publish(new AlphaEvent()));

            Assert.That(remaining, Is.EqualTo(1));
            Assert.That(exception.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(exception.InnerExceptions[0].Message, Is.EqualTo("listener"));
            Assert.That(exception.InnerExceptions[1], Is.TypeOf<InvalidOperationException>());
            Assert.That(exception.InnerExceptions[1].InnerException, Is.Not.Null);

        }

        [Test]
        public void DisposeDuringPublishFinishesSnapshotThenRejectsLaterOperations()
        {
            var bus = new TypedEventBus();
            var order = new List<string>();
            bus.Subscribe<AlphaEvent>(_ =>
            {
                order.Add("A");
                bus.Dispose();
            });
            bus.Subscribe<AlphaEvent>(_ => order.Add("B"));

            bus.Publish(new AlphaEvent());

            Assert.That(order, Is.EqualTo(new[] { "A", "B" }));
            Assert.That(bus.IsDisposed, Is.True);
            Assert.Throws<ObjectDisposedException>(() => bus.Publish(new AlphaEvent()));
            Assert.Throws<ObjectDisposedException>(() => bus.Subscribe<AlphaEvent>(_ => { }));
            Assert.DoesNotThrow(() => bus.Dispose());
        }

        [Test]
        public void SubscriptionDisposalIsIdempotentAndReleasesEntry()
        {
            var bus = new TypedEventBus();
            var calls = 0;
            var subscription = bus.Subscribe<AlphaEvent>(_ => calls++);
            subscription.Dispose();
            subscription.Dispose();
            bus.Publish(new AlphaEvent());
            Assert.That(calls, Is.Zero);
        }

        private sealed class RecordingReporter : IEventErrorReporter
        {
            public bool ThrowOnReport { get; set; }
            public List<Exception> Reported { get; } = new List<Exception>();

            public void Report(Type eventType, Exception exception)
            {
                Reported.Add(exception);
                if (ThrowOnReport)
                {
                    throw new InvalidOperationException("reporter failed");
                }
            }
        }
    }
}

