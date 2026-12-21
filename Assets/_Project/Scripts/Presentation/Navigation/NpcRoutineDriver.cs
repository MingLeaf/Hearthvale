using System;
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

        private IEventSubscription _hourSubscription;
        private WorldRuntimeSession _boundSession;
        private NpcRoutineDefinition _definition;
        private NpcRoutineIntent? _activeIntent;
        private int? _activePeriodStartHour;
        private bool _hasSupplementalSubmission;
        private bool _hasSubmittedIntent;
        private string _routineError;
        private bool _callbackFailed;
        private long _submittedRevision;
        private AnchorId? _submittedAnchorId;

        public bool IsBound => _boundSession != null && !_boundSession.IsDisposed;
        public string RoutineError => _routineError;
        public NpcRoutineIntent? CurrentIntent => _activeIntent;
        public int? CurrentPeriodStartHour => _activePeriodStartHour;
        public long SubmittedRevision => _submittedRevision;
        public AnchorId? SubmittedAnchorId => _submittedAnchorId;
        public bool CallbackFailed => _callbackFailed;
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

            _boundSession = null;
            _activeIntent = null;
            _activePeriodStartHour = null;
            _hasSupplementalSubmission = false;
            _hasSubmittedIntent = false;
            _routineError = null;
            _callbackFailed = false;
            _submittedRevision = 0;
            _submittedAnchorId = null;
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

            if (_hasSupplementalSubmission && _activeIntent.HasValue)
            {
                SubmitIntent(_activeIntent.Value, isSupplemental: true);
            }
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

            if (locationRegistry == null || !locationRegistry.IsInitialized)
            {
                return RecordUnavailable("LocationRegistryScene is missing or not initialized.");
            }

            if (!routineConfig.TryValidateAnchors(locationRegistry, out var anchorError))
            {
                return RecordUnavailable(anchorError);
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
            _boundSession = session;
            _hourSubscription?.Dispose();
            _hourSubscription = session.Subscribe<GameHourChanged>(HandleHourChanged);
            _routineError = null;
            _callbackFailed = false;
            _hasSubmittedIntent = false;
            _hasSupplementalSubmission = false;

            if (TryEvaluateCurrent(out var intent, out var evaluationError))
            {
                SubmitIntent(intent, isSupplemental: false);
            }
            else
            {
                RecordUnavailable(evaluationError);
            }

            return IsBound;
        }

        public bool TryEvaluateCurrent(out NpcRoutineIntent intent, out string error)
        {
            if (!IsBound || _definition == null)
            {
                intent = default;
                error = "NPC routine driver is not bound.";
                return false;
            }

            var snapshot = _boundSession.CurrentSnapshot;
            return TryEvaluate(snapshot, out intent, out error);
        }

        public bool TryEvaluate(WorldTimeSnapshot snapshot, out NpcRoutineIntent intent, out string error)
        {
            if (snapshot.TotalGameSeconds < 0d || double.IsNaN(snapshot.TotalGameSeconds) || double.IsInfinity(snapshot.TotalGameSeconds))
            {
                intent = default;
                error = "NPC routine cannot evaluate an invalid time snapshot.";
                return false;
            }

            try
            {
                if (_definition == null)
                {
                    intent = default;
                    error = "NPC routine definition is missing.";
                    return false;
                }

                intent = _definition.Evaluate(snapshot.Hour);
                if (_definition.TryGetPeriod(snapshot.Hour, out var period))
                {
                    _activePeriodStartHour = period.StartHour;
                }

                error = null;
                return true;
            }
            catch (Exception exception)
            {
                intent = default;
                error = "NPC routine evaluation failed: " + exception.Message;
                return false;
            }
        }

        internal void ForceRebindForTests()
        {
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

                if (ThrowInHourCallbackForTests)
                {
                    throw new InvalidOperationException("Injected routine callback failure.");
                }

                if (!TryEvaluate(changed.Snapshot, out var intent, out var evaluationError))
                {
                    _routineError = evaluationError;
                    _callbackFailed = true;
                    return;
                }

                SubmitIntent(intent, isSupplemental: false);
            }
            catch (Exception exception)
            {
                _routineError = "NPC routine hour callback failed: " + exception.Message;
                _callbackFailed = true;
            }
        }

        private void SubmitIntent(NpcRoutineIntent intent, bool isSupplemental)
        {
            if (!isSupplemental && _activeIntent.HasValue && _activeIntent.Value.Equals(intent))
            {
                return;
            }

            if (isSupplemental && (!_activeIntent.HasValue || !_activeIntent.Value.Equals(intent) || _hasSubmittedIntent))
            {
                _hasSupplementalSubmission = false;
                return;
            }

            var runtime = agent != null ? agent.NavigationRuntime : null;
            if (runtime == null || !runtime.IsBound)
            {
                _routineError = "NpcNavigationRuntime is unavailable for the routine intent.";
                _activeIntent = intent;
                _hasSubmittedIntent = false;
                _hasSupplementalSubmission = true;
                _submittedRevision = 0;
                _submittedAnchorId = null;
                return;
            }

            var contextHealthy = runtime.TryIsContextHealthy(out var contextFailure);
            if (!contextHealthy)
            {
                _routineError = "NPC routine navigation context unavailable: " + contextFailure;
                _activeIntent = intent;
                _hasSubmittedIntent = false;
                _hasSupplementalSubmission = true;
                _submittedRevision = 0;
                _submittedAnchorId = null;
                return;
            }

            if (ForceNextSubmitContextFailureForTests)
            {
                ForceNextSubmitContextFailureForTests = false;
                _routineError = "NPC routine navigation context unavailable: " + NpcNavigationFailure.NavMeshUnavailable;
                _activeIntent = intent;
                _hasSubmittedIntent = !isSupplemental;
                _hasSupplementalSubmission = false;
                return;
            }

            if (intent.Kind == NpcRoutineIntentKind.StayInPlace)
            {
                if (runtime.State == NpcNavigationState.PathPending || runtime.State == NpcNavigationState.Moving)
                {
                    runtime.TryCancel();
                }
            }
            else if (intent.TargetAnchorId.HasValue)
            {
                if (isSupplemental && _hasSubmittedIntent)
                {
                    _hasSupplementalSubmission = false;
                    return;
                }

                var submitted = runtime.TryMoveTo(intent.TargetAnchorId.Value);
                _submittedRevision = runtime.Revision;
                _submittedAnchorId = intent.TargetAnchorId;
                if (!submitted && IsContextFailure(runtime.Failure))
                {
                    _routineError = "NPC routine navigation context unavailable: " + runtime.Failure;
                    _activeIntent = intent;
                    _hasSubmittedIntent = !isSupplemental;
                    _hasSupplementalSubmission = false;
                    return;
                }

                if (!submitted)
                {
                    _routineError = "NPC routine navigation command failed: " + runtime.Failure;
                }
                else
                {
                    _routineError = null;
                    _hasSupplementalSubmission = false;
                }
            }

            _activeIntent = intent;
            _hasSubmittedIntent = true;
            _hasSupplementalSubmission = false;
        }

        private static bool IsContextFailure(NpcNavigationFailure failure)
        {
            return failure == NpcNavigationFailure.WorldRuntimeUnavailable ||
                   failure == NpcNavigationFailure.NavMeshUnavailable ||
                   failure == NpcNavigationFailure.RegistryUnavailable ||
                   failure == NpcNavigationFailure.InvalidConfiguration;
        }

        private void Unbind()
        {
            _hourSubscription?.Dispose();
            _hourSubscription = null;
            _boundSession = null;
            _definition = null;
            _activeIntent = null;
            _activePeriodStartHour = null;
            _hasSupplementalSubmission = false;
            _hasSubmittedIntent = false;
            _submittedRevision = 0;
            _submittedAnchorId = null;
            _callbackFailed = false;
        }

        private bool RecordUnavailable(string message)
        {
            _routineError = string.IsNullOrEmpty(message) ? "NPC routine is unavailable." : message;
            _hourSubscription?.Dispose();
            _hourSubscription = null;
            _boundSession = null;
            return false;
        }
    }
}




