using System;
using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.Presentation.Npc;

namespace Hearthvale.Presentation.Navigation
{
    public sealed partial class NpcSimulationCoordinator
    {
        private NpcSlackSchedule[] _schedules = Array.Empty<NpcSlackSchedule>();
        internal event Action<string, long, bool, bool> SlackChecked;
        internal Func<string, string, long, double> SlackSampleForTests { get; set; }

        private sealed class SlackJourney
        {
            internal string From, To;
            internal NpcRoutineDriver Worker, Peer;
            internal AnchorId Anchor;
            internal long Revision;
            internal double Deadline;
            internal bool Away, Invited;
            internal bool OwnsRoute => Worker != null && Worker.RequestNavigation != null &&
                Worker.RequestNavigation.Revision == Revision && Worker.RequestNavigation.TargetAnchorId == Anchor;
        }

        private readonly List<SlackJourney> _journeys = new List<SlackJourney>();
        internal event Action<string, string, string> SlackTravel;
        internal int JourneyCount => _journeys.Count;
        internal Func<AnchorId, bool> SlackReachableForTests { get; set; }
        internal double JourneyDeadlineForTests => _journeys[0].Deadline;
        internal void CheckJourneyTimeForTests(double now) => CheckJourneysBeforeMovement(now);

        private bool PlayerBusy(string id) => _boundDialogueNpc == id ||
            (_dialogueRuntime != null && !_dialogueRuntime.IsDisposed && _dialogueRuntime.GetPendingRequestId(id) != 0);

        private void StartJourney(NpcSocialCandidate from, NpcSocialCandidate to, double now)
        {
            var worker = FindDriver(from.NpcId);
            var peer = to == null ? null : FindDriver(to.NpcId);
            if (peer == null || !peer.AtRoutineTarget || !_conversationDirector.IsIndividuallyEligible(from, now, true) ||
                !_conversationDirector.IsIndividuallyEligible(to, now))
            {
                worker.EndSlack();
                return;
            }

            var away = !NpcTalk.WithinInvitationRange(NpcTalk.DistanceSquared(from.X, from.Z, to.X, to.Z));
            var anchor = peer.CurrentTarget.Value;
            var nav = worker.RequestNavigation;
            if (away && !(SlackReachableForTests?.Invoke(anchor) ?? nav.CanReach(anchor)))
            {
                SlackTravel?.Invoke(from.NpcId, to.NpcId, "NoPath");
                worker.EndSlack();
                return;
            }
            if (!worker.TryBeginSlackChat(away))
            {
                worker.EndSlack();
                return;
            }

            var trip = new SlackJourney
            {
                From = from.NpcId, To = to.NpcId, Worker = worker, Peer = peer,
                Deadline = now + 90, Away = away, Anchor = anchor
            };
            _journeys.Add(trip);
            if (!away)
            {
                InviteOnArrival(trip, from, to, now);
                return;
            }
            if (!nav.TryMoveTo(anchor, allowsSharedArrival: false, allowsNpcDetour: true))
            {
                FinishJourney(trip, "NoPath", true);
                return;
            }
            trip.Revision = nav.Revision;
            SlackTravel?.Invoke(trip.From, trip.To, "Depart");
        }

        private void InviteOnArrival(SlackJourney trip, NpcSocialCandidate from, NpcSocialCandidate to, double now)
        {
            if (trip.Away)
            {
                var nav = trip.Worker.RequestNavigation;
                if (!trip.OwnsRoute || (!nav.TryCancel() && nav.State != NpcNavigationState.Arrived))
                {
                    FinishJourney(trip, "Replaced", false);
                    return;
                }
                trip.Revision = nav.Revision;
                from.StoppedForInvite = true;
            }
            if (!_conversationDirector.TryInviteSlack(from, to, now))
            {
                FinishJourney(trip, "Unavailable");
                return;
            }
            trip.Invited = true;
            SlackTravel?.Invoke(trip.From, trip.To, "Invite");
        }

        private void FinishJourney(SlackJourney trip, string reason, bool resume = true)
        {
            if (!_journeys.Remove(trip)) return;
            if (trip.Invited && _conversationDirector.IsInConversation(trip.From))
            {
                _socialTickResult.Clear();
                _conversationDirector.Interrupt(trip.From, DialogueTime, _socialTickResult);
                ApplySocialTick();
            }
            var worker = trip.Worker;
            if (worker != null && worker.IsBound)
            {
                if (trip.Away)
                {
                    if (trip.OwnsRoute) worker.RequestNavigation.TryCancel();
                    else if (trip.Revision != 0) resume = false;
                    if (resume) worker.AdvanceRoutine();
                    worker.ResumeRoutine(resume);
                }
                else worker.EndSlack();
            }
            SlackTravel?.Invoke(trip.From, trip.To, reason);
        }

        private void YieldSlack(string id)
        {
            for (int i = _journeys.Count - 1; i >= 0; --i)
            {
                var trip = _journeys[i];
                if (trip.From == id || trip.To == id) FinishJourney(trip, "Preempted");
            }
            FindDriver(id)?.EndSlack();
        }

        private void ClearJourneys()
        {
            while (_journeys.Count > 0) FinishJourney(_journeys[_journeys.Count - 1], "Shutdown", false);
        }

        private void CheckJourneysBeforeMovement(double now, bool invalid = false)
        {
            for (int i = _journeys.Count - 1; i >= 0; --i)
            {
                var trip = _journeys[i];
                var worker = trip.Worker;
                var peer = trip.Peer;
                if (invalid || worker == null || !worker.IsBound || (trip.Away && !trip.OwnsRoute))
                {
                    FinishJourney(trip, invalid ? "InvalidFrame" : "Replaced", false);
                    continue;
                }
                if (!worker.Slacking || worker.CurrentActivity != NpcActivityKind.Work ||
                    worker.BoundaryDue(now) || (!trip.Away && !worker.AtRoutineTarget))
                {
                    FinishJourney(trip, "Routine");
                    continue;
                }
                if (trip.Invited) continue; // Rejections belong to the invitation handshake.
                if (peer == null || !peer.AtRoutineTarget || peer.CurrentTarget != trip.Anchor ||
                    peer.IsRestingForRequest || peer.BoundaryDue(now) || peer.Slacking || peer.IsConversationHeld ||
                    PlayerBusy(trip.To) || _requests.ContainsKey(trip.To) ||
                    !_conversationDirector.IsAvailable(trip.To, now))
                {
                    FinishJourney(trip, "Unavailable");
                    continue;
                }
                if (now > trip.Deadline) FinishJourney(trip, "Timeout");
                else worker.AdvanceRoutine();
            }
        }

        private void CheckArrivals(double now)
        {
            for (int i = _journeys.Count - 1; i >= 0; --i)
            {
                var trip = _journeys[i];
                if (trip.Invited) continue;
                var from = Candidate(trip.From);
                var to = Candidate(trip.To);
                var state = trip.Worker.RequestNavigation.State;
                if (!trip.OwnsRoute || state == NpcNavigationState.Failed || state == NpcNavigationState.Cancelled)
                    FinishJourney(trip, "PathFailure");
                else if (from == null || to == null || !_conversationDirector.IsIndividuallyEligible(to, now))
                    FinishJourney(trip, "Unavailable");
                else if (NpcTalk.WithinInvitationRange(NpcTalk.DistanceSquared(from.X, from.Z, to.X, to.Z)))
                    InviteOnArrival(trip, from, to, now);
                else if (now >= trip.Deadline || state == NpcNavigationState.Arrived)
                    FinishJourney(trip, now >= trip.Deadline ? "Timeout" : "Unavailable");
            }
        }

        private void ResumeFinishedJourneys()
        {
            for (int i = _journeys.Count - 1; i >= 0; --i)
            {
                var trip = _journeys[i];
                if (trip.Invited && !_conversationDirector.IsInConversation(trip.From))
                    FinishJourney(trip, "Released");
            }
        }

        internal void ReleaseRoutineSocial(string id)
        {
            if (!_isBound || _boundSession == null || _boundSession.IsDisposed) return;
            for (int i = _journeys.Count - 1; i >= 0; --i)
            {
                var trip = _journeys[i];
                if (trip.From == id || trip.To == id) FinishJourney(trip, "Unbound", trip.From != id);
            }
            if (!_conversationDirector.IsInConversation(id)) return;
            _socialTickResult.Clear();
            _conversationDirector.Interrupt(id, DialogueTime, _socialTickResult);
            ApplySocialTick();
        }

        private void ReleaseDueHolds(double now)
        {
            _socialTickResult.Clear();
            for (int i = 0; i < _routineDrivers.Length; i++)
            {
                var driver = _routineDrivers[i];
                var id = _npcIdCache[i];
                if (driver == null || !driver.IsBound || driver.SlackExpired(now) ||
                    ((driver.Slacking || driver.IsConversationHeld) &&
                     ((!driver.AwayForChat && !driver.AtRoutineTarget) || driver.BoundaryDue(now))))
                {
                    _conversationDirector.Interrupt(id, now, _socialTickResult);
                    driver?.EndSlack();
                }
            }
            if (_socialTickResult.Holds.Count > 0) ApplySocialTick();
        }

        private NpcSocialCandidate Candidate(string id)
        {
            for (int i = 0; i < _candidates.Count; i++)
                if (_candidates[i].NpcId == id) return _candidates[i];
            return null;
        }

        private double Draw(NpcSlackSchedule schedule, string domain, long k) =>
            SlackSampleForTests?.Invoke(domain, schedule.Id, k) ?? schedule.Draw(domain, k);

        private void CheckSlack(double now)
        {
            foreach (var schedule in _schedules)
            {
                if (!schedule.Consume(now, out long k)) continue;
                var person = Candidate(schedule.Id);
                if (person == null || !person.IsDoing || person.Slacking || person.ExternallyBusy ||
                    person.RequestBusy || _conversationDirector.IsInConversation(person.NpcId)) continue;
                var driver = FindDriver(person.NpcId);
                if (driver == null || driver.IsConversationHeld || driver.CurrentActivity != NpcActivityKind.Work ||
                    !driver.AdvanceRoutine() || !driver.AtRoutineTarget ||
                    driver.CurrentActivity != NpcActivityKind.Work) continue;
                person.Fatigue = driver.CurrentNeeds.Fatigue;
                var hit = Draw(schedule, "slack", k) < NpcSlackSchedule.Probability(person.Fatigue) &&
                          driver.TryBeginSlack(now);
                var talk = hit && NpcSlackSchedule.WantsTalk(Draw(schedule, "branch", k));
                SlackChecked?.Invoke(schedule.Id, k, hit, talk);
                if (!hit) continue;
                person.Slacking = true;
                if (!talk) continue;
                var row = new NpcTalkCandidate[_candidates.Count];
                for (int i = 0; i < row.Length; i++)
                {
                    var other = _candidates[i];
                    row[i] = new NpcTalkCandidate(other.NpcId, other.X, other.Z,
                        Affinity.Get(schedule.Id, other.NpcId), _conversationDirector.IsIndividuallyEligible(other, now));
                }
                var chosen = NpcTalk.Choose(schedule.Id, row, Draw(schedule, "talk", k));
                StartJourney(person, Candidate(chosen), now);
            }
        }
    }
}
