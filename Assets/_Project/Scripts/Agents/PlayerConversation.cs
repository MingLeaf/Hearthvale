using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hearthvale.Agents
{
    public enum SilenceAction { None, FollowUp, End }

    public sealed class PlayerConversation
    {
        private readonly NpcAffinityLedger _ledger;
        private double _deadline = double.PositiveInfinity;
        private int _consecutive;
        private bool _rewarded;
        private bool _evaluated;
        private long _lastTurn;
        private readonly HashSet<long> _completed = new HashSet<long>();

        internal PlayerConversation(NpcAffinityLedger ledger, string npcId, long ordinal)
        {
            _ledger = ledger;
            NpcId = npcId;
            Ordinal = ordinal;
        }

        public string NpcId { get; }
        public long Ordinal { get; }
        public int Turns { get; private set; }
        public int Net { get; private set; }
        public bool Ended { get; private set; }
        public double LastLine { get; private set; }

        public void Submitted(long id, double now, bool followUp)
        {
            if (Ended || id <= _lastTurn) return;
            _lastTurn = id;
            Turns++;
            _deadline = double.PositiveInfinity;
            if (followUp) return;
            if (_ledger.ChargeVisit(NpcId, now)) Rule(-2, now, "再次交谈", "visit/" + id);
            if (_consecutive > 0 && now <= LastLine + 15 && !_rewarded)
            {
                Rule(1, now, "回应补话", "response/" + id);
                _rewarded = true;
            }
            _consecutive = 0;
        }

        public void Replied(double now, bool followUp, bool published, bool declined, bool leave)
        {
            if (Ended) return;
            if (published)
            {
                if (followUp) _consecutive++;
                LastLine = now;
                _deadline = now + 15;
            }
            if (leave) Close(now, true);
            else if (declined) _ledger.StartWindow(NpcId, now, false);
        }

        public SilenceAction Poll(double now)
        {
            if (Ended || now < _deadline) return SilenceAction.None;
            _deadline = double.PositiveInfinity;
            if (_consecutive < 2) return SilenceAction.FollowUp;
            Close(now, true);
            return SilenceAction.End;
        }

        public void Close(double now, bool farewell)
        {
            if (Ended) return;
            Ended = true;
            if (!farewell) return;
            if (_consecutive >= 2) Rule(-1, now, "连续补话未回应", "silence/" + _lastTurn);
            _ledger.StartWindow(NpcId, now, true);
        }

        public void CompletedVisit(long requestId, double now)
        {
            if (_completed.Add(requestId)) Rule(2, now, "赴约完成", "arrival/" + requestId);
        }

        public void Evaluated(int delta, double now)
        {
            if (!Ended || _evaluated) return;
            _evaluated = true;
            Net += _ledger.Apply(this, Math.Max(-2, Math.Min(2, delta)), now,
                delta < 0 ? "交谈负向评价" : "交谈正向评价", "evaluation", true);
        }

        private void Rule(int amount, double now, string reason, string key) =>
            Net += _ledger.Apply(this, amount, now, reason, key, false);
    }

    public static class ConversationWillingness
    {
        public static string Tone(int value) => value >= 70 ? "亲近" : value >= 40 ? "一般" : value >= 20 ? "冷淡" : "厌烦";

        public static string FatigueBand(float value) => value <= 40 ? "不累" : value < 80 ? "疲倦" : "很累";

        public static double Probability(int affinity, float fatigue, bool working) =>
            Math.Min(450d, Math.Max(0, 50 - affinity) * 4d + Math.Max(0d, fatigue - 40d) * 3d +
                (working ? 100 : 0)) / 1000d;

        public static string Reason(int affinity, float fatigue, bool working, double sample)
        {
            if (sample >= Probability(affinity, fatigue, working)) return null;
            return working ? "我手头正忙，下次再聊吧" : fatigue > 40 ? "我有点累了，改天再聊" : "我现在不想聊天";
        }

        public static double Draw(string speaker, string target, long ordinal, int turn)
        {
            var seed = string.Format(CultureInfo.InvariantCulture, "reply|{0}|{1}|{2}|{3}", speaker, target, ordinal, turn);
            return Sample(seed);
        }

        internal static uint Hash(string seed)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (byte b in Encoding.UTF8.GetBytes(seed)) hash = (hash ^ b) * 16777619;
                return hash;
            }
        }

        internal static double Sample(string seed)
        {
            unchecked
            {
                var hash = Hash(seed);
                hash ^= hash << 13;
                hash ^= hash >> 17;
                hash ^= hash << 5;
                return hash / 4294967296d;
            }
        }
    }
}
