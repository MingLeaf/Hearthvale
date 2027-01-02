using System;
using System.Collections.Generic;
using System.Globalization;
using Hearthvale.Agents;
using Hearthvale.Presentation.Npc;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hearthvale.Presentation.Navigation
{
    [DefaultExecutionOrder(115)]
    [DisallowMultipleComponent]
    public sealed class NpcNavigationDebugView : MonoBehaviour
    {
        private static readonly string[] TestRouteAnchorIds =
        {
            "anchor.farm.field_work",
            "anchor.farm.house_entrance",
            "anchor.farm.stable_entrance",
            "anchor.residence.east_a.entrance",
            "anchor.residence.east_b.entrance",
            "anchor.residence.east_c.entrance",
            "anchor.market.stall_02",
            "anchor.market.stall_04",
            "anchor.market.stall_03",
            "anchor.market.stall_01",
            "anchor.market.bonfire",
            "anchor.market.well",
            "anchor.tavern.entrance",
            "anchor.tavern.seating_02",
            "anchor.tavern.seating_01",
            "anchor.tavern.keeper_post",
            "anchor.tavern.keeper_door",
            "anchor.smithy.anvil_work",
            "anchor.smithy.workbench_work",
            "anchor.smithy.entrance",
            "anchor.woodland.edge_work"
        };

        [Header("References")]
        [SerializeField] private NpcSimulationCoordinator coordinator;
        [SerializeField] private LocationRegistryScene locationRegistry;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private TMP_Text needsText;
        [SerializeField] private TMP_Text activityText;
        [SerializeField] private Button previousAnchorButton;
        [SerializeField] private Button nextAnchorButton;
        [SerializeField] private Button moveButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button testRouteButton;
        [SerializeField] private Button resetTestRouteButton;

        private int _selectedAnchorIndex;
        private bool _listenersAttached;
        private bool _testRouteActive;
        private bool _testRouteAwaitingMove;
        private int _testRouteIndex;
        private string _lastStatus;
        private string _lastTargetStatus;
        private string _lastNeedsStatus;
        private string _lastActivityStatus;
        private bool _hasNeedsCache;
        private string _affinityId;
        private NpcAffinityLedger _ledger;
        private int _auditSize;
        internal string AffinitySummary { get; private set; }

#if UNITY_EDITOR
        internal IReadOnlyList<AffinityChange> Audit => _ledger?.Audit;
        internal string AuditSource => _affinityId;
#endif

        private bool RefreshAffinity()
        {
            var ledger = coordinator.Affinity;
            var id = coordinator.SelectedDialogueId ?? coordinator.PrimaryAgent?.NpcId.Value;
            if (ledger == _ledger && _affinityId == id && _auditSize == (ledger?.Audit.Count ?? 0)) return false;
            _ledger = ledger;
            _affinityId = id;
            _auditSize = ledger?.Audit.Count ?? 0;
            AffinitySummary = "AFFINITY | UNAVAILABLE";
            if (ledger == null || id == null) return true;

            var line = new System.Text.StringBuilder("AFFINITY | ").Append(id).Append(" -> Player ").Append(ledger.Get(id));
            for (var i = 0; i < coordinator.Agents.Count; i++)
            {
                var other = coordinator.Agents[i];
                if (other == null || other.NpcId.Value == id) continue;
                line.Append(" | ").Append(other.NpcId.Value).Append(' ').Append(ledger.Get(id, other.NpcId.Value));
            }
            for (int i = _auditSize - 1; i >= 0; i--)
            {
                var entry = ledger.Audit[i];
                if (entry.From != id) continue;
                line.Append("\n").Append(entry.Source).Append(" | ").Append(entry.From).Append(" -> ").Append(entry.To)
                    .Append(" | ").Append(entry.Delta.ToString("+0;-0")).Append(" | ").Append(entry.Reason)
                    .Append(" | T=").Append(entry.Time.ToString("F2", CultureInfo.InvariantCulture));
                break;
            }
            AffinitySummary = line.ToString();
            return true;
        }
        private bool _hasActivityCache;
        private int _cachedFatigueHundredths;
        private int _cachedSocialHundredths;
        private int _cachedNeedsBoundState;
        private string _cachedNeedsError;
        private NpcRoutineDriver _activityDriver;
        private int _cachedActivityBoundState;
        private NpcActivityKind? _cachedActivity;
        private NpcActivityPhase _cachedPhase;
        private string _cachedActivityTarget;
        private string _cachedActivityApproach;
        private NpcActivityDecisionReason _cachedReason;
        private bool _cachedSlacking;
        private string _cachedActivityError;
        private bool _displayingUnavailable;
        private string _lastUnavailableReason;
        private bool _hasStatusCache;
        private bool _hasTargetCache;
        private bool _cachedHasDefinition;
        private string _cachedNpcId;
        private NpcOccupation _cachedOccupation;
        private int _cachedPositionX;
        private int _cachedPositionY;
        private int _cachedPositionZ;
        private NpcNavigationState _cachedState;
        private NpcNavigationFailure _cachedFailure;
        private long _cachedRevision;
        private string _cachedTargetAnchor;
        private string _cachedTargetLocation;
        private string _cachedSelectedAnchor;
        private string _cachedSelectedLocation;
        private bool _cachedTestRouteActive;
        private int _cachedTestRouteIndex;

        public bool IsTestRouteActive => _testRouteActive;
        public int TestRouteIndex => _testRouteIndex;
        internal int StatusFormatCount { get; private set; }
        internal int TargetFormatCount { get; private set; }
        internal int NeedsFormatCount { get; private set; }
        internal int ActivityFormatCount { get; private set; }
        public AnchorId? SelectedAnchorId
        {
            get
            {
                if (locationRegistry == null || !locationRegistry.IsInitialized ||
                    _selectedAnchorIndex < 0 || _selectedAnchorIndex >= locationRegistry.Anchors.Count)
                {
                    return null;
                }

                return locationRegistry.Anchors[_selectedAnchorIndex].Id;
            }
        }

        private void OnEnable()
        {
            AttachListeners();
            _lastStatus = null;
            _lastTargetStatus = null;
            _lastNeedsStatus = null;
            _lastActivityStatus = null;
            _activityDriver = null;
            InvalidateTextSnapshots();
        }

        private void OnDisable()
        {
            DetachListeners();
            _testRouteActive = false;
            _testRouteAwaitingMove = false;
            InvalidateTextSnapshots();
            _lastNeedsStatus = null;
            _lastActivityStatus = null;
            _activityDriver = null;
        }

        private void Update()
        {
            UpdateTestRoute();
            RefreshView();
        }

        public void SelectAnchor(AnchorId anchorId)
        {
            if (locationRegistry == null || !locationRegistry.IsInitialized)
            {
                return;
            }

            var anchors = locationRegistry.Anchors;
            for (var index = 0; index < anchors.Count; index++)
            {
                if (anchors[index].Id.Equals(anchorId))
                {
                    _selectedAnchorIndex = index;
                    _lastTargetStatus = null;
                    _hasTargetCache = false;
                    return;
                }
            }
        }

        public void StartDebugTestRoute()
        {
            if (!CanExecuteCommands())
            {
                return;
            }

            _initializationError = null;
            foreach (var anchorIdText in TestRouteAnchorIds)
            {
                if (!AnchorId.TryCreate(anchorIdText, out var anchorId, out _) || !locationRegistry.TryGetAnchor(anchorId, out _))
                {
                    SetUnavailable($"Debug test route anchor '{anchorIdText}' is missing from registry.");
                    return;
                }
            }

            _testRouteActive = true;
            _testRouteAwaitingMove = true;
            _testRouteIndex = 0;
            _lastTargetStatus = null;
        }

        public void StopDebugTestRoute()
        {
            _testRouteActive = false;
            _testRouteAwaitingMove = false;
            _testRouteIndex = 0;
            _lastTargetStatus = null;
        }

        private void HandlePreviousAnchor()
        {
            if (locationRegistry == null || !locationRegistry.IsInitialized || locationRegistry.Anchors.Count == 0)
            {
                return;
            }

            StopDebugTestRoute();
            _selectedAnchorIndex = (_selectedAnchorIndex - 1 + locationRegistry.Anchors.Count) % locationRegistry.Anchors.Count;
            _lastTargetStatus = null;
        }

        private void HandleNextAnchor()
        {
            if (locationRegistry == null || !locationRegistry.IsInitialized || locationRegistry.Anchors.Count == 0)
            {
                return;
            }

            StopDebugTestRoute();
            _selectedAnchorIndex = (_selectedAnchorIndex + 1) % locationRegistry.Anchors.Count;
            _lastTargetStatus = null;
        }

        private void HandleMove()
        {
            if (!CanExecuteCommands() || !SelectedAnchorId.HasValue)
            {
                return;
            }

            StopDebugTestRoute();
            coordinator.PrimaryNavigationRuntime.TryMoveTo(SelectedAnchorId.Value);
        }

        private void HandleCancel()
        {
            StopDebugTestRoute();
            if (coordinator != null && coordinator.PrimaryNavigationRuntime != null)
            {
                coordinator.PrimaryNavigationRuntime.TryCancel();
            }
        }

        private void HandleResetTestRoute()
        {
            StopDebugTestRoute();
            if (coordinator != null && coordinator.PrimaryNavigationRuntime != null)
            {
                coordinator.PrimaryNavigationRuntime.TryCancel();
            }
        }

        private void UpdateTestRoute()
        {
            if (!_testRouteActive || !CanExecuteCommands())
            {
                if (_testRouteActive)
                {
                    StopDebugTestRoute();
                }

                return;
            }

            var runtime = coordinator.PrimaryNavigationRuntime;
            if (_testRouteAwaitingMove)
            {
                if (_testRouteIndex >= TestRouteAnchorIds.Length)
                {
                    StopDebugTestRoute();
                    return;
                }

                if (!AnchorId.TryCreate(TestRouteAnchorIds[_testRouteIndex], out var anchorId, out _))
                {
                    StopDebugTestRoute();
                    return;
                }

                _testRouteAwaitingMove = false;
                if (!runtime.TryMoveTo(anchorId))
                {
                    StopDebugTestRoute();
                }

                return;
            }

            if (runtime.State == NpcNavigationState.Arrived &&
                runtime.TargetAnchorId.HasValue &&
                runtime.TargetAnchorId.Value.Value == TestRouteAnchorIds[_testRouteIndex])
            {
                _testRouteIndex++;
                _testRouteAwaitingMove = true;
                return;
            }

            if (runtime.State == NpcNavigationState.Failed || runtime.State == NpcNavigationState.Cancelled)
            {
                _testRouteActive = false;
                _testRouteAwaitingMove = false;
            }
        }

        private void RefreshView()
        {
            var runtime = coordinator != null ? coordinator.PrimaryNavigationRuntime : null;
            var canUseCoordinator = coordinator != null && coordinator.IsBound && runtime != null && runtime.IsBound;
            if (!canUseCoordinator || !string.IsNullOrEmpty(_initializationError))
            {
                var reason = !string.IsNullOrEmpty(_initializationError)
                    ? _initializationError
                    : coordinator != null && !string.IsNullOrEmpty(coordinator.InitializationError)
                        ? coordinator.InitializationError
                        : "NPC runtime is unavailable.";
                if (!_displayingUnavailable || !string.Equals(_lastUnavailableReason, reason, StringComparison.Ordinal))
                {
                    _displayingUnavailable = true;
                    _lastUnavailableReason = reason;
                    _hasStatusCache = false;
                    _hasTargetCache = false;
                    StatusFormatCount++;
                    SetTextIfChanged(statusText, "NPC NAV | UNAVAILABLE | " + reason, ref _lastStatus);
                    TargetFormatCount++;
                    SetTextIfChanged(targetText, "DEBUG COMMAND | CONTROLS DISABLED", ref _lastTargetStatus);
                    NeedsFormatCount++;
                    AffinitySummary = "AFFINITY | UNAVAILABLE";
                    _ledger = null;
                    SetTextIfChanged(needsText, "NEEDS | UNAVAILABLE | " + reason, ref _lastNeedsStatus);
                    ActivityFormatCount++;
                    SetTextIfChanged(activityText, "ACTIVITY | UNAVAILABLE | " + reason, ref _lastActivityStatus);
                }

                SetInteractable(previousAnchorButton, false);
                SetInteractable(nextAnchorButton, false);
                SetInteractable(moveButton, false);
                SetInteractable(cancelButton, false);
                SetInteractable(testRouteButton, false);
                SetInteractable(resetTestRouteButton, false);
                return;
            }

            if (_displayingUnavailable)
            {
                _displayingUnavailable = false;
                _lastUnavailableReason = null;
                _hasStatusCache = false;
                _hasTargetCache = false;
            _hasNeedsCache = false;
            _hasActivityCache = false;
            }

            EnsureSelectedAnchorValid();
            var agent = runtime.Agent;
            var definition = agent != null ? agent.Definition : null;
            var position = runtime.CurrentPosition;
            var hasDefinition = definition != null;
            var npcId = hasDefinition ? definition.Id.Value : null;
            var occupation = hasDefinition ? definition.Occupation : default;
            var positionX = ToDisplayHundredths(position.x);
            var positionY = ToDisplayHundredths(position.y);
            var positionZ = ToDisplayHundredths(position.z);
            var statusChanged = !_hasStatusCache ||
                                _cachedHasDefinition != hasDefinition ||
                                !string.Equals(_cachedNpcId, npcId, StringComparison.Ordinal) ||
                                _cachedOccupation != occupation ||
                                _cachedPositionX != positionX ||
                                _cachedPositionY != positionY ||
                                _cachedPositionZ != positionZ;
            if (statusChanged)
            {
                _hasStatusCache = true;
                _cachedHasDefinition = hasDefinition;
                _cachedNpcId = npcId;
                _cachedOccupation = occupation;
                _cachedPositionX = positionX;
                _cachedPositionY = positionY;
                _cachedPositionZ = positionZ;
                var displayedPosition = FormatHundredths(positionX) + "," +
                                       FormatHundredths(positionY) + "," + FormatHundredths(positionZ);
                var status = hasDefinition
                    ? $"NPC NAV | {npcId} | {occupation} | POS {displayedPosition}"
                    : $"NPC NAV | POS {displayedPosition}";
                StatusFormatCount++;
                SetTextIfChanged(statusText, status, ref _lastStatus);
            }

            var targetAnchor = runtime.TargetAnchorId.HasValue ? runtime.TargetAnchorId.Value.Value : "<none>";
            var targetLocation = runtime.TargetLocationId.HasValue ? runtime.TargetLocationId.Value.Value : "<none>";
            var selected = SelectedAnchorId.HasValue ? SelectedAnchorId.Value.Value : "<none>";
            var selectedLocation = SelectedAnchorId.HasValue
                ? locationRegistry.Anchors[_selectedAnchorIndex].LocationId.Value
                : "<none>";
            var state = runtime.State;
            var failure = runtime.Failure;
            var revision = runtime.Revision;
            var targetChanged = !_hasTargetCache ||
                                _cachedState != state ||
                                _cachedFailure != failure ||
                                _cachedRevision != revision ||
                                !string.Equals(_cachedTargetLocation, targetLocation, StringComparison.Ordinal) ||
                                !string.Equals(_cachedTargetAnchor, targetAnchor, StringComparison.Ordinal) ||
                                !string.Equals(_cachedSelectedLocation, selectedLocation, StringComparison.Ordinal) ||
                                !string.Equals(_cachedSelectedAnchor, selected, StringComparison.Ordinal) ||
                                _cachedTestRouteActive != _testRouteActive ||
                                _cachedTestRouteIndex != _testRouteIndex;
            if (targetChanged)
            {
                _hasTargetCache = true;
                _cachedState = state;
                _cachedFailure = failure;
                _cachedRevision = revision;
                _cachedTargetLocation = targetLocation;
                _cachedTargetAnchor = targetAnchor;
                _cachedSelectedLocation = selectedLocation;
                _cachedSelectedAnchor = selected;
                _cachedTestRouteActive = _testRouteActive;
                _cachedTestRouteIndex = _testRouteIndex;
                var route = _testRouteActive
                    ? $"[DEBUG TEST ROUTE] {_testRouteIndex + 1}/{TestRouteAnchorIds.Length} | "
                    : "DEBUG COMMAND ONLY | ";
                var targetStatus =
                    $"{route}STATE {state} | FAILURE {failure} | REV {revision} | " +
                    $"TARGET {targetLocation}/{targetAnchor} | SELECT {selectedLocation}/{selected}";
                TargetFormatCount++;
                SetTextIfChanged(targetText, targetStatus, ref _lastTargetStatus);
            }

            if (_activityDriver == null && coordinator != null && coordinator.PrimaryAgent != null)
            {
                _activityDriver = coordinator.PrimaryAgent.GetComponent<NpcRoutineDriver>();
            }

            var activityDriver = _activityDriver;
            var activityBound = activityDriver != null && activityDriver.IsBound;
            var activityError = activityDriver != null
                ? activityDriver.RoutineError ?? (activityDriver.ActivityError != NpcActivityError.None
                    ? activityDriver.ActivityError.ToString()
                    : null)
                : "NPC activity driver is missing.";
            var fatigueHundredths = activityBound ? ToDisplayHundredths(activityDriver.CurrentNeeds.Fatigue) : 0;
            var socialHundredths = activityBound ? ToDisplayHundredths(activityDriver.CurrentNeeds.Social) : 0;
            var needsChanged = RefreshAffinity() || !_hasNeedsCache ||
                               _cachedNeedsBoundState != (activityBound ? 1 : 0) ||
                               _cachedFatigueHundredths != fatigueHundredths ||
                               _cachedSocialHundredths != socialHundredths ||
                               !string.Equals(_cachedNeedsError, activityError, StringComparison.Ordinal);
            if (needsChanged)
            {
                _hasNeedsCache = true;
                _cachedNeedsBoundState = activityBound ? 1 : 0;
                _cachedFatigueHundredths = fatigueHundredths;
                _cachedSocialHundredths = socialHundredths;
                _cachedNeedsError = activityError;
                var needsStatus = activityBound
                    ? $"NEEDS | FATIGUE {FormatHundredths(fatigueHundredths)} | SOCIAL {FormatHundredths(socialHundredths)}"
                    : "NEEDS | UNAVAILABLE | " + activityError;
                NeedsFormatCount++;
                SetTextIfChanged(needsText, needsStatus + "\n" + AffinitySummary, ref _lastNeedsStatus);
            }

            var currentActivity = activityBound ? activityDriver.CurrentActivity : null;
            var currentPhase = activityBound ? activityDriver.CurrentPhase : NpcActivityPhase.Idle;
            var currentTarget = activityBound && activityDriver.CurrentTarget.HasValue
                ? activityDriver.CurrentTarget.Value.Value
                : null;
            var currentApproach = activityBound && activityDriver.CurrentApproach.HasValue
                ? activityDriver.CurrentApproach.Value.Value
                : null;
            var currentReason = activityBound ? activityDriver.LastDecisionReason : NpcActivityDecisionReason.Initial;
            var slacking = activityBound && activityDriver.Slacking;
            var activityChanged = !_hasActivityCache || slacking != _cachedSlacking ||
                                  _cachedActivityBoundState != (activityBound ? 1 : 0) ||
                                  _cachedActivity != currentActivity ||
                                  _cachedPhase != currentPhase ||
                                  !string.Equals(_cachedActivityTarget, currentTarget, StringComparison.Ordinal) ||
                                  !string.Equals(_cachedActivityApproach, currentApproach, StringComparison.Ordinal) ||
                                  _cachedReason != currentReason ||
                                  !string.Equals(_cachedActivityError, activityError, StringComparison.Ordinal);
            if (activityChanged)
            {
                _hasActivityCache = true;
                _cachedActivityBoundState = activityBound ? 1 : 0;
                _cachedActivity = currentActivity;
                _cachedSlacking = slacking;
                _cachedPhase = currentPhase;
                _cachedActivityTarget = currentTarget;
                _cachedActivityApproach = currentApproach;
                _cachedReason = currentReason;
                _cachedActivityError = activityError;
                var activityStatus = activityBound && currentActivity.HasValue
                    ? $"ACTIVITY | PHASE {currentPhase} | CURRENT {currentActivity.Value}{(slacking ? " Slacking" : "")} | TARGET {currentTarget ?? "<none>"}" +
                      (string.IsNullOrEmpty(currentApproach) ? string.Empty : $" | VIA {currentApproach}") +
                      $" | REASON {currentReason} | {activityError ?? "OK"}"
                    : "ACTIVITY | UNAVAILABLE | " + activityError;
                ActivityFormatCount++;
                SetTextIfChanged(activityText, activityStatus, ref _lastActivityStatus);
            }
            var hasAnchors = locationRegistry != null && locationRegistry.IsInitialized && locationRegistry.Anchors.Count > 0;
            var movementActive = runtime.State == NpcNavigationState.PathPending || runtime.State == NpcNavigationState.Moving;
            SetInteractable(previousAnchorButton, hasAnchors);
            SetInteractable(nextAnchorButton, hasAnchors);
            SetInteractable(moveButton, hasAnchors);
            SetInteractable(cancelButton, movementActive);
            SetInteractable(testRouteButton, hasAnchors && !_testRouteActive);
            SetInteractable(resetTestRouteButton, _testRouteActive || movementActive);
        }

        private bool CanExecuteCommands()
        {
            return coordinator != null && coordinator.IsBound &&
                   coordinator.PrimaryNavigationRuntime != null && coordinator.PrimaryNavigationRuntime.IsBound &&
                   locationRegistry != null && locationRegistry.IsInitialized;
        }

        private void EnsureSelectedAnchorValid()
        {
            if (locationRegistry == null || !locationRegistry.IsInitialized || locationRegistry.Anchors.Count == 0)
            {
                _selectedAnchorIndex = 0;
                return;
            }

            if (_selectedAnchorIndex < 0 || _selectedAnchorIndex >= locationRegistry.Anchors.Count)
            {
                _selectedAnchorIndex = 0;
            }
        }

        private void AttachListeners()
        {
            if (_listenersAttached)
            {
                return;
            }

            AddListener(previousAnchorButton, HandlePreviousAnchor);
            AddListener(nextAnchorButton, HandleNextAnchor);
            AddListener(moveButton, HandleMove);
            AddListener(cancelButton, HandleCancel);
            AddListener(testRouteButton, StartDebugTestRoute);
            AddListener(resetTestRouteButton, HandleResetTestRoute);
            _listenersAttached = true;
        }

        private void DetachListeners()
        {
            if (!_listenersAttached)
            {
                return;
            }

            RemoveListener(previousAnchorButton, HandlePreviousAnchor);
            RemoveListener(nextAnchorButton, HandleNextAnchor);
            RemoveListener(moveButton, HandleMove);
            RemoveListener(cancelButton, HandleCancel);
            RemoveListener(testRouteButton, StartDebugTestRoute);
            RemoveListener(resetTestRouteButton, HandleResetTestRoute);
            _listenersAttached = false;
        }

        private void SetUnavailable(string reason)
        {
            _initializationError = reason;
            _testRouteActive = false;
            _testRouteAwaitingMove = false;
            _lastTargetStatus = null;
            InvalidateTextSnapshots();
        }

        private string _initializationError;

        private void InvalidateTextSnapshots()
        {
            _displayingUnavailable = false;
            _lastUnavailableReason = null;
            _hasStatusCache = false;
            _hasTargetCache = false;
            _hasNeedsCache = false;
            _hasActivityCache = false;
        }

        private static int ToDisplayHundredths(float value)
        {
            return Mathf.RoundToInt(value * 100f);
        }

        private static string FormatHundredths(int value)
        {
            return (value / 100f).ToString("F2", CultureInfo.InvariantCulture);
        }

        private void SetTextIfChanged(TMP_Text text, string value, ref string previous)
        {
            if (text == null || string.Equals(previous, value, StringComparison.Ordinal))
            {
                return;
            }

            previous = value;
            text.text = value;
        }

        private static void SetInteractable(Button button, bool interactable)
        {
            if (button != null && button.interactable != interactable)
            {
                button.interactable = interactable;
            }
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }
    }

#if UNITY_EDITOR
    [UnityEditor.CustomEditor(typeof(NpcNavigationDebugView))]
    internal sealed class NpcNavigationDebugInspector : UnityEditor.Editor
    {
        private bool _expanded;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var view = (NpcNavigationDebugView)target;
            if (!Application.isPlaying || view.Audit == null) return;
            _expanded = UnityEditor.EditorGUILayout.Foldout(_expanded, "好感审计 · " + view.AuditSource);
            if (!_expanded) return;
            UnityEditor.EditorGUILayout.HelpBox(view.AffinitySummary, UnityEditor.MessageType.None);
            foreach (var entry in view.Audit)
            {
                if (entry.From != view.AuditSource) continue;
                UnityEditor.EditorGUILayout.LabelField(
                    $"{entry.Time:F2}  {entry.Source}  {entry.EventId}  {entry.From} → {entry.To}  " +
                    $"{entry.Delta:+0;-0}  {entry.Reason}", UnityEditor.EditorStyles.wordWrappedLabel);
            }
        }

        public override bool RequiresConstantRepaint() => _expanded && Application.isPlaying;
    }
#endif
}
