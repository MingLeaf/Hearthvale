using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcNavigationPlayModeTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string TestHostSceneName = "NpcNavigationTestHost";
        private const string FarmFieldWorkPath = "Village/Landmarks/Farm/Anchors/FarmFieldWork";
        private const string FarmHouseEntrancePath = "Village/Landmarks/Farm/Anchors/FarmHouseEntrance";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return UnloadVillageIfLoaded();
            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return UnloadVillageIfLoaded();
        }


        [UnityTest]
        public IEnumerator FormalVillageInitializesOneFarmerAtFarmFieldWork()
        {
            yield return null;
            var context = InspectVillage();

            Assert.That(context.Coordinator.IsBound, Is.True, context.Coordinator.InitializationError);
            Assert.That(context.Coordinator.PrimaryNavigationRuntime, Is.SameAs(context.Runtime));
            Assert.That(context.Runtime.IsBound, Is.True, context.Runtime.InitializationError);
            Assert.That(context.Agent.NpcId.Value, Is.EqualTo("npc.farmer.mira"));
            Assert.That(context.Agent.Definition.Occupation, Is.EqualTo(NpcOccupation.Farmer));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived).Or.EqualTo(NpcNavigationState.Idle));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, context.InitialAnchor.position), Is.LessThan(0.2f));
            Assert.That(context.Animator.updateMode, Is.EqualTo(AnimatorUpdateMode.Normal));
            Assert.That(context.Animator.cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
            Assert.That(context.Animator.applyRootMotion, Is.False);
            Assert.That(context.DebugView, Is.Not.Null);
            Assert.That(context.DebugView.SelectedAnchorId, Is.Not.Null);
            Assert.That(context.Root.GetComponentsInChildren<NpcRuntimeAgent>(true), Has.Length.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator DebugViewSkipsStringFormattingWhileStableAndRefreshesOnChanges()
        {
            var context = InspectVillage();
            var view = context.DebugView;
            var status = context.Panel.Find("Status").GetComponent<TMP_Text>();
            var target = context.Panel.Find("Target").GetComponent<TMP_Text>();
            Assert.That(status, Is.Not.Null);
            Assert.That(target, Is.Not.Null);
            yield return null;
            yield return null;

            var initialStatusCount = view.StatusFormatCount;
            var initialTargetCount = view.TargetFormatCount;
            var initialStatus = status.text;
            var initialTarget = target.text;
            Assert.That(initialStatus, Does.Contain("npc.farmer.mira"));
            Assert.That(initialTarget, Does.Contain("STATE Arrived"));
            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(view.StatusFormatCount, Is.EqualTo(initialStatusCount),
                "Stable NPC position/state must not re-run status string formatting.");
            Assert.That(view.TargetFormatCount, Is.EqualTo(initialTargetCount),
                "Stable NPC target/state must not re-run target string formatting.");
            Assert.That(status.text, Is.EqualTo(initialStatus));
            Assert.That(target.text, Is.EqualTo(initialTarget));

            var originalSelection = view.SelectedAnchorId;
            Assert.That(originalSelection.HasValue, Is.True);
            var alternate = originalSelection.Value.Equals(AnchorId.Create("anchor.market.bonfire"))
                ? AnchorId.Create("anchor.market.well")
                : AnchorId.Create("anchor.market.bonfire");
            view.SelectAnchor(alternate);
            yield return null;
            Assert.That(view.TargetFormatCount, Is.GreaterThan(initialTargetCount),
                "Changing the selected anchor must refresh the target text once.");
            Assert.That(view.StatusFormatCount, Is.EqualTo(initialStatusCount),
                "Selecting an anchor must not rebuild the unchanged status text.");
            var selectedTargetCount = view.TargetFormatCount;
            var selectedStatusCount = view.StatusFormatCount;
            var selectedTargetText = target.text;
            for (var frame = 0; frame < 8; frame++)
            {
                yield return null;
            }

            Assert.That(view.TargetFormatCount, Is.EqualTo(selectedTargetCount));
            Assert.That(view.StatusFormatCount, Is.EqualTo(selectedStatusCount));
            Assert.That(target.text, Is.EqualTo(selectedTargetText));

            context.Coordinator.enabled = false;
            yield return null;
            yield return null;
            Assert.That(view.StatusFormatCount, Is.GreaterThan(selectedStatusCount));
            Assert.That(status.text, Does.Contain("UNAVAILABLE"));
            Assert.That(target.text, Is.EqualTo("DEBUG COMMAND | CONTROLS DISABLED"));
            Assert.That(context.Panel.Find("MoveButton").GetComponent<Button>().interactable, Is.False);
            var unavailableStatusCount = view.StatusFormatCount;
            var unavailableTargetCount = view.TargetFormatCount;
            for (var frame = 0; frame < 8; frame++)
            {
                yield return null;
            }

            Assert.That(view.StatusFormatCount, Is.EqualTo(unavailableStatusCount),
                "Repeated unavailable frames must reuse the already formatted reason.");
            Assert.That(view.TargetFormatCount, Is.EqualTo(unavailableTargetCount));

            context.Coordinator.enabled = true;
            yield return null;
            yield return null;
            Assert.That(view.StatusFormatCount, Is.GreaterThan(unavailableStatusCount));
            Assert.That(view.TargetFormatCount, Is.GreaterThan(unavailableTargetCount));
            Assert.That(status.text, Does.Contain("npc.farmer.mira"));
            Assert.That(target.text, Does.Contain("STATE Arrived").Or.Contains("STATE Idle"));
            var reboundStatusCount = view.StatusFormatCount;
            var reboundTargetCount = view.TargetFormatCount;
            for (var frame = 0; frame < 8; frame++)
            {
                yield return null;
            }

            Assert.That(view.StatusFormatCount, Is.EqualTo(reboundStatusCount));
            Assert.That(view.TargetFormatCount, Is.EqualTo(reboundTargetCount));
        }

        [UnityTest]
        public IEnumerator MoveToAnchorMovesArrivesAndPlaysIdleNotWalk()
        {
            var context = InspectVillage();
            var target = AnchorId.Create("anchor.farm.house_entrance");
            Assert.That(context.Runtime.TryMoveTo(target), Is.True, context.Runtime.Failure.ToString());

            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 10f);

            var arrivedTarget = context.Root.Find(FarmHouseEntrancePath.Substring("Village/".Length));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"state={context.Runtime.State}, failure={context.Runtime.Failure}, pos={context.Runtime.CurrentPosition}, target={arrivedTarget.position}, replans={context.Runtime.AutomaticReplansRemaining}.");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            var targetObject = context.Root.Find(FarmHouseEntrancePath.Substring("Village/".Length));
            Assert.That(targetObject, Is.Not.Null);
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, targetObject.position), Is.LessThan(0.2f));
            Assert.That(context.AnimationDriver.CurrentSpeed, Is.EqualTo(0f));
            Assert.That(context.Animator.GetFloat(Animator.StringToHash("Speed")), Is.EqualTo(0f).Within(0.01f));
            Assert.That(context.Animator.speed, Is.GreaterThan(0f), "Idle should not be frozen merely because arrival stopped movement.");
        }

        [UnityTest]
        public IEnumerator ResidentCameraKeepsPlayerTargetWhileNpcMovesStopsAndReplans()
        {
            var context = InspectVillage();
            var cameraSystem = context.Root.Find("Camera").GetComponent<CameraSystemController>();
            Assert.That(cameraSystem, Is.Not.Null);
            Assert.That(cameraSystem.Player, Is.Not.Null);
            var playerTransform = cameraSystem.Player.transform;
            Assert.That(playerTransform, Is.SameAs(context.Root.Find("Player")));
            Assert.That(cameraSystem.Rig, Is.Not.Null);
            Assert.That(cameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(cameraSystem.Rig.transform, Is.SameAs(cameraSystem.Rig.TargetCamera.transform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform),
                "CameraRigController.followTarget must be the formal Player transform.");
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.Not.SameAs(context.Runtime.transform));
            Assert.That(playerTransform, Is.Not.SameAs(context.Runtime.transform));
            Assert.That(Vector3.Distance(playerTransform.position, context.Runtime.transform.position), Is.GreaterThan(10f),
                "Test expects the formal Player and NPC to start in separate village areas.");

            var playerPositionBefore = playerTransform.position;
            var cameraPositionBefore = cameraSystem.Rig.transform.position;
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True,
                context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform));
            Assert.That(Vector3.Distance(playerTransform.position, playerPositionBefore), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(cameraSystem.Rig.transform.position, cameraPositionBefore), Is.LessThan(0.05f),
                "Resident camera moved while the player stayed fixed and only the NPC was moving.");

            Assert.That(context.Runtime.TryCancel(), Is.True);
            yield return null;
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform));

            // Disabling and re-enabling the NPC instance must not clear, replace or redirect the Resident camera binding.
            context.Agent.gameObject.SetActive(false);
            yield return null;
            yield return null;
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform));
            Assert.That(Vector3.Distance(cameraSystem.Rig.transform.position, cameraPositionBefore), Is.LessThan(0.05f),
                "Disabling the NPC changed the Resident camera.");
            context.Agent.gameObject.SetActive(true);
            yield return null;
            yield return null;
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform));

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True,
                context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform),
                "Replanning the NPC must not redirect the Resident camera.");

            Assert.That(cameraSystem.RequestToggle(), Is.True);
            yield return WaitUntil(() => !cameraSystem.IsTransitioning, 5f);
            Assert.That(cameraSystem.CurrentMode, Is.EqualTo(CameraMode.Observer));
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform),
                "Observer mode must not rebind followTarget to the NPC.");
            Assert.That(cameraSystem.RequestToggle(), Is.True);
            yield return WaitUntil(() => !cameraSystem.IsTransitioning, 5f);
            Assert.That(cameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
            yield return null;
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraSystem.Rig), Is.SameAs(playerTransform));
            Assert.That(Vector3.Distance(cameraSystem.Rig.transform.position, cameraPositionBefore), Is.LessThan(0.15f),
                "Returning to Resident mode must restore the Player-follow camera pose.");
        }

        [UnityTest]
        public IEnumerator ResidentCameraTracksPlayerWhilePlayerAndNpcMoveTogether()
        {
            var context = InspectVillage();
            var cameraSystem = context.Root.Find("Camera").GetComponent<CameraSystemController>();
            var playerTransform = cameraSystem.Player.transform;
            var cameraRig = cameraSystem.Rig;
            var npcTransform = context.Runtime.transform;
            var playerController = playerTransform.GetComponent<PlayerController>();
            Assert.That(playerController, Is.Not.Null);
            Assert.That(playerController.ControlEnabled, Is.True);
            Assert.That(playerController.InputReader.InputEnabled, Is.True);
            Assert.That(GetCameraFollowTarget(cameraRig), Is.SameAs(playerTransform));
            Assert.That(playerTransform, Is.Not.SameAs(npcTransform));

            var playerStart = playerTransform.position;
            var characterController = playerTransform.GetComponent<CharacterController>();
            Assert.That(characterController, Is.Not.Null);
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True,
                context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

            // Move the formal Player transform while the NPC is navigating. This isolates the camera binding:
            // the camera must keep following this Player transform and must never acquire the NPC as its target.
            characterController.enabled = false;
            try
            {
                for (var frame = 0; frame < 60; frame++)
                {
                    playerTransform.position += Vector3.right * 0.05f;
                    yield return null;
                    Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
                    Assert.That(GetCameraFollowTarget(cameraRig), Is.SameAs(playerTransform),
                        "Resident camera target changed while the Player and NPC were both moving.");
                    Assert.That(HorizontalDistance(cameraRig.transform.position, playerTransform.position),
                        Is.LessThan(20f), "Resident camera drifted away from the moving Player.");
                    Assert.That(HorizontalDistance(cameraRig.transform.position, npcTransform.position),
                        Is.GreaterThan(3f), "Resident camera acquired the NPC while the Player was moving.");
                }
            }
            finally
            {
                characterController.enabled = true;
            }

            Assert.That(HorizontalDistance(playerTransform.position, playerStart), Is.GreaterThan(2.5f),
                "Player test movement did not occur.");
            Assert.That(cameraSystem.Player.transform, Is.SameAs(playerTransform));
            Assert.That(GetCameraFollowTarget(cameraRig), Is.SameAs(playerTransform));
            Assert.That(Vector3.Dot(Vector3.ProjectOnPlane(cameraRig.transform.position - playerStart, Vector3.up).normalized,
                    Vector3.right), Is.GreaterThan(0.5f), "Resident camera did not follow the Player's movement direction.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResidentCameraRebindsToNewPlayerAfterSceneReload()
        {
            var first = InspectVillage();
            var firstCamera = first.Root.Find("Camera").GetComponent<CameraSystemController>();
            var firstPlayer = firstCamera.Player.transform;
            Assert.That(GetCameraFollowTarget(firstCamera.Rig), Is.SameAs(firstPlayer));

            yield return UnloadVillageIfLoaded();
            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            yield return null;
            yield return null;

            var reloaded = InspectVillage();
            var reloadedCamera = reloaded.Root.Find("Camera").GetComponent<CameraSystemController>();
            var reloadedPlayer = reloadedCamera.Player.transform;
            Assert.That(reloadedPlayer, Is.Not.SameAs(firstPlayer));
            Assert.That(reloadedPlayer, Is.SameAs(reloaded.Root.Find("Player")));
            Assert.That(GetCameraFollowTarget(reloadedCamera.Rig), Is.SameAs(reloadedPlayer),
                "Reloaded Village must bind CameraRigController.followTarget to the new Player instance.");
            Assert.That(GetCameraFollowTarget(reloadedCamera.Rig), Is.Not.SameAs(reloaded.Runtime.transform));
            Assert.That(UnityEngine.Object.FindObjectsOfType<CameraSystemController>(true), Has.Length.EqualTo(1));
            Assert.That(reloadedCamera.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(reloadedCamera.Player.ControlEnabled, Is.True);

            var cameraPositionBefore = reloadedCamera.Rig.transform.position;
            Assert.That(reloaded.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True,
                reloaded.Runtime.Failure.ToString());
            yield return WaitUntil(() => reloaded.Runtime.State == NpcNavigationState.Moving, 5f);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(reloadedCamera.Player.transform, Is.SameAs(reloadedPlayer));
            Assert.That(GetCameraFollowTarget(reloadedCamera.Rig), Is.SameAs(reloadedPlayer));
            Assert.That(Vector3.Distance(reloadedCamera.Rig.transform.position, cameraPositionBefore), Is.LessThan(0.05f),
                "Reloaded Resident camera moved while only the NPC moved.");
        }

        [UnityTest]
        public IEnumerator NpcVisualForwardTracksActualMovementThroughStraightAndCornerSegments()
        {
            var context = InspectVillage();
            var visual = context.Root.Find("Npcs/FarmerMira/Visual");
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual, Is.Not.SameAs(context.Runtime.transform));
            Assert.That(Quaternion.Angle(visual.localRotation, Quaternion.identity), Is.LessThan(0.01f),
                "Worker_Female model forward is +Z; the Visual child must keep identity yaw.");
            Assert.That(Vector3.Angle(HorizontalForward(context.Runtime.transform), HorizontalForward(visual)), Is.LessThan(0.5f),
                "Logical root forward and visual forward must agree when the NPC is idle.");

            var tracker = new FacingTracker();
            context.Session.SetTimeScale(WorldTimeScale.One);
            var firstLeg = AnchorId.Create("anchor.farm.house_entrance");
            Assert.That(context.Runtime.TryMoveTo(firstLeg), Is.True, context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

            var deadline = Time.realtimeSinceStartup + 6f;
            while (tracker.StableSamples < 4 && context.Runtime.State == NpcNavigationState.Moving &&
                   Time.realtimeSinceStartup < deadline)
            {
                var before = context.Runtime.CurrentPosition;
                var cornerBefore = context.Runtime.CornerIndex;
                yield return null;
                tracker.Observe(context.Runtime.transform, visual,
                    context.Runtime.CurrentPosition - before,
                    cornerBefore != context.Runtime.CornerIndex);
            }

            Assert.That(tracker.StableSamples, Is.GreaterThanOrEqualTo(4),
                "NPC must move long enough to collect stable 1x facing samples.");

            var pausedPosition = context.Runtime.CurrentPosition;
            var pausedRotation = context.Runtime.transform.rotation;
            var pausedVisualForward = HorizontalForward(visual);
            context.Session.SetPaused(true);
            for (var frame = 0; frame < 5; frame++)
            {
                yield return null;
            }

            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(context.Runtime.CurrentPosition, Is.EqualTo(pausedPosition));
            Assert.That(context.Runtime.transform.rotation, Is.EqualTo(pausedRotation));
            Assert.That(Vector3.Angle(HorizontalForward(visual), pausedVisualForward), Is.LessThan(0.01f),
                "Pause must not rotate or advance the visual model.");

            context.Session.SetPaused(false);
            var resumeDeadline = Time.realtimeSinceStartup + 3f;
            var resumed = false;
            while (!resumed && context.Runtime.State == NpcNavigationState.Moving && Time.realtimeSinceStartup < resumeDeadline)
            {
                var before = context.Runtime.CurrentPosition;
                var cornerBefore = context.Runtime.CornerIndex;
                yield return null;
                if (HorizontalDistance(before, context.Runtime.CurrentPosition) <= 0.0001f)
                {
                    continue;
                }

                tracker.Observe(context.Runtime.transform, visual,
                    context.Runtime.CurrentPosition - before,
                    cornerBefore != context.Runtime.CornerIndex);
                resumed = true;
            }

            Assert.That(resumed, Is.True, "NPC must resume movement after unpausing.");

            Assert.That(context.Runtime.TryCancel(), Is.True);
            yield return null;
            Assert.That(context.Runtime.TryMoveTo(firstLeg), Is.True, context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

            var replanDeadline = Time.realtimeSinceStartup + 3f;
            var replanSamplesBefore = tracker.StableSamples;
            while (tracker.StableSamples == replanSamplesBefore && context.Runtime.State == NpcNavigationState.Moving &&
                   Time.realtimeSinceStartup < replanDeadline)
            {
                var before = context.Runtime.CurrentPosition;
                var cornerBefore = context.Runtime.CornerIndex;
                yield return null;
                tracker.Observe(context.Runtime.transform, visual,
                    context.Runtime.CurrentPosition - before,
                    cornerBefore != context.Runtime.CornerIndex);
            }

            Assert.That(tracker.StableSamples, Is.GreaterThan(replanSamplesBefore),
                "NPC must move after replanning the same anchor.");

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var firstLegDeadline = Time.realtimeSinceStartup + 12f;
            while (context.Runtime.State == NpcNavigationState.Moving && Time.realtimeSinceStartup < firstLegDeadline)
            {
                var before = context.Runtime.CurrentPosition;
                var cornerBefore = context.Runtime.CornerIndex;
                yield return null;
                tracker.Observe(context.Runtime.transform, visual,
                    context.Runtime.CurrentPosition - before,
                    cornerBefore != context.Runtime.CornerIndex);
            }

            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"first leg state={context.Runtime.State}, failure={context.Runtime.Failure}, pos={context.Runtime.CurrentPosition}.");

            // FarmHouseEntrance -> FarmStableEntrance is a known route leg with a >40 degree NavMesh corner.
            // Run it at 10x and require a real direction change between stable segments, not just a collinear corner.
            var cornersBeforeSecondLeg = tracker.CornerTransitions;
            var turnsBeforeSecondLeg = tracker.DirectionChanges;
            tracker.BeginLeg();
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.stable_entrance")), Is.True,
                context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

            var secondLegDeadline = Time.realtimeSinceStartup + 15f;
            while (context.Runtime.State == NpcNavigationState.Moving && Time.realtimeSinceStartup < secondLegDeadline)
            {
                var before = context.Runtime.CurrentPosition;
                var cornerBefore = context.Runtime.CornerIndex;
                yield return null;
                tracker.Observe(context.Runtime.transform, visual,
                    context.Runtime.CurrentPosition - before,
                    cornerBefore != context.Runtime.CornerIndex);
            }

            var secondLegCorners = tracker.CornerTransitions - cornersBeforeSecondLeg;
            var secondLegTurns = tracker.DirectionChanges - turnsBeforeSecondLeg;
            Debug.Log($"[NpcFacingTest] stable={tracker.StableSamples} corners={tracker.CornerTransitions} turns={tracker.DirectionChanges} secondLegCorners={secondLegCorners} secondLegTurns={secondLegTurns} maxLogicalVisual={tracker.MaxLogicalVisualAngle:F2} maxVisualActual={tracker.MaxVisualActualAngle:F2}.");
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"second leg state={context.Runtime.State}, failure={context.Runtime.Failure}, pos={context.Runtime.CurrentPosition}.");
            Assert.That(tracker.StableSamples, Is.GreaterThanOrEqualTo(10), "Need stable 1x/10x movement samples.");
            Assert.That(secondLegCorners, Is.GreaterThanOrEqualTo(1),
                "Second leg must cross at least one NavMesh corner transition.");
            Assert.That(secondLegTurns, Is.GreaterThanOrEqualTo(1),
                "Second leg must include a clear >30 degree direction change after a corner.");
            Assert.That(tracker.MaxLogicalVisualAngle, Is.LessThan(0.5f),
                "Visual child yaw must stay identity-aligned with the logical root through turns.");
            Assert.That(tracker.MaxVisualActualAngle, Is.LessThan(15f),
                "Visual forward must track actual horizontal displacement through straight and corner segments.");
            Assert.That(context.AnimationDriver.CurrentSpeed, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator PauseFreezesPositionRotationAnimationAndResumesWithoutJump()
        {
            var context = InspectVillage();
            var target = AnchorId.Create("anchor.farm.house_entrance");
            Assert.That(context.Runtime.TryMoveTo(target), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving &&
                                        HorizontalDistance(context.Runtime.CurrentPosition, context.InitialAnchor.position) > 0.4f, 5f);

            context.Session.SetPaused(true);
            yield return null;
            yield return null;
            var pausedPosition = context.Runtime.CurrentPosition;
            var pausedRotation = context.Runtime.transform.rotation;
            var pausedAnimatorSpeed = context.Animator.speed;
            var pausedSpeedParameter = context.Animator.GetFloat(Animator.StringToHash("Speed"));
            var pausedNormalizedTime = context.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            var pausedGameSeconds = context.Session.CurrentSnapshot.TotalGameSeconds;
            for (var frame = 0; frame < 5; frame++)
            {
                yield return null;
            }

            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None), "Pause must not be treated as an error.");
            Assert.That(context.Runtime.CurrentPosition, Is.EqualTo(pausedPosition));
            Assert.That(context.Runtime.transform.rotation, Is.EqualTo(pausedRotation));
            Assert.That(context.Animator.speed, Is.EqualTo(0f));
            Assert.That(pausedAnimatorSpeed, Is.EqualTo(0f));
            Assert.That(context.Animator.GetFloat(Animator.StringToHash("Speed")), Is.EqualTo(pausedSpeedParameter).Within(0.0001f));
            Assert.That(context.AnimationDriver.PlaybackScale, Is.EqualTo(0f));
            Assert.That(context.Session.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(pausedGameSeconds).Within(0.000001d));
            Assert.That(Math.Abs(context.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime - pausedNormalizedTime),
                Is.LessThan(0.0001f), "Animator state time must stay frozen while paused.");
            Debug.Log($"[NpcTimingTest] PauseFrozen gameDelta={context.Session.CurrentSnapshot.TotalGameSeconds - pausedGameSeconds:F6}s " +
                      $"positionDelta={Vector3.Distance(context.Runtime.CurrentPosition, pausedPosition):F6}m " +
                      $"normalizedDelta={Math.Abs(context.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime - pausedNormalizedTime):F6} " +
                      $"playback={context.AnimationDriver.PlaybackScale:F3} animatorSpeed={context.Animator.speed:F3}.");

            context.Session.SetPaused(false);
            var restartPosition = pausedPosition;
            yield return null;
            yield return null;
            Assert.That(context.Runtime.CurrentPosition, Is.Not.EqualTo(restartPosition));
            Assert.That(Vector3.Distance(context.Runtime.CurrentPosition, restartPosition), Is.LessThan(0.5f),
                "Resume must not jump by accumulated paused time.");
            context.Runtime.TryCancel();
        }

        [UnityTest]
        public IEnumerator ScaleChangesEntitySimulationAndSameRealTimeAdvancesProportionallyAcrossOneTwoFourTen()
        {
            var target = AnchorId.Create("anchor.market.bonfire");
            var scales = new[] { WorldTimeScale.One, WorldTimeScale.Two, WorldTimeScale.Four, WorldTimeScale.Ten };
            var stableSpeeds = new List<float>();
            foreach (var scale in scales)
            {
                yield return ReloadVillageForMeasurement();
                var context = InspectVillage();
                Assert.That(context.Coordinator.IsBound, Is.True, context.Coordinator.InitializationError);
                context.Session.SetTimeScale(scale);
                yield return null;
                Assert.That(context.Session.CurrentSnapshot.TimeScale, Is.EqualTo(scale));
                Assert.That(context.Runtime.TryMoveTo(target), Is.True, context.Runtime.Failure.ToString());
                yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
                Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

                var samples = new StableSpeedSamples();
                var realStart = Time.realtimeSinceStartupAsDouble;
                var gameStart = context.Session.CurrentSnapshot.TotalGameSeconds;
                var lastFrame = context.Session.SimulationFrameIndex;
                while (Time.realtimeSinceStartupAsDouble - realStart < 0.5d && context.Runtime.State == NpcNavigationState.Moving)
                {
                    var beforePosition = context.Runtime.CurrentPosition;
                    var beforeYaw = context.Runtime.transform.eulerAngles.y;
                    var beforeCorner = context.Runtime.CornerIndex;
                    yield return null;
                    if (context.Runtime.State != NpcNavigationState.Moving)
                    {
                        break;
                    }

                    var frameIndex = context.Session.SimulationFrameIndex;
                    var simulationDelta = frameIndex != lastFrame ? context.Session.LastSimulationDeltaSeconds : 0d;
                    lastFrame = frameIndex;
                    samples.Observe(
                        HorizontalDistance(beforePosition, context.Runtime.CurrentPosition),
                        simulationDelta,
                        Mathf.Abs(Mathf.DeltaAngle(beforeYaw, context.Runtime.transform.eulerAngles.y)),
                        beforeCorner != context.Runtime.CornerIndex);
                }

                var realSeconds = Time.realtimeSinceStartupAsDouble - realStart;
                var simulationSeconds = (context.Session.CurrentSnapshot.TotalGameSeconds - gameStart) /
                                        context.Session.Config.GameSecondsPerRealSecond;
                var multiplier = (int)scale;
                Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving),
                    $"Route ended before the {scale} measurement window; choose a longer route.");
                Assert.That(simulationSeconds / realSeconds, Is.InRange(0.6d * multiplier, 1.5d * multiplier),
                    $"Expected about {multiplier}x simulation advance.");
                Assert.That(samples.Samples, Is.GreaterThanOrEqualTo(5), $"Need stable {scale} movement samples.");
                Assert.That(samples.Speed, Is.EqualTo(2.1f).Within(0.35f),
                    $"Stable {scale} walk speed was {samples.Speed:F3} m/s over {samples.Samples} samples.");
                stableSpeeds.Add(samples.Speed);
                Debug.Log($"[NpcTimingTest] Scale={multiplier}x real={realSeconds:F4}s simulation={simulationSeconds:F4}s " +
                          $"rate={simulationSeconds / realSeconds:F3}x distance={samples.Distance:F3}m speed={samples.Speed:F3}m/s " +
                          $"samples={samples.Samples} animatorSpeedParam={context.Animator.GetFloat(Animator.StringToHash("Speed")):F3} " +
                          $"playback={context.AnimationDriver.PlaybackScale:F3}.");
            }

            Assert.That(stableSpeeds.Max() - stableSpeeds.Min(), Is.LessThan(0.35f),
                "Stable walk speed diverged across 1x/2x/4x/10x: " + string.Join(",", stableSpeeds.Select(value => value.ToString("F3"))));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator SyntheticSubstepsProduceComparableDisplacementForEqualSimulationTimeAcrossScales()
        {
            var target = AnchorId.Create("anchor.market.bonfire");
            var displacements = new Dictionary<int, float>();
            foreach (var scale in new[] { WorldTimeScale.One, WorldTimeScale.Two, WorldTimeScale.Four, WorldTimeScale.Ten })
            {
                yield return ReloadVillageForMeasurement();
                var context = InspectVillage();
                context.Session.SetTimeScale(scale);
                Assert.That(context.Runtime.TryMoveTo(target), Is.True, context.Runtime.Failure.ToString());
                var start = context.Runtime.CurrentPosition;
                var firstFrame = context.Coordinator.LastConsumedSimulationFrameIndex + 100000L;
                for (var index = 0; index < 10; index++)
                {
                    Assert.That(context.Coordinator.ApplySimulationFrameForTests(firstFrame + index, 0.05d, 0.05d, false), Is.True);
                }

                var displacement = HorizontalDistance(start, context.Runtime.CurrentPosition);
                Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving),
                    $"Synthetic 0.5 s simulation ended early at {scale}: {context.Runtime.State}/{context.Runtime.Failure}.");
                Assert.That(displacement, Is.GreaterThan(0.2f));
                displacements[(int)scale] = displacement;
                Debug.Log($"[NpcTimingTest] EqualSimulationTime Scale={(int)scale}x injectedSimulation=0.5000s " +
                          $"substeps=10 displacement={displacement:F4}m playback={context.AnimationDriver.PlaybackScale:F3} " +
                          $"animatorSpeedParam={context.Animator.GetFloat(Animator.StringToHash("Speed")):F3} state={context.Runtime.State}.");
            }

            Assert.That(displacements.Values.Max() - displacements.Values.Min(), Is.LessThan(0.02f),
                "Equal simulated time produced different displacement: " +
                string.Join(",", displacements.Select(pair => pair.Key + "x=" + pair.Value.ToString("F4"))));
        }

        [UnityTest]
        public IEnumerator TenXRealLongFrameConsumesFourToFiveSimulationSecondsInSubsteps()
        {
            var context = InspectVillage();
            Assert.That(context.Coordinator.IsBound, Is.True, context.Coordinator.InitializationError);
            Assert.That(context.Session.SetTimeScale(WorldTimeScale.Ten), Is.True);
            yield return null;
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.market.bonfire")), Is.True, context.Runtime.Failure.ToString());
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));

            var before = context.Runtime.CurrentPosition;
            var frameBefore = context.Session.SimulationFrameIndex;
            var blockedStart = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - blockedStart < 0.41d)
            {
            }

            var blockedSeconds = Time.realtimeSinceStartupAsDouble - blockedStart;
            yield return null;
            var unscaledDelta = Time.unscaledDeltaTime;
            var sessionDelta = context.Session.LastSimulationDeltaSeconds;
            var consumedDelta = context.Coordinator.LastConsumedSimulationDeltaSeconds;
            var displacement = HorizontalDistance(before, context.Runtime.CurrentPosition);
            var animatorSpeed = context.Animator.GetFloat(Animator.StringToHash("Speed"));
            var playback = context.AnimationDriver.PlaybackScale;
            Debug.Log($"[NpcTimingTest] LongFrame10x realBlocked={blockedSeconds:F4}s engineUnscaledDelta={unscaledDelta:F4}s " +
                      $"sessionDelta={sessionDelta:F4}s consumed={consumedDelta:F4}s displacement={displacement:F3}m " +
                      $"speedParam={animatorSpeed:F3} playback={playback:F3} state={context.Runtime.State} failure={context.Runtime.Failure} " +
                      $"frameAdvanced={context.Session.SimulationFrameIndex > frameBefore}.");

            Assert.That(context.Session.SimulationFrameIndex, Is.GreaterThan(frameBefore));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(sessionDelta, Is.InRange(3.5d, 5.0d), "10x 0.41 s frame must become 4-5 simulation seconds.");
            Assert.That(consumedDelta, Is.EqualTo(sessionDelta).Within(0.000001d));
            Assert.That(displacement, Is.GreaterThan(4f), "Long frame must advance through substeps rather than stall or move one frame only.");
            Assert.That(displacement, Is.LessThanOrEqualTo((float)consumedDelta * context.Runtime.Config.WalkSpeed + 0.05f));
            Assert.That(playback, Is.InRange(8f, 12f), "Animator playback must reflect consumed simulation time over unscaled frame time.");
            Assert.That(animatorSpeed, Is.EqualTo(2.1f).Within(0.35f));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator PauseIsNotAnErrorAndLongOrInvalidFrameFailsBeforeAnyMovement()
        {
            var context = InspectVillage();
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True);

            context.Session.SetPaused(true);
            yield return null;
            yield return null;
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.PathPending));
            context.Session.SetPaused(false);
            yield return null;

            Assert.That(context.Runtime.TryCancel(), Is.True);
            var restart = InspectVillage();
            Assert.That(restart.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True);
            var before = restart.Runtime.CurrentPosition;
            var longFrame = restart.Coordinator.LastConsumedSimulationFrameIndex + 1000;
            Assert.That(restart.Coordinator.ApplySimulationFrameForTests(longFrame, 5.01d, 0.5d, false), Is.True);
            Assert.That(restart.Runtime.State, Is.EqualTo(NpcNavigationState.Failed));
            Assert.That(restart.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.SimulationDeltaExceeded));
            Assert.That(Vector3.Distance(restart.Runtime.CurrentPosition, before), Is.LessThan(0.0001f));
            Assert.That(restart.AnimationDriver.CurrentSpeed, Is.EqualTo(0f));
            Assert.That(restart.AnimationDriver.PlaybackScale, Is.EqualTo(0f));
            Assert.That(restart.Animator.GetFloat(Animator.StringToHash("Speed")), Is.EqualTo(0f));

            Assert.That(restart.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True);
            var beforeInvalid = restart.Runtime.CurrentPosition;
            Assert.That(restart.Coordinator.ApplySimulationFrameForTests(longFrame + 1000, double.NaN, 0.016d, false), Is.True);
            Assert.That(restart.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.InvalidSimulationDelta));
            Assert.That(Vector3.Distance(restart.Runtime.CurrentPosition, beforeInvalid), Is.LessThan(0.0001d));
        }

        [UnityTest]
        public IEnumerator DisableReenableAndSessionRebuildRebindWithoutConsumingStaleState()
        {
            var context = InspectVillage();
            Assert.That(context.Coordinator.IsBound, Is.True);

            context.Coordinator.enabled = false;
            yield return null;
            yield return null;
            Assert.That(context.Coordinator.IsBound, Is.False);
            context.Coordinator.enabled = true;
            yield return null;
            yield return null;
            Assert.That(context.Coordinator.IsBound, Is.True, context.Coordinator.InitializationError);
            Assert.That(context.Runtime.IsBound, Is.True);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived).Or.EqualTo(NpcNavigationState.Idle));

            var oldSession = context.WorldRuntime.Session;
            context.WorldRuntime.enabled = false;
            yield return null;
            yield return null;
            Assert.That(context.Coordinator.IsBound, Is.False);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.WorldRuntimeUnavailable));
            Assert.That(oldSession.IsDisposed, Is.True);

            context.WorldRuntime.enabled = true;
            yield return null;
            yield return null;
            yield return null;
            Assert.That(context.Coordinator.IsBound, Is.True, context.Coordinator.InitializationError);
            Assert.That(context.Coordinator.BoundSession, Is.SameAs(context.WorldRuntime.Session));
            Assert.That(context.Coordinator.BoundSession, Is.Not.SameAs(oldSession));
            Assert.That(context.Runtime.IsBound, Is.True);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived).Or.EqualTo(NpcNavigationState.Idle));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
        }

        [UnityTest]
        public IEnumerator NavMeshUnavailableStopsConsumptionAndValidLocalDataRebinds()
        {
            var context = InspectVillage();
            context.Loader.enabled = false;
            context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance"));
            yield return null;
            yield return null;
            Assert.That(context.Coordinator.IsBound, Is.False);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.NavMeshUnavailable));

            context.Loader.enabled = true;
            yield return null;
            yield return null;
            yield return null;
            Assert.That(context.Coordinator.IsBound, Is.True, context.Coordinator.InitializationError);
            Assert.That(context.Runtime.IsBound, Is.True);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived).Or.EqualTo(NpcNavigationState.Idle));
        }

        [UnityTest]
        public IEnumerator DebugUiButtonsDriveMoveCancelAndDevelopmentTestRoute()
        {
            var context = InspectVillage();
            var view = context.DebugView;
            view.SelectAnchor(AnchorId.Create("anchor.farm.house_entrance"));
            Assert.That(view.SelectedAnchorId, Is.EqualTo(AnchorId.Create("anchor.farm.house_entrance")));

            var moveButton = context.Panel.Find("MoveButton").GetComponent<Button>();
            var cancelButton = context.Panel.Find("CancelButton").GetComponent<Button>();
            var routeButton = context.Panel.Find("TestRouteButton").GetComponent<Button>();
            var resetButton = context.Panel.Find("ResetTestRouteButton").GetComponent<Button>();
            Assert.That(moveButton, Is.Not.Null);
            Assert.That(cancelButton, Is.Not.Null);
            Assert.That(routeButton, Is.Not.Null);
            Assert.That(resetButton, Is.Not.Null);

            moveButton.onClick.Invoke();
            yield return null;
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.PathPending).Or.EqualTo(NpcNavigationState.Moving));
            cancelButton.onClick.Invoke();
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Cancelled));
            var cancelledPosition = context.Runtime.CurrentPosition;
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(context.Runtime.CurrentPosition, cancelledPosition), Is.LessThan(0.01f));

            routeButton.onClick.Invoke();
            yield return null;
            Assert.That(view.IsTestRouteActive, Is.True);
            resetButton.onClick.Invoke();
            yield return null;
            Assert.That(view.IsTestRouteActive, Is.False);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Cancelled).Or.EqualTo(NpcNavigationState.Arrived));
        }

        [UnityTest]
        public IEnumerator PlayerContactBlocksNpcAndFailsAfterBoundedReplan()
        {
            var context = InspectVillage();
            var player = context.Root.Find("Player");
            var playerController = player.GetComponent<CharacterController>();
            var target = context.Root.Find(FarmHouseEntrancePath.Substring("Village/".Length));
            var route = new NavMeshPath();
            Assert.That(NavMesh.CalculatePath(context.InitialAnchor.position, target.position,
                NpcSimulationPolicy.WalkableAreaMask, route), Is.True);
            Assert.That(route.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            var blockingPoint = PointAlongPath(route.corners, 1.5f);
            playerController.enabled = false;
            player.position = blockingPoint + Vector3.up * 0.04f;
            player.rotation = Quaternion.identity;
            playerController.enabled = true;
            Physics.SyncTransforms();

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Failed, 8f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Failed),
                $"Expected bounded blocking failure, actual={context.Runtime.State}, failure={context.Runtime.Failure}.");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.BlockedByPlayer)
                .Or.EqualTo(NpcNavigationFailure.BlockedByObstacle)
                .Or.EqualTo(NpcNavigationFailure.Stuck));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, player.position), Is.GreaterThan(0.45f));
        }

        [UnityTest]
        public IEnumerator StandingChecksRejectBridgeEdgeRiverbankAndBuildingCornerInPlayMode()
        {
            var context = InspectVillage();
            var config = context.Runtime.Config;
            Assert.That(config, Is.Not.Null);
            var validator = new NpcNavigationSpaceValidator();
            var root = context.Root;

            var building = root.Find("Landmarks/Farm/Collision/Buildings/Plane.021")?.GetComponent<Collider>();
            Assert.That(building, Is.Not.Null);
            var buildingInside = new Vector3(building.bounds.center.x, building.bounds.min.y + 0.5f, building.bounds.center.z);
            Assert.That(validator.TryEvaluateStanding(buildingInside, config, out _), Is.False);

            var water = root.Find("Environment/Collision/Water/water")?.GetComponent<Collider>();
            Assert.That(water, Is.Not.Null);
            var riverPoint = new Vector3(water.bounds.center.x, water.bounds.max.y + 0.5f, water.bounds.center.z);
            Assert.That(validator.TryEvaluateStanding(riverPoint, config, out _), Is.False);

            var bridge = root.Find("Environment/Collision/Bridges/bridge")?.GetComponent<Collider>();
            Assert.That(bridge, Is.Not.Null);
            var bridgeEdge = new Vector3(bridge.bounds.center.x, bridge.bounds.center.y + 0.4f, bridge.bounds.min.z - 1f);
            Assert.That(validator.TryEvaluateStanding(bridgeEdge, config, out _), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BridgeDeckStepRisersRemainValidWhileBridgeEdgesStayRejected()
        {
            var context = InspectVillage();
            var config = context.Runtime.Config;
            Assert.That(config, Is.Not.Null);
            var validator = new NpcNavigationSpaceValidator();
            var totalRisers = 0;
            foreach (var bridgePath in new[] { "Environment/Collision/Bridges/bridge", "Environment/Collision/Bridges/bridge2" })
            {
                var bridge = context.Root.Find(bridgePath)?.GetComponent<Collider>();
                Assert.That(bridge, Is.Not.Null, bridgePath);
                var bounds = bridge.bounds;
                var centerZ = bounds.center.z;
                var risers = 0;
                var rejected = 0;
                for (var x = bounds.min.x + 0.05f; x <= bounds.max.x - 0.05f; x += 0.002f)
                {
                    if (!Physics.Raycast(new Vector3(x, bounds.max.y + 1f, centerZ), Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore) ||
                        hit.collider != bridge)
                    {
                        continue;
                    }

                    if (Vector3.Angle(hit.normal, Vector3.up) <= config.MaxSupportSlopeDegrees + 0.5f)
                    {
                        continue;
                    }

                    if (!NavMesh.SamplePosition(hit.point + Vector3.up * 0.05f, out var navHit, 0.15f, NpcSimulationPolicy.WalkableAreaMask) ||
                        HorizontalDistance(navHit.position, hit.point) > 0.05f)
                    {
                        continue;
                    }

                    risers++;
                    if (!validator.TryEvaluateStanding(navHit.position, config, out var check))
                    {
                        rejected++;
                        Debug.LogWarning($"[BridgeStepTest] {bridgePath} rejected riser x={x:F3} pos={navHit.position:F3} failure={check.Failure} support={check.SupportPosition:F3} slope={check.SupportSlopeDegrees:F1}");
                    }
                }

                totalRisers += risers;
                Debug.Log($"[BridgeStepTest] {bridgePath}: navmesh-covered risers={risers}, rejected={rejected}");
                Assert.That(risers, Is.GreaterThan(0), "Expected climbable slab risers beneath navmesh on " + bridgePath);
                Assert.That(rejected, Is.EqualTo(0), $"Rejected {rejected}/{risers} navmesh-covered step risers on {bridgePath}.");
            }

            Assert.That(totalRisers, Is.GreaterThan(0));
            var sampleBridge = context.Root.Find("Environment/Collision/Bridges/bridge")?.GetComponent<Collider>();
            Assert.That(sampleBridge, Is.Not.Null);
            var southEdge = new Vector3(sampleBridge.bounds.center.x, sampleBridge.bounds.center.y + 0.4f, sampleBridge.bounds.min.z - 1f);
            Assert.That(validator.TryEvaluateStanding(southEdge, config, out _), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FullDebugTestRouteReachesTwentyOneAnchorsAndBothBridges()
        {
            var context = InspectVillage();
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var routineDriver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(routineDriver, Is.Not.Null);
            routineDriver.enabled = false;
            var routeButton = context.Panel.Find("TestRouteButton").GetComponent<Button>();
            Assert.That(routeButton, Is.Not.Null);
            routeButton.onClick.Invoke();

            var visited = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var bridge1 = context.Root.Find("Environment/Collision/Bridges/bridge").GetComponent<Collider>();
            var bridge2 = context.Root.Find("Environment/Collision/Bridges/bridge2").GetComponent<Collider>();
            var enteredBridge1 = false;
            var enteredBridge2 = false;
            var lastArrived = string.Empty;
            var deadline = Time.realtimeSinceStartup + 55f;
            while (context.DebugView.IsTestRouteActive && Time.realtimeSinceStartup < deadline)
            {
                var position = context.Runtime.CurrentPosition;
                if (ContainsXz(bridge1.bounds, position) && Mathf.Abs(position.y - bridge1.bounds.center.y) < 2f)
                {
                    enteredBridge1 = true;
                }

                if (ContainsXz(bridge2.bounds, position) && Mathf.Abs(position.y - bridge2.bounds.center.y) < 2f)
                {
                    enteredBridge2 = true;
                }

                if (context.Runtime.State == NpcNavigationState.Arrived && context.Runtime.TargetAnchorId.HasValue)
                {
                    var arrived = context.Runtime.TargetAnchorId.Value.Value;
                    if (!string.Equals(arrived, lastArrived, StringComparison.Ordinal))
                    {
                        visited.Add(arrived);
                        lastArrived = arrived;
                    }
                }
                else if (context.Runtime.State == NpcNavigationState.Failed)
                {
                    Assert.Fail($"Debug test route failed at '{context.Runtime.TargetAnchorId}' with " +
                                $"{context.Runtime.Failure}; position={context.Runtime.CurrentPosition}.");
                }

                yield return null;
            }

            Assert.That(context.DebugView.IsTestRouteActive, Is.False,
                $"Debug test route did not finish within timeout. Visited {visited.Count}/21, last={lastArrived}, pos={context.Runtime.CurrentPosition}, state={context.Runtime.State}, failure={context.Runtime.Failure}.");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(visited.Count, Is.EqualTo(21), "Visited=" + string.Join(",", visited.OrderBy(x => x)));
            Assert.That(enteredBridge1, Is.True, "Full NPC route must physically cross the south bridge.");
            Assert.That(enteredBridge2, Is.True, "Full NPC route must physically cross the central bridge.");
            routineDriver.enabled = true;
        }

        [UnityTest]
        public IEnumerator FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing()
        {
                        var context = InspectVillage();
DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var bridge2 = context.Root.Find("Environment/Collision/Bridges/bridge2").GetComponent<Collider>();
            Assert.That(bridge2, Is.Not.Null);
            var validator = new NpcNavigationSpaceValidator();
            var config = context.Runtime.Config;
            Assert.That(validator.TryEvaluateStanding(new Vector3(-2.401f, 0.058f, 0.081f), config, out var landingCheck), Is.True,
                $"Bridge2 east landing must be standable: {landingCheck.Failure}, nav={landingCheck.NavMeshPosition}, support={landingCheck.SupportPosition}.");

            var target = AnchorId.Create("anchor.market.stall_01");
            Assert.That(context.Runtime.TryMoveTo(target), Is.True, context.Runtime.Failure.ToString());
            var enteredBridge2 = false;
            var deadline = Time.realtimeSinceStartup + 25f;
            while (context.Runtime.State != NpcNavigationState.Arrived &&
                   context.Runtime.State != NpcNavigationState.Failed &&
                   Time.realtimeSinceStartup < deadline)
            {
                if (ContainsXz(bridge2.bounds, context.Runtime.CurrentPosition))
                {
                    enteredBridge2 = true;
                }

                yield return null;
            }

            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"FarmFieldWork -> MarketStall01 route failed: state={context.Runtime.State}, failure={context.Runtime.Failure}, pos={context.Runtime.CurrentPosition}.");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(enteredBridge2, Is.True, "FarmFieldWork -> MarketStall01 route must cross bridge2.");
            var targetObject = context.Root.Find("Landmarks/Market/Anchors/MarketStall01");
            Assert.That(targetObject, Is.Not.Null);
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, targetObject.position), Is.LessThan(0.2f));
        }

        [UnityTest]
        public IEnumerator CameraModeSwitchDoesNotResetNpcNavigationOrClock()
        {
                        var context = InspectVillage();
DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var target = AnchorId.Create("anchor.market.bonfire");
            Assert.That(context.Runtime.TryMoveTo(target), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 5f);
            var targetBefore = context.Runtime.TargetAnchorId;
            var revisionBefore = context.Runtime.Revision;
            var positionBefore = context.Runtime.CurrentPosition;
            var cameraSystem = context.Root.Find("Camera").GetComponent<Hearthvale.Presentation.CameraSystem.CameraSystemController>();
            Assert.That(cameraSystem, Is.Not.Null);
            Assert.That(cameraSystem.RequestToggle(), Is.True);
            yield return WaitUntil(() => !cameraSystem.IsTransitioning, 5f);
            Assert.That(cameraSystem.CurrentMode, Is.EqualTo(Hearthvale.Presentation.CameraSystem.CameraMode.Observer));
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(targetBefore));
            Assert.That(context.Runtime.Revision, Is.EqualTo(revisionBefore));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));
            Assert.That(Vector3.Distance(context.Runtime.CurrentPosition, positionBefore), Is.GreaterThan(0.2f));

            Assert.That(cameraSystem.RequestToggle(), Is.True);
            yield return WaitUntil(() => !cameraSystem.IsTransitioning, 5f);
            Assert.That(cameraSystem.CurrentMode, Is.EqualTo(Hearthvale.Presentation.CameraSystem.CameraMode.Resident));
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(targetBefore));
            Assert.That(context.Runtime.Revision, Is.EqualTo(revisionBefore));
            context.Runtime.TryCancel();
        }
        private static VillageNpcContext InspectVillage()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            var root = scene.GetRootGameObjects().Single().transform;
            var npcs = root.Find("Npcs");
            var navigation = root.Find("Navigation");
            var panel = root.Find("DebugCanvas/NpcNavigationPanel");
            Assert.That(npcs, Is.Not.Null);
            Assert.That(navigation, Is.Not.Null);
            Assert.That(panel, Is.Not.Null);
            var coordinator = npcs.GetComponent<NpcSimulationCoordinator>();
            var agent = npcs.Find("FarmerMira").GetComponent<NpcRuntimeAgent>();
            var runtime = agent.NavigationRuntime;
            var loader = navigation.GetComponent<VillageNavMeshLoader>();
            var worldRuntime = root.Find("WorldRuntime").GetComponent<WorldBootstrap>();
            var animator = agent.GetComponentInChildren<Animator>(true);
            var animationDriver = agent.AnimationDriver;
            var initialAnchor = root.Find(FarmFieldWorkPath.Substring("Village/".Length));
            var debugView = panel.GetComponent<NpcNavigationDebugView>();
            Assert.That(coordinator, Is.Not.Null);
            Assert.That(agent, Is.Not.Null);
            Assert.That(runtime, Is.Not.Null);
            Assert.That(loader, Is.Not.Null);
            Assert.That(worldRuntime, Is.Not.Null);
            Assert.That(animator, Is.Not.Null);
            Assert.That(animationDriver, Is.Not.Null);
            Assert.That(initialAnchor, Is.Not.Null);
            Assert.That(debugView, Is.Not.Null);
            return new VillageNpcContext(root, coordinator, agent, runtime, loader, worldRuntime,
                animator, animationDriver, initialAnchor, panel, debugView);
        }

        private static bool ContainsXz(Bounds bounds, Vector3 point)
        {
            return point.x >= bounds.min.x && point.x <= bounds.max.x &&
                   point.z >= bounds.min.z && point.z <= bounds.max.z;
        }
        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        private static IEnumerator ReloadVillageForMeasurement()
        {
            yield return UnloadVillageIfLoaded();
            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            yield return null;
            yield return null;
        }

        private static IEnumerator UnloadVillageIfLoaded()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            if (SceneManager.sceneCount == 1)
            {
                var host = SceneManager.CreateScene(TestHostSceneName);
                SceneManager.SetActiveScene(host);
            }

            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation != null)
            {
                yield return operation;
            }
        }

        private static Vector3 PointAlongPath(Vector3[] corners, float distance)
        {
            Assert.That(corners, Is.Not.Null);
            Assert.That(corners.Length, Is.GreaterThan(1));
            var remaining = distance;
            for (var index = 1; index < corners.Length; index++)
            {
                var from = corners[index - 1];
                var to = corners[index];
                var segment = Vector3.Distance(from, to);
                if (segment >= remaining && segment > 0.0001f)
                {
                    return Vector3.Lerp(from, to, remaining / segment);
                }

                remaining -= segment;
            }

            return corners[corners.Length - 1];
        }
        private static Transform GetCameraFollowTarget(CameraRigController rig)
        {
            var field = typeof(CameraRigController).GetField("followTarget", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "CameraRigController.followTarget field is missing.");
            return field.GetValue(rig) as Transform;
        }

        private static Vector3 HorizontalForward(Transform target)
        {
            var forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            return forward.sqrMagnitude <= 0.000001f ? Vector3.zero : forward.normalized;
        }

        private sealed class StableSpeedSamples
        {
            public double SimulationSeconds { get; private set; }
            public float Distance { get; private set; }
            public int Samples { get; private set; }
            public float Speed => SimulationSeconds <= 0d ? 0f : (float)(Distance / SimulationSeconds);

            public void Observe(float distance, double simulationDelta, float yawChangeDegrees, bool cornerChanged)
            {
                if (cornerChanged || distance <= 0.000001f || simulationDelta <= 0d ||
                    !IsFinite(simulationDelta) || yawChangeDegrees > 2f)
                {
                    return;
                }

                Distance += distance;
                SimulationSeconds += simulationDelta;
                Samples++;
            }

            private static bool IsFinite(double value)
            {
                return !double.IsNaN(value) && !double.IsInfinity(value);
            }
        }

        private sealed class FacingTracker
        {
            private Vector3? _lastStableDirection;

            public void BeginLeg()
            {
                _lastStableDirection = null;
            }

            public int StableSamples { get; private set; }
            public int CornerTransitions { get; private set; }
            public int DirectionChanges { get; private set; }
            public float MaxLogicalVisualAngle { get; private set; }
            public float MaxVisualActualAngle { get; private set; }

            public void Observe(Transform logicalRoot, Transform visual, Vector3 displacement, bool cornerChanged)
            {
                displacement.y = 0f;
                if (displacement.sqrMagnitude <= 0.000001f)
                {
                    return;
                }

                var logicalForward = HorizontalForward(logicalRoot);
                var visualForward = HorizontalForward(visual);
                Assert.That(logicalForward.sqrMagnitude, Is.GreaterThan(0.9f));
                Assert.That(visualForward.sqrMagnitude, Is.GreaterThan(0.9f));
                var logicalVisual = Vector3.Angle(logicalForward, visualForward);
                MaxLogicalVisualAngle = Mathf.Max(MaxLogicalVisualAngle, logicalVisual);
                Assert.That(logicalVisual, Is.LessThan(0.5f),
                    $"Visual child must not rotate independently of the logical root; angle={logicalVisual:F2}.");

                if (cornerChanged)
                {
                    CornerTransitions++;
                    return;
                }

                var actualDirection = displacement.normalized;
                var visualActual = Vector3.Angle(visualForward, actualDirection);
                MaxVisualActualAngle = Mathf.Max(MaxVisualActualAngle, visualActual);
                Assert.That(visualActual, Is.LessThan(15f),
                    $"Visual forward must align with actual displacement; angle={visualActual:F2}, visual={visualForward:F3}, actual={actualDirection:F3}.");
                if (_lastStableDirection.HasValue &&
                    Vector3.Angle(_lastStableDirection.Value, actualDirection) > 30f)
                {
                    DirectionChanges++;
                }

                _lastStableDirection = actualDirection;
                StableSamples++;
            }
        }

        private static Vector3 HorizontalDirection(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            delta.y = 0f;
            return delta.sqrMagnitude <= 0.000001f ? Vector3.zero : delta.normalized;
        }
        private static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            var delta = right - left;
            delta.y = 0f;
            return delta.magnitude;
        }

        private sealed class VillageNpcContext
        {
            public VillageNpcContext(Transform root, NpcSimulationCoordinator coordinator, NpcRuntimeAgent agent,
                NpcNavigationRuntime runtime, VillageNavMeshLoader loader, WorldBootstrap worldRuntime,
                Animator animator, NpcAnimationDriver animationDriver, Transform initialAnchor,
                Transform panel, NpcNavigationDebugView debugView)
            {
                Root = root;
                Coordinator = coordinator;
                Agent = agent;
                Runtime = runtime;
                Loader = loader;
                WorldRuntime = worldRuntime;
                Animator = animator;
                AnimationDriver = animationDriver;
                InitialAnchor = initialAnchor;
                Panel = panel;
                DebugView = debugView;
            }

            public Transform Root { get; }
            public NpcSimulationCoordinator Coordinator { get; }
            public NpcRuntimeAgent Agent { get; }
            public NpcNavigationRuntime Runtime { get; }
            public VillageNavMeshLoader Loader { get; }
            public WorldBootstrap WorldRuntime { get; }
            public WorldRuntimeSession Session => WorldRuntime.Session;
            public Animator Animator { get; }
            public NpcAnimationDriver AnimationDriver { get; }
            public Transform InitialAnchor { get; }
            public Transform Panel { get; }
            public NpcNavigationDebugView DebugView { get; }
        }
    }
}















