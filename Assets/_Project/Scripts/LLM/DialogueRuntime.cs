using System;
using System.Collections.Generic;
using Hearthvale.Core.WorldTime;

namespace Hearthvale.LLM
{
    public sealed class DialogueRuntime : IDisposable
    {
        private readonly LLMDialogueOptions _options;
        private readonly IDisposable _ownedClient;
        private readonly DialogueProviderSettings _settings;
        private readonly DialogueConversationStore _store;
        private readonly LLMDialogueScheduler _scheduler;
        private readonly Guid _runtimeSessionId;
        private readonly int _ownerThreadId;
        private long _nextRequestId;
        private int _discardedCompletionCount;
        private bool _disposed;

        public DialogueRuntime(
            ILLMProvider provider,
            LLMDialogueOptions options = null,
            ILLMDelay delay = null,
            Guid? runtimeSessionId = null,
            ILLMProvider fallback = null,
            DialogueProviderSettings settings = null,
            IDisposable ownedClient = null)
        {
            _options = options ?? new LLMDialogueOptions();
            if (!_options.TryValidate(out var error))
            {
                throw new ArgumentException(error, nameof(options));
            }

            _store = new DialogueConversationStore(_options);
            _settings = settings;
            _ownedClient = ownedClient;
            _scheduler = new LLMDialogueScheduler(provider, _options, delay, fallback, settings);
            _runtimeSessionId = runtimeSessionId ?? Guid.NewGuid();
            _ownerThreadId = Environment.CurrentManagedThreadId;
        }

        public Guid RuntimeSessionId => _runtimeSessionId;
        public int DiscardedCompletionCount => _discardedCompletionCount;
        public bool IsDisposed => _disposed;
        internal DialogueConversationStore StoreForTests => _store;
        internal LLMDialogueScheduler SchedulerForTests => _scheduler;

        public DialogueSubmitStatus SubmitOption(
            string npcId,
            LLMNpcProfile profile,
            DialogueOption option,
            WorldTimeSnapshot timestamp)
        {
            var playerUtterance = DialogueOptionPrompts.GetPlayerUtterance(option, profile.DisplayName);
            return SubmitUtterance(
                npcId,
                profile,
                playerUtterance,
                option,
                DialogueSourceKind.FixedOption,
                timestamp);
        }

        public DialogueSubmitStatus SubmitUtterance(
            string npcId,
            LLMNpcProfile profile,
            string playerUtterance,
            DialogueOption? quickOptionHint,
            DialogueSourceKind sourceKind,
            WorldTimeSnapshot timestamp,
            IReadOnlyDictionary<string, string> requestPlaces = null, DialogueContext context = null)
        {
            if (sourceKind != DialogueSourceKind.FixedOption && sourceKind != DialogueSourceKind.FreeText ||
                context?.SilenceSeconds != null) return DialogueSubmitStatus.Invalid;
            return Submit(npcId, profile, playerUtterance, quickOptionHint, sourceKind, timestamp, requestPlaces, context);
        }

        public DialogueSubmitStatus SubmitFollowUp(string npcId, LLMNpcProfile profile, WorldTimeSnapshot timestamp,
            DialogueContext context)
        {
            EnsureOwnerThread();
            if (!(context?.SilenceSeconds >= 15) || _store.GetPendingRequestId(npcId) != 0)
                return DialogueSubmitStatus.Invalid;
            return Submit(npcId, profile, null, null, DialogueSourceKind.FollowUp, timestamp, null, context);
        }

        private DialogueSubmitStatus Submit(string npcId, LLMNpcProfile profile, string playerUtterance,
            DialogueOption? quickOptionHint, DialogueSourceKind sourceKind, WorldTimeSnapshot timestamp,
            IReadOnlyDictionary<string, string> requestPlaces, DialogueContext context)
        {
            EnsureOwnerThread();
            if (_disposed)
            {
                return DialogueSubmitStatus.Disposed;
            }

            if (string.IsNullOrWhiteSpace(npcId) || !profile.IsValid)
            {
                return DialogueSubmitStatus.Invalid;
            }

            var normalizedUtterance = (playerUtterance ?? string.Empty).Trim();
            if ((normalizedUtterance.Length == 0 && sourceKind != DialogueSourceKind.FollowUp) ||
                ContainsSensitiveData(normalizedUtterance) || ContainsSensitiveData(context?.Card) ||
                ContainsSensitiveData(profile.DisplayName) || ContainsSensitiveData(profile.Occupation))
            {
                return DialogueSubmitStatus.Invalid;
            }

            var previousPending = _store.GetPendingRequestId(npcId);
            if (previousPending != 0)
            {
                _scheduler.Cancel(previousPending);
            }

            var requestId = ++_nextRequestId;
            var providerId = _scheduler.ProviderId;
            var providerKind = _scheduler.ProviderKind;
            var start = _store.BeginRequest(
                npcId,
                requestId,
                quickOptionHint,
                normalizedUtterance,
                sourceKind,
                providerId,
                providerKind,
                timestamp);
            var recentReplies = _store.GetRecentNpcReplies(npcId, _options.RecentDuplicateWindow);
            var providerRequest = new LLMProviderRequest(profile, quickOptionHint, normalizedUtterance, 1, null, sourceKind == DialogueSourceKind.FreeText ? requestPlaces : null, context);
            var scheduled = new ScheduledDialogueRequest(
                requestId,
                _runtimeSessionId,
                npcId,
                start.Revision,
                quickOptionHint,
                providerRequest,
                recentReplies) { Pending = _store.GetPending(npcId) };

            var submitStatus = _scheduler.TrySubmit(scheduled);
            if (submitStatus == DialogueSubmitStatus.Accepted)
            {
                return submitStatus;
            }

            var failureKind = submitStatus == DialogueSubmitStatus.QueueFull
                ? DialogueFailureKind.QueueFull
                : DialogueFailureKind.Disposed;
            _store.FailPending(
                npcId,
                requestId,
                start.Revision,
                failureKind,
                submitStatus.ToString(),
                _settings == null ? providerId : "调度",
                providerKind,
                timestamp,
                out _);
            return submitStatus;
        }

        public bool ContainsSensitiveData(string text) => _settings?.Sensitive(text) == true;

        public bool CancelPendingTurn(string npcId, long requestId, WorldTimeSnapshot timestamp)
        {
            EnsureOwnerThread();
            var pending = _disposed || _store.GetPendingRequestId(npcId) != requestId
                ? null : _store.GetPending(npcId);
            if (pending == null || pending.RequestId != requestId) return false;
            _scheduler.Cancel(requestId);
            return _store.FailPending(npcId, requestId, pending.RequestRevision, DialogueFailureKind.Cancelled,
                "对话已结束", "调度", pending.ProviderKind, timestamp, out _);
        }

        public void AppendRequestNotice(string npcId, string text, WorldTimeSnapshot timestamp)
        {
            EnsureOwnerThread();
            if (!_disposed) _store.AppendRequestNotice(npcId, text, timestamp);
        }

        private ScheduledDialogueRequest _evaluation;
        public DialogueFailureKind LastEvaluationFailure { get; private set; }

        public long Evaluate(string npcId, long ordinal, EvaluationTranscript transcript)
        {
            EnsureOwnerThread();
            if (_disposed || _scheduler.ProviderKind != LLMProviderKind.External ||
                transcript == null || !transcript.TrySeal(_runtimeSessionId, npcId))
                return 0;
            CancelEvaluation();
            var data = transcript.Freeze();
            if (ContainsSensitiveData(data))
            {
                LastEvaluationFailure = DialogueFailureKind.InvalidOutput;
                return 0;
            }
            var request = new ScheduledDialogueRequest(++_nextRequestId, _runtimeSessionId, npcId, ordinal,
                null, new LLMProviderRequest(transcript.Provider, data), null);
            var status = _scheduler.TrySubmit(request);
            if (status != DialogueSubmitStatus.Accepted)
            {
                LastEvaluationFailure = status == DialogueSubmitStatus.QueueFull
                    ? DialogueFailureKind.QueueFull : DialogueFailureKind.Disposed;
                return 0;
            }
            _evaluation = request;
            LastEvaluationFailure = DialogueFailureKind.None;
            return request.RequestId;
        }

        public void CancelEvaluation()
        {
            EnsureOwnerThread();
            if (_evaluation == null) return;
            _scheduler.Cancel(_evaluation.RequestId);
            _evaluation = null;
            LastEvaluationFailure = DialogueFailureKind.Cancelled;
        }

        public int DrainCompleted(int maxCompletions, WorldTimeSnapshot completionTimestamp,
            Func<string, long, string, (bool accepted, string notice)> admitRequest = null,
            Action<DialogueCompletion, DialogueMessage> committed = null)
        {
            EnsureOwnerThread();
            if (_disposed || maxCompletions <= 0)
            {
                return 0;
            }

            var limit = Math.Min(maxCompletions, _options.MaxCompletionsDrainedPerFrame);
            var processed = 0;
            while (processed < limit && _scheduler.TryTakeCompletion(out var completion))
            {
                processed++;
                if (completion == null || completion.Request == null ||
                    completion.Request.RuntimeSessionId != _runtimeSessionId)
                {
                    _discardedCompletionCount++;
                    continue;
                }

                if (completion.Request.ProviderRequest.EvaluationProvider != null)
                {
                    if (!ReferenceEquals(_evaluation, completion.Request))
                    {
                        _discardedCompletionCount++;
                        continue;
                    }
                    _evaluation = null;
                    LastEvaluationFailure = completion.FailureKind;
                    committed?.Invoke(completion, null);
                }
                else if (_store.TryCommitCompletion(completion, completionTimestamp, out var message, admitRequest))
                    committed?.Invoke(completion, message);
                else _discardedCompletionCount++;
            }

            return processed;
        }

        public DialogueConversationSnapshot GetConversation(string npcId)
        {
            EnsureOwnerThread();
            return _store.GetConversation(npcId);
        }

        public long GetConversationRevision(string npcId)
        {
            EnsureOwnerThread();
            return _store.GetRevision(npcId);
        }

        public long GetPendingRequestId(string npcId)
        {
            EnsureOwnerThread();
            return _store.GetPendingRequestId(npcId);
        }

        public int GetMessageCount(string npcId)
        {
            EnsureOwnerThread();
            return _store.GetMessageCount(npcId);
        }

        public IReadOnlyList<string> GetRecentNpcReplies(string npcId, int maxCount)
        {
            EnsureOwnerThread();
            return _store.GetRecentNpcReplies(npcId, maxCount);
        }

        public bool AppendNpcConversationLine(
            string speakerNpcId,
            string speakerDisplayName,
            string listenerNpcId,
            string listenerDisplayName,
            DialogueResponse response,
            string providerId,
            LLMProviderKind providerKind,
            WorldTimeSnapshot timestamp)
        {
            EnsureOwnerThread();
            if (_disposed || response == null || string.IsNullOrEmpty(speakerNpcId) ||
                string.IsNullOrEmpty(listenerNpcId))
            {
                return false;
            }

            // Speaker's own history: the owner spoke (Npc) and the counterpart is the listener.
            _store.AppendNpcConversationLine(
                speakerNpcId, response.Text, response.Intent, DialogueSpeaker.Npc,
                listenerNpcId, listenerDisplayName, providerId, providerKind, timestamp);
            // Listener's history: another NPC spoke (OtherNpc) and the counterpart is the speaker.
            _store.AppendNpcConversationLine(
                listenerNpcId, response.Text, response.Intent, DialogueSpeaker.OtherNpc,
                speakerNpcId, speakerDisplayName, providerId, providerKind, timestamp);
            return true;
        }

        public bool AppendNpcConversationFailure(
            string speakerNpcId,
            string speakerDisplayName,
            string listenerNpcId,
            string listenerDisplayName,
            DialogueFailureKind failureKind,
            string failureReason,
            string providerId,
            LLMProviderKind providerKind,
            WorldTimeSnapshot timestamp)
        {
            EnsureOwnerThread();
            if (_disposed || string.IsNullOrEmpty(speakerNpcId) || string.IsNullOrEmpty(listenerNpcId))
            {
                return false;
            }

            _store.AppendNpcConversationSystemFailure(
                speakerNpcId, failureKind, failureReason, listenerNpcId, listenerDisplayName,
                providerId, providerKind, timestamp);
            _store.AppendNpcConversationSystemFailure(
                listenerNpcId, failureKind, failureReason, speakerNpcId, speakerDisplayName,
                providerId, providerKind, timestamp);
            return true;
        }
        public void Dispose()
        {
            EnsureOwnerThread();
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _evaluation = null;
            _scheduler.Dispose();
            _ownedClient?.Dispose();
            _store.Clear();
        }

        private void EnsureOwnerThread()
        {
            if (Environment.CurrentManagedThreadId != _ownerThreadId)
            {
                throw new InvalidOperationException("DialogueRuntime must be used from its owner thread.");
            }
        }
    }
}
