using System;
using System.Collections.Generic;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Player;
using UnityEngine;

namespace Hearthvale.Presentation.CameraSystem
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-20)]
    public sealed class CameraSystemController : MonoBehaviour
    {
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private CameraInputReader cameraInputReader;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private RuntimeModeUI runtimeModeUI;
        [SerializeField] private NpcSimulationCoordinator npcSimulationCoordinator;

        private readonly CameraModeStateMachine _stateMachine = new CameraModeStateMachine();
        private readonly List<Transform> _occlusionTargets = new List<Transform>();
        private readonly List<Transform> _lastNpcTargets = new List<Transform>();
        private ObserverCameraPose? _lastObserverPose;
        private bool _initialized;
        private bool _failed;

        public event Action<CameraMode, CameraTransitionPhase> StateChanged;

        public bool IsInitialized => _initialized && !_failed;
        public bool InitializationFailed => _failed;
        public CameraMode CurrentMode => _stateMachine.CurrentMode;
        public CameraTransitionPhase Phase => _stateMachine.Phase;
        public bool IsTransitioning => _stateMachine.IsTransitioning;
        public string InitializationError { get; private set; }
        public CameraRigController Rig => cameraRig;
        public CameraInputReader InputReader => cameraInputReader;
        public PlayerController Player => playerController;

        private void OnEnable()
        {
            if (_initialized && !_failed)
            {
                cameraInputReader.SetModeControlEnabled(true);
                ApplyCurrentModeAuthority();
                NotifyStateChanged();
                return;
            }

            TryInitialize();
        }

        private void Update()
        {
            if (!IsInitialized)
            {
                return;
            }

            if (cameraInputReader.TryConsumeToggleRequest())
            {
                RequestToggle();
            }

            var observerInput = _stateMachine.Phase == CameraTransitionPhase.StableObserver
                ? cameraInputReader.ReadObserverInput()
                : default;
            cameraRig.SetObserverInput(observerInput);
            SyncOcclusionTargets();
        }

        /// <summary>
        /// Feeds the current NPC transforms (player + every NPC) to the occlusion fade so it can fade
        /// occluders for all visible characters in every mode. The coordinator is optional; when it is
        /// missing or not yet bound this safely degrades to player-only fading. Rebuilds only when the
        /// agent count/references change, so steady frames allocate nothing here.
        /// </summary>
        private void SyncOcclusionTargets()
        {
            if (cameraRig == null || npcSimulationCoordinator == null)
            {
                return;
            }

            var agents = npcSimulationCoordinator.Agents;
            var count = agents == null ? 0 : agents.Count;
            var changed = count != _lastNpcTargets.Count;
            if (!changed)
            {
                for (var index = 0; index < count; index++)
                {
                    var agentTransform = agents[index] != null ? agents[index].transform : null;
                    if (!ReferenceEquals(agentTransform, _lastNpcTargets[index]))
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed)
            {
                return;
            }

            _lastNpcTargets.Clear();
            _occlusionTargets.Clear();
            for (var index = 0; index < count; index++)
            {
                var agentTransform = agents[index] != null ? agents[index].transform : null;
                _lastNpcTargets.Add(agentTransform);
                if (agentTransform != null)
                {
                    _occlusionTargets.Add(agentTransform);
                }
            }

            cameraRig.SetOcclusionTargets(_occlusionTargets);
        }

        public bool TryInitialize()
        {
            if (_initialized && !_failed)
            {
                return true;
            }

            _failed = false;
            InitializationError = null;
            if (cameraRig == null || cameraInputReader == null || playerController == null)
            {
                return FailInitialization(
                    "references",
                    "CameraRigController, CameraInputReader and PlayerController are required.");
            }

            if (!cameraRig.TryInitialize(cameraRig.Config, playerController.transform, out var rigError))
            {
                return FailInitialization("cameraRig", rigError);
            }

            if (!cameraInputReader.TryInitialize(out var inputError))
            {
                return FailInitialization("cameraInputReader", inputError);
            }

            cameraRig.TransitionFinished -= HandleTransitionFinished;
            cameraRig.TransitionFinished += HandleTransitionFinished;
            cameraInputReader.ApplicationFocusChanged -= HandleApplicationFocusChanged;
            cameraInputReader.ApplicationFocusChanged += HandleApplicationFocusChanged;
            _stateMachine.Reset(CameraMode.Resident);
            _lastObserverPose = null;
            _initialized = true;
            _failed = false;
            cameraInputReader.SetObserverInputEnabled(false);
            cameraInputReader.SetModeControlEnabled(true);
            playerController.SetControlEnabled(true);
            runtimeModeUI?.Initialize(this);
            SyncOcclusionTargets();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log(
                "[CameraSystemController] Initialized mode=" + CurrentMode +
                " camera=" + cameraRig.TargetCamera.transform.position.ToString("F2") +
                " player=" + playerController.transform.position.ToString("F2") + ".",
                this);
#endif
            NotifyStateChanged();
            return true;
        }

        public bool RequestToggle()
        {
            if (!IsInitialized)
            {
                return false;
            }

            if (!_stateMachine.TryBeginToggle(out var sourceMode, out var targetMode))
            {
                return false;
            }

            cameraInputReader.SetObserverInputEnabled(false);
            playerController.SetControlEnabled(false);
            if (sourceMode == CameraMode.Resident && targetMode == CameraMode.Observer)
            {
                var targetPose = _lastObserverPose ?? cameraRig.Config.CreateOverviewPose();
                cameraRig.BeginEnteringObserver(targetPose);
            }
            else if (sourceMode == CameraMode.Observer && targetMode == CameraMode.Resident)
            {
                _lastObserverPose = cameraRig.CurrentObserverPose;
                cameraRig.BeginReturningResident();
            }
            else
            {
                _stateMachine.AbortTransition();
                return false;
            }

            NotifyStateChanged();
            return true;
        }

        /// <summary>
        /// Explicit command used by the roster UI to focus the observation camera once onto a world
        /// point (for example an NPC's position). Only honored in stable observer mode. The camera
        /// system deliberately receives only a world coordinate and never depends on the NPC domain.
        /// On success the focused pose becomes the session's last observer pose so exiting and
        /// re-entering observer mode restores it (D-026 semantics).
        /// </summary>
        public bool TryRequestObserverFocus(Vector3 worldPoint, out string reason)
        {
            reason = null;
            if (!IsInitialized)
            {
                reason = "camera system is not initialized";
                return false;
            }

            if (_stateMachine.CurrentMode != CameraMode.Observer)
            {
                reason = "not in observer mode";
                return false;
            }

            if (_stateMachine.Phase != CameraTransitionPhase.StableObserver)
            {
                reason = "observer transition in progress";
                return false;
            }

            if (!ObserverCameraMath.TryCreateFocusPose(worldPoint, cameraRig.Config, out var pose))
            {
                reason = "invalid focus point";
                return false;
            }

            if (!cameraRig.TryFocusObserver(pose, out var rigReason))
            {
                reason = string.IsNullOrEmpty(rigReason) ? "focus rejected" : rigReason;
                return false;
            }

            _lastObserverPose = cameraRig.CurrentObserverPose;
            return true;
        }

        private void HandleTransitionFinished(CameraTransitionResult result)
        {
            if (!IsInitialized)
            {
                return;
            }

            if (result == CameraTransitionResult.Completed)
            {
                _stateMachine.CompleteTransition();
                if (_stateMachine.Phase == CameraTransitionPhase.StableObserver)
                {
                    _lastObserverPose = cameraRig.CurrentObserverPose;
                    cameraInputReader.SetObserverInputEnabled(true);
                    playerController.SetControlEnabled(false);
                }
                else
                {
                    cameraInputReader.SetObserverInputEnabled(false);
                    playerController.SetControlEnabled(true);
                }
            }
            else
            {
                var sourceMode = _stateMachine.CurrentMode;
                _stateMachine.AbortTransition();
                if (sourceMode == CameraMode.Resident)
                {
                    cameraRig.AbortToResident();
                    cameraInputReader.SetObserverInputEnabled(false);
                    playerController.SetControlEnabled(true);
                }
                else
                {
                    var observerPose = _lastObserverPose ?? cameraRig.Config.CreateOverviewPose();
                    cameraRig.AbortToObserver(observerPose);
                    cameraInputReader.SetObserverInputEnabled(true);
                    playerController.SetControlEnabled(false);
                }
            }

            NotifyStateChanged();
        }

        private void ApplyCurrentModeAuthority()
        {
            if (_stateMachine.Phase == CameraTransitionPhase.StableObserver)
            {
                cameraInputReader.SetObserverInputEnabled(true);
                playerController.SetControlEnabled(false);
                return;
            }

            if (_stateMachine.Phase == CameraTransitionPhase.StableResident)
            {
                cameraInputReader.SetObserverInputEnabled(false);
                playerController.SetControlEnabled(true);
            }
        }

        private void HandleApplicationFocusChanged(bool hasFocus)
        {
            if (!hasFocus && cameraRig != null)
            {
                cameraRig.SetObserverInput(default);
            }
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke(_stateMachine.CurrentMode, _stateMachine.Phase);
        }

        private bool FailInitialization(string fieldName, string message)
        {
            InitializationError = fieldName + ": " + message;
            _failed = true;
            _initialized = false;
            cameraInputReader?.SetObserverInputEnabled(false);
            cameraInputReader?.SetModeControlEnabled(false);
            playerController?.SetControlEnabled(false);
            cameraRig?.ReleaseFadeMaterials();
            runtimeModeUI?.ShowUnavailable(InitializationError);
            Debug.LogError(
                $"[CameraSystemController] Initialization failed at '{GetPath(transform)}', field '{fieldName}': {message}",
                this);
            return false;
        }

        private void OnDisable()
        {
            if (_stateMachine.IsTransitioning)
            {
                var sourceMode = _stateMachine.CurrentMode;
                _stateMachine.AbortTransition();
                if (cameraRig != null)
                {
                    if (sourceMode == CameraMode.Resident)
                    {
                        cameraRig.AbortToResident();
                    }
                    else
                    {
                        cameraRig.AbortToObserver(_lastObserverPose ?? cameraRig.Config.CreateOverviewPose());
                    }
                }

                NotifyStateChanged();
            }

            if (cameraInputReader != null)
            {
                cameraInputReader.SetObserverInputEnabled(false);
                cameraInputReader.SetModeControlEnabled(false);
            }

            if (playerController != null)
            {
                playerController.SetControlEnabled(false);
            }

            if (cameraRig != null)
            {
                cameraRig.SetObserverInput(default);
                cameraRig.ReleaseFadeMaterials();
            }
        }

        private void OnDestroy()
        {
            if (cameraRig != null)
            {
                cameraRig.TransitionFinished -= HandleTransitionFinished;
            }

            if (cameraInputReader != null)
            {
                cameraInputReader.ApplicationFocusChanged -= HandleApplicationFocusChanged;
            }

            runtimeModeUI?.Shutdown();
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
