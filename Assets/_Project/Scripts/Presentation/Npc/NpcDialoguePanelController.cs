using System;
using System.Threading.Tasks;
using System.Text;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Hearthvale.Presentation.Npc
{
    /// <summary>
    /// Main-thread adapter for the dialogue panel: free-text input, four quick phrase buttons,
    /// independent history panel, observer/resident gating and the approach-then-submit flow.
    /// NpcRosterView only renders roster data; PlayerController stays the only movement authority.
    /// </summary>
    [DefaultExecutionOrder(130)]
    [DisallowMultipleComponent]
    public sealed class NpcDialoguePanelController : MonoBehaviour
    {
        [SerializeField] private NpcRosterView rosterView;
        [SerializeField] private WorldBootstrap worldRuntime;
        [SerializeField] private TMP_Text historyText;
        [SerializeField] private Button[] dialogueButtons = Array.Empty<Button>();
        [SerializeField] private TMP_InputField dialogueInputField;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button historyButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject historyPanelRoot;
        [SerializeField] private TMP_Text historyTitleText;
        [SerializeField] private TMP_Text historyBodyText;
        [SerializeField] private Button historyCloseButton;
        [SerializeField] private ScrollRect historyScrollRect;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private CameraSystemController cameraSystem;
        [SerializeField] private PlayerApproachController approachController;
        [SerializeField] private NpcSimulationCoordinator simulationCoordinator;

        private LLMDialogueOptions _options = new LLMDialogueOptions();
        private bool _ownsRuntime;
        private Task<DialogueProviderSettings> _localSettings;
        private DialogueRuntime _runtime;
        private UnityAction[] _buttonActions;
        private UnityAction _sendAction;
        private UnityAction _historyAction;
        private UnityAction _historyCloseAction;
        private UnityAction<string> _inputSubmitAction;
        private bool _listenersAttached;
        private int _lastSelectedIndex = -1;
        private string _selectedNpcId;
        private LLMNpcProfile _selectedProfile;
        private string _selectionError;
        private bool _selectionResolved;
        private bool _worldReady;
        private long _lastRenderedRevision = long.MinValue;
        private long _lastRenderedPendingRequestId = long.MinValue;
        private string _lastRenderedHistory;
        private int _historyFormatCount;
        private int _historyPanelFormatCount;
        private string _lastHistoryPanelKey;
        private long _lastPanelRevision;
        private bool _historyPanelOpen;
        private string _statusMessage = string.Empty;
        private string _lastStatusMessage;
        private string _draftInput;
        private bool _modePlaceholderActive;

        private const string DefaultInputPlaceholder = "输入对话…";

        // Pending request waiting for an approach to complete.
        private bool _hasPendingApproachRequest;
        private string _pendingUtterance;
        private DialogueOption? _pendingHint;
        private const string CooldownNotice = "对方刚结束交谈，请稍后再聊。";
        private bool Cooling => !_ownsRuntime && simulationCoordinator != null && simulationCoordinator.Cooling(_selectedNpcId);

        internal bool IsSelectionCurrent(string id) => _selectedNpcId == id && rosterView != null &&
            rosterView.SelectedIndex == _lastSelectedIndex;

        internal void ShowEnded()
        {
            SetStatus(CooldownNotice);
            RefreshDialogueControls(_worldReady);
        }
        private DialogueSourceKind _pendingSourceKind;
        private bool _submittingArrival;
        private Transform _pendingTarget;
        private long _pendingOrdinal;

        internal TMP_Text HistoryText => historyText;
        internal int HistoryFormatCount => _historyFormatCount;
        internal DialogueRuntime RuntimeForTests => _runtime;
        internal NpcRosterView RosterViewForTests => rosterView;
        internal WorldBootstrap WorldRuntimeForTests => worldRuntime;
        internal int DialogueButtonCount => dialogueButtons != null ? dialogueButtons.Length : 0;
        internal string SelectedNpcIdForTests => _selectedNpcId;
        internal int HistoryEntryCount =>
            _runtime != null && !string.IsNullOrEmpty(_selectedNpcId)
                ? _runtime.GetMessageCount(_selectedNpcId)
                : 0;
        internal TMP_InputField DialogueInputField => dialogueInputField;
        internal Button SendButton => sendButton;
        internal Button HistoryButton => historyButton;
        internal TMP_Text StatusText => statusText;
        internal GameObject HistoryPanelRoot => historyPanelRoot;
        internal TMP_Text HistoryTitleText => historyTitleText;
        internal TMP_Text HistoryBodyText => historyBodyText;
        internal Button HistoryCloseButton => historyCloseButton;
        internal ScrollRect HistoryScrollRect => historyScrollRect;
        internal int HistoryPanelFormatCount => _historyPanelFormatCount;
        internal bool HistoryPanelOpen => _historyPanelOpen;
        internal PlayerApproachController ApproachController => approachController;
        internal PlayerController PlayerControllerForTests => playerController;
        internal CameraSystemController CameraSystemForTests => cameraSystem;
        internal string StatusMessage => _statusMessage;
        internal string DialogueInputPlaceholderText => GetDialogueInputPlaceholder()?.text ?? string.Empty;

        internal Button DialogueButton(int index)
        {
            return dialogueButtons != null && index >= 0 && index < dialogueButtons.Length
                ? dialogueButtons[index]
                : null;
        }

        private void OnEnable()
        {
            if (historyText != null) historyText.richText = false;
            if (historyBodyText != null) historyBodyText.richText = false;
            ResolveRuntime();

            AttachListeners();
            ResetSelectionCache();
            SetHistoryText("暂无对话记录");
            SetHistoryPanelOpen(false);
            SetStatus(string.Empty);
            _draftInput = null;
            _modePlaceholderActive = false;
            RefreshSelectionState();
            RefreshRuntimeState(forceHistory: true, allowUnavailableText: false);
            RefreshDialogueModePresentation();
        }

        private void ResolveRuntime()
        {
            if (simulationCoordinator != null)
            {
                _runtime = simulationCoordinator.DialogueRuntime;
                _ownsRuntime = false;
                return;
            }

            if (_runtime == null || _runtime.IsDisposed)
            {
                _localSettings ??= DialogueProviderSettings.CaptureAsync(Application.persistentDataPath);
                if (!_localSettings.IsCompleted) return;
                _runtime = _localSettings.GetAwaiter().GetResult().CreateRuntime();
                _ownsRuntime = true;
            }
        }
        private void Update()
        {
            if (simulationCoordinator != null)
            {
                var shared = simulationCoordinator.DialogueRuntime;
                if (!ReferenceEquals(shared, _runtime))
                {
                    _runtime = shared;
                    _lastRenderedRevision = long.MinValue;
                    _lastRenderedPendingRequestId = long.MinValue;
                    _lastHistoryPanelKey = null;
                }
            }

            if (simulationCoordinator == null && _runtime == null && _localSettings != null && _localSettings.IsCompleted)
                ResolveRuntime();

            if (_runtime == null)
            {
                return;
            }

            var selectedIndex = rosterView != null ? rosterView.SelectedIndex : -1;
            var selectionChanged = selectedIndex != _lastSelectedIndex;
            if (selectionChanged || !_selectionResolved)
            {
                if (selectionChanged)
                {
                    _lastSelectedIndex = selectedIndex;
                    _lastRenderedRevision = long.MinValue;
                    _lastRenderedPendingRequestId = long.MinValue;
                    CancelApproachForSelectionChange();
                }

                RefreshSelectionState();
            }

            var hasSnapshot = TryGetWorldSnapshot(out var snapshot);
            if (_ownsRuntime && hasSnapshot && _selectionResolved)
            {
                _runtime.DrainCompleted(_options.MaxCompletionsDrainedPerFrame, snapshot);
            }

            if (hasSnapshot != _worldReady)
            {
                _worldReady = hasSnapshot;
                _lastRenderedRevision = long.MinValue;
                _lastRenderedPendingRequestId = long.MinValue;
            }

            if (hasSnapshot && _selectionResolved)
            {
                var revision = _runtime.GetConversationRevision(_selectedNpcId);
                var pendingRequestId = _runtime.GetPendingRequestId(_selectedNpcId);
                if (revision != _lastRenderedRevision || pendingRequestId != _lastRenderedPendingRequestId)
                {
                    RebuildHistory(snapshot);
                }
            }
            else if (selectionChanged || _lastRenderedHistory == null)
            {
                RebuildUnavailableHistory(allowUnavailableText: _worldReady || _selectionResolved);
            }

            if (_historyPanelOpen)
            {
                RefreshHistoryPanelIfNeeded(snapshot);
            }

            RefreshDialogueControls(hasSnapshot);
            RefreshDialogueModePresentation();
        }

        private void OnDisable()
        {
            simulationCoordinator?.ReleasePlayerDialogue(this);
            CancelApproach(DialogueApproachCancelReason.Disposed);
            ClearPendingApproachRequest();
            ClearSelection();
            DetachListeners();
            DisposeRuntime();
        }

        private void OnDestroy()
        {
            simulationCoordinator?.ReleasePlayerDialogue(this);
            CancelApproach(DialogueApproachCancelReason.Disposed);
            ClearPendingApproachRequest();
            ClearSelection();
            DetachListeners();
            DisposeRuntime();
        }

        internal void ReplaceRuntimeForTests(
            ILLMProvider provider,
            ILLMDelay delay = null,
            LLMDialogueOptions options = null)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            _options = options ?? new LLMDialogueOptions();
            if (simulationCoordinator != null)
            {
                simulationCoordinator.ReplaceDialogueRuntimeForTests(provider, delay, _options);
                _runtime = simulationCoordinator.DialogueRuntime;
                _ownsRuntime = false;
            }
            else
            {
                DisposeRuntime();
                _runtime = new DialogueRuntime(provider, _options, delay ?? new TaskDelayLLMDelay());
                _ownsRuntime = true;
            }
            ResetSelectionCache();
            SetHistoryText("暂无对话记录");
            RefreshSelectionState();
            RefreshRuntimeState(forceHistory: true, allowUnavailableText: false);
        }

        private void RefreshRuntimeState(bool forceHistory, bool allowUnavailableText)
        {
            var hasSnapshot = TryGetWorldSnapshot(out var snapshot);
            _worldReady = hasSnapshot;
            if (hasSnapshot && _selectionResolved)
            {
                if (forceHistory || _lastRenderedRevision == long.MinValue)
                {
                    RebuildHistory(snapshot);
                }
            }
            else
            {
                RebuildUnavailableHistory(allowUnavailableText);
            }

            RefreshDialogueControls(hasSnapshot);
        }

        private void RefreshSelectionState()
        {
            _lastSelectedIndex = rosterView != null ? rosterView.SelectedIndex : -1;
            _selectionResolved = false;
            _selectionError = null;
            _selectedNpcId = null;
            _selectedProfile = default;

            if (rosterView == null)
            {
                _selectionError = "名册不可用";
                return;
            }

            if (rosterView.TryGetIdentity(
                    _lastSelectedIndex,
                    out var displayName,
                    out var occupation,
                    out var npcId,
                    out var error))
            {
                _selectedNpcId = npcId;
                _selectedProfile = new LLMNpcProfile(displayName, NpcRosterView.JobZh(occupation));
                _selectionResolved = !string.IsNullOrWhiteSpace(npcId) && _selectedProfile.IsValid;
                if (!_selectionResolved)
                {
                    _selectionError = "NPC 身份不可用";
                }
            }
            else
            {
                _selectionError = string.IsNullOrEmpty(error) ? "NPC 身份不可用" : error;
            }

            simulationCoordinator?.SelectionChanged(_selectionResolved ? _selectedNpcId : null);
            _lastRenderedRevision = long.MinValue;
            _lastRenderedPendingRequestId = long.MinValue;
            _lastRenderedHistory = null;
            _lastHistoryPanelKey = null;
        }

        // ------------------------------------------------------------------ input entry points

        private void OnDialogueOptionClicked(int index)
        {
            if (index < 0 || index > 3)
            {
                return;
            }

            var option = (DialogueOption)index;
            var utterance = DialogueOptionPrompts.GetPlayerUtterance(option, _selectedProfile.DisplayName);
            SubmitPlayerUtterance(utterance, option, DialogueSourceKind.FixedOption, clearInputOnSuccess: false);
        }

        private void OnSendClicked()
        {
            SubmitFreeTextFromInput();
        }

        private void OnInputSubmitted(string _)
        {
            SubmitFreeTextFromInput();
        }

        private void SubmitFreeTextFromInput()
        {
            if (Cooling) { SetStatus(CooldownNotice); return; }
            if (dialogueInputField == null)
            {
                return;
            }

            var raw = dialogueInputField.text;
            var validation = DialoguePlayerInputValidator.Validate(raw);
            if (!validation.IsValid)
            {
                SetStatus(validation.ErrorReason);
                return;
            }

            SubmitPlayerUtterance(validation.NormalizedText, null, DialogueSourceKind.FreeText, clearInputOnSuccess: true);
        }

        private void SubmitPlayerUtterance(
            string utterance,
            DialogueOption? quickOptionHint,
            DialogueSourceKind sourceKind,
            bool clearInputOnSuccess)
        {
            if (_runtime == null)
            {
                return;
            }

            var validation = DialoguePlayerInputValidator.Validate(utterance);
            if (_runtime.ContainsSensitiveData(utterance))
            {
                if (dialogueInputField != null) dialogueInputField.text = string.Empty;
                SetStatus("消息含敏感信息，未发送。");
                return;
            }

            if (!validation.IsValid)
            {
                SetStatus(validation.ErrorReason);
                return;
            }

            if (!_selectionResolved)
            {
                RefreshSelectionState();
                RebuildUnavailableHistory(allowUnavailableText: true);
                return;
            }

            if (!CanInitiateDialogue(out _))
            {
                return;
            }

            if (Cooling) { SetStatus(CooldownNotice); return; }
            if (IsTargetBusyInNpcConversation(out var busyPartner))
            {
                SetStatus(BuildBusyNpcStatus(busyPartner));
                return;
            }

            if (!TryGetWorldSnapshot(out var snapshot))
            {
                _worldReady = false;
                RefreshDialogueControls(false);
                RebuildUnavailableHistory(allowUnavailableText: true);
                return;
            }

            var text = validation.NormalizedText;
            var target = ResolveSelectedNpcTransform();
            if (target == null)
            {
                SetStatus("无法获取目标 NPC 位置。");
                return;
            }

            var talkDistance = approachController != null ? approachController.TalkDistanceMeters : 2.5f;
            if (approachController == null || playerController == null ||
                ApproachDockingMath.IsWithinTalkDistance(playerController.transform.position, target.position, talkDistance))
            {
                // In range (or no approach controller wired): submit immediately.
                if (_hasPendingApproachRequest)
                {
                    CancelApproach(DialogueApproachCancelReason.NewRequest);
                }

                SubmitNow(text, quickOptionHint, sourceKind, snapshot, clearInputOnSuccess);
                return;
            }

            // Out of range: cancel any old approach, remember the request and walk.
            if (_hasPendingApproachRequest || (approachController != null && approachController.IsActive))
            {
                CancelApproach(DialogueApproachCancelReason.NewRequest);
            }

            _pendingTarget = target;
            _pendingOrdinal = simulationCoordinator?.Affinity?.NextOrdinal(_selectedNpcId) ?? 0;
            _pendingUtterance = text;
            _pendingHint = quickOptionHint;
            _pendingSourceKind = sourceKind;
            _hasPendingApproachRequest = true;
            SetStatus("正在接近 " + _selectedProfile.DisplayName + "…");

            if (!approachController.TryStartApproach(target))
            {
                // Failure is reported synchronously through ApproachFinished; nothing else to do.
                return;
            }
        }

        private void SubmitNow(
            string text,
            DialogueOption? quickOptionHint,
            DialogueSourceKind sourceKind,
            WorldTimeSnapshot snapshot,
            bool clearInputOnSuccess)
        {
            if (_runtime == null || !_selectionResolved)
            {
                return;
            }

            var shared = simulationCoordinator != null && !_ownsRuntime;
            var interaction = shared ? simulationCoordinator.CreateContext(_selectedNpcId) : null;
            if (shared && interaction == null)
            {
                SetStatus(Cooling ? CooldownNotice : "对话不可用。");
                return;
            }
            var status = _runtime.SubmitUtterance(_selectedNpcId, _selectedProfile, text, quickOptionHint,
                sourceKind, snapshot, shared ? NpcPublicPlaces.Labels : null, interaction);
            if (status == DialogueSubmitStatus.Accepted)
            {
                if (shared) simulationCoordinator.RegisterPlayerTurn(this, _selectedNpcId);
                if (clearInputOnSuccess && dialogueInputField != null)
                {
                    dialogueInputField.text = string.Empty;
                }

                SetStatus(string.Empty);
                _lastRenderedRevision = long.MinValue;
                _lastRenderedPendingRequestId = long.MinValue;
                RebuildHistory(snapshot);
                RefreshDialogueControls(true);
            }
            else
            {
                if (shared) simulationCoordinator.SubmissionFailed(_selectedNpcId);
                SetStatus("请求未提交（" + status + "）。");
            }
        }

        private void OnApproachFinished(ApproachOutcome outcome)
        {
            if (_submittingArrival)
            {
                return;
            }

            switch (outcome.Kind)
            {
                case ApproachOutcomeKind.Arrived:
                    if (!_hasPendingApproachRequest)
                    {
                        return;
                    }

                    if (!TryGetWorldSnapshot(out var snapshot) || !_selectionResolved ||
                        !IsSelectionCurrent(_selectedNpcId) || _pendingTarget == null ||
                        ResolveSelectedNpcTransform() != _pendingTarget ||
                        (simulationCoordinator?.Affinity?.NextOrdinal(_selectedNpcId) ?? 0) != _pendingOrdinal)
                    {
                        ClearPendingApproachRequest();
                        SetStatus("对话不可用。");
                        return;
                    }

                    if (!CanInitiateDialogue(out _))
                    {
                        ClearPendingApproachRequest();
                        return;
                    }

                    if (Cooling)
                    {
                        ClearPendingApproachRequest();
                        SetStatus(CooldownNotice);
                        return;
                    }
                    if (IsTargetBusyInNpcConversation(out var busyArrivalPartner))
                    {
                        ClearPendingApproachRequest();
                        SetStatus(BuildBusyNpcStatus(busyArrivalPartner));
                        return;
                    }

                    if (!IsRequestBindingValid(_selectedNpcId))
                    {
                        ClearPendingApproachRequest();
                        SetStatus("对话不可用。");
                        return;
                    }

                    var utterance = _pendingUtterance;
                    var hint = _pendingHint;
                    var sourceKind = _pendingSourceKind;
                    ClearPendingApproachRequest();
                    _submittingArrival = true;
                    try
                    {
                        SubmitNow(utterance, hint, sourceKind, snapshot, clearInputOnSuccess: sourceKind == DialogueSourceKind.FreeText);
                    }
                    finally
                    {
                        _submittingArrival = false;
                    }

                    break;
                case ApproachOutcomeKind.Cancelled:
                    ClearPendingApproachRequest();
                    SetStatus(DescribeCancelReason(MapCancelReasonForDisplay(outcome.CancelReason)));
                    break;
                case ApproachOutcomeKind.Failed:
                    ClearPendingApproachRequest();
                    SetStatus(DescribeFailureReason(outcome.FailureReason));
                    break;
            }
        }

        private void CancelApproachForSelectionChange()
        {
            if (approachController != null && approachController.IsActive)
            {
                approachController.CancelApproach(DialogueApproachCancelReason.SelectionChanged);
            }

            ClearPendingApproachRequest();
        }

        private void CancelApproach(DialogueApproachCancelReason reason)
        {
            if (approachController != null && approachController.IsActive)
            {
                approachController.CancelApproach(reason);
            }
        }

        private void ClearPendingApproachRequest()
        {
            _hasPendingApproachRequest = false;
            _pendingTarget = null;
            _pendingUtterance = null;
            _pendingHint = null;
            _pendingSourceKind = DialogueSourceKind.FixedOption;
        }

        internal bool IsRequestBindingValid(string npcId)
        {
            if (!isActiveAndEnabled || !_selectionResolved || _selectedNpcId != npcId ||
                (rosterView != null && (rosterView.SelectedIndex != _lastSelectedIndex ||
                    (rosterView.PanelRoot != null && !rosterView.PanelRoot.gameObject.activeInHierarchy))) ||
                !CanInitiateDialogue(out _)) return false;

            var target = ResolveSelectedNpcTransform();
            return target != null && (playerController == null ||
                ApproachDockingMath.IsWithinTalkDistance(playerController.transform.position, target.position,
                    approachController != null ? approachController.TalkDistanceMeters : 2.5f));
        }

        private Transform ResolveSelectedNpcTransform()
        {
            if (rosterView == null)
            {
                return null;
            }

            return rosterView.TryGetNpcTransform(_lastSelectedIndex, out var target) ? target : null;
        }

        // ------------------------------------------------------------------ mode / interactability

        internal bool CanInitiateDialogue(out string reason)
        {
            reason = null;
            if (cameraSystem != null && cameraSystem.IsInitialized)
            {
                if (cameraSystem.CurrentMode == CameraMode.Observer)
                {
                    if (cameraSystem.Phase == CameraTransitionPhase.StableObserver)
                    {
                        reason = "观察模式不能对话";
                    }
                    else
                    {
                        reason = "相机切换中，暂时不能对话";
                    }

                    return false;
                }

                if (cameraSystem.Phase != CameraTransitionPhase.StableResident)
                {
                    reason = "相机切换中，暂时不能对话";
                    return false;
                }
            }

            if (playerController != null && !playerController.ControlEnabled)
            {
                reason = "玩家控制当前不可用";
                return false;
            }

            return true;
        }

        private void RefreshDialogueControls(bool hasSnapshot)
        {
            var cooling = Cooling;
            if (cooling) SetStatus(CooldownNotice);
            else if (_statusMessage == CooldownNotice) SetStatus(string.Empty);
            var interactable = hasSnapshot && _selectionResolved && CanInitiateDialogue(out _) &&
                               !_hasPendingApproachRequest && !cooling;
            if (dialogueButtons != null)
            {
                for (var index = 0; index < dialogueButtons.Length; index++)
                {
                    var button = dialogueButtons[index];
                    if (button != null && button.interactable != interactable)
                    {
                        button.interactable = interactable;
                    }
                }
            }

            if (dialogueInputField != null)
            {
                if (dialogueInputField.interactable != interactable)
                {
                    dialogueInputField.interactable = interactable;
                }

                if (!interactable && dialogueInputField.isFocused)
                {
                    dialogueInputField.DeactivateInputField();
                    ClearSelection();
                }
            }

            if (sendButton != null && sendButton.interactable != interactable)
            {
                sendButton.interactable = interactable;
            }

            if (historyButton != null && historyButton.interactable != (hasSnapshot && _selectionResolved))
            {
                historyButton.interactable = hasSnapshot && _selectionResolved;
            }
        }

        // Mode/transition/control availability is shown through the input placeholder, NOT the
        // status line, so long reasons never wrap into the history text. A draft the player had in
        // the box is stashed while the reason is shown and restored when dialogue becomes available.
        private void RefreshDialogueModePresentation()
        {
            var placeholder = GetDialogueInputPlaceholder();
            if (placeholder == null)
            {
                return;
            }

            var allowed = CanInitiateDialogue(out var modeReason);
            if (!allowed || Cooling)
            {
                if (allowed) modeReason = "本次对话已结束。";
                if (!_modePlaceholderActive)
                {
                    _modePlaceholderActive = true;
                    if (dialogueInputField != null && !string.IsNullOrEmpty(dialogueInputField.text))
                    {
                        _draftInput = dialogueInputField.text;
                        dialogueInputField.SetTextWithoutNotify(string.Empty);
                    }
                }

                if (!string.Equals(placeholder.text, modeReason, StringComparison.Ordinal))
                {
                    placeholder.text = modeReason;
                }

                return;
            }

            if (_modePlaceholderActive)
            {
                _modePlaceholderActive = false;
                if (dialogueInputField != null && !string.IsNullOrEmpty(_draftInput) && string.IsNullOrEmpty(dialogueInputField.text))
                {
                    dialogueInputField.SetTextWithoutNotify(_draftInput);
                }

                _draftInput = null;
            }

            if (!string.Equals(placeholder.text, DefaultInputPlaceholder, StringComparison.Ordinal))
            {
                placeholder.text = DefaultInputPlaceholder;
            }
        }

        private TMP_Text GetDialogueInputPlaceholder()
        {
            return dialogueInputField != null ? dialogueInputField.placeholder as TMP_Text : null;
        }

        // ------------------------------------------------------------------ history panel

        private void OnHistoryClicked()
        {
            SetHistoryPanelOpen(!_historyPanelOpen);
        }

        private void OnHistoryCloseClicked()
        {
            SetHistoryPanelOpen(false);
        }

        private void SetHistoryPanelOpen(bool open)
        {
            _historyPanelOpen = open;
            if (historyPanelRoot != null && historyPanelRoot.activeSelf != open)
            {
                historyPanelRoot.SetActive(open);
            }

            _lastHistoryPanelKey = null;
            if (open)
            {
                RefreshHistoryPanelIfNeeded(default, force: true);
                if (historyScrollRect != null)
                {
                    historyScrollRect.verticalNormalizedPosition = 0f;
                }
            }
        }

        private void RefreshHistoryPanelIfNeeded(WorldTimeSnapshot snapshot, bool force = false)
        {
            if (!_historyPanelOpen || historyBodyText == null)
            {
                return;
            }

            if (_runtime == null || !_selectionResolved)
            {
                if (force || _lastHistoryPanelKey != "unavailable")
                {
                    _lastHistoryPanelKey = "unavailable";
                    SetHistoryPanelTexts("历史", "暂无对话记录");
                }

                return;
            }

            var revision = _runtime.GetConversationRevision(_selectedNpcId);
            if (!force && _selectedNpcId == _lastHistoryPanelKey && revision == _lastPanelRevision)
            {
                return;
            }

            _lastHistoryPanelKey = _selectedNpcId;
            _lastPanelRevision = revision;
            var conversation = _runtime.GetConversation(_selectedNpcId);
            var title = _selectedProfile.DisplayName + " 的完整历史（" + conversation.Messages.Count + " 条）";
            if (conversation.Messages.Count == 0 && conversation.Pending == null)
            {
                SetHistoryPanelTexts(title, "暂无对话记录");
                return;
            }

            var builder = new StringBuilder(Math.Min(4096, 128 + conversation.Messages.Count * 48));
            for (var index = 0; index < conversation.Messages.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append('\n');
                }

                AppendMessage(builder, conversation.Messages[index], _selectedProfile.DisplayName);
            }

            if (conversation.Pending != null)
            {
                if (conversation.Messages.Count > 0)
                {
                    builder.Append('\n');
                }

                AppendProviderTag(builder, conversation.Pending.ProviderKind, conversation.Pending.ProviderId);
                builder.Append(" 正在回应…");
            }

            SetHistoryPanelTexts(title, builder.ToString());
            if (historyScrollRect != null)
            {
                historyScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void SetHistoryPanelTexts(string title, string body)
        {
            _historyPanelFormatCount++;
            if (historyTitleText != null && !string.Equals(historyTitleText.text, title, StringComparison.Ordinal))
            {
                historyTitleText.text = title;
            }

            if (historyBodyText != null && !string.Equals(historyBodyText.text, body, StringComparison.Ordinal))
            {
                historyBodyText.text = body;
            }
        }

        // ------------------------------------------------------------------ main history

        private void RebuildHistory(WorldTimeSnapshot snapshot)
        {
            if (_runtime == null || !_selectionResolved)
            {
                RebuildUnavailableHistory(allowUnavailableText: true);
                return;
            }

            var conversation = _runtime.GetConversation(_selectedNpcId);
            var messages = conversation.Messages;
            var pending = conversation.Pending;
            if (messages.Count == 0 && pending == null)
            {
                CommitHistoryText("暂无对话记录");
                _lastRenderedRevision = conversation.Revision;
                _lastRenderedPendingRequestId = 0;
                return;
            }

            var maxVisible = _options.MaxVisibleHistoryEntries;
            var reservedForPending = pending != null ? 1 : 0;
            var committedCapacity = Math.Max(0, maxVisible - reservedForPending);
            var committedCount = messages.Count;
            var visibleCommitted = Math.Min(committedCount, committedCapacity);
            var startIndex = committedCount - visibleCommitted;
            var olderCount = committedCount - visibleCommitted;

            var builder = new StringBuilder(Math.Min(512, 64 + visibleCommitted * 48));
            if (olderCount > 0)
            {
                builder.Append('…');
                builder.Append(" 更早 ").Append(olderCount).Append(" 条");
                if (visibleCommitted > 0 || pending != null)
                {
                    builder.Append('\n');
                }
            }

            for (var index = startIndex; index < messages.Count; index++)
            {
                if (index > startIndex)
                {
                    builder.Append('\n');
                }

                AppendMessage(builder, messages[index], _selectedProfile.DisplayName);
            }

            if (pending != null)
            {
                if (visibleCommitted > 0)
                {
                    builder.Append('\n');
                }

                AppendProviderTag(builder, pending.ProviderKind, pending.ProviderId);
                builder.Append(" 正在回应…");
            }

            CommitHistoryText(builder.ToString());
            _lastRenderedRevision = conversation.Revision;
            _lastRenderedPendingRequestId = pending != null ? pending.RequestId : 0;
        }

        private void RebuildUnavailableHistory(bool allowUnavailableText)
        {
            if (!allowUnavailableText || string.IsNullOrEmpty(_selectionError))
            {
                if (_lastRenderedHistory == null)
                {
                    CommitHistoryText("暂无对话记录");
                }

                return;
            }

            CommitHistoryText("对话不可用：" + _selectionError);
            _lastRenderedRevision = long.MinValue;
            _lastRenderedPendingRequestId = long.MinValue;
        }

        private void AppendMessage(StringBuilder builder, DialogueMessage message, string npcDisplayName)
        {
            AppendTime(builder, message.Timestamp);
            if (message.Speaker == DialogueSpeaker.Player)
            {
                builder.Append(message.SourceKind == DialogueSourceKind.FreeText ? "你（自由输入）> " : "你（快捷短语）> ").Append(message.Text);
                return;
            }

            if (message.Speaker == DialogueSpeaker.Npc)
            {
                if (message.SourceKind == DialogueSourceKind.NpcConversation)
                {
                    var counterpart = string.IsNullOrEmpty(message.CounterpartDisplayName)
                        ? "其他村民"
                        : message.CounterpartDisplayName;
                    builder.Append(npcDisplayName).Append("（NPC 对话 · 对方：").Append(counterpart)
                        .Append(" · 意图：").Append(message.Intent == DialogueIntent.Leave ? "离开" : "继续")
                        .Append("）> ").Append(message.Text);
                    return;
                }

                builder.Append(npcDisplayName).Append('（');
                AppendProviderKind(builder, message.ProviderKind);
                builder.Append(" · ").Append(message.ProviderId);
                if (!string.IsNullOrEmpty(message.Fallback)) builder.Append(" · 回退自 ").Append(message.Fallback);
                builder.Append(" · 意图：");
                builder.Append(message.Intent == DialogueIntent.Leave ? "离开" : "继续");
                builder.Append("）> ").Append(message.Text);
                return;
            }

            if (message.Speaker == DialogueSpeaker.OtherNpc)
            {
                var speakerName = string.IsNullOrEmpty(message.CounterpartDisplayName)
                    ? "其他村民"
                    : message.CounterpartDisplayName;
                builder.Append(speakerName).Append("（NPC 对话 · 意图：")
                    .Append(message.Intent == DialogueIntent.Leave ? "离开" : "继续")
                    .Append("）> ").Append(message.Text);
                return;
            }

            if (message.Speaker == DialogueSpeaker.System && message.FailureKind == DialogueFailureKind.None)
            {
                builder.Append("系统> ").Append(message.Text);
                return;
            }

            builder.Append("系统（");
            if (!string.IsNullOrEmpty(message.Fallback)) builder.Append(message.Fallback).Append(" → ");
            AppendProviderKind(builder, message.ProviderKind);
            builder.Append(" · ").Append(message.ProviderId).Append(" · ");
            if (message.FailureKind == DialogueFailureKind.Cancelled &&
                string.Equals(message.FailureReason, "SupersededByNewRequest", StringComparison.Ordinal))
            {
                builder.Append("已取消：新请求取代");
            }
            else
            {
                builder.Append("失败：").Append(message.FailureKind);
            }

            builder.Append("）> ").Append(message.Text);
        }

        private static void AppendTime(StringBuilder builder, WorldTimeSnapshot timestamp)
        {
            builder.Append("[D").Append(timestamp.Day).Append(' ');
            if (timestamp.Hour < 10) builder.Append('0');
            builder.Append(timestamp.Hour).Append(':');
            if (timestamp.Minute < 10) builder.Append('0');
            builder.Append(timestamp.Minute).Append("] ");
        }

        private static void AppendProviderTag(
            StringBuilder builder,
            LLMProviderKind providerKind,
            string providerId)
        {
            AppendProviderKind(builder, providerKind);
            builder.Append(" · ").Append(providerId);
        }

        private static void AppendProviderKind(StringBuilder builder, LLMProviderKind? providerKind)
        {
            if (providerKind == LLMProviderKind.Mock)
            {
                builder.Append("MOCK");
            }
            else if (providerKind == LLMProviderKind.External)
            {
                builder.Append("PROVIDER");
            }
            else
            {
                builder.Append("SYSTEM");
            }
        }

        private void CommitHistoryText(string value)
        {
            _historyFormatCount++;
            _lastRenderedHistory = value;
            SetHistoryText(value);
        }

        private void SetHistoryText(string value)
        {
            if (historyText != null && !string.Equals(historyText.text, value, StringComparison.Ordinal))
            {
                historyText.text = value;
            }
        }

        private void SetStatus(string value)
        {
            var next = value ?? string.Empty;
            _statusMessage = next;
            if (statusText != null && !string.Equals(_lastStatusMessage, next, StringComparison.Ordinal))
            {
                _lastStatusMessage = next;
                statusText.text = next;
            }
        }

        /// <summary>
        /// PlayerController only knows "control disabled"; when that happens because the camera is
        /// leaving resident mode (entering observer / transitioning), show the mode-switch reason.
        /// </summary>
        private DialogueApproachCancelReason MapCancelReasonForDisplay(DialogueApproachCancelReason reason)
        {
            if (reason == DialogueApproachCancelReason.ControlDisabled &&
                cameraSystem != null && cameraSystem.IsInitialized &&
                cameraSystem.Phase != CameraTransitionPhase.StableResident)
            {
                return DialogueApproachCancelReason.ModeSwitch;
            }

            return reason;
        }

        private static string DescribeCancelReason(DialogueApproachCancelReason reason)
        {
            switch (reason)
            {
                case DialogueApproachCancelReason.ManualInput:
                    return "已取消接近：检测到手动移动输入。";
                case DialogueApproachCancelReason.ModeSwitch:
                    return "已取消接近：切换了观察模式。";
                case DialogueApproachCancelReason.ControlDisabled:
                    return "已取消接近：玩家控制被禁用。";
                case DialogueApproachCancelReason.SelectionChanged:
                    return "已取消接近：切换了对话对象。";
                case DialogueApproachCancelReason.NewRequest:
                    return "已取消接近：发起了新的对话请求。";
                case DialogueApproachCancelReason.Disposed:
                    return string.Empty;
                default:
                    return "已取消接近。";
            }
        }

        private static string DescribeFailureReason(DialogueApproachFailureReason reason)
        {
            switch (reason)
            {
                case DialogueApproachFailureReason.NoDockingPoint:
                    return "无法接近：附近没有可用的停靠点。";
                case DialogueApproachFailureReason.PathIncomplete:
                    return "无法接近：没有完整可达的路径。";
                case DialogueApproachFailureReason.NavMeshUnavailable:
                    return "无法接近：导航网格不可用。";
                case DialogueApproachFailureReason.Blocked:
                    return "接近失败：被阻挡，无法继续前进。";
                case DialogueApproachFailureReason.Timeout:
                    return "接近失败：超时未到达。";
                case DialogueApproachFailureReason.TargetMoved:
                    return "接近失败：目标移动后仍无法到达交谈距离。";
                default:
                    return "接近失败。";
            }
        }

        // ------------------------------------------------------------------ wiring

        private void AttachListeners()
        {
            if (_listenersAttached)
            {
                return;
            }

            if (dialogueButtons != null)
            {
                _buttonActions = new UnityAction[dialogueButtons.Length];
                for (var index = 0; index < dialogueButtons.Length; index++)
                {
                    var button = dialogueButtons[index];
                    if (button == null)
                    {
                        continue;
                    }

                    var captured = index;
                    UnityAction action = () => OnDialogueOptionClicked(captured);
                    _buttonActions[index] = action;
                    button.onClick.AddListener(action);
                }
            }

            if (sendButton != null)
            {
                _sendAction = OnSendClicked;
                sendButton.onClick.AddListener(_sendAction);
            }

            if (historyButton != null)
            {
                _historyAction = OnHistoryClicked;
                historyButton.onClick.AddListener(_historyAction);
            }

            if (historyCloseButton != null)
            {
                _historyCloseAction = OnHistoryCloseClicked;
                historyCloseButton.onClick.AddListener(_historyCloseAction);
            }

            if (dialogueInputField != null)
            {
                _inputSubmitAction = OnInputSubmitted;
                dialogueInputField.onSubmit.AddListener(_inputSubmitAction);
            }

            if (approachController != null)
            {
                approachController.ApproachFinished += OnApproachFinished;
            }

            _listenersAttached = true;
        }

        private void DetachListeners()
        {
            if (!_listenersAttached)
            {
                return;
            }

            if (dialogueButtons != null && _buttonActions != null)
            {
                for (var index = 0; index < dialogueButtons.Length; index++)
                {
                    var button = dialogueButtons[index];
                    var action = index < _buttonActions.Length ? _buttonActions[index] : null;
                    if (button != null && action != null)
                    {
                        button.onClick.RemoveListener(action);
                    }
                }
            }

            if (sendButton != null && _sendAction != null) sendButton.onClick.RemoveListener(_sendAction);
            if (historyButton != null && _historyAction != null) historyButton.onClick.RemoveListener(_historyAction);
            if (historyCloseButton != null && _historyCloseAction != null) historyCloseButton.onClick.RemoveListener(_historyCloseAction);
            if (dialogueInputField != null && _inputSubmitAction != null) dialogueInputField.onSubmit.RemoveListener(_inputSubmitAction);
            if (approachController != null) approachController.ApproachFinished -= OnApproachFinished;

            _buttonActions = null;
            _sendAction = null;
            _historyAction = null;
            _historyCloseAction = null;
            _inputSubmitAction = null;
            _listenersAttached = false;
        }

        private bool TryGetWorldSnapshot(out WorldTimeSnapshot snapshot)
        {
            snapshot = default;
            if (worldRuntime == null || !worldRuntime.IsInitialized)
            {
                return false;
            }

            var session = worldRuntime.Session;
            if (session == null || session.IsDisposed)
            {
                return false;
            }

            snapshot = session.CurrentSnapshot;
            return true;
        }

        private void ResetSelectionCache()
        {
            _lastSelectedIndex = -1;
            _selectedNpcId = null;
            _selectedProfile = default;
            _selectionError = null;
            _selectionResolved = false;
            _worldReady = false;
            _lastRenderedRevision = long.MinValue;
            _lastRenderedPendingRequestId = long.MinValue;
            _lastRenderedHistory = null;
            _lastHistoryPanelKey = null;
        }

        internal void SimulateApproachArrivedForTests(string utterance, DialogueOption? hint, DialogueSourceKind sourceKind)
        {
            _pendingTarget = ResolveSelectedNpcTransform();
            _pendingOrdinal = simulationCoordinator?.Affinity?.NextOrdinal(_selectedNpcId) ?? 0;
            _pendingUtterance = utterance;
            _pendingHint = hint;
            _pendingSourceKind = sourceKind;
            _hasPendingApproachRequest = true;
            OnApproachFinished(new ApproachOutcome(ApproachOutcomeKind.Arrived, default, default));
        }
        private void DisposeRuntime()
        {
            if (_runtime != null && _ownsRuntime)
            {
                _runtime.Dispose();
            }

            _runtime = null;
        }

        internal bool IsTargetBusyInNpcConversation(out string partnerDisplayName)
        {
            partnerDisplayName = null;
            var director = simulationCoordinator != null ? simulationCoordinator.ConversationDirector : null;
            if (director == null || string.IsNullOrEmpty(_selectedNpcId))
            {
                return false;
            }

            if (!director.TryGetConversationPartner(_selectedNpcId, out var partnerId))
            {
                return false;
            }

            partnerDisplayName = ResolveNpcDisplayName(partnerId) ?? partnerId;
            return true;
        }

        private string BuildBusyNpcStatus(string partnerDisplayName)
        {
            var name = _selectedProfile.DisplayName;
            var other = string.IsNullOrEmpty(partnerDisplayName) ? "其他村民" : partnerDisplayName;
            return name + "正在和" + other + "交谈，稍后再试";
        }

        private string ResolveNpcDisplayName(string npcId)
        {
            if (simulationCoordinator == null || simulationCoordinator.Agents == null)
            {
                return null;
            }

            for (var index = 0; index < simulationCoordinator.Agents.Count; index++)
            {
                var agent = simulationCoordinator.Agents[index];
                if (agent != null && agent.HasResolvedDefinition && agent.NpcId.Value == npcId)
                {
                    return agent.Definition.DisplayName;
                }
            }

            return null;
        }
        private static void ClearSelection()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}
