using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hearthvale.Agents
{
    public sealed class NpcSlackSchedule
    {
        public readonly string Id;
        public readonly int Period;
        public readonly int Phase;
        private long _next;

        private NpcSlackSchedule(string id, int period, int phase, double now)
        {
            Id = id;
            Period = period;
            Phase = phase;
            _next = Bucket(now) + 1;
        }

        public static NpcSlackSchedule[] Bind(IEnumerable<string> ids, double now)
        {
            var sorted = new List<string>(ids);
            if (sorted.Count > 11) throw new ArgumentOutOfRangeException(nameof(ids));
            sorted.Sort((a,b) =>
            {
                int order = ConversationWillingness.Hash(a).CompareTo(ConversationWillingness.Hash(b));
                return order != 0 ? order : string.CompareOrdinal(a,b);
            });
            var result = new NpcSlackSchedule[sorted.Count];
            var used = new HashSet<int>();
            for (int i = 0; i < sorted.Count; i++)
            {
                int period = 115 + (int)(ConversationWillingness.Hash(sorted[i]) % 11);
                while (!used.Add(period)) period = period == 125 ? 115 : period + 1;
                result[i] = new NpcSlackSchedule(sorted[i], period, 10 + 22 * i, now);
            }
            Array.Sort(result, (a,b) => string.CompareOrdinal(a.Id,b.Id));
            return result;
        }

        private long Bucket(double now) => (long)Math.Floor((now - Phase) / Period);

        // Consume before eligibility checks. Never replay a backlog after a skipped frame.
        public bool Consume(double now, out long k)
        {
            k = Bucket(now);
            if (k < _next) return false;
            _next = k + 1;
            return true;
        }

        public double Draw(string domain, long k) =>
            ConversationWillingness.Sample(domain + "|" + Id + "|" + k.ToString(CultureInfo.InvariantCulture));

        public static double Probability(float fatigue) => Math.Min(.50, Math.Max(.05, fatigue / 200d));
        public static bool WantsTalk(double sample) => sample < .65;
    }

    public readonly struct NpcTalkCandidate
    {
        public readonly string Id;
        public readonly float X, Z;
        public readonly int Affinity;
        public readonly bool Available;
        public NpcTalkCandidate(string id, float x, float z, int affinity, bool available)
        {
            Id = id;
            X = x;
            Z = z;
            Affinity = affinity;
            Available = available;
        }
    }

    public static class NpcTalk
    {
        public const float InvitationRangeMeters = 4f;

        public static bool WithinInvitationRange(double distanceSquared) =>
            distanceSquared <= InvitationRangeMeters * InvitationRangeMeters;

        public static double DistanceSquared(float ax, float az, float bx, float bz)
        {
            double dx = (double)ax - bx, dz = (double)az - bz;
            return dx * dx + dz * dz;
        }

        public static string Choose(string self, IReadOnlyList<NpcTalkCandidate> row, double sample)
        {
            var options = new List<NpcTalkCandidate>();
            foreach (var item in row)
                if (item.Id != self && item.Available)
                    options.Add(item);
            if (options.Count == 0) return null;
            options.Sort((a,b) => string.CompareOrdinal(a.Id,b.Id));
            double total = 0, cumulative = 0;
            foreach (var option in options) total += Math.Log(Math.Max(1, option.Affinity));
            if (total == 0) return options[(int)(sample * options.Count)].Id;
            foreach (var option in options)
            {
                cumulative += Math.Log(Math.Max(1, option.Affinity));
                if (cumulative > sample * total) return option.Id;
            }
            return options[options.Count - 1].Id;
        }
    }
}
