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
    public sealed class NpcSimulationCoordinator : MonoBehaviour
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

        private void OnDisable()
        {
            ShutdownBoundRuntime();
        }

        public bool TryBindIfPossible()
        {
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

                return;
            }

            for (var index = 0; index < npcAgents.Length; index++)
            {
                npcAgents[index]?.NavigationRuntime?.TickSimulation(simulationDeltaSeconds, unscaledFrameSeconds);
            }

            if (advanceSocial)
            {
                AdvanceSocialConversations(simulationDeltaSeconds);
            }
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
                _conversationDirector = new NpcSocialConversationDirector(_lineSource, _socialConfig);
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

        private void AdvanceSocialConversations(double simulationDeltaSeconds)
        {
            if (!_isBound || _boundSession == null)
            {
                return;
            }

            EnsureDialogueRuntime();
            if (_dialogueRuntime == null) return;
            EnsureConversationDirector();
            EnsureRoutineDriverArray();

            if (simulationDeltaSeconds < 0d)
            {
                return;
            }

            _socialNowSeconds += simulationDeltaSeconds;
            BuildCandidates();
            DetectArrivals();
            _socialTickResult.Clear();
            _conversationDirector.Advance(_socialNowSeconds, simulationDeltaSeconds, _candidates, _socialTickResult);
            ApplySocialTick();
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
                var doing = driver != null && driver.IsBound && driver.CurrentPhase == NpcActivityPhase.Doing;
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
                candidate.ExternallyBusy = _dialogueRuntime.GetPendingRequestId(npcId) != 0;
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
            if (_routineDrivers != null)
            {
                for (var index = 0; index < _routineDrivers.Length; index++)
                {
                    _routineDrivers[index]?.EndConversationHold();
                }
            }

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

            DisposeDialogueRuntime();
            _dialogueRuntime = new DialogueRuntime(provider, options ?? new LLMDialogueOptions(), delay ?? new TaskDelayLLMDelay());
        }

        internal void ReplaceConversationLineSourceForTests(INpcConversationLineSource source, NpcSocialConversationConfig config = null)
        {
            _lineSource = source ?? _lineSource;
            _socialConfig = config ?? _socialConfig;
            _conversationDirector = new NpcSocialConversationDirector(_lineSource, _socialConfig);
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
        private void ShutdownBoundRuntime()
        {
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
            ResetSocialState();
            DisposeDialogueRuntime();
            _isBound = false;
        }

        private void UnbindWithFailure(NpcNavigationFailure failure)
        {
            ShutdownBoundRuntime();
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
