using System;
using System.Collections.Generic;

namespace Hearthvale.LLM
{
    /// <summary>
    /// Minimal, engine-free context for a single NPC-to-NPC spoken line. Contains only the two
    /// participants' display identity, the previous line (if any) and the speaker's recent own
    /// replies; never carries history, memory, affection or world snapshots.
    /// </summary>
    public sealed class NpcConversationLineRequest
    {
        public NpcConversationLineRequest(
            string speakerNpcId,
            string speakerDisplayName,
            string speakerOccupation,
            string listenerNpcId,
            string listenerDisplayName,
            string listenerOccupation,
            string priorLine,
            int turnIndex,
            IReadOnlyList<string> recentSpeakerReplies, string departure = null)
        {
            SpeakerNpcId = speakerNpcId ?? string.Empty;
            SpeakerDisplayName = speakerDisplayName ?? string.Empty;
            SpeakerOccupation = speakerOccupation ?? string.Empty;
            ListenerNpcId = listenerNpcId ?? string.Empty;
            ListenerDisplayName = listenerDisplayName ?? string.Empty;
            ListenerOccupation = listenerOccupation ?? string.Empty;
            PriorLine = priorLine ?? string.Empty;
            TurnIndex = turnIndex;
            Departure = departure;
            RecentSpeakerReplies = recentSpeakerReplies ?? Array.Empty<string>();
        }

        public string SpeakerNpcId { get; }
        public string SpeakerDisplayName { get; }
        public string SpeakerOccupation { get; }
        public string ListenerNpcId { get; }
        public string ListenerDisplayName { get; }
        public string ListenerOccupation { get; }
        public string PriorLine { get; }
        public int TurnIndex { get; }
        public string Departure { get; }
        public IReadOnlyList<string> RecentSpeakerReplies { get; }

        public bool IsValid =>
            !string.IsNullOrEmpty(SpeakerNpcId) &&
            !string.IsNullOrEmpty(ListenerNpcId) &&
            !string.IsNullOrEmpty(SpeakerDisplayName) &&
            !string.IsNullOrEmpty(SpeakerOccupation) &&
            !string.IsNullOrEmpty(ListenerDisplayName) &&
            !string.IsNullOrEmpty(ListenerOccupation) &&
            TurnIndex >= 0;
    }

    /// <summary>Outcome of one NPC-to-NPC line generation. Success carries a validated response.</summary>
    public sealed class NpcConversationLineResult
    {
        private NpcConversationLineResult(
            bool success,
            DialogueResponse response,
            DialogueFailureKind failureKind,
            DialogueValidationError validationError,
            string failureReason,
            string providerId,
            LLMProviderKind providerKind)
        {
            Success = success;
            Response = response;
            FailureKind = failureKind;
            ValidationError = validationError;
            FailureReason = failureReason ?? string.Empty;
            ProviderId = providerId ?? string.Empty;
            ProviderKind = providerKind;
        }

        public bool Success { get; }
        public DialogueResponse Response { get; }
        public DialogueFailureKind FailureKind { get; }
        public DialogueValidationError ValidationError { get; }
        public string FailureReason { get; }
        public string ProviderId { get; }
        public LLMProviderKind ProviderKind { get; }

        public static NpcConversationLineResult Ok(DialogueResponse response, string providerId, LLMProviderKind providerKind)
        {
            if (response == null)
            {
                throw new ArgumentNullException(nameof(response));
            }

            return new NpcConversationLineResult(true, response, DialogueFailureKind.None,
                DialogueValidationError.None, string.Empty, providerId, providerKind);
        }

        public static NpcConversationLineResult Fail(
            DialogueFailureKind failureKind,
            DialogueValidationError validationError,
            string failureReason,
            string providerId,
            LLMProviderKind providerKind)
        {
            return new NpcConversationLineResult(false, null, failureKind, validationError, failureReason,
                providerId, providerKind);
        }
    }

    /// <summary>
    /// Replaceable NPC-to-NPC line-generation seam. This Change ships a synchronous offline mock.
    /// A future LLM Change must extend this seam to asynchronous request/completion (e.g. wrapping
    /// <see cref="LLMDialogueScheduler"/>) while keeping director cadence and world rules unchanged.
    /// </summary>
    public interface INpcConversationLineSource
    {
        NpcConversationLineResult Generate(NpcConversationLineRequest request);
    }
}
