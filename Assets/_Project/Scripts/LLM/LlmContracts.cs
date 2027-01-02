using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Hearthvale.Core.WorldTime;

namespace Hearthvale.LLM
{
    public enum LLMProviderKind
    {
        Mock = 0,
        External = 1
    }

    public enum DialogueOption
    {
        Greeting = 0,
        SmallTalk = 1,
        Inquire = 2,
        Farewell = 3
    }

    public enum DialogueIntent
    {
        Continue = 0,
        Leave = 1
    }

    public enum DialogueSpeaker
    {
        Player = 0,
        Npc = 1,
        System = 2,
        OtherNpc = 3
    }

    public enum DialogueSourceKind
    {
        FixedOption = 0,
        MockProvider = 1,
        ExternalProvider = 2,
        System = 3,
        FreeText = 4,
        NpcConversation = 5,
        FollowUp = 6
    }

    public enum DialogueFailureKind
    {
        None = 0,
        QueueFull = 1,
        Timeout = 2,
        Cancelled = 3,
        ProviderUnavailable = 4,
        UnexpectedFailure = 5,
        InvalidOutput = 6,
        StaleDiscarded = 7,
        Disposed = 8
    }

    public enum DialogueValidationError
    {
        None = 0,
        MalformedJson = 1,
        MissingField = 2,
        ExtraField = 3,
        DuplicateField = 4,
        WrongFieldType = 5,
        InvalidIntent = 6,
        EmptyText = 7,
        TooLong = 8,
        ControlCharacter = 9,
        BracketedAction = 10,
        DuplicateOwnReply = 11,
        PayloadTooLarge = 12,
        InvalidRequest = 13
    }

    public enum DialogueSubmitStatus
    {
        Accepted = 0,
        QueueFull = 1,
        Disposed = 2,
        Invalid = 3
    }

    public readonly struct LLMNpcProfile : IEquatable<LLMNpcProfile>
    {
        public LLMNpcProfile(string displayName, string occupation)
        {
            DisplayName = displayName ?? string.Empty;
            Occupation = occupation ?? string.Empty;
        }

        public string DisplayName { get; }
        public string Occupation { get; }

        public bool IsValid => !string.IsNullOrWhiteSpace(DisplayName) && !string.IsNullOrWhiteSpace(Occupation);

        public bool Equals(LLMNpcProfile other)
        {
            return string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal) &&
                   string.Equals(Occupation, other.Occupation, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is LLMNpcProfile other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((DisplayName != null ? DisplayName.GetHashCode() : 0) * 397) ^
                       (Occupation != null ? Occupation.GetHashCode() : 0);
            }
        }
    }

    public sealed class DialogueContext
    {
        public string Card { get; }
        public int Affinity { get; }
        public string Tone { get; }
        public bool Working { get; }
        public string FatigueBand { get; }
        public string Refusal { get; }
        public int? SilenceSeconds { get; }

        public DialogueContext(string card, int affinity, string tone, bool working, string fatigueBand,
            string refusal, int? silenceSeconds = null)
        {
            Card = card;
            Affinity = affinity;
            Tone = tone;
            Working = working;
            FatigueBand = fatigueBand;
            Refusal = refusal;
            SilenceSeconds = silenceSeconds;
        }
    }

    public sealed class LLMProviderRequest
    {
        public LLMProviderRequest(
            LLMNpcProfile profile,
            DialogueOption? quickOptionHint,
            string playerUtterance,
            int attempt,
            string validationFeedbackCode,
            IReadOnlyDictionary<string, string> requestPlaces = null, DialogueContext context = null)
        {
            Profile = profile;
            QuickOptionHint = quickOptionHint;
            PlayerUtterance = playerUtterance ?? string.Empty;
            Attempt = attempt;
            ValidationFeedbackCode = validationFeedbackCode;
            RequestPlaces = requestPlaces;
            Context = context;
        }

        public DialogueContext Context { get; }
        internal string EvaluationProvider { get; }
        internal string EvaluationData { get; }

        internal LLMProviderRequest(string provider, string data)
        {
            EvaluationProvider = provider;
            EvaluationData = data;
            Attempt = 1;
        }

        public LLMNpcProfile Profile { get; }
        public DialogueOption? QuickOptionHint { get; }
        public string PlayerUtterance { get; }
        public int Attempt { get; }
        public string ValidationFeedbackCode { get; }
        public IReadOnlyDictionary<string, string> RequestPlaces { get; }
    }

    public sealed class LLMProviderResponse
    {
        public LLMProviderResponse(string rawContent)
        {
            RawContent = rawContent;
        }

        public string RawContent { get; }
    }

    public sealed class LLMProviderUnavailableException : Exception
    {
        public LLMProviderUnavailableException(string message) : base(message)
        {
        }

        public LLMProviderUnavailableException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }

    public sealed class DialogueResponse
    {
        public DialogueResponse(string text, DialogueIntent intent, string requestPlace = null, bool requestDeclined = false)
        {
            Text = text ?? string.Empty;
            Intent = intent;
            RequestPlace = requestPlace;
            RequestDeclined = requestDeclined;
        }

        public string Text { get; }
        public DialogueIntent Intent { get; }
        public string RequestPlace { get; }
        public bool RequestDeclined { get; }
    }

    internal sealed class DialogueOrigin
    {
        internal DialogueOrigin(string id, LLMProviderKind kind, string fallback = null)
        {
            Id = id;
            Kind = kind;
            Fallback = fallback;
        }

        internal string Id { get; }
        internal LLMProviderKind Kind { get; }
        internal string Fallback { get; }
    }

    public sealed class ScheduledDialogueRequest
    {
        public ScheduledDialogueRequest(
            long requestId,
            Guid runtimeSessionId,
            string npcId,
            long conversationRevision,
            DialogueOption? optionHint,
            LLMProviderRequest providerRequest,
            IReadOnlyList<string> recentNpcReplies)
        {
            RequestId = requestId;
            RuntimeSessionId = runtimeSessionId;
            NpcId = npcId ?? string.Empty;
            ConversationRevision = conversationRevision;
            OptionHint = optionHint;
            ProviderRequest = providerRequest ?? throw new ArgumentNullException(nameof(providerRequest));
            RecentNpcReplies = recentNpcReplies ?? Array.Empty<string>();
        }

        public long RequestId { get; }
        public Guid RuntimeSessionId { get; }
        public string NpcId { get; }
        public long ConversationRevision { get; }
        public DialogueOption? OptionHint { get; }
        public LLMProviderRequest ProviderRequest { get; }
        public IReadOnlyList<string> RecentNpcReplies { get; }
        internal DialoguePendingInfo Pending { get; set; }
    }

    public sealed class DialogueCompletion
    {
        public DialogueCompletion(
            ScheduledDialogueRequest request,
            bool succeeded,
            DialogueResponse response,
            DialogueFailureKind failureKind,
            DialogueValidationError validationError,
            string failureReason,
            int attemptCount,
            string providerId,
            LLMProviderKind providerKind,
            string fallback = null)
        {
            Request = request ?? throw new ArgumentNullException(nameof(request));
            Succeeded = succeeded;
            Response = response;
            FailureKind = failureKind;
            ValidationError = validationError;
            FailureReason = failureReason ?? string.Empty;
            AttemptCount = attemptCount;
            Fallback = fallback;
            ProviderId = providerId ?? string.Empty;
            ProviderKind = providerKind;
        }

        public int? EvaluationDelta { get; internal set; }
        public ScheduledDialogueRequest Request { get; }
        public bool Succeeded { get; }
        public DialogueResponse Response { get; }
        public DialogueFailureKind FailureKind { get; }
        public DialogueValidationError ValidationError { get; }
        public string FailureReason { get; }
        public int AttemptCount { get; }
        public string Fallback { get; }
        public string ProviderId { get; }
        public LLMProviderKind ProviderKind { get; }
    }

    public sealed class DialogueMessage
    {
        public DialogueMessage(
            long messageId,
            string npcId,
            DialogueSpeaker speaker,
            string text,
            DialogueIntent? intent,
            DialogueSourceKind sourceKind,
            string providerId,
            LLMProviderKind? providerKind,
            WorldTimeSnapshot timestamp,
            DialogueFailureKind failureKind,
            string failureReason,
            long requestId,
            int attempts,
            string counterpartNpcId = null,
            string counterpartDisplayName = null,
            string fallback = null)
        {
            MessageId = messageId;
            NpcId = npcId ?? string.Empty;
            Speaker = speaker;
            Text = text ?? string.Empty;
            Intent = intent;
            SourceKind = sourceKind;
            ProviderId = providerId ?? string.Empty;
            ProviderKind = providerKind;
            Timestamp = timestamp;
            FailureKind = failureKind;
            FailureReason = failureReason ?? string.Empty;
            RequestId = requestId;
            Attempts = attempts;
            Fallback = fallback;
            CounterpartNpcId = counterpartNpcId ?? string.Empty;
            CounterpartDisplayName = counterpartDisplayName ?? string.Empty;
        }

        public long MessageId { get; }
        public string NpcId { get; }
        public DialogueSpeaker Speaker { get; }
        public string Text { get; }
        public DialogueIntent? Intent { get; }
        public DialogueSourceKind SourceKind { get; }
        public string ProviderId { get; }
        public LLMProviderKind? ProviderKind { get; }
        public WorldTimeSnapshot Timestamp { get; }
        public DialogueFailureKind FailureKind { get; }
        public string FailureReason { get; }
        public long RequestId { get; }
        public int Attempts { get; }
        public string Fallback { get; }
        public string CounterpartNpcId { get; }
        public string CounterpartDisplayName { get; }
    }

    public sealed class DialoguePendingInfo
    {
        public DialoguePendingInfo(
            long requestId,
            long requestRevision,
            DialogueOption? optionHint,
            long playerMessageId,
            string providerId,
            LLMProviderKind providerKind)
        {
            RequestId = requestId;
            RequestRevision = requestRevision;
            OptionHint = optionHint;
            PlayerMessageId = playerMessageId;
            ProviderId = providerId ?? string.Empty;
            ProviderKind = providerKind;
        }

        public long RequestId { get; }
        public long RequestRevision { get; }
        public DialogueOption? OptionHint { get; }
        public long PlayerMessageId { get; }
        internal volatile DialogueOrigin Actual;
        public string ProviderId { get; }
        public LLMProviderKind ProviderKind { get; }
    }

    public sealed class DialogueConversationSnapshot
    {
        public DialogueConversationSnapshot(
            string npcId,
            long revision,
            DialoguePendingInfo pending,
            IReadOnlyList<DialogueMessage> messages)
        {
            NpcId = npcId ?? string.Empty;
            Revision = revision;
            Pending = pending;
            Messages = messages ?? Array.Empty<DialogueMessage>();
        }

        public string NpcId { get; }
        public long Revision { get; }
        public DialoguePendingInfo Pending { get; }
        public IReadOnlyList<DialogueMessage> Messages { get; }
    }

    public static class DialogueOptionPrompts
    {
        public static string GetPlayerUtterance(DialogueOption option, string npcDisplayName)
        {
            var name = string.IsNullOrWhiteSpace(npcDisplayName) ? "你" : npcDisplayName;
            switch (option)
            {
                case DialogueOption.Greeting:
                    return "你好，" + name + "。";
                case DialogueOption.SmallTalk:
                    return "今天过得怎么样？";
                case DialogueOption.Inquire:
                    return "最近有什么需要帮忙的吗？";
                case DialogueOption.Farewell:
                    return "我先走了，回头见。";
                default:
                    throw new ArgumentOutOfRangeException(nameof(option), option, "Unsupported dialogue option.");
            }
        }
    }

    internal static class DialogueFailureText
    {
        public static string ForMessage(DialogueFailureKind failureKind, string failureReason, LLMProviderKind? kind = null)
        {
            switch (failureKind)
            {
                case DialogueFailureKind.QueueFull:
                    return "请求过多，未提交；可再次点击快捷短语或发送消息重试。";
                case DialogueFailureKind.Timeout:
                    return "未收到回复（Timeout）；可再次点击快捷短语或发送消息重试。";
                case DialogueFailureKind.Cancelled:
                    return "该请求已取消或被新请求取代；可再次点击快捷短语或发送消息重试。";
                case DialogueFailureKind.ProviderUnavailable:
                    if (kind == LLMProviderKind.External)
                        return failureReason + "；可再次发送消息重试。";
                    return "Mock 服务不可用；可再次点击快捷短语或发送消息重试。";
                case DialogueFailureKind.UnexpectedFailure:
                    return "对话请求异常；可再次点击快捷短语或发送消息重试。";
                case DialogueFailureKind.InvalidOutput:
                    return "回复校验失败（" + (string.IsNullOrEmpty(failureReason) ? "InvalidOutput" : failureReason) +
                           "）；可再次点击快捷短语或发送消息重试。";
                case DialogueFailureKind.Disposed:
                    return "对话已停止。";
                default:
                    return "对话请求未完成；可再次点击快捷短语或发送消息重试。";
            }
        }

        /// <summary>
        /// Neutral NPC-to-NPC failure text. An NPC conversation has no player retry action, so this
        /// must never reuse the player-facing "click a quick phrase or send a message to retry" hint.
        /// The structured failure kind/reason remain on the record.
        /// </summary>
        public static string ForNpcConversationMessage(DialogueFailureKind failureKind, string failureReason)
        {
            switch (failureKind)
            {
                case DialogueFailureKind.InvalidOutput:
                    return "NPC 对话中断：台词校验失败（" +
                           (string.IsNullOrEmpty(failureReason) ? "InvalidOutput" : failureReason) + "）";
                case DialogueFailureKind.QueueFull:
                    return "NPC 对话中断：请求过多。";
                case DialogueFailureKind.Timeout:
                    return "NPC 对话中断：未收到回复（Timeout）。";
                case DialogueFailureKind.Cancelled:
                    return "NPC 对话中断：请求已取消。";
                case DialogueFailureKind.ProviderUnavailable:
                    return "NPC 对话中断：服务不可用。";
                case DialogueFailureKind.UnexpectedFailure:
                    return "NPC 对话中断：请求异常。";
                case DialogueFailureKind.Disposed:
                    return "NPC 对话已停止。";
                default:
                    return "NPC 对话中断：请求未完成。";
            }
        }
    }

    internal static class DialogueJsonText
    {
        public static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length + 8);
            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                switch (character)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (character < 0x20)
                        {
                            builder.Append("\\u");
                            builder.Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(character);
                        }

                        break;
                }
            }

            return builder.ToString();
        }
    }
}
