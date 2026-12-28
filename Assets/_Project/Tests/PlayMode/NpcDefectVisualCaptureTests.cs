using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcDefectVisualCaptureTests : InputTestFixture
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string EvidenceRelativeDirectory = "docs/evidence/phase2-npc-runtime-navigation/defect-fix";
        private const int FrameWidth = 960;
        private const int FrameHeight = 540;

        private static readonly string CameraHeader =
            "frame\ttime_scale\tcamera_mode\tplayer_x\tplayer_y\tplayer_z\tcamera_x\tcamera_y\tcamera_z\t" +
            "npc_x\tnpc_y\tnpc_z\tnpc_state\tnpc_corner\tcamera_target\tdistance_camera_player\tdistance_camera_npc\t" +
            "player_speed\tnpc_speed";

        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
            }

            _keyboard = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator CaptureResidentCameraWithStationaryPlayerAndNearbyMovingNpc()
        {
            yield return LoadVillage();
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            var context = ResolveContext();
            AssertResidentCameraFollowsPlayer(context);

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.residence.east_a.entrance")), Is.True,
                context.Runtime.Failure.ToString());
            yield return WaitUntil(
                () => context.Runtime.State == NpcNavigationState.Moving &&
                      HorizontalDistance(context.Runtime.CurrentPosition, context.PlayerTransform.position) < 16f, 30f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving),
                "NPC did not reach the south bridge area near the Player.");

            context.Session.SetTimeScale(WorldTimeScale.Two);
            yield return new WaitForSecondsRealtime(0.15f);

            var framesDirectory = PrepareFramesDirectory("camera-player-static-npc-nearby");
            var rows = new List<string> { CameraHeader };
            var playerStart = context.PlayerTransform.position;
            var cameraStart = context.CameraRig.transform.position;
            var npcStart = context.Runtime.CurrentPosition;
            var closestNpcToPlayer = float.PositiveInfinity;

            for (var frame = 0; frame < 24; frame++)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(context.CameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
                Assert.That(context.CameraSystem.Player.transform, Is.SameAs(context.PlayerTransform));
                Assert.That(GetCameraFollowTarget(context.CameraRig), Is.SameAs(context.PlayerTransform));
                closestNpcToPlayer = Mathf.Min(closestNpcToPlayer,
                    HorizontalDistance(context.Runtime.CurrentPosition, context.PlayerTransform.position));
                CaptureCameraFrame(context.Camera, Path.Combine(framesDirectory, $"frame-{frame + 1:00}.png"));
                rows.Add(FormatCameraRow(frame + 1, context));
            }

            File.WriteAllLines(Path.Combine(framesDirectory, "manifest.tsv"), rows);
            Assert.That(HorizontalDistance(context.PlayerTransform.position, playerStart), Is.LessThan(0.001f),
                "Player must remain stationary in this capture.");
            Assert.That(HorizontalDistance(context.CameraRig.transform.position, cameraStart), Is.LessThan(0.1f),
                "Resident camera moved while the Player stayed stationary and only the NPC moved nearby.");
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, npcStart), Is.GreaterThan(2f),
                "NPC must visibly move during the capture.");
            Assert.That(closestNpcToPlayer, Is.LessThan(16f),
                "NPC must pass near the stationary Player during the capture.");
            Assert.That(context.CameraSystem.Player.transform, Is.SameAs(context.PlayerTransform));
            Assert.That(GetCameraFollowTarget(context.CameraRig), Is.SameAs(context.PlayerTransform));
            context.Runtime.TryCancel();
        }

        [UnityTest]
        public IEnumerator CaptureResidentCameraWithPlayerAndNpcMovingTogether()
        {
            yield return LoadVillage();
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            var context = ResolveContext();
            AssertResidentCameraFollowsPlayer(context);
            context.CameraSystem.InputReader.HandleApplicationFocus(true);
            context.PlayerController.InputReader.HandleApplicationFocus(true);
            yield return null;

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.residence.east_a.entrance")), Is.True,
                context.Runtime.Failure.ToString());
            yield return WaitUntil(
                () => context.Runtime.State == NpcNavigationState.Moving &&
                      HorizontalDistance(context.Runtime.CurrentPosition, context.PlayerTransform.position) < 16f, 30f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving),
                "NPC did not reach the south bridge area near the Player.");

            context.Session.SetTimeScale(WorldTimeScale.Two);
            var framesDirectory = PrepareFramesDirectory("camera-player-and-npc-moving");
            var rows = new List<string> { CameraHeader };
            var playerStart = context.PlayerTransform.position;
            var cameraStart = context.CameraRig.transform.position;
            var npcStart = context.Runtime.CurrentPosition;

            Press(_keyboard.sKey);
            yield return null;
            var moveDeadline = Time.realtimeSinceStartup + 3f;
            while (HorizontalDistance(context.PlayerTransform.position, playerStart) < 0.35f &&
                   Time.realtimeSinceStartup < moveDeadline)
            {
                yield return null;
            }

            Assert.That(HorizontalDistance(context.PlayerTransform.position, playerStart), Is.GreaterThan(0.35f),
                "Simulated S input did not move the formal Player.");

            for (var frame = 0; frame < 24; frame++)
            {
                yield return new WaitForSecondsRealtime(0.09f);
                Assert.That(context.CameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
                Assert.That(context.CameraSystem.Player.transform, Is.SameAs(context.PlayerTransform));
                Assert.That(GetCameraFollowTarget(context.CameraRig), Is.SameAs(context.PlayerTransform));
                Assert.That(HorizontalDistance(context.CameraRig.transform.position, context.PlayerTransform.position),
                    Is.LessThan(20f), "Resident camera drifted away from the moving Player.");
                Assert.That(HorizontalDistance(context.CameraRig.transform.position, context.Runtime.CurrentPosition),
                    Is.GreaterThan(2.5f), "Resident camera acquired the NPC while both entities moved.");
                CaptureCameraFrame(context.Camera, Path.Combine(framesDirectory, $"frame-{frame + 1:00}.png"));
                rows.Add(FormatCameraRow(frame + 1, context));
            }

            Release(_keyboard.sKey);
            yield return null;
            File.WriteAllLines(Path.Combine(framesDirectory, "manifest.tsv"), rows);

            var playerDelta = Vector3.ProjectOnPlane(context.PlayerTransform.position - playerStart, Vector3.up);
            var cameraDelta = Vector3.ProjectOnPlane(context.CameraRig.transform.position - cameraStart, Vector3.up);
            var npcDelta = Vector3.ProjectOnPlane(context.Runtime.CurrentPosition - npcStart, Vector3.up);
            Assert.That(playerDelta.magnitude, Is.GreaterThan(1f), "Player must move during the capture.");
            Assert.That(npcDelta.magnitude, Is.GreaterThan(1f), "NPC must move during the capture.");
            Assert.That(cameraDelta.magnitude, Is.GreaterThan(0.5f), "Resident camera must follow the moving Player.");
            Assert.That(Vector3.Dot(cameraDelta.normalized, playerDelta.normalized), Is.GreaterThan(0.6f),
                "Resident camera did not follow the Player's movement direction.");
            Assert.That(context.CameraSystem.Player.transform, Is.SameAs(context.PlayerTransform));
            Assert.That(GetCameraFollowTarget(context.CameraRig), Is.SameAs(context.PlayerTransform));
            context.Runtime.TryCancel();
        }

        [UnityTest]
        public IEnumerator CaptureNpcFacingThroughStraightTurnAndArrival()
        {
            yield return LoadVillage();
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            var context = ResolveContext();
            var visual = context.Root.Find("Npcs/FarmerMira/Visual");
            Assert.That(visual, Is.Not.Null);
            Assert.That(Quaternion.Angle(visual.localRotation, Quaternion.identity), Is.LessThan(0.01f),
                "Worker_Female faces +Z; Visual must keep identity yaw.");

            // Use the validated 19-anchor debug route to reach SmithyEntrance, then capture the final
            // SmithyEntrance -> WoodlandEdgeWork leg (central bridge, a >40 degree corner and arrival).
            var debugView = context.Root.Find("DebugCanvas/NpcNavigationPanel").GetComponent<NpcNavigationDebugView>();
            var routineDriver = context.Root.Find("Npcs/FarmerMira").GetComponent<NpcRoutineDriver>();
            Assert.That(routineDriver, Is.Not.Null);
            routineDriver.enabled = false;
            Assert.That(debugView, Is.Not.Null);
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            debugView.StartDebugTestRoute();
            yield return WaitUntil(
                () => context.Runtime.State == NpcNavigationState.Moving &&
                      context.Runtime.TargetAnchorId.HasValue &&
                      string.Equals(context.Runtime.TargetAnchorId.Value.Value, "anchor.woodland.edge_work", StringComparison.Ordinal),
                120f);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving),
                $"Debug route did not reach the final leg: state={context.Runtime.State}, failure={context.Runtime.Failure}, target={context.Runtime.TargetAnchorId}.");

            Assert.That(context.CameraSystem.RequestToggle(), Is.True);
            yield return WaitUntil(() => context.CameraSystem.Phase == CameraTransitionPhase.StableObserver, 5f);
            Assert.That(context.CameraSystem.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));

            context.Session.SetTimeScale(WorldTimeScale.Four);
            var framesDirectory = PrepareFramesDirectory("npc-walk-turn-arrive");
            var rows = new List<string>
            {
                "frame\tnpc_state\tnpc_failure\tnpc_corner\tnpc_x\tnpc_y\tnpc_z\tlogical_yaw\tvisual_yaw\t" +
                "actual_yaw\tvisual_actual_angle\tlogical_visual_angle\tspeed_parameter\tplayback_scale"
            };

            var lastCorner = context.Runtime.CornerIndex;
            var previousStableDirection = Vector3.zero;
            var hasPreviousStableDirection = false;
            var directionChanges = 0;
            var cornerTransitions = 0;
            var stableSamples = 0;
            var maxStableVisualActual = 0f;
            var maxLogicalVisual = 0f;
            var idleFramesAfterArrival = 0;

            for (var frame = 0; frame < 64; frame++)
            {
                SetClearObserverPose(context.CameraRig, context.Runtime, context.PlayerTransform, 320f, 38f, 8f);
                var beforePosition = context.Runtime.CurrentPosition;
                yield return new WaitForSecondsRealtime(0.14f);

                var currentPosition = context.Runtime.CurrentPosition;
                var state = context.Runtime.State;
                var corner = context.Runtime.CornerIndex;
                var cornerChanged = corner != lastCorner;
                if (cornerChanged)
                {
                    cornerTransitions++;
                    lastCorner = corner;
                }

                var logicalForward = HorizontalForward(context.Runtime.transform);
                var visualForward = HorizontalForward(visual);
                var logicalVisual = Vector3.Angle(logicalForward, visualForward);
                maxLogicalVisual = Mathf.Max(maxLogicalVisual, logicalVisual);
                Assert.That(logicalVisual, Is.LessThan(0.5f),
                    $"Visual child yaw diverged from the logical root at frame {frame + 1}: {logicalVisual:F2} degrees.");

                var displacement = Vector3.ProjectOnPlane(currentPosition - beforePosition, Vector3.up);
                var actualYaw = 0f;
                var visualActual = 0f;
                if (displacement.magnitude > 0.02f)
                {
                    var actualDirection = displacement.normalized;
                    actualYaw = Mathf.Atan2(actualDirection.x, actualDirection.z) * Mathf.Rad2Deg;
                    visualActual = Vector3.Angle(visualForward, actualDirection);
                    if (!cornerChanged && state == NpcNavigationState.Moving)
                    {
                        stableSamples++;
                        maxStableVisualActual = Mathf.Max(maxStableVisualActual, visualActual);
                        Assert.That(visualActual, Is.LessThan(15f),
                            $"Frame {frame + 1}: visual forward vs actual movement angle={visualActual:F2}.");
                        if (hasPreviousStableDirection && Vector3.Angle(previousStableDirection, actualDirection) > 30f)
                        {
                            directionChanges++;
                        }

                        previousStableDirection = actualDirection;
                        hasPreviousStableDirection = true;
                    }
                }

                if (state == NpcNavigationState.Arrived)
                {
                    idleFramesAfterArrival++;
                }

                rows.Add(FormatFacingRow(frame + 1, context, logicalForward, visualForward, actualYaw, visualActual, logicalVisual));
                CaptureCameraFrame(context.Camera, Path.Combine(framesDirectory, $"frame-{frame + 1:00}.png"));
                if (state == NpcNavigationState.Arrived && idleFramesAfterArrival >= 6)
                {
                    break;
                }
            }

            File.WriteAllLines(Path.Combine(framesDirectory, "manifest.tsv"), rows);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"state={context.Runtime.State}, failure={context.Runtime.Failure}, pos={context.Runtime.CurrentPosition}.");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(stableSamples, Is.GreaterThanOrEqualTo(8), "Need stable movement samples through the route.");
            Assert.That(cornerTransitions, Is.GreaterThanOrEqualTo(1), "Route must cross at least one corner.");
            Assert.That(directionChanges, Is.GreaterThanOrEqualTo(1), "Route must include a clear >30 degree turn.");
            Assert.That(maxStableVisualActual, Is.LessThan(15f),
                "Visual forward must track actual horizontal movement on stable frames.");
            Assert.That(maxLogicalVisual, Is.LessThan(0.5f),
                "Visual child must stay identity-aligned with the logical root.");
            Assert.That(idleFramesAfterArrival, Is.GreaterThanOrEqualTo(4),
                "Capture must include arrival Idle frames rather than freezing in the walk pose.");
            Assert.That(context.AnimationDriver.CurrentSpeed, Is.EqualTo(0f));
            Assert.That(context.Animator.speed, Is.GreaterThan(0f));
            debugView.StopDebugTestRoute();
            routineDriver.enabled = true;

            Assert.That(context.CameraSystem.RequestToggle(), Is.True);
            yield return WaitUntil(() => context.CameraSystem.Phase == CameraTransitionPhase.StableResident, 5f);
            Assert.That(context.CameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(context.CameraSystem.Player.transform, Is.SameAs(context.PlayerTransform));
            Assert.That(GetCameraFollowTarget(context.CameraRig), Is.SameAs(context.PlayerTransform));
        }

        private static void AssertResidentCameraFollowsPlayer(CaptureContext context)
        {
            Assert.That(context.CameraSystem, Is.Not.Null);
            Assert.That(context.CameraSystem.Rig, Is.Not.Null);
            Assert.That(context.CameraSystem.Player, Is.Not.Null);
            Assert.That(context.CameraSystem.Player.transform, Is.SameAs(context.PlayerTransform));
            Assert.That(context.CameraSystem.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(GetCameraFollowTarget(context.CameraRig), Is.SameAs(context.PlayerTransform),
                "CameraRigController.followTarget must be the formal Player transform.");
            Assert.That(GetCameraFollowTarget(context.CameraRig), Is.Not.SameAs(context.Runtime.transform));
            Assert.That(context.PlayerTransform, Is.Not.SameAs(context.Runtime.transform));
        }

        private static string FormatCameraRow(int frame, CaptureContext context)
        {
            var player = context.PlayerTransform.position;
            var camera = context.CameraRig.transform.position;
            var npc = context.Runtime.CurrentPosition;
            var snapshot = context.Session.CurrentSnapshot;
            return string.Join("\t", new[]
            {
                frame.ToString(CultureInfo.InvariantCulture),
                snapshot.TimeScale.ToString(),
                context.CameraSystem.CurrentMode.ToString(),
                F(player.x), F(player.y), F(player.z),
                F(camera.x), F(camera.y), F(camera.z),
                F(npc.x), F(npc.y), F(npc.z),
                context.Runtime.State.ToString(),
                context.Runtime.CornerIndex.ToString(CultureInfo.InvariantCulture),
                GetCameraFollowTarget(context.CameraRig).name,
                F(HorizontalDistance(camera, player)),
                F(HorizontalDistance(camera, npc)),
                F(context.PlayerController.CurrentHorizontalSpeed),
                F(context.AnimationDriver.CurrentSpeed)
            });
        }

        private static string FormatFacingRow(int frame, CaptureContext context, Vector3 logicalForward, Vector3 visualForward,
            float actualYaw, float visualActualAngle, float logicalVisualAngle)
        {
            var position = context.Runtime.CurrentPosition;
            var logicalYaw = Mathf.Atan2(logicalForward.x, logicalForward.z) * Mathf.Rad2Deg;
            var visualYaw = Mathf.Atan2(visualForward.x, visualForward.z) * Mathf.Rad2Deg;
            return string.Join("\t", new[]
            {
                frame.ToString(CultureInfo.InvariantCulture),
                context.Runtime.State.ToString(),
                context.Runtime.Failure.ToString(),
                context.Runtime.CornerIndex.ToString(CultureInfo.InvariantCulture),
                F(position.x), F(position.y), F(position.z),
                logicalYaw.ToString("F2", CultureInfo.InvariantCulture),
                visualYaw.ToString("F2", CultureInfo.InvariantCulture),
                actualYaw.ToString("F2", CultureInfo.InvariantCulture),
                visualActualAngle.ToString("F2", CultureInfo.InvariantCulture),
                logicalVisualAngle.ToString("F2", CultureInfo.InvariantCulture),
                context.Animator.GetFloat(Animator.StringToHash("Speed")).ToString("F3", CultureInfo.InvariantCulture),
                context.AnimationDriver.PlaybackScale.ToString("F3", CultureInfo.InvariantCulture)
            });
        }

        private static string F(float value)
        {
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static void CaptureCameraFrame(Camera camera, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var renderTexture = RenderTexture.GetTemporary(
                FrameWidth, FrameHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                var texture = new Texture2D(FrameWidth, FrameHeight, TextureFormat.RGB24, false, false);
                try
                {
                    texture.ReadPixels(new Rect(0f, 0f, FrameWidth, FrameHeight), 0, 0);
                    texture.Apply(false, false);
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.Destroy(texture);
                }
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }

        private static float SetClearObserverPose(CameraRigController rig, NpcNavigationRuntime runtime,
            Transform player, float preferredYaw, float pitch, float distance)
        {
            var pivot = runtime.CurrentPosition + Vector3.up * 1.15f;
            var yawCandidates = new[]
            {
                preferredYaw, preferredYaw + 45f, preferredYaw - 45f, preferredYaw + 90f,
                preferredYaw - 90f, preferredYaw + 135f, preferredYaw - 135f, preferredYaw + 180f
            };
            var pitchCandidates = new[] { pitch, Mathf.Min(pitch + 10f, 68f), 68f };
            var fallbackPose = new ObserverCameraPose(pivot, preferredYaw, pitch, distance);
            var fallbackYaw = preferredYaw;
            var bestBlockedRays = int.MaxValue;
            for (var pitchIndex = 0; pitchIndex < pitchCandidates.Length; pitchIndex++)
            {
                for (var yawIndex = 0; yawIndex < yawCandidates.Length; yawIndex++)
                {
                    var candidateYaw = yawCandidates[yawIndex];
                    var candidate = new ObserverCameraPose(pivot, candidateYaw, pitchCandidates[pitchIndex], distance);
                    var blockedRays = CountViewBlockers(pivot, candidate, runtime.transform, player);
                    if (blockedRays == 0)
                    {
                        rig.SetStableObserver(candidate);
                        return candidateYaw;
                    }

                    if (blockedRays < bestBlockedRays)
                    {
                        bestBlockedRays = blockedRays;
                        fallbackPose = candidate;
                        fallbackYaw = candidateYaw;
                    }
                }
            }

            rig.SetStableObserver(fallbackPose);
            return fallbackYaw;
        }

        private static int CountViewBlockers(Vector3 pivot, ObserverCameraPose pose, Transform npc, Transform player)
        {
            var cameraPosition = pose.CameraPosition;
            var blockers = 0;
            var nearOverlaps = Physics.OverlapSphere(cameraPosition, 0.9f, ~0, QueryTriggerInteraction.Ignore);
            for (var index = 0; index < nearOverlaps.Length; index++)
            {
                var collider = nearOverlaps[index];
                if (collider != null && !collider.isTrigger && !IsOwnOrPlayerCollider(collider, npc, player))
                {
                    blockers++;
                    break;
                }
            }

            var rotation = pose.Rotation;
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            var targets = new[]
            {
                cameraPosition,
                cameraPosition + right * 2.4f,
                cameraPosition - right * 2.4f,
                cameraPosition + up * 1.6f,
                cameraPosition - up * 1.6f,
                cameraPosition + right * 2.4f + up * 1.6f,
                cameraPosition + right * 2.4f - up * 1.6f,
                cameraPosition - right * 2.4f + up * 1.6f,
                cameraPosition - right * 2.4f - up * 1.6f
            };
            for (var targetIndex = 0; targetIndex < targets.Length; targetIndex++)
            {
                var delta = targets[targetIndex] - pivot;
                var rayDistance = delta.magnitude;
                if (rayDistance <= 0.01f)
                {
                    continue;
                }

                var hits = Physics.RaycastAll(pivot, delta / rayDistance, rayDistance, ~0, QueryTriggerInteraction.Ignore);
                for (var hitIndex = 0; hitIndex < hits.Length; hitIndex++)
                {
                    var collider = hits[hitIndex].collider;
                    if (collider == null || collider.isTrigger || IsOwnOrPlayerCollider(collider, npc, player))
                    {
                        continue;
                    }

                    if (hits[hitIndex].distance < rayDistance - 0.35f)
                    {
                        blockers++;
                        break;
                    }
                }
            }

            return blockers;
        }

        private static bool IsOwnOrPlayerCollider(Collider collider, Transform npc, Transform player)
        {
            if (collider.transform == npc || collider.transform.IsChildOf(npc))
            {
                return true;
            }

            return collider.transform == player || collider.transform.IsChildOf(player);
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

        private static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            var delta = right - left;
            delta.y = 0f;
            return delta.magnitude;
        }

        private static string PrepareFramesDirectory(string name)
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var directory = Path.Combine(root, EvidenceRelativeDirectory, name);
            if (Directory.Exists(directory))
            {
                foreach (var file in Directory.GetFiles(directory, "*.png"))
                {
                    File.Delete(file);
                }
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        private static IEnumerator LoadVillage()
        {
            var loaded = SceneManager.GetSceneByPath(VillageScenePath);
            if (loaded.IsValid() && loaded.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("NpcDefectVisualCaptureHost");
                }

                yield return SceneManager.UnloadSceneAsync(loaded);
            }

            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            yield return null;
            yield return null;
        }

        private static CaptureContext ResolveContext()
        {
            var root = SceneManager.GetSceneByPath(VillageScenePath).GetRootGameObjects()
                .Single(sceneRoot => sceneRoot.name == "Village").transform;
            var cameraSystem = root.Find("Camera").GetComponent<CameraSystemController>();
            var player = root.Find("Player");
            var coordinator = root.GetComponentInChildren<NpcSimulationCoordinator>(true);
            var runtime = coordinator == null ? null : coordinator.PrimaryNavigationRuntime;
            Assert.That(cameraSystem, Is.Not.Null);
            Assert.That(player, Is.Not.Null);
            Assert.That(coordinator, Is.Not.Null);
            Assert.That(runtime, Is.Not.Null);
            Assert.That(cameraSystem.IsInitialized, Is.True, cameraSystem.InitializationError);
            Assert.That(coordinator.IsBound, Is.True, coordinator.InitializationError);
            Assert.That(runtime.IsBound, Is.True, runtime.InitializationError);
            return new CaptureContext(root, cameraSystem, player, player.GetComponent<PlayerController>(), coordinator, runtime);
        }

        private sealed class CaptureContext
        {
            public CaptureContext(Transform root, CameraSystemController cameraSystem, Transform playerTransform,
                PlayerController playerController, NpcSimulationCoordinator coordinator, NpcNavigationRuntime runtime)
            {
                Root = root;
                CameraSystem = cameraSystem;
                PlayerTransform = playerTransform;
                PlayerController = playerController;
                Coordinator = coordinator;
                Runtime = runtime;
            }

            public Transform Root { get; }
            public CameraSystemController CameraSystem { get; }
            public CameraRigController CameraRig => CameraSystem.Rig;
            public Camera Camera => CameraSystem.Rig.TargetCamera;
            public Transform PlayerTransform { get; }
            public PlayerController PlayerController { get; }
            public NpcSimulationCoordinator Coordinator { get; }
            public NpcNavigationRuntime Runtime { get; }
            public WorldBootstrap WorldRuntime => Root.Find("WorldRuntime").GetComponent<WorldBootstrap>();
            public WorldRuntimeSession Session => WorldRuntime.Session;
            public Animator Animator => Runtime.Agent.GetComponentInChildren<Animator>(true);
            public NpcAnimationDriver AnimationDriver => Runtime.Agent.AnimationDriver;
        }
    }
}
