using System;
using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.Core.Events;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using UnityEngine;

namespace Hearthvale.Presentation.Navigation
{
    [DefaultExecutionOrder(120)]
    [DisallowMultipleComponent]
    public sealed class NpcRoutineDriver : MonoBehaviour
    {
        [SerializeField] private NpcRoutineConfigAsset routineConfig;
        [SerializeField] private NpcRuntimeAgent agent;
        [SerializeField] private LocationRegistryScene locationRegistry;
        [SerializeField] private WorldBootstrap worldRuntime;
        [SerializeField] private NpcSimulationCoordinator simulationCoordinator;

        private readonly List<NpcActivityDecision> _decisions = new List<NpcActivityDecision>();
        private IEventSubscription _hourSubscription;
        private WorldRuntimeSession _boundSession;
        private NpcNeedsUtilityDefinition _definition;
        private NpcActivityStateMachine _stateMachine;
        private NpcActivityDecision _pendingSupplementalDecision;
        private bool _hasSupplementalSubmission;
        private string _routineError;
        private bool _callbackFailed;
        private bool _conversationHold;
        private bool _routineHeld;
        private bool _processingDecisions;
        private long _submittedRevision;
        private AnchorId? _submittedAnchorId;

        public bool IsBound => _boundSession != null && !_boundSession.IsDisposed && _stateMachine != null;
        public string RoutineError => _routineError;
        public NpcActivityKind? CurrentActivity => _stateMachine?.CurrentActivity;
        public NpcActivityPhase CurrentPhase => _stateMachine?.Phase ?? NpcActivityPhase.Idle;
        public AnchorId? CurrentTarget => AwayForChat ? RequestNavigation?.TargetAnchorId : _stateMachine?.CurrentTarget;
        public AnchorId? CurrentApproach => _stateMachine?.CurrentApproach;
        internal NpcRoutineConfigAsset RoutineConfigForTests => routineConfig;
        public NpcNeeds CurrentNeeds => _stateMachine?.Needs ?? default;
        public NpcActivityDecisionReason LastDecisionReason => _stateMachine?.LastDecisionReason ?? NpcActivityDecisionReason.Initial;
        public NpcActivityError ActivityError => _stateMachine?.Error ?? NpcActivityError.None;
        public long SubmittedRevision => _submittedRevision;
        public AnchorId? SubmittedAnchorId => _submittedAnchorId;
        public bool CallbackFailed => _callbackFailed;
        public bool Slacking => _stateMachine?.Slacking == true;
        internal bool AtRoutineTarget => IsBound && CurrentPhase == NpcActivityPhase.Doing &&
            RequestNavigation != null && RequestNavigation.State == NpcNavigationState.Arrived &&
            _submittedRevision == RequestNavigation.Revision && CurrentTarget.HasValue &&
            RequestNavigation.TargetAnchorId == CurrentTarget;
        internal bool BoundaryDue(double now) => _stateMachine?.ReachesBoundary(now * 60) == true;
        internal bool SlackExpired(double now) => _stateMachine?.SlackUntil <= now;
        internal void EndSlack() => _stateMachine?.EndSlack();
        internal bool TryBeginSlack(double now) => !_conversationHold && !_routineHeld &&
            AtRoutineTarget && _stateMachine.TryBeginSlack(now);
        public bool IsConversationHeld => _conversationHold;
        internal NpcNavigationRuntime RequestNavigation => agent != null ? agent.NavigationRuntime : null;
        internal bool IsRestingForRequest => CurrentActivity == NpcActivityKind.HomeRest ||
            CurrentActivity == NpcActivityKind.LeaveRest || _stateMachine?.RequestHoldEnteredRest == true;

        internal bool AwayForChat => _routineHeld && _stateMachine?.SlackChat == true;
        internal bool TryBeginSlackChat(bool travel)
        {
            if (!AtRoutineTarget || _conversationHold || _routineHeld ||
                !_stateMachine.TryBeginSlackChat(travel)) return false;
            if (travel) SuspendRoutineNavigation();
            return true;
        }

        internal bool TryBeginRequestHold()
        {
            if (!IsBound || _conversationHold || !_stateMachine.TryBeginRequestHold()) return false;
            SuspendRoutineNavigation();
            return true;
        }

        private void SuspendRoutineNavigation()
        {
            _routineHeld = true;
            _hasSupplementalSubmission = false;
            _submittedRevision = 0;
            _submittedAnchorId = null;
        }

        internal bool RefreshRequestRoutine() => AdvanceRoutine();

        internal bool AdvanceRoutine()
        {
            if (!IsBound) return false;
            if (_conversationHold) return true;
            _decisions.Clear();
            var advanced = _stateMachine.TryAdvanceTo(_boundSession.CurrentSnapshot.TotalGameSeconds, _decisions);
            if (!_routineHeld) ProcessDecisions();
            return advanced;
        }

        internal void EndRequestHold(bool resumeNavigation) => ResumeRoutine(resumeNavigation);

        internal void ResumeRoutine(bool resumeNavigation)
        {
            if (!_routineHeld) return;
            _routineHeld = false;
            if (!IsBound) return;
            _decisions.Clear();
            _stateMachine.EndRequestHold(_decisions, resumeNavigation);
            ProcessDecisions();
        }
        internal NpcActivityStateMachine StateMachineForTests => _stateMachine;
        internal bool ThrowInHourCallbackForTests { get; set; }
        internal bool ForceNextSubmitContextFailureForTests { get; set; }

        private void Start()
        {
            TryBindIfPossible();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Unbind();
        }

        private void Update()
        {
            if (!IsBound)
            {
                TryBindIfPossible();
                return;
            }

            if (_boundSession.IsDisposed)
            {
                Unbind();
                return;
            }

            if (_conversationHold || _routineHeld)
            {
                return;
            }

            if (_hasSupplementalSubmission)
            {
                SubmitDecision(_pendingSupplementalDecision, isSupplemental: true);
            }

            _decisions.Clear();
            var snapshot = _boundSession.CurrentSnapshot;
            _stateMachine.TryRefreshDynamicTarget(_decisions);
            if (!_stateMachine.TryAdvanceTo(snapshot.TotalGameSeconds, _decisions))
            {
                RecordUnavailable("NPC activity state cannot advance to the authoritative snapshot.");
                return;
            }

            _stateMachine.TryRefreshDynamicTarget(_decisions);
            ProcessDecisions();
            ObserveNavigationRuntime();
        }

        private void OnDisable()
        {
            Unbind();
        }

        public bool TryBindIfPossible()
        {
            if (routineConfig == null)
            {
                return RecordUnavailable("NpcRoutineConfigAsset reference is missing.");
            }

            if (!routineConfig.TryCreateDefinition(out var definition, out var definitionError))
            {
                return RecordUnavailable(definitionError);
            }

            if (agent == null || agent.NavigationRuntime == null)
            {
                return RecordUnavailable("NpcRuntimeAgent or NpcNavigationRuntime reference is missing.");
            }

            if (!agent.NavigationRuntime.IsBound)
            {
                return RecordUnavailable("NpcNavigationRuntime is not bound yet.");
            }

            if (!agent.TryResolveDefinition(out var npcDefinition, out var definitionResolveError))
            {
                return RecordUnavailable(definitionResolveError);
            }

            if (locationRegistry == null || !locationRegistry.IsInitialized)
            {
                return RecordUnavailable("LocationRegistryScene is missing or not initialized.");
            }

            if (!routineConfig.TryValidateAnchors(locationRegistry, out var anchorError))
            {
                return RecordUnavailable(anchorError);
            }

            if (simulationCoordinator == null || !simulationCoordinator.IsBound)
            {
                return RecordUnavailable("NpcSimulationCoordinator is missing or not bound.");
            }

            if (worldRuntime == null || !worldRuntime.IsInitialized || worldRuntime.Session == null)
            {
                return RecordUnavailable("WorldRuntimeSession is not initialized.");
            }

            var session = worldRuntime.Session;
            if (session.IsDisposed)
            {
                return RecordUnavailable("WorldRuntimeSession is disposed.");
            }

            if (!ReferenceEquals(_boundSession, session))
            {
                Unbind();
            }

            _definition = definition;
            _stateMachine = new NpcActivityStateMachine(
                npcDefinition.Id,
                definition,
                simulationCoordinator.AnchorOccupancy);
            _boundSession = session;
            _hourSubscription?.Dispose();
            _hourSubscription = session.Subscribe<GameHourChanged>(HandleHourChanged);
            _routineError = null;
            _callbackFailed = false;
            _hasSupplementalSubmission = false;
            _submittedRevision = 0;
            _submittedAnchorId = null;

            _decisions.Clear();
            if (!_stateMachine.TryInitialize(session.CurrentSnapshot.TotalGameSeconds, _decisions))
            {
                return RecordUnavailable("NPC activity state cannot initialize from the authoritative snapshot.");
            }

            ProcessDecisions();
            ObserveNavigationRuntime();
            return IsBound;
        }

        internal void ForceRebindForTests()
        {
            Unbind();
            TryBindIfPossible();
        }

        internal void ReplaceConfigForTests(NpcRoutineConfigAsset config)
        {
            routineConfig = config;
            Unbind();
            TryBindIfPossible();
        }

        internal void HandleHourChangedForTests(GameHourChanged changed)
        {
            HandleHourChanged(changed);
        }

        private void HandleHourChanged(GameHourChanged changed)
        {
            try
            {
                if (!IsBound)
                {
                    return;
                }

                if (_conversationHold)
                {
                    return;
                }

                if (ThrowInHourCallbackForTests)
                {
                    throw new InvalidOperationException("Injected activity callback failure.");
                }

                _decisions.Clear();
                _stateMachine.TryRefreshDynamicTarget(_decisions);
                if (!_stateMachine.TryAdvanceTo(changed.Snapshot.TotalGameSeconds, _decisions))
                {
                    _routineError = "NPC activity state cannot advance to the hour boundary.";
                    _callbackFailed = true;
                    return;
                }

                _stateMachine.TryRefreshDynamicTarget(_decisions);
                if (!_routineHeld) ProcessDecisions();
            }
            catch (Exception exception)
            {
                _routineError = "NPC activity hour callback failed: " + exception.Message;
                _callbackFailed = true;
            }
        }

        private void ProcessDecisions()
        {
            if (_processingDecisions)
            {
                return;
            }

            _processingDecisions = true;
            try
            {
                for (var index = 0; index < _decisions.Count; index++)
                {
                    var decision = _decisions[index];
                    if (!decision.RequiresNavigation)
                    {
                        continue;
                    }

                    SubmitDecision(decision, isSupplemental: false);
                }
            }
            finally
            {
                _processingDecisions = false;
                _decisions.Clear();
            }
        }

        private void SubmitDecision(NpcActivityDecision decision, bool isSupplemental)
        {
            if (!isSupplemental)
            {
                _pendingSupplementalDecision = decision;
                _hasSupplementalSubmission = true;
            }

            var runtime = agent != null ? agent.NavigationRuntime : null;
            if (runtime == null || !runtime.IsBound)
            {
                _routineError = "NpcNavigationRuntime is unavailable for the selected activity.";
                _stateMachine?.NotifyContextUnavailable();
                if (isSupplemental)
                {
                    _hasSupplementalSubmission = false;
                }

                return;
            }

            if (!runtime.TryIsContextHealthy(out var contextFailure))
            {
                _routineError = "NPC activity navigation context unavailable: " + contextFailure;
                _stateMachine?.NotifyContextUnavailable();
                if (isSupplemental)
                {
                    _hasSupplementalSubmission = false;
                }

                return;
            }

            if (ForceNextSubmitContextFailureForTests)
            {
                ForceNextSubmitContextFailureForTests = false;
                _routineError = "NPC activity navigation context unavailable: " + NpcNavigationFailure.NavMeshUnavailable;
                _stateMachine?.NotifyContextUnavailable();
                _hasSupplementalSubmission = false;
                return;
            }

            var legAnchor = decision.ApproachAnchorId ?? decision.TargetAnchorId;
            var submitted = runtime.TryMoveTo(legAnchor, decision.AllowsSharedArrival, allowsNpcDetour: true);
            if (submitted)
            {
                _submittedRevision = runtime.Revision;
                _submittedAnchorId = legAnchor;
                _stateMachine?.NotifyCommandSubmitted();
                if (runtime.State == NpcNavigationState.Arrived)
                {
                    HandleNavigationArrival(legAnchor);
                }

                _routineError = null;
                _hasSupplementalSubmission = false;
                _pendingSupplementalDecision = default;
                return;
            }

            if (IsContextFailure(runtime.Failure))
            {
                _routineError = "NPC activity navigation context unavailable: " + runtime.Failure;
                _stateMachine?.NotifyContextUnavailable();
                if (isSupplemental)
                {
                    _hasSupplementalSubmission = false;
                }

                return;
            }

            _routineError = "NPC activity navigation command failed: " + runtime.Failure;
            _stateMachine?.NotifyNavigationFailed();
            _hasSupplementalSubmission = false;
            _pendingSupplementalDecision = default;
        }

        private void ObserveNavigationRuntime()
        {
            if (_stateMachine == null || agent?.NavigationRuntime == null)
            {
                return;
            }

            var runtime = agent.NavigationRuntime;
            if (_stateMachine.Phase != NpcActivityPhase.GoTo &&
                _stateMachine.Phase != NpcActivityPhase.Doing)
            {
                return;
            }

            var revisionChanged = _submittedRevision != 0 && runtime.Revision != _submittedRevision;
            var targetChanged = _submittedAnchorId.HasValue &&
                                runtime.TargetAnchorId.HasValue &&
                                runtime.TargetAnchorId.Value != _submittedAnchorId.Value;
            if (runtime.State == NpcNavigationState.Cancelled || revisionChanged || targetChanged)
            {
                _routineError = "External debug navigation override detected.";
                _stateMachine.NotifyExternalDebugOverride();
                return;
            }

            if (_stateMachine.Phase == NpcActivityPhase.GoTo)
            {
                if (runtime.State == NpcNavigationState.Failed)
                {
                    _routineError = "NPC activity navigation command failed: " + runtime.Failure;
                    var failure = runtime.Failure;
                    _stateMachine.NotifyNavigationFailed();
                    if (IsRecoverableTavernRouteFailure(failure) &&
                        _stateMachine.TryRecoverAfterNavigationFailure(_decisions))
                    {
                        ProcessDecisions();
                    }

                    return;
                }

                if (runtime.State == NpcNavigationState.Arrived && runtime.TargetAnchorId.HasValue)
                {
                    HandleNavigationArrival(runtime.TargetAnchorId.Value);
                }
            }
        }

        private void HandleNavigationArrival(AnchorId arrived)
        {
            if (_stateMachine == null)
            {
                return;
            }

            if (_stateMachine.NotifyApproachArrived(arrived))
            {
                _stateMachine.TryRefreshDynamicTarget(_decisions);
                if (_decisions.Count > 0)
                {
                    ProcessDecisions();
                    return;
                }

                if (_stateMachine.CurrentTarget.HasValue)
                {
                    SubmitFinalLeg(_stateMachine.CurrentTarget.Value);
                }

                return;
            }

            _stateMachine.NotifyArrived(arrived, _decisions);
            if (_decisions.Count > 0)
            {
                ProcessDecisions();
            }
        }

        private void SubmitFinalLeg(AnchorId target)
        {
            var runtime = agent != null ? agent.NavigationRuntime : null;
            if (runtime == null || !runtime.IsBound)
            {
                _routineError = "NpcNavigationRuntime is unavailable for the selected activity.";
                _stateMachine?.NotifyContextUnavailable();
                return;
            }

            if (!runtime.TryIsContextHealthy(out var contextFailure))
            {
                _routineError = "NPC activity navigation context unavailable: " + contextFailure;
                _stateMachine?.NotifyContextUnavailable();
                return;
            }

            var allowsSharedArrival = _stateMachine != null &&
                                      _stateMachine.CurrentLegTarget.HasValue &&
                                      _stateMachine.CurrentLegTarget.Value == target &&
                                      _stateMachine.CurrentLegAllowsSharedArrival;
            var submitted = runtime.TryMoveTo(target, allowsSharedArrival, allowsNpcDetour: true);
            if (submitted)
            {
                _submittedRevision = runtime.Revision;
                _submittedAnchorId = target;
                _stateMachine?.NotifyCommandSubmitted();
                if (runtime.State == NpcNavigationState.Arrived)
                {
                    HandleNavigationArrival(target);
                }

                _routineError = null;
                return;
            }

            if (IsContextFailure(runtime.Failure))
            {
                _routineError = "NPC activity navigation context unavailable: " + runtime.Failure;
                _stateMachine?.NotifyContextUnavailable();
                return;
            }

            _routineError = "NPC activity navigation command failed: " + runtime.Failure;
            _stateMachine?.NotifyNavigationFailed();
        }

        private static bool IsContextFailure(NpcNavigationFailure failure)
        {
            return failure == NpcNavigationFailure.WorldRuntimeUnavailable ||
                   failure == NpcNavigationFailure.NavMeshUnavailable ||
                   failure == NpcNavigationFailure.RegistryUnavailable ||
                   failure == NpcNavigationFailure.InvalidConfiguration;
        }

        private static bool IsRecoverableTavernRouteFailure(NpcNavigationFailure failure)
        {
            return failure == NpcNavigationFailure.PartialPath ||
                   failure == NpcNavigationFailure.InvalidPath ||
                   failure == NpcNavigationFailure.PathDeviation ||
                   failure == NpcNavigationFailure.NavMeshBlocked ||
                   failure == NpcNavigationFailure.BlockedByObstacle ||
                   failure == NpcNavigationFailure.Stuck ||
                   failure == NpcNavigationFailure.TargetOffNavMesh;
        }

        /// <summary>
        /// Minimal conversation hold: only a bound, settled (Doing) non-resting NPC can be paused.
        /// While held, Update and hour-boundary handling are skipped; on release the existing
        /// TryAdvanceTo catch-up integrates Needs and re-decides.
        /// </summary>
        public bool BeginConversationHold()
        {
            if (!IsBound || (!AwayForChat && (_routineHeld || _stateMachine.Phase != NpcActivityPhase.Doing)))
            {
                return false;
            }

            var activity = _stateMachine.CurrentActivity;
            if (activity == NpcActivityKind.HomeRest || activity == NpcActivityKind.LeaveRest)
            {
                return false;
            }

            _conversationHold = true;
            return true;
        }

        public void EndConversationHold()
        {
            _conversationHold = false;
        }
        private void Unbind()
        {
            _hourSubscription?.Dispose();
            _hourSubscription = null;
            if (_stateMachine != null && simulationCoordinator != null && agent != null && agent.HasResolvedDefinition)
                simulationCoordinator.ReleaseRoutineSocial(agent.NpcId.Value);
            _stateMachine?.Shutdown();
            _stateMachine = null;
            _definition = null;
            _boundSession = null;
            _decisions.Clear();
            _hasSupplementalSubmission = false;
            _pendingSupplementalDecision = default;
            _submittedRevision = 0;
            _submittedAnchorId = null;
            _callbackFailed = false;
            _conversationHold = false;
            _routineHeld = false;
        }

        private bool RecordUnavailable(string message)
        {
            _routineError = string.IsNullOrEmpty(message) ? "NPC activity driver is unavailable." : message;
            _hourSubscription?.Dispose();
            _hourSubscription = null;
            if (_stateMachine != null && simulationCoordinator != null && agent != null && agent.HasResolvedDefinition)
                simulationCoordinator.ReleaseRoutineSocial(agent.NpcId.Value);
            _stateMachine?.Shutdown();
            _stateMachine = null;
            _boundSession = null;
            _conversationHold = false;
            _routineHeld = false;
            return false;
        }
    }
}

