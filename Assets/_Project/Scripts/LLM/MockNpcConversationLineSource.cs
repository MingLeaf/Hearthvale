using System;
using System.Globalization;

namespace Hearthvale.LLM
{
    /// <summary>
    /// Deterministic, offline NPC-to-NPC line generator. Pure function of the request (speaker,
    /// listener, turn index and the speaker's recent own replies): no network, no API key, no clock.
    /// Reuses <see cref="DialogueResponseValidator"/> so lines obey the same 4,096 / 1-300 / bracket /
    /// control / recent-duplicate rules as player dialogue. Starting from the deterministic hash index,
    /// templates are tried in order and the first one that validates is used; a template that only
    /// fails the recent-own-reply rule is skipped, while any other validation error is reported as-is.
    /// When every template collides with the recent replies the line fails honestly.
    /// </summary>
    public sealed class MockNpcConversationLineSource : INpcConversationLineSource
    {
        public const string ProviderIdentifier = "MockNpcConversationLineSource";

        private static readonly string[] ContinueTemplates =
        {
            "{listener}，今天过得怎么样？",
            "忙里偷闲，正好和你说两句。",
            "最近村里安静，你那边还顺利吗？",
            "{speaker}在这儿歇口气，跟你打个招呼。",
            "嗯，我听着呢，慢慢说。",
            "天气不错，适合出来走动走动。",
            "手上的活儿不着急，先聊会儿。",
            "说得在理，我也是这么想的。"
        };

        private static readonly string[] LeaveTemplates =
        {
            "那我先回去忙了，{listener}，回头见。",
            "时候不早了，先聊到这儿吧。",
            "改天再叙，我先走了。",
            "好，那就这样，回见。",
            "{listener}，回头再聊，我先去忙。"
        };

        private readonly DialogueResponseValidator _validator;
        private readonly int _leaveTurnIndex;

        public MockNpcConversationLineSource(LLMDialogueOptions options = null, int leaveTurnIndex = 4)
        {
            _validator = new DialogueResponseValidator(options ?? new LLMDialogueOptions());
            _leaveTurnIndex = Math.Max(0, leaveTurnIndex);
        }

        public NpcConversationLineResult Generate(NpcConversationLineRequest request)
        {
            if (request == null || !request.IsValid)
            {
                return NpcConversationLineResult.Fail(
                    DialogueFailureKind.InvalidOutput,
                    DialogueValidationError.MalformedJson,
                    "Invalid NPC conversation line request.",
                    ProviderIdentifier,
                    LLMProviderKind.Mock);
            }

            var intent = request.Departure != null || request.TurnIndex >= _leaveTurnIndex ? DialogueIntent.Leave : DialogueIntent.Continue;
            var templates = request.Departure != null
                ? new[] { "{reason}。", "{listener}，{reason}。", "抱歉，{reason}。", "先这样吧，{reason}。" }
                : intent == DialogueIntent.Leave ? LeaveTemplates : ContinueTemplates;
            var startIndex = DeterministicIndex(request, templates.Length);
            var intentText = intent == DialogueIntent.Leave ? "leave" : "continue";
            var profile = new LLMNpcProfile(request.SpeakerDisplayName, request.SpeakerOccupation);
            var lastError = DialogueValidationError.None;
            string lastReason = null;

            for (var offset = 0; offset < templates.Length; offset++)
            {
                var index = (startIndex + offset) % templates.Length;
                var text = templates[index]
                    .Replace("{reason}", request.Departure ?? string.Empty)
                    .Replace("{speaker}", request.SpeakerDisplayName)
                    .Replace("{listener}", request.ListenerDisplayName);
                var raw = "{\"text\":\"" + DialogueJsonText.Escape(text) + "\",\"intent\":\"" + intentText + "\"}";

                if (_validator.TryValidate(
                        raw,
                        profile,
                        request.RecentSpeakerReplies,
                        out var response,
                        out var validationError,
                        out var reason))
                {
                    return NpcConversationLineResult.Ok(response, ProviderIdentifier, LLMProviderKind.Mock);
                }

                // Only a collision with the speaker's own recent replies is recoverable by trying the
                // next template; every other validation error is surfaced honestly without masking.
                if (validationError != DialogueValidationError.DuplicateOwnReply)
                {
                    return NpcConversationLineResult.Fail(
                        DialogueFailureKind.InvalidOutput,
                        validationError,
                        reason,
                        ProviderIdentifier,
                        LLMProviderKind.Mock);
                }

                lastError = validationError;
                lastReason = reason;
            }

            // Every template collides with the speaker's recent replies: fail honestly, never fabricate.
            return NpcConversationLineResult.Fail(
                DialogueFailureKind.InvalidOutput,
                lastError,
                lastReason,
                ProviderIdentifier,
                LLMProviderKind.Mock);
        }

        private static int DeterministicIndex(NpcConversationLineRequest request, int count)
        {
            var hash = Fnv1a(request.SpeakerNpcId);
            hash = (hash * 31) ^ Fnv1a(request.ListenerNpcId);
            hash = (hash * 31) ^ request.TurnIndex;
            var positive = hash & 0x7fffffff;
            return positive % count;
        }

        private static int Fnv1a(string value)
        {
            unchecked
            {
                var hash = (int)2166136261;
                if (!string.IsNullOrEmpty(value))
                {
                    for (var index = 0; index < value.Length; index++)
                    {
                        hash = (hash ^ value[index]) * 16777619;
                    }
                }

                return hash;
            }
        }
    }
}
