using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hearthvale.LLM
{
    // One instance per player conversation. Never enumerate the shared, mixed roster history.
    public sealed class EvaluationTranscript
    {
        private readonly Queue<string> _lines = new Queue<string>(12);
        private readonly string _npcId;
        private Guid? _runtime;
        private long _lastId;
        private bool _sealed;
        internal string Provider { get; private set; }

        public EvaluationTranscript(string npcId) => _npcId = npcId;

        public void Record(DialogueCompletion completion, DialogueMessage published)
        {
            if (_sealed || completion?.Request == null || published == null ||
                completion.Request.RequestId <= _lastId || (_runtime.HasValue && _runtime != completion.Request.RuntimeSessionId) ||
                published.NpcId != _npcId || published.Speaker != DialogueSpeaker.Npc ||
                published.SourceKind != DialogueSourceKind.ExternalProvider ||
                !completion.Succeeded || completion.ProviderKind != LLMProviderKind.External ||
                completion.Request.NpcId != _npcId || published.RequestId != completion.Request.RequestId) return;
            _runtime = completion.Request.RuntimeSessionId;
            _lastId = completion.Request.RequestId;
            Provider = completion.ProviderId;
            var request = completion.Request.ProviderRequest;
            if (request.Context?.SilenceSeconds == null) Add("player", request.PlayerUtterance, 100);
            Add("npc", published.Text, 300);
        }

        private void Add(string speaker, string text, int limit)
        {
            var starts = StringInfo.ParseCombiningCharacters(text);
            if (starts.Length > limit) text = text.Substring(0, starts[limit]);
            if (_lines.Count == 12) _lines.Dequeue();
            _lines.Enqueue("{\"role\":\"" + speaker + "\",\"text\":\"" + DialogueJsonText.Escape(text) + "\"}");
        }

        internal bool TrySeal(Guid runtime, string npcId)
        {
            if (_sealed || Provider == null || _runtime != runtime || npcId != _npcId) return false;
            _sealed = true;
            return true;
        }

        internal string Freeze() => "[" + string.Join(",", _lines) + "]";
    }
}
