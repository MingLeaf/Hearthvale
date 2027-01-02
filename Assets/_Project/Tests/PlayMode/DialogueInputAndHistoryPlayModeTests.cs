using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    /// <summary>
    /// Window 13 PlayMode coverage for tasks 7.2-7.6: free-text submit, quick phrases, intent rules,
    /// the independent history panel, observer-mode gating and text-focus input suppression.
    /// </summary>
    public sealed class DialogueInputAndHistoryPlayModeTests : InputTestFixture
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string MiraId = "npc.farmer.mira";
        private const string BranId = "npc.blacksmith.bran";

        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.SetInternalFeatureFlag("PARANOID_READ_VALUE_CACHING_CHECKS", false);
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            if (_mouse != null && _mouse.added)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            base.TearDown();
        }

        [UnityTearDown]
        public IEnumerator TearDownVillage()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("DialogueInputHistoryTestHost");
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        // ------------------------------------------------------------------ 7.2 free text

        [UnityTest]
        public IEnumerator FreeTextSubmitsViaEnterAndSendButtonWithMockIntentAndAuthoritativeTime()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var input = controller.DialogueInputField;
            Assert.That(input, Is.Not.Null, "DialogueInput");
            Assert.That(input.interactable, Is.True, "DialogueInput interactable in stable resident mode");
            var agent = context.Coordinator.Agents[0];

            PlacePlayerWithinTalkDistance(context, agent);
            var snapshotBefore = context.Session.CurrentSnapshot;
            input.text = "你好，米拉";
            input.onSubmit.Invoke(input.text);
            var snapshotAfter = context.Session.CurrentSnapshot;
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "in-range enter submit must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);

            var conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages.Count, Is.EqualTo(2));
            var playerMessage = conversation.Messages[0];
            var reply = conversation.Messages[1];
            Assert.That(playerMessage.Speaker, Is.EqualTo(DialogueSpeaker.Player));
            Assert.That(playerMessage.SourceKind, Is.EqualTo(DialogueSourceKind.FreeText), "free text source kind");
            Assert.That(playerMessage.Text, Is.EqualTo("你好，米拉"));
            Assert.That(playerMessage.Timestamp.TotalGameSeconds, Is.GreaterThanOrEqualTo(snapshotBefore.TotalGameSeconds));
            Assert.That(playerMessage.Timestamp.TotalGameSeconds, Is.LessThanOrEqualTo(snapshotAfter.TotalGameSeconds + 0.0001));
            Assert.That(reply.Speaker, Is.EqualTo(DialogueSpeaker.Npc));
            Assert.That(reply.ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
            Assert.That(reply.ProviderId, Is.EqualTo("MockLLMProvider"));
            Assert.That(reply.Intent, Is.EqualTo(DialogueIntent.Continue));
            Assert.That(reply.Text, Is.Not.Empty);

            var history = controller.HistoryText.text;
            Assert.That(history, Does.Contain("你（自由输入）> 你好，米拉"));
            Assert.That(history, Does.Contain("MOCK · MockLLMProvider · 意图：继续"));
            Assert.That(history, Does.Contain(Stamp(playerMessage.Timestamp)), "authoritative world time stamp");
            Assert.That(input.text, Is.Empty, "successful free-text submit clears the input");

            PlacePlayerWithinTalkDistance(context, agent);
            input.text = "再见，米拉";
            controller.SendButton.onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "in-range send-button submit must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 4 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);

            conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages.Count, Is.EqualTo(5));
            Assert.That(conversation.Messages[4].Speaker, Is.EqualTo(DialogueSpeaker.System));
            Assert.That(conversation.Messages[4].Text, Is.EqualTo("本次对话已结束。"));
            Assert.That(context.Coordinator.HasPlayerConversation, Is.False);
            Assert.That(controller.SendButton.interactable, Is.False);
            Assert.That(conversation.Messages[2].Speaker, Is.EqualTo(DialogueSpeaker.Player));
            Assert.That(conversation.Messages[2].SourceKind, Is.EqualTo(DialogueSourceKind.FreeText));
            Assert.That(conversation.Messages[3].Intent, Is.EqualTo(DialogueIntent.Leave), "farewell text resolves leave");
            Assert.That(conversation.Messages[3].ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
            Assert.That(controller.HistoryText.text, Does.Contain("意图：离开"));
            Assert.That(input.text, Is.Empty, "send-button submit also clears the input");
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(0), "in-range submits must not pathfind");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"));
        }

        [UnityTest]
        public IEnumerator QuickPhraseSendsFixedUtteranceWithHintAndKeepsEditingText()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;

            var capturing = new CapturingProvider(new MockLLMProvider());
            controller.ReplaceRuntimeForTests(capturing);
            yield return null;
            yield return WaitFrames(2);

            var input = controller.DialogueInputField;
            var agent = context.Coordinator.Agents[0];
            PlacePlayerWithinTalkDistance(context, agent);
            input.text = "草稿正在编辑";
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "in-range quick phrase must not approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);

            var conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages.Count, Is.EqualTo(2));
            var playerMessage = conversation.Messages[0];
            Assert.That(playerMessage.Text, Is.EqualTo("你好，米拉。"), "fixed quick phrase utterance");
            Assert.That(playerMessage.SourceKind, Is.EqualTo(DialogueSourceKind.FixedOption));
            Assert.That(controller.HistoryText.text, Does.Contain("你（快捷短语）> 你好，米拉。"));
            Assert.That(input.text, Is.EqualTo("草稿正在编辑"), "quick phrase must not overwrite the text being edited");
            Assert.That(capturing.RequestCount, Is.EqualTo(1));
            Assert.That(capturing.LastRequest.QuickOptionHint, Is.EqualTo(DialogueOption.Greeting), "quick option hint is attached");
            Assert.That(capturing.LastRequest.PlayerUtterance, Is.EqualTo("你好，米拉。"));
            Assert.That(conversation.Messages[1].Intent, Is.EqualTo(DialogueIntent.Continue));
        }

        [UnityTest]
        public IEnumerator InvalidInputShowsVisibleReasonAndLeavesHistoryPendingAndRevisionUntouched()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            view.Select(0);
            yield return null;

            var counting = new CapturingProvider(new MockLLMProvider());
            controller.ReplaceRuntimeForTests(counting);
            yield return null;
            yield return WaitFrames(2);
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);

            var input = controller.DialogueInputField;
            var revisionBefore = controller.RuntimeForTests.GetConversationRevision(MiraId);
            var pendingBefore = controller.RuntimeForTests.GetPendingRequestId(MiraId);
            var formatBefore = controller.HistoryFormatCount;
            var historyBefore = controller.HistoryText.text;

            var cases = new[]
            {
                (raw: string.Empty, reason: "请输入内容后再发送。"),
                (raw: "   \t ", reason: "请输入内容后再发送。"),
                (raw: new string('字', 101), reason: "消息过长：最多 100 个字符（按文本元素计），请精简后再发送。"),
                (raw: "你好\n世界", reason: "消息包含不允许的控制字符（如换行、制表符），请修改后再发送。"),
                (raw: "a\tb", reason: "消息包含不允许的控制字符（如换行、制表符），请修改后再发送。")
            };

            for (var index = 0; index < cases.Length; index++)
            {
                input.text = cases[index].raw;
                if (index % 2 == 0)
                {
                    controller.SendButton.onClick.Invoke();
                }
                else
                {
                    input.onSubmit.Invoke(input.text);
                }

                Assert.That(controller.StatusText.text, Is.EqualTo(cases[index].reason), "visible reason, case " + index);
                Assert.That(input.text, Is.EqualTo(cases[index].raw), "invalid text is kept for editing, case " + index);
                Assert.That(controller.RuntimeForTests.GetConversationRevision(MiraId), Is.EqualTo(revisionBefore), "revision, case " + index);
                Assert.That(controller.RuntimeForTests.GetPendingRequestId(MiraId), Is.EqualTo(pendingBefore), "pending, case " + index);
                Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "history count, case " + index);
                Assert.That(controller.HistoryFormatCount, Is.EqualTo(formatBefore), "history formatting, case " + index);
                Assert.That(controller.HistoryText.text, Is.EqualTo(historyBefore), "history text, case " + index);
                Assert.That(counting.RequestCount, Is.EqualTo(0), "no provider call, case " + index);
            }
        }

        // ------------------------------------------------------------------ 7.3 intent

        [UnityTest]
        public IEnumerator IntentFollowsParsedTextAndLeaveClosesOnceAndAllowsReopeningAfterCooldown()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var agent = context.Coordinator.Agents[0];
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var input = controller.DialogueInputField;
            // Disabled motors cannot complete a pre-existing route during the two cooldowns.
            // Stop routes before taking the baseline, then require every state and revision to match.
            foreach (var resident in context.Coordinator.Agents)
                resident.NavigationRuntime.TryCancel();
            var npcBefore = CaptureNpcState(context);

            // 1) farewell free text resolves to leave
            PlacePlayerWithinTalkDistance(context, agent);
            input.text = "我先走了，回头见。";
            input.onSubmit.Invoke(input.text);
            yield return WaitForExchange(controller, 3);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(3));

            var conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages[1].Intent, Is.EqualTo(DialogueIntent.Leave), "farewell text resolves leave");
            Assert.That(conversation.Messages[1].ProviderId, Is.EqualTo("MockLLMProvider"));
            Assert.That(controller.HistoryText.text, Does.Contain("意图：离开"));
            Assert.That(controller.HistoryPanelOpen, Is.False, "history remains available");
            Assert.That(controller.HistoryButton.interactable, Is.True);

            Assert.That(conversation.Messages[2].Text, Is.EqualTo("本次对话已结束。"));
            input.text = "留存草稿";
            controller.SendButton.onClick.Invoke();
            Assert.That(input.text, Is.EqualTo("留存草稿"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(3));
            controller.SimulateApproachArrivedForTests(input.text, null, DialogueSourceKind.FreeText);
            Assert.That(controller.StatusText.text, Does.Contain("稍后再聊"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(3));
            Assert.That(input.text, Is.EqualTo("留存草稿"));
            view.Select(1);
            yield return WaitFrames(2);
            Assert.That(controller.SendButton.interactable, Is.True);
            view.Select(0);
            yield return WaitFrames(2);
            Assert.That(controller.SendButton.interactable, Is.False);
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => controller.SendButton.interactable, 5f);
            context.Session.SetTimeScale(WorldTimeScale.One);

            // 2) plain text -> continue
            PlacePlayerWithinTalkDistance(context, agent);
            input.text = "今天天气不错";
            controller.SendButton.onClick.Invoke();
            yield return WaitForExchange(controller, 5);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(5));
            conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages[4].Intent, Is.EqualTo(DialogueIntent.Continue), "plain text resolves continue");
            Assert.That(controller.HistoryText.text, Does.Contain("意图：继续"));

            // 3) farewell quick phrase -> leave
            PlacePlayerWithinTalkDistance(context, agent);
            controller.DialogueButton(3).onClick.Invoke();
            yield return WaitForExchange(controller, 8);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(8));
            conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages[5].Text, Is.EqualTo("我先走了，回头见。"));
            Assert.That(conversation.Messages[6].Intent, Is.EqualTo(DialogueIntent.Leave), "farewell quick phrase resolves leave");

            Assert.That(conversation.Messages[7].Text, Is.EqualTo("本次对话已结束。"));
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => controller.SendButton.interactable, 5f);
            context.Session.SetTimeScale(WorldTimeScale.One);

            // 4) greeting quick phrase -> continue
            PlacePlayerWithinTalkDistance(context, agent);
            controller.DialogueButton(0).onClick.Invoke();
            yield return WaitForExchange(controller, 10);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(10));
            conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages[9].Intent, Is.EqualTo(DialogueIntent.Continue), "greeting quick phrase resolves continue");

            // The reopened conversation accepts another player turn.
            PlacePlayerWithinTalkDistance(context, agent);
            input.text = "还能继续聊吗";
            input.onSubmit.Invoke(input.text);
            yield return WaitForExchange(controller, 12);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(12));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(12), "dialogue remains usable after leave");

            var npcAfter = CaptureNpcState(context);
            AssertNpcStateUnchanged(npcBefore, npcAfter, "leave dialogue");
        }

        // ------------------------------------------------------------------ 7.4 history panel

        [UnityTest]
        public IEnumerator HistoryPanelShowsFullHistoryScrollsRefreshesFollowsSelectionAndKeepsMainPanelToThree()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;

            var runtime = controller.RuntimeForTests;
            var profile = new LLMNpcProfile("米拉", "农夫");
            var snapshot = context.Session.CurrentSnapshot;
            const int exchanges = 10;
            for (var index = 0; index < exchanges; index++)
            {
                var before = runtime.GetMessageCount(MiraId);
                runtime.SubmitUtterance(MiraId, profile,
                    "历史消息 " + index + "：用于验证完整历史面板滚动的较长中文内容。",
                    null, DialogueSourceKind.FreeText, snapshot);
                yield return WaitUntil(
                    () => runtime.GetMessageCount(MiraId) >= before + 2 && runtime.GetPendingRequestId(MiraId) == 0,
                    2f);
                Assert.That(runtime.GetMessageCount(MiraId), Is.EqualTo(before + 2), "exchange " + index);
            }

            yield return null;
            yield return null;

            var mainText = controller.HistoryText.text;
            Assert.That(mainText, Does.Contain("… 更早 17 条"), "main panel keeps the latest three and counts the rest");
            Assert.That(mainText.Split('\n').Length, Is.EqualTo(4), "main panel: older-count line + 3 latest messages");

            controller.HistoryButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(controller.HistoryPanelOpen, Is.True);
            Assert.That(controller.HistoryPanelRoot.activeSelf, Is.True, "independent history panel shown");
            Assert.That(controller.HistoryTitleText.text, Is.EqualTo("米拉 的完整历史（20 条）"));
            var body = controller.HistoryBodyText.text;
            Assert.That(body.Split('\n').Length, Is.EqualTo(20), "full history lists every message");
            Assert.That(body, Does.Contain("历史消息 0："));
            Assert.That(body, Does.Contain("历史消息 9："));
            Assert.That(controller.HistoryScrollRect.verticalNormalizedPosition, Is.EqualTo(0f).Within(0.001f),
                "history panel opens scrolled to the newest message");

            var contentHeight = controller.HistoryScrollRect.content.rect.height;
            var viewportHeight = controller.HistoryScrollRect.viewport.rect.height;
            Assert.That(contentHeight, Is.GreaterThan(viewportHeight), "history content must overflow the viewport to scroll");

            // Wheel scroll over the history panel scrolls the content.
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return null;
            var scrollRectTransform = (RectTransform)controller.HistoryScrollRect.transform;
            var scrollPoint = RectTransformUtility.WorldToScreenPoint(
                null, scrollRectTransform.TransformPoint(scrollRectTransform.rect.center));
            Move(_mouse.position, scrollPoint);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.IsPointerOverGameObject(), Is.True, "pointer over history panel");
            var scrollBefore = controller.HistoryScrollRect.verticalNormalizedPosition;
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            Assert.That(controller.HistoryScrollRect.verticalNormalizedPosition, Is.GreaterThan(scrollBefore + 0.01f),
                "mouse wheel scrolls the history content");
            Move(_mouse.position, new Vector2(Screen.width * 0.5f, Screen.height * 0.1f));
            yield return null;

            // New message arrives while the panel is open -> refreshes.
            var input = controller.DialogueInputField;
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            input.text = "打开面板时的新消息";
            input.onSubmit.Invoke(input.text);
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 22 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            yield return null;
            Assert.That(controller.HistoryTitleText.text, Is.EqualTo("米拉 的完整历史（22 条）"));
            Assert.That(controller.HistoryBodyText.text, Does.Contain("打开面板时的新消息"));

            // Switching the selected NPC follows the selection.
            view.Select(1);
            yield return null;
            yield return null;
            Assert.That(controller.HistoryTitleText.text, Is.EqualTo("布兰 的完整历史（0 条）"));
            Assert.That(controller.HistoryBodyText.text, Is.EqualTo("暂无对话记录"));

            view.Select(0);
            yield return null;
            yield return null;
            Assert.That(controller.HistoryTitleText.text, Is.EqualTo("米拉 的完整历史（22 条）"));
            Assert.That(controller.HistoryBodyText.text, Does.Contain("历史消息 0："));

            // Close button hides the panel.
            controller.HistoryCloseButton.onClick.Invoke();
            yield return null;
            Assert.That(controller.HistoryPanelOpen, Is.False);
            Assert.That(controller.HistoryPanelRoot.activeSelf, Is.False);

            // Stable frames never rebuild history text or layout.
            controller.HistoryButton.onClick.Invoke();
            yield return null;
            yield return null;
            var historyFormats = controller.HistoryFormatCount;
            var panelFormats = controller.HistoryPanelFormatCount;
            var bodyText = controller.HistoryBodyText.text;
            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(controller.HistoryFormatCount, Is.EqualTo(historyFormats), "main history not reformatted on stable frames");
            Assert.That(controller.HistoryPanelFormatCount, Is.EqualTo(panelFormats), "history panel not reformatted on stable frames");
            Assert.That(controller.HistoryBodyText.text, Is.EqualTo(bodyText));
        }

        // ------------------------------------------------------------------ 7.5 focus / suppression

        [UnityTest]
        public IEnumerator ObserverHistoryPanelWheelAndRightDragDoNotDriveObserverCamera()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var camera = controller.CameraSystemForTests;
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;

            // Build enough history so the panel overflows.
            var runtime = controller.RuntimeForTests;
            var profile = new LLMNpcProfile("米拉", "农夫");
            var snapshot = context.Session.CurrentSnapshot;
            for (var index = 0; index < 10; index++)
            {
                var before = runtime.GetMessageCount(MiraId);
                runtime.SubmitUtterance(MiraId, profile,
                    "观察模式历史消息 " + index + "：用于验证滚轮滚动且不驱动观察相机的较长中文内容。",
                    null, DialogueSourceKind.FreeText, snapshot);
                yield return WaitUntil(
                    () => runtime.GetMessageCount(MiraId) >= before + 2 && runtime.GetPendingRequestId(MiraId) == 0,
                    2f);
            }

            yield return null;
            Assert.That(camera.RequestToggle(), Is.True, "enter observer");
            yield return WaitForPhase(camera, CameraTransitionPhase.StableObserver, camera.Rig.Config.TransitionDuration + 1f);
            yield return WaitFrames(5);

            controller.HistoryButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(controller.HistoryPanelOpen, Is.True, "history panel opens in observer mode");

            _mouse = InputSystem.AddDevice<Mouse>();
            yield return null;
            var scrollRectTransform = (RectTransform)controller.HistoryScrollRect.transform;
            var scrollPoint = RectTransformUtility.WorldToScreenPoint(
                null, scrollRectTransform.TransformPoint(scrollRectTransform.rect.center));
            Move(_mouse.position, scrollPoint);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.IsPointerOverGameObject(), Is.True, "pointer over history panel in observer mode");

            var distanceBefore = camera.Rig.CurrentObserverPose.Distance;
            var yawBefore = camera.Rig.CurrentObserverPose.Yaw;
            var pitchBefore = camera.Rig.CurrentObserverPose.Pitch;
            var scrollBefore = controller.HistoryScrollRect.verticalNormalizedPosition;

            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            yield return null;
            Assert.That(controller.HistoryScrollRect.verticalNormalizedPosition, Is.GreaterThan(scrollBefore + 0.01f),
                "wheel over history panel scrolls the history content");
            Assert.That(camera.Rig.CurrentObserverPose.Distance, Is.EqualTo(distanceBefore).Within(0.001f),
                "wheel over history panel must not zoom the observer camera");

            Press(_mouse.rightButton);
            yield return null;
            Set(_mouse.delta, new Vector2(120f, 80f));
            yield return null;
            Release(_mouse.rightButton);
            yield return null;
            Assert.That(camera.Rig.CurrentObserverPose.Yaw, Is.EqualTo(yawBefore).Within(0.001f),
                "right drag over history panel must not rotate the observer camera");
            Assert.That(camera.Rig.CurrentObserverPose.Pitch, Is.EqualTo(pitchBefore).Within(0.001f));
            Assert.That(camera.Rig.CurrentObserverPose.Distance, Is.EqualTo(distanceBefore).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator DialogueInputFocusSuppressesWasdAndArmsOnlyAfterUnsuppressedZeroIntentFrame()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var player = FindPlayer(context);
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var target = context.Coordinator.Agents[0];
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 9f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero), "found open navmesh point far from the target");
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var inputObject = controller.DialogueInputField.gameObject;
            EventSystem.current.SetSelectedGameObject(inputObject);
            yield return null;
            yield return null;
            Assert.That(controller.DialogueInputField.isFocused, Is.True, "DialogueInput focused");
            Assert.That(player.InputReader.IsSuppressed, Is.True, "text focus suppresses gameplay input");

            var approach = controller.ApproachController;
            Assert.That(approach.TryStartApproach(target.transform), Is.True, "approach starts from the open point");
            Assert.That(player.IsApproachActive, Is.True);
            Assert.That(approach.IsArmed, Is.False, "fresh approach is not armed");

            // Hold W/Shift while the input is focused; suppressed input must not cancel or arm.
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.leftShiftKey);
            yield return null;
            yield return null;
            Assert.That(player.InputReader.IsSuppressed, Is.True, "text focus suppresses gameplay input");
            Assert.That(player.IsApproachActive, Is.True, "suppressed WASD/Shift must not cancel the approach");
            Assert.That(approach.IsArmed, Is.False, "suppressed zero-intent frames must not arm the approach");

            // Blur while the keys are held: the held input must not cancel before a zero frame.
            EventSystem.current.SetSelectedGameObject(null);
            yield return null;
            yield return null;
            Assert.That(player.InputReader.IsSuppressed, Is.False, "blur clears suppression");
            Assert.That(player.IsApproachActive, Is.True, "held key after blur must not cancel before arming");
            Assert.That(player.IsApproachArmed, Is.False, "a held key is not a zero-intent frame");

            // Release -> one unsuppressed zero-intent frame arms the approach.
            Release(_keyboard.wKey);
            yield return null;
            Release(_keyboard.leftShiftKey);
            var armDeadline = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < armDeadline && !player.IsApproachArmed)
            {
                yield return null;
            }

            Assert.That(player.IsApproachArmed, Is.True, "an unsuppressed zero-intent frame arms the approach");

            Press(_keyboard.wKey);
            var cancelDeadline = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < cancelDeadline && player.IsApproachActive)
            {
                yield return null;
            }

            Assert.That(player.IsApproachActive, Is.False, "armed manual input cancels the approach");
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Cancelled));
            Assert.That(approach.LastOutcome.CancelReason, Is.EqualTo(DialogueApproachCancelReason.ManualInput));
            Assert.That(controller.StatusText.text, Is.EqualTo("已取消接近：检测到手动移动输入。"));
            Release(_keyboard.wKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FocusChangesUpdateGameplayMapWhilePausedOrControlDisabledAndExternalSuppressionClears()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var player = FindPlayer(context);
            view.Select(0);
            yield return null;
            yield return WaitFrames(3);

            var inputObject = controller.DialogueInputField.gameObject;
            Assert.That(controller.DialogueInputField.interactable, Is.True);

            Assert.That(context.Session.SetPaused(true), Is.True);
            yield return null;

            EventSystem.current.SetSelectedGameObject(inputObject);
            yield return null;
            yield return null;
            Assert.That(controller.DialogueInputField.isFocused, Is.True, "input focused while paused");
            Assert.That(player.InputReader.IsSuppressed, Is.True, "focus suppresses gameplay input while paused");
            Assert.That(player.InputReader.GameplayMapEnabled, Is.False, "focus disables the gameplay map while paused");

            EventSystem.current.SetSelectedGameObject(null);
            yield return null;
            yield return null;
            Assert.That(player.InputReader.IsSuppressed, Is.False);
            Assert.That(player.InputReader.GameplayMapEnabled, Is.True, "blur re-enables the gameplay map while paused");

            // Control disabled: focus changes still update the map state.
            player.SetControlEnabled(false);
            yield return null;
            Assert.That(player.InputReader.InputEnabled, Is.False);
            EventSystem.current.SetSelectedGameObject(inputObject);
            yield return null;
            yield return null;
            Assert.That(player.InputReader.IsSuppressed, Is.True, "focus still tracked while control is disabled");
            player.SetControlEnabled(true);
            yield return null;
            Assert.That(player.InputReader.InputEnabled, Is.True);
            Assert.That(player.InputReader.GameplayMapEnabled, Is.False, "map stays disabled while text focus is active");
            EventSystem.current.SetSelectedGameObject(null);
            yield return null;
            yield return null;
            Assert.That(player.InputReader.GameplayMapEnabled, Is.True, "blur re-enables the map after control is restored");
            Assert.That(context.Session.SetPaused(false), Is.True);

            // External suppression clears when the reader is disabled.
            var reader = player.InputReader;
            reader.SetExternalTextSuppression(true);
            Assert.That(reader.ExternalTextSuppression, Is.True);
            Assert.That(reader.GameplayMapEnabled, Is.False);
            reader.enabled = false;
            Assert.That(reader.ExternalTextSuppression, Is.False, "OnDisable clears external text suppression");
            reader.enabled = true;
            yield return null;
            Assert.That(reader.ExternalTextSuppression, Is.False);
            Assert.That(reader.GameplayMapEnabled, Is.True);

            // OnDestroy clears the flag as well (exercised on a scratch reader so the scene player stays intact).
            var probeObject = new GameObject("ExternalTextSuppressionProbe");
            var probeReader = probeObject.AddComponent<PlayerInputReader>();
            yield return null;
            probeReader.SetExternalTextSuppression(true);
            Assert.That(probeReader.ExternalTextSuppression, Is.True);
            var onDestroy = typeof(PlayerInputReader).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(onDestroy, Is.Not.Null, "PlayerInputReader.OnDestroy");
            onDestroy.Invoke(probeReader, null);
            Assert.That(probeReader.ExternalTextSuppression, Is.False, "OnDestroy clears external text suppression");
            UnityEngine.Object.Destroy(probeObject);
            yield return null;
        }

        // ------------------------------------------------------------------ 7.6 observer gating

        [UnityTest]
        public IEnumerator ObserverModeAndTransitionsDisableDialogueControlsWithVisibleReason()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var camera = controller.CameraSystemForTests;
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var input = controller.DialogueInputField;
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            input.text = "先聊一句";
            input.onSubmit.Invoke(input.text);
            yield return WaitForExchange(controller, 2);

            // Entering observer: the transition reason is visible and the controls are disabled.
            Assert.That(camera.RequestToggle(), Is.True, "enter observer");
            yield return null;
            Assert.That(camera.Phase, Is.EqualTo(CameraTransitionPhase.EnteringObserver));
            yield return null;
            yield return null;
            Assert.That(controller.CanInitiateDialogue(out var transitionReason), Is.False);
            Assert.That(transitionReason, Is.EqualTo("相机切换中，暂时不能对话"));
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("相机切换中，暂时不能对话"), "transition reason is shown in the input placeholder");
            Assert.That(controller.StatusText.text, Does.Not.Contain("不能对话"), "transition reason is not written to the status line");
            for (var index = 0; index < 4; index++)
            {
                Assert.That(controller.DialogueButton(index).interactable, Is.False, "button disabled during transition " + index);
            }

            Assert.That(input.interactable, Is.False, "input disabled during transition");
            Assert.That(controller.SendButton.interactable, Is.False, "send disabled during transition");
            Assert.That(controller.HistoryButton.interactable, Is.True, "history stays available during transition");

            yield return WaitForPhase(camera, CameraTransitionPhase.StableObserver, camera.Rig.Config.TransitionDuration + 1f);
            yield return null;
            Assert.That(controller.CanInitiateDialogue(out var observerReason), Is.False);
            Assert.That(observerReason, Is.EqualTo("观察模式不能对话"));
            Assert.That(input.interactable, Is.False, "observer input is not interactable");
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("观察模式不能对话"), "stable observer reason is shown in the input placeholder");
            Assert.That(controller.StatusText.text, Does.Not.Contain("观察模式"), "stable observer reason is not written to the status line");
            for (var index = 0; index < 4; index++)
            {
                Assert.That(controller.DialogueButton(index).interactable, Is.False, "button disabled in observer " + index);
            }

            Assert.That(input.interactable, Is.False, "input disabled in observer mode");
            Assert.That(controller.SendButton.interactable, Is.False, "send disabled in observer mode");
            Assert.That(controller.HistoryButton.interactable, Is.True, "history available in observer mode");

            // Forced submit while in observer mode is rejected without touching history or provider.
            var beforeCount = controller.HistoryEntryCount;
            controller.DialogueButton(1).onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("观察模式"), "forced submit does not write the mode reason to the status line");
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("观察模式不能对话"), "placeholder keeps the observer reason");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(beforeCount), "observer submit must not reach the runtime");

            // History panel is read-only usable in observer mode.
            controller.HistoryButton.onClick.Invoke();
            yield return null;
            Assert.That(controller.HistoryPanelOpen, Is.True, "history panel opens in observer mode");
            Assert.That(controller.HistoryBodyText.text, Does.Contain("先聊一句"));
            controller.HistoryCloseButton.onClick.Invoke();
            yield return null;
            Assert.That(controller.HistoryPanelOpen, Is.False);

            // Clicking a row in observer mode only expands detail / one-shot focus: no dialogue is initiated.
            var bran = context.Coordinator.Agents[1];
            view.EntryButton(1).onClick.Invoke();
            yield return WaitFrames(3);
            Assert.That(view.SelectedIndex, Is.EqualTo(1), "row click selects the npc");
            Assert.That(view.IdentityText.text, Does.Contain(BranId), "detail expands");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "no dialogue for the newly selected npc");
            Assert.That(controller.RuntimeForTests.GetPendingRequestId(BranId), Is.EqualTo(0));
            Assert.That(controller.ApproachController.IsActive, Is.False, "row click never starts an approach");
            Assert.That(HorizontalDistance(camera.Rig.CurrentObserverPose.Pivot, bran.transform.position), Is.LessThan(6f),
                "observer one-shot focus follows the clicked npc");

            // Back to resident: controls become usable again.
            Assert.That(camera.RequestToggle(), Is.True, "return to resident");
            yield return WaitForPhase(camera, CameraTransitionPhase.StableResident, camera.Rig.Config.TransitionDuration + 1f);
            yield return null;
            yield return null;
            Assert.That(controller.CanInitiateDialogue(out _), Is.True, "resident dialogue allowed again");
            Assert.That(controller.StatusText.text, Is.Empty, "mode reason cleared on return");
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("输入对话…"), "placeholder restored on return");
            for (var index = 0; index < 4; index++)
            {
                Assert.That(controller.DialogueButton(index).interactable, Is.True, "button restored " + index);
            }

            Assert.That(input.interactable, Is.True, "input restored");
            Assert.That(controller.SendButton.interactable, Is.True, "send restored");
        }

        [UnityTest]
        public IEnumerator ObserverModePlaceholderStashesDraftRestoresItAndControlUnavailableReason()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var camera = controller.CameraSystemForTests;
            var player = controller.PlayerControllerForTests;
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var input = controller.DialogueInputField;
            Assert.That(controller.CanInitiateDialogue(out _), Is.True, "resident dialogue allowed");

            // A draft that was typed but not submitted survives an observer round-trip.
            input.text = "还没发出去的草稿";
            yield return null;

            Assert.That(camera.RequestToggle(), Is.True, "enter observer");
            yield return WaitForPhase(camera, CameraTransitionPhase.StableObserver, camera.Rig.Config.TransitionDuration + 1f);
            yield return null;
            yield return null;
            Assert.That(input.interactable, Is.False, "observer input disabled");
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("观察模式不能对话"), "observer placeholder shows the reason");
            Assert.That(input.text, Is.Empty, "draft is cleared while the reason is shown");

            Assert.That(camera.RequestToggle(), Is.True, "return to resident");
            yield return WaitForPhase(camera, CameraTransitionPhase.StableResident, camera.Rig.Config.TransitionDuration + 1f);
            yield return null;
            yield return null;
            Assert.That(input.interactable, Is.True, "resident input enabled");
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("输入对话…"), "placeholder restored");
            Assert.That(input.text, Is.EqualTo("还没发出去的草稿"), "draft restored on return");

            // Control unavailable has its own placeholder reason and never touches the status line.
            player.SetControlEnabled(false);
            yield return null;
            yield return null;
            Assert.That(controller.CanInitiateDialogue(out var controlReason), Is.False);
            Assert.That(controlReason, Is.EqualTo("玩家控制当前不可用"));
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("玩家控制当前不可用"), "control-unavailable reason in placeholder");
            Assert.That(controller.StatusText.text, Does.Not.Contain("控制"), "control reason not written to the status line");
            player.SetControlEnabled(true);
            yield return null;
            yield return null;
            Assert.That(controller.DialogueInputPlaceholderText, Is.EqualTo("输入对话…"), "placeholder restored after control returns");
            Assert.That(input.text, Is.EqualTo("还没发出去的草稿"), "draft restored after control returns");
        }

        [UnityTest]
        public IEnumerator NpcsNeverInitiateDialogueWhileSimulationRuns()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var counting = new CapturingProvider(new MockLLMProvider());
            controller.ReplaceRuntimeForTests(counting);
            view.Select(0);
            yield return null;

            var deadline = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(counting.RequestCount, Is.EqualTo(0), "NPCs never call the provider on their own");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0));
            Assert.That(controller.RuntimeForTests.GetPendingRequestId(MiraId), Is.EqualTo(0));
            Assert.That(controller.HistoryPanelOpen, Is.False);
            Assert.That(controller.StatusText.text, Is.Empty, "no spontaneous status/approach");
            Assert.That(controller.ApproachController.IsActive, Is.False);
            Assert.That(context.Coordinator.Agents.Count, Is.EqualTo(5));
        }

        // ------------------------------------------------------------------ helpers

        [UnityTest]
        public IEnumerator LosingBindingDuringFollowUpNeverPublishesLateLeave()
        {
            foreach (string loss in new[] { "switch", "close", "distance", "observer", "unload" })
            {
                yield return LoadVillage();
                var context = InspectVillage();
                FreezeAllNpcRoutines(context);
                var panel = GetController(context);
                var roster = GetView(context);
                roster.Select(0);
                yield return WaitFrames(2);
                var late = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
                var provider = new MockLLMProvider(new[] { ContinueLine("早。"), new MockLLMProviderStep(_ => late.Task) });
                panel.ReplaceRuntimeForTests(provider);
                var runtime = panel.RuntimeForTests;
                var ledger = context.Coordinator.Affinity;
                PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
                panel.DialogueButton(0).onClick.Invoke();
                context.Session.SetTimeScale(WorldTimeScale.Ten);
                yield return WaitUntil(() => provider.CallCount == 2, 5f);
                Assert.That(provider.CallCount, Is.EqualTo(2), loss);
                Assert.That(runtime.GetMessageCount(MiraId), Is.EqualTo(2));
                context.Session.SetPaused(true);
                switch (loss)
                {
                    case "close": roster.TogglePanel(); break;
                    case "switch": roster.Select(1); break;
                    case "distance":
                        FindPlayer(context).transform.position += Vector3.right * 8;
                        Physics.SyncTransforms();
                        break;
                    case "observer": Assert.That(panel.CameraSystemForTests.RequestToggle(), Is.True); break;
                    case "unload": yield return TearDownVillage(); break;
                }
                yield return WaitFrames(3);
                late.SetResult(new LLMProviderResponse("{\"text\":\"迟到\",\"intent\":\"leave\"}"));
                yield return WaitFrames(3);
                Assert.That(ledger.Audit, Is.Empty, loss);
                if (loss == "unload") Assert.That(runtime.IsDisposed, Is.True);
                else
                {
                    Assert.That(context.Coordinator.HasPlayerConversation, Is.False, loss);
                    var messages = runtime.GetConversation(MiraId).Messages;
                    Assert.That(messages.Count, Is.EqualTo(3), loss);
                    Assert.That(messages.Last().FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled), loss);
                    Assert.That(runtime.GetPendingRequestId(MiraId), Is.Zero);
                    Assert.That(context.Coordinator.Cooling(MiraId), Is.False);
                    yield return TearDownVillage();
                }
            }
        }

        [UnityTest]
        public IEnumerator DebugOnlyShowsSelectedDirectionAndCachesPausedAudit()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            context.Session.SetPaused(true);
            var view = GetView(context);
            var panel = GetController(context);
            var debug = context.DebugView;
            for (int i = 0; i < 5; i++)
            {
                view.Select(i);
                yield return WaitFrames(3);
                var source = panel.SelectedNpcIdForTests;
                var ledger = context.Coordinator.Affinity;
                Assert.That(debug.AffinitySummary, Does.Contain(source + " -> Player " + ledger.Get(source)));
                foreach (var agent in context.Coordinator.Agents)
                {
                    var id = agent.NpcId.Value;
                    if (id != source) Assert.That(debug.AffinitySummary, Does.Contain(id + " " + ledger.Get(source, id)));
                }
                var stable = debug.AffinitySummary;
                yield return WaitFrames(3);
                Assert.That(debug.AffinitySummary, Is.SameAs(stable));
                Assert.That(panel.HistoryText.text, Does.Not.Contain("AFFINITY"));
            }
            view.Select(0);
            yield return WaitFrames(2);
            var turn = context.Coordinator.Affinity.Open(MiraId, context.Session.CurrentSnapshot.TotalGameSeconds / 60d);
            turn.CompletedVisit(11, context.Session.CurrentSnapshot.TotalGameSeconds / 60d);
            yield return WaitFrames(2);
            Assert.That(debug.AffinitySummary, Does.Contain("Player 52").And.Contain("Rule").And.Contain("+2")
                .And.Contain("赴约完成").And.Contain("T="));
            Assert.That(panel.HistoryEntryCount, Is.Zero);
            Assert.That(view.IdentityText.text, Does.Not.Contain("AFFINITY").And.Not.Contain("赴约完成"));
        }

        // In batch mode the overlay has no back buffer. Render it once through the Village camera.
        internal static void CaptureEndNotice(NpcDialoguePanelController panel, string name = "end")
        {
            var canvas = panel.HistoryText.canvas.rootCanvas;
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousDistance = canvas.planeDistance;
            var previousTexture = camera.targetTexture;
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var frame = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.05f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                frame.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(".ai-tools/w19/" + name + ".png"), frame.EncodeToPNG());
            }
            finally
            {
                canvas.planeDistance = previousDistance;
                canvas.worldCamera = previousCamera;
                canvas.renderMode = previousMode;
                camera.targetTexture = previousTexture;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(frame);
            }
        }

        private static MockLLMProviderStep ContinueLine(string text) =>
            MockLLMProviderStep.Raw("{\"text\":\"" + text + "\",\"intent\":\"continue\"}");

        [UnityTest]
        public IEnumerator ThreeSentencesAndTwoSilentTurnsUseOneBindingAndOneEndNotice()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var panel = GetController(context);
            FreezeAllNpcRoutines(context);
            context.Session.SetPaused(true);
            GetView(context).Select(0);
            yield return WaitFrames(2);
            var full = new string('麦', 99) + "。" + new string('田', 99) + "！" + new string('雨', 99) + "？";
            var provider = new CapturingProvider(new MockLLMProvider(new[]
            {
                ContinueLine(full), ContinueLine("还在听吗？"), ContinueLine("要换个话题吗？")
            }));
            panel.ReplaceRuntimeForTests(provider);
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            panel.DialogueButton(0).onClick.Invoke();
            yield return WaitForExchange(panel, 2);
            panel.HistoryButton.onClick.Invoke();
            yield return WaitFrames(4);
            Assert.That(panel.HistoryBodyText.text, Does.Contain(full));
            Assert.That(panel.HistoryText.text, Does.Contain(full).And.Contain("MOCK").And.Contain("[D"));
            Assert.That(panel.HistoryEntryCount, Is.EqualTo(2));
            Assert.That(provider.RequestCount, Is.EqualTo(1));
            Assert.That(panel.HistoryText.verticalAlignment, Is.EqualTo(VerticalAlignmentOptions.Top));
            Assert.That(panel.HistoryText.overflowMode, Is.Not.EqualTo(TextOverflowModes.Overflow));
            panel.HistoryButton.onClick.Invoke();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            context.Session.SetPaused(false);
            yield return WaitUntil(() => panel.HistoryEntryCount == 5, 9f);
            context.Session.SetPaused(true);
            yield return WaitFrames(3);
            var messages = panel.RuntimeForTests.GetConversation(MiraId).Messages;
            CollectionAssert.AreEqual(new[] { DialogueSpeaker.Player, DialogueSpeaker.Npc, DialogueSpeaker.Npc,
                DialogueSpeaker.Npc, DialogueSpeaker.System }, messages.Select(m => m.Speaker));
            Assert.That(messages[4].Text, Is.EqualTo("本次对话已结束。"));
            for (int i = 2; i <= 4; i++)
                Assert.That(messages[i].Timestamp.TotalGameSeconds - messages[i - 1].Timestamp.TotalGameSeconds,
                    Is.GreaterThanOrEqualTo(900d - 0.00001));
            Assert.That(provider.RequestCount, Is.EqualTo(3));
            Assert.That(provider.LastRequest.PlayerUtterance, Is.Empty);
            Assert.That(provider.LastRequest.RequestPlaces, Is.Null);
            Assert.That(provider.LastRequest.Context.SilenceSeconds, Is.GreaterThanOrEqualTo(15));
            Assert.That(context.Coordinator.Affinity.Get(MiraId), Is.EqualTo(49));
            Assert.That(context.Coordinator.HasPlayerConversation, Is.False);
            Assert.That(panel.StatusText.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis));
            Assert.That(panel.StatusText.text, Does.Contain("稍后"));
            var corners = new Vector3[4];
            var parent = panel.StatusText.rectTransform.parent;
            panel.StatusText.rectTransform.GetWorldCorners(corners);
            float bottom = parent.InverseTransformPoint(corners[0]).y;
            panel.HistoryText.rectTransform.GetWorldCorners(corners);
            Assert.That(bottom - parent.InverseTransformPoint(corners[1]).y, Is.GreaterThanOrEqualTo(2f));
            if (Environment.GetEnvironmentVariable("W19_EVIDENCE") == "1")
            {
                CaptureEndNotice(panel);
            }
        }

        [UnityTest]
        public IEnumerator PlayerCanInterruptPendingFollowUpAndDiscardLateReply()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            FreezeAllNpcRoutines(context);
            var panel = GetController(context);
            GetView(context).Select(0);
            yield return WaitFrames(2);
            var late = new TaskCompletionSource<LLMProviderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            var provider = new CapturingProvider(new MockLLMProvider(new[]
            {
                ContinueLine("麦子快熟了。"), ContinueLine("还在听吗？"), ContinueLine("好的。"),
                new MockLLMProviderStep(_ => late.Task), ContinueLine("回来了。")
            }));
            panel.ReplaceRuntimeForTests(provider);
            PlacePlayerWithinTalkDistance(context, context.Coordinator.Agents[0]);
            panel.DialogueButton(0).onClick.Invoke();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitForExchange(panel, 3);
            panel.DialogueButton(1).onClick.Invoke();
            Assert.That(context.Coordinator.Affinity.Get(MiraId), Is.EqualTo(51));
            yield return WaitUntil(() => provider.RequestCount == 4, 5f);
            context.Session.SetPaused(true);
            var runtime = panel.RuntimeForTests;
            var pending = runtime.GetPendingRequestId(MiraId);
            Assert.That(pending, Is.Not.Zero);
            panel.DialogueInputField.text = " ";
            panel.SendButton.onClick.Invoke();
            Assert.That(runtime.GetPendingRequestId(MiraId), Is.EqualTo(pending));
            panel.DialogueButton(2).onClick.Invoke();
            late.SetResult(new LLMProviderResponse("{\"text\":\"过期\",\"intent\":\"leave\"}"));
            yield return WaitForExchange(panel, 8);
            yield return WaitFrames(4);
            var messages = runtime.GetConversation(MiraId).Messages;
            Assert.That(messages.Count, Is.EqualTo(8));
            Assert.That(messages[5].FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
            Assert.That(messages[7].Text, Is.EqualTo("回来了。"));
            Assert.That(messages.Any(m => m.Text == "过期"), Is.False);
            Assert.That(context.Coordinator.Affinity.Get(MiraId), Is.EqualTo(51));
            Assert.That(panel.SendButton.interactable, Is.True);
            GetView(context).Select(1);
            yield return WaitFrames(2);
            Assert.That(context.Coordinator.HasPlayerConversation, Is.False);
        }

        private static IEnumerator WaitForExchange(NpcDialoguePanelController controller, int expectedCount)
        {
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= expectedCount &&
                      controller.RuntimeForTests.GetPendingRequestId(controller.SelectedNpcIdForTests) == 0,
                3f);
            Assert.That(controller.HistoryEntryCount, Is.GreaterThanOrEqualTo(expectedCount), "exchange completed");
        }

        private static string Stamp(WorldTimeSnapshot timestamp)
        {
            return "[D" + timestamp.Day + " " + timestamp.Hour.ToString("00") + ":" + timestamp.Minute.ToString("00") + "]";
        }

        private static IEnumerator LoadVillage()
        {
            var existing = SceneManager.GetSceneByPath(VillageScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(existing);
            }

            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitForPhase(CameraSystemController controller, CameraTransitionPhase phase, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (controller.Phase != phase && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(controller.Phase, Is.EqualTo(phase));
        }

        private static NpcRosterView GetView(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
        }

        private static NpcDialoguePanelController GetController(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcDialoguePanelController>();
        }

        private static void FreezeAllNpcRoutines(VillageNpcContext context)
        {
            foreach (var agent in context.Coordinator.Agents)
            {
                var driver = agent.GetComponent<NpcRoutineDriver>();
                if (driver != null)
                {
                    driver.enabled = false;
                }

                var characterController = agent.GetComponent<CharacterController>();
                if (characterController != null)
                {
                    characterController.enabled = false;
                }
            }
        }

        private static Vector3 FindOpenNavMeshPoint(Vector3 center, float minDistance)
        {
            for (var ring = minDistance; ring <= minDistance + 6f; ring += 1f)
            {
                for (var index = 0; index < 16; index++)
                {
                    var angle = index * Mathf.PI * 2f / 16f;
                    var candidate = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ring;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(candidate, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas))
                    {
                        continue;
                    }

                    if (ApproachDockingMath.IsWithinTalkDistance(hit.position, center, 2.5f))
                    {
                        continue;
                    }

                    return hit.position;
                }
            }

            return Vector3.zero;
        }

        private static NpcStateSnapshot CaptureNpcState(VillageNpcContext context)
        {
            var agents = context.Coordinator.Agents.ToArray();
            var drivers = agents.Select(agent => agent.GetComponent<NpcRoutineDriver>()).ToArray();
            return new NpcStateSnapshot
            {
                Positions = agents.Select(agent => agent.transform.position).ToArray(),
                NavStates = agents.Select(agent => agent.NavigationRuntime.State).ToArray(),
                NavRevisions = agents.Select(agent => agent.NavigationRuntime.Revision).ToArray(),
                Needs = drivers.Select(driver => driver.CurrentNeeds).ToArray(),
                Activities = drivers.Select(driver => driver.CurrentActivity).ToArray(),
                Phases = drivers.Select(driver => driver.CurrentPhase).ToArray(),
                SubmittedRevisions = drivers.Select(driver => driver.SubmittedRevision).ToArray(),
                OccupancyCount = context.Coordinator.AnchorOccupancy.Count,
                SeatingOne = OccupancyOwner(context, AnchorId.Create("anchor.tavern.seating_01")),
                SeatingTwo = OccupancyOwner(context, AnchorId.Create("anchor.tavern.seating_02"))
            };
        }

        private static void AssertNpcStateUnchanged(NpcStateSnapshot before, NpcStateSnapshot after, string label)
        {
            Assert.That(after.OccupancyCount, Is.EqualTo(before.OccupancyCount), label + " occupancy count");
            Assert.That(after.SeatingOne, Is.EqualTo(before.SeatingOne), label + " seating one");
            Assert.That(after.SeatingTwo, Is.EqualTo(before.SeatingTwo), label + " seating two");
            for (var index = 0; index < before.Positions.Length; index++)
            {
                Assert.That(after.Positions[index], Is.EqualTo(before.Positions[index]), label + " position " + index);
                Assert.That(after.NavStates[index], Is.EqualTo(before.NavStates[index]), label + " nav state " + index);
                Assert.That(after.NavRevisions[index], Is.EqualTo(before.NavRevisions[index]), label + " nav revision " + index);
                Assert.That(after.Needs[index], Is.EqualTo(before.Needs[index]), label + " needs " + index);
                Assert.That(after.Activities[index], Is.EqualTo(before.Activities[index]), label + " activity " + index);
                Assert.That(after.Phases[index], Is.EqualTo(before.Phases[index]), label + " phase " + index);
                Assert.That(after.SubmittedRevisions[index], Is.EqualTo(before.SubmittedRevisions[index]), label + " submitted " + index);
            }
        }

        private static string OccupancyOwner(VillageNpcContext context, AnchorId anchor)
        {
            return context.Coordinator.AnchorOccupancy.TryGetOwner(anchor, out var owner) ? owner.Value : string.Empty;
        }

        private sealed class NpcStateSnapshot
        {
            public Vector3[] Positions;
            public NpcNavigationState[] NavStates;
            public long[] NavRevisions;
            public NpcNeeds[] Needs;
            public NpcActivityKind?[] Activities;
            public NpcActivityPhase[] Phases;
            public long[] SubmittedRevisions;
            public int OccupancyCount;
            public string SeatingOne;
            public string SeatingTwo;
        }

        private sealed class CapturingProvider : ILLMProvider
        {
            private readonly ILLMProvider _inner;
            private int _requests;
            private LLMProviderRequest _lastRequest;

            public CapturingProvider(ILLMProvider inner)
            {
                _inner = inner;
            }

            public string ProviderId => _inner.ProviderId;
            public LLMProviderKind ProviderKind => _inner.ProviderKind;
            public int RequestCount => Volatile.Read(ref _requests);
            public LLMProviderRequest LastRequest => _lastRequest;

            public Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref _requests);
                _lastRequest = request;
                return _inner.GenerateAsync(request, cancellationToken);
            }
        }
    }
}
