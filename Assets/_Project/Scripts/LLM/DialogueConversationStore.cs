using System;
using System.Collections.Generic;
using Hearthvale.Core.WorldTime;

namespace Hearthvale.LLM
{
    internal sealed class DialogueRequestStart
    {
        internal DialogueRequestStart(
            long requestId,
            long revision,
            DialogueMessage playerMessage,
            long? supersededRequestId,
            int supersededCancellationCount)
        {
            RequestId = requestId;
            Revision = revision;
            PlayerMessage = playerMessage;
            SupersededRequestId = supersededRequestId;
            SupersededCancellationCount = supersededCancellationCount;
        }

        internal long RequestId { get; }
        internal long Revision { get; }
        internal DialogueMessage PlayerMessage { get; }
        internal long? SupersededRequestId { get; }
        internal int SupersededCancellationCount { get; }
    }

    public sealed class DialogueConversationStore
    {
        private readonly int _maxHistoryEntries;
        private readonly Dictionary<string, ConversationState> _conversations =
            new Dictionary<string, ConversationState>(StringComparer.Ordinal);
        private long _nextMessageId;

        public DialogueConversationStore(LLMDialogueOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (!options.TryValidate(out var error))
            {
                throw new ArgumentException(error, nameof(options));
            }

            _maxHistoryEntries = options.MaxHistoryEntriesPerNpc;
        }

        public DialogueConversationSnapshot GetConversation(string npcId)
        {
            var key = npcId ?? string.Empty;
            if (!_conversations.TryGetValue(key, out var state))
            {
                return new DialogueConversationSnapshot(key, 0, null, Array.Empty<DialogueMessage>());
            }

            return new DialogueConversationSnapshot(key, state.Revision, state.Pending, state.Messages.ToArray());
        }

        public long GetRevision(string npcId)
        {
            return npcId != null && _conversations.TryGetValue(npcId, out var state) ? state.Revision : 0;
        }

        internal DialoguePendingInfo GetPending(string npcId) => _conversations[npcId].Pending;

        public long GetPendingRequestId(string npcId)
        {
            return npcId != null && _conversations.TryGetValue(npcId, out var state) && state.Pending != null
                ? state.Pending.RequestId
                : 0;
        }

        public int GetMessageCount(string npcId)
        {
            return npcId != null && _conversations.TryGetValue(npcId, out var state) ? state.Messages.Count : 0;
        }

        public IReadOnlyList<string> GetRecentNpcReplies(string npcId, int maxCount)
        {
            if (maxCount <= 0 || npcId == null || !_conversations.TryGetValue(npcId, out var state))
            {
                return Array.Empty<string>();
            }

            var replies = new List<string>(maxCount);
            for (var index = state.Messages.Count - 1; index >= 0 && replies.Count < maxCount; index--)
            {
                var message = state.Messages[index];
                if (message.Speaker == DialogueSpeaker.Npc && message.Intent.HasValue)
                {
                    replies.Add(message.Text);
                }
            }

            return replies.ToArray();
        }

        internal DialogueRequestStart BeginRequest(
            string npcId,
            long requestId,
            DialogueOption? optionHint,
            string playerUtterance,
            DialogueSourceKind sourceKind,
            string providerId,
            LLMProviderKind providerKind,
            WorldTimeSnapshot timestamp)
        {
            if (string.IsNullOrEmpty(npcId)) throw new ArgumentException("NPC id is required.", nameof(npcId));
            if (!_conversations.TryGetValue(npcId, out var state))
            {
                state = new ConversationState();
                _conversations.Add(npcId, state);
            }

            long? supersededRequestId = null;
            var cancellationCount = 0;
            if (state.Pending != null)
            {
                var oldPending = state.Pending;
                supersededRequestId = oldPending.RequestId;
                var origin = oldPending.Actual;
                var cancellationMessage = new DialogueMessage(
                    ++_nextMessageId,
                    npcId,
                    DialogueSpeaker.System,
                    DialogueFailureText.ForMessage(DialogueFailureKind.Cancelled, "SupersededByNewRequest"),
                    null,
                    DialogueSourceKind.System,
                    origin?.Id ?? oldPending.ProviderId,
                    origin?.Kind ?? oldPending.ProviderKind,
                    timestamp,
                    DialogueFailureKind.Cancelled,
                    "SupersededByNewRequest",
                    oldPending.RequestId,
                    0, fallback: origin?.Fallback);
                Append(state, cancellationMessage);
                state.Pending = null;
                state.Revision++;
                cancellationCount = 1;
            }

            state.Revision++;
            var playerMessage = sourceKind == DialogueSourceKind.FollowUp ? null : new DialogueMessage(
                ++_nextMessageId,
                npcId,
                DialogueSpeaker.Player,
                playerUtterance ?? string.Empty,
                null,
                sourceKind,
                string.Empty,
                null,
                timestamp,
                DialogueFailureKind.None,
                string.Empty,
                requestId,
                0);
            if (playerMessage != null) Append(state, playerMessage);
            state.Pending = new DialoguePendingInfo(
                requestId,
                state.Revision,
                optionHint,
                playerMessage?.MessageId ?? 0,
                providerId,
                providerKind);
            return new DialogueRequestStart(requestId, state.Revision, playerMessage, supersededRequestId, cancellationCount);
        }

        internal bool FailPending(
            string npcId,
            long requestId,
            long requestRevision,
            DialogueFailureKind failureKind,
            string failureReason,
            string providerId,
            LLMProviderKind providerKind,
            WorldTimeSnapshot timestamp,
            out DialogueMessage message)
        {
            message = null;
            if (npcId == null || !_conversations.TryGetValue(npcId, out var state) || state.Pending == null ||
                state.Pending.RequestId != requestId || state.Pending.RequestRevision != requestRevision)
            {
                return false;
            }

            message = new DialogueMessage(
                ++_nextMessageId,
                npcId,
                DialogueSpeaker.System,
                DialogueFailureText.ForMessage(failureKind, failureReason),
                null,
                DialogueSourceKind.System,
                providerId,
                providerKind,
                timestamp,
                failureKind,
                failureReason ?? string.Empty,
                requestId,
                0);
            Append(state, message);
            state.Pending = null;
            state.Revision++;
            return true;
        }

        internal bool TryCommitCompletion(
            DialogueCompletion completion,
            WorldTimeSnapshot timestamp,
            out DialogueMessage message,
            Func<string, long, string, (bool accepted, string notice)> admitRequest = null)
        {
            message = null;
            if (completion == null || completion.Request == null)
            {
                return false;
            }

            var npcId = completion.Request.NpcId;
            if (npcId == null || !_conversations.TryGetValue(npcId, out var state) || state.Pending == null ||
                state.Pending.RequestId != completion.Request.RequestId ||
                state.Pending.RequestRevision != completion.Request.ConversationRevision)
            {
                return false;
            }

            string requestNotice = null;
            if (completion.Succeeded && completion.Response?.RequestPlace != null)
            {
                var decision = admitRequest == null
                    ? (accepted: false, notice: "请求已拒绝：当前对话不可受理。")
                    : admitRequest(npcId, completion.Request.RequestId, completion.Response.RequestPlace);
                requestNotice = decision.notice;
                if (!decision.accepted)
                {
                    state.Pending = null;
                    message = AppendRequestNotice(npcId, requestNotice, timestamp);
                    return true;
                }
            }

            if (completion.Succeeded && completion.Response != null)
            {
                var replySourceKind = completion.ProviderKind == LLMProviderKind.Mock
                    ? DialogueSourceKind.MockProvider
                    : DialogueSourceKind.ExternalProvider;
                message = new DialogueMessage(
                    ++_nextMessageId,
                    npcId,
                    DialogueSpeaker.Npc,
                    completion.Response.Text,
                    completion.Response.Intent,
                    replySourceKind,
                    completion.ProviderId,
                    completion.ProviderKind,
                    timestamp,
                    DialogueFailureKind.None,
                    string.Empty,
                    completion.Request.RequestId,
                    Math.Max(1, completion.AttemptCount), fallback: completion.Fallback);
            }
            else
            {
                var reason = string.IsNullOrEmpty(completion.FailureReason)
                    ? completion.ValidationError.ToString()
                    : completion.FailureReason;
                message = new DialogueMessage(
                    ++_nextMessageId,
                    npcId,
                    DialogueSpeaker.System,
                    DialogueFailureText.ForMessage(completion.FailureKind, reason, completion.ProviderKind),
                    null,
                    DialogueSourceKind.System,
                    completion.ProviderId,
                    completion.ProviderKind,
                    timestamp,
                    completion.FailureKind,
                    reason,
                    completion.Request.RequestId,
                    Math.Max(0, completion.AttemptCount), fallback: completion.Fallback);
            }

            Append(state, message);
            state.Pending = null;
            state.Revision++;
            if (requestNotice != null) AppendRequestNotice(npcId, requestNotice, timestamp);
            return true;
        }

        internal DialogueMessage AppendRequestNotice(string npcId, string text, WorldTimeSnapshot timestamp)
        {
            if (!_conversations.TryGetValue(npcId, out var state)) return null;
            var message = new DialogueMessage(++_nextMessageId, npcId, DialogueSpeaker.System, text,
                null, DialogueSourceKind.System, string.Empty, null, timestamp,
                DialogueFailureKind.None, string.Empty, 0, 0);
            Append(state, message);
            state.Revision++;
            return message;
        }

        internal DialogueMessage AppendNpcConversationLine(
            string ownerNpcId,
            string text,
            DialogueIntent intent,
            DialogueSpeaker speakerKind,
            string counterpartNpcId,
            string counterpartDisplayName,
            string providerId,
            LLMProviderKind providerKind,
            WorldTimeSnapshot timestamp)
        {
            if (string.IsNullOrEmpty(ownerNpcId))
            {
                throw new ArgumentException("NPC id is required.", nameof(ownerNpcId));
            }

            var state = GetOrCreateState(ownerNpcId);
            var message = new DialogueMessage(
                ++_nextMessageId,
                ownerNpcId,
                speakerKind,
                text,
                intent,
                DialogueSourceKind.NpcConversation,
                providerId,
                providerKind,
                timestamp,
                DialogueFailureKind.None,
                string.Empty,
                0,
                1,
                counterpartNpcId,
                counterpartDisplayName);
            Append(state, message);
            state.Revision++;
            return message;
        }

        internal DialogueMessage AppendNpcConversationSystemFailure(
            string ownerNpcId,
            DialogueFailureKind failureKind,
            string failureReason,
            string counterpartNpcId,
            string counterpartDisplayName,
            string providerId,
            LLMProviderKind providerKind,
            WorldTimeSnapshot timestamp)
        {
            if (string.IsNullOrEmpty(ownerNpcId))
            {
                throw new ArgumentException("NPC id is required.", nameof(ownerNpcId));
            }

            var state = GetOrCreateState(ownerNpcId);
            var message = new DialogueMessage(
                ++_nextMessageId,
                ownerNpcId,
                DialogueSpeaker.System,
                DialogueFailureText.ForNpcConversationMessage(failureKind, failureReason),
                null,
                DialogueSourceKind.NpcConversation,
                providerId,
                providerKind,
                timestamp,
                failureKind,
                failureReason ?? string.Empty,
                0,
                0,
                counterpartNpcId,
                counterpartDisplayName);
            Append(state, message);
            state.Revision++;
            return message;
        }

        private ConversationState GetOrCreateState(string npcId)
        {
            if (!_conversations.TryGetValue(npcId, out var state))
            {
                state = new ConversationState();
                _conversations.Add(npcId, state);
            }

            return state;
        }
        internal void Clear()
        {
            _conversations.Clear();
        }

        private void Append(ConversationState state, DialogueMessage message)
        {
            state.Messages.Add(message);
            while (state.Messages.Count > _maxHistoryEntries)
            {
                state.Messages.RemoveAt(0);
            }
        }

        private sealed class ConversationState
        {
            internal long Revision;
            internal DialoguePendingInfo Pending;
            internal readonly List<DialogueMessage> Messages = new List<DialogueMessage>();
        }
    }
}
