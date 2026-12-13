using System;
using System.Collections.Generic;
using Hearthvale.Core.WorldTime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.World
{
    public sealed class WorldBootstrap : MonoBehaviour
    {
        private static readonly Dictionary<int, WorldBootstrap> SceneOwners =
            new Dictionary<int, WorldBootstrap>();

        [SerializeField] private WorldTimeConfig worldTimeConfig;
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private MonoBehaviour runtimeDebugView;

        private WorldRuntimeSession _session;
        private bool _ownsSceneOwnerSlot;
        private int _sceneHandle;
        private string _initializationError;

        public WorldTimeConfig WorldTimeConfig => worldTimeConfig;
        public DayNightCycle DayNightCycle => dayNightCycle;
        public IWorldRuntimeDebugView RuntimeDebugView => runtimeDebugView as IWorldRuntimeDebugView;
        public WorldRuntimeSession Session => _session;
        public bool IsInitialized => _session != null && !_session.IsDisposed;
        public string InitializationError => _initializationError;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSceneOwners()
        {
            SceneOwners.Clear();
        }

        private void OnEnable()
        {
            _initializationError = null;
            TryInitializeRuntime();
        }

        private void Update()
        {
            if (!IsInitialized)
            {
                return;
            }

            if (SceneManager.sceneCount != 1)
            {
                FailActiveRuntime(
                    "unsupported-scene-combination",
                    $"WorldBootstrap supports one independent Village scene only; active scene count={SceneManager.sceneCount}.");
                return;
            }

            try
            {
                _session.Advance(Time.unscaledDeltaTime);
            }
            catch (TimePublicationException exception)
            {
                Debug.LogException(exception, this);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                if (IsInitialized)
                {
                    dayNightCycle.ApplyAuthoritative(_session.CurrentSnapshot);
                }
            }
        }

        private void OnDisable()
        {
            StopRuntime();
            ReleaseSceneOwnerSlot();
        }

        public bool TryInitializeRuntime()
        {
            if (IsInitialized)
            {
                return false;
            }

            if (!TryResolveSceneOwner(out var ownerFailure))
            {
                SetInitializationFailure("owner", ownerFailure);
                return false;
            }

            if (!ValidateSceneConfiguration(out var sceneFailure))
            {
                SetInitializationFailure("scene", sceneFailure);
                return false;
            }

            if (worldTimeConfig == null)
            {
                SetInitializationFailure("worldTimeConfig", "WorldTimeConfig reference is missing.");
                return false;
            }

            if (!worldTimeConfig.TryValidate(out var configField, out var configFailure))
            {
                SetInitializationFailure(configField, configFailure);
                return false;
            }

            if (dayNightCycle == null)
            {
                SetInitializationFailure("dayNightCycle", "DayNightCycle reference is missing.");
                return false;
            }

            if (runtimeDebugView == null)
            {
                SetInitializationFailure("runtimeDebugView", "RuntimeDebugUI reference is missing.");
                return false;
            }

            if (!(runtimeDebugView is IWorldRuntimeDebugView debugView))
            {
                SetInitializationFailure(
                    "runtimeDebugView",
                    $"RuntimeDebugUI reference '{GetPath(runtimeDebugView.transform)}' does not implement IWorldRuntimeDebugView.");
                return false;
            }

            if (!debugView.TryValidateConfiguration(out var viewField, out var viewFailure))
            {
                SetInitializationFailure(viewField, viewFailure);
                return false;
            }

            if (!dayNightCycle.Initialize(worldTimeConfig, out var dayNightFailure))
            {
                SetInitializationFailure("dayNightCycle", dayNightFailure);
                return false;
            }

            WorldRuntimeSession newSession = null;
            try
            {
                newSession = new WorldRuntimeSession(worldTimeConfig);
                dayNightCycle.ApplyAuthoritative(newSession.CurrentSnapshot);
                if (!TryClaimSceneOwner(out var claimFailure))
                {
                    newSession.Dispose();
                    dayNightCycle.Shutdown();
                    SetInitializationFailure("owner", claimFailure);
                    return false;
                }

                debugView.Initialize(newSession, dayNightCycle);
                _session = newSession;
                _initializationError = null;
                return true;
            }
            catch (Exception exception)
            {
                try
                {
                    debugView.Shutdown();
                }
                catch (Exception shutdownException)
                {
                    Debug.LogException(shutdownException, this);
                }

                newSession?.Dispose();
                _session = null;
                dayNightCycle.Shutdown();
                ReleaseSceneOwnerSlot();
                SetInitializationFailure("runtime-session", exception.Message);
                return false;
            }
        }

        private bool TryResolveSceneOwner(out string failure)
        {
            var scene = gameObject.scene;
            if (!scene.IsValid())
            {
                failure = "WorldBootstrap must belong to a valid loaded scene.";
                return false;
            }

            var candidates = new List<WorldBootstrap>();
            var sceneRoots = scene.GetRootGameObjects();
            for (var rootIndex = 0; rootIndex < sceneRoots.Length; rootIndex++)
            {
                var sceneBootstraps = sceneRoots[rootIndex].GetComponentsInChildren<WorldBootstrap>(true);
                for (var componentIndex = 0; componentIndex < sceneBootstraps.Length; componentIndex++)
                {
                    var candidate = sceneBootstraps[componentIndex];
                    if (candidate != null && candidate.enabled && candidate.gameObject.activeInHierarchy)
                    {
                        candidates.Add(candidate);
                    }
                }
            }

            candidates.Sort(CompareBootstrapOwnershipOrder);
            if (candidates.Count == 0 || candidates[0] != this)
            {
                var ownerPath = candidates.Count > 0 ? GetPath(candidates[0].transform) : "<none>";
                failure = $"Duplicate WorldBootstrap rejected; deterministic owner is '{ownerPath}'.";
                return false;
            }

            if (SceneOwners.TryGetValue(scene.handle, out var existing) && existing != null && existing != this)
            {
                if (existing.isActiveAndEnabled)
                {
                    failure = $"Another WorldBootstrap already owns this scene at '{GetPath(existing.transform)}'.";
                    return false;
                }

                SceneOwners.Remove(scene.handle);
            }

            failure = null;
            return true;
        }

        private bool TryClaimSceneOwner(out string failure)
        {
            if (!TryResolveSceneOwner(out failure))
            {
                return false;
            }

            var scene = gameObject.scene;
            SceneOwners[scene.handle] = this;
            _sceneHandle = scene.handle;
            _ownsSceneOwnerSlot = true;
            return true;
        }

        private void ReleaseSceneOwnerSlot()
        {
            if (_ownsSceneOwnerSlot && SceneOwners.TryGetValue(_sceneHandle, out var owner) && owner == this)
            {
                SceneOwners.Remove(_sceneHandle);
            }

            _ownsSceneOwnerSlot = false;
        }

        private static bool ValidateSceneConfiguration(out string failure)
        {
            if (SceneManager.sceneCount != 1)
            {
                failure =
                    $"Unsupported additive scene combination: WorldBootstrap supports one independent Village scene only; active scene count={SceneManager.sceneCount}.";
                return false;
            }

            failure = null;
            return true;
        }

        private void StopRuntime()
        {
            try
            {
                RuntimeDebugView?.Shutdown();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            var session = _session;
            _session = null;
            try
            {
                session?.Dispose();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            if (dayNightCycle != null)
            {
                dayNightCycle.Shutdown();
            }
        }


        private void FailActiveRuntime(string fieldName, string message)
        {
            if (!IsInitialized)
            {
                return;
            }

            StopRuntime();
            ReleaseSceneOwnerSlot();
            SetInitializationFailure(fieldName, message);
        }

        private void SetInitializationFailure(string fieldName, string message)
        {
            _initializationError = message;
            try
            {
                RuntimeDebugView?.ShowInitializationFailure(fieldName, message);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            Debug.LogError(
                $"[WorldBootstrap] Initialization failed at '{GetPath(transform)}', field '{fieldName}': {message}",
                this);
        }

        private static int CompareBootstrapOwnershipOrder(WorldBootstrap left, WorldBootstrap right)
        {
            var pathComparison = string.CompareOrdinal(GetPath(left.transform), GetPath(right.transform));
            if (pathComparison != 0)
            {
                return pathComparison;
            }

            return left.GetInstanceID().CompareTo(right.GetInstanceID());
        }

        private static string GetPath(Transform transform)
        {
            if (transform == null)
            {
                return "<missing>";
            }

            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }
    }
}
