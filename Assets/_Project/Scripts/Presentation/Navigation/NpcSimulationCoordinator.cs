using System;
using System.Collections.Generic;
using Hearthvale.Agents;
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

            _isBound = false;
            _boundSession = null;
            _lastConsumedSimulationFrameIndex = long.MinValue;
        }

        private void Update()
        {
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

            ConsumeSimulationFrame(session.LastSimulationDeltaSeconds, unscaledDelta, snapshot.IsPaused);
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
            ConsumeSimulationFrame(simulationDeltaSeconds, unscaledFrameSeconds, isPaused);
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

        private void ConsumeSimulationFrame(double simulationDeltaSeconds, double unscaledFrameSeconds, bool isPaused)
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
