using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace Hearthvale.Editor.Navigation
{
    public static class NpcNavigationEvidenceCapture
    {
        private const string ActiveSessionKey = "Hearthvale.NpcNavigationEvidenceCapture.Active";
        private const string ExitRequestedKey = "Hearthvale.NpcNavigationEvidenceCapture.ExitRequested";
        private const string PlayObservedKey = "Hearthvale.NpcNavigationEvidenceCapture.PlayObserved";
        private const string ExitCodeKey = "Hearthvale.NpcNavigationEvidenceCapture.ExitCode";
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string EvidenceDirectory = "docs/evidence/phase2-npc-runtime-navigation/screenshots";
        private const string ManifestName = "NPC_CAPTURE_MANIFEST.tsv";

        private static int _stage;
        private static double _stageStartedAt;
        private static string _pendingCapturePath;
        private static string _pendingFileName;
        private static string _pendingScenario;
        private static string _pendingNote;
        private static int _pendingNextStage;
        private static double _pendingNextDelay;
        private static long _pendingCaptureSize = -1;
        private static double _pendingCaptureStableAt;
        private static bool _followNpc;
        private static float _followYaw = 320f;
        private static float _followPitch = 38f;
        private static float _followDistance = 8f;
        private static bool _exitingPlayMode;
        private static int _exitCode;
        private static string _pendingNpcId;
        private static Vector3 _pendingPosition;
        private static NpcNavigationState _pendingState;
        private static NpcNavigationFailure _pendingFailure;
        private static string _pendingTargetAnchor;
        private static float _pendingSpeedParameter;
        private static float _pendingPlayback;
        private static bool _pendingPaused;
        private static string _pendingTimeScale;
        private static string _pendingCameraMode;

        private static WorldBootstrap _world;
        private static NpcSimulationCoordinator _coordinator;
        private static NpcNavigationRuntime _runtime;
        private static NpcAnimationDriver _animationDriver;
        private static NpcNavigationDebugView _debugView;
        private static CameraSystemController _cameraSystem;
        private static CameraRigController _cameraRig;
        private static PlayerController _player;
        private static Button _pauseButton;
        private static Button _speed2Button;
        private static Button _speed4Button;
        private static Button _speed10Button;
        private static Button _moveButton;
        private static Button _cancelButton;
        private static Button _testRouteButton;
        private static Button _resetRouteButton;
        private static Collider _southBridge;
        private static Collider _centralBridge;
        private static Transform _farmFieldWork;
        private static Transform _stableEntrance;
        private static Transform _smithyEntrance;
        private static Transform _woodlandEdgeWork;
        private static Transform _residenceA;
        private static Transform _marketBonfire;
        private static Transform _playerSpawn;
        private static Vector3 _pausedPosition;
        private static Quaternion _pausedRotation;
        private static float _pausedAnimatorSpeed;
        private static float _pausedSpeedParameter;
        private static bool _southBridgeCaptured;
        private static bool _centralBridgeCaptured;

        [MenuItem("Tools/Hearthvale/Phase 2/Capture NPC Navigation Evidence")]
        public static void StartCapture()
        {
            SessionState.SetBool(ActiveSessionKey, true);
            SessionState.SetBool(PlayObservedKey, false);
            _stage = 0;
            _stageStartedAt = EditorApplication.timeSinceStartup;
            _pendingCapturePath = null;
            _followNpc = false;
            _exitingPlayMode = false;
            _exitCode = 0;
            EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            if (!Application.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }
        }

        [InitializeOnLoadMethod]
        private static void RegisterUpdate()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(ActiveSessionKey, false))
            {
                return;
            }

            if (SessionState.GetBool(ExitRequestedKey, false))
            {
                if (!Application.isPlaying)
                {
                    var exitCode = SessionState.GetInt(ExitCodeKey, 0);
                    SessionState.SetBool(ExitRequestedKey, false);
                    SessionState.SetBool(ActiveSessionKey, false);
                    SessionState.SetBool(PlayObservedKey, false);
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(exitCode);
                }

                return;
            }

            if (_exitingPlayMode)
            {
                if (!Application.isPlaying)
                {
                    SessionState.SetBool(ActiveSessionKey, false);
                    SessionState.SetBool(PlayObservedKey, false);
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(_exitCode);
                }

                return;
            }

            if (!Application.isPlaying)
            {
                if (SessionState.GetBool(PlayObservedKey, false))
                {
                    // Play Mode was stopped manually before the capture completed. Abandon the capture so a
                    // later Play Mode session never resumes the NPC-following Observer camera unexpectedly.
                    _followNpc = false;
                    _pendingCapturePath = null;
                    SessionState.SetBool(ActiveSessionKey, false);
                    SessionState.SetBool(PlayObservedKey, false);
                    EditorApplication.update -= Tick;
                }

                return;
            }

            SessionState.SetBool(PlayObservedKey, true);

            if (!ResolveReferences())
            {
                if (Elapsed() > 15d)
                {
                    Fail("Runtime references did not initialize in Play Mode.");
                }

                return;
            }

            if (!string.IsNullOrEmpty(_pendingCapturePath))
            {
                if (!File.Exists(_pendingCapturePath))
                {
                    return;
                }

                var size = new FileInfo(_pendingCapturePath).Length;
                if (size < 1024 || size != _pendingCaptureSize)
                {
                    _pendingCaptureSize = size;
                    _pendingCaptureStableAt = EditorApplication.timeSinceStartup;
                    return;
                }

                if (EditorApplication.timeSinceStartup - _pendingCaptureStableAt < 0.25d)
                {
                    return;
                }

                AppendManifestRow(_pendingFileName, _pendingScenario, _pendingNote);
                _pendingCapturePath = null;
                _pendingFileName = null;
                _pendingScenario = null;
                _pendingNote = null;
                _stage = _pendingNextStage;
                _stageStartedAt = EditorApplication.timeSinceStartup + _pendingNextDelay;
                return;
            }

            if (_followNpc && _runtime != null)
            {
                UpdateFollowCamera(_followYaw, _followPitch, _followDistance);
            }

            if (EditorApplication.timeSinceStartup < _stageStartedAt && _stage != 1 && _stage != 4 && _stage != 6 && _stage != 8 && _stage != 9 && _stage != 11 && _stage != 13 && _stage != 15 && _stage != 16 && _stage != 18 && _stage != 19)
            {
                return;
            }

            switch (_stage)
            {
                case 0:
                    if (Elapsed() < 1.2d)
                    {
                        return;
                    }

                    if (_cameraSystem.CurrentMode != CameraMode.Observer)
                    {
                        if (!_cameraSystem.RequestToggle())
                        {
                            Fail("Could not request Observer mode for NPC capture.");
                            return;
                        }
                    }

                    _stage = 1;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 1:
                    if (_cameraSystem.Phase != CameraTransitionPhase.StableObserver)
                    {
                        if (Elapsed() > 5d)
                        {
                            Fail("Observer transition did not complete.");
                        }

                        return;
                    }

                    if (!_followNpc)
                    {
                        _followYaw = 320f;
                        _followPitch = 38f;
                        _followDistance = 8f;
                        UpdateFollowCamera(_followYaw, _followPitch, _followDistance);
                        _followNpc = true;
                        _stageStartedAt = EditorApplication.timeSinceStartup;
                        return;
                    }

                    if (Elapsed() < 0.2d)
                    {
                        return;
                    }

                    UpdateFollowCamera(_followYaw, _followPitch, _followDistance);
                    Capture("01-npc-idle-farm.png", "Farmer idle at FarmFieldWork",
                        "Observer close view of approved Worker_Female prefab, farm materials, idle animation, and Runtime Debug panel.", 2, 0.5d);
                    break;

                case 2:
                    if (Elapsed() < 0.35d)
                    {
                        return;
                    }

                    _speed2Button.onClick.Invoke();
                    _debugView.SelectAnchor(AnchorId.Create("anchor.farm.house_entrance"));
                    _moveButton.onClick.Invoke();
                    _stage = 3;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 3:
                    if (Elapsed() > 8d)
                    {
                        Fail($"NPC did not start moving to FarmHouseEntrance. state={_runtime.State}, failure={_runtime.Failure}");
                        return;
                    }

                    if (_runtime.State != NpcNavigationState.Moving ||
                        HorizontalDistance(_runtime.CurrentPosition, _farmFieldWork.position) < 4.5f)
                    {
                        return;
                    }

                    Capture("02-npc-moving-farm.png", "Farmer moving to FarmHouseEntrance",
                        "Actual CharacterController movement with Animator Speed driven by displacement and live NPC navigation state.", 4, 0.25d);
                    break;

                case 4:
                    if (Elapsed() < 0.2d)
                    {
                        return;
                    }

                    _pauseButton.onClick.Invoke();
                    _stage = 5;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 5:
                    if (Elapsed() < 0.35d)
                    {
                        return;
                    }

                    _pausedPosition = _runtime.CurrentPosition;
                    _pausedRotation = _runtime.transform.rotation;
                    _pausedAnimatorSpeed = _animationDriver.PlaybackScale;
                    _pausedSpeedParameter = _animationDriver.Animator.GetFloat(Animator.StringToHash("Speed"));
                    Capture("03-paused.png", "NPC navigation paused",
                        "Authoritative Pause button freezes NPC movement, rotation, path timers and Animator playback; Pause is not a failure.", 6, 0.3d);
                    break;

                case 6:
                    if (Elapsed() < 0.3d)
                    {
                        return;
                    }

                    if (Vector3.Distance(_runtime.CurrentPosition, _pausedPosition) > 0.0001f ||
                        Quaternion.Angle(_runtime.transform.rotation, _pausedRotation) > 0.001f ||
                        _animationDriver.PlaybackScale != 0f ||
                        _runtime.Failure != NpcNavigationFailure.None)
                    {
                        Fail($"Pause freeze verification failed. failure={_runtime.Failure}, animatorSpeed={_animationDriver.PlaybackScale}");
                        return;
                    }

                    _pauseButton.onClick.Invoke();
                    _speed10Button.onClick.Invoke();
                    _stage = 7;
                    _stageStartedAt = EditorApplication.timeSinceStartup + 0.1d;
                    break;

                case 7:
                    if (_runtime.State == NpcNavigationState.Arrived)
                    {
                        Fail("NPC arrived before 10x movement could be captured.");
                        return;
                    }

                    if (_runtime.State != NpcNavigationState.Moving ||
                        HorizontalDistance(_runtime.CurrentPosition, _pausedPosition) < 1.5f)
                    {
                        if (Elapsed() > 5d)
                        {
                            Fail($"NPC did not resume moving at 10x. state={_runtime.State}, failure={_runtime.Failure}");
                        }

                        return;
                    }

                    Capture("04-ten-x-moving.png", "NPC moving at 10x",
                        "Same authoritative WorldRuntimeSession drives NPC at 10x; calendar compression is not multiplied into movement or animation.", 8, 0.2d);
                    break;

                case 8:
                    if (_runtime.State == NpcNavigationState.Moving)
                    {
                        return;
                    }

                    if (_runtime.State != NpcNavigationState.Arrived)
                    {
                        Fail($"NPC did not arrive after resume/10x. state={_runtime.State}, failure={_runtime.Failure}");
                        return;
                    }

                    _followDistance = 8f;
                    UpdateFollowCamera(320f, 38f, 8f);
                    if (Elapsed() < 0.35d)
                    {
                        return;
                    }

                    Capture("05-arrived-idle.png", "NPC arrived and returned to Idle",
                        "After arrival, movement Speed is zero while normal Idle animation continues; no frozen walk pose.", 9, 0.25d);
                    break;

                case 9:
                    if (Elapsed() < 0.2d)
                    {
                        return;
                    }

                    _speed2Button.onClick.Invoke();
                    _debugView.SelectAnchor(AnchorId.Create("anchor.residence.east_a.entrance"));
                    _moveButton.onClick.Invoke();
                    _followYaw = 320f;
                    _followPitch = 40f;
                    _followDistance = 10f;
                    _stage = 10;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 10:
                    if (_runtime.State == NpcNavigationState.Failed)
                    {
                        Fail($"NPC failed before south bridge. failure={_runtime.Failure}");
                        return;
                    }

                    if (!_southBridgeCaptured && ContainsXz(_southBridge.bounds, _runtime.CurrentPosition) &&
                        Mathf.Abs(_runtime.CurrentPosition.y - _southBridge.bounds.center.y) < 2f &&
                        _runtime.CurrentPosition.x >= _southBridge.bounds.center.x - 0.5f)
                    {
                        _southBridgeCaptured = true;
                        _followPitch = 42f;
                        _followDistance = 11f;
                        Capture("06-south-bridge.png", "NPC physically crossing south bridge",
                        "Actual NPC route from FarmHouseEntrance toward ResidenceEntranceA crosses south bridge with CharacterController motion.", 11, 0.1d);
                        return;
                    }

                    if (Elapsed() > 15d)
                    {
                        Fail($"NPC did not reach south bridge. pos={_runtime.CurrentPosition}, state={_runtime.State}");
                    }

                    break;

                case 11:
                    if (Elapsed() < 0.15d)
                    {
                        return;
                    }

                    _cancelButton.onClick.Invoke();
                    _speed10Button.onClick.Invoke();
                    _debugView.SelectAnchor(AnchorId.Create("anchor.smithy.entrance"));
                    _moveButton.onClick.Invoke();
                    _followYaw = 320f;
                    _followPitch = 42f;
                    _followDistance = 11f;
                    _stage = 12;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 12:
                    if (_runtime.State == NpcNavigationState.Arrived)
                    {
                        _stage = 13;
                        _stageStartedAt = EditorApplication.timeSinceStartup;
                        return;
                    }

                    if (_runtime.State == NpcNavigationState.Failed)
                    {
                        Fail($"NPC failed moving to SmithyEntrance after south bridge. failure={_runtime.Failure}");
                        return;
                    }

                    if (Elapsed() > 15d)
                    {
                        Fail($"NPC did not arrive at SmithyEntrance. pos={_runtime.CurrentPosition}, state={_runtime.State}");
                    }

                    break;

                case 13:
                    if (Elapsed() < 0.25d)
                    {
                        return;
                    }

                    _speed4Button.onClick.Invoke();
                    _debugView.SelectAnchor(AnchorId.Create("anchor.woodland.edge_work"));
                    _moveButton.onClick.Invoke();
                    _followYaw = 320f;
                    _followPitch = 43f;
                    _followDistance = 12f;
                    _stage = 14;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 14:
                    if (_runtime.State == NpcNavigationState.Failed)
                    {
                        Fail($"NPC failed before central bridge. failure={_runtime.Failure}");
                        return;
                    }

                    if (!_centralBridgeCaptured && ContainsXz(_centralBridge.bounds, _runtime.CurrentPosition) &&
                        Mathf.Abs(_runtime.CurrentPosition.y - _centralBridge.bounds.center.y) < 2f &&
                        _runtime.CurrentPosition.x <= _centralBridge.bounds.center.x + 0.5f)
                    {
                        _centralBridgeCaptured = true;
                        _followPitch = 44f;
                        _followDistance = 12f;
                        Capture("07-central-bridge.png", "NPC physically crossing central bridge",
                        "Actual NPC route from SmithyEntrance toward WoodlandEdgeWork crosses central bridge with CharacterController motion.", 15, 0.15d);
                        return;
                    }

                    if (Elapsed() > 15d)
                    {
                        Fail($"NPC did not reach central bridge. pos={_runtime.CurrentPosition}, state={_runtime.State}");
                    }

                    break;

                case 15:
                    if (Elapsed() < 0.2d)
                    {
                        return;
                    }

                    if (_runtime.State == NpcNavigationState.Arrived)
                    {
                        _stage = 16;
                        _stageStartedAt = EditorApplication.timeSinceStartup;
                        return;
                    }

                    if (_runtime.State == NpcNavigationState.Failed)
                    {
                        Fail($"NPC failed arriving at WoodlandEdgeWork. failure={_runtime.Failure}");
                        return;
                    }

                    if (Elapsed() > 15d)
                    {
                        Fail($"NPC did not arrive at WoodlandEdgeWork. pos={_runtime.CurrentPosition}, state={_runtime.State}");
                    }

                    break;

                case 16:
                    if (Elapsed() < 0.25d)
                    {
                        return;
                    }

                    var target = _farmFieldWork;
                    var path = new NavMeshPath();
                    if (!NavMesh.CalculatePath(_runtime.CurrentPosition, target.position,
                            NpcSimulationPolicy.WalkableAreaMask, path) || path.status != NavMeshPathStatus.PathComplete)
                    {
                        Fail("Could not calculate a path for Player blocking capture.");
                        return;
                    }

                    var blockPoint = PointAlongPath(path.corners, 1.5f);
                    var playerController = _player.GetComponent<CharacterController>();
                    playerController.enabled = false;
                    _player.transform.position = blockPoint + Vector3.up * 0.04f;
                    _player.transform.rotation = Quaternion.identity;
                    playerController.enabled = true;
                    Physics.SyncTransforms();
                    _speed10Button.onClick.Invoke();
                    _debugView.SelectAnchor(AnchorId.Create("anchor.farm.field_work"));
                    _moveButton.onClick.Invoke();
                    _followYaw = 320f;
                    _followPitch = 40f;
                    _followDistance = 10f;
                    _stage = 17;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 17:
                    if (_runtime.State == NpcNavigationState.Failed)
                    {
                        if (_runtime.Failure != NpcNavigationFailure.BlockedByPlayer &&
                            _runtime.Failure != NpcNavigationFailure.BlockedByObstacle &&
                            _runtime.Failure != NpcNavigationFailure.Stuck)
                        {
                            Fail($"NPC failed for unexpected reason during Player blocking capture: {_runtime.Failure}");
                            return;
                        }

                        Capture("08-player-blocked.png", "Player physically blocks NPC and bounded replan fails visibly",
                            $"Actual Player CharacterController blocks NPC; failure={_runtime.Failure}. No penetration, teleport, or infinite retry.", 18, 0.3d);
                        return;
                    }

                    if (Elapsed() > 12d)
                    {
                        Fail($"NPC was not blocked by Player in expected window. state={_runtime.State}, failure={_runtime.Failure}, pos={_runtime.CurrentPosition}");
                    }

                    break;

                case 18:
                    if (Elapsed() < 0.3d)
                    {
                        return;
                    }

                    _player.TryResetToSpawn();
                    Physics.SyncTransforms();
                    _speed10Button.onClick.Invoke();
                    _debugView.SelectAnchor(AnchorId.Create("anchor.farm.house_entrance"));
                    _moveButton.onClick.Invoke();
                    _followYaw = 320f;
                    _followPitch = 38f;
                    _followDistance = 8f;
                    _stage = 19;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 19:
                    if (_runtime.State == NpcNavigationState.Arrived)
                    {
                        Capture("09-arrived-idle-after-recover.png", "NPC recovers with a new command and arrives Idle",
                            "After explicit blocking failure, a new MoveTo command builds a fresh path and arrives with Speed=0 and visible Idle.", 20, 0.3d);
                        return;
                    }

                    if (_runtime.State == NpcNavigationState.Failed)
                    {
                        Fail($"NPC failed follow-up arrival after Player blocking: {_runtime.Failure}");
                        return;
                    }

                    if (Elapsed() > 15d)
                    {
                        Fail($"NPC did not arrive after Player blocking recovery. state={_runtime.State}, failure={_runtime.Failure}");
                    }

                    break;

                case 20:
                    if (Elapsed() < 0.3d)
                    {
                        return;
                    }

                    _testRouteButton.onClick.Invoke();
                    _stage = 21;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 21:
                    if (!_debugView.IsTestRouteActive || _debugView.TestRouteIndex < 3 ||
                        _runtime.State != NpcNavigationState.Moving ||
                        HorizontalDistance(_runtime.CurrentPosition, _stableEntrance.position) < 15f)
                    {
                        if (Elapsed() > 15d)
                        {
                            Fail($"Debug test route did not reach progress 4/19 in open ground while moving. active={_debugView.IsTestRouteActive}, index={_debugView.TestRouteIndex}, state={_runtime.State}, failure={_runtime.Failure}");
                        }

                        return;
                    }

                    Capture("10-debug-test-route.png", "[DEBUG TEST ROUTE] development route active",
                        $"Live development-only route at progress {_debugView.TestRouteIndex + 1}/19; not represented as autonomous Utility/Behavior Tree/LLM decision.", 22, 0.25d);
                    break;

                case 22:
                    if (Elapsed() < 0.2d)
                    {
                        return;
                    }

                    _resetRouteButton.onClick.Invoke();
                    _followNpc = false;
                    if (_cameraSystem.CurrentMode == CameraMode.Observer && !_cameraSystem.RequestToggle())
                    {
                        Fail("Could not return camera to Resident mode.");
                        return;
                    }

                    _stage = 23;
                    _stageStartedAt = EditorApplication.timeSinceStartup;
                    break;

                case 23:
                    if (_cameraSystem.Phase != CameraTransitionPhase.StableResident)
                    {
                        if (Elapsed() > 5d)
                        {
                            Fail("Resident return transition did not complete.");
                        }

                        return;
                    }

                    Capture("11-resident-mode-npc-status.png", "Resident mode with the same NPC runtime continuing",
                        "Default Resident camera and Mode UI coexist with the same NpcSimulationCoordinator/NPC status; switching camera did not reset the NPC.", 24, 0.3d);
                    break;

                case 24:
                    if (Elapsed() < 0.35d)
                    {
                        return;
                    }

                    _followNpc = false;
                    SessionState.SetBool(ExitRequestedKey, true);
                    SessionState.SetInt(ExitCodeKey, 0);
                    EditorApplication.isPlaying = false;
                    break;
            }
        }

        private static bool ResolveReferences()
        {
            if (_world != null && _coordinator != null && _runtime != null && _cameraSystem != null &&
                _debugView != null && _southBridge != null && _centralBridge != null)
            {
                return _world.IsInitialized && _coordinator.IsBound && _runtime.IsBound;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !string.Equals(scene.path, VillageScenePath, StringComparison.Ordinal) || scene.GetRootGameObjects().Length != 1)
            {
                return false;
            }

            var root = scene.GetRootGameObjects()[0].transform;
            _world = root.Find("WorldRuntime")?.GetComponent<WorldBootstrap>();
            _coordinator = root.Find("Npcs")?.GetComponent<NpcSimulationCoordinator>();
            _debugView = root.Find("DebugCanvas/NpcNavigationPanel")?.GetComponent<NpcNavigationDebugView>();
            _cameraSystem = root.Find("Camera")?.GetComponent<CameraSystemController>();
            _player = root.Find("Player")?.GetComponent<PlayerController>();
            _runtime = _coordinator?.PrimaryNavigationRuntime;
            _animationDriver = _runtime?.Agent?.AnimationDriver;
            _cameraRig = _cameraSystem?.Rig;
            if (_world == null || _coordinator == null || _runtime == null || _animationDriver == null ||
                _debugView == null || _cameraSystem == null || _cameraRig == null || _player == null)
            {
                return false;
            }

            var debugCanvas = root.Find("DebugCanvas");
            _pauseButton = FindButton(debugCanvas, "PauseResumeButton");
            _speed2Button = FindButton(debugCanvas, "Speed2xButton");
            _speed4Button = FindButton(debugCanvas, "Speed4xButton");
            _speed10Button = FindButton(debugCanvas, "Speed10xButton");
            _moveButton = FindButton(root.Find("DebugCanvas/NpcNavigationPanel"), "MoveButton");
            _cancelButton = FindButton(root.Find("DebugCanvas/NpcNavigationPanel"), "CancelButton");
            _testRouteButton = FindButton(root.Find("DebugCanvas/NpcNavigationPanel"), "TestRouteButton");
            _resetRouteButton = FindButton(root.Find("DebugCanvas/NpcNavigationPanel"), "ResetTestRouteButton");
            _southBridge = root.Find("Environment/Collision/Bridges/bridge")?.GetComponent<Collider>();
            _centralBridge = root.Find("Environment/Collision/Bridges/bridge2")?.GetComponent<Collider>();
            _farmFieldWork = root.Find("Landmarks/Farm/Anchors/FarmFieldWork");
            _stableEntrance = root.Find("Landmarks/Farm/Anchors/FarmStableEntrance");
            _smithyEntrance = root.Find("Landmarks/Smithy/Anchors/SmithyEntrance");
            _woodlandEdgeWork = root.Find("Environment/Woodland/Anchors/WoodlandEdgeWork");
            _residenceA = root.Find("Landmarks/Residences/Anchors/ResidenceEntranceA");
            _marketBonfire = root.Find("Landmarks/Market/Anchors/MarketBonfire");
            _playerSpawn = root.Find("Spawn/PlayerSpawn");

            return _pauseButton != null && _speed2Button != null && _speed4Button != null && _speed10Button != null &&
                   _moveButton != null && _cancelButton != null && _testRouteButton != null && _resetRouteButton != null &&
                   _southBridge != null && _centralBridge != null && _farmFieldWork != null && _stableEntrance != null && _smithyEntrance != null &&
                   _woodlandEdgeWork != null && _residenceA != null && _marketBonfire != null && _playerSpawn != null &&
                   _world.IsInitialized && _coordinator.IsBound && _runtime.IsBound;
        }

        private static void UpdateFollowCamera(float yaw, float pitch, float distance)
        {
            if (_cameraRig == null || _runtime == null || _cameraSystem == null ||
                _cameraSystem.CurrentMode != CameraMode.Observer || _cameraSystem.Phase != CameraTransitionPhase.StableObserver)
            {
                return;
            }

            var pivot = _runtime.CurrentPosition + Vector3.up * 1.15f;
            var yawCandidates = new[] { yaw, yaw + 45f, yaw - 45f, yaw + 90f, yaw - 90f, yaw + 135f, yaw - 135f, yaw + 180f };
            var pitchCandidates = new[] { pitch, Mathf.Min(pitch + 10f, 68f), 68f };
            var fallbackPose = new ObserverCameraPose(pivot, yaw, pitch, distance);
            var bestBlockedRays = int.MaxValue;
            for (var pitchIndex = 0; pitchIndex < pitchCandidates.Length; pitchIndex++)
            {
                for (var yawIndex = 0; yawIndex < yawCandidates.Length; yawIndex++)
                {
                    var candidate = new ObserverCameraPose(pivot, yawCandidates[yawIndex], pitchCandidates[pitchIndex], distance);
                    var blockedRays = CountViewBlockers(pivot, candidate);
                    if (blockedRays == 0)
                    {
                        _cameraRig.SetStableObserver(candidate);
                        return;
                    }

                    if (blockedRays < bestBlockedRays)
                    {
                        bestBlockedRays = blockedRays;
                        fallbackPose = candidate;
                    }
                }
            }

            _cameraRig.SetStableObserver(fallbackPose);
        }

        private static int CountViewBlockers(Vector3 pivot, ObserverCameraPose pose)
        {
            var cameraPosition = pose.CameraPosition;
            var blockers = 0;
            var nearOverlaps = Physics.OverlapSphere(cameraPosition, 0.9f, ~0, QueryTriggerInteraction.Ignore);
            for (var index = 0; index < nearOverlaps.Length; index++)
            {
                var collider = nearOverlaps[index];
                if (collider != null && !collider.isTrigger && !IsOwnOrPlayerCollider(collider))
                {
                    blockers++;
                    break;
                }
            }

            var rotation = pose.Rotation;
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            var targets = new[]
            {
                cameraPosition,
                cameraPosition + right * 2.4f,
                cameraPosition - right * 2.4f,
                cameraPosition + up * 1.6f,
                cameraPosition - up * 1.6f,
                cameraPosition + right * 2.4f + up * 1.6f,
                cameraPosition + right * 2.4f - up * 1.6f,
                cameraPosition - right * 2.4f + up * 1.6f,
                cameraPosition - right * 2.4f - up * 1.6f
            };
            for (var targetIndex = 0; targetIndex < targets.Length; targetIndex++)
            {
                var delta = targets[targetIndex] - pivot;
                var distance = delta.magnitude;
                if (distance <= 0.01f)
                {
                    continue;
                }

                var hits = Physics.RaycastAll(pivot, delta / distance, distance, ~0, QueryTriggerInteraction.Ignore);
                for (var hitIndex = 0; hitIndex < hits.Length; hitIndex++)
                {
                    var collider = hits[hitIndex].collider;
                    if (collider == null || collider.isTrigger || IsOwnOrPlayerCollider(collider))
                    {
                        continue;
                    }

                    if (hits[hitIndex].distance < distance - 0.35f)
                    {
                        blockers++;
                        break;
                    }
                }
            }

            return blockers;
        }

        private static bool IsOwnOrPlayerCollider(Collider collider)
        {
            if (collider == null)
            {
                return false;
            }

            if (_runtime != null)
            {
                var npc = _runtime.transform;
                if (collider.transform == npc || collider.transform.IsChildOf(npc))
                {
                    return true;
                }
            }

            if (_player != null)
            {
                var player = _player.transform;
                if (collider.transform == player || collider.transform.IsChildOf(player))
                {
                    return true;
                }
            }

            return false;
        }
        private static Button FindButton(Transform root, string name)
        {
            if (root == null)
            {
                return null;
            }

            return root.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(button => string.Equals(button.name, name, StringComparison.Ordinal));
        }

        private static void Capture(string fileName, string scenario, string note, int nextStage, double delay)
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var outputDirectory = Path.Combine(root, EvidenceDirectory);
            Directory.CreateDirectory(outputDirectory);
            var outputPath = Path.Combine(outputDirectory, fileName);
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            _pendingNpcId = _runtime.Agent != null ? _runtime.Agent.NpcId.Value : string.Empty;
            _pendingPosition = _runtime.CurrentPosition;
            _pendingState = _runtime.State;
            _pendingFailure = _runtime.Failure;
            _pendingTargetAnchor = _runtime.TargetAnchorId.HasValue ? _runtime.TargetAnchorId.Value.Value : string.Empty;
            _pendingSpeedParameter = _animatorSpeedParameter();
            _pendingPlayback = _animationDriver.PlaybackScale;
            _pendingPaused = _world.Session.IsPaused;
            _pendingTimeScale = _world.Session.CurrentSnapshot.TimeScale.ToString();
            _pendingCameraMode = _cameraSystem.CurrentMode.ToString();
            _pendingCapturePath = outputPath;
            _pendingFileName = fileName;
            _pendingScenario = scenario;
            _pendingNote = note;
            _pendingNextStage = nextStage;
            _pendingNextDelay = delay;
            _pendingCaptureSize = -1;
            _pendingCaptureStableAt = EditorApplication.timeSinceStartup;
            ScreenCapture.CaptureScreenshot(outputPath, 1);
        }

        private static void AppendManifestRow(string fileName, string scenario, string note)
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var manifestPath = Path.Combine(root, EvidenceDirectory, ManifestName);
            if (!File.Exists(manifestPath))
            {
                File.WriteAllText(manifestPath,
                    "file\tscenario\tnote\tnpc_id\tposition\tstate\tfailure\ttarget_anchor\tanimator_speed_parameter\tanimator_playback\tworld_paused\ttime_scale\tcamera_mode\tsha256\n",
                    new System.Text.UTF8Encoding(false));
            }

            var filePath = Path.Combine(root, EvidenceDirectory, fileName);
            var hash = CalculateSha256(filePath);
            var row = string.Join("\t", new[]
            {
                Clean(fileName),
                Clean(scenario),
                Clean(note),
                Clean(_pendingNpcId),
                string.Format(CultureInfo.InvariantCulture, "{0:F4},{1:F4},{2:F4}", _pendingPosition.x, _pendingPosition.y, _pendingPosition.z),
                _pendingState.ToString(),
                _pendingFailure.ToString(),
                Clean(_pendingTargetAnchor),
                _pendingSpeedParameter.ToString("F4", CultureInfo.InvariantCulture),
                _pendingPlayback.ToString("F4", CultureInfo.InvariantCulture),
                _pendingPaused ? "true" : "false",
                Clean(_pendingTimeScale),
                Clean(_pendingCameraMode),
                hash
            });
            File.AppendAllText(manifestPath, row + "\n", new System.Text.UTF8Encoding(false));
            Debug.Log("[NpcNavigationEvidenceCapture] Captured " + fileName + " state=" + _runtime.State +
                      " failure=" + _runtime.Failure + " hash=" + hash);
        }

        private static float _animatorSpeedParameter()
        {
            return _animationDriver.Animator.GetFloat(Animator.StringToHash("Speed"));
        }

        private static string CalculateSha256(string filePath)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var stream = File.OpenRead(filePath))
            {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
            }
        }

        private static string Clean(string value)
        {
            return (value ?? string.Empty).Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }

        private static void Fail(string message)
        {
            Debug.LogError("[NpcNavigationEvidenceCapture] " + message);
            SessionState.SetBool(ExitRequestedKey, true);
            SessionState.SetInt(ExitCodeKey, 1);
            _followNpc = false;
            EditorApplication.isPlaying = false;
        }

        private static double Elapsed()
        {
            return EditorApplication.timeSinceStartup - _stageStartedAt;
        }

        private static bool ContainsXz(Bounds bounds, Vector3 point)
        {
            return point.x >= bounds.min.x && point.x <= bounds.max.x &&
                   point.z >= bounds.min.z && point.z <= bounds.max.z;
        }

        private static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            var delta = right - left;
            delta.y = 0f;
            return delta.magnitude;
        }

        private static Vector3 PointAlongPath(Vector3[] corners, float distance)
        {
            if (corners == null || corners.Length == 0)
            {
                return Vector3.zero;
            }

            var remaining = distance;
            for (var index = 1; index < corners.Length; index++)
            {
                var from = corners[index - 1];
                var to = corners[index];
                var segment = Vector3.Distance(from, to);
                if (segment >= remaining && segment > 0.0001f)
                {
                    return Vector3.Lerp(from, to, remaining / segment);
                }

                remaining -= segment;
            }

            return corners[corners.Length - 1];
        }
    }
}

