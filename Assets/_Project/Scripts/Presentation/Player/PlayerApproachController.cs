using System;
using Hearthvale.Agents;
using Hearthvale.Presentation.Navigation;
using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    public enum ApproachOutcomeKind
    {
        None = 0,
        Arrived = 1,
        Cancelled = 2,
        Failed = 3
    }

    public readonly struct ApproachOutcome
    {
        public ApproachOutcome(ApproachOutcomeKind kind, DialogueApproachCancelReason cancelReason, DialogueApproachFailureReason failureReason)
        {
            Kind = kind;
            CancelReason = cancelReason;
            FailureReason = failureReason;
        }

        public ApproachOutcomeKind Kind { get; }
        public DialogueApproachCancelReason CancelReason { get; }
        public DialogueApproachFailureReason FailureReason { get; }
    }

    /// <summary>
    /// MonoBehaviour adapter for the bounded automatic approach. Binds only PlayerController and
    /// NpcNavigationConfig; the pure C# NpcNavigationSpaceValidator is created internally (tests may
    /// inject a planner). It never writes a Transform: PlayerController/PlayerMotor are the only
    /// owners of CharacterController movement. Pathfinding runs only on start and on the single
    /// approved replan.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerApproachController : MonoBehaviour
    {
        [SerializeField] private PlayerController playerController;
        [SerializeField] private NpcNavigationConfig navigationConfig;

        [Header("Approach tuning")]
        [SerializeField] private float talkDistanceMeters = 2.5f;
        [SerializeField] private float dockingRingRadiusMeters = ApproachDockingMath.DefaultDockingRingRadiusMeters;
        [SerializeField] private int dockingCandidateCount = ApproachDockingMath.DefaultDockingCandidateCount;
        [SerializeField] private float cornerSwitchToleranceMeters = ApproachDockingMath.DefaultCornerSwitchToleranceMeters;
        [SerializeField] private float approachTimeoutSimulationSeconds = 30f;
        [SerializeField] private float stuckWindowSimulationSeconds = 1f;
        [SerializeField] private float stuckProgressRatioThreshold = 0.1f;
        [SerializeField] private int maxReplans = 1;

        private DialogueApproachSettings _settings;
        private DialogueApproachStateMachine _stateMachine;
        private ApproachDockingPlanner _planner;
        private Transform _target;
        private bool _active;
        private ApproachOutcome _lastOutcome;

        public event Action<ApproachOutcome> ApproachFinished;

        public bool IsActive => _active;
        public bool IsArmed => _stateMachine != null && _stateMachine.IsArmed;
        public DialogueApproachState State => _stateMachine != null ? _stateMachine.State : DialogueApproachState.Idle;
        public DialogueApproachCancelReason CancelReason => _stateMachine != null ? _stateMachine.CancelReason : DialogueApproachCancelReason.None;
        public DialogueApproachFailureReason FailureReason => _stateMachine != null ? _stateMachine.FailureReason : DialogueApproachFailureReason.None;
        public ApproachOutcome LastOutcome => _lastOutcome;
        public float TargetSpeedMetersPerSecond => _settings != null ? _settings.TargetSpeedMetersPerSecond : 0f;
        public float TalkDistanceMeters => _settings != null ? _settings.TalkDistanceMeters : 0f;
        public int PlanCallCount => _planner != null ? _planner.PlanCallCount : 0;
        public Transform TargetTransform => _target;
        internal DialogueApproachStateMachine StateMachineForTests => _stateMachine;
        internal DialogueApproachSettings SettingsForTests => _settings;
        internal PlayerController PlayerControllerForTests => playerController;

        internal void ConfigureForTests(PlayerController player, DialogueApproachSettings settings, ApproachDockingPlanner planner)
        {
            playerController = player;
            _settings = settings ?? new DialogueApproachSettings();
            _planner = planner;
            _stateMachine = new DialogueApproachStateMachine(_settings);
        }

        public bool TryStartApproach(Transform target)
        {
            if (target == null || playerController == null)
            {
                return false;
            }

            if (_settings == null)
            {
                BuildSettingsFromSerializedFields();
            }

            if (_stateMachine == null)
            {
                _stateMachine = new DialogueApproachStateMachine(_settings);
            }

            if (_planner == null)
            {
                _planner = new ApproachDockingPlanner(navigationConfig);
            }

            if (_active)
            {
                return false;
            }

            var playerFeet = playerController.transform.position;
            var npcPosition = target.position;
            if (ApproachDockingMath.IsWithinTalkDistance(playerFeet, npcPosition, _settings.TalkDistanceMeters))
            {
                _lastOutcome = new ApproachOutcome(ApproachOutcomeKind.Arrived, DialogueApproachCancelReason.None, DialogueApproachFailureReason.None);
                ApproachFinished?.Invoke(_lastOutcome);
                return true;
            }

            var plan = _planner.TryPlan(playerFeet, npcPosition, _settings);
            if (!plan.Succeeded)
            {
                _lastOutcome = new ApproachOutcome(ApproachOutcomeKind.Failed, DialogueApproachCancelReason.None, MapPlanFailure(plan.Failure));
                ApproachFinished?.Invoke(_lastOutcome);
                return false;
            }

            if (!playerController.TryBeginApproach())
            {
                return false;
            }

            _stateMachine = new DialogueApproachStateMachine(_settings);
            if (!_stateMachine.Begin(plan.Corners))
            {
                playerController.EndApproach();
                return false;
            }

            _target = target;
            _active = true;
            return true;
        }

        internal bool ObserveIntent(bool hasManualInput, bool suppressionActive)
        {
            return _active && _stateMachine != null && _stateMachine.ObserveIntent(hasManualInput, suppressionActive);
        }

        public void CancelApproach(DialogueApproachCancelReason reason)
        {
            if (!_active)
            {
                return;
            }

            _stateMachine.Cancel(reason);
            Finish(new ApproachOutcome(ApproachOutcomeKind.Cancelled, _stateMachine.CancelReason, DialogueApproachFailureReason.None));
        }

        internal bool TryGetStepVelocity(float deltaTime, out Vector3 desiredVelocity)
        {
            desiredVelocity = Vector3.zero;
            if (!_active || _stateMachine == null || _target == null || playerController == null)
            {
                return false;
            }

            var tick = _stateMachine.Tick(deltaTime, playerController.transform.position, _target.position);
            switch (tick.Kind)
            {
                case DialogueApproachTickKind.Moving:
                    desiredVelocity = tick.DesiredVelocity;
                    return true;
                case DialogueApproachTickKind.Paused:
                    desiredVelocity = Vector3.zero;
                    return true;
                case DialogueApproachTickKind.Arrived:
                    Finish(new ApproachOutcome(ApproachOutcomeKind.Arrived, DialogueApproachCancelReason.None, DialogueApproachFailureReason.None));
                    return false;
                case DialogueApproachTickKind.ReplanRequested:
                    return TryReplan();
                case DialogueApproachTickKind.Failed:
                    Finish(new ApproachOutcome(ApproachOutcomeKind.Failed, DialogueApproachCancelReason.None, _stateMachine.FailureReason));
                    return false;
                default:
                    return false;
            }
        }

        private bool TryReplan()
        {
            var plan = _planner.TryPlan(playerController.transform.position, _target.position, _settings);
            if (!plan.Succeeded)
            {
                _stateMachine.FailReplan(MapPlanFailure(plan.Failure));
                Finish(new ApproachOutcome(ApproachOutcomeKind.Failed, DialogueApproachCancelReason.None, _stateMachine.FailureReason));
                return false;
            }

            _stateMachine.CompleteReplan(plan.Corners);
            return true;
        }

        private void Finish(ApproachOutcome outcome)
        {
            _active = false;
            _target = null;
            _lastOutcome = outcome;
            if (playerController != null)
            {
                playerController.EndApproach();
            }

            ApproachFinished?.Invoke(outcome);
        }

        private void BuildSettingsFromSerializedFields()
        {
            var sprintSpeed = playerController != null && playerController.MovementConfig != null
                ? playerController.MovementConfig.SprintSpeed
                : PlayerMovementConfig.DefaultSprintSpeed;
            _settings = new DialogueApproachSettings
            {
                TargetSpeedMetersPerSecond = sprintSpeed,
                TalkDistanceMeters = talkDistanceMeters,
                DockingRingRadiusMeters = dockingRingRadiusMeters,
                DockingCandidateCount = dockingCandidateCount,
                CornerSwitchToleranceMeters = cornerSwitchToleranceMeters,
                TimeoutSimulationSeconds = approachTimeoutSimulationSeconds,
                StuckWindowSimulationSeconds = stuckWindowSimulationSeconds,
                StuckProgressRatioThreshold = stuckProgressRatioThreshold,
                MaxReplans = maxReplans
            };
        }

        private static DialogueApproachFailureReason MapPlanFailure(ApproachPlanFailure failure)
        {
            switch (failure)
            {
                case ApproachPlanFailure.NavMeshUnavailable:
                    return DialogueApproachFailureReason.NavMeshUnavailable;
                case ApproachPlanFailure.PathIncomplete:
                    return DialogueApproachFailureReason.PathIncomplete;
                case ApproachPlanFailure.NoDockingPoint:
                default:
                    return DialogueApproachFailureReason.NoDockingPoint;
            }
        }
    }
}
