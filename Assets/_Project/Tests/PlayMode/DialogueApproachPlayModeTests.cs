using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    /// <summary>
    /// Window 13 PlayMode coverage for tasks 7.7-7.10: resident-only automatic approach,
    /// interruption/failure boundaries, pause/time-scale semantics and NPC isolation.
    /// </summary>
    public sealed class DialogueApproachPlayModeTests : InputTestFixture
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string MiraId = "npc.farmer.mira";
        private const string BranId = "npc.blacksmith.bran";

        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.SetInternalFeatureFlag("PARANOID_READ_VALUE_CACHING_CHECKS", false);
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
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
                    SceneManager.CreateScene("DialogueApproachTestHost");
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        // ------------------------------------------------------------------ 7.7 approach success

        [UnityTest]
        public IEnumerator OutOfRangeSubmitWalksPlayerWithCharacterControllerThenSubmitsMockReplyOnceOnArrival()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero), "found open navmesh point far from the target");
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var counting = new CapturingProvider(new MockLLMProvider());
            controller.ReplaceRuntimeForTests(counting);
            yield return null;

            var approach = controller.ApproachController;
            var planBefore = approach.PlanCallCount;
            var startPosition = player.transform.position;
            var startDistance = ApproachDockingMath.PlanarDistance(startPosition, target.transform.position);
            Assert.That(startDistance, Is.GreaterThan(2.5f), "player starts outside talk distance");

            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(controller.StatusText.text, Is.EqualTo("正在接近 米拉…"), "approach status is visible");
            Assert.That(approach.IsActive, Is.True, "approach active");
            Assert.That(approach.TalkDistanceMeters, Is.EqualTo(2.5f).Within(0.0001f));
            Assert.That(player.IsApproachActive, Is.True, "player is in approach mode");
            Assert.That(approach.PlanCallCount, Is.EqualTo(planBefore + 1), "pathfinding runs once at start");
            Assert.That(approach.TargetSpeedMetersPerSecond, Is.EqualTo(player.MovementConfig.SprintSpeed).Within(0.0001f),
                "approach speed is SprintSpeed");
            Assert.That(approach.TargetSpeedMetersPerSecond, Is.GreaterThan(player.MovementConfig.WalkSpeed),
                "approach is faster than the NPC walk pace");
            Assert.That(counting.RequestCount, Is.EqualTo(0), "provider is not called before arrival");

            var maxStep = 0f;
            var previous = player.transform.position;
            var deadline = Time.realtimeSinceStartup + 12f;
            while (controller.HistoryEntryCount < 2 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                var now = player.transform.position;
                maxStep = Mathf.Max(maxStep, HorizontalDistance(previous, now));
                previous = now;
            }

            Assert.That(controller.HistoryEntryCount, Is.GreaterThanOrEqualTo(2), "reply arrives after the walk");
            Assert.That(HorizontalDistance(startPosition, player.transform.position), Is.GreaterThan(0.5f),
                "player walked to the npc");
            Assert.That(maxStep, Is.LessThan(1.5f), "approach never teleports the player");
            Assert.That(ApproachDockingMath.IsWithinTalkDistance(player.transform.position, target.transform.position, 2.5f),
                Is.True, "player arrives within talk distance");
            Assert.That(approach.PlanCallCount, Is.EqualTo(planBefore + 1), "no replan while the npc is stationary");
            Assert.That(counting.RequestCount, Is.EqualTo(1), "provider called exactly once after arrival");
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "approach status cleared on arrival");
            Assert.That(player.IsApproachActive, Is.False, "approach mode ended");
            Assert.That(player.ControlEnabled, Is.True, "player control restored");

            var conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages.Count, Is.EqualTo(2));
            Assert.That(conversation.Messages[0].Text, Is.EqualTo("你好，米拉。"));
            Assert.That(conversation.Messages[1].ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
            Assert.That(conversation.Messages[1].Intent, Is.EqualTo(DialogueIntent.Continue));
        }

        [UnityTest]
        public IEnumerator InRangeSubmitIsImmediateWithoutMovementAndIgnoresHeightDifference()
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
            var input = controller.DialogueInputField;
            var approach = controller.ApproachController;
            var planBefore = approach.PlanCallCount;

            PlacePlayerWithinTalkDistance(context, target);
            var before = player.transform.position;
            input.text = "就在身边";
            controller.SendButton.onClick.Invoke();
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "in-range submit is immediate");
            Assert.That(approach.IsActive, Is.False, "in-range submit never starts an approach");
            Assert.That(approach.PlanCallCount, Is.EqualTo(planBefore), "in-range submit never pathfinds");
            Assert.That(HorizontalDistance(before, player.transform.position), Is.LessThan(0.001f), "player does not move");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(2));

            // Height difference is ignored for the talk-distance check (XZ only).
            var elevated = new Vector3(target.transform.position.x + 1.2f, target.transform.position.y + 2.5f, target.transform.position.z);
            player.transform.position = elevated;
            Physics.SyncTransforms();
            yield return null;
            Assert.That(ApproachDockingMath.IsWithinTalkDistance(player.transform.position, target.transform.position, 2.5f), Is.True,
                "xz distance is inside talk distance despite the height gap");
            input.text = "高度差也能对话";
            input.onSubmit.Invoke(input.text);
            Assert.That(controller.StatusText.text, Does.Not.Contain("正在接近"), "height gap must not trigger an approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 4 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            Assert.That(approach.PlanCallCount, Is.EqualTo(planBefore), "height gap pathfinding count unchanged");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(4));
        }

        // ------------------------------------------------------------------ 7.8 interruptions

        [UnityTest]
        public IEnumerator ManualInputCancelsApproachAndRestoresMovement()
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
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");
            yield return WaitUntil(() => approach.IsArmed, 1f);
            Assert.That(approach.IsArmed, Is.True, "approach armed after an unsuppressed zero-intent frame");

            Press(_keyboard.wKey);
            yield return null;
            yield return null;

            Assert.That(approach.IsActive, Is.False, "manual input cancels the approach");
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Cancelled));
            Assert.That(approach.LastOutcome.CancelReason, Is.EqualTo(DialogueApproachCancelReason.ManualInput));
            Assert.That(controller.StatusText.text, Is.EqualTo("已取消接近：检测到手动移动输入。"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "cancelled request is not submitted");
            Assert.That(controller.RuntimeForTests.GetPendingRequestId(MiraId), Is.EqualTo(0));
            Assert.That(player.IsApproachActive, Is.False, "approach mode ended");

            var afterCancel = player.transform.position;
            yield return new WaitForSeconds(0.25f);
            Assert.That(HorizontalDistance(afterCancel, player.transform.position), Is.GreaterThan(0.05f),
                "manual movement resumes after cancelling the approach");
            Release(_keyboard.wKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverModeSwitchCancelsApproachWithModeSwitchReason()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var player = FindPlayer(context);
            var camera = controller.CameraSystemForTests;
            FreezeAllNpcRoutines(context);
            yield return null;
            view.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var target = context.Coordinator.Agents[0];
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 9f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");

            Assert.That(camera.RequestToggle(), Is.True, "enter observer");
            yield return null;
            yield return null;

            Assert.That(approach.IsActive, Is.False, "observer switch cancels the approach");
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Cancelled));
            Assert.That(approach.LastOutcome.CancelReason, Is.EqualTo(DialogueApproachCancelReason.ControlDisabled));
            Assert.That(controller.StatusText.text, Is.EqualTo("已取消接近：切换了观察模式。"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "cancelled request is not submitted");
            Assert.That(player.IsApproachActive, Is.False);

            yield return WaitForPhase(camera, CameraTransitionPhase.StableObserver, camera.Rig.Config.TransitionDuration + 1f);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "no late submission after reaching observer mode");
        }

        [UnityTest]
        public IEnumerator SelectingAnotherNpcCancelsApproachWithSelectionChangedReason()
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
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");

            view.Select(1);
            yield return null;
            yield return null;

            Assert.That(approach.IsActive, Is.False, "selection change cancels the approach");
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Cancelled));
            Assert.That(approach.LastOutcome.CancelReason, Is.EqualTo(DialogueApproachCancelReason.SelectionChanged));
            Assert.That(controller.StatusText.text, Is.EqualTo("已取消接近：切换了对话对象。"));
            Assert.That(controller.RuntimeForTests.GetPendingRequestId(MiraId), Is.EqualTo(0));
            Assert.That(controller.RuntimeForTests.GetPendingRequestId(BranId), Is.EqualTo(0));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "cancelled request is not submitted to the new selection");
        }

        [UnityTest]
        public IEnumerator NewRequestCancelsOldApproachAndReevaluatesLatestRequest()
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
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "first approach started");
            var planAfterFirst = approach.PlanCallCount;

            // A second request while the first approach is still running cancels it and replans for the latest text.
            controller.DialogueButton(1).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "new request starts a fresh approach");
            Assert.That(approach.PlanCallCount, Is.EqualTo(planAfterFirst + 1), "new request re-plans");
            Assert.That(controller.StatusText.text, Is.EqualTo("正在接近 米拉…"));

            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                12f);

            var conversation = controller.RuntimeForTests.GetConversation(MiraId);
            Assert.That(conversation.Messages.Count, Is.EqualTo(2), "only the latest request is submitted");
            Assert.That(conversation.Messages[0].Text, Is.EqualTo("今天过得怎么样？"), "latest request text wins");
            Assert.That(conversation.Messages[0].SourceKind, Is.EqualTo(DialogueSourceKind.FixedOption));
        }

        [UnityTest]
        public IEnumerator PausedManualInputCancelsApproachWithoutMoving()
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
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");
            yield return WaitUntil(() => approach.IsArmed, 1f);
            Assert.That(approach.IsArmed, Is.True, "approach armed before pausing");

            Assert.That(context.Session.SetPaused(true), Is.True);
            yield return null;
            yield return null;
            var pausedPosition = player.transform.position;

            Press(_keyboard.wKey);
            yield return null;
            yield return null;

            Assert.That(approach.IsActive, Is.False, "manual input while paused still cancels the approach");
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Cancelled));
            Assert.That(approach.LastOutcome.CancelReason, Is.EqualTo(DialogueApproachCancelReason.ManualInput));
            Assert.That(controller.StatusText.text, Is.EqualTo("已取消接近：检测到手动移动输入。"));
            Assert.That(HorizontalDistance(pausedPosition, player.transform.position), Is.LessThan(0.001f),
                "paused player does not move while cancelling");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0));

            Release(_keyboard.wKey);
            yield return null;
            Assert.That(context.Session.SetPaused(false), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HeldMovementKeyAtSubmitDoesNotCancelUntilUnsuppressedZeroIntentFrame()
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
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            Press(_keyboard.wKey);
            yield return null;
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started while W is held");
            Assert.That(approach.IsArmed, Is.False, "approach starts unarmed");

            yield return null;
            yield return null;
            Assert.That(approach.IsActive, Is.True, "held movement key does not cancel an unarmed approach");
            Assert.That(approach.IsArmed, Is.False, "a held key is never a zero-intent frame");

            Release(_keyboard.wKey);
            yield return WaitUntil(() => approach.IsArmed, 1f);
            Assert.That(approach.IsArmed, Is.True, "releasing the key produces the arming zero-intent frame");
            Assert.That(approach.IsActive, Is.True, "approach still running after arming");

            Press(_keyboard.wKey);
            yield return null;
            yield return null;
            Assert.That(approach.IsActive, Is.False, "pressing again after arming cancels");
            Assert.That(approach.LastOutcome.CancelReason, Is.EqualTo(DialogueApproachCancelReason.ManualInput));
            Assert.That(controller.StatusText.text, Is.EqualTo("已取消接近：检测到手动移动输入。"));
            Release(_keyboard.wKey);
            yield return null;
        }

        // ------------------------------------------------------------------ 7.9 failure boundaries

        [UnityTest]
        public IEnumerator UnreachablePlansFailVisiblyRestoreControlAndAllowRetry()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var counting = new CapturingProvider(new MockLLMProvider());
            controller.ReplaceRuntimeForTests(counting);
            yield return null;

            var approach = controller.ApproachController;
            var navigationConfig = context.Coordinator.NavigationConfig;
            Assert.That(navigationConfig, Is.Not.Null, "NpcNavigationConfig reference");
            var settings = new DialogueApproachSettings();

            // 1) no docking point: every candidate samples but fails the standing check.
            approach.ConfigureForTests(player, settings, new ApproachDockingPlanner(
                navigationConfig,
                samplePosition: (Vector3 position, out Vector3 sampled, float maxDistance, int areaMask) =>
                {
                    sampled = position;
                    return true;
                },
                evaluateStanding: (Vector3 position, NpcNavigationConfig config, out Vector3 standing) =>
                {
                    standing = default;
                    return false;
                }));
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Failed));
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.NoDockingPoint));
            Assert.That(controller.StatusText.text, Is.EqualTo("无法接近：附近没有可用的停靠点。"));
            Assert.That(player.IsApproachActive, Is.False);
            Assert.That(player.ControlEnabled, Is.True, "control restored after no-docking failure");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "failed approach is not submitted");
            Assert.That(counting.RequestCount, Is.EqualTo(0));

            // 2) incomplete path.
            approach.ConfigureForTests(player, settings, new ApproachDockingPlanner(
                navigationConfig,
                samplePosition: (Vector3 position, out Vector3 sampled, float maxDistance, int areaMask) =>
                {
                    sampled = position;
                    return true;
                },
                evaluateStanding: (Vector3 position, NpcNavigationConfig config, out Vector3 standing) =>
                {
                    standing = position;
                    return true;
                },
                calculatePath: (Vector3 from, Vector3 to, int areaMask, out Vector3[] corners, out NavMeshPathStatus status) =>
                {
                    corners = null;
                    status = NavMeshPathStatus.PathPartial;
                    return true;
                }));
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Failed));
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.PathIncomplete));
            Assert.That(controller.StatusText.text, Is.EqualTo("无法接近：没有完整可达的路径。"));
            Assert.That(player.ControlEnabled, Is.True);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0));

            // 3) navmesh unavailable.
            approach.ConfigureForTests(player, settings, new ApproachDockingPlanner(
                navigationConfig,
                samplePosition: (Vector3 position, out Vector3 sampled, float maxDistance, int areaMask) =>
                {
                    sampled = default;
                    return false;
                }));
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Failed));
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.NavMeshUnavailable));
            Assert.That(controller.StatusText.text, Is.EqualTo("无法接近：导航网格不可用。"));
            Assert.That(player.ControlEnabled, Is.True);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0));

            // 4) after a failure the same request can be retried and succeeds with the real planner.
            approach.ConfigureForTests(player, new DialogueApproachSettings(), new ApproachDockingPlanner(navigationConfig));
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "retry after failure starts a fresh approach");
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                12f);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(2), "retry succeeds after a visible failure");
            Assert.That(counting.RequestCount, Is.EqualTo(1));
            Assert.That(player.ControlEnabled, Is.True);
        }

        [UnityTest]
        public IEnumerator BlockedApproachFailsAfterStuckWindowAndRestoresControl()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var cage = CreateBlockingCage(player.transform.position);
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach starts even though the player is boxed in");
            yield return WaitUntil(() => !approach.IsActive && approach.LastOutcome.Kind == ApproachOutcomeKind.Failed, 6f);

            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Failed), "blocked approach fails");
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.Blocked));
            Assert.That(controller.StatusText.text, Is.EqualTo("接近失败：被阻挡，无法继续前进。"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "blocked approach is not submitted");
            Assert.That(player.IsApproachActive, Is.False);
            Assert.That(player.ControlEnabled, Is.True, "control restored after blocked failure");
            UnityEngine.Object.Destroy(cage);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TimeoutFailsVisiblyAndRestoresControl()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            var navigationConfig = context.Coordinator.NavigationConfig;
            approach.ConfigureForTests(player, new DialogueApproachSettings
            {
                TimeoutSimulationSeconds = 0.25f,
                StuckWindowSimulationSeconds = 10f
            }, new ApproachDockingPlanner(navigationConfig));

            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");
            yield return WaitUntil(() => !approach.IsActive && approach.LastOutcome.Kind == ApproachOutcomeKind.Failed, 5f);

            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Failed));
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.Timeout));
            Assert.That(controller.StatusText.text, Is.EqualTo("接近失败：超时未到达。"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "timed-out approach is not submitted");
            Assert.That(player.IsApproachActive, Is.False);
            Assert.That(player.ControlEnabled, Is.True, "control restored after timeout");
        }

        [UnityTest]
        public IEnumerator TargetMovedReplansOnceThenFailsVisibly()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            var navigationConfig = context.Coordinator.NavigationConfig;
            var planner = new ApproachDockingPlanner(
                navigationConfig,
                samplePosition: (Vector3 position, out Vector3 sampled, float maxDistance, int areaMask) =>
                {
                    sampled = position;
                    return true;
                },
                evaluateStanding: (Vector3 position, NpcNavigationConfig config, out Vector3 standing) =>
                {
                    standing = position;
                    return true;
                },
                calculatePath: (Vector3 from, Vector3 to, int areaMask, out Vector3[] corners, out NavMeshPathStatus status) =>
                {
                    corners = new[] { from, from + new Vector3(0.05f, 0f, 0f) };
                    status = NavMeshPathStatus.PathComplete;
                    return true;
                },
                checkSegment: (Vector3 from, Vector3 to, out bool passed) =>
                {
                    passed = true;
                    return true;
                });
            approach.ConfigureForTests(player, new DialogueApproachSettings(), planner);
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");
            yield return WaitUntil(() => !approach.IsActive && approach.LastOutcome.Kind == ApproachOutcomeKind.Failed, 5f);

            Assert.That(approach.LastOutcome.Kind, Is.EqualTo(ApproachOutcomeKind.Failed));
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.TargetMoved));
            Assert.That(controller.StatusText.text, Is.EqualTo("接近失败：目标移动后仍无法到达交谈距离。"));
            Assert.That(approach.PlanCallCount, Is.EqualTo(2), "one initial plan plus a single replan");
            Assert.That(approach.StateMachineForTests.ReplansUsed, Is.EqualTo(1), "at most one replan");
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "unreachable target is not submitted");
            Assert.That(player.IsApproachActive, Is.False);
            Assert.That(player.ControlEnabled, Is.True, "control restored after target-moved failure");
        }

        [UnityTest]
        public IEnumerator PausedFreezesApproachAndTimeScaleScalesMovementAndTimeout()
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
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True, "approach started");

            // Paused: no movement and no timeout progress.
            Assert.That(context.Session.SetPaused(true), Is.True);
            yield return null;
            var pausedPosition = player.transform.position;
            var pausedSimulation = approach.StateMachineForTests.AccumulatedSimulationSeconds;
            for (var frame = 0; frame < 20; frame++)
            {
                yield return null;
            }

            Assert.That(HorizontalDistance(pausedPosition, player.transform.position), Is.LessThan(0.001f),
                "paused approach does not move the player");
            Assert.That(approach.StateMachineForTests.AccumulatedSimulationSeconds, Is.EqualTo(pausedSimulation).Within(0.0001),
                "paused approach does not advance its timeout clock");
            Assert.That(approach.IsActive, Is.True, "approach survives a pause");

            Assert.That(context.Session.SetPaused(false), Is.True);
            yield return null;
            approach.CancelApproach(DialogueApproachCancelReason.NewRequest);
            yield return null;

            // 1x vs 4x movement over the same real duration.
            context.Session.SetTimeScale(WorldTimeScale.One);
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True);
            var oneStart = player.transform.position;
            yield return new WaitForSeconds(0.35f);
            var oneDistance = HorizontalDistance(oneStart, player.transform.position);
            var oneSim = approach.StateMachineForTests.AccumulatedSimulationSeconds;
            approach.CancelApproach(DialogueApproachCancelReason.NewRequest);
            yield return null;

            context.Session.SetTimeScale(WorldTimeScale.Four);
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True);
            var fourStart = player.transform.position;
            yield return new WaitForSeconds(0.35f);
            var fourDistance = HorizontalDistance(fourStart, player.transform.position);
            var fourSim = approach.StateMachineForTests.AccumulatedSimulationSeconds;
            approach.CancelApproach(DialogueApproachCancelReason.NewRequest);
            yield return null;

            Assert.That(oneDistance, Is.GreaterThan(0.1f), "1x approach moves the player");
            Assert.That(fourDistance, Is.GreaterThan(oneDistance * 1.8f),
                "4x approach covers more ground in the same real time (1x=" + oneDistance.ToString("F3") + ", 4x=" + fourDistance.ToString("F3") + ")");
            Assert.That(fourSim, Is.GreaterThan(oneSim * 1.8f),
                "4x advances simulation time faster (1x=" + oneSim.ToString("F3") + ", 4x=" + fourSim.ToString("F3") + ")");

            // Timeout scales with the world clock too.
            var navigationConfig = context.Coordinator.NavigationConfig;
            var timeoutSettings = new DialogueApproachSettings
            {
                TimeoutSimulationSeconds = 1.0f,
                StuckWindowSimulationSeconds = 30f
            };
            approach.ConfigureForTests(player, timeoutSettings, new ApproachDockingPlanner(navigationConfig));

            context.Session.SetTimeScale(WorldTimeScale.One);
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True);
            var started = Time.realtimeSinceStartup;
            yield return WaitUntil(() => !approach.IsActive && approach.LastOutcome.Kind == ApproachOutcomeKind.Failed, 5f);
            var realOneX = Time.realtimeSinceStartup - started;
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.Timeout));

            context.Session.SetTimeScale(WorldTimeScale.Four);
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;
            controller.DialogueButton(0).onClick.Invoke();
            Assert.That(approach.IsActive, Is.True);
            started = Time.realtimeSinceStartup;
            yield return WaitUntil(() => !approach.IsActive && approach.LastOutcome.Kind == ApproachOutcomeKind.Failed, 5f);
            var realFourX = Time.realtimeSinceStartup - started;
            Assert.That(approach.LastOutcome.FailureReason, Is.EqualTo(DialogueApproachFailureReason.Timeout));
            Assert.That(realFourX, Is.LessThan(realOneX * 0.6f),
                "4x timeout arrives sooner in real time (1x=" + realOneX.ToString("F3") + "s, 4x=" + realFourX.ToString("F3") + "s)");

            context.Session.SetTimeScale(WorldTimeScale.One);
        }

        // ------------------------------------------------------------------ 7.10 NPC isolation & stability

        [UnityTest]
        public IEnumerator ApproachDialogueAndLeaveDoNotMutateNpcStatePausedAndRunning()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            // Running session (not paused). NPC routines are frozen so any change would come from the approach/dialogue.
            Assert.That(context.Session.IsPaused, Is.False);
            var runningBefore = CaptureNpcState(context);
            controller.DialogueButton(0).onClick.Invoke();
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                12f);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(2), "approach + dialogue completed while the session runs");
            AssertNpcStateUnchanged(runningBefore, CaptureNpcState(context), "running approach+dialogue");

            var input = controller.DialogueInputField;
            PlacePlayerWithinTalkDistance(context, target);
            input.text = "再见，回头见。";
            input.onSubmit.Invoke(input.text);
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 4 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            Assert.That(controller.RuntimeForTests.GetConversation(MiraId).Messages[3].Intent, Is.EqualTo(DialogueIntent.Leave));
            AssertNpcStateUnchanged(runningBefore, CaptureNpcState(context), "running leave");

            // Paused session.
            Assert.That(context.Session.SetPaused(true), Is.True);
            yield return null;
            Assert.That(context.Coordinator.HasPlayerConversation, Is.False);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(5));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            var plans = controller.ApproachController.PlanCallCount;
            controller.DialogueButton(1).onClick.Invoke();
            yield return WaitFrames(3);
            Assert.That(controller.ApproachController.PlanCallCount, Is.EqualTo(plans));
            Assert.That(player.IsApproachActive, Is.False);
            Assert.That(controller.SendButton.interactable, Is.False);
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            context.Session.SetPaused(false);
            yield return WaitUntil(() => controller.SendButton.interactable, 5f);
            context.Session.SetPaused(true);
            context.Session.SetTimeScale(WorldTimeScale.One);
            yield return null;
            var pausedBefore = CaptureNpcState(context);
            PlacePlayerWithinTalkDistance(context, target);
            controller.DialogueButton(1).onClick.Invoke();
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 7 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                3f);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(7), "paused dialogue completed");
            AssertNpcStateUnchanged(pausedBefore, CaptureNpcState(context), "paused dialogue");
            Assert.That(context.Session.SetPaused(false), Is.True);
        }

        [UnityTest]
        public IEnumerator SceneReloadClearsHistoryAndApproachStateAndDropsLateCallbacks()
        {
            yield return LoadVillage();
            var oldContext = InspectVillage();
            var oldView = GetView(oldContext);
            var oldController = GetController(oldContext);
            var oldPlayer = FindPlayer(oldContext);
            FreezeAllNpcRoutines(oldContext);
            yield return null;
            oldView.Select(0);
            yield return null;
            yield return WaitFrames(2);

            var target = oldContext.Coordinator.Agents[0];
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 9f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            oldPlayer.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            oldController.DialogueButton(0).onClick.Invoke();
            Assert.That(oldController.ApproachController.IsActive, Is.True, "old approach active before reload");
            yield return null;

            yield return LoadVillage();

            var newContext = InspectVillage();
            var newController = GetController(newContext);
            Assert.That(newController, Is.Not.SameAs(oldController));
            Assert.That(newController.HistoryEntryCount, Is.EqualTo(0), "new scene starts with empty history");
            Assert.That(newController.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(newController.HistoryPanelOpen, Is.False);
            Assert.That(newController.StatusText.text, Is.Empty, "no stale approach status after reload");
            Assert.That(newController.ApproachController.IsActive, Is.False, "approach state cleared on reload");
            Assert.That(newController.ApproachController.PlanCallCount, Is.EqualTo(0));
            Assert.That(newController.RuntimeForTests.GetPendingRequestId(MiraId), Is.EqualTo(0));
            Assert.That(UnityEngine.Object.FindObjectsOfType<NpcDialoguePanelController>(true).Length, Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsOfType<PlayerApproachController>(true).Length, Is.EqualTo(1));

            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }

            Assert.That(newController.HistoryEntryCount, Is.EqualTo(0), "no late callback from the unloaded scene");
            Assert.That(newController.ApproachController.IsActive, Is.False);
            Assert.That(newController.StatusText.text, Is.Empty);
        }

        [UnityTest]
        public IEnumerator StableFramesDoNotGrowProviderCallsPathfindingOrFormatting()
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
            var startPoint = FindOpenNavMeshPoint(target.transform.position, 8f);
            Assert.That(startPoint, Is.Not.EqualTo(Vector3.zero));
            player.transform.position = startPoint;
            Physics.SyncTransforms();
            yield return null;

            var counting = new CapturingProvider(new MockLLMProvider());
            controller.ReplaceRuntimeForTests(counting);
            yield return null;
            var approach = controller.ApproachController;
            controller.DialogueButton(0).onClick.Invoke();
            yield return WaitUntil(
                () => controller.HistoryEntryCount >= 2 && controller.RuntimeForTests.GetPendingRequestId(MiraId) == 0,
                12f);
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(2));

            controller.HistoryButton.onClick.Invoke();
            yield return null;
            yield return null;
            var calls = counting.RequestCount;
            var plans = approach.PlanCallCount;
            var historyFormats = controller.HistoryFormatCount;
            var panelFormats = controller.HistoryPanelFormatCount;
            var body = controller.HistoryBodyText.text;
            var mainHistory = controller.HistoryText.text;
            for (var frame = 0; frame < 15; frame++)
            {
                yield return null;
            }

            Assert.That(counting.RequestCount, Is.EqualTo(calls), "provider call count stable");
            Assert.That(approach.PlanCallCount, Is.EqualTo(plans), "pathfinding count stable");
            Assert.That(controller.HistoryFormatCount, Is.EqualTo(historyFormats), "main history formatting stable");
            Assert.That(controller.HistoryPanelFormatCount, Is.EqualTo(panelFormats), "history panel formatting stable");
            Assert.That(controller.HistoryBodyText.text, Is.EqualTo(body));
            Assert.That(controller.HistoryText.text, Is.EqualTo(mainHistory));
        }

        // ------------------------------------------------------------------ helpers

        [UnityTest]
        public IEnumerator DetourApproachAroundObstacleTerminatesWithinBoundedTime()
        {
            yield return LoadVillage();
            var context = InspectVillage();
            var controller = GetController(context);
            var player = FindPlayer(context);
            FreezeAllNpcRoutines(context);
            yield return null;

            var target = context.Coordinator.Agents[0];

            // Find a real start point whose NavMesh path to the target needs at least two turns
            // (a genuine detour around village geometry such as rocks/trees), so sharp cornering is
            // actually exercised instead of a straight line.
            var start = Vector3.zero;
            var found = false;
            var cornerCount = 0;
            for (var ring = 9f; ring <= 18f && !found; ring += 1f)
            {
                for (var index = 0; index < 24; index++)
                {
                    var angle = index * Mathf.PI * 2f / 24f;
                    var candidate = target.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ring;
                    if (!NavMesh.SamplePosition(candidate, out var hit, 1.5f, NavMesh.AllAreas))
                    {
                        continue;
                    }

                    if (ApproachDockingMath.IsWithinTalkDistance(hit.position, target.transform.position, 2.5f))
                    {
                        continue;
                    }

                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(hit.position, target.transform.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete &&
                        path.corners.Length >= 3)
                    {
                        start = hit.position;
                        cornerCount = path.corners.Length;
                        found = true;
                        break;
                    }
                }
            }

            Assert.That(found, Is.True, "found a detour start point (path with >=2 turns) to the target");

            player.transform.position = start;
            Physics.SyncTransforms();
            yield return null;

            var approach = controller.ApproachController;
            var planBefore = approach.PlanCallCount;
            Assert.That(approach.TryStartApproach(target.transform), Is.True, "detour approach started");
            Assert.That(player.IsApproachActive, Is.True, "player is in approach mode");
            Assert.That(approach.TargetSpeedMetersPerSecond, Is.EqualTo(player.MovementConfig.SprintSpeed).Within(0.0001f));

            var deadline = Time.realtimeSinceStartup + 28f;
            while (approach.IsActive && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(approach.IsActive, Is.False,
                "detour approach must terminate within bounded time (corners=" + cornerCount + ", planCalls=" + (approach.PlanCallCount - planBefore) + ")");
            if (approach.LastOutcome.Kind == ApproachOutcomeKind.Failed)
            {
                Assert.That(approach.FailureReason, Is.Not.EqualTo(DialogueApproachFailureReason.Timeout),
                    "must not fail only via the full 30s timeout (that would mean it spun)");
            }

            Assert.That(approach.LastOutcome.Kind, Is.Not.EqualTo(ApproachOutcomeKind.Cancelled),
                "no cancellation in this scenario");
            Assert.That(player.ControlEnabled, Is.True, "control restored after the approach terminates");
        }

        private static IEnumerator LoadVillage()
        {
            yield return ReloadVillageForMeasurement();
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
            for (var ring = minDistance; ring <= minDistance + 8f; ring += 1f)
            {
                for (var index = 0; index < 16; index++)
                {
                    var angle = index * Mathf.PI * 2f / 16f;
                    var candidate = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ring;
                    if (!NavMesh.SamplePosition(candidate, out var hit, 1.5f, NavMesh.AllAreas))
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

        private static GameObject CreateBlockingCage(Vector3 center)
        {
            var root = new GameObject("ApproachBlockingCage");
            root.transform.position = center;
            for (var index = 0; index < 4; index++)
            {
                var angle = index * Mathf.PI * 0.5f;
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Wall" + index;
                wall.transform.SetParent(root.transform, false);
                wall.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.6f;
                wall.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                wall.transform.localScale = new Vector3(0.2f, 4f, 2.4f);
            }

            return root;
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

            public CapturingProvider(ILLMProvider inner)
            {
                _inner = inner;
            }

            public string ProviderId => _inner.ProviderId;
            public LLMProviderKind ProviderKind => _inner.ProviderKind;
            public int RequestCount => Volatile.Read(ref _requests);

            public Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref _requests);
                return _inner.GenerateAsync(request, cancellationToken);
            }
        }
    }
}
