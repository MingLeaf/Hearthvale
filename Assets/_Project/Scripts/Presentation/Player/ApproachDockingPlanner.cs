using System;
using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.Presentation.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Presentation.Player
{
    public enum ApproachPlanFailure
    {
        None = 0,
        NavMeshUnavailable = 1,
        NoDockingPoint = 2,
        PathIncomplete = 3
    }

    public readonly struct ApproachPlanResult
    {
        public ApproachPlanResult(ApproachPlanFailure failure, Vector3[] corners, Vector3 dockingPoint, int sampledCandidates, int rejectedByStanding, int rejectedByPath)
        {
            Failure = failure;
            Corners = corners ?? Array.Empty<Vector3>();
            DockingPoint = dockingPoint;
            SampledCandidates = sampledCandidates;
            RejectedByStanding = rejectedByStanding;
            RejectedByPath = rejectedByPath;
        }

        public bool Succeeded => Failure == ApproachPlanFailure.None && Corners.Length > 0;
        public ApproachPlanFailure Failure { get; }
        public Vector3[] Corners { get; }
        public Vector3 DockingPoint { get; }
        public int SampledCandidates { get; }
        public int RejectedByStanding { get; }
        public int RejectedByPath { get; }
    }

    public sealed class ApproachDockingPlanner
    {
        public delegate bool SamplePositionDelegate(Vector3 position, out Vector3 sampled, float maxDistance, int areaMask);
        public delegate bool CalculatePathDelegate(Vector3 from, Vector3 to, int areaMask, out Vector3[] corners, out NavMeshPathStatus status);
        public delegate bool EvaluateStandingDelegate(Vector3 position, NpcNavigationConfig config, out Vector3 standingNavMeshPosition);
        public delegate bool CheckSegmentDelegate(Vector3 from, Vector3 to, out bool passed);

        private readonly NpcNavigationConfig _config;
        private readonly SamplePositionDelegate _samplePosition;
        private readonly CalculatePathDelegate _calculatePath;
        private readonly EvaluateStandingDelegate _evaluateStanding;
        private readonly CheckSegmentDelegate _checkSegment;
        private readonly NavMeshPath _scratchPath = new NavMeshPath();
        private readonly List<Vector3> _scratchCorners = new List<Vector3>(16);

        public ApproachDockingPlanner(
            NpcNavigationConfig config,
            SamplePositionDelegate samplePosition = null,
            CalculatePathDelegate calculatePath = null,
            EvaluateStandingDelegate evaluateStanding = null,
            CheckSegmentDelegate checkSegment = null)
        {
            _config = config;
            _samplePosition = samplePosition ?? DefaultSamplePosition;
            _calculatePath = calculatePath ?? DefaultCalculatePath;
            _evaluateStanding = evaluateStanding ?? DefaultEvaluateStanding;
            _checkSegment = checkSegment ?? DefaultCheckSegment;
        }

        public int PlanCallCount { get; private set; }

        public ApproachPlanResult TryPlan(Vector3 playerFeet, Vector3 npcPosition, DialogueApproachSettings settings)
        {
            PlanCallCount++;
            if (_config == null || settings == null || !DialogueApproachStateMachine.TryValidateSettings(settings, out _))
            {
                return new ApproachPlanResult(ApproachPlanFailure.NavMeshUnavailable, null, Vector3.zero, 0, 0, 0);
            }

            var candidates = ApproachDockingMath.BuildRingCandidates(
                npcPosition,
                playerFeet,
                settings.DockingRingRadiusMeters,
                settings.DockingCandidateCount);
            var sampled = 0;
            var rejectedStanding = 0;
            var rejectedPath = 0;

            for (var index = 0; index < candidates.Length; index++)
            {
                var candidate = candidates[index];
                if (!_samplePosition(candidate, out var sampledPoint, _config.NavMeshSampleDistance, NpcSimulationPolicy.WalkableAreaMask))
                {
                    continue;
                }

                sampled++;
                if (!ApproachDockingMath.IsWithinTalkDistance(sampledPoint, npcPosition, settings.TalkDistanceMeters))
                {
                    rejectedStanding++;
                    continue;
                }

                if (!_evaluateStanding(sampledPoint, _config, out var standingPoint))
                {
                    rejectedStanding++;
                    continue;
                }

                if (!_calculatePath(playerFeet, standingPoint, NpcSimulationPolicy.WalkableAreaMask, out var corners, out var status) ||
                    status != NavMeshPathStatus.PathComplete ||
                    corners == null ||
                    corners.Length < 2)
                {
                    rejectedPath++;
                    continue;
                }

                var segmentsValid = true;
                for (var segmentIndex = 0; segmentIndex < corners.Length - 1; segmentIndex++)
                {
                    if (!_checkSegment(corners[segmentIndex], corners[segmentIndex + 1], out var segmentOk) || !segmentOk)
                    {
                        segmentsValid = false;
                        break;
                    }
                }

                if (!segmentsValid)
                {
                    rejectedPath++;
                    continue;
                }

                var trimmed = new Vector3[corners.Length - 1];
                Array.Copy(corners, 1, trimmed, 0, trimmed.Length);
                return new ApproachPlanResult(ApproachPlanFailure.None, trimmed, standingPoint, sampled, rejectedStanding, rejectedPath);
            }

            var failure = sampled == 0
                ? ApproachPlanFailure.NavMeshUnavailable
                : rejectedPath > 0 && rejectedStanding == 0
                    ? ApproachPlanFailure.PathIncomplete
                    : ApproachPlanFailure.NoDockingPoint;
            return new ApproachPlanResult(failure, null, Vector3.zero, sampled, rejectedStanding, rejectedPath);
        }

        private static bool DefaultSamplePosition(Vector3 position, out Vector3 sampled, float maxDistance, int areaMask)
        {
            if (NavMesh.SamplePosition(position, out var hit, maxDistance, areaMask))
            {
                sampled = hit.position;
                return true;
            }

            sampled = default;
            return false;
        }

        private bool DefaultCalculatePath(Vector3 from, Vector3 to, int areaMask, out Vector3[] corners, out NavMeshPathStatus status)
        {
            _scratchPath.ClearCorners();
            var ok = NavMesh.CalculatePath(from, to, areaMask, _scratchPath);
            status = _scratchPath.status;
            _scratchCorners.Clear();
            if (ok && _scratchPath.corners != null)
            {
                _scratchCorners.AddRange(_scratchPath.corners);
            }

            corners = _scratchCorners.ToArray();
            return ok;
        }

        private static bool DefaultEvaluateStanding(Vector3 position, NpcNavigationConfig config, out Vector3 standingNavMeshPosition)
        {
            var validator = new NpcNavigationSpaceValidator();
            if (validator.TryEvaluateStanding(position, config, out var result) && result.IsValid)
            {
                standingNavMeshPosition = result.NavMeshPosition;
                return true;
            }

            standingNavMeshPosition = default;
            return false;
        }

        private static bool DefaultCheckSegment(Vector3 from, Vector3 to, out bool passed)
        {
            var validator = new NpcNavigationSpaceValidator();
            passed = validator.TryCheckSegment(from, to, out _);
            return passed;
        }
    }
}
