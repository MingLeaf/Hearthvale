using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.Agents;
using Hearthvale.LLM;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcDialoguePlayModeTests
    {
        private const string MiraId = "npc.farmer.mira";
        private const string SelaId = "npc.merchant.sela";

        [UnitySetUp]
        public IEnumerator LoadVillage()
        {
            yield return ReloadVillageForMeasurement();
        }

        [UnityTest]
        public IEnumerator InvalidOutputAndRetryAreVisibleWithSourceAndIntent()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(2);
            yield return null;

            var invalid = "not json";
            var valid = "{\"text\":\"重试后的 Mock 回复。\",\"intent\":\"continue\"}";
            var provider = new MockLLMProvider(new[]
            {
                MockLLMProviderStep.Raw(invalid),
                MockLLMProviderStep.Raw(invalid),
                MockLLMProviderStep.Raw(valid)
            });
            controller.ReplaceRuntimeForTests(provider);
            yield return null;

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[2]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "in-range submit must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 &&
                      controller.RuntimeForTests.GetPendingRequestId(SelaId) == 0,
                3f);

            var failedConversation = controller.RuntimeForTests.GetConversation(SelaId);
            Assert.That(failedConversation.Messages.Count, Is.EqualTo(2));
            Assert.That(failedConversation.Messages[0].Speaker, Is.EqualTo(DialogueSpeaker.Player));
            Assert.That(failedConversation.Messages[1].Speaker, Is.EqualTo(DialogueSpeaker.System));
            Assert.That(failedConversation.Messages[1].FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(failedConversation.Messages.All(message => message.Speaker != DialogueSpeaker.Npc), Is.True);
            Assert.That(controller.HistoryText.text, Does.Contain("失败：InvalidOutput"));
            Assert.That(controller.HistoryText.text, Does.Contain("MockLLMProvider"));
            Assert.That(controller.HistoryText.text, Does.Contain("重试"));
            Assert.That(controller.HistoryText.text, Does.Not.Contain("重试后的 Mock 回复。"));

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[2]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "retry must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 4 &&
                      controller.RuntimeForTests.GetPendingRequestId(SelaId) == 0,
                3f);

            var retriedConversation = controller.RuntimeForTests.GetConversation(SelaId);
            var reply = retriedConversation.Messages.Last();
            Assert.That(reply.Speaker, Is.EqualTo(DialogueSpeaker.Npc));
            Assert.That(reply.Text, Is.EqualTo("重试后的 Mock 回复。"));
            Assert.That(reply.SourceKind, Is.EqualTo(DialogueSourceKind.MockProvider));
            Assert.That(reply.Intent, Is.EqualTo(DialogueIntent.Continue));
            Assert.That(reply.Attempts, Is.EqualTo(1));
            Assert.That(controller.HistoryText.text, Does.Contain("MOCK"));
            Assert.That(controller.HistoryText.text, Does.Contain("意图：继续"));
            Assert.That(provider.CallCount, Is.EqualTo(3));
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator TimeoutIsVisibleAndClickingAgainRetries()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;

            var provider = new TimeoutThenSuccessProvider();
            var delay = new ManualPlayModeDelay();
            controller.ReplaceRuntimeForTests(provider, delay, new LLMDialogueOptions
            {
                RequestTimeout = TimeSpan.FromSeconds(5)
            });
            yield return null;

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "in-range timeout submit must not approach");
            yield return WaitUntil(() => provider.EnteredCount == 1, 2f);
            Assert.That(delay.RegisteredCount, Is.GreaterThanOrEqualTo(1));
            delay.FireAll();
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 &&
                      controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);

            var timedOut = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(timedOut.Messages.Count, Is.EqualTo(2));
            Assert.That(timedOut.Messages[1].FailureKind, Is.EqualTo(DialogueFailureKind.Timeout));
            Assert.That(controller.HistoryText.text, Does.Contain("失败：Timeout"));
            Assert.That(controller.HistoryText.text, Does.Contain("重试"));
            Assert.That(timedOut.Messages.All(message => message.Speaker != DialogueSpeaker.Npc), Is.True);
            yield return WaitUntil(() => provider.CancelledCount == 1, 2f);

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "retry after timeout must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 4 &&
                      controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            Assert.That(controller.RuntimeForTests.GetConversation(MiraId).Messages.Last().Speaker,
                Is.EqualTo(DialogueSpeaker.Npc));
            Assert.That(controller.HistoryText.text, Does.Contain("PROVIDER"));
            Assert.That(controller.HistoryText.text, Does.Contain("TimeoutProvider"));
            Assert.That(provider.CallCount, Is.EqualTo(2));
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator RapidClicksKeepOnlyNewestReply()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;

            var provider = new RapidGateProvider();
            controller.ReplaceRuntimeForTests(provider);
            yield return null;

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "rapid click 1 must not approach");
            yield return WaitUntil(() => provider.FirstEntered, 2f);
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            controller.DialogueButton(1).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "rapid click 2 must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 4 &&
                      controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);

            provider.ReleaseFirst();
            yield return WaitUntil(() => provider.FirstExited, 2f);
            yield return null;

            var messages = controller.RuntimeForTests.GetConversation(MiraId).Messages;
            Assert.That(messages.Select(message => message.Speaker).ToArray(), Is.EqualTo(new[]
            {
                DialogueSpeaker.Player, DialogueSpeaker.System, DialogueSpeaker.Player, DialogueSpeaker.Npc
            }));
            Assert.That(messages[1].FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
            Assert.That(messages[1].FailureReason, Is.EqualTo("SupersededByNewRequest"));
            Assert.That(messages.Last().Text, Does.StartWith("最新有效回复"));
            Assert.That(messages.Any(message => message.Text.Contains("旧请求迟到回复")), Is.False);
            Assert.That(controller.HistoryText.text, Does.Contain("已取消：新请求取代"));
            Assert.That(controller.HistoryText.text, Does.Contain("PROVIDER"));
            Assert.That(controller.HistoryText.text, Does.Contain("RapidProvider"));
            Assert.That(provider.CallCount, Is.EqualTo(2));
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator SwitchingNpcCancelsPendingTurnInOriginalHistoryOnly()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;

            var provider = new SwitchGateProvider();
            controller.ReplaceRuntimeForTests(provider);
            yield return null;

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "switch test submit must not approach");
            yield return WaitUntil(() => provider.Entered, 2f);
            view.Select(2);
            yield return null;
            provider.Release();

            yield return WaitUntil(
                () => controller.RuntimeForTests.GetMessageCount(MiraId) >= 2 &&
                      controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            Assert.That(controller.RuntimeForTests.GetMessageCount(SelaId), Is.EqualTo(0));
            Assert.That(controller.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(controller.SelectedNpcIdForTests, Is.EqualTo(SelaId));

            view.Select(0);
            yield return null;
            Assert.That(controller.SelectedNpcIdForTests, Is.EqualTo(MiraId));
            var cancelled = controller.RuntimeForTests.GetConversation(MiraId).Messages;
            Assert.That(cancelled.Select(message => message.Speaker),
                Is.EqualTo(new[] { DialogueSpeaker.Player, DialogueSpeaker.System }));
            Assert.That(cancelled[1].FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
            Assert.That(controller.HistoryText.text, Does.Contain("Cancelled"));
            Assert.That(controller.HistoryText.text, Does.Not.Contain("米拉延迟回复"));
            Assert.That(controller.RuntimeForTests.GetConversation(SelaId).Messages.Count, Is.EqualTo(0));
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator SceneReloadDropsPendingDialogueAndKeepsNewHistoryEmpty()
        {
            var oldContext = InspectVillage();
            var oldView = GetView(oldContext);
            var oldController = GetController(oldContext);
            oldView.Select(0);
            yield return null;

            var provider = new ReloadGateProvider();
            oldController.ReplaceRuntimeForTests(provider);
            yield return null;
            PlacePlayerWithinTalkDistance(oldContext, oldContext.Coordinator.Agents[0]);
            oldController.DialogueButton(0).onClick.Invoke();
            Assert.That(oldController.StatusText.text, Does.Not.Contain("正在接近"), "reload test submit must not approach");
            yield return WaitUntil(() => provider.Entered, 2f);

            yield return ReloadVillageForMeasurement();
            var newContext = InspectVillage();
            var newController = GetController(newContext);
            var newView = GetView(newContext);
            Assert.That(newController.HistoryEntryCount, Is.EqualTo(0));
            Assert.That(newController.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(newController.DialogueButton(0).interactable, Is.True);

            provider.Release();
            yield return WaitUntil(() => provider.Exited, 2f);
            yield return null;
            yield return null;

            Assert.That(newController.HistoryEntryCount, Is.EqualTo(0));
            Assert.That(newController.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(newView.IdentityText.text, Does.Contain(MiraId));
            Assert.That(UnityEngine.Object.FindObjectsOfType<NpcDialoguePanelController>(true).Length, Is.EqualTo(1));
            Assert.That(newController.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(newController.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator DialogueDoesNotMutatePausedFiveNpcSimulation()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            Assert.That(context.Session.SetPaused(true), Is.True);
            yield return null;
            view.Select(0);
            yield return null;

            var agents = context.Coordinator.Agents.ToArray();
            Assert.That(agents.Length, Is.EqualTo(5));
            var positions = agents.Select(agent => agent.transform.position).ToArray();
            var navStates = agents.Select(agent => agent.NavigationRuntime.State).ToArray();
            var navRevisions = agents.Select(agent => agent.NavigationRuntime.Revision).ToArray();
            var drivers = agents.Select(agent => agent.GetComponent<NpcRoutineDriver>()).ToArray();
            var needs = drivers.Select(driver => driver.CurrentNeeds).ToArray();
            var activities = drivers.Select(driver => driver.CurrentActivity).ToArray();
            var phases = drivers.Select(driver => driver.CurrentPhase).ToArray();
            var submittedRevisions = drivers.Select(driver => driver.SubmittedRevision).ToArray();
            var occupancyCount = context.Coordinator.AnchorOccupancy.Count;
            var seatingOne = AnchorId.Create("anchor.tavern.seating_01");
            var seatingTwo = AnchorId.Create("anchor.tavern.seating_02");
            var ownerOneBefore = OccupancyOwner(context, seatingOne);
            var ownerTwoBefore = OccupancyOwner(context, seatingTwo);
            var clockBefore = context.Session.CurrentSnapshot;

            for (var option = 0; option < 4; option++)
            {
                PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
                var beforeCount = controller.HistoryEntryCount;
                controller.DialogueButton(option).onClick.Invoke();
                Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "paused in-range submit must not approach " + option);
                yield return WaitUntil(
                    () => controller.HistoryEntryCount >= beforeCount + 2 &&
                          controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                    3f);
            }

            Assert.That(context.Session.CurrentSnapshot, Is.EqualTo(clockBefore));
            Assert.That(context.Coordinator.AnchorOccupancy.Count, Is.EqualTo(occupancyCount));
            Assert.That(OccupancyOwner(context, seatingOne), Is.EqualTo(ownerOneBefore));
            Assert.That(OccupancyOwner(context, seatingTwo), Is.EqualTo(ownerTwoBefore));
            for (var index = 0; index < agents.Length; index++)
            {
                Assert.That(agents[index].transform.position, Is.EqualTo(positions[index]), "position " + index);
                Assert.That(agents[index].NavigationRuntime.State, Is.EqualTo(navStates[index]), "nav state " + index);
                Assert.That(agents[index].NavigationRuntime.Revision, Is.EqualTo(navRevisions[index]), "nav revision " + index);
                Assert.That(drivers[index].CurrentNeeds, Is.EqualTo(needs[index]), "needs " + index);
                Assert.That(drivers[index].CurrentActivity, Is.EqualTo(activities[index]), "activity " + index);
                Assert.That(drivers[index].CurrentPhase, Is.EqualTo(phases[index]), "phase " + index);
                Assert.That(drivers[index].SubmittedRevision, Is.EqualTo(submittedRevisions[index]), "submitted " + index);
            }

            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator DialogueIsNonBlockingAndStableFramesDoNotChurn()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;

            var provider = new StableGateProvider();
            controller.ReplaceRuntimeForTests(provider);
            yield return null;
            var initialFrame = context.Session.SimulationFrameIndex;
            var initialFormatCount = controller.HistoryFormatCount;

            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }

            Assert.That(provider.CallCount, Is.EqualTo(0));
            Assert.That(controller.HistoryFormatCount, Is.EqualTo(initialFormatCount));
            Assert.That(context.Session.SimulationFrameIndex, Is.GreaterThan(initialFrame));

            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "stable-frame submit must not approach");
            yield return WaitUntil(() => provider.Entered, 2f);
            var pendingText = controller.HistoryText.text;
            var pendingFormats = controller.HistoryFormatCount;
            var frameWhilePending = context.Session.SimulationFrameIndex;

            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(provider.CallCount, Is.EqualTo(1));
            Assert.That(controller.HistoryFormatCount, Is.EqualTo(pendingFormats));
            Assert.That(controller.HistoryText.text, Is.EqualTo(pendingText));
            Assert.That(context.Session.SimulationFrameIndex, Is.GreaterThan(frameWhilePending));

            provider.Release();
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 &&
                      controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            var settledFormats = controller.HistoryFormatCount;
            var settledText = controller.HistoryText.text;
            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(controller.HistoryFormatCount, Is.EqualTo(settledFormats));
            Assert.That(controller.HistoryText.text, Is.EqualTo(settledText));
            Assert.That(provider.CallCount, Is.EqualTo(1));
            Assert.That(settledText, Does.Contain("PROVIDER"));
            Assert.That(settledText, Does.Contain("StableProvider"));
            Assert.That(settledText, Does.Contain("意图：继续"));
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        private static NpcRosterView GetView(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
        }

        private static NpcDialoguePanelController GetController(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcDialoguePanelController>();
        }

        private static string OccupancyOwner(VillageNpcContext context, AnchorId anchor)
        {
            return context.Coordinator.AnchorOccupancy.TryGetOwner(anchor, out var owner) ? owner.Value : string.Empty;
        }

        private sealed class ManualPlayModeDelay : ILLMDelay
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
                    source.TrySetCanceled();
                }
                else
                {
                    cancellationToken.Register(() => source.TrySetCanceled());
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

        private sealed class TimeoutThenSuccessProvider : ILLMProvider
        {
            private int _calls;
            private int _entered;
            private int _canceled;

            public string ProviderId => "TimeoutProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public int CallCount => Volatile.Read(ref _calls);
            public int EnteredCount => Volatile.Read(ref _entered);
            public int CancelledCount => Volatile.Read(ref _canceled);

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                var call = Interlocked.Increment(ref _calls);
                if (call == 1)
                {
                    Interlocked.Exchange(ref _entered, 1);
                    try
                    {
                        await Task.Delay(-1, cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        Interlocked.Exchange(ref _canceled, 1);
                        throw;
                    }
                }

                return new LLMProviderResponse("{\"text\":\"超时后重试成功。\",\"intent\":\"continue\"}");
            }
        }

        private sealed class RapidGateProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _firstGate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _calls;
            private int _firstEntered;
            private int _firstExited;

            public string ProviderId => "RapidProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public int CallCount => Volatile.Read(ref _calls);
            public bool FirstEntered => Volatile.Read(ref _firstEntered) != 0;
            public bool FirstExited => Volatile.Read(ref _firstExited) != 0;

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                var call = Interlocked.Increment(ref _calls);
                if (call == 1)
                {
                    Interlocked.Exchange(ref _firstEntered, 1);
                    try
                    {
                        await _firstGate.Task.ConfigureAwait(false);
                        return new LLMProviderResponse("{\"text\":\"旧请求迟到回复\",\"intent\":\"continue\"}");
                    }
                    finally
                    {
                        Interlocked.Exchange(ref _firstExited, 1);
                    }
                }

                return new LLMProviderResponse("{\"text\":\"最新有效回复 " + call + "\",\"intent\":\"continue\"}");
            }

            public void ReleaseFirst()
            {
                _firstGate.TrySetResult(true);
            }
        }

        private sealed class SwitchGateProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _gate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _entered;

            public string ProviderId => "SwitchProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public bool Entered => Volatile.Read(ref _entered) != 0;

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                Interlocked.Exchange(ref _entered, 1);
                await _gate.Task.ConfigureAwait(false);
                return new LLMProviderResponse("{\"text\":\"米拉延迟回复\",\"intent\":\"continue\"}");
            }

            public void Release()
            {
                _gate.TrySetResult(true);
            }
        }

        private sealed class ReloadGateProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _gate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _entered;
            private int _exited;

            public string ProviderId => "ReloadProvider";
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

        private sealed class StableGateProvider : ILLMProvider
        {
            private readonly TaskCompletionSource<bool> _gate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _calls;
            private int _entered;

            public string ProviderId => "StableProvider";
            public LLMProviderKind ProviderKind => LLMProviderKind.External;
            public int CallCount => Volatile.Read(ref _calls);
            public bool Entered => Volatile.Read(ref _entered) != 0;

            public async Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref _calls);
                Interlocked.Exchange(ref _entered, 1);
                await _gate.Task.ConfigureAwait(false);
                return new LLMProviderResponse("{\"text\":\"稳定帧回复\",\"intent\":\"continue\"}");
            }

            public void Release()
            {
                _gate.TrySetResult(true);
            }
        }
    }
}