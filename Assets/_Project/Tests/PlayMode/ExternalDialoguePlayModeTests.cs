using System;
using System.Collections;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.LLM;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class ExternalDialoguePlayModeTests
    {
        private const string Mira = "npc.farmer.mira";
        private const string Marker = "synthetic-marker-playmode";
        private Func<DialogueProviderSettings> _previous;
        private Handler _handler;
        private int _captures;
        private int _clients;
        private bool _leak;

        private sealed class Handler : HttpMessageHandler
        {
            internal int Calls;
            internal int EvaluationCalls;
            internal bool EvaluationCloud;
            internal int Disposals;
            internal bool FailCloud;
            internal bool FailLocal;
            internal volatile bool Cancelled;
            internal readonly TaskCompletionSource<bool> Gate =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            {
                var evaluation = (await request.Content.ReadAsStringAsync().ConfigureAwait(false)).Contains("仅评估本次");
                if (evaluation)
                {
                    EvaluationCloud = request.Headers.Authorization != null;
                    Interlocked.Increment(ref EvaluationCalls);
                }
                else Interlocked.Increment(ref Calls);
                using (token.Register(() => { Cancelled = true; Gate.TrySetCanceled(); }))
                    await Gate.Task.ConfigureAwait(false);

                var cloud = request.Headers.Authorization != null;
                var status = cloud && FailCloud ? HttpStatusCode.Unauthorized :
                    !cloud && FailLocal ? HttpStatusCode.NotFound : HttpStatusCode.OK;
                return new HttpResponseMessage(status)
                {
                    Content = new StringContent(status == HttpStatusCode.OK
                        ? evaluation ? "{\"choices\":[{\"message\":{\"content\":\"{\\\"delta\\\":-2,\\\"reason\\\":\\\"测试摘要\\\"}\"}}]}"
                        : "{\"choices\":[{\"message\":{\"content\":\"{\\\"text\\\":\\\"村里很安静。\\\",\\\"intent\\\":\\\"leave\\\"}\"}}]}"
                        : "Authorization: Bearer " + Marker)
                };
            }

            protected override void Dispose(bool disposing)
            {
                Interlocked.Increment(ref Disposals);
                base.Dispose(disposing);
            }
        }

        [UnitySetUp]
        public IEnumerator InstallBeforeAwake()
        {
            _previous = DialogueProviderSettings.TestFactory;
            Assert.That(_previous, Is.Not.Null, "Test-run isolation must be active before Village loads");
            _clients = _captures = 0;
            _leak = false;
            Application.logMessageReceivedThreaded += InspectLog;
            DialogueProviderSettings.TestFactory = () =>
            {
                _captures++;
                return DialogueProviderSettings.Load(k => k == "DEEPSEEK_API_KEY" ? Marker : null,
                    () => "{\"provider\":\"auto\"}", () =>
                {
                    _clients++;
                    return _handler = new Handler();
                });
            };
            yield return ReloadVillageForMeasurement();
        }

        private void InspectLog(string message, string trace, LogType type)
        {
            if (message.Contains(Marker) || trace.Contains(Marker)) _leak = true;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            DialogueProviderSettings.TestFactory = _previous;
            yield return UnloadVillageIfLoaded();
            Application.logMessageReceivedThreaded -= InspectLog;
            Assert.That(_leak, Is.False);
        }

        private static NpcDialoguePanelController Panel(VillageNpcContext context) =>
            context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcDialoguePanelController>();

        private static void Send(VillageNpcContext context, NpcDialoguePanelController panel)
        {
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            panel.DialogueInputField.text = "今天怎么样？";
            panel.SendButton.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator RealAdaptersWithFakeTransportShowActualFallbackAndNoStableFrameChurn()
        {
            var context = InspectVillage();
            var panel = Panel(context);
            panel.RosterViewForTests.Select(0);
            yield return null;
            Assert.That(panel.RuntimeForTests, Is.SameAs(context.Coordinator.DialogueRuntime));
            Assert.That(_captures, Is.EqualTo(1));
            Assert.That(_clients, Is.EqualTo(1));
            _handler.FailCloud = true;
            panel.HistoryButton.onClick.Invoke();
            Send(context, panel);
            yield return WaitUntil(() => _handler.Calls == 1, 3f);
            Assert.That(panel.HistoryText.text, Does.Contain("auto"));
            Assert.That(panel.RuntimeForTests.GetPendingRequestId(Mira), Is.Not.Zero);
            yield return null;
            var frame = context.Session.SimulationFrameIndex;
            var formats = panel.HistoryFormatCount;
            var panelFormats = panel.HistoryPanelFormatCount;
            for (var i = 0; i < 8; ++i) yield return null;
            Assert.That(context.Session.SimulationFrameIndex, Is.GreaterThan(frame));
            Assert.That(context.Coordinator.CandidateBufferForTests[0].ExternallyBusy, Is.True);
            Assert.That(panel.HistoryFormatCount, Is.EqualTo(formats));
            Assert.That(panel.HistoryPanelFormatCount, Is.EqualTo(panelFormats));
            Assert.That(_handler.Calls, Is.EqualTo(1));
            _handler.Gate.SetResult(true);
            yield return WaitUntil(() => panel.RuntimeForTests.GetPendingRequestId(Mira) == 0, 4f);
            yield return null;
            Assert.That(_handler.Calls, Is.EqualTo(2));
            Assert.That(context.Coordinator.CandidateBufferForTests[0].ExternallyBusy, Is.False);
            foreach (var view in new[] { panel.HistoryText, panel.HistoryBodyText })
            {
                Assert.That(view.text, Does.Contain("PROVIDER · Ollama").And.Contain("DeepSeek HTTP 401"));
                Assert.That(view.text, Does.Contain("意图：离开").And.Contain("[D").And.Contain("村里很安静。"));
                Assert.That(view.richText, Is.False);
                Assert.That(view.text.Contains(Marker), Is.False);
            }

            yield return WaitUntil(() => context.Coordinator.Affinity.Get(Mira) == 48, 4f);
            Assert.That(_handler.EvaluationCalls, Is.EqualTo(1));
            Assert.That(_handler.EvaluationCloud, Is.False);
            Assert.That(context.Coordinator.Affinity.Audit[0].Source, Is.EqualTo("LLM"));
            Assert.That(panel.HistoryBodyText.text, Does.Not.Contain("测试摘要"));
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => panel.SendButton.interactable, 5f);
            context.Session.SetTimeScale(WorldTimeScale.One);
            _handler.FailLocal = true;
            Send(context, panel);
            yield return WaitUntil(() => panel.RuntimeForTests.GetPendingRequestId(Mira) == 0, 4f);
            foreach (var view in new[] { panel.HistoryText, panel.HistoryBodyText })
            {
                Assert.That(view.text, Does.Contain("ollama pull qwen2.5:3b").And.Contain("失败：ProviderUnavailable"));
                Assert.That(view.text.Contains(Marker), Is.False);
                Assert.That(view.text, Does.Not.Contain("Mock 服务不可用"));
            }
            Assert.That(_clients, Is.EqualTo(1));
            Assert.That(_handler.Calls, Is.EqualTo(4));
            Assert.That(_handler.EvaluationCalls, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator NestedOfflineScopeRestoresFactoryEvenAfterMissingConfiguration()
        {
            var before = DialogueProviderSettings.TestFactory;
            var run = new OfflineDialogueTestRun();
            run.RunStarted(null);
            try
            {
                using var mock = DialogueProviderSettings.CaptureAsync(null).GetAwaiter().GetResult().CreateRuntime();
                Assert.That(mock.SchedulerForTests.ProviderId, Is.EqualTo("MockLLMProvider"));
                DialogueProviderSettings.TestFactory = () => null;
                Assert.Throws<InvalidOperationException>(() => DialogueProviderSettings.CaptureAsync(null));
            }
            finally
            {
                run.RunFinished(null);
            }
            Assert.That(DialogueProviderSettings.TestFactory, Is.SameAs(before));
            Assert.That(_handler.Calls, Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneReloadCancelsActiveTransportAndCreatesCleanRuntime()
        {
            var context = InspectVillage();
            var panel = Panel(context);
            panel.RosterViewForTests.Select(0);
            yield return null;
            var old = _handler;
            var runtime = panel.RuntimeForTests;
            Send(context, panel);
            yield return WaitUntil(() => old.Calls == 1, 3f);
            yield return ReloadVillageForMeasurement();
            Assert.That(old.EvaluationCalls, Is.Zero);
            Assert.That(old.Cancelled, Is.True);
            Assert.That(old.Disposals, Is.EqualTo(1));
            Assert.That(old.Calls, Is.EqualTo(1));
            Assert.That(runtime.IsDisposed, Is.True);
            Assert.That(_captures, Is.EqualTo(2));
            Assert.That(Panel(InspectVillage()).RuntimeForTests.GetMessageCount(Mira), Is.Zero);
            Assert.That(_handler.Calls, Is.Zero);
        }

        [UnityTest]
        public IEnumerator PausedReenableAndStandalonePanelRespectOwnership()
        {
            var context = InspectVillage();
            var panel = Panel(context);
            context.Session.SetPaused(true);
            yield return null;
            var first = _handler;
            panel.enabled = false;
            Assert.That(first.Disposals, Is.Zero);
            context.Coordinator.enabled = false;
            Assert.That(first.Disposals, Is.EqualTo(1));
            context.Coordinator.enabled = true;
            panel.enabled = true;
            yield return null;
            Assert.That(_captures, Is.EqualTo(1));
            Assert.That(_clients, Is.EqualTo(2));
            Assert.That(panel.RuntimeForTests, Is.SameAs(context.Coordinator.DialogueRuntime));
            panel.RosterViewForTests.Select(0);
            yield return null;
            _handler.Gate.SetResult(true);
            Send(context, panel);
            yield return WaitUntil(() => panel.RuntimeForTests.GetPendingRequestId(Mira) == 0, 4f);
            Assert.That(panel.HistoryText.text, Does.Contain("PROVIDER · DeepSeek"));
            Assert.That(_handler.Calls, Is.EqualTo(1));

            yield return WaitUntil(() => context.Coordinator.Affinity.Get(Mira) == 48, 4f);
            Assert.That(_handler.EvaluationCalls, Is.EqualTo(1));
            Assert.That(_handler.EvaluationCloud, Is.True);
            var shared = _handler;
            var field = typeof(NpcDialoguePanelController).GetField("simulationCoordinator",
                BindingFlags.NonPublic | BindingFlags.Instance);
            panel.enabled = false;
            field.SetValue(panel, null);
            panel.enabled = true;
            Assert.That(_captures, Is.EqualTo(2));
            Assert.That(panel.RuntimeForTests, Is.Not.SameAs(context.Coordinator.DialogueRuntime));
            var standalone = _handler;
            panel.enabled = false;
            Assert.That(standalone.Disposals, Is.EqualTo(1));
            Assert.That(shared.Disposals, Is.Zero);
            field.SetValue(panel, context.Coordinator);
            panel.enabled = true;
            Assert.That(panel.RuntimeForTests, Is.SameAs(context.Coordinator.DialogueRuntime));
        }
    }
}
