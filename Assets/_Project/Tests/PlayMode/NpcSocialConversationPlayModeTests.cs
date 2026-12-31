using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcSocialConversationPlayModeTests
    {
        private static NpcSocialCandidate Cand(string id, float x, float z, float social)
        {
            return new NpcSocialCandidate
            {
                NpcId = id,
                DisplayName = id,
                Occupation = "test",
                X = x,
                Z = z,
                IsDoing = true,
                IsResting = false,
                Social = social,
                ExternallyBusy = false
            };
        }

        private static NpcRosterView GetView(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
        }

        private static NpcDialoguePanelController GetController(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcDialoguePanelController>();
        }

        [UnitySetUp]
        public IEnumerator LoadVillage()
        {
            yield return ReloadVillageForMeasurement();
        }
        [UnityTearDown]
        public IEnumerator CleanupAfterSocialTest()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/_Project/Scenes/Village.unity");
            if (scene.IsValid() && scene.isLoaded)
            {
                var context = InspectVillage();
                context.Coordinator.ConversationDirector?.Reset();
                for (var index = 0; index < context.Coordinator.Agents.Count; index++)
                {
                    var driver = context.Coordinator.Agents[index].GetComponent<NpcRoutineDriver>();
                    driver?.EndConversationHold();
                }
            }

            yield return UnloadVillageIfLoaded();
        }

        [UnityTest]
        public IEnumerator AutonomousConversationMirrorsHistoryAndReleases()
        {
            var context = InspectVillage();
            var coordinator = context.Coordinator;
            coordinator.ReplaceConversationLineSourceForTests(
                new MockNpcConversationLineSource(), new NpcSocialConversationConfig());
            context.Session.SetPaused(true);
            yield return null;

            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            var candidates = new[] { Cand(mira, 0f, 0f, 40f), Cand(bran, 1f, 0f, 40f) };

            coordinator.AdvanceSocialWithCandidatesForTests(0.02d, candidates); // invitation
            coordinator.AdvanceSocialWithCandidatesForTests(0.02d, candidates); // accept -> active
            for (var turn = 0; turn < 5; turn++)
            {
                coordinator.AdvanceSocialWithCandidatesForTests(1.6d, candidates);
            }

            var miraMessages = coordinator.DialogueRuntime.GetConversation(mira).Messages;
            var branMessages = coordinator.DialogueRuntime.GetConversation(bran).Messages;

            Assert.That(miraMessages.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(branMessages.Count, Is.EqualTo(miraMessages.Count), "histories mirror each other");
            Assert.That(miraMessages.All(m => m.SourceKind == DialogueSourceKind.NpcConversation), Is.True);
            Assert.That(miraMessages.Any(m => m.Speaker == DialogueSpeaker.OtherNpc), Is.True);
            Assert.That(miraMessages.Any(m => m.Speaker == DialogueSpeaker.Npc), Is.True);
            Assert.That(coordinator.ConversationDirector.IsInConversation(mira), Is.False, "conversation ends and releases");
        }

        [UnityTest]
        public IEnumerator PlayerSubmissionRejectedWhenTargetInConversation()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1); // 布兰
            yield return null;

            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.ForceActiveConversationForTests(mira, bran);

            controller.DialogueInputField.text = "你好，布兰。";
            controller.SendButton.onClick.Invoke();

            Assert.That(controller.StatusText.text, Does.Contain("正在和"));
            Assert.That(controller.StatusText.text, Does.Contain("交谈"));
            Assert.That(controller.StatusText.text, Does.Contain("稍后再试"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "rejection must not write history");
            Assert.That(controller.DialogueInputField.text, Is.EqualTo("你好，布兰。"), "draft preserved on rejection");
        }

        [UnityTest]
        public IEnumerator ApproachArrivalRejectsWhenTargetBecomesBusy()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1);
            yield return null;

            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.ForceActiveConversationForTests(mira, bran);

            controller.DialogueInputField.text = "草稿文本";
            controller.SimulateApproachArrivedForTests("你好，布兰。", null, DialogueSourceKind.FreeText);

            Assert.That(controller.StatusText.text, Does.Contain("正在和"));
            Assert.That(controller.StatusText.text, Does.Contain("稍后再试"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "arrival rejection must not write history");
            Assert.That(controller.DialogueInputField.text, Is.EqualTo("草稿文本"), "draft preserved on arrival rejection");
        }

        [UnityTest]
        public IEnumerator ConversationHoldFreezesNeedsThenCatchesUpOnRelease()
        {
            var context = InspectVillage();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var miraAgent = context.Coordinator.Agents[0];
            var otherDriver = context.Coordinator.Agents[2].GetComponent<NpcRoutineDriver>();
            var driver = miraAgent.GetComponent<NpcRoutineDriver>();

            yield return WaitUntil(() => driver.IsBound && driver.CurrentPhase == NpcActivityPhase.Doing, 90f);
            Assert.That(driver.BeginConversationHold(), Is.True);
            var targetBefore = driver.CurrentTarget;

            var needsHeldStart = driver.CurrentNeeds;
            var deadline = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            var needsHeldEnd = driver.CurrentNeeds;
            Assert.That(needsHeldEnd.Fatigue, Is.EqualTo(needsHeldStart.Fatigue).Within(0.001f),
                "needs must not integrate while held");
            Assert.That(driver.CurrentTarget, Is.EqualTo(targetBefore), "hold must not change the routine target");
            Assert.That(otherDriver == null || !otherDriver.IsConversationHeld, Is.True,
                "hold must not leak to other NPCs");

            driver.EndConversationHold();
            yield return null;
            yield return null;
            var needsAfterRelease = driver.CurrentNeeds;
            Assert.That(needsAfterRelease.Fatigue, Is.GreaterThan(needsHeldEnd.Fatigue),
                "release catch-up integrates needs via existing rules");
        }

        [UnityTest]
        public IEnumerator SceneReloadClearsNpcConversationHistory()
        {
            var context = InspectVillage();
            var coordinator = context.Coordinator;
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("测试台词。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, context.Session.CurrentSnapshot);
            Assert.That(coordinator.DialogueRuntime.GetConversation(mira).Messages.Count, Is.GreaterThan(0));

            yield return ReloadVillageForMeasurement();

            var refreshed = InspectVillage();
            var refreshedMira = refreshed.Coordinator.Agents[0].NpcId.Value;
            Assert.That(refreshed.Coordinator.DialogueRuntime.GetConversation(refreshedMira).Messages.Count,
                Is.EqualTo(0), "reload clears in-memory history");
        }

        [UnityTest]
        public IEnumerator NpcConversationHistoryDisplayIsStable()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            context.Session.SetPaused(true);
            view.Select(0);
            yield return null;

            var coordinator = context.Coordinator;
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("稳定帧台词。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, context.Session.CurrentSnapshot);
            yield return null;
            yield return null;

            var baseline = controller.HistoryFormatCount;
            for (var index = 0; index < 6; index++)
            {
                yield return null;
            }

            Assert.That(controller.HistoryFormatCount, Is.EqualTo(baseline),
                "stable frames must not rebuild history text");
        }
        private static void AssertCandidatePoolReused(
            NpcSimulationCoordinator coordinator,
            IReadOnlyList<NpcSocialCandidate> buffer,
            List<NpcSocialCandidate> references)
        {
            Assert.That(coordinator.CandidateBufferForTests, Is.SameAs(buffer), "candidate buffer instance must be stable");
            Assert.That(buffer.Count, Is.EqualTo(references.Count), "candidate buffer size must stay fixed");
            for (var index = 0; index < references.Count; index++)
            {
                Assert.That(ReferenceEquals(buffer[index], references[index]), Is.True,
                    "BuildCandidates must reuse the pooled candidate instance at index " + index);
            }
        }

        [UnityTest]
        public IEnumerator StableFramesDoNotAllocatePerFrameInSocialPath()
        {
            var context = InspectVillage();
            var coordinator = context.Coordinator;
            if (!coordinator.IsBound)
            {
                yield return WaitUntil(() => coordinator.IsBound, 15f);
            }

            Assert.That(coordinator.IsBound, Is.True,
                "coordinator must be bound so the measurement covers the real per-frame social path");

            // The measured window drives the real per-frame path used by ConsumeSimulationFrame/Update:
            // AdvanceSocialConversations -> BuildCandidates -> DetectArrivals -> director.Advance -> ApplySocialTick.
            // Selection is parked far in the future and the social-seek threshold is 0 so no invitation or
            // conversation object is created inside the measured windows.
            var config = new NpcSocialConversationConfig
            {
                TurnIntervalSeconds = 1000d,
                SelectionIntervalSeconds = 100000d,
                MaxConversationSeconds = 1000000d,
                MaxTurns = 100000,
                CooldownSeconds = 100000d,
                SocialSeekThreshold = 0f
            };
            coordinator.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource(), config);

            for (var warm = 0; warm < 200; warm++)
            {
                coordinator.AdvanceSocialFrameForTests(0.0001d);
            }

            var buffer = coordinator.CandidateBufferForTests;
            Assert.That(buffer.Count, Is.GreaterThanOrEqualTo(1),
                "the real per-frame path must populate the candidate buffer from npcAgents");
            var references = new List<NpcSocialCandidate>(buffer.Count);
            for (var index = 0; index < buffer.Count; index++)
            {
                references.Add(buffer[index]);
            }

            var w1Start = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 200; i++)
            {
                coordinator.AdvanceSocialFrameForTests(0.0001d);
            }

            var w1End = GC.GetAllocatedBytesForCurrentThread();
            AssertCandidatePoolReused(coordinator, buffer, references);

            var w2Start = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 200; i++)
            {
                coordinator.AdvanceSocialFrameForTests(0.0001d);
            }

            var w2End = GC.GetAllocatedBytesForCurrentThread();
            AssertCandidatePoolReused(coordinator, buffer, references);

            var window1 = w1End - w1Start;
            var window2 = w2End - w2Start;
            Debug.Log("[NpcSocialAlloc] realPath window1=" + window1 + " window2=" + window2 +
                " perFrame1=" + (window1 / 200.0).ToString("F2") + " perFrame2=" + (window2 / 200.0).ToString("F2") +
                " candidates=" + buffer.Count);

            Assert.That(window1, Is.LessThan(8192), "window1 allocation should be a small constant, actual=" + window1);
            Assert.That(window2, Is.LessThan(8192), "window2 allocation should be a small constant, actual=" + window2);
            Assert.That(window2, Is.LessThanOrEqualTo(window1 + 1024), "allocation must not grow per frame");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StatusLineNeverOverlapsHistoryText()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1); // 布兰
            yield return null;

            // Seed one real history line so the history "first line" is an NPC record rather than the placeholder.
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                coordinator.Agents[0].NpcId.Value, "米拉", "npc.blacksmith.bran", "布兰",
                new DialogueResponse("状态行重叠测试历史台词。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, context.Session.CurrentSnapshot);
            yield return null;
            Assert.That(controller.HistoryText.text, Does.Contain("状态行重叠测试历史台词"), "history first line is rendered");

            // "正在和…交谈，稍后再试" through the real busy-reject flow.
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.ForceActiveConversationForTests(mira, bran);
            controller.DialogueInputField.text = "你好，布兰。";
            controller.SendButton.onClick.Invoke();
            yield return null;
            Assert.That(controller.StatusText.text, Does.Contain("正在和"), "busy rejection status is visible");
            Assert.That(controller.StatusText.text, Does.Contain("稍后再试"));
            AssertStatusLineClearsHistory(controller, "busy rejection");

            // "正在接近 …" and the longest current status must also stay clear of the history first line.
            var statusText = controller.StatusText;
            var originalStatus = statusText.text;
            try
            {
                statusText.text = "正在接近 米拉…";
                AssertStatusLineClearsHistory(controller, "approach");
                statusText.text = "托马斯正在和欧文交谈，稍后再试";
                AssertStatusLineClearsHistory(controller, "longest status");
            }
            finally
            {
                statusText.text = originalStatus;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StatusLineNeverCoveredByTallHistoryText()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1); // 布兰
            yield return null;

            // Three NPC records, each long enough to wrap to two lines at font 13 / 360px width (~six rendered lines).
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            var stamp = context.Session.CurrentSnapshot;
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("集市今天很热闹，要不要一起去看看？", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, stamp);
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                bran, "布兰", mira, "米拉",
                new DialogueResponse("好，收工后一起去，正好散散心。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, stamp);
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("那就这么定了，回头见。", DialogueIntent.Leave),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, stamp);
            yield return null;
            yield return null;
            Assert.That(controller.HistoryText.text, Does.Contain("集市今天很热闹"), "three seeded history records are rendered");

            controller.StatusText.text = "接近失败：被阻挡，无法继续前进。";
            yield return null;
            AssertStatusLineClearsHistory(controller, "blocked approach");

            var historyText = controller.HistoryText;
            var historyRect = historyText.rectTransform;
            var body = historyRect.parent as RectTransform;
            historyText.ForceMeshUpdate();
            Assert.That(historyText.textInfo.lineCount, Is.GreaterThanOrEqualTo(3), "history renders multiple lines");
            Assert.That(historyText.verticalAlignment, Is.EqualTo(VerticalAlignmentOptions.Top),
                "history must be top-aligned so tall content cannot grow upward over the status line");
            var historyCorners = new Vector3[4];
            historyRect.GetWorldCorners(historyCorners);
            var historyRectTop = body.InverseTransformPoint(historyCorners[1]).y;
            var historyRenderedTop = body.InverseTransformPoint(
                historyRect.TransformPoint(new Vector3(0f, historyText.textBounds.max.y, 0f))).y;
            Assert.That(historyRenderedTop, Is.LessThanOrEqualTo(historyRectTop + 0.5f),
                "history rendered content must not grow above its own rect top");
            Assert.That(historyText.overflowMode, Is.Not.EqualTo(TextOverflowModes.Overflow),
                "history overflow must clip or ellipsize instead of spilling out");
            Assert.That(historyText.preferredHeight <= historyRect.rect.height + 0.5f ||
                        historyText.overflowMode != TextOverflowModes.Overflow, Is.True,
                "history content must fit its rect or be clipped by the overflow mode");
            yield return null;
        }
        private static void AssertStatusLineClearsHistory(NpcDialoguePanelController controller, string label)
        {
            var statusText = controller.StatusText;
            var historyText = controller.HistoryText;
            var statusRect = statusText.rectTransform;
            var historyRect = historyText.rectTransform;
            var body = statusRect.parent as RectTransform;
            Assert.That(body, Is.Not.Null, label + ": status has a parent");
            Assert.That(ReferenceEquals(historyRect.parent, body), Is.True, label + ": status and history share a parent");

            var statusCorners = new Vector3[4];
            var historyCorners = new Vector3[4];
            statusRect.GetWorldCorners(statusCorners);
            historyRect.GetWorldCorners(historyCorners);
            var statusRectBottom = body.InverseTransformPoint(statusCorners[0]).y;
            var historyRectTop = body.InverseTransformPoint(historyCorners[1]).y;
            Assert.That(statusRectBottom, Is.GreaterThanOrEqualTo(historyRectTop), label + ": status rect must end at or above history rect (y-up)");
            Assert.That(statusRectBottom - historyRectTop, Is.GreaterThanOrEqualTo(2f), label + ": status/history rect gap must be >= 2px");

            statusText.ForceMeshUpdate();
            historyText.ForceMeshUpdate();

            Assert.That(statusText.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis), label + ": status must ellipsize");
            Assert.That(statusText.textInfo.lineCount, Is.EqualTo(1), label + ": status must stay on a single line");
            Assert.That(statusText.preferredHeight, Is.LessThanOrEqualTo(statusRect.rect.height + 0.5f),
                label + ": rendered status height must fit inside its rect");
            Assert.That(statusText.preferredWidth, Is.LessThanOrEqualTo(statusRect.rect.width + 0.5f),
                label + ": status text fits within its width");
            Assert.That(historyText.preferredHeight, Is.LessThanOrEqualTo(historyRect.rect.height + 0.5f),
                label + ": history text must fit inside its rect");

            var statusTextBottom = body.InverseTransformPoint(
                statusRect.TransformPoint(new Vector3(0f, statusText.textBounds.min.y, 0f))).y;
            var historyTextTop = body.InverseTransformPoint(
                historyRect.TransformPoint(new Vector3(0f, historyText.textBounds.max.y, 0f))).y;
            Assert.That(statusTextBottom, Is.GreaterThan(historyTextTop),
                label + ": rendered status text must not overlap the history first line");
        }
    }
}