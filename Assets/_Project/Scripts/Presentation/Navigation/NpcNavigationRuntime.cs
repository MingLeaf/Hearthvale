using System;
using Hearthvale.Agents;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Presentation.Navigation
{
    [DisallowMultipleComponent]
    public sealed class NpcNavigationRuntime : MonoBehaviour
    {
        [SerializeField] private NpcNavigationConfig config;
        [SerializeField] private LocationRegistryScene registryScene;
        [SerializeField] private VillageNavMeshLoader navMeshLoader;
        [SerializeField] private WorldBootstrap worldRuntime;
        [SerializeField] private NpcMotor motor;
        [SerializeField] private NpcAnimationDriver animationDriver;

        private NavMeshPath _path;
        private readonly NpcNavigationSpaceValidator _spaceValidator = new NpcNavigationSpaceValidator();
        private NpcRuntimeAgent _agent;
        private NpcNavigationStateMachine _stateMachine;
        private Vector3[] _corners = Array.Empty<Vector3>();
        private Vector3 _targetNavPoint;
        private float _targetYawDegrees;
        private int _cornerIndex = -1;
        private bool _hasPath;
        private bool _currentSegmentRayChecked;
        private bool _configured;
        private bool _bound;
        private double _stuckSimulationSeconds;
        private NpcSimulationPolicy.StuckWindow _stuckWindow;
        private int _lastNpcDetourBlockerInstanceId;
        private string _initializationError;

        public bool IsConfigured => _configured;
        public bool IsBound => _bound;
        public string InitializationError => _initializationError;
        public NpcNavigationConfig Config => config;
        public NpcNavigationState State => _stateMachine?.State ?? NpcNavigationState.Idle;
        public NpcNavigationFailure Failure => _stateMachine?.Failure ?? NpcNavigationFailure.None;
        public AnchorId? TargetAnchorId => _stateMachine?.TargetAnchorId;
        public LocationId? TargetLocationId => _stateMachine?.TargetLocationId;
        public long Revision => _stateMachine?.Revision ?? 0;
        public int AutomaticReplansRemaining => _stateMachine?.AutomaticReplansRemaining ?? 0;
        public int NpcDetoursRemaining => _stateMachine?.NpcDetoursRemaining ?? 0;
        public int CornerIndex => _cornerIndex;
        public int CornerCount => _corners.Length;
        public bool HasPath => _hasPath;
        public double StuckSimulationSeconds => _stuckWindow.SimulationSeconds;
        public Vector3 CurrentPosition => transform.position;
        public NpcRuntimeAgent Agent => _agent;

        public bool TryBind(
            NpcRuntimeAgent agent,
            NpcDefinition definition,
            NpcNavigationConfig navigationConfig,
            LocationRegistryScene sceneRegistry,
            VillageNavMeshLoader loader,
            WorldBootstrap bootstrap,
            out string error)
        {
            _path ??= new NavMeshPath();

            if (agent == null || definition == null)
            {
                return FailBind("NpcRuntimeAgent and NpcDefinition are required.", out error);
            }

            if (navigationConfig == null)
            {
                return FailBind("NpcNavigationConfig reference is missing.", out error);
            }

            if (!navigationConfig.TryValidate(out var configError))
            {
                return FailBind(configError, out error);
            }

            if (sceneRegistry == null || !sceneRegistry.IsInitialized)
            {
                return FailBind("LocationRegistryScene is missing or not initialized.", out error);
            }

            if (loader == null || !loader.IsLoaded)
            {
                return FailBind(loader?.InitializationError ?? "VillageNavMeshLoader is unavailable.", out error);
            }

            if (bootstrap == null || !bootstrap.IsInitialized || bootstrap.Session == null)
            {
                return FailBind("WorldRuntimeSession is not initialized.", out error);
            }

            if (agent.Motor == null || agent.AnimationDriver == null || agent.Controller == null)
            {
                return FailBind("NpcRuntimeAgent has missing CharacterController, NpcMotor, or NpcAnimationDriver references.", out error);
            }

            if (!_configured)
            {
                if (!agent.Motor.TryConfigure(agent.Controller, navigationConfig, out var motorError))
                {
                    return FailBind(motorError, out error);
                }

                if (!agent.AnimationDriver.TryInitialize(out var animationError))
                {
                    return FailBind(animationError, out error);
                }

                _agent = agent;
                motor = agent.Motor;
                animationDriver = agent.AnimationDriver;
                _stateMachine = new NpcNavigationStateMachine(
                    definition.Id, navigationConfig.MaxAutomaticReplansPerCommand);
                _configured = true;
            }
            else if (!_stateMachine.NpcId.Equals(definition.Id))
            {
                return FailBind($"Navigation runtime is already bound to '{_stateMachine.NpcId}', not '{definition.Id}'.", out error);
            }

            _agent = agent;
            config = navigationConfig;
            registryScene = sceneRegistry;
            navMeshLoader = loader;
            worldRuntime = bootstrap;
            motor = agent.Motor;
            animationDriver = agent.AnimationDriver;

            if (!agent.HasEverPlacedAtInitialAnchor)
            {
                if (!TryGetAnchor(definition.InitialAnchorId, out var initialAnchor))
                {
                    return FailBind($"Initial anchor '{definition.InitialAnchorId}' is missing from LocationRegistry.", out error);
                }

                if (!TryEvaluateAnchor(initialAnchor, out var anchorCheck, out var anchorFailure))
                {
                    return FailBind($"Initial anchor '{definition.InitialAnchorId}' is not a legal standing target: {anchorFailure}.", out error);
                }

                var placedPosition = new Vector3(
                    anchorCheck.SupportPosition.x,
                    anchorCheck.SupportPosition.y + 0.04f,
                    anchorCheck.SupportPosition.z);
                motor.PlaceAtValidatedPosition(placedPosition, initialAnchor.YawDegrees);
                if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var placedCheck))
                {
                    return FailBind($"Initial placement at '{definition.InitialAnchorId}' failed standing validation: {placedCheck.Failure}.", out error);
                }

                agent.MarkPlacedAtInitialAnchor();
            }
            else if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var currentCheck))
            {
                return FailBind($"Current NPC position is not legal after rebind: {currentCheck.Failure}.", out error);
            }

            _stateMachine.ResetForRebind();
            ClearPath();
            _stuckSimulationSeconds = 0d;
            _stuckWindow.Reset();
            motor.StopHorizontalImmediately();
            animationDriver.StopImmediatelyForFailure();
            _bound = true;
            _initializationError = null;
            error = null;
            return true;
        }

        public bool TryMoveTo(AnchorId anchorId)
        {
            return TryMoveTo(anchorId, allowsSharedArrival: false);
        }

        public bool TryMoveTo(AnchorId anchorId, bool allowsSharedArrival)
        {
            return TryMoveTo(anchorId, allowsSharedArrival, allowsNpcDetour: false);
        }

        public bool TryMoveTo(AnchorId anchorId, bool allowsSharedArrival, bool allowsNpcDetour)
        {
            if (!TryEnsureContext(out _))
            {
                return false;
            }

            if (!TryGetAnchor(anchorId, out var anchor))
            {
                Fail(NpcNavigationFailure.MissingAnchor);
                return false;
            }

            if (!TryEvaluateAnchor(anchor, out var targetCheck, out var targetFailure))
            {
                Fail(targetFailure);
                return false;
            }

            if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var currentCheck))
            {
                Fail(MapStandingFailure(currentCheck.Failure, StandingContext.Origin));
                return false;
            }

            var horizontalToTarget = HorizontalDistance(currentCheck.NavMeshPosition, targetCheck.NavMeshPosition);
            var verticalToTarget = Mathf.Abs(currentCheck.SupportPosition.y - targetCheck.SupportPosition.y);
            var currentYaw = transform.eulerAngles.y;
            var alreadyAtTarget =
                horizontalToTarget <= config.ArrivalDistance &&
                verticalToTarget <= config.SupportHeightTolerance &&
                NpcHeading.IsWithinTolerance(currentYaw, anchor.YawDegrees, config.ArrivalFacingToleranceDegrees);

            if (!_stateMachine.TryBeginCommand(
                    anchor.Id,
                    anchor.LocationId,
                    alreadyAtTarget,
                    allowsSharedArrival,
                    allowsNpcDetour))
            {
                Fail(NpcNavigationFailure.MissingAnchor);
                return false;
            }

            ClearPath();
            _lastNpcDetourBlockerInstanceId = 0;
            _cornerIndex = -1;
            _stuckSimulationSeconds = 0d;
            _stuckWindow.Reset();
            motor.StopHorizontalImmediately();
            return true;
        }

        public bool TryCancel()
        {
            if (!_configured || !_stateMachine.TryCancel())
            {
                return false;
            }

            ClearPath();
            _lastNpcDetourBlockerInstanceId = 0;
            _stuckSimulationSeconds = 0d;
            _stuckWindow.Reset();
            motor.StopHorizontalImmediately();
            return true;
        }

        public bool TryRetry()
        {
            if (!_configured || !_stateMachine.TryRetry())
            {
                return false;
            }

            ClearPath();
            _lastNpcDetourBlockerInstanceId = 0;
            _stuckSimulationSeconds = 0d;
            _stuckWindow.Reset();
            motor.StopHorizontalImmediately();
            return true;
        }

        public bool TryIsContextHealthy(out NpcNavigationFailure failure)
        {
            if (!_configured || config == null || motor == null || animationDriver == null)
            {
                failure = NpcNavigationFailure.InvalidConfiguration;
                return false;
            }

            if (worldRuntime == null || !worldRuntime.IsInitialized || worldRuntime.Session == null)
            {
                failure = NpcNavigationFailure.WorldRuntimeUnavailable;
                return false;
            }

            if (registryScene == null || !registryScene.IsInitialized)
            {
                failure = NpcNavigationFailure.RegistryUnavailable;
                return false;
            }

            if (navMeshLoader == null || !navMeshLoader.isActiveAndEnabled || !navMeshLoader.IsLoaded)
            {
                failure = NpcNavigationFailure.NavMeshUnavailable;
                return false;
            }

            failure = NpcNavigationFailure.None;
            return true;
        }

        public void TickPaused()
        {
            if (!_configured || animationDriver == null)
            {
                return;
            }

            animationDriver.FreezeForPause();
        }

        public void HandleInvalidSimulation(NpcNavigationFailure failure)
        {
            if (!_configured)
            {
                return;
            }

            Fail(failure);
            animationDriver.StopImmediatelyForFailure();
        }

        public void HandleContextUnavailable(NpcNavigationFailure failure)
        {
            if (!_configured)
            {
                return;
            }

            Fail(failure);
            animationDriver.StopImmediatelyForFailure();
        }

        public void TickSimulation(double simulationDeltaSeconds, double unscaledFrameSeconds)
        {
            if (!_configured || !_bound)
            {
                return;
            }

            if (!TryIsContextHealthy(out var contextFailure))
            {
                HandleContextUnavailable(contextFailure);
                return;
            }

            if (!NpcSimulationPolicy.TryValidateSimulationDelta(simulationDeltaSeconds, out var deltaFailure))
            {
                HandleInvalidSimulation(deltaFailure);
                return;
            }

            if (simulationDeltaSeconds <= 0d)
            {
                motor.StopHorizontalImmediately();
                animationDriver.TickStopped(simulationDeltaSeconds, unscaledFrameSeconds);
                return;
            }

            if (_stateMachine.State == NpcNavigationState.PathPending)
            {
                if (!TryResolveCurrentPath(out var failure))
                {
                    FailAndStop(failure, simulationDeltaSeconds, unscaledFrameSeconds);
                    return;
                }
            }

            if (_stateMachine.State != NpcNavigationState.Moving)
            {
                motor.StopHorizontalImmediately();
                animationDriver.TickStopped(simulationDeltaSeconds, unscaledFrameSeconds);
                return;
            }

            var actualDistance = MoveAlongPath(simulationDeltaSeconds);
            if (_stateMachine.State == NpcNavigationState.Moving && actualDistance > 0.0001f)
            {
                var actualSpeed = actualDistance / (float)simulationDeltaSeconds;
                animationDriver.TickMoving(actualSpeed, simulationDeltaSeconds, unscaledFrameSeconds);
            }
            else
            {
                animationDriver.TickStopped(simulationDeltaSeconds, unscaledFrameSeconds);
            }
        }

        public void Shutdown()
        {
            if (_stateMachine != null)
            {
                _stateMachine.ResetForRebind();
            }

            ClearPath();
            _lastNpcDetourBlockerInstanceId = 0;
            _stuckSimulationSeconds = 0d;
            _stuckWindow.Reset();
            if (motor != null)
            {
                motor.StopHorizontalImmediately();
            }

            if (animationDriver != null)
            {
                animationDriver.StopImmediatelyForFailure();
            }

            _bound = false;
        }

        internal void TickSimulationForTesting(double simulationDeltaSeconds, double unscaledFrameSeconds)
        {
            TickSimulation(simulationDeltaSeconds, unscaledFrameSeconds);
        }

        private float MoveAlongPath(double simulationDeltaSeconds)
        {
            if (!_hasPath || _corners.Length == 0)
            {
                FailAndStop(NpcNavigationFailure.InvalidPath, simulationDeltaSeconds, 1d);
                return 0f;
            }

            var remainingTime = (float)simulationDeltaSeconds;
            var actualDistance = 0f;
            while (remainingTime > 0.000001f && _stateMachine.State == NpcNavigationState.Moving)
            {
                if (_cornerIndex >= _corners.Length)
                {
                    if (HorizontalDistance(transform.position, _targetNavPoint) > config.ArrivalDistance)
                    {
                        HandleTrajectoryIssue(NpcNavigationFailure.PathDeviation);
                        break;
                    }

                    var rotationStepTime = Mathf.Min(remainingTime, config.MaxSubstepSeconds);
                    var yaw = motor.RotateTowardsYaw(_targetYawDegrees, config.TurnSpeedDegrees * rotationStepTime);
                    remainingTime -= rotationStepTime;
                    if (NpcHeading.IsWithinTolerance(yaw, _targetYawDegrees, config.ArrivalFacingToleranceDegrees))
                    {
                        _stateMachine.TryMarkArrived();
                        ClearPath();
                        motor.StopHorizontalImmediately();
                        break;
                    }

                    continue;
                }

                var corner = _corners[_cornerIndex];
                var toCorner = corner - transform.position;
                toCorner.y = 0f;
                var distanceToCorner = toCorner.magnitude;
                if (distanceToCorner <= config.CornerSwitchTolerance)
                {
                    _cornerIndex++;
                    _currentSegmentRayChecked = false;
                    continue;
                }

                if (TryInsertNpcDetour(distanceToCorner))
                {
                    continue;
                }

                if (!_currentSegmentRayChecked && distanceToCorner > 0.20f)
                {
                    if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var segmentStart) ||
                        !NavMesh.SamplePosition(corner, out var cornerHit, config.NavMeshSampleDistance,
                            NpcSimulationPolicy.WalkableAreaMask))
                    {
                        HandleTrajectoryIssue(NpcNavigationFailure.PathDeviation);
                        break;
                    }

                    // D12: sample from the projection of the NPC's actual NavMesh position onto the
                    // current segment (c_{i-1} -> corner) so corner-switch tolerance (<=0.05 m) does
                    // not push a straight sample line outside the NavMesh edge; first segment keeps
                    // the original standing-position start.
                    var segmentFrom = segmentStart.NavMeshPosition;
                    if (_cornerIndex > 0)
                    {
                        segmentFrom = ProjectOnSegmentXz(
                            segmentStart.NavMeshPosition,
                            _corners[_cornerIndex - 1],
                            cornerHit.position);
                    }

                    if (!_spaceValidator.TryCheckSegment(segmentFrom, cornerHit.position, out var segmentFailure))
                    {
                        HandleTrajectoryIssue(segmentFailure == NpcNavigationFailure.None
                            ? NpcNavigationFailure.NavMeshBlocked
                            : segmentFailure);
                        break;
                    }

                    _currentSegmentRayChecked = true;
                }

                var stepTime = Mathf.Min(remainingTime, config.MaxSubstepSeconds);
                var requestedDistance = Mathf.Min(config.WalkSpeed * stepTime, distanceToCorner);
                if (requestedDistance <= 0.000001f)
                {
                    remainingTime -= stepTime;
                    continue;
                }

                var direction = toCorner / distanceToCorner;
                var desiredYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                var yawBeforeMove = motor.RotateTowardsYaw(desiredYaw, config.TurnSpeedDegrees * stepTime);
                if (!NpcHeading.IsWithinTolerance(yawBeforeMove, desiredYaw, config.ArrivalFacingToleranceDegrees))
                {
                    remainingTime -= stepTime;
                    continue;
                }

                
                var candidate = transform.position + direction * requestedDistance;
                if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var currentCheck))
                {
                    LogStandingIssue("current", currentCheck, _cornerIndex);
                    HandleTrajectoryIssue(MapStandingFailure(currentCheck.Failure, StandingContext.General));
                    break;
                }

                if (!_spaceValidator.TryEvaluateStanding(candidate, config, out var candidateCheck))
                {
                    LogStandingIssue("candidate", candidateCheck, _cornerIndex);
                    HandleTrajectoryIssue(MapStandingFailure(candidateCheck.Failure, StandingContext.General));
                    break;
                }


                var remainingBefore = GetRemainingPathDistance(transform.position, _cornerIndex);
                var actualDelta = motor.MoveSubstep(direction * requestedDistance, stepTime, out var collisionCollider);
                remainingTime -= stepTime;

                if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var actualCheck))
                {
                    LogStandingIssue("actual", actualCheck, _cornerIndex);
                    HandleTrajectoryIssue(MapStandingFailure(actualCheck.Failure, StandingContext.General));
                    break;
                }

                var remainingAfter = GetRemainingPathDistance(transform.position, _cornerIndex);
                var effectiveProgress = Mathf.Max(0f, remainingBefore - remainingAfter);
                actualDistance += actualDelta.magnitude;

                // D11: frame-rate-independent stuck evaluation. Accumulate the ratio of effective
                // progress to requested distance over a 1.0 simulated-second window; turning frames
                // and zero-request frames never reach this point (they continue above).
                _stuckWindow.Accumulate(stepTime, requestedDistance, effectiveProgress);
                if (_stuckWindow.IsFull)
                {
                    if (_stuckWindow.IsStuck())
                    {
                        HandleStuck(collisionCollider);
                        break;
                    }

                    _stuckWindow.Reset();
                }

                var nextToCorner = _corners[_cornerIndex] - transform.position;
                nextToCorner.y = 0f;
                if (nextToCorner.magnitude <= config.CornerSwitchTolerance)
                {
                    _cornerIndex++;
                    _currentSegmentRayChecked = false;
                }
            }

            return actualDistance;
        }

        private bool TryInsertNpcDetour(float distanceToCorner)
        {
            if (!_stateMachine.AllowsNpcDetour || _stateMachine.NpcDetoursRemaining <= 0 ||
                _cornerIndex < 0 || _cornerIndex >= _corners.Length)
            {
                return false;
            }

            if (_stateMachine.AllowsSharedArrival &&
                HorizontalDistance(transform.position, _targetNavPoint) <= NpcSimulationPolicy.SharedArrivalRadiusMeters)
            {
                return false;
            }

            var corner = _corners[_cornerIndex];
            var toCorner = corner - transform.position;
            toCorner.y = 0f;
            if (toCorner.magnitude <= 0.20f)
            {
                return false;
            }

            var direction = toCorner.normalized;
            if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var currentCheck))
            {
                return false;
            }

            NpcRuntimeAgent blocker = null;
            var blockerCenter = Vector3.zero;
            var nearestAlong = float.PositiveInfinity;
            var blockerClearance = 0f;
            var registry = NpcRuntimeAgent.Registry;
            for (var index = 0; index < registry.Count; index++)
            {
                var other = registry[index];
                if (other == null || ReferenceEquals(other, _agent) || !other.isActiveAndEnabled ||
                    other.Controller == null || !other.Controller.enabled ||
                    other.GetInstanceID() == _lastNpcDetourBlockerInstanceId)
                {
                    continue;
                }

                var center = other.Controller.bounds.center;
                center.y = transform.position.y;
                var toOther = center - transform.position;
                toOther.y = 0f;
                var along = Vector3.Dot(toOther, direction);
                var clearance = config.ControllerRadius + config.SkinWidth +
                                other.Controller.radius + other.Controller.skinWidth +
                                NpcSimulationPolicy.NpcDetourClearanceMarginMeters;
                if (along <= clearance || along >= distanceToCorner ||
                    along > NpcSimulationPolicy.NpcDetourLookaheadMeters)
                {
                    continue;
                }

                var projected = transform.position + direction * along;
                var lateral = HorizontalDistance(center, projected);
                if (lateral > clearance || along >= nearestAlong)
                {
                    continue;
                }

                blocker = other;
                blockerCenter = center;
                nearestAlong = along;
                blockerClearance = clearance;
            }

            if (blocker == null || distanceToCorner < nearestAlong + blockerClearance * 1.5f + 0.25f)
            {
                return false;
            }

            var sideA = new Vector3(-direction.z, 0f, direction.x);
            for (var sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                var side = sideIndex == 0 ? sideA : -sideA;
                var beforeWorld = blockerCenter - direction * blockerClearance + side * blockerClearance;
                var afterWorld = blockerCenter + direction * blockerClearance + side * blockerClearance;
                if (!TryResolveDetourPoint(beforeWorld, out var before) ||
                    !TryResolveDetourPoint(afterWorld, out var after))
                {
                    continue;
                }

                if (!_spaceValidator.TryCheckSegment(currentCheck.NavMeshPosition, before, out _) ||
                    !_spaceValidator.TryCheckSegment(before, after, out _) ||
                    !_spaceValidator.TryCheckSegment(after, corner, out _))
                {
                    continue;
                }

                if (!_stateMachine.TryConsumeNpcDetour())
                {
                    return false;
                }

                InsertDetourCorners(before, after);
                _lastNpcDetourBlockerInstanceId = blocker.GetInstanceID();
                _stuckWindow.Reset();
                Debug.Log($"[NpcNavigationRuntime] {_stateMachine.NpcId} detours around {blocker.NpcId} at {blockerCenter:F3} via {before:F3}/{after:F3}.");
                return true;
            }

            return false;
        }

        private bool TryResolveDetourPoint(Vector3 requested, out Vector3 point)
        {
            if (!_spaceValidator.TryEvaluateStanding(requested, config, out var check))
            {
                point = default;
                return false;
            }

            point = check.NavMeshPosition;
            return true;
        }

        private void InsertDetourCorners(Vector3 before, Vector3 after)
        {
            var old = _corners;
            var index = _cornerIndex;
            var expanded = new Vector3[old.Length + 2];
            Array.Copy(old, 0, expanded, 0, index);
            expanded[index] = before;
            expanded[index + 1] = after;
            Array.Copy(old, index, expanded, index + 2, old.Length - index);
            _corners = expanded;
            _currentSegmentRayChecked = false;
        }

        internal bool CanReach(AnchorId anchorId)
        {
            return TryIsContextHealthy(out _) &&
                   TryCalculateCompletePath(anchorId, new NavMeshPath(), out _, out _, out _);
        }

        private bool TryResolveCurrentPath(out NpcNavigationFailure failure)
        {
            if (!TryCalculateCompletePath(_stateMachine.TargetAnchorId, _path, out var anchor, out var corners, out failure))
                return false;

            _corners = corners;
            _targetNavPoint = corners[corners.Length - 1];
            _targetYawDegrees = anchor.YawDegrees;
            _cornerIndex = corners.Length > 1 ? 1 : 0;
            while (_cornerIndex < _corners.Length &&
                   HorizontalDistance(transform.position, _corners[_cornerIndex]) <= config.CornerSwitchTolerance)
            {
                _cornerIndex++;
            }

            _currentSegmentRayChecked = false;
            _hasPath = true;
            if (!_stateMachine.TryBeginMoving())
            {
                failure = NpcNavigationFailure.InvalidPath;
                return false;
            }

            return true;
        }

        private bool TryCalculateCompletePath(AnchorId? anchorId, NavMeshPath path, out AnchorSnapshot anchor,
            out Vector3[] corners, out NpcNavigationFailure failure)
        {
            corners = null;
            anchor = null;
            if (!anchorId.HasValue || !TryGetAnchor(anchorId.Value, out anchor))
            {
                failure = NpcNavigationFailure.MissingAnchor;
                return false;
            }

            if (!TryEvaluateAnchor(anchor, out var targetCheck, out failure))
            {
                return false;
            }

            if (!_spaceValidator.TryEvaluateStanding(transform.position, config, out var originCheck))
            {
                failure = MapStandingFailure(originCheck.Failure, StandingContext.Origin);
                return false;
            }

            if (!NavMesh.CalculatePath(originCheck.NavMeshPosition, targetCheck.NavMeshPosition,
                    NpcSimulationPolicy.WalkableAreaMask, path))
            {
                failure = NpcNavigationFailure.InvalidPath;
                return false;
            }

            if (path.status == NavMeshPathStatus.PathPartial)
            {
                failure = NpcNavigationFailure.PartialPath;
                return false;
            }

            if (path.status != NavMeshPathStatus.PathComplete)
            {
                failure = NpcNavigationFailure.InvalidPath;
                return false;
            }

            corners = path.corners;
            if (corners == null || corners.Length == 0)
            {
                failure = NpcNavigationFailure.InvalidPath;
                return false;
            }

            failure = NpcNavigationFailure.None;
            return true;
        }

        private bool TryEvaluateAnchor(AnchorSnapshot anchor, out StandingCheckResult check, out NpcNavigationFailure failure)
        {
            var point = new Vector3(anchor.X, anchor.Y, anchor.Z);
            if (!_spaceValidator.TryEvaluateStanding(point, config, out check))
            {
                failure = MapStandingFailure(check.Failure, StandingContext.Target);
                return false;
            }

            failure = NpcNavigationFailure.None;
            return true;
        }

        private bool TryGetAnchor(AnchorId anchorId, out AnchorSnapshot anchor)
        {
            if (registryScene == null || !registryScene.IsInitialized)
            {
                anchor = null;
                return false;
            }

            return registryScene.TryGetAnchor(anchorId, out anchor);
        }

        private bool TryEnsureContext(out NpcNavigationFailure failure)
        {
            if (!_configured || _stateMachine == null)
            {
                failure = NpcNavigationFailure.InvalidConfiguration;
                return false;
            }

            if (!_bound)
            {
                failure = NpcNavigationFailure.WorldRuntimeUnavailable;
                return false;
            }

            if (!TryIsContextHealthy(out failure))
            {
                HandleContextUnavailable(failure);
                return false;
            }

            return true;
        }

        private void LogStandingIssue(string stage, StandingCheckResult check, int cornerIndex)
        {
            Debug.LogWarning($"[NpcNavigationRuntime] {_stateMachine.NpcId} standing {stage} {check.Failure} corner={cornerIndex}/{_corners.Length} requested={check.RequestedPosition:F4} nav={check.NavMeshPosition:F4} support={check.SupportPosition:F4} h={check.HorizontalDeviation:F4} v={check.VerticalDeviation:F4} delta={Mathf.Abs(check.SupportPosition.y - check.NavMeshPosition.y):F4} slope={check.SupportSlopeDegrees:F2} yaw={transform.eulerAngles.y:F1} state={_stateMachine.State} target={_stateMachine.TargetAnchorId}.");
        }

        private void HandleTrajectoryIssue(NpcNavigationFailure failure)
        {
            Debug.LogWarning($"[NpcNavigationRuntime] {_stateMachine.NpcId} trajectory issue {failure} at {transform.position:F3}, corner {_cornerIndex}/{_corners.Length}, target={_stateMachine.TargetAnchorId}.");
            motor.StopHorizontalImmediately();
            if (CurrentStandingIsValid() && _stateMachine.TryConsumeAutomaticReplan())
            {
                ClearPath();
                _stuckSimulationSeconds = 0d;
                _stuckWindow.Reset();
                return;
            }

            Fail(failure);
        }

        private void HandleStuck(Collider collisionCollider)
        {
            if (_stateMachine.AllowsSharedArrival &&
                IsNpcCollider(collisionCollider) &&
                HorizontalDistance(transform.position, _targetNavPoint) <= NpcSimulationPolicy.SharedArrivalRadiusMeters)
            {
                // Shared destinations represent an open area, not one exact standing point.
                // The first NPC reaches the anchor; later arrivals stop on its outer ring when
                // another CharacterController blocks the remaining gap.
                _stateMachine.TryMarkArrived();
                ClearPath();
                motor.StopHorizontalImmediately();
                return;
            }

            var reason = IsPlayerCollider(collisionCollider)
                ? NpcNavigationFailure.BlockedByPlayer
                : collisionCollider != null
                    ? NpcNavigationFailure.BlockedByObstacle
                    : NpcNavigationFailure.Stuck;
            motor.StopHorizontalImmediately();
            if (_stateMachine.TryConsumeAutomaticReplan())
            {
                ClearPath();
                _stuckSimulationSeconds = 0d;
                _stuckWindow.Reset();
                return;
            }

            Fail(reason);
        }

        private bool CurrentStandingIsValid()
        {
            return _spaceValidator.TryEvaluateStanding(transform.position, config, out _);
        }

        private void FailAndStop(NpcNavigationFailure failure, double simulationDeltaSeconds, double unscaledFrameSeconds)
        {
            Fail(failure);
            motor.StopHorizontalImmediately();
            animationDriver.TickStopped(simulationDeltaSeconds, unscaledFrameSeconds);
        }

        private void Fail(NpcNavigationFailure failure)
        {
            _stateMachine?.TryFail(failure);
            ClearPath();
            _stuckSimulationSeconds = 0d;
            _stuckWindow.Reset();
        }

        private void ClearPath()
        {
            _hasPath = false;
            _currentSegmentRayChecked = false;
            _corners = Array.Empty<Vector3>();
            _cornerIndex = -1;
        }

        private static Vector3 ProjectOnSegmentXz(Vector3 position, Vector3 segmentStart, Vector3 segmentEnd)
        {
            var startXz = new Vector2(segmentStart.x, segmentStart.z);
            var endXz = new Vector2(segmentEnd.x, segmentEnd.z);
            var positionXz = new Vector2(position.x, position.z);
            var segment = endXz - startXz;
            var segmentLengthSq = Vector2.Dot(segment, segment);
            if (segmentLengthSq <= 0.000001f)
            {
                return segmentStart;
            }

            var t = Mathf.Clamp01(Vector2.Dot(positionXz - startXz, segment) / segmentLengthSq);
            var projected = startXz + segment * t;
            return new Vector3(projected.x, position.y, projected.y);
        }

        private float GetRemainingPathDistance(Vector3 position, int cornerIndex)
        {
            if (!_hasPath || _corners.Length == 0 || cornerIndex < 0 || cornerIndex >= _corners.Length)
            {
                return 0f;
            }

            var total = HorizontalDistance(position, _corners[cornerIndex]);
            for (var index = cornerIndex + 1; index < _corners.Length; index++)
            {
                total += HorizontalDistance(_corners[index - 1], _corners[index]);
            }

            return total;
        }

        private static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            var delta = right - left;
            delta.y = 0f;
            return delta.magnitude;
        }

        private static bool IsPlayerCollider(Collider collider)
        {
            if (collider == null)
            {
                return false;
            }

            var path = NpcNavigationSpaceValidator.GetPath(collider.transform);
            return path == "Village/Player" || path.StartsWith("Village/Player/", StringComparison.Ordinal);
        }

        private static bool IsNpcCollider(Collider collider)
        {
            return collider != null && collider.GetComponentInParent<NpcRuntimeAgent>() != null;
        }

        private enum StandingContext
        {
            Origin,
            Target,
            General
        }

        private static NpcNavigationFailure MapStandingFailure(StandingValidationFailure failure, StandingContext context)
        {
            switch (failure)
            {
                case StandingValidationFailure.NavMeshMissing:
                case StandingValidationFailure.HorizontalDeviation:
                    return context == StandingContext.Target
                        ? NpcNavigationFailure.TargetOffNavMesh
                        : context == StandingContext.Origin
                            ? NpcNavigationFailure.OriginOffNavMesh
                            : NpcNavigationFailure.OffNavMesh;
                default:
                    return NpcNavigationFailure.InvalidStandingSurface;
            }
        }

        private bool FailBind(string message, out string error)
        {
            _initializationError = message;
            _bound = false;
            error = message;
            return false;
        }
    }
}









