using System;
using System.Collections.Generic;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Tests.EditMode
{
    public sealed class ApproachDockingMathTests
    {
        [Test]
        public void PlanarDistanceIgnoresVerticalDifference()
        {
            Assert.That(ApproachDockingMath.PlanarDistance(new Vector3(0f, 0f, 0f), new Vector3(3f, 100f, 4f)), Is.EqualTo(5f).Within(0.0001f));
            Assert.That(ApproachDockingMath.IsWithinTalkDistance(new Vector3(0f, 0f, 0f), new Vector3(2.49f, 50f, 0f), 2.5f), Is.True);
            Assert.That(ApproachDockingMath.IsWithinTalkDistance(new Vector3(0f, 0f, 0f), new Vector3(2.51f, 0f, 0f), 2.5f), Is.False);
        }

        [Test]
        public void RingCandidatesAreEightEvenlySpacedPointsInsideTalkDistance()
        {
            var npc = new Vector3(5f, 1f, 5f);
            var player = new Vector3(0f, 0f, 5f);
            var candidates = ApproachDockingMath.BuildRingCandidates(npc, player);
            Assert.That(candidates.Length, Is.EqualTo(8));
            foreach (var candidate in candidates)
            {
                var distance = ApproachDockingMath.PlanarDistance(candidate, npc);
                Assert.That(distance, Is.EqualTo(1.75f).Within(0.001f));
                Assert.That(distance, Is.LessThan(2.5f));
                Assert.That(candidate.y, Is.EqualTo(npc.y));
            }
        }

        [Test]
        public void RingCandidatesAreSortedNearestFirstAndDeterministic()
        {
            var npc = new Vector3(5f, 0f, 5f);
            var player = new Vector3(0f, 0f, 5f);
            var first = ApproachDockingMath.BuildRingCandidates(npc, player);
            var second = ApproachDockingMath.BuildRingCandidates(npc, player);

            var previous = float.NegativeInfinity;
            for (var i = 0; i < first.Length; i++)
            {
                var distance = ApproachDockingMath.PlanarDistance(player, first[i]);
                Assert.That(distance, Is.GreaterThanOrEqualTo(previous - 0.0001f), "index " + i);
                previous = distance;
                Assert.That(first[i], Is.EqualTo(second[i]), "deterministic " + i);
            }

            // The nearest ring point from the player side must be the one on the player's side (x smaller).
            Assert.That(first[0].x, Is.LessThan(npc.x));
            Assert.That(first[0].x, Is.EqualTo(3.25f).Within(0.001f));
        }

        [Test]
        public void CornerIndexAdvancesWithinToleranceButNotPastLast()
        {
            var corners = new[] { new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f) };
            Assert.That(ApproachDockingMath.AdvanceCornerIndex(new Vector3(0.2f, 0f, 0f), corners, 0, 0.15f), Is.EqualTo(0));
            Assert.That(ApproachDockingMath.AdvanceCornerIndex(new Vector3(0.1f, 0f, 0f), corners, 0, 0.15f), Is.EqualTo(1));
            Assert.That(ApproachDockingMath.AdvanceCornerIndex(new Vector3(4.9f, 0f, 0f), corners, 1, 0.15f), Is.EqualTo(2));
            Assert.That(ApproachDockingMath.AdvanceCornerIndex(new Vector3(9.95f, 0f, 0f), corners, 2, 0.15f), Is.EqualTo(2));
            Assert.That(ApproachDockingMath.AdvanceCornerIndex(new Vector3(10f, 0f, 0f), corners, 2, 0.15f), Is.EqualTo(2));
        }

        [Test]
        public void ProgressRatioUsesTargetSpeedAndWindowSeconds()
        {
            Assert.That(ApproachDockingMath.ProgressRatio(0.48f, 4.8f, 1f), Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(ApproachDockingMath.ProgressRatio(0f, 4.8f, 1f), Is.EqualTo(0f));
            Assert.That(ApproachDockingMath.ProgressRatio(-1f, 4.8f, 1f), Is.EqualTo(0f));
            Assert.That(ApproachDockingMath.ProgressRatio(float.NaN, 4.8f, 1f), Is.EqualTo(0f));
        }

        private static ApproachDockingPlanner CreatePlanner(
            NpcNavigationConfig config,
            Func<Vector3, Vector3?> sample,
            Func<Vector3, Vector3?> standing,
            Func<Vector3, Vector3[]> path,
            NavMeshPathStatus status = NavMeshPathStatus.PathComplete,
            Func<Vector3, Vector3, bool> segment = null)
        {
            return new ApproachDockingPlanner(
                config,
                (Vector3 position, out Vector3 sampled, float maxDistance, int areaMask) =>
                {
                    var result = sample(position);
                    sampled = result ?? default;
                    return result.HasValue;
                },
                (Vector3 from, Vector3 to, int areaMask, out Vector3[] corners, out NavMeshPathStatus pathStatus) =>
                {
                    corners = path(to);
                    pathStatus = status;
                    return corners != null;
                },
                (Vector3 position, NpcNavigationConfig cfg, out Vector3 standingPoint) =>
                {
                    var result = standing(position);
                    standingPoint = result ?? default;
                    return result.HasValue;
                },
                (Vector3 from, Vector3 to, out bool passed) =>
                {
                    passed = segment == null || segment(from, to);
                    return passed;
                });
        }

        private static NpcNavigationConfig CreateConfig()
        {
            return ScriptableObject.CreateInstance<NpcNavigationConfig>();
        }

        [Test]
        public void PlannerRejectsWhenEverySampleFailsAsNavMeshUnavailable()
        {
            var config = CreateConfig();
            try
            {
                var planner = CreatePlanner(config, _ => null, _ => null, _ => null);
                var result = planner.TryPlan(Vector3.zero, new Vector3(10f, 0f, 0f), new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.Failure, Is.EqualTo(ApproachPlanFailure.NavMeshUnavailable));
                Assert.That(planner.PlanCallCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void PlannerSkipsCandidatesWhoseSampledPointIsOutsideTalkDistance()
        {
            var config = CreateConfig();
            try
            {
                var npc = new Vector3(10f, 0f, 0f);
                // sample returns a point 5 m from NPC for every candidate -> all rejected by distance
                var planner = CreatePlanner(config, _ => new Vector3(5f, 0f, 0f), p => p, _ => new[] { Vector3.zero, new Vector3(1f, 0f, 0f) });
                var result = planner.TryPlan(Vector3.zero, npc, new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.SampledCandidates, Is.EqualTo(8));
                Assert.That(result.RejectedByStanding, Is.EqualTo(8));
                Assert.That(result.Failure, Is.EqualTo(ApproachPlanFailure.NoDockingPoint));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void PlannerRejectsUnsuitableStanding()
        {
            var config = CreateConfig();
            try
            {
                var npc = new Vector3(10f, 0f, 0f);
                var planner = CreatePlanner(config, _ => new Vector3(8.25f, 0f, 0f), _ => null, _ => new[] { Vector3.zero, new Vector3(8f, 0f, 0f) });
                var result = planner.TryPlan(Vector3.zero, npc, new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.RejectedByStanding, Is.EqualTo(8));
                Assert.That(result.Failure, Is.EqualTo(ApproachPlanFailure.NoDockingPoint));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void PlannerRejectsIncompleteOrMissingPaths()
        {
            var config = CreateConfig();
            try
            {
                var npc = new Vector3(10f, 0f, 0f);
                var planner = CreatePlanner(
                    config,
                    _ => new Vector3(8.25f, 0f, 0f),
                    p => p,
                    _ => new[] { Vector3.zero, new Vector3(8f, 0f, 0f) },
                    NavMeshPathStatus.PathPartial);
                var result = planner.TryPlan(Vector3.zero, npc, new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.RejectedByPath, Is.EqualTo(8));
                Assert.That(result.Failure, Is.EqualTo(ApproachPlanFailure.PathIncomplete));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void PlannerRejectsPathsWithTooFewCorners()
        {
            var config = CreateConfig();
            try
            {
                var planner = CreatePlanner(config, _ => new Vector3(8.25f, 0f, 0f), p => p, _ => new[] { Vector3.zero });
                var result = planner.TryPlan(Vector3.zero, new Vector3(10f, 0f, 0f), new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.RejectedByPath, Is.EqualTo(8));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void PlannerRejectsSegmentValidationFailure()
        {
            var config = CreateConfig();
            try
            {
                var planner = CreatePlanner(
                    config,
                    _ => new Vector3(8.25f, 0f, 0f),
                    p => p,
                    _ => new[] { Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(8f, 0f, 0f) },
                    NavMeshPathStatus.PathComplete,
                    (from, to) => from.x < 1f);
                var result = planner.TryPlan(Vector3.zero, new Vector3(10f, 0f, 0f), new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.RejectedByPath, Is.EqualTo(8));
                Assert.That(result.Failure, Is.EqualTo(ApproachPlanFailure.PathIncomplete));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void PlannerPicksFirstFullyValidCandidateAndTrimsStartCorner()
        {
            var config = CreateConfig();
            try
            {
                var calls = new List<Vector3>();
                var planner = CreatePlanner(
                    config,
                    p => { calls.Add(p); return new Vector3(8.25f, 0f, 0f); },
                    p => p,
                    _ => new[] { new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(8f, 0f, 0f) });
                var result = planner.TryPlan(Vector3.zero, new Vector3(10f, 0f, 0f), new DialogueApproachSettings());
                Assert.That(result.Succeeded, Is.True);
                Assert.That(result.Failure, Is.EqualTo(ApproachPlanFailure.None));
                Assert.That(result.Corners, Is.EqualTo(new[] { new Vector3(4f, 0f, 0f), new Vector3(8f, 0f, 0f) }));
                Assert.That(result.DockingPoint, Is.EqualTo(new Vector3(8.25f, 0f, 0f)));
                Assert.That(calls.Count, Is.EqualTo(1), "first valid candidate must stop the search");
                Assert.That(planner.PlanCallCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
        [Test]
        public void ProjectPointOnSegmentClampsToSegment()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(10f, 0f, 0f);
            Assert.That(ApproachDockingMath.ProjectPointOnSegment(new Vector3(3f, 5f, 1f), a, b), Is.EqualTo(new Vector3(3f, 0f, 0f)));
            Assert.That(ApproachDockingMath.ProjectPointOnSegment(new Vector3(-4f, 0f, 0f), a, b), Is.EqualTo(new Vector3(0f, 0f, 0f)));
            Assert.That(ApproachDockingMath.ProjectPointOnSegment(new Vector3(14f, 0f, 0f), a, b), Is.EqualTo(new Vector3(10f, 0f, 0f)));
        }

        [Test]
        public void HasPassedCornerDetectsOvershootOnlyAfterCrossingPlane()
        {
            var reference = new Vector3(0f, 0f, 0f);
            var corner = new Vector3(5f, 0f, 0f);
            Assert.That(ApproachDockingMath.HasPassedCorner(new Vector3(4f, 0f, 0f), reference, corner), Is.False, "before the corner");
            Assert.That(ApproachDockingMath.HasPassedCorner(new Vector3(5.2f, 0f, 0.1f), reference, corner), Is.True, "past the corner");
            Assert.That(ApproachDockingMath.HasPassedCorner(new Vector3(5.0f, 0f, 0f), reference, corner), Is.False, "exactly at the corner plane is not past");
        }

    }
}
