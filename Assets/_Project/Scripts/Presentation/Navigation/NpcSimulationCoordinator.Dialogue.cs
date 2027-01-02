using System;
using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.Presentation.Npc;

namespace Hearthvale.Presentation.Navigation
{
    public sealed partial class NpcSimulationCoordinator
    {
        private readonly Dictionary<string, (PlayerConversation conversation, long id)> _visitOwners =
            new Dictionary<string, (PlayerConversation, long)>();
        private PlayerConversation _conversation;
        private PlayerConversation _evaluating;
        private EvaluationTranscript _transcript;
        private NpcRuntimeAgent _boundAgent;
        private NpcRuntimeAgent _evaluationAgent;
        private long _evaluationId;
        private long _lastSilenceFrame = long.MinValue;
        private Action<DialogueCompletion, DialogueMessage> _onCommitted;
        private double DialogueTime => _boundSession.CurrentSnapshot.TotalGameSeconds / 60d;
        internal NpcAffinityLedger Affinity { get; private set; }
        internal bool HasPlayerConversation => _conversation != null;

        internal bool Cooling(string id) => id != null && _isBound && Affinity != null &&
            !_boundSession.IsDisposed && Affinity.Cooling(id, DialogueTime);

        private NpcRuntimeAgent AgentById(string id)
        {
            foreach (var agent in npcAgents)
                if (agent != null && agent.NpcId.Value == id) return agent;
            return null;
        }

        internal DialogueContext CreateContext(string id, int? silence = null)
        {
            var agent = AgentById(id);
            if (agent == null || Affinity == null || Cooling(id)) return null;
            var card = agent.Definition.Persona;
            var profile = agent.Definition.DisplayName + "，" + NpcRosterView.JobZh(agent.Definition.Occupation) +
                "。性格：" + card.Personality + "。喜欢：" + string.Join("、", card.Likes) +
                "。讨厌：" + string.Join("、", card.Dislikes) + "。说话风格：" + card.SpeechStyle +
                "。自身标签：" + string.Join("、", card.Traits);
            var driver = FindDriver(id);
            var active = _conversation?.NpcId == id ? _conversation : null;
            var working = active == null && driver != null && driver.IsBound && !driver.IsRestingForRequest &&
                          !driver.Slacking && driver.CurrentActivity == NpcActivityKind.Work &&
                          driver.CurrentPhase == NpcActivityPhase.Doing && !driver.IsConversationHeld;
            var fatigue = driver == null ? 0f : driver.CurrentNeeds.Fatigue;
            var affinity = Affinity.Get(id);
            var sample = ConversationWillingness.Draw(id, NpcAffinityLedger.Player,
                active?.Ordinal ?? Affinity.NextOrdinal(id), active?.Turns ?? 0);
            return new DialogueContext(profile, affinity, ConversationWillingness.Tone(affinity), working,
                ConversationWillingness.FatigueBand(fatigue),
                ConversationWillingness.Reason(affinity, fatigue, working, sample), silence);
        }

        internal void SubmissionFailed(string id)
        {
            if (_boundDialogueNpc == id && _dialogueRuntime.GetPendingRequestId(id) == 0)
                _boundTurnId = 0;
        }

        private void AdvanceSilence(WorldTimeSnapshot snapshot)
        {
            if (_conversation == null || _boundTurnId != 0) return;
            var action = _conversation.Poll(DialogueTime);
            if (action == SilenceAction.End)
            {
                FinishConversation();
                return;
            }
            if (action != SilenceAction.FollowUp) return;
            var id = _boundDialogueNpc;
            var context = CreateContext(id, Math.Max(15, (int)(DialogueTime - _conversation.LastLine)));
            var profile = new LLMNpcProfile(_boundAgent.Definition.DisplayName,
                NpcRosterView.JobZh(_boundAgent.Definition.Occupation));
            var status = _dialogueRuntime.SubmitFollowUp(id, profile, snapshot, context);
            if (status == DialogueSubmitStatus.Accepted)
            {
                _boundTurnId = _dialogueRuntime.GetPendingRequestId(id);
                _conversation.Submitted(_boundTurnId, DialogueTime, true);
            }
            else if (status != DialogueSubmitStatus.QueueFull)
                _dialogueRuntime.AppendRequestNotice(id, "补话未能提交。", snapshot);
        }

        private void CommitTurn(DialogueCompletion result, DialogueMessage message)
        {
            var request = result.Request;
            if (request.RequestId == _evaluationId && _evaluating != null)
            {
                if (result.Succeeded && result.EvaluationDelta.HasValue &&
                    request.NpcId == _evaluating.NpcId && request.ConversationRevision == _evaluating.Ordinal &&
                    _evaluationAgent != null && _evaluationAgent == AgentById(request.NpcId))
                    _evaluating.Evaluated(result.EvaluationDelta.Value, DialogueTime);
                InvalidateEvaluation();
                return;
            }
            if (_conversation == null || request.RequestId != _boundTurnId || request.NpcId != _boundDialogueNpc)
                return;

            _boundTurnId = 0;
            if (!result.Succeeded) return;
            _transcript.Record(result, message);
            var published = message.Speaker == DialogueSpeaker.Npc;
            var declined = result.Response.RequestDeclined || (!published && result.Response.RequestPlace != null);
            _conversation.Replied(DialogueTime, request.ProviderRequest.Context?.SilenceSeconds != null,
                published, declined, result.Response.Intent == DialogueIntent.Leave);
            if (_conversation.Ended) FinishConversation();
        }

        private void FinishConversation()
        {
            _dialogueRuntime.AppendRequestNotice(_boundDialogueNpc, "本次对话已结束。", _boundSession.CurrentSnapshot);
            _dialoguePanel.ShowEnded();
            StartEvaluation();
            ClearBinding();
        }

        private void StartEvaluation()
        {
            _evaluationId = _dialogueRuntime.Evaluate(_boundDialogueNpc, _conversation.Ordinal, _transcript);
            if (_evaluationId == 0) return;
            _evaluating = _conversation;
            _evaluationAgent = _boundAgent;
        }

        internal string SelectedDialogueId { get; private set; }

        internal void SelectionChanged(string id)
        {
            SelectedDialogueId = id;
            if (_evaluating != null && _evaluating.NpcId != id) InvalidateEvaluation();
            if (_conversation != null && _conversation.NpcId != id) ReleasePlayerDialogue(_dialoguePanel);
        }

        private void InvalidateEvaluation()
        {
            if (_evaluationId != 0 && HasDialogueRuntime) _dialogueRuntime.CancelEvaluation();
            _evaluationId = 0;
            _evaluating = null;
            _evaluationAgent = null;
        }

        private void ClearBinding()
        {
            _conversation = null;
            _transcript = null;
            _boundAgent = null;
            _dialoguePanel = null;
            _boundDialogueNpc = null;
            _boundTurnId = 0;
        }
    }
}
