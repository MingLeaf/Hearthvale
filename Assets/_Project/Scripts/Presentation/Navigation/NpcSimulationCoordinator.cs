using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.LLM;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using UnityEngine;

namespace Hearthvale.Presentation.Navigation
{
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public sealed partial class NpcSimulationCoordinator : MonoBehaviour
    {
        [SerializeField] private WorldBootstrap worldRuntime;
        [SerializeField] private LocationRegistryScene locationRegistry;
        [SerializeField] private VillageNavMeshLoader navMeshLoader;
        [SerializeField] private NpcNavigationConfig navigationConfig;
        [SerializeField] private NpcRuntimeAgent[] npcAgents = Array.Empty<NpcRuntimeAgent>();

        private WorldRuntimeSession _boundSession;
        private long _lastConsumedSimulationFrameIndex = long.MinValue;
        private bool _isBound;
        private string _initializationError;
        private bool _failureReported;
        private readonly AnchorOccupancy _anchorOccupancy = new AnchorOccupancy();

        private DialogueRuntime _dialogueRuntime;
        private WorldRuntimeSession _dialogueWorldSession;
        private Task<DialogueProviderSettings> _dialogueSettings;
        private INpcConversationLineSource _lineSource;
        private NpcSocialConversationDirector _conversationDirector;
        private NpcSocialConversationConfig _socialConfig = new NpcSocialConversationConfig();
        private NpcRoutineDriver[] _routineDrivers = Array.Empty<NpcRoutineDriver>();
        private NpcActivityPhase[] _lastActivityPhases = Array.Empty<NpcActivityPhase>();
        private string[] _npcIdCache = Array.Empty<string>();
        private string[] _displayNameCache = Array.Empty<string>();
        private string[] _occupationCache = Array.Empty<string>();
        private NpcSocialCandidate[] _candidatePool = Array.Empty<NpcSocialCandidate>();
        private readonly Dictionary<string, NpcRoutineDriver> _driversById = new Dictionary<string, NpcRoutineDriver>(StringComparer.Ordinal);
        private readonly List<NpcSocialCandidate> _candidates = new List<NpcSocialCandidate>();
        private readonly NpcSocialTickResult _socialTickResult = new NpcSocialTickResult();
        private double _socialNowSeconds;

        private readonly Dictionary<string, NpcPublicRequest> _requests =
            new Dictionary<string, NpcPublicRequest>(StringComparer.Ordinal);
        private NpcDialoguePanelController _dialoguePanel;
        private string _boundDialogueNpc;
        private long _boundTurnId;

        public bool IsBound => _isBound;
        public AnchorOccupancy AnchorOccupancy => _anchorOccupancy;
        public string InitializationError => _initializationError;
        public WorldRuntimeSession BoundSession => _boundSession;
        public long LastConsumedSimulationFrameIndex => _lastConsumedSimulationFrameIndex;
        public double LastConsumedSimulationDeltaSeconds { get; private set; }
        public NpcRuntimeAgent PrimaryAgent => npcAgents != null && npcAgents.Length > 0 ? npcAgents[0] : null;
        public NpcNavigationRuntime PrimaryNavigationRuntime => PrimaryAgent != null ? PrimaryAgent.NavigationRuntime : null;
        public NpcNavigationConfig NavigationConfig => navigationConfig;
        public IReadOnlyList<NpcRuntimeAgent> Agents => npcAgents ?? Array.Empty<NpcRuntimeAgent>();
        public DialogueRuntime DialogueRuntime => _dialogueRuntime;
        public bool HasDialogueRuntime => _dialogueRuntime != null && !_dialogueRuntime.IsDisposed;
        public NpcSocialConversationDirector ConversationDirector => _conversationDirector;

        private void Awake()
        {
            EnsureDialogueRuntime();
            EnsureConversationDirector();
        }

        private void OnDestroy()
        {
            ShutdownBoundRuntime();
        }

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

            EnsureDialogueRuntime();
            _isBound = false;
            _boundSession = null;
            _lastConsumedSimulationFrameIndex = long.MinValue;
        }

        private void Update()
        {
            if (_dialogueRuntime == null && _dialogueSettings != null && _dialogueSettings.IsCompleted)
                EnsureDialogueRuntime();
            if (!_isBound)
            {
                if (!TryBindIfPossible())
                {
                    return;
                }
            }

            if (!ValidateBoundContext(out var session, out var contextFailure))
            {
                UnbindWithFailure(contextFailure);
                return;
            }

            var frameIndex = session.SimulationFrameIndex;
            if (frameIndex <= _lastConsumedSimulationFrameIndex)
            {
                return;
            }

            _lastConsumedSimulationFrameIndex = frameIndex;
            var snapshot = session.CurrentSnapshot;
            var unscaledDelta = Time.unscaledDeltaTime;
            if (!IsFiniteNonNegative(unscaledDelta))
            {
                unscaledDelta = 0f;
            }

            ConsumeSimulationFrame(session.LastSimulationDeltaSeconds, unscaledDelta, snapshot.IsPaused, advanceSocial: true);
        }

        private void LateUpdate()
        {
            if (!HasDialogueRuntime || !_isBound || _boundSession == null || _boundSession.IsDisposed) return;
            var snapshot = _boundSession.CurrentSnapshot;
            if (_conversation != null && (_dialoguePanel == null || _boundAgent == null ||
                _boundAgent != AgentById(_boundDialogueNpc) || !_dialoguePanel.IsRequestBindingValid(_boundDialogueNpc)))
                ReleasePlayerDialogue(_dialoguePanel);

            if (_evaluating != null && (_evaluationAgent == null || _evaluationAgent != AgentById(_evaluating.NpcId)))
                InvalidateEvaluation();
            _dialogueRuntime.DrainCompleted(int.MaxValue, snapshot, TryAdmitRequest, _onCommitted);
            if (!snapshot.IsPaused && _lastSilenceFrame != _lastConsumedSimulationFrameIndex &&
                _boundSession.LastSimulationDeltaSeconds > 0)
            {
                _lastSilenceFrame = _lastConsumedSimulationFrameIndex;
                AdvanceSilence(snapshot);
            }
        }

        internal void RegisterPlayerTurn(NpcDialoguePanelController panel, string npcId)
        {
            YieldSlack(npcId);
            if (_dialoguePanel != panel || _boundDialogueNpc != npcId) ReleasePlayerDialogue(_dialoguePanel);
            InvalidateEvaluation();
            if (_conversation == null)
            {
                _conversation = Affinity.Open(npcId, DialogueTime);
                _transcript = new EvaluationTranscript(npcId);
                _boundAgent = AgentById(npcId);
            }
            _dialoguePanel = panel;
            _boundDialogueNpc = npcId;
            _boundTurnId = _dialogueRuntime.GetPendingRequestId(npcId);
            _conversation.Submitted(_boundTurnId, DialogueTime, false);

            if (!_requests.TryGetValue(npcId, out var request)) return;
            if (request.Phase == NpcPublicRequestPhase.Waiting)
                request.ObserveConversation();
            else
                request.Finish(NpcPublicRequestOutcome.Conversation);
        }

        internal void ReleasePlayerDialogue(NpcDialoguePanelController panel)
        {
            if (_dialoguePanel != panel) return;
            if (_boundTurnId != 0 && HasDialogueRuntime && _boundSession != null && !_boundSession.IsDisposed)
                _dialogueRuntime.CancelPendingTurn(_boundDialogueNpc, _boundTurnId, _boundSession.CurrentSnapshot);
            if (_conversation != null && HasDialogueRuntime && _boundSession != null && !_boundSession.IsDisposed)
            {
                _conversation.Close(DialogueTime, false);
                if (_boundAgent != null && _boundAgent == AgentById(_boundDialogueNpc) &&
                    panel != null && panel.IsSelectionCurrent(_boundDialogueNpc))
                    StartEvaluation();
            }
            ClearBinding();
        }

        private (bool accepted, string notice) TryAdmitRequest(string npcId, long turnId, string key)
        {
            if (_boundTurnId != turnId || _boundDialogueNpc != npcId)
                return (false, "请求已拒绝：原对话已结束。");

            var driver = FindDriver(npcId);
            var navigation = driver?.RequestNavigation;
            if (!_isBound || driver == null || !driver.IsBound || navigation == null || !navigation.IsBound)
                return (false, "请求已拒绝：村民当前无法出发。");
            if (_requests.ContainsKey(npcId)) return (false, "请求已拒绝：已有赴约请求。");
            if (driver.IsRestingForRequest || !driver.CurrentActivity.HasValue)
                return (false, "请求已拒绝：村民正在休息或无法出发。");
            if (!NpcPublicPlaces.TryResolve(key, locationRegistry.Registry, out var target) || !navigation.CanReach(target))
                return (false, "请求已拒绝：目的地不可达。");

            YieldSlack(npcId);
            var label = NpcPublicPlaces.Labels[key];
            _requests.Add(npcId, new NpcPublicRequest(target, label, _boundSession.SimulationFrameIndex));
            _visitOwners[npcId] = (_conversation, turnId);
            return (true, "已接受：稍后前往" + label + "。");
        }

        private void OnDisable()
        {
            ShutdownBoundRuntime();
        }

        public bool TryBindIfPossible()
        {
            if (_isBound && ValidateBoundContext(out _, out _)) return true;
            if (_isBound) ShutdownBoundRuntime();
            if (worldRuntime == null || !worldRuntime.IsInitialized || worldRuntime.Session == null)
            {
                return RecordUnavailable("WorldRuntimeSession is not initialized.");
            }

            if (locationRegistry == null || !locationRegistry.IsInitialized)
            {
                var reason = locationRegistry == null
                    ? "LocationRegistryScene reference is missing."
                    : locationRegistry.InitializationError;
                return RecordUnavailable(reason ?? "LocationRegistryScene is unavailable.");
            }

            if (navMeshLoader == null)
            {
                return RecordUnavailable("VillageNavMeshLoader reference is missing.");
            }

            if (!navMeshLoader.isActiveAndEnabled)
            {
                return RecordUnavailable("VillageNavMeshLoader is disabled.");
            }

            if (!navMeshLoader.IsLoaded && !navMeshLoader.TryLoad(out var navLoadError))
            {
                return RecordUnavailable(navLoadError);
            }

            if (navigationConfig == null)
            {
                return RecordUnavailable("NpcNavigationConfig reference is missing.");
            }

            if (!navigationConfig.TryValidate(out var configError))
            {
                return RecordUnavailable(configError);
            }

            if (npcAgents == null || npcAgents.Length == 0)
            {
                return RecordUnavailable("At least one NpcRuntimeAgent is required.");
            }

            var seenIds = new HashSet<NpcId>();
            var definitions = new NpcDefinition[npcAgents.Length];
            for (var index = 0; index < npcAgents.Length; index++)
            {
                var agent = npcAgents[index];
                if (agent == null)
                {
                    return RecordUnavailable($"NpcRuntimeAgent entry [{index}] is missing.");
                }

                if (!agent.TryResolveDefinition(out var definition, out var definitionError))
                {
                    return RecordUnavailable($"{agent.name}: {definitionError}");
                }

                if (!seenIds.Add(definition.Id))
                {
                    return RecordUnavailable($"Duplicate NpcId '{definition.Id}' is registered.");
                }

                definitions[index] = definition;
            }

            for (var index = 0; index < npcAgents.Length; index++)
            {
                var agent = npcAgents[index];
                if (!agent.TryBindNavigation(navigationConfig, locationRegistry, navMeshLoader, worldRuntime, out var bindError))
                {
                    ShutdownBoundRuntime();
                    return RecordUnavailable($"{agent.name}: {bindError}");
                }
            }

            _anchorOccupancy.Clear();
            _boundSession = worldRuntime.Session;
            if (_dialogueWorldSession != null && !ReferenceEquals(_dialogueWorldSession, _boundSession))
                DisposeDialogueRuntime();
            Affinity = new NpcAffinityLedger(definitions);
            EnsureConversationDirector();
            _conversationDirector.Ledger = Affinity;
            var ids = Array.ConvertAll(definitions, d => d.Id.Value);
            _schedules = NpcSlackSchedule.Bind(ids, DialogueTime);
            _onCommitted = CommitTurn;
            _dialogueWorldSession = _boundSession;
            _lastConsumedSimulationFrameIndex = _boundSession.SimulationFrameIndex;
            LastConsumedSimulationDeltaSeconds = 0d;
            EnsureDialogueRuntime();
            _isBound = true;
            _initializationError = null;
            _failureReported = false;
            return true;
        }

        public bool TryIsContextHealthy(out NpcNavigationFailure failure)
        {
            if (navigationConfig == null || !navigationConfig.TryValidate(out _))
            {
                failure = NpcNavigationFailure.InvalidConfiguration;
                return false;
            }

            if (worldRuntime == null || !worldRuntime.IsInitialized || worldRuntime.Session == null || worldRuntime.Session.IsDisposed)
            {
                failure = NpcNavigationFailure.WorldRuntimeUnavailable;
                return false;
            }

            if (locationRegistry == null || !locationRegistry.IsInitialized)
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

        internal bool ApplySimulationFrameForTests(long frameIndex, double simulationDeltaSeconds,
            double unscaledFrameSeconds, bool isPaused)
        {
            if (!_isBound || frameIndex <= _lastConsumedSimulationFrameIndex)
            {
                return false;
            }

            _lastConsumedSimulationFrameIndex = frameIndex;
            ConsumeSimulationFrame(simulationDeltaSeconds, unscaledFrameSeconds, isPaused, advanceSocial: false);
            return true;
        }

        internal void ShutdownForTests()
        {
            ShutdownBoundRuntime();
        }

        internal void UnbindForTests(NpcNavigationFailure failure)
        {
            UnbindWithFailure(failure);
        }

        private bool ValidateBoundContext(out WorldRuntimeSession session, out NpcNavigationFailure failure)
        {
            session = worldRuntime != null ? worldRuntime.Session : null;
            if (!TryIsContextHealthy(out failure))
            {
                return false;
            }

            if (_boundSession == null || !ReferenceEquals(_boundSession, session))
            {
                failure = NpcNavigationFailure.WorldRuntimeUnavailable;
                return false;
            }

            return true;
        }

        private void ConsumeSimulationFrame(double simulationDeltaSeconds, double unscaledFrameSeconds, bool isPaused, bool advanceSocial)
        {
            LastConsumedSimulationDeltaSeconds = simulationDeltaSeconds;
            if (isPaused)
            {
                CheckJourneysBeforeMovement(DialogueTime);
                ReleaseDueHolds(DialogueTime);
                AdvanceRequests(simulationDeltaSeconds, advance: false, beforeNavigation: true);
                for (var index = 0; index < npcAgents.Length; index++)
                {
                    npcAgents[index]?.NavigationRuntime?.TickPaused();
                }

                return;
            }

            if (!navigationConfig.TryValidateSimulationDelta(simulationDeltaSeconds, out var deltaFailure))
            {
                for (var index = 0; index < npcAgents.Length; index++)
                {
                    npcAgents[index]?.NavigationRuntime?.HandleInvalidSimulation(deltaFailure);
                }

                CheckJourneysBeforeMovement(DialogueTime, true);
                ReleaseDueHolds(DialogueTime);
                AdvanceRequests(0d, advance: false, beforeNavigation: false);
                return;
            }

            CheckJourneysBeforeMovement(DialogueTime);
            ReleaseDueHolds(DialogueTime);
            AdvanceRequests(simulationDeltaSeconds, advance: false, beforeNavigation: true);
            for (var index = 0; index < npcAgents.Length; index++)
            {
                npcAgents[index]?.NavigationRuntime?.TickSimulation(simulationDeltaSeconds, unscaledFrameSeconds);
            }

            AdvanceRequests(simulationDeltaSeconds, advance: true, beforeNavigation: false);
            if (advanceSocial)
            {
                AdvanceSocialConversations(simulationDeltaSeconds, true);
            }
        }

        private void AdvanceRequests(double seconds, bool advance, bool beforeNavigation)
        {
            if (_requests.Count == 0) return;
            EnsureRoutineDriverArray();
            for (var i = 0; i < _npcIdCache.Length; i++)
            {
                var npcId = _npcIdCache[i];
                if (npcId == null || !_requests.TryGetValue(npcId, out var request)) continue;

                var driver = _routineDrivers[i];
                var navigation = driver != null ? driver.RequestNavigation : null;
                if (driver == null || !driver.IsBound || navigation == null || !navigation.IsBound)
                    request.Finish(NpcPublicRequestOutcome.Unavailable);
                else if (request.NavigationRevision != 0 && (navigation.Revision != request.NavigationRevision ||
                         navigation.TargetAnchorId != request.Target))
                    request.Finish(NpcPublicRequestOutcome.NavigationReplaced);
                else if (beforeNavigation && (!driver.RefreshRequestRoutine() || driver.IsRestingForRequest))
                    request.Finish(NpcPublicRequestOutcome.Resting);
                else if (request.NavigationRevision != 0 &&
                         (navigation.State == NpcNavigationState.Failed || navigation.State == NpcNavigationState.Cancelled))
                    request.Finish(NpcPublicRequestOutcome.NavigationFailed);

                if (advance && request.Phase != NpcPublicRequestPhase.Finished)
                {
                    var busy = _dialogueRuntime.GetPendingRequestId(npcId) != 0 ||
                               _conversationDirector?.IsInConversation(npcId) == true;
                    if (request.Advance(LastConsumedSimulationFrameIndex, seconds, busy, navigation.State))
                    {
                        if (!driver.TryBeginRequestHold())
                            request.Finish(NpcPublicRequestOutcome.Unavailable);
                        else if (!navigation.TryMoveTo(request.Target, request.AllowsSharedArrival, allowsNpcDetour: true))
                            request.Finish(NpcPublicRequestOutcome.NavigationFailed);
                        else
                            request.StartTravel(navigation.Revision);
                    }
                }

                if (request.Phase == NpcPublicRequestPhase.Finished)
                    FinishRequest(npcId, request, driver, navigation);
            }
        }

        private void FinishRequest(string npcId, NpcPublicRequest request, NpcRoutineDriver driver,
            NpcNavigationRuntime navigation)
        {
            if (_visitOwners.TryGetValue(npcId, out var owner))
            {
                _visitOwners.Remove(npcId);
                if (request.Outcome == NpcPublicRequestOutcome.Completed)
                    owner.conversation.CompletedVisit(owner.id, DialogueTime);
            }
            _requests.Remove(npcId);
            var ownsNavigation = request.NavigationRevision != 0 && navigation != null &&
                                 navigation.Revision == request.NavigationRevision &&
                                 navigation.TargetAnchorId == request.Target;
            if (ownsNavigation && request.Outcome != NpcPublicRequestOutcome.Completed) navigation.TryCancel();
            var replaced = request.NavigationRevision != 0 && navigation != null && !ownsNavigation;
            driver?.EndRequestHold(resumeNavigation: !replaced);
            var result = request.Outcome switch
            {
                NpcPublicRequestOutcome.Completed => "请求已完成",
                NpcPublicRequestOutcome.Resting => "请求已取消：村民需要休息",
                NpcPublicRequestOutcome.Conversation => "请求已取消：开始新的交谈",
                NpcPublicRequestOutcome.NavigationReplaced => "请求已取消：导航已被替换",
                NpcPublicRequestOutcome.TravelTimeout => "请求失败：行走超时",
                NpcPublicRequestOutcome.Unavailable => "请求失败：村民暂不可用",
                _ => "请求失败：未能抵达"
            };
            _dialogueRuntime?.AppendRequestNotice(npcId, result + "（" + request.Label + "）。",
                _boundSession.CurrentSnapshot);
        }

        private void EnsureDialogueRuntime()
        {
            if (_dialogueRuntime == null || _dialogueRuntime.IsDisposed)
            {
                _dialogueSettings ??= DialogueProviderSettings.CaptureAsync(Application.persistentDataPath);
                if (!_dialogueSettings.IsCompleted) return;
                _dialogueRuntime = _dialogueSettings.GetAwaiter().GetResult().CreateRuntime();
            }
        }

        private void DisposeDialogueRuntime()
        {
            if (_dialogueRuntime != null)
            {
                _dialogueRuntime.Dispose();
                _dialogueRuntime = null;
            }
        }

        private void EnsureConversationDirector()
        {
            if (_conversationDirector == null)
            {
                _lineSource = _lineSource ?? new MockNpcConversationLineSource();
                _conversationDirector = new NpcSocialConversationDirector(_lineSource, _socialConfig) { Ledger = Affinity };
            }
        }

        private void EnsureRoutineDriverArray()
        {
            var count = npcAgents.Length;
            if (_routineDrivers.Length != count || _lastActivityPhases.Length != count ||
                _npcIdCache.Length != count || _displayNameCache.Length != count ||
                _occupationCache.Length != count || _candidatePool.Length != count)
            {
                _routineDrivers = new NpcRoutineDriver[count];
                _lastActivityPhases = new NpcActivityPhase[count];
                _npcIdCache = new string[count];
                _displayNameCache = new string[count];
                _occupationCache = new string[count];
                _candidatePool = new NpcSocialCandidate[count];
                _driversById.Clear();
                if (_candidates.Capacity < count)
                {
                    _candidates.Capacity = count;
                }

                _candidates.Clear();
                for (var index = 0; index < count; index++)
                {
                    _lastActivityPhases[index] = NpcActivityPhase.Idle;
                    var agent = npcAgents[index];
                    _routineDrivers[index] = agent != null ? agent.GetComponent<NpcRoutineDriver>() : null;
                    _candidatePool[index] = new NpcSocialCandidate();
                    if (agent != null && agent.HasResolvedDefinition)
                    {
                        _npcIdCache[index] = agent.NpcId.Value;
                        _displayNameCache[index] = agent.Definition.DisplayName;
                        _occupationCache[index] = agent.Definition.Occupation.ToString();
                        if (_routineDrivers[index] != null)
                        {
                            _driversById[_npcIdCache[index]] = _routineDrivers[index];
                        }

                        _candidates.Add(_candidatePool[index]);
                    }
                }
            }
        }

        private void AdvanceSocialConversations(double simulationDeltaSeconds, bool live = false)
        {
            if (!_isBound || _boundSession == null)
            {
                return;
            }

            EnsureDialogueRuntime();
            if (_dialogueRuntime == null) return;
            EnsureConversationDirector();
            EnsureRoutineDriverArray();

            if (simulationDeltaSeconds <= 0d)
            {
                return;
            }

            _socialNowSeconds = live ? DialogueTime : _socialNowSeconds + simulationDeltaSeconds;
            BuildCandidates();
            if (live) CheckArrivals(_socialNowSeconds);
            DetectArrivals();
            if (live) CheckSlack(_socialNowSeconds);
            _socialTickResult.Clear();
            _conversationDirector.Advance(_socialNowSeconds, simulationDeltaSeconds, _candidates, _socialTickResult);
            ApplySocialTick();
            if (live) ResumeFinishedJourneys();
        }

        private void BuildCandidates()
        {
            for (var index = 0; index < npcAgents.Length; index++)
            {
                var agent = npcAgents[index];
                if (agent == null)
                {
                    continue;
                }

                var candidate = _candidatePool[index];
                if (candidate == null)
                {
                    continue;
                }

                var driver = _routineDrivers[index];
                var npcId = _npcIdCache[index];
                if (string.IsNullOrEmpty(npcId))
                {
                    if (!agent.HasResolvedDefinition)
                    {
                        continue;
                    }

                    npcId = agent.NpcId.Value;
                    _npcIdCache[index] = npcId;
                    _displayNameCache[index] = agent.Definition.DisplayName;
                    _occupationCache[index] = agent.Definition.Occupation.ToString();
                    if (driver != null)
                    {
                        _driversById[npcId] = driver;
                    }

                    if (!_candidates.Contains(candidate))
                    {
                        _candidates.Add(candidate);
                    }
                }

                var position = agent.NavigationRuntime != null ? agent.NavigationRuntime.CurrentPosition : Vector3.zero;
                var doing = driver != null && driver.AtRoutineTarget && !driver.BoundaryDue(_socialNowSeconds);
                var activity = driver != null ? driver.CurrentActivity : null;
                var resting = activity == NpcActivityKind.HomeRest || activity == NpcActivityKind.LeaveRest;
                var social = driver != null ? driver.CurrentNeeds.Social : 100f;
                candidate.NpcId = npcId;
                candidate.DisplayName = _displayNameCache[index];
                candidate.Occupation = _occupationCache[index];
                candidate.X = position.x;
                candidate.Z = position.z;
                candidate.IsDoing = doing;
                candidate.IsResting = resting;
                candidate.Social = social;
                candidate.Slacking = driver != null && driver.Slacking;
                candidate.StoppedForInvite = driver != null && driver.AwayForChat &&
                    (driver.RequestNavigation.State == NpcNavigationState.Cancelled ||
                     driver.RequestNavigation.State == NpcNavigationState.Arrived);
                candidate.Fatigue = driver != null ? driver.CurrentNeeds.Fatigue : 0;
                candidate.ExternallyBusy = _boundDialogueNpc == npcId || _dialogueRuntime.GetPendingRequestId(npcId) != 0;
                candidate.RequestBusy = _requests.ContainsKey(npcId);
            }
        }

        private void DetectArrivals()
        {
            for (var index = 0; index < npcAgents.Length; index++)
            {
                var driver = _routineDrivers[index];
                var phase = driver != null && driver.IsBound ? driver.CurrentPhase : NpcActivityPhase.Idle;
                if (phase == NpcActivityPhase.Doing && _lastActivityPhases[index] != NpcActivityPhase.Doing)
                {
                    _conversationDirector.RequestEvaluationNow();
                }

                _lastActivityPhases[index] = phase;
            }
        }

        private void ApplySocialTick()
        {
            var timestamp = _boundSession != null ? _boundSession.CurrentSnapshot : default;

            for (var index = 0; index < _socialTickResult.Holds.Count; index++)
            {
                var hold = _socialTickResult.Holds[index];
                ApplyHold(hold.NpcA, hold.Kind == NpcSocialHoldKind.Begin);
                ApplyHold(hold.NpcB, hold.Kind == NpcSocialHoldKind.Begin);
            }

            if (_dialogueRuntime == null || _dialogueRuntime.IsDisposed)
            {
                return;
            }

            for (var index = 0; index < _socialTickResult.Lines.Count; index++)
            {
                var line = _socialTickResult.Lines[index];
                if (line.Success && line.Response != null)
                {
                    _dialogueRuntime.AppendNpcConversationLine(
                        line.SpeakerNpcId, line.SpeakerDisplayName,
                        line.ListenerNpcId, line.ListenerDisplayName,
                        line.Response, line.ProviderId, line.ProviderKind, timestamp);
                }
                else
                {
                    _dialogueRuntime.AppendNpcConversationFailure(
                        line.SpeakerNpcId, line.SpeakerDisplayName,
                        line.ListenerNpcId, line.ListenerDisplayName,
                        line.FailureKind, line.FailureReason, line.ProviderId, line.ProviderKind, timestamp);
                }
            }
        }

        private void ApplyHold(string npcId, bool begin)
        {
            var driver = FindDriver(npcId);
            if (driver == null)
            {
                return;
            }

            if (begin)
            {
                driver.BeginConversationHold();
            }
            else
            {
                driver.EndConversationHold();
            }
        }

        private NpcRoutineDriver FindDriver(string npcId)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                return null;
            }

            if (_driversById.TryGetValue(npcId, out var cached) && cached != null)
            {
                return cached;
            }

            for (var index = 0; index < npcAgents.Length; index++)
            {
                var agent = npcAgents[index];
                if (agent != null && agent.HasResolvedDefinition && agent.NpcId.Value == npcId)
                {
                    var driver = agent.GetComponent<NpcRoutineDriver>();
                    _driversById[npcId] = driver;
                    return driver;
                }
            }

            return null;
        }

        private void ResetSocialState()
        {
            ClearJourneys();
            if (_routineDrivers != null)
            {
                for (var index = 0; index < _routineDrivers.Length; index++)
                {
                    _routineDrivers[index]?.EndConversationHold();
                    _routineDrivers[index]?.EndSlack();
                }
            }

            _schedules = Array.Empty<NpcSlackSchedule>();
            if (_conversationDirector != null) _conversationDirector.Ledger = null;
            _conversationDirector?.Reset();
            _socialTickResult.Clear();
            _candidates.Clear();
            _candidatePool = Array.Empty<NpcSocialCandidate>();
            _driversById.Clear();
            _routineDrivers = Array.Empty<NpcRoutineDriver>();
            _lastActivityPhases = Array.Empty<NpcActivityPhase>();
            _socialNowSeconds = 0d;
        }

        public void ReplaceDialogueRuntimeForTests(ILLMProvider provider, ILLMDelay delay = null, LLMDialogueOptions options = null)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            ClearBinding();
            InvalidateEvaluation();
            DisposeDialogueRuntime();
            _dialogueRuntime = new DialogueRuntime(provider, options ?? new LLMDialogueOptions(), delay ?? new TaskDelayLLMDelay());
        }

        internal void ReplaceConversationLineSourceForTests(INpcConversationLineSource source, NpcSocialConversationConfig config = null)
        {
            ClearJourneys();
            foreach (var driver in _routineDrivers) driver?.EndConversationHold();
            _lineSource = source ?? _lineSource;
            _socialConfig = config ?? _socialConfig;
            _conversationDirector = new NpcSocialConversationDirector(_lineSource, _socialConfig) { Ledger = Affinity };
        }

        internal double SocialNowSecondsForTests => _socialNowSeconds;

        internal IReadOnlyList<NpcSocialCandidate> CandidateBufferForTests => _candidates;

        internal void AdvanceSocialFrameForTests(double simulationDeltaSeconds)
        {
            AdvanceSocialConversations(simulationDeltaSeconds);
        }
        internal void AdvanceSocialWithCandidatesForTests(double deltaSeconds, IReadOnlyList<NpcSocialCandidate> candidates)
        {
            EnsureDialogueRuntime();
            EnsureConversationDirector();
            EnsureRoutineDriverArray();
            _socialNowSeconds += deltaSeconds;
            _socialTickResult.Clear();
            _conversationDirector.Advance(_socialNowSeconds, deltaSeconds, candidates, _socialTickResult);
            ApplySocialTick();
        }

        internal void ForceActiveConversationForTests(string npcA, string npcB)
        {
            EnsureDialogueRuntime();
            EnsureConversationDirector();
            EnsureRoutineDriverArray();
            _conversationDirector.ForceActiveForTests(npcA, npcB, _socialNowSeconds);
            ApplyHold(npcA, true);
            ApplyHold(npcB, true);
        }
        private void ShutdownBoundRuntime(bool preserveDialogue = false)
        {
            foreach (var pair in _requests) FindDriver(pair.Key)?.EndRequestHold(resumeNavigation: false);
            _requests.Clear();
            _visitOwners.Clear();
            ClearBinding();
            InvalidateEvaluation();
            ResetSocialState();
            Affinity = null;
            _lastSilenceFrame = long.MinValue;
            if (npcAgents != null)
            {
                for (var index = npcAgents.Length - 1; index >= 0; index--)
                {
                    var runtime = npcAgents[index]?.NavigationRuntime;
                    if (runtime != null && runtime.IsConfigured)
                    {
                        runtime.Shutdown();
                    }
                }
            }

            _anchorOccupancy.Clear();
            _boundSession = null;
            _lastConsumedSimulationFrameIndex = long.MinValue;
            LastConsumedSimulationDeltaSeconds = 0d;
            if (!preserveDialogue)
            {
                DisposeDialogueRuntime();
                _dialogueWorldSession = null;
            }

            _isBound = false;
        }

        private void UnbindWithFailure(NpcNavigationFailure failure)
        {
            // A local navigation failure can still be reported to the current dialogue history.
            // A replaced or disposed world session instead tears down the old history and scheduler.
            var preserveDialogue = _requests.Count != 0 && _boundSession != null &&
                !_boundSession.IsDisposed && worldRuntime != null &&
                ReferenceEquals(_boundSession, worldRuntime.Session);
            if (preserveDialogue)
            {
                foreach (var pair in _requests)
                {
                    _dialogueRuntime?.AppendRequestNotice(pair.Key,
                        "请求失败：导航暂不可用（" + pair.Value.Label + "）。", _boundSession.CurrentSnapshot);
                }

                ReleasePlayerDialogue(_dialoguePanel);
            }

            ShutdownBoundRuntime(preserveDialogue);
            for (var index = 0; index < npcAgents.Length; index++)
            {
                var runtime = npcAgents[index]?.NavigationRuntime;
                if (runtime != null && runtime.IsConfigured)
                {
                    runtime.HandleContextUnavailable(failure);
                }
            }

            _initializationError = failure.ToString();
            if (!_failureReported)
            {
                _failureReported = true;
                Debug.LogWarning($"[NpcSimulationCoordinator] Runtime unavailable: {failure}.", this);
            }
        }

        private bool RecordUnavailable(string message)
        {
            _initializationError = string.IsNullOrEmpty(message) ? "NPC simulation is unavailable." : message;
            _isBound = false;
            if (!_failureReported)
            {
                _failureReported = true;
                Debug.LogWarning($"[NpcSimulationCoordinator] {_initializationError}", this);
            }

            return false;
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }
}
