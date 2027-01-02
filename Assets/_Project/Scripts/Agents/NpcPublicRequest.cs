using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Hearthvale.Agents
{
    public static class NpcPublicPlaces
    {
        private static readonly Dictionary<string, Place> Places = new Dictionary<string, Place>(StringComparer.Ordinal)
        {
            ["tavern"] = new Place("酒馆入口", "tavern", "entrance", LocationCategory.Tavern, AnchorKind.Entrance),
            ["market_well"] = new Place("集市水井", "market", "well", LocationCategory.Market, AnchorKind.InteractionPoint),
            ["market_bonfire"] = new Place("集市篝火", "market", "bonfire", LocationCategory.Market, AnchorKind.InteractionPoint),
            ["smithy"] = new Place("铁匠铺入口", "smithy", "entrance", LocationCategory.Smithy, AnchorKind.Entrance),
            ["farm_stable"] = new Place("农场马厩入口", "farm", "stable_entrance", LocationCategory.Farm, AnchorKind.Entrance)
        };

        public static IReadOnlyDictionary<string, string> Labels { get; } = CreateLabels();

        public static bool TryResolve(string key, LocationRegistry registry, out AnchorId target)
        {
            target = default;
            if (registry == null || key == null || !Places.TryGetValue(key, out var place) ||
                !registry.TryGetLocation(place.Location, out var location) || location.Category != place.Category ||
                !registry.TryGetAnchor(place.Anchor, out var anchor) || anchor.LocationId != place.Location ||
                anchor.Kind != place.Kind)
                return false;

            target = anchor.Id;
            return true;
        }

        private static IReadOnlyDictionary<string, string> CreateLabels()
        {
            var labels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in Places) labels.Add(pair.Key, pair.Value.Label);
            return new ReadOnlyDictionary<string, string>(labels);
        }

        private readonly struct Place
        {
            public Place(string label, string location, string anchor, LocationCategory category, AnchorKind kind)
            {
                Label = label;
                Location = LocationId.Create("location." + location);
                Anchor = AnchorId.Create("anchor." + location + "." + anchor);
                Category = category;
                Kind = kind;
            }

            public string Label { get; }
            public LocationId Location { get; }
            public AnchorId Anchor { get; }
            public LocationCategory Category { get; }
            public AnchorKind Kind { get; }
        }
    }

    public enum NpcPublicRequestPhase { Waiting, Travelling, Dwelling, Finished }

    public enum NpcPublicRequestOutcome
    {
        None, Completed, Resting, Conversation, NavigationFailed, NavigationReplaced, TravelTimeout, Unavailable
    }

    public sealed class NpcPublicRequest
    {
        private const double ReleaseSeconds = 5d;
        private const double DwellSeconds = 30d;
        private const double TravelSeconds = 90d;
        private double _elapsed;
        private long _lastFrame;

        public NpcPublicRequest(AnchorId target, string label, long acceptedFrame)
        {
            Target = target;
            Label = label;
            _lastFrame = acceptedFrame;
        }

        public AnchorId Target { get; }
        public string Label { get; }
        public bool AllowsSharedArrival => Target.Value == "anchor.tavern.entrance";
        public NpcPublicRequestPhase Phase { get; private set; }
        public NpcPublicRequestOutcome Outcome { get; private set; }
        public long NavigationRevision { get; private set; }

        public void ObserveConversation()
        {
            if (Phase == NpcPublicRequestPhase.Waiting) _elapsed = 0d;
        }

        public bool Advance(long frame, double seconds, bool busy, NpcNavigationState navigationState)
        {
            if (Phase == NpcPublicRequestPhase.Finished || frame <= _lastFrame ||
                seconds <= 0d || double.IsNaN(seconds) || double.IsInfinity(seconds)) return false;

            _lastFrame = frame;
            if (Phase == NpcPublicRequestPhase.Waiting)
            {
                if (busy) ObserveConversation();
                else _elapsed += seconds;
                return _elapsed >= ReleaseSeconds;
            }

            if (Phase == NpcPublicRequestPhase.Travelling && navigationState == NpcNavigationState.Arrived)
            {
                Phase = NpcPublicRequestPhase.Dwelling;
                _elapsed = 0d;
                return false;
            }

            _elapsed += seconds;
            if (Phase == NpcPublicRequestPhase.Dwelling && _elapsed >= DwellSeconds)
                Finish(NpcPublicRequestOutcome.Completed);
            else if (Phase == NpcPublicRequestPhase.Travelling && _elapsed >= TravelSeconds)
                Finish(NpcPublicRequestOutcome.TravelTimeout);
            return false;
        }

        public void StartTravel(long revision)
        {
            if (Phase != NpcPublicRequestPhase.Waiting) return;
            Phase = NpcPublicRequestPhase.Travelling;
            NavigationRevision = revision;
            _elapsed = 0d;
        }

        public void Finish(NpcPublicRequestOutcome outcome)
        {
            if (Phase == NpcPublicRequestPhase.Finished) return;
            Outcome = outcome;
            Phase = NpcPublicRequestPhase.Finished;
        }
    }
}
