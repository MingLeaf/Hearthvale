using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthvale.Agents
{
    public readonly struct AffinityChange
    {
        public readonly string From, To, Source, Reason, EventId;
        public readonly int Delta;
        public readonly double Time;

        internal AffinityChange(string from, string to, string source, string reason, string eventId, int delta, double time)
        {
            From = from;
            To = to;
            Source = source;
            Reason = reason;
            EventId = eventId;
            Delta = delta;
            Time = time;
        }
    }

    public sealed class NpcAffinityLedger
    {
        public const string Player = "player";
        private static readonly string[] Order =
        {
            "npc.farmer.mira", "npc.blacksmith.bran", "npc.merchant.sela",
            "npc.tavernkeeper.owen", "npc.woodcutter.tomas"
        };
        // The approved directional values take precedence over literal tag matches.
        private static readonly int[,] Initial =
        {
            { 0, 50, 50, 38, 62 },
            { 50, 0, 50, 62, 38 },
            { 50, 38, 0, 62, 26 },
            { 38, 50, 62, 0, 26 },
            { 74, 62, 26, 26, 0 }
        };

        private readonly Dictionary<(string, string), int> _values = new Dictionary<(string, string), int>();
        private readonly Dictionary<string, int> _daily = new Dictionary<string, int>();
        private readonly List<AffinityChange> _audit = new List<AffinityChange>();
        private readonly Dictionary<string, long> _ordinals = new Dictionary<string, long>();
        private readonly Dictionary<string, List<Window>> _windows = new Dictionary<string, List<Window>>();
        private readonly Dictionary<string, double> _cooldowns = new Dictionary<string, double>();
        private readonly Dictionary<(string, string), double> _rewardAt = new Dictionary<(string, string), double>();

        public void RejectInvitation(string from, string to, double time) =>
            ChangePair(from, to, -1, time, "邀请被拒");

        public void CompleteConversation(string a, string b, double time)
        {
            var pair = string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
            if (_rewardAt.TryGetValue(pair, out var last) && time < last + 60) return;
            _rewardAt[pair] = time;
            ChangePair(a, b, 1, time, "交谈完成");
            ChangePair(b, a, 1, time, "交谈完成");
        }

        private void ChangePair(string from, string to, int delta, double time, string reason)
        {
            int before = Get(from, to);
            int after = Math.Max(0, Math.Min(100, before + delta));
            if (after == before) return;
            _values[(from, to)] = after;
            _audit.Add(new AffinityChange(from, to, "Rule", reason, "social-" + _audit.Count, after - before, time));
        }

        private int _day = -1;

        private sealed class Window
        {
            public double Start;
            public int Charges;
        }

        public NpcAffinityLedger(IReadOnlyList<NpcDefinition> definitions)
        {
            Audit = _audit.AsReadOnly();
            foreach (var source in definitions)
            {
                var id = source.Id.Value;
                _values.Add((id, Player), source.Persona.PlayerInitialAffinity);
                var row = Array.IndexOf(Order, id);
                foreach (var target in definitions)
                {
                    if (source.Id == target.Id) continue;
                    var col = Array.IndexOf(Order, target.Id.Value);
                    _values.Add((id, target.Id.Value), row >= 0 && col >= 0
                        ? Initial[row, col] : Match(source.Persona, target.Persona));
                }
            }
        }

        public IReadOnlyList<AffinityChange> Audit { get; }
        public int Get(string id, string target = Player) => id == target ? 0 : _values[(id, target)];
        public bool Cooling(string id, double now) => _cooldowns.TryGetValue(id, out var end) && now < end;
        public long NextOrdinal(string id) => _ordinals.TryGetValue(id, out var count) ? count + 1 : 1;

        public static int Match(NpcPersona source, NpcPersona target)
        {
            var value = 50 + 12 * (source.Likes.Intersect(target.Traits).Count() -
                                   source.Dislikes.Intersect(target.Traits).Count());
            return Math.Max(25, Math.Min(75, value));
        }

        public PlayerConversation Open(string id, double now)
        {
            if (Cooling(id, now)) throw new InvalidOperationException("Conversation is cooling down.");
            var ordinal = NextOrdinal(id);
            _ordinals[id] = ordinal;
            return new PlayerConversation(this, id, ordinal);
        }

        internal void StartWindow(string id, double now, bool ended)
        {
            var start = ended ? now + 15 : now;
            if (ended) _cooldowns[id] = start;
            if (!_windows.TryGetValue(id, out var windows))
                _windows[id] = windows = new List<Window>();
            windows.RemoveAll(w => w.Start + 60 <= now);
            if (windows.Count == 0 || windows[windows.Count - 1].Start != start)
                windows.Add(new Window { Start = start });
        }

        internal bool ChargeVisit(string id, double now)
        {
            if (!_windows.TryGetValue(id, out var windows)) return false;
            windows.RemoveAll(w => w.Start + 60 <= now);
            foreach (var window in windows)
                if (window.Start <= now && window.Charges >= 2) return false;
            bool charged = false;
            foreach (var window in windows)
            {
                if (window.Start > now) continue;
                window.Charges++;
                charged = true;
            }
            return charged;
        }

        internal int Apply(PlayerConversation session, int proposed, double now, string reason, string key, bool model)
        {
            var day = (int)Math.Floor(now / 1440);
            if (day != _day)
            {
                _daily.Clear();
                _day = day;
            }
            var id = session.NpcId;
            _daily.TryGetValue(id, out int daily);
            var current = Get(id);
            var min = Math.Max(-current, Math.Max(-6 - session.Net, -15 - daily));
            var max = Math.Min(100 - current, Math.Min(6 - session.Net, 15 - daily));
            var actual = Math.Max(min, Math.Min(max, proposed));
            if (actual == 0) return 0;
            _values[(id, Player)] = current + actual;
            _daily[id] = daily + actual;
            _audit.Add(new AffinityChange(id, Player, model ? "LLM" : "Rule", reason,
                session.Ordinal + "/" + key, actual, now));
            return actual;
        }
    }
}
