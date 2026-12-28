using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class DialogueRuntimeTests
    {
        private static readonly LLMNpcProfile Mira = new LLMNpcProfile("米拉", "农夫");
        private static readonly LLMNpcProfile Bran = new LLMNpcProfile("布兰", "铁匠");
        private static readonly WorldTimeSnapshot Morning = WorldTimeSnapshot.FromTotalGameSeconds(
            8d * WorldTimeConstants.SecondsPerHour, false, WorldTimeScale.One);

        [Test]
        public void RuntimeCommitsPlayerLineAndLabeledMockReply()
        {
            var provider = new MockLLMProvider();
            var runtime = new DialogueRuntime(provider, CreateOptions(), new NeverFireDelay());
            try
            {
                Assert.That(runtime.SubmitOption("npc.farmer.mira", Mira, DialogueOption.Greeting, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => runtime.GetMessageCount("npc.farmer.mira") >= 2, runtime, Morning), Is.True);

                var conversation = runtime.GetConversation("npc.farmer.mira");
                Assert.That(conversation.Messages.Count, Is.EqualTo(2));
                var player = conversation.Messages[0];
                Assert.That(player.Speaker, Is.EqualTo(DialogueSpeaker.Player));
                Assert.That(player.Text, Is.EqualTo("你好，米拉。"));
                Assert.That(player.SourceKind, Is.EqualTo(DialogueSourceKind.FixedOption));
                Assert.That(player.Intent, Is.Null);

                var reply = conversation.Messages[1];
                Assert.That(reply.Speaker, Is.EqualTo(DialogueSpeaker.Npc));
                Assert.That(reply.SourceKind, Is.EqualTo(DialogueSourceKind.MockProvider));
                Assert.That(reply.ProviderId, Is.EqualTo("MockLLMProvider"));
                Assert.That(reply.ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
                Assert.That(reply.Intent, Is.EqualTo(DialogueIntent.Continue));
                Assert.That(reply.Text, Does.StartWith("你好，我是米拉"));
                Assert.That(reply.Timestamp, Is.EqualTo(Morning));
                Assert.That(conversation.Pending, Is.Null);
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void NewOptionSupersedesOldRequestAndOnlyNewCompletionCommits()
        {
            var provider = new SupersedeProvider();
            var runtime = new DialogueRuntime(provider, CreateOptions(), new NeverFireDelay());
            try
            {
                Assert.That(runtime.SubmitOption("npc.farmer.mira", Mira, DialogueOption.Greeting, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => provider.FirstEntered), Is.True);

                Assert.That(runtime.SubmitOption("npc.farmer.mira", Mira, DialogueOption.Farewell, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => runtime.GetMessageCount("npc.farmer.mira") >= 4, runtime, Morning), Is.True);

                var messages = runtime.GetConversation("npc.farmer.mira").Messages;
                Assert.That(messages.Select(message => message.Speaker).ToArray(), Is.EqualTo(new[]
                {
                    DialogueSpeaker.Player, DialogueSpeaker.System, DialogueSpeaker.Player, DialogueSpeaker.Npc
                }));
                Assert.That(messages[1].FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
                Assert.That(messages[1].FailureReason, Is.EqualTo("SupersededByNewRequest"));
                Assert.That(messages[2].Text, Is.EqualTo("我先走了，回头见。"));
                Assert.That(messages[3].Intent, Is.EqualTo(DialogueIntent.Leave));
                Assert.That(messages.Count(message => message.Speaker == DialogueSpeaker.Npc), Is.EqualTo(1));
                Assert.That(runtime.DiscardedCompletionCount, Is.GreaterThanOrEqualTo(1));
                Assert.That(runtime.GetPendingRequestId("npc.farmer.mira"), Is.EqualTo(0));
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void RuntimeKeepsPerNpcHistoryIsolated()
        {
            var runtime = new DialogueRuntime(new MockLLMProvider(), CreateOptions(), new NeverFireDelay());
            try
            {
                Assert.That(runtime.SubmitOption("npc.farmer.mira", Mira, DialogueOption.Greeting, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => runtime.GetMessageCount("npc.farmer.mira") >= 2, runtime, Morning), Is.True);
                Assert.That(runtime.SubmitOption("npc.blacksmith.bran", Bran, DialogueOption.SmallTalk, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => runtime.GetMessageCount("npc.blacksmith.bran") >= 2, runtime, Morning), Is.True);

                var mira = runtime.GetConversation("npc.farmer.mira");
                var bran = runtime.GetConversation("npc.blacksmith.bran");
                Assert.That(mira.Messages.Count, Is.EqualTo(2));
                Assert.That(bran.Messages.Count, Is.EqualTo(2));
                Assert.That(mira.Messages.All(message => message.NpcId == "npc.farmer.mira"), Is.True);
                Assert.That(bran.Messages.All(message => message.NpcId == "npc.blacksmith.bran"), Is.True);
                Assert.That(bran.Messages[0].Text, Is.EqualTo("今天过得怎么样？"));
                Assert.That(bran.Messages.Any(message => message.Text.Contains("米拉")), Is.False);
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void HistoryCapRemovesOldestEntriesOnlyForThatNpc()
        {
            var options = CreateOptions();
            options.MaxHistoryEntriesPerNpc = 4;
            var runtime = new DialogueRuntime(new MockLLMProvider(), options, new NeverFireDelay());
            try
            {
                for (var turn = 0; turn < 3; turn++)
                {
                    var option = turn % 2 == 0 ? DialogueOption.Greeting : DialogueOption.SmallTalk;
                    Assert.That(runtime.SubmitOption("npc.farmer.mira", Mira, option, Morning),
                        Is.EqualTo(DialogueSubmitStatus.Accepted));
                    var expectedMinimum = Math.Min(4, (turn + 1) * 2);
                    Assert.That(WaitUntil(
                            () => runtime.GetPendingRequestId("npc.farmer.mira") == 0 &&
                                  runtime.GetMessageCount("npc.farmer.mira") >= expectedMinimum,
                            runtime,
                            Morning),
                        Is.True);
                }

                var messages = runtime.GetConversation("npc.farmer.mira").Messages;
                Assert.That(messages.Count, Is.EqualTo(4));
                Assert.That(messages[0].Speaker, Is.EqualTo(DialogueSpeaker.Player));
                Assert.That(messages[0].Text, Is.EqualTo("今天过得怎么样？"));
                Assert.That(messages[3].Speaker, Is.EqualTo(DialogueSpeaker.Npc));
                Assert.That(runtime.GetMessageCount("npc.blacksmith.bran"), Is.EqualTo(0));
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void QueueFullIsImmediatelyVisibleAsSystemFailureAndRetryable()
        {
            var options = CreateOptions();
            options.MaxQueuedRequests = 0;
            var provider = new BlockingProvider();
            var runtime = new DialogueRuntime(provider, options, new NeverFireDelay());
            try
            {
                Assert.That(runtime.SubmitOption("npc.farmer.mira", Mira, DialogueOption.Greeting, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(runtime.SubmitOption("npc.blacksmith.bran", Bran, DialogueOption.Greeting, Morning),
                    Is.EqualTo(DialogueSubmitStatus.Accepted));
                Assert.That(WaitUntil(() => provider.EnteredCount == 2), Is.True);

                Assert.That(runtime.SubmitOption("npc.merchant.sela", new LLMNpcProfile("塞拉", "商人"),
                    DialogueOption.Inquire, Morning), Is.EqualTo(DialogueSubmitStatus.QueueFull));

                var conversation = runtime.GetConversation("npc.merchant.sela");
                Assert.That(conversation.Messages.Count, Is.EqualTo(2));
                Assert.That(conversation.Messages[1].Speaker, Is.EqualTo(DialogueSpeaker.System));
                Assert.That(conversation.Messages[1].FailureKind, Is.EqualTo(DialogueFailureKind.QueueFull));
                Assert.That(conversation.Messages[1].Text, Does.Contain("重试"));
                Assert.That(conversation.Pending, Is.Null);
            }
            finally
            {
                provider.ReleaseAll();
                runtime.Dispose();
            }
        }

        [Test]
        public void SceneRuntimeRecreationDropsLateOldCompletion()
        {
            var oldProvider = new IgnoreCancellationProvider();
            var oldRuntime = new DialogueRuntime(oldProvider, CreateOptions(), new NeverFireDelay());
            Assert.That(oldRuntime.SubmitOption("npc.farmer.mira", Mira, DialogueOption.Greeting, Morning),
                Is.EqualTo(DialogueSubmitStatus.Accepted));
            Assert.That(WaitUntil(() => oldProvider.Entered), Is.True);
            oldRuntime.Dispose();

            var newRuntime = new DialogueRuntime(new MockLLMProvider(), CreateOptions(), new NeverFireDelay());
            try
            {
                oldProvider.Release();
                Assert.That(WaitUntil(() => oldProvider.Exited), Is.True);
                Assert.That(oldRuntime.GetMessageCount("npc.farmer.mira"), Is.EqualTo(0));
                Assert.That(newRuntime.GetConversation("npc.farmer.mira").Messages.Count, Is.EqualTo(0));
                Assert.That(newRuntime.GetConversation("npc.farmer.mira").Revision, Is.EqualTo(0));
            }
            finally
            {
                newRuntime.Dispose();
            }
        }

        private static LLMDialogueOptions CreateOptions()
        {
            return new LLMDialogueOptions
            {
                MaxConcurrentRequests = 2,
                MaxQueuedRequests = 8,
                RequestTimeout = TimeSpan.FromMinutes(1),
                MaxProviderAttempts = 2,
                MaxHistoryEntriesPerNpc = 64
            };
        }

        private static bool WaitUntil(
            Func<bool> condition,
            DialogueRuntime runtime,
            WorldTimeSnapshot snapshot)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.ElapsedMilliseconds < 3000)
            {
                runtime.DrainCompleted(4, snapshot);
                if (condition())
                {
                    return true;
                }

                Thread.Sleep(5);
            }

            runtime.DrainCompleted(4, snapshot);
            return condition();
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.ElapsedMilliseconds < 3000)
            {
                if (condition())
                {
                    return true;
                }

                Thread.Sleep(5);
            }

            return condition();
        }

        private sealed class NeverFireDelay : ILLMDelay
        {
            public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
            {
                var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                cancellationToken.Register(() => source.TrySetCanceled());
                return source.Task;
            }
        }

        private sealed class SupersedeProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _firstEntered =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _calls;

            public string ProviderId => "SupersedeProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public bool FirstEntered => _firstEntered.Task.IsCompleted;

            public Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                var call = Interlocked.Increment(ref _calls);
                if (call == 1)
                {
                    _firstEntered.TrySetResult(true);
                    var canceled = new TaskCompletionSource<LLMProviderResponse>(
                        TaskCreationOptions.RunContinuationsAsynchronously);
                    cancellationToken.Register(() => canceled.TrySetCanceled());
                    return canceled.Task;
                }

                var raw = request.Option == DialogueOption.Farewell
                    ? "{\"text\":\"再见，愿你顺利。\",\"intent\":\"leave\"}"
                    : "{\"text\":\"第二次回复\",\"intent\":\"continue\"}";
                return Task.FromResult(new LLMProviderResponse(raw));
            }
        }

        private sealed class BlockingProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _gate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _entered;

            public string ProviderId => "BlockingProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public int EnteredCount => Volatile.Read(ref _entered);

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref _entered);
                await _gate.Task.ConfigureAwait(false);
                return new LLMProviderResponse("{\"text\":\"阻塞后回复\",\"intent\":\"continue\"}");
            }

            public void ReleaseAll()
            {
                _gate.TrySetResult(true);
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
                    return new LLMProviderResponse("{\"text\":\"旧场景迟到回复\",\"intent\":\"continue\"}");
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