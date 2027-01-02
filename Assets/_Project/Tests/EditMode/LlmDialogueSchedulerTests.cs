using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class LlmDialogueSchedulerTests
    {
        private static readonly LLMNpcProfile Mira = new LLMNpcProfile("米拉", "农夫");

        [Test]
        public void SchedulerEnforcesConcurrencyQueueCapacityAndFifo()
        {
            var provider = new GatedProvider(10);
            var delay = new ManualDelay();
            var options = CreateOptions(timeoutSeconds: 60);
            var scheduler = new LLMDialogueScheduler(provider, options, delay);
            try
            {
                var statuses = new List<DialogueSubmitStatus>();
                for (var index = 1; index <= 10; index++)
                {
                    statuses.Add(scheduler.TrySubmit(CreateRequest(index)));
                }

                var eleventh = scheduler.TrySubmit(CreateRequest(11));
                Assert.That(statuses, Has.All.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(eleventh, Is.EqualTo(DialogueSubmitStatus.QueueFull));
                Assert.That(WaitUntil(() => provider.StartedCount == 2), Is.True);
                Assert.That(provider.MaxActive, Is.EqualTo(2));
                Assert.That(scheduler.RunningCount, Is.EqualTo(2));
                Assert.That(scheduler.QueuedCount, Is.EqualTo(8));
                Assert.That(provider.StartedOrder.ToArray(), Is.EqualTo(new[] { 1, 2 }));

                provider.ReleaseGate(1);
                Assert.That(WaitUntil(() => provider.StartedCount == 3), Is.True);
                Assert.That(provider.StartedOrder.ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));
            }
            finally
            {
                scheduler.Dispose();
            }
        }

        [Test]
        public void SchedulerTimeoutWinsOnceAndLateProviderExitCannotBeDeliveredAgain()
        {
            var provider = new GatedProvider(1);
            var delay = new ManualDelay();
            var scheduler = new LLMDialogueScheduler(provider, CreateOptions(timeoutSeconds: 5), delay);
            try
            {
                Assert.That(scheduler.TrySubmit(CreateRequest(1)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => provider.StartedCount == 1), Is.True);
                Assert.That(WaitUntil(() => delay.RegisteredCount >= 1), Is.True);

                delay.FireAll();

                Assert.That(WaitForCompletion(scheduler, out var completion), Is.True);
                Assert.That(completion.FailureKind, Is.EqualTo(DialogueFailureKind.Timeout));
                Assert.That(completion.AttemptCount, Is.EqualTo(1));
                Assert.That(WaitUntil(() => provider.ExitedCount == 1), Is.True);
                Thread.Sleep(20);
                Assert.That(scheduler.TryTakeCompletion(out _), Is.False);
            }
            finally
            {
                scheduler.Dispose();
            }
        }

        [Test]
        public void QueuedRequestTimeoutDoesNotWaitForAConcurrencySlot()
        {
            var provider = new GatedProvider(2);
            var delay = new ManualDelay();
            int elapsed = 0;
            var scheduler = new LLMDialogueScheduler(provider, CreateOptions(timeoutSeconds: 5), delay,
                now: () => TimeSpan.FromSeconds(Volatile.Read(ref elapsed)));
            try
            {
                Assert.That(scheduler.TrySubmit(CreateRequest(1)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(scheduler.TrySubmit(CreateRequest(2)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(scheduler.TrySubmit(CreateRequest(3)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => provider.StartedCount == 2), Is.True);
                Assert.That(WaitUntil(() => delay.RegisteredCount == 3), Is.True);

                // Publish a single deadline before signalling individual task continuations.
                Assert.That(scheduler.QueuedCount, Is.EqualTo(1));
                Volatile.Write(ref elapsed, 5);
                delay.FireAll();

                // All three requests time out together. Request 3 was queued when the timeout fired,
                // so its single terminal completion must be Timeout; requests 1 and 2 also settle as
                // Timeout (their provider tasks were still gated). Completion order is an
                // implementation detail, so assert on the settled set rather than a sequence.
                var completions = DrainAllUntil(scheduler, count => count == 3);
                Assert.That(completions.Count, Is.EqualTo(3));
                var queued = completions.Single(item => item.Request.RequestId == 3);
                Assert.That(queued.FailureKind, Is.EqualTo(DialogueFailureKind.Timeout));
                Assert.That(queued.Succeeded, Is.False);
                Assert.That(queued.AttemptCount, Is.Zero);
                Assert.That(provider.StartedCount, Is.EqualTo(2));
                Assert.That(completions.Count(item => item.Request.RequestId == 3), Is.EqualTo(1));
                var running = completions.Where(item => item.Request.RequestId != 3).ToArray();
                Assert.That(running.Length, Is.EqualTo(2));
                Assert.That(running.All(item => item.Succeeded == false && item.FailureKind != DialogueFailureKind.None), Is.True);
                Assert.That(running.All(item => item.FailureKind == DialogueFailureKind.Timeout || item.FailureKind == DialogueFailureKind.Cancelled), Is.True);
            }
            finally
            {
                scheduler.Dispose();
            }
        }

        [Test]
        public void CancelQueuedAndRunningRequestsSettleOnceAndHonorTokens()
        {
            var provider = new GatedProvider(2);
            var delay = new ManualDelay();
            var scheduler = new LLMDialogueScheduler(provider, CreateOptions(timeoutSeconds: 60), delay);
            try
            {
                Assert.That(scheduler.TrySubmit(CreateRequest(1)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(scheduler.TrySubmit(CreateRequest(2)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(scheduler.TrySubmit(CreateRequest(3)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => provider.StartedCount == 2), Is.True);

                Assert.That(scheduler.Cancel(3), Is.True);
                Assert.That(WaitForCompletion(scheduler, out var queuedCancel), Is.True);
                Assert.That(queuedCancel.Request.RequestId, Is.EqualTo(3));
                Assert.That(queuedCancel.FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
                Assert.That(queuedCancel.AttemptCount, Is.EqualTo(0));

                Assert.That(scheduler.Cancel(1), Is.True);
                Assert.That(WaitUntil(() => provider.CanceledCount >= 1 && provider.ExitedCount >= 1), Is.True);
                Assert.That(WaitForCompletion(scheduler, out var runningCancel), Is.True);
                Assert.That(runningCancel.Request.RequestId, Is.EqualTo(1));
                Assert.That(runningCancel.FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
                Assert.That(provider.StartedOrder.Contains(3), Is.False);

                provider.ReleaseGate(2);
                Assert.That(WaitUntil(() => provider.ExitedCount >= 2), Is.True);
                Assert.That(WaitForCompletion(scheduler, out var stillRunningSuccess), Is.True);
                Assert.That(stillRunningSuccess.Request.RequestId, Is.EqualTo(2));
                Assert.That(stillRunningSuccess.Succeeded, Is.True);
                Assert.That(provider.StartedOrder.Contains(3), Is.False);
                Thread.Sleep(20);
                Assert.That(scheduler.TryTakeCompletion(out _), Is.False);
            }
            finally
            {
                scheduler.Dispose();
            }
        }

        [Test]
        public void DisposeSuppressesLateDeliveryAndIsIdempotent()
        {
            var provider = new IgnoreCancellationProvider();
            var scheduler = new LLMDialogueScheduler(provider, CreateOptions(timeoutSeconds: 60), new ManualDelay());
            Assert.That(scheduler.TrySubmit(CreateRequest(1)), Is.EqualTo(DialogueSubmitStatus.Accepted));
            Assert.That(WaitUntil(() => provider.Entered), Is.True);

            scheduler.Dispose();
            scheduler.Dispose();
            provider.Release();

            Assert.That(WaitUntil(() => provider.Exited), Is.True);
            Thread.Sleep(20);
            Assert.That(scheduler.TryTakeCompletion(out _), Is.False);
            Assert.That(scheduler.TrySubmit(CreateRequest(2)), Is.EqualTo(DialogueSubmitStatus.Disposed));
        }

        [Test]
        public void SchedulerRejectsOwnerOnlyCallsFromBackgroundThread()
        {
            var scheduler = new LLMDialogueScheduler(new MockLLMProvider(), CreateOptions(timeoutSeconds: 60), new ManualDelay());
            try
            {
                var thrown = false;
                Task.Run(() =>
                {
                    try
                    {
                        scheduler.TryTakeCompletion(out _);
                    }
                    catch (InvalidOperationException)
                    {
                        thrown = true;
                    }
                }).GetAwaiter().GetResult();
                Assert.That(thrown, Is.True);
            }
            finally
            {
                scheduler.Dispose();
            }
        }

        [Test]
        public void InvalidOutputGetsOneRepairButProviderFailuresDoNotRetry()
        {
            var valid = "{\"text\":\"修复后的回复\",\"intent\":\"continue\"}";
            var invalid = "not json";
            var repairProvider = new MockLLMProvider(new[]
            {
                MockLLMProviderStep.Raw(invalid),
                MockLLMProviderStep.Raw(valid)
            });
            var repairScheduler = new LLMDialogueScheduler(repairProvider, CreateOptions(timeoutSeconds: 60), new ManualDelay());
            try
            {
                Assert.That(repairScheduler.TrySubmit(CreateRequest(1)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitForCompletion(repairScheduler, out var repaired), Is.True);
                Assert.That(repaired.Succeeded, Is.True);
                Assert.That(repaired.AttemptCount, Is.EqualTo(2));
                Assert.That(repaired.Response.Text, Is.EqualTo("修复后的回复"));
                Assert.That(repairProvider.CallCount, Is.EqualTo(2));
            }
            finally
            {
                repairScheduler.Dispose();
            }

            var invalidProvider = new MockLLMProvider(new[]
            {
                MockLLMProviderStep.Raw(invalid),
                MockLLMProviderStep.Raw(invalid)
            });
            var invalidScheduler = new LLMDialogueScheduler(invalidProvider, CreateOptions(timeoutSeconds: 60), new ManualDelay());
            try
            {
                Assert.That(invalidScheduler.TrySubmit(CreateRequest(2)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitForCompletion(invalidScheduler, out var failed), Is.True);
                Assert.That(failed.Succeeded, Is.False);
                Assert.That(failed.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
                Assert.That(failed.ValidationError, Is.EqualTo(DialogueValidationError.MalformedJson));
                Assert.That(invalidProvider.CallCount, Is.EqualTo(2));
            }
            finally
            {
                invalidScheduler.Dispose();
            }

            var unavailableProvider = new MockLLMProvider(new[]
            {
                MockLLMProviderStep.Throw(new LLMProviderUnavailableException("down"))
            });
            var unavailableScheduler = new LLMDialogueScheduler(unavailableProvider, CreateOptions(timeoutSeconds: 60), new ManualDelay());
            try
            {
                Assert.That(unavailableScheduler.TrySubmit(CreateRequest(3)), Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitForCompletion(unavailableScheduler, out var unavailable), Is.True);
                Assert.That(unavailable.FailureKind, Is.EqualTo(DialogueFailureKind.ProviderUnavailable));
                Assert.That(unavailable.FailureReason, Is.EqualTo(nameof(LLMProviderUnavailableException)));
                Assert.That(unavailableProvider.CallCount, Is.EqualTo(1));
            }
            finally
            {
                unavailableScheduler.Dispose();
            }
        }

        [Test]
        public void CallerCancellationTokenSettlesAsCancelled()
        {
            var provider = new GatedProvider(1);
            var scheduler = new LLMDialogueScheduler(provider, CreateOptions(timeoutSeconds: 60), new ManualDelay());
            using (var cancellation = new CancellationTokenSource())
            {
                try
                {
                    Assert.That(scheduler.TrySubmit(CreateRequest(1), cancellation.Token), Is.EqualTo(DialogueSubmitStatus.Accepted));
                    Assert.That(WaitUntil(() => provider.StartedCount == 1), Is.True);
                    cancellation.Cancel();
                    Assert.That(WaitForCompletion(scheduler, out var completion), Is.True);
                    Assert.That(completion.FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
                }
                finally
                {
                    scheduler.Dispose();
                }
            }
        }

        private static LLMDialogueOptions CreateOptions(int timeoutSeconds)
        {
            return new LLMDialogueOptions
            {
                MaxConcurrentRequests = 2,
                MaxQueuedRequests = 8,
                RequestTimeout = TimeSpan.FromSeconds(timeoutSeconds),
                MaxProviderAttempts = 2
            };
        }

        private static ScheduledDialogueRequest CreateRequest(long requestId)
        {
            var providerRequest = new LLMProviderRequest(Mira, DialogueOption.Greeting, "你好，米拉。", 1, null);
            return new ScheduledDialogueRequest(
                requestId,
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                "npc.farmer.mira",
                requestId,
                DialogueOption.Greeting,
                providerRequest,
                Array.Empty<string>());
        }

        private static bool WaitForCompletion(LLMDialogueScheduler scheduler, out DialogueCompletion completion)
        {
            var result = default(DialogueCompletion);
            var found = WaitUntil(() => scheduler.TryTakeCompletion(out result));
            completion = result;
            return found;
        }

        private static List<DialogueCompletion> DrainAllUntil(
            LLMDialogueScheduler scheduler,
            Func<int, bool> condition)
        {
            var results = new List<DialogueCompletion>();
            var deadline = Stopwatch.StartNew();
            while (deadline.ElapsedMilliseconds < 3000)
            {
                while (scheduler.TryTakeCompletion(out var completion))
                {
                    results.Add(completion);
                }

                if (condition(results.Count))
                {
                    return results;
                }

                Thread.Sleep(5);
            }

            return results;
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            var deadline = Stopwatch.StartNew();
            while (deadline.ElapsedMilliseconds < 3000)
            {
                if (condition())
                {
                    return true;
                }

                Thread.Sleep(5);
            }

            return condition();
        }

        private sealed class ManualDelay : ILLMDelay
        {
            private readonly object _gate = new object();
            private readonly List<TaskCompletionSource<bool>> _pending = new List<TaskCompletionSource<bool>>();

            public int RegisteredCount
            {
                get
                {
                    lock (_gate)
                    {
                        return _pending.Count;
                    }
                }
            }

            public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
            {
                var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                if (cancellationToken.IsCancellationRequested)
                {
                    source.TrySetCanceled(cancellationToken);
                }
                else
                {
                    cancellationToken.Register(() => source.TrySetCanceled(cancellationToken));
                }

                lock (_gate)
                {
                    _pending.Add(source);
                }

                return source.Task;
            }

            public void FireAll()
            {
                TaskCompletionSource<bool>[] pending;
                lock (_gate)
                {
                    pending = _pending.ToArray();
                }

                foreach (var source in pending)
                {
                    source.TrySetResult(true);
                }
            }
        }

        private sealed class GatedProvider : ILLMProvider
        {
            private readonly List<TaskCompletionSource<bool>> _gates = new List<TaskCompletionSource<bool>>();
            private int _active;
            private int _nextCallIndex;
            private int _maxActive;
            private int _canceled;
            private int _exited;

            public GatedProvider(int gateCount)
            {
                for (var index = 0; index < gateCount; index++)
                {
                    _gates.Add(new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
                }
            }

            public string ProviderId => "GatedProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public ConcurrentQueue<int> StartedOrder { get; } = new ConcurrentQueue<int>();
            public int StartedCount => StartedOrder.Count;
            public int ExitedCount => Volatile.Read(ref _exited);
            public int CanceledCount => Volatile.Read(ref _canceled);
            public int MaxActive => Volatile.Read(ref _maxActive);

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                var callIndex = Interlocked.Increment(ref _nextCallIndex);
                StartedOrder.Enqueue(callIndex);
                var active = Interlocked.Increment(ref _active);
                UpdateMax(active);
                var gate = callIndex <= _gates.Count ? _gates[callIndex - 1].Task : Task.CompletedTask;
                try
                {
                    await WaitForGateAsync(gate, cancellationToken).ConfigureAwait(false);
                    return new LLMProviderResponse(
                        "{\"text\":\"门控回复 " + callIndex + "\",\"intent\":\"continue\"}");
                }
                catch (OperationCanceledException)
                {
                    Interlocked.Increment(ref _canceled);
                    throw;
                }
                finally
                {
                    Interlocked.Decrement(ref _active);
                    Interlocked.Increment(ref _exited);
                }
            }

            public void ReleaseGate(int oneBasedIndex)
            {
                _gates[oneBasedIndex - 1].TrySetResult(true);
            }

            private void UpdateMax(int active)
            {
                while (true)
                {
                    var current = Volatile.Read(ref _maxActive);
                    if (active <= current || Interlocked.CompareExchange(ref _maxActive, active, current) == current)
                    {
                        return;
                    }
                }
            }

            private static async Task WaitForGateAsync(Task gate, CancellationToken cancellationToken)
            {
                if (gate.IsCompleted)
                {
                    await gate.ConfigureAwait(false);
                    return;
                }

                var cancellation = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (cancellationToken.Register(() => cancellation.TrySetResult(true)))
                {
                    await Task.WhenAny(gate, cancellation.Task).ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                    await gate.ConfigureAwait(false);
                }
            }
        }

        private sealed class IgnoreCancellationProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _gate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _entered;
            private int _exited;

            public string ProviderId => "IgnoreCancellationProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public bool Entered => Volatile.Read(ref _entered) != 0;
            public bool Exited => Volatile.Read(ref _exited) != 0;

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                Interlocked.Exchange(ref _entered, 1);
                try
                {
                    await _gate.Task.ConfigureAwait(false);
                    return new LLMProviderResponse("{\"text\":\"迟到回复\",\"intent\":\"continue\"}");
                }
                finally
                {
                    Interlocked.Exchange(ref _exited, 1);
                }
            }

            public void Release()
            {
                _gate.TrySetResult(true);
            }
        }
    }
}
