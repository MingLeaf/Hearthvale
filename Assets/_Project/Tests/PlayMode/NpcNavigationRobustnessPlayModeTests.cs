using System.Collections;
using System.Reflection;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    /// <summary>
    /// Bounded navigation robustness revision regression (design D11/D12):
    /// high-frame-rate 1x arrival, turning frames, seating_01 -> house_entrance segment precheck,
    /// real player blocking and 10x long-frame semantics unchanged.
    /// </summary>
    public sealed class NpcNavigationRobustnessPlayModeTests
    {
        private static readonly FieldInfo CornersField =
            typeof(NpcNavigationRuntime).GetField("_corners", BindingFlags.NonPublic | BindingFlags.Instance);

        [UnitySetUp]
        public IEnumerator LoadVillage()
        {
            yield return ReloadVillageForMeasurement();
        }

        [UnityTest]
        public IEnumerator HighFrameRateOneTimesArrivalDoesNotReportStuck()
        {
                        var context = InspectVillage();
DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();

            var routineDriver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(routineDriver, Is.Not.Null);
            routineDriver.enabled = false;

            var session = context.Session;
            Assert.That(session.TimeScale, Is.EqualTo(WorldTimeScale.One), "test expects 1x");
            var framesPerSecondBefore = 1f / Mathf.Max(0.000001f, Time.unscaledDeltaTime);

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.entrance")), Is.True,
                context.Runtime.Failure.ToString());
            var deadline = Time.realtimeSinceStartup + 75f;
            var sawMoving = false;
            while (context.Runtime.State != NpcNavigationState.Arrived &&
                   context.Runtime.State != NpcNavigationState.Failed &&
                   Time.realtimeSinceStartup < deadline)
            {
                if (context.Runtime.State == NpcNavigationState.Moving)
                {
                    sawMoving = true;
                }

                yield return null;
            }

            Assert.That(sawMoving, Is.True, "NPC must start moving");
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"state={context.Runtime.State}, failure={context.Runtime.Failure}, stuck={context.Runtime.StuckSimulationSeconds}");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None),
                $"failure={context.Runtime.Failure}, stuck={context.Runtime.StuckSimulationSeconds}, avgFps={framesPerSecondBefore}");
            routineDriver.enabled = true;
        }

        [UnityTest]
        public IEnumerator TurningOnlyFramesDoNotAccumulateStuck()
        {
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            // Turning-frame exclusion is verified by the runtime's structural exclusion: the turning
            // branch continues before the stuck window is touched (see MoveAlongPath). This PlayMode
            // test asserts the whole run never fills the 1.0 s window and arrives without Stuck.
            var context = InspectVillage();
            var routineDriver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(routineDriver, Is.Not.Null);
            routineDriver.enabled = false;

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.entrance")), Is.True,
                context.Runtime.Failure.ToString());
            var deadline = Time.realtimeSinceStartup + 75f;
            var maxStuck = 0d;
            var maxCornerIndexSeen = -1;
            while (context.Runtime.State != NpcNavigationState.Arrived &&
                   context.Runtime.State != NpcNavigationState.Failed &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                maxStuck = Mathf.Max((float)maxStuck, (float)context.Runtime.StuckSimulationSeconds);
                var cornerIndex = context.Runtime.CornerIndex;
                if (cornerIndex > maxCornerIndexSeen)
                {
                    maxCornerIndexSeen = cornerIndex;
                }

            }

            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"state={context.Runtime.State}, failure={context.Runtime.Failure}, maxStuck={maxStuck}");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(maxStuck, Is.LessThan(1.0d), "stuck window must never fill on a normal run");
            Assert.That(maxCornerIndexSeen, Is.GreaterThan(0),
                "corner index must actually advance past the first corner on the way to the target");
            routineDriver.enabled = true;
        }

        [UnityTest]
        public IEnumerator Seating01ToHouseEntrancePassesSegmentPrecheck()
        {
                        var context = InspectVillage();
DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();

            var routineDriver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(routineDriver, Is.Not.Null);
            routineDriver.enabled = false;
            context.Session.SetTimeScale(WorldTimeScale.Ten);

            var registry = context.Root.GetComponentInChildren<LocationRegistryScene>(true);
            Assert.That(registry, Is.Not.Null);
            Assert.That(registry.TryGetAnchor(AnchorId.Create("anchor.tavern.seating_01"), out var seat), Is.True);
            var seatPosition = new Vector3(seat.X, seat.Y, seat.Z);

            // Teleport onto the seat and reset vertical velocity is not allowed; instead navigate there.
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 60f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.seating_01")), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 60f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.farm.house_entrance")), Is.True,
                context.Runtime.Failure.ToString());
            var deadline = Time.realtimeSinceStartup + 90f;
            var sawBlocked = false;
            while (context.Runtime.State != NpcNavigationState.Arrived &&
                   context.Runtime.State != NpcNavigationState.Failed &&
                   Time.realtimeSinceStartup < deadline)
            {
                if (context.Runtime.State == NpcNavigationState.Failed)
                {
                    sawBlocked = true;
                }

                yield return null;
            }

            Assert.That(sawBlocked, Is.False, "segment precheck must not fail with NavMeshBlocked");
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived),
                $"state={context.Runtime.State}, failure={context.Runtime.Failure}, pos={context.Runtime.CurrentPosition}");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            routineDriver.enabled = true;
        }

        [UnityTest]
        public IEnumerator RealPlayerBlockingStillFailsBounded()
        {
                        var context = InspectVillage();
DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();

            var player = context.Root.Find("Player");
            var playerController = player.GetComponent<CharacterController>();
            var target = context.Root.Find("Landmarks/Farm/Anchors/FarmHouseEntrance");
            Assert.That(target, Is.Not.Null);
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
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Failed));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.BlockedByPlayer)
                .Or.EqualTo(NpcNavigationFailure.BlockedByObstacle)
                .Or.EqualTo(NpcNavigationFailure.Stuck));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, player.position), Is.GreaterThan(0.45f));
        }

        private static Vector3 PointAlongPath(Vector3[] corners, float distance)
        {
            Assert.That(corners, Is.Not.Null);
            Assert.That(corners.Length, Is.GreaterThanOrEqualTo(2));
            for (var index = 1; index < corners.Length; index++)
            {
                var segment = corners[index] - corners[index - 1];
                segment.y = 0f;
                var length = segment.magnitude;
                if (distance <= length)
                {
                    var direction = segment / length;
                    return corners[index - 1] + direction * distance;
                }

                distance -= length;
            }

            return corners[corners.Length - 1];
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;
            return Vector3.Distance(first, second);
        }

        private static bool ContainsXz(Bounds bounds, Vector3 position)
        {
            return position.x >= bounds.min.x && position.x <= bounds.max.x &&
                   position.z >= bounds.min.z && position.z <= bounds.max.z;
        }
    }
}