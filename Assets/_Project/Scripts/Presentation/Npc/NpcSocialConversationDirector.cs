using System;
using System.Collections.Generic;
using Hearthvale.LLM;
using Hearthvale.Agents;

namespace Hearthvale.Presentation.Npc
{
    public sealed class NpcSocialConversationConfig
    {
        public double SelectionIntervalSeconds = 5.0;
        public double InviteTimeoutSeconds = 10.0;
        public double TurnIntervalSeconds = 1.5;
        public int MaxTurns = 6;
        public double MaxConversationSeconds = 20.0;
        public double CooldownSeconds = 5.0;
        public float SocialSeekThreshold = 70.0f;

        public bool TryValidate(out string error)
        {
            if (!(SelectionIntervalSeconds > 0d)) { error = "SelectionIntervalSeconds must be positive."; return false; }
            if (!(InviteTimeoutSeconds > 0d)) { error = "InviteTimeoutSeconds must be positive."; return false; }
            if (!(TurnIntervalSeconds > 0d)) { error = "TurnIntervalSeconds must be positive."; return false; }
            if (MaxTurns < 1) { error = "MaxTurns must be at least 1."; return false; }
            if (!(MaxConversationSeconds > 0d)) { error = "MaxConversationSeconds must be positive."; return false; }
            if (!(CooldownSeconds >= 0d)) { error = "CooldownSeconds cannot be negative."; return false; }
            if (SocialSeekThreshold < 0f || SocialSeekThreshold > 100f) { error = "SocialSeekThreshold must be within 0..100."; return false; }
            error = null;
            return true;
        }
    }

    public sealed class NpcSocialCandidate
    {
        public string NpcId = string.Empty;
        public string DisplayName = string.Empty;
        public string Occupation = string.Empty;
        public float X;
        public float Z;
        public bool IsDoing;
        public bool IsResting;
        public float Social;
        public float Fatigue;
        public bool Slacking;
        public bool StoppedForInvite;
        public bool ExternallyBusy;
        public bool RequestBusy;
    }

    public enum NpcSocialConversationPhase
    {
        Idle = 0,
        Inviting = 1,
        Active = 2,
        Cooldown = 3
    }

    public enum NpcSocialHoldKind
    {
        Begin = 0,
        End = 1
    }

    public sealed class NpcSocialHoldAction
    {
        public NpcSocialHoldKind Kind;
        public string NpcA = string.Empty;
        public string NpcB = string.Empty;
        public string Reason = string.Empty;
    }

    public sealed class NpcSocialLineAction
    {
        public string SpeakerNpcId = string.Empty;
        public string SpeakerDisplayName = string.Empty;
        public string SpeakerOccupation = string.Empty;
        public string ListenerNpcId = string.Empty;
        public string ListenerDisplayName = string.Empty;
        public string ListenerOccupation = string.Empty;
        public bool Success;
        public DialogueResponse Response;
        public DialogueFailureKind FailureKind;
        public DialogueValidationError ValidationError;
        public string FailureReason = string.Empty;
        public string ProviderId = string.Empty;
        public LLMProviderKind ProviderKind;
        public double AtTimeSeconds;
    }

    public sealed class NpcSocialTickResult
    {
        public readonly List<NpcSocialHoldAction> Holds = new List<NpcSocialHoldAction>();
        public readonly List<NpcSocialLineAction> Lines = new List<NpcSocialLineAction>();

        public void Clear()
        {
            Holds.Clear();
            Lines.Clear();
        }
    }

    /// <summary>
    /// Deterministic, engine-free director for autonomous two-person NPC conversations. Encapsulates
    /// selection, invitation/accept/reject/timeout, simulation-time pacing, end conditions and
    /// cooldown. It never touches Needs/Utility, occupancy, navigation or Transform; the host maps the
    /// emitted hold/line actions to routine holds and dialogue history.
    /// </summary>
    public sealed class NpcSocialConversationDirector
    {
        private const int RecentOwnLineWindow = 3;

        private sealed class Conversation
        {
            public string InitiatorId = string.Empty;
            public string TargetId = string.Empty;
            public NpcSocialConversationPhase Phase;
            public double InviteDeadline;
            public double InvitedAt;
            public bool Slack;
            public long Ordinal;
            public double StartTime;
            public double NextTurnAt;
            public int TurnIndex;
            public string LastLine = string.Empty;
            public bool RemoveMe;
            public string EndReason = string.Empty;
        }

        private readonly NpcSocialConversationConfig _config;
        private readonly INpcConversationLineSource _lineSource;
        private readonly List<Conversation> _conversations = new List<Conversation>();
        private readonly Dictionary<string, double> _cooldownUntil = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> _recentOwnLines = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly Dictionary<(string,string), long> _sessions = new Dictionary<(string,string), long>();
        internal NpcAffinityLedger Ledger { get; set; }
        internal Func<string,string,long,int,double> Sample = ConversationWillingness.Draw;
        internal event Action<bool, bool> Invitation; // slack, accepted
        private double _nowSeconds;
        private double _nextSelectionAtSeconds;

        public NpcSocialConversationDirector(
            INpcConversationLineSource lineSource,
            NpcSocialConversationConfig config = null)
        {
            _lineSource = lineSource ?? throw new ArgumentNullException(nameof(lineSource));
            _config = config ?? new NpcSocialConversationConfig();
            if (!_config.TryValidate(out var error))
            {
                throw new ArgumentException(error, nameof(config));
            }
        }

        public NpcSocialConversationConfig Config => _config;

        public int ConversationCount => _conversations.Count;

        public bool IsInConversation(string npcId)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                return false;
            }

            for (var index = 0; index < _conversations.Count; index++)
            {
                var conv = _conversations[index];
                if (!conv.RemoveMe && (conv.InitiatorId == npcId || conv.TargetId == npcId))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryGetConversationPartner(string npcId, out string otherNpcId)
        {
            otherNpcId = null;
            if (string.IsNullOrEmpty(npcId))
            {
                return false;
            }

            for (var index = 0; index < _conversations.Count; index++)
            {
                var conv = _conversations[index];
                if (conv.RemoveMe)
                {
                    continue;
                }

                if (conv.InitiatorId == npcId) { otherNpcId = conv.TargetId; return true; }
                if (conv.TargetId == npcId) { otherNpcId = conv.InitiatorId; return true; }
            }

            return false;
        }

        public NpcSocialConversationPhase GetPhase(string npcId)
        {
            if (TryGetConversation(out var conv, npcId))
            {
                return conv.Phase;
            }

            return _cooldownUntil.TryGetValue(npcId ?? string.Empty, out var until) && _nowSeconds < until
                ? NpcSocialConversationPhase.Cooldown
                : NpcSocialConversationPhase.Idle;
        }

        public void RequestEvaluationNow()
        {
            _nextSelectionAtSeconds = _nowSeconds;
        }

        internal void SetCooldownForTests(string id, double until) => _cooldownUntil[id] = until;

        internal void ForceActiveForTests(string initiatorId, string targetId, double nowSeconds)
        {
            if (string.IsNullOrEmpty(initiatorId) || string.IsNullOrEmpty(targetId) || initiatorId == targetId)
            {
                return;
            }

            for (var index = _conversations.Count - 1; index >= 0; index--)
            {
                var existing = _conversations[index];
                if (existing.InitiatorId == initiatorId || existing.TargetId == initiatorId ||
                    existing.InitiatorId == targetId || existing.TargetId == targetId)
                {
                    _conversations.RemoveAt(index);
                }
            }

            _conversations.Add(new Conversation
            {
                InitiatorId = initiatorId,
                TargetId = targetId,
                Phase = NpcSocialConversationPhase.Active,
                StartTime = nowSeconds,
                NextTurnAt = nowSeconds + _config.TurnIntervalSeconds,
                TurnIndex = 0,
                LastLine = string.Empty
            });
        }
        public void Reset()
        {
            _conversations.Clear();
            _cooldownUntil.Clear();
            _sessions.Clear();
            _recentOwnLines.Clear();
            _nowSeconds = 0d;
            _nextSelectionAtSeconds = 0d;
        }

        public void Advance(
            double nowSeconds,
            double deltaSeconds,
            IReadOnlyList<NpcSocialCandidate> candidates,
            NpcSocialTickResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (deltaSeconds <= 0) return;
            _nowSeconds = nowSeconds;

            for (var index = 0; index < _conversations.Count; index++)
            {
                var conv = _conversations[index];
                if (conv.RemoveMe)
                {
                    continue;
                }

                if (conv.Phase == NpcSocialConversationPhase.Inviting && nowSeconds > conv.InvitedAt)
                {
                    ResolveInvitation(conv, candidates, nowSeconds, result);
                }
            }

            for (var index = 0; index < _conversations.Count; index++)
            {
                var conv = _conversations[index];
                if (conv.RemoveMe || conv.Phase != NpcSocialConversationPhase.Active)
                {
                    continue;
                }

                if (nowSeconds - conv.StartTime >= _config.MaxConversationSeconds)
                {
                    EndConversation(conv, nowSeconds, result, "Duration");
                    continue;
                }

                if (nowSeconds >= conv.NextTurnAt)
                {
                    EmitTurn(conv, candidates, nowSeconds, result);
                }
            }

            _conversations.RemoveAll(conv => conv.RemoveMe);

            if (nowSeconds >= _nextSelectionAtSeconds)
            {
                _nextSelectionAtSeconds = nowSeconds + _config.SelectionIntervalSeconds;
                TryStartInvitation(candidates, nowSeconds);
            }
        }

        private static bool TryFind(IReadOnlyList<NpcSocialCandidate> candidates, string npcId, out NpcSocialCandidate candidate)
        {
            candidate = default;
            if (candidates == null || string.IsNullOrEmpty(npcId))
            {
                return false;
            }

            for (var index = 0; index < candidates.Count; index++)
            {
                var current = candidates[index];
                if (!string.IsNullOrEmpty(current.NpcId) && string.Equals(current.NpcId, npcId, StringComparison.Ordinal))
                {
                    candidate = current;
                    return true;
                }
            }

            return false;
        }

        private void TryStartInvitation(IReadOnlyList<NpcSocialCandidate> candidates, double nowSeconds)
        {
            string bestMinId = null;
            string bestMaxId = null;
            string bestInitiatorId = null;
            string bestTargetId = null;
            var bestDistance = double.MaxValue;

            var count = candidates == null ? 0 : candidates.Count;
            for (var i = 0; i < count; i++)
            {
                var a = candidates[i];
                if (string.IsNullOrEmpty(a.NpcId) || !IsIndividuallyEligible(a, nowSeconds))
                {
                    continue;
                }

                for (var j = i + 1; j < count; j++)
                {
                    var b = candidates[j];
                    if (string.IsNullOrEmpty(b.NpcId) || !IsIndividuallyEligible(b, nowSeconds))
                    {
                        continue;
                    }

                    var distance = DistanceSquared(a, b);
                    if (!NpcTalk.WithinInvitationRange(distance))
                    {
                        continue;
                    }

                    var aBelow = a.Social <= _config.SocialSeekThreshold;
                    var bBelow = b.Social <= _config.SocialSeekThreshold;
                    if (!aBelow && !bBelow)
                    {
                        continue;
                    }

                    string initiatorId;
                    string targetId;
                    if (aBelow && !bBelow) { initiatorId = a.NpcId; targetId = b.NpcId; }
                    else if (bBelow && !aBelow) { initiatorId = b.NpcId; targetId = a.NpcId; }
                    else
                    {
                        initiatorId = string.CompareOrdinal(a.NpcId, b.NpcId) <= 0 ? a.NpcId : b.NpcId;
                        targetId = initiatorId == a.NpcId ? b.NpcId : a.NpcId;
                    }

                    var minId = string.CompareOrdinal(a.NpcId, b.NpcId) <= 0 ? a.NpcId : b.NpcId;
                    var maxId = minId == a.NpcId ? b.NpcId : a.NpcId;
                    if (IsBetterPair(distance, minId, maxId, bestDistance, bestMinId, bestMaxId))
                    {
                        bestDistance = distance;
                        bestMinId = minId;
                        bestMaxId = maxId;
                        bestInitiatorId = initiatorId;
                        bestTargetId = targetId;
                    }
                }
            }

            if (bestInitiatorId == null)
            {
                return;
            }

            Invite(bestInitiatorId, bestTargetId, nowSeconds, false);
        }

        internal bool TryInviteSlack(NpcSocialCandidate from, NpcSocialCandidate to, double now)
        {
            if (from == null || to == null || from.NpcId == to.NpcId || !from.Slacking ||
                !IsIndividuallyEligible(from, now, true) || !IsIndividuallyEligible(to, now) ||
                !NpcTalk.WithinInvitationRange(DistanceSquared(from, to))) return false;
            Invite(from.NpcId, to.NpcId, now, true);
            return true;
        }

        private void Invite(string from, string to, double nowSeconds, bool slack)
        {
            _conversations.Add(new Conversation
            {
                InitiatorId = from,
                TargetId = to,
                Slack = slack,
                InvitedAt = nowSeconds,
                Phase = NpcSocialConversationPhase.Inviting,
                InviteDeadline = nowSeconds + _config.InviteTimeoutSeconds
            });
            Invitation?.Invoke(slack, false);
        }

        internal void Interrupt(string id, double now, NpcSocialTickResult result)
        {
            if (!TryGetConversation(out var conv, id)) return;
            if (conv.Phase == NpcSocialConversationPhase.Active)
                EndConversation(conv, now, result, "Interrupted");
            _conversations.Remove(conv);
        }

        private static bool IsBetterPair(
            double distance, string minId, string maxId,
            double bestDistance, string bestMinId, string bestMaxId)
        {
            if (bestMinId == null)
            {
                return true;
            }

            if (distance < bestDistance) return true;
            if (distance > bestDistance) return false;
            var minCompare = string.CompareOrdinal(minId, bestMinId);
            if (minCompare != 0) return minCompare < 0;
            return string.CompareOrdinal(maxId, bestMaxId) < 0;
        }

        internal bool IsIndividuallyEligible(NpcSocialCandidate candidate, double nowSeconds, bool allowSlack = false)
        {
            if ((!candidate.IsDoing && !(allowSlack && candidate.StoppedForInvite)) ||
                candidate.IsResting || candidate.ExternallyBusy || candidate.RequestBusy ||
                (candidate.Slacking && !allowSlack))
            {
                return false;
            }

            return IsAvailable(candidate.NpcId, nowSeconds);
        }

        internal bool IsAvailable(string id, double now) => !IsInConversation(id) &&
            (!_cooldownUntil.TryGetValue(id, out var until) || now >= until);

        private void ResolveInvitation(
            Conversation conv,
            IReadOnlyList<NpcSocialCandidate> candidates,
            double nowSeconds,
            NpcSocialTickResult result)
        {
            if (nowSeconds >= conv.InviteDeadline)
            {
                CancelConversation(conv);
                return;
            }
            if (!TryFind(candidates, conv.InitiatorId, out var initiator))
            {
                CancelConversation(conv);
                return;
            }

            if (!IsEligibleExcluding(initiator, conv, nowSeconds))
            {
                CancelConversation(conv);
                return;
            }

            if (!TryFind(candidates, conv.TargetId, out var target)) return;
            var targetEligible = IsEligibleExcluding(target, conv, nowSeconds) &&
                                 NpcTalk.WithinInvitationRange(DistanceSquared(initiator, target));
            if (!targetEligible)
            {
                Ledger?.RejectInvitation(conv.InitiatorId, conv.TargetId, nowSeconds);
                CancelConversation(conv);
                return;
            }

            var key = (conv.InitiatorId, conv.TargetId);
            _sessions.TryGetValue(key, out var ordinal);
            conv.Ordinal = _sessions[key] = ordinal + 1;
            conv.Phase = NpcSocialConversationPhase.Active;
            Invitation?.Invoke(conv.Slack, true);
            conv.StartTime = nowSeconds;
            conv.NextTurnAt = nowSeconds + _config.TurnIntervalSeconds;
            conv.TurnIndex = 0;
            conv.LastLine = string.Empty;
            result.Holds.Add(new NpcSocialHoldAction
            {
                Kind = NpcSocialHoldKind.Begin,
                NpcA = conv.InitiatorId,
                NpcB = conv.TargetId
            });
        }

        private bool IsEligibleExcluding(NpcSocialCandidate candidate, Conversation except, double nowSeconds)
        {
            if ((!candidate.IsDoing && !(except.Slack && candidate.NpcId == except.InitiatorId && candidate.StoppedForInvite)) ||
                candidate.IsResting || candidate.ExternallyBusy ||
                candidate.Slacking != (except.Slack && candidate.NpcId == except.InitiatorId))
            {
                return false;
            }

            if (_cooldownUntil.TryGetValue(candidate.NpcId, out var until) && nowSeconds < until)
            {
                return false;
            }

            for (var index = 0; index < _conversations.Count; index++)
            {
                var other = _conversations[index];
                if (ReferenceEquals(other, except) || other.RemoveMe)
                {
                    continue;
                }

                if (other.InitiatorId == candidate.NpcId || other.TargetId == candidate.NpcId)
                {
                    return false;
                }
            }

            return true;
        }

        private void EmitTurn(
            Conversation conv,
            IReadOnlyList<NpcSocialCandidate> candidates,
            double nowSeconds,
            NpcSocialTickResult result)
        {
            var speakerId = conv.TurnIndex % 2 == 0 ? conv.InitiatorId : conv.TargetId;
            var listenerId = speakerId == conv.InitiatorId ? conv.TargetId : conv.InitiatorId;
            if (!TryFind(candidates, speakerId, out var speaker) || !TryFind(candidates, listenerId, out var listener))
            {
                EndConversation(conv, nowSeconds, result, "ParticipantUnavailable");
                return;
            }

            var departure = ConversationWillingness.Reason(Ledger?.Get(speakerId, listenerId) ?? 50,
                speaker.Fatigue, false, Sample(speakerId, listenerId, conv.Ordinal, conv.TurnIndex));
            var request = new NpcConversationLineRequest(
                speaker.NpcId, speaker.DisplayName, speaker.Occupation,
                listener.NpcId, listener.DisplayName, listener.Occupation,
                conv.LastLine, conv.TurnIndex, GetRecentOwnLines(speakerId), departure);
            var lineResult = _lineSource.Generate(request);

            var action = new NpcSocialLineAction
            {
                SpeakerNpcId = speaker.NpcId,
                SpeakerDisplayName = speaker.DisplayName,
                SpeakerOccupation = speaker.Occupation,
                ListenerNpcId = listener.NpcId,
                ListenerDisplayName = listener.DisplayName,
                ListenerOccupation = listener.Occupation,
                Success = lineResult != null && lineResult.Success,
                AtTimeSeconds = nowSeconds
            };

            if (lineResult == null)
            {
                action.FailureKind = DialogueFailureKind.UnexpectedFailure;
                action.ValidationError = DialogueValidationError.None;
                action.FailureReason = "Line source returned no result.";
            }
            else
            {
                action.Response = lineResult.Response;
                action.FailureKind = lineResult.FailureKind;
                action.ValidationError = lineResult.ValidationError;
                action.FailureReason = lineResult.FailureReason;
                action.ProviderId = lineResult.ProviderId;
                action.ProviderKind = lineResult.ProviderKind;
            }

            result.Lines.Add(action);

            if (!action.Success)
            {
                EndConversation(conv, nowSeconds, result, "LineFailure");
                return;
            }

            conv.LastLine = action.Response.Text;
            RecordOwnLine(speakerId, action.Response.Text);
            conv.TurnIndex++;

            var endedByLeave = action.Response.Intent == DialogueIntent.Leave;
            var endedByTurns = conv.TurnIndex >= _config.MaxTurns;
            if (endedByLeave || endedByTurns)
            {
                EndConversation(conv, nowSeconds, result, endedByLeave ? "Leave" : "TurnLimit");
                return;
            }

            conv.NextTurnAt = nowSeconds + _config.TurnIntervalSeconds;
        }

        private void EndConversation(Conversation conv, double nowSeconds, NpcSocialTickResult result, string reason)
        {
            if (conv.RemoveMe)
            {
                return;
            }

            conv.RemoveMe = true;
            conv.EndReason = reason;
            if (conv.TurnIndex >= 2 && (reason == "Leave" || reason == "TurnLimit" || reason == "Duration"))
                Ledger?.CompleteConversation(conv.InitiatorId, conv.TargetId, nowSeconds);
            _cooldownUntil[conv.InitiatorId] = nowSeconds + _config.CooldownSeconds;
            _cooldownUntil[conv.TargetId] = nowSeconds + _config.CooldownSeconds;
            if (conv.Phase == NpcSocialConversationPhase.Active)
            {
                result.Holds.Add(new NpcSocialHoldAction
                {
                    Kind = NpcSocialHoldKind.End,
                    NpcA = conv.InitiatorId,
                    NpcB = conv.TargetId,
                    Reason = reason
                });
            }
        }

        private void CancelConversation(Conversation conv)
        {
            conv.RemoveMe = true;
        }

        private bool TryGetConversation(out Conversation conversation, string npcId)
        {
            conversation = null;
            for (var index = 0; index < _conversations.Count; index++)
            {
                var conv = _conversations[index];
                if (conv.RemoveMe)
                {
                    continue;
                }

                if (conv.InitiatorId == npcId || conv.TargetId == npcId)
                {
                    conversation = conv;
                    return true;
                }
            }

            return false;
        }

        private IReadOnlyList<string> GetRecentOwnLines(string npcId)
        {
            if (_recentOwnLines.TryGetValue(npcId, out var lines))
            {
                return lines.ToArray();
            }

            return Array.Empty<string>();
        }

        private void RecordOwnLine(string npcId, string text)
        {
            if (!_recentOwnLines.TryGetValue(npcId, out var lines))
            {
                lines = new List<string>(RecentOwnLineWindow);
                _recentOwnLines[npcId] = lines;
            }

            lines.Add(text);
            while (lines.Count > RecentOwnLineWindow)
            {
                lines.RemoveAt(0);
            }
        }

        private static double DistanceSquared(NpcSocialCandidate a, NpcSocialCandidate b) =>
            NpcTalk.DistanceSquared(a.X, a.Z, b.X, b.Z);
    }
}
