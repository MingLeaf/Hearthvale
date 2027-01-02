using System;

namespace Hearthvale.LLM
{
    public sealed class LLMDialogueOptions
    {
        public int MaxConcurrentRequests { get; set; } = 2;
        public int MaxQueuedRequests { get; set; } = 8;
        public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(5);
        public int MaxProviderAttempts { get; set; } = 2;
        public int MaxRawPayloadCharacters { get; set; } = 4096;
        public int MaxSpokenTextElements { get; set; } = 300;
        public int RecentDuplicateWindow { get; set; } = 3;
        public int MaxHistoryEntriesPerNpc { get; set; } = 128;
        public int MaxVisibleHistoryEntries { get; set; } = 3;
        public int MaxCompletionsDrainedPerFrame { get; set; } = 4;

        public bool TryValidate(out string error)
        {
            if (MaxConcurrentRequests <= 0) { error = "MaxConcurrentRequests must be positive."; return false; }
            if (MaxQueuedRequests < 0) { error = "MaxQueuedRequests cannot be negative."; return false; }
            if (RequestTimeout <= TimeSpan.Zero) { error = "RequestTimeout must be positive."; return false; }
            if (MaxProviderAttempts != 2) { error = "MaxProviderAttempts must be exactly 2 for this change."; return false; }
            if (MaxRawPayloadCharacters <= 0) { error = "MaxRawPayloadCharacters must be positive."; return false; }
            if (MaxSpokenTextElements <= 0) { error = "MaxSpokenTextElements must be positive."; return false; }
            if (RecentDuplicateWindow <= 0) { error = "RecentDuplicateWindow must be positive."; return false; }
            if (MaxHistoryEntriesPerNpc <= 0) { error = "MaxHistoryEntriesPerNpc must be positive."; return false; }
            if (MaxVisibleHistoryEntries <= 0) { error = "MaxVisibleHistoryEntries must be positive."; return false; }
            if (MaxCompletionsDrainedPerFrame <= 0) { error = "MaxCompletionsDrainedPerFrame must be positive."; return false; }
            error = null;
            return true;
        }
    }
}
