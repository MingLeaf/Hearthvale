using System;
using System.Text;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.World;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Hearthvale.Presentation.Npc
{
    /// <summary>
    /// Main-thread adapter for the turn-based mock dialogue panel. Owns the initial empty
    /// history state and dialogue button interactability; NpcRosterView only renders roster data.
    /// </summary>
    [DefaultExecutionOrder(130)]
    [DisallowMultipleComponent]
    public sealed class NpcDialoguePanelController : MonoBehaviour
    {
        [SerializeField] private NpcRosterView rosterView;
        [SerializeField] private WorldBootstrap worldRuntime;
        [SerializeField] private TMP_Text historyText;
        [SerializeField] private Button[] dialogueButtons = Array.Empty<Button>();

        private LLMDialogueOptions _options = new LLMDialogueOptions();
        private DialogueRuntime _runtime;
        private UnityAction[] _buttonActions;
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

        internal Button DialogueButton(int index)
        {
            return dialogueButtons != null && index >= 0 && index < dialogueButtons.Length
                ? dialogueButtons[index]
                : null;
        }

        private void OnEnable()
        {
            if (_runtime == null)
            {
                _runtime = new DialogueRuntime(new MockLLMProvider(), _options);
            }

            AttachListeners();
            ResetSelectionCache();
            SetHistoryText("暂无对话记录");
            RefreshSelectionState();
            RefreshRuntimeState(forceHistory: true, allowUnavailableText: false);
        }

        private void Update()
        {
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
                }

                RefreshSelectionState();
            }

            var hasSnapshot = TryGetWorldSnapshot(out var snapshot);
            if (hasSnapshot && _selectionResolved)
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

            SetDialogueButtonsInteractable(hasSnapshot && _selectionResolved);
        }

        private void OnDisable()
        {
            DetachListeners();
            DisposeRuntime();
        }

        private void OnDestroy()
        {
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

            DisposeRuntime();
            _options = options ?? new LLMDialogueOptions();
            _runtime = new DialogueRuntime(provider, _options, delay ?? new TaskDelayLLMDelay());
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

            SetDialogueButtonsInteractable(hasSnapshot && _selectionResolved);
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

            _lastRenderedRevision = long.MinValue;
            _lastRenderedPendingRequestId = long.MinValue;
            _lastRenderedHistory = null;
        }

        private void OnDialogueOptionClicked(int index)
        {
            if (index < 0 || index > 3)
            {
                return;
            }

            if (_runtime == null || !_selectionResolved)
            {
                RefreshSelectionState();
                RebuildUnavailableHistory(allowUnavailableText: true);
                return;
            }

            if (!TryGetWorldSnapshot(out var snapshot))
            {
                _worldReady = false;
                SetDialogueButtonsInteractable(false);
                RebuildUnavailableHistory(allowUnavailableText: true);
                return;
            }

            var option = (DialogueOption)index;
            _runtime.SubmitOption(_selectedNpcId, _selectedProfile, option, snapshot);
            _lastRenderedRevision = long.MinValue;
            _lastRenderedPendingRequestId = long.MinValue;
            RebuildHistory(snapshot);
            SetDialogueButtonsInteractable(true);
        }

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
                builder.Append("你（固定）> ").Append(message.Text);
                return;
            }

            if (message.Speaker == DialogueSpeaker.Npc)
            {
                builder.Append(npcDisplayName).Append('（');
                AppendProviderKind(builder, message.ProviderKind);
                builder.Append(" · ").Append(message.ProviderId).Append(" · 意图：");
                builder.Append(message.Intent == DialogueIntent.Leave ? "离开" : "继续");
                builder.Append("）> ").Append(message.Text);
                return;
            }

            builder.Append("系统（");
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

        private void SetDialogueButtonsInteractable(bool interactable)
        {
            if (dialogueButtons == null)
            {
                return;
            }

            for (var index = 0; index < dialogueButtons.Length; index++)
            {
                var button = dialogueButtons[index];
                if (button != null && button.interactable != interactable)
                {
                    button.interactable = interactable;
                }
            }
        }

        private void AttachListeners()
        {
            if (_listenersAttached || dialogueButtons == null)
            {
                return;
            }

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

            _listenersAttached = true;
        }

        private void DetachListeners()
        {
            if (!_listenersAttached || dialogueButtons == null || _buttonActions == null)
            {
                return;
            }

            for (var index = 0; index < dialogueButtons.Length; index++)
            {
                var button = dialogueButtons[index];
                var action = index < _buttonActions.Length ? _buttonActions[index] : null;
                if (button != null && action != null)
                {
                    button.onClick.RemoveListener(action);
                }
            }

            _buttonActions = null;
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
        }

        private void DisposeRuntime()
        {
            if (_runtime != null)
            {
                _runtime.Dispose();
                _runtime = null;
            }
        }
    }
}