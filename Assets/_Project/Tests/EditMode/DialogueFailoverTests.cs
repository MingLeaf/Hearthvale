using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class DialogueFailoverTests
    {
        private const string Valid = "{\"text\":\"收到\",\"intent\":\"continue\"}";
        private sealed class Timers : ILLMDelay
        {
            internal readonly ConcurrentDictionary<TimeSpan, TaskCompletionSource<bool>> Pending =
                new ConcurrentDictionary<TimeSpan, TaskCompletionSource<bool>>();

            public Task DelayAsync(TimeSpan delay, CancellationToken token)
            {
                var timer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                Pending[delay] = timer;
                token.Register(() => timer.TrySetCanceled());
                return timer.Task;
            }
        }

        private sealed class Provider : ILLMProvider
        {
            public string ProviderId { get; }
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            internal int Calls;
            internal Func<LLMProviderRequest, CancellationToken, Task<LLMProviderResponse>> Execute;
            internal Provider(string id) { ProviderId = id; }

            public Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken token)
            {
                Interlocked.Increment(ref Calls);
                return Execute?.Invoke(request, token) ?? Task.FromResult(new LLMProviderResponse(Valid));
            }
        }

        private static ScheduledDialogueRequest Request(int id) =>
            new ScheduledDialogueRequest(id, Guid.NewGuid(), "npc" + id, id, null,
                new LLMProviderRequest(new LLMNpcProfile("村民", "农夫"), null, "发言" + id, 1, null), null);

        private static DialogueCompletion Take(LLMDialogueScheduler scheduler)
        {
            DialogueCompletion completion = null;
            Assert.That(SpinWait.SpinUntil(() => scheduler.TryTakeCompletion(out completion), 3000), Is.True);
            return completion;
        }

        [Test]
        public void QueueTimeIsDeductedBeforeSplitAndLateCloudCannotWin()
        {
            var timers = new Timers();
            int seconds = 0;
            var gate = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            var cloud = new Provider("DeepSeek");
            var local = new Provider("Ollama");
            var canceled = new ManualResetEventSlim();
            cloud.Execute = (r, ct) =>
            {
                if (r.PlayerUtterance == "发言1") return gate.Task;
                var late = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
                ct.Register(() => { canceled.Set(); late.TrySetResult(new LLMProviderResponse(Valid)); });
                return late.Task;
            };
            using var scheduler = new LLMDialogueScheduler(cloud,
                new LLMDialogueOptions { MaxConcurrentRequests = 1, RequestTimeout = TimeSpan.FromSeconds(30) },
                timers, local, now: () => TimeSpan.FromSeconds(Volatile.Read(ref seconds)));
            scheduler.TrySubmit(Request(1));
            scheduler.TrySubmit(Request(2));
            Assert.That(SpinWait.SpinUntil(() => cloud.Calls == 1, 3000), Is.True);
            Volatile.Write(ref seconds, 6);
            gate.SetResult(new LLMProviderResponse(Valid));
            Assert.That(Take(scheduler).ProviderId, Is.EqualTo("DeepSeek"));
            Assert.That(SpinWait.SpinUntil(() => cloud.Calls == 2, 3000), Is.True);
            var child = timers.Pending[TimeSpan.FromSeconds(12)];
            Volatile.Write(ref seconds, 18);
            child.SetResult(true);
            var done = Take(scheduler);
            Assert.That(canceled.IsSet, Is.True);
            Assert.That(done.ProviderId, Is.EqualTo("Ollama"));
            Assert.That(done.Fallback, Does.Contain("Timeout"));
            Assert.That(done.AttemptCount, Is.EqualTo(1));
            Assert.That(local.Calls, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RootDeadlineOrCancellationNeverLaunchesFallback(bool cancel)
        {
            var cloud = new Provider("DeepSeek");
            var local = new Provider("Ollama");
            var timers = new Timers();
            var work = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            cloud.Execute = (_, ct) => work.Task;
            using var scheduler = new LLMDialogueScheduler(cloud, new LLMDialogueOptions(), timers, local);
            scheduler.TrySubmit(Request(1));
            Assert.That(SpinWait.SpinUntil(() => cloud.Calls == 1, 3000), Is.True);
            if (cancel) scheduler.Cancel(1);
            else timers.Pending[TimeSpan.FromSeconds(5)].SetResult(true);
            Assert.That(Take(scheduler).FailureKind, Is.EqualTo(cancel ? DialogueFailureKind.Cancelled : DialogueFailureKind.Timeout));
            Assert.That(scheduler.RunningCount, Is.EqualTo(1));
            work.SetResult(new LLMProviderResponse("invalid"));
            Assert.That(SpinWait.SpinUntil(() => scheduler.RunningCount == 0, 3000), Is.True);
            Assert.That(local.Calls, Is.Zero);
            Assert.That(scheduler.TryTakeCompletion(out _), Is.False);
        }

        [Test]
        public void RejectedExternalRequestNeverClaimsItCalledAService()
        {
            var cloud = new Provider("DeepSeek");
            var work = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            cloud.Execute = (_, token) =>
            {
                token.Register(() => work.TrySetCanceled());
                return work.Task;
            };
            var settings = new DialogueProviderSettings(k => k == "HEARTHVALE_LLM_PROVIDER" ? "deepseek" :
                k == "DEEPSEEK_API_KEY" ? "synthetic" : null, null);
            using var runtime = new DialogueRuntime(cloud,
                new LLMDialogueOptions { MaxConcurrentRequests = 1, MaxQueuedRequests = 0 }, settings: settings);
            var profile = new LLMNpcProfile("村民", "农夫");
            runtime.SubmitOption("a", profile, DialogueOption.Greeting, default);
            Assert.That(SpinWait.SpinUntil(() => cloud.Calls == 1, 3000), Is.True);
            Assert.That(runtime.SubmitOption("b", profile, DialogueOption.Greeting, default),
                Is.EqualTo(DialogueSubmitStatus.QueueFull));
            var failure = runtime.GetConversation("b").Messages[1];
            Assert.That(failure.ProviderId, Is.EqualTo("调度"));
            Assert.That(failure.Attempts, Is.Zero);
            Assert.That(cloud.Calls, Is.EqualTo(1));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void CancellationDuringFallbackOrRepairStopsTheChain(bool repair, bool dispose)
        {
            var cloud = new Provider("DeepSeek");
            var local = new Provider("Ollama");
            cloud.Execute = (_, token) => repair ? Task.FromResult(new LLMProviderResponse("invalid")) :
                Task.FromException<LLMProviderResponse>(new ChatFailure("HTTP 401"));
            var work = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            int attempt = 0;
            local.Execute = (request, token) =>
            {
                token.Register(() => work.TrySetCanceled());
                Volatile.Write(ref attempt, request.Attempt);
                return work.Task;
            };
            using var scheduler = new LLMDialogueScheduler(cloud, new LLMDialogueOptions(), fallback: local);
            scheduler.TrySubmit(Request(1));
            Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref attempt) != 0, 3000), Is.True);
            Assert.That(attempt, Is.EqualTo(repair ? 2 : 1));
            if (dispose) scheduler.Dispose();
            else
            {
                Assert.That(scheduler.Cancel(1), Is.True);
                var failure = Take(scheduler);
                Assert.That(failure.FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
                Assert.That(failure.ProviderId, Is.EqualTo("Ollama"));
                Assert.That(failure.Fallback, Does.Contain("DeepSeek"));
            }
            Assert.That(work.Task.IsCanceled, Is.True);
            Assert.That(SpinWait.SpinUntil(() => scheduler.RunningCount == 0, 3000), Is.True);
            Assert.That(scheduler.TryTakeCompletion(out _), Is.False);
            Assert.That(local.Calls, Is.EqualTo(1));
        }

        [Test]
        public void ConcurrentFallbackAndPendingSupersessionUsePerRequestOrigin()
        {
            var cloud = new Provider("DeepSeek");
            var local = new Provider("Ollama");
            var work = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            cloud.Execute = (r, ct) => r.PlayerUtterance == "慢" ? work.Task :
                Task.FromException<LLMProviderResponse>(new ChatFailure("HTTP 429"));
            using var runtime = new DialogueRuntime(cloud, fallback: local);
            var profile = new LLMNpcProfile("村民", "铁匠");
            runtime.SubmitUtterance("a", profile, "慢", null, DialogueSourceKind.FreeText, default);
            runtime.SubmitUtterance("b", profile, "快", null, DialogueSourceKind.FreeText, default);
            Assert.That(SpinWait.SpinUntil(() => runtime.SchedulerForTests.RunningCount == 1, 3000), Is.True);
            runtime.SubmitUtterance("b", profile, "再问", null, DialogueSourceKind.FreeText, default);
            work.SetResult(new LLMProviderResponse(Valid));
            Assert.That(SpinWait.SpinUntil(() => { runtime.DrainCompleted(4, default);
                return runtime.GetPendingRequestId("a") == 0 && runtime.GetPendingRequestId("b") == 0; }, 3000), Is.True);
            Assert.That(runtime.GetConversation("a").Messages[1].ProviderId, Is.EqualTo("DeepSeek"));
            var other = runtime.GetConversation("b").Messages;
            Assert.That(other[1].FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
            Assert.That(other[1].ProviderId, Is.EqualTo("Ollama"));
            Assert.That(other[1].Fallback, Does.Contain("429"));
            Assert.That(other[3].ProviderId, Is.EqualTo("Ollama"));
        }
    }
}
