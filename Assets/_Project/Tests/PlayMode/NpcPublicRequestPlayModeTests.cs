using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcPublicRequestPlayModeTests
    {
        private static readonly AnchorId Tavern = AnchorId.Create("anchor.tavern.entrance");
        private const string Mira = "npc.farmer.mira";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return ReloadVillageForMeasurement();
        }

        [UnityTest]
        public IEnumerator PausedProposalWaitsThenTravelsAndDwellsWithPanelOpen()
        {
            var context = InspectVillage();
            var panel = SelectMira(context);
            context.Session.SetPaused(true);
            yield return null;
            var originalRevision = context.Runtime.Revision;
            var worker = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(worker.TryBeginSlack(context.Session.CurrentSnapshot.TotalGameSeconds / 60), Is.True);
            Send(context, panel, "去酒馆等我");
            Assert.That(worker.Slacking, Is.False);
            yield return WaitUntil(() => HasNotice(panel, "已接受"), 4f);
            Assert.That(context.Runtime.Revision, Is.EqualTo(originalRevision));
            Assert.That(context.Runtime.TargetAnchorId, Is.Not.EqualTo(Tavern));
            Send(context, panel, "去井边待一会儿");
            yield return WaitUntil(() => HasNotice(panel, "已有赴约请求"), 4f);
            Send(context, panel, "再见");
            yield return WaitUntil(() => panel.RuntimeForTests.GetConversation(Mira).Messages.Any(
                message => message.Speaker == DialogueSpeaker.Npc && message.Intent == DialogueIntent.Leave), 4f);
            Assert.That(context.Runtime.Revision, Is.EqualTo(originalRevision));

            Assert.That(context.Coordinator.HasPlayerConversation, Is.False);
            Assert.That(HasNotice(panel, "本次对话已结束。"), Is.True);
            context.Session.SetTimeScale(WorldTimeScale.Four);
            context.Session.SetPaused(false);
            yield return WaitUntil(() => context.Runtime.TargetAnchorId == Tavern, 6f);
            Assert.That(panel.isActiveAndEnabled, Is.True);
            Assert.That(panel.SelectedNpcIdForTests, Is.EqualTo(Mira));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived ||
                                       HasNotice(panel, "请求失败"), 27f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived), panel.HistoryText.text);
            var arrivalPosition = context.Runtime.CurrentPosition;
            var requestRevision = context.Runtime.Revision;
            context.Session.SetPaused(true);
            for (var frame = 0; frame < 5; frame++) yield return null;
            Assert.That(context.Runtime.CurrentPosition, Is.EqualTo(arrivalPosition));
            Assert.That(context.Runtime.Revision, Is.EqualTo(requestRevision));
            Assert.That(HasNotice(panel, "请求已完成"), Is.False);

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            context.Session.SetPaused(false);
            yield return WaitUntil(() => HasNotice(panel, "请求已完成"), 6f);
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(AnchorId.Create("anchor.farm.field_work")));
            var ledger = context.Coordinator.Affinity;
            CollectionAssert.AreEqual(new[] { -2, 2 }, ledger.Audit.Where(a => a.From == Mira).Select(a => a.Delta));
            Assert.That(ledger.Get(Mira), Is.EqualTo(50));
        }

        [UnityTest]
        public IEnumerator ReplacingNavigationDoesNotCancelTheOtherOwnersCommand()
        {
            var context = InspectVillage();
            var panel = SelectMira(context);
            yield return null;
            context.Session.SetTimeScale(WorldTimeScale.Four);
            Send(context, panel, "去酒馆等我");
            yield return WaitUntil(() => context.Runtime.TargetAnchorId == Tavern, 8f);
            var externalTarget = AnchorId.Create("anchor.farm.stable_entrance");
            Assert.That(context.Runtime.TryMoveTo(externalTarget), Is.True);
            var externalRevision = context.Runtime.Revision;
            yield return WaitUntil(() => HasNotice(panel, "导航已被替换"), 4f);
            Assert.That(context.Runtime.Revision, Is.EqualTo(externalRevision));
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(externalTarget));
            Assert.That(context.Runtime.State, Is.Not.EqualTo(NpcNavigationState.Cancelled));
        }

        [UnityTest]
        public IEnumerator SuccessfulNewTurnCancelsBeforeTheNextNavigationStep()
        {
            var context = InspectVillage();
            var panel = SelectMira(context);
            yield return null;
            context.Session.SetTimeScale(WorldTimeScale.Four);
            Send(context, panel, "去酒馆等我");
            yield return WaitUntil(() => context.Runtime.TargetAnchorId == Tavern, 8f);

            // A paused frame still processes conversation cancellation before any simulated movement.
            context.Session.SetPaused(true);
            var position = context.Runtime.CurrentPosition;
            Send(context, panel, "先聊一下");
            yield return WaitUntil(() => HasNotice(panel, "开始新的交谈"), 4f);
            Assert.That(context.Runtime.CurrentPosition, Is.EqualTo(position));
            Assert.That(context.Runtime.TargetAnchorId, Is.Not.EqualTo(Tavern));
            Assert.That(panel.RuntimeForTests.GetConversation(Mira).Messages.Count(
                message => message.Text.Contains("开始新的交谈")), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator CandidateRejectedDuringRestDoesNotPublishTheProvidersPromise()
        {
            var context = InspectVillage();
            var roster = context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
            var panel = roster.GetComponent<NpcDialoguePanelController>();
            var owen = context.Coordinator.Agents.Select((agent, index) => (agent, index))
                .First(entry => entry.agent.name == "TavernKeeperOwen");
            roster.Select(owen.index);
            context.Session.SetPaused(true);
            yield return null;

            var driver = owen.agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver.IsRestingForRequest, Is.True);
            var revision = owen.agent.NavigationRuntime.Revision;
            var provider = new MockLLMProvider(new[] { MockLLMProviderStep.Raw(
                "{\"text\":\"好，我这就去\",\"intent\":\"continue\",\"request\":{\"type\":\"go_to\",\"place\":\"tavern\"}}") });
            panel.ReplaceRuntimeForTests(provider);
            PlacePlayerWithinTalkDistance(context, owen.agent);
            panel.DialogueInputField.text = "去酒馆等我";
            panel.DialogueInputField.onSubmit.Invoke(panel.DialogueInputField.text);
            yield return WaitUntil(() => panel.HistoryEntryCount >= 2, 4f);
            var messages = panel.RuntimeForTests.GetConversation(owen.agent.NpcId.Value).Messages;
            Assert.That(messages.Last().Speaker, Is.EqualTo(DialogueSpeaker.System));
            Assert.That(messages.Last().Text, Does.Contain("正在休息"));
            Assert.That(messages.Any(message => message.Text.Contains("这就去")), Is.False);
            Assert.That(owen.agent.NavigationRuntime.Revision, Is.EqualTo(revision));
        }

        [UnityTest]
        public IEnumerator HidingPanelCancelsPendingEvenWhenSimulationIsPaused()
        {
            yield return VerifyBindingLoss(false);
        }

        [UnityTest]
        public IEnumerator LosingResidentModeCancelsPendingEvenWhenSimulationIsPaused()
        {
            yield return VerifyBindingLoss(true);
        }

        private static IEnumerator VerifyBindingLoss(bool switchMode)
        {
            var context = InspectVillage();
            var panel = SelectMira(context);
            context.Session.SetPaused(true);
            yield return null;
            var gate = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            var mock = new MockLLMProvider(new[] { new MockLLMProviderStep(_ => gate.Task) });
            panel.ReplaceRuntimeForTests(mock);
            var runtime = panel.RuntimeForTests;
            Send(context, panel, "去酒馆等我");
            yield return WaitUntil(() => mock.CallCount == 1, 4f);
            var revision = context.Runtime.Revision;
            if (switchMode)
                Assert.That(panel.CameraSystemForTests.RequestToggle(), Is.True);
            else
                panel.gameObject.SetActive(false);

            yield return WaitUntil(() => runtime.GetPendingRequestId(Mira) == 0, 4f);
            gate.SetResult(new LLMProviderResponse(
                "{\"text\":\"迟到候选\",\"intent\":\"continue\",\"request\":{\"type\":\"go_to\",\"place\":\"tavern\"}}"));
            for (var frame = 0; frame < 5; frame++) yield return null;
            var messages = runtime.GetConversation(Mira).Messages;
            Assert.That(messages.Count, Is.EqualTo(2));
            Assert.That(messages.Last().FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
            Assert.That(context.Runtime.Revision, Is.EqualTo(revision));
            Assert.That(context.Runtime.TargetAnchorId, Is.Not.EqualTo(Tavern));
        }

        [UnityTest]
        public IEnumerator PanelOwnedRuntimeStillDrainsItsOwnTurnWhilePaused()
        {
            var context = InspectVillage();
            var panel = SelectMira(context);
            context.Session.SetPaused(true);
            yield return null;
            typeof(NpcDialoguePanelController)
                .GetField("simulationCoordinator", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(panel, null);
            panel.ReplaceRuntimeForTests(new MockLLMProvider());
            Send(context, panel, "去酒馆等我");
            yield return WaitUntil(() => panel.HistoryEntryCount >= 2 &&
                panel.RuntimeForTests.GetPendingRequestId(Mira) == 0, 4f);
            Assert.That(panel.RuntimeForTests, Is.Not.SameAs(context.Coordinator.DialogueRuntime));
            Assert.That(panel.RuntimeForTests.GetConversation(Mira).Messages.Last().Speaker, Is.EqualTo(DialogueSpeaker.Npc));
            Assert.That(context.Coordinator.DialogueRuntime.GetMessageCount(Mira), Is.Zero);
            Assert.That(context.Runtime.TargetAnchorId, Is.Not.EqualTo(Tavern));
        }

        private static NpcDialoguePanelController SelectMira(VillageNpcContext context)
        {
            var roster = context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
            roster.Select(0);
            var panel = roster.GetComponent<NpcDialoguePanelController>();
            panel.ReplaceRuntimeForTests(new MockLLMProvider());
            return panel;
        }

        private static void Send(VillageNpcContext context, NpcDialoguePanelController panel, string text)
        {
            PlacePlayerWithinTalkDistance(context, context.Agent);
            panel.DialogueInputField.text = text;
            panel.DialogueInputField.onSubmit.Invoke(text);
        }

        private static bool HasNotice(NpcDialoguePanelController panel, string fragment)
        {
            return panel.RuntimeForTests.GetConversation(Mira).Messages.Any(
                message => message.Speaker == DialogueSpeaker.System && message.Text.Contains(fragment));
        }
    }
}
