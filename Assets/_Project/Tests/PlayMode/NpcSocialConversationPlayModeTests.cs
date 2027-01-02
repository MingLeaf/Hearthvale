using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcSocialConversationPlayModeTests
    {
        private static NpcSocialCandidate Cand(string id, float x, float z, float social)
        {
            return new NpcSocialCandidate
            {
                NpcId = id,
                DisplayName = id,
                Occupation = "test",
                X = x,
                Z = z,
                IsDoing = true,
                IsResting = false,
                Social = social,
                ExternallyBusy = false
            };
        }

        private static NpcRosterView GetView(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
        }

        private static NpcDialoguePanelController GetController(VillageNpcContext context)
        {
            return context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcDialoguePanelController>();
        }

        [UnitySetUp]
        public IEnumerator LoadVillage()
        {
            yield return ReloadVillageForMeasurement();
        }
        [UnityTearDown]
        public IEnumerator CleanupAfterSocialTest()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/_Project/Scenes/Village.unity");
            if (scene.IsValid() && scene.isLoaded)
            {
                var context = InspectVillage();
                context.Coordinator.ConversationDirector?.Reset();
                for (var index = 0; index < context.Coordinator.Agents.Count; index++)
                {
                    var driver = context.Coordinator.Agents[index].GetComponent<NpcRoutineDriver>();
                    driver?.EndConversationHold();
                }
            }

            yield return UnloadVillageIfLoaded();
        }

        [UnityTest]
        public IEnumerator DefaultVillageFullDayCountsBothEntrances()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            var start = context.Session.CurrentSnapshot.TotalGameSeconds / 60d;
            var records = host.Agents.ToDictionary(x => x.NpcId.Value, x => new List<string>());
            Assert.That(records.Count, Is.EqualTo(5));
            var counts = new int[4];
            var departed = 0;
            var failures = 0;
            host.SlackTravel += (from, to, stage) =>
            {
                if (stage == "Depart") departed++;
                else if (stage != "Invite" && stage != "Released") failures++;
                Debug.Log($"W19 trip {from} -> {to} {stage} T={context.Session.CurrentSnapshot.TotalGameSeconds / 60:F2}");
            };
            host.SlackChecked += (id, k, hit, talk) =>
            {
                records[id].Add(k + (hit ? (talk ? "T" : "R") : ""));
                if (!talk) return;
                var people = host.CandidateBufferForTests;
                var self = people.Single(p => p.NpcId == id);
                var now = context.Session.CurrentSnapshot.TotalGameSeconds / 60;
                var near = people.Where(p => p != self && NpcTalk.DistanceSquared(self.X, self.Z, p.X, p.Z) <= 16).ToList();
                var eligible = people.Count(p => p != self && host.ConversationDirector.IsIndividuallyEligible(p, now));
                var ready = host.ConversationDirector.IsIndividuallyEligible(self, now, true);
                Debug.Log($"W19 talk {id} k={k} ready={ready} near={near.Count} eligible={eligible}");
            };
            host.ConversationDirector.Invitation += (slack, accepted) =>
                counts[(slack ? 2 : 0) + (accepted ? 1 : 0)]++;
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.TotalGameSeconds / 60d >= start + 1440, 210f);
            var end = context.Session.CurrentSnapshot.TotalGameSeconds / 60d;
            Assert.That(end - start, Is.GreaterThanOrEqualTo(1440));
            Debug.Log($"W19 day {start:F3}-{end:F3} ordinary={counts[0]}/{counts[1]} slack={counts[2]}/{counts[3]} departed={departed} failed={failures}");
            foreach (var r in records) Debug.Log("W19 day " + r.Key + "=" + string.Join(",", r.Value));
            Assert.That(counts[1], Is.LessThanOrEqualTo(counts[0]));
            Assert.That(counts[3], Is.LessThanOrEqualTo(counts[2]));
            Assert.That(records.Values.Sum(list => list.Count), Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator FiveCardsUseMockOnRealResidentPanel()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            context.Session.SetPaused(true);
            host.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource());
            var panel = GetController(context);
            var view = GetView(context);
            var openings = new[] { "地里", "打铁", "集市", "坐下", "林子" };
            for (int i = 0; i < 5; i++)
            {
                view.Select(i);
                yield return null;
                var agent = host.Agents[i];
                var id = agent.NpcId.Value;
                Assert.That(panel.SelectedNpcIdForTests, Is.EqualTo(id));
                PlacePlayerWithinTalkDistance(context, agent);
                var driver = agent.GetComponent<NpcRoutineDriver>();
                if (i == 0) Assert.That(driver.TryBeginSlack(context.Session.CurrentSnapshot.TotalGameSeconds / 60), Is.True);
                panel.DialogueInputField.text = "早上好";
                panel.SendButton.onClick.Invoke();
                Assert.That(driver.Slacking, Is.False);
                yield return WaitUntil(() => host.DialogueRuntime.GetPendingRequestId(id) == 0, 4);
                var messages = host.DialogueRuntime.GetConversation(id).Messages;
                Assert.That(messages.Count, Is.GreaterThanOrEqualTo(2), id);
                Assert.That(messages[1].ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
                if (messages[1].Intent == DialogueIntent.Leave)
                    Assert.That(messages[1].Text, Does.Contain("忙").Or.Contain("累").Or.Contain("不想"));
                else Assert.That(messages[1].Text, Does.Contain(openings[i]));
                Debug.Log("W19 panel " + id + "=" + messages[1].Intent);
            }
        }

        [UnityTest]
        public IEnumerator ObserverSlackWalksToPeerInvitesThenReturnsToWork()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            var panel = GetController(context);
            var view = GetView(context);
            view.Select(0);
            context.Session.SetPaused(true);
            host.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource(),
                new NpcSocialConversationConfig { SocialSeekThreshold = 0 });
            var mira = host.Agents[0];
            var bran = host.Agents[1];
            var first = mira.GetComponent<NpcRoutineDriver>();
            var second = bran.GetComponent<NpcRoutineDriver>();
            var revision = first.SubmittedRevision;
            var origin = mira.transform.position;
            var target = bran.transform.position;
            var work = first.CurrentTarget.Value;
            var stages = new List<string>();
            host.SlackTravel += (from, to, stage) => stages.Add(stage);
            host.SlackSampleForTests = (domain, id, k) => id == mira.NpcId.Value ? 0 : .99;
            Assert.That(panel.CameraSystemForTests.RequestToggle(), Is.True);
            yield return WaitUntil(() => panel.CameraSystemForTests.Phase == CameraTransitionPhase.StableObserver, 4);
            Assert.That(panel.CameraSystemForTests.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            context.Session.SetPaused(false);
            yield return WaitUntil(() => first.AwayForChat, 5);
            Assert.That(first.AwayForChat, Is.True, string.Join(",", stages));
            Assert.That(host.AnchorOccupancy.TryGetOwner(work, out _), Is.False);
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(second.CurrentTarget));
            Assert.That(host.ConversationDirector.IsInConversation(bran.NpcId.Value), Is.False);
            var walkingRevision = context.Runtime.Revision;
            Assert.That(walkingRevision, Is.GreaterThan(revision));
            yield return WaitUntil(() => Vector3.Distance(origin, mira.transform.position) > 2, 3);
            context.Session.SetPaused(true);
            var frozen = mira.transform.position;
            var deadline = host.JourneyDeadlineForTests;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(mira.transform.position, Is.EqualTo(frozen));
            Assert.That(host.JourneyDeadlineForTests, Is.EqualTo(deadline));
            if (Environment.GetEnvironmentVariable("W19_EVIDENCE") == "1")
                DialogueInputAndHistoryPlayModeTests.CaptureEndNotice(panel, "walking");
            context.Session.SetPaused(false);
            foreach (var scale in new[] { WorldTimeScale.One, WorldTimeScale.Two, WorldTimeScale.Four, WorldTimeScale.Ten })
            {
                context.Session.SetTimeScale(scale);
                for (int frame = 0; frame < 4; frame++) yield return null;
                Assert.That(context.Runtime.Revision, Is.EqualTo(walkingRevision));
            }
            yield return WaitUntil(() => first.IsConversationHeld || !first.Slacking, 13);
            Assert.That(first.Slacking && second.IsConversationHeld, Is.True, string.Join(",", stages));
            Assert.That(first.StateMachineForTests.SlackUntil, Is.Null);
            Assert.That(Vector3.Distance(mira.transform.position, origin), Is.GreaterThan(20));
            var stop = mira.transform.position;
            Assert.That(NpcTalk.DistanceSquared(stop.x, stop.z, target.x, target.z), Is.LessThanOrEqualTo(16));
            Assert.That(host.JourneyDeadlineForTests, Is.EqualTo(deadline));
            context.Session.SetPaused(true);
            yield return null;
            yield return null;
            Assert.That(view.ActivityText.text, Does.Contain("休息/摸鱼"));
            Assert.That(mira.transform.position, Is.EqualTo(stop));
            Assert.That(panel.DialogueInputField.interactable, Is.False);
            if (Environment.GetEnvironmentVariable("W19_EVIDENCE") == "1")
            {
                Assert.That(panel.CameraSystemForTests.TryRequestObserverFocus((stop + target) * .5f, out var reason), Is.True, reason);
                yield return new WaitForSecondsRealtime(1f);
                DialogueInputAndHistoryPlayModeTests.CaptureEndNotice(panel, "slack");
            }
            context.Session.SetPaused(false);
            yield return WaitUntil(() => !first.IsConversationHeld, 4);
            Assert.That(second.IsConversationHeld, Is.False);
            Assert.That(first.Slacking, Is.False);
            Assert.That(first.CurrentPhase, Is.EqualTo(NpcActivityPhase.GoTo));
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(work));
            Assert.That(stages, Is.EqualTo(new[] { "Depart", "Invite", "Released" }));
            Assert.That(host.DialogueRuntime.GetConversation(mira.NpcId.Value).Messages.Count, Is.EqualTo(5));
            Assert.That(host.DialogueRuntime.GetConversation(bran.NpcId.Value).Messages.Count, Is.EqualTo(5));
            yield return WaitUntil(() => first.AtRoutineTarget, 16);
            Assert.That(first.Slacking, Is.False);
            Assert.That(first.AtRoutineTarget && second.AtRoutineTarget, Is.True);
            Assert.That(first.SubmittedRevision, Is.GreaterThan(walkingRevision));
            Assert.That(Vector3.Distance(mira.transform.position, origin), Is.LessThan(1));
            Assert.That(host.AnchorOccupancy.TryGetOwner(work, out var owner) && owner == mira.NpcId, Is.True);
            Assert.That(bran.transform.position, Is.EqualTo(target));
        }

        private static void ForceMiraTrip(VillageNpcContext context)
        {
            var host = context.Coordinator;
            host.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource(),
                new NpcSocialConversationConfig { SocialSeekThreshold = 0 });
            host.SlackSampleForTests = (domain, id, k) => id == host.Agents[0].NpcId.Value ? 0 : .99;
            context.Session.SetTimeScale(WorldTimeScale.Ten);
        }

        [UnityTest]
        public IEnumerator NoCompletePathNeverLeavesOrInvites()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            var checks = 0;
            host.SlackReachableForTests = anchor => { checks++; return false; };
            var revision = context.Runtime.Revision;
            var results = new List<string>();
            host.SlackTravel += (a,b,s) => results.Add(s);
            ForceMiraTrip(context);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.TotalGameSeconds / 60 > 500, 5);
            Assert.That(checks, Is.EqualTo(1));
            Assert.That(results, Is.EqualTo(new[] { "NoPath" }));
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(context.Runtime.Revision, Is.EqualTo(revision));
            Assert.That(context.Agent.GetComponent<NpcRoutineDriver>().Slacking, Is.False);
            Assert.That(host.Affinity.Audit, Is.Empty);
        }

        [UnityTest]
        public IEnumerator JourneyRejectsBusyPeerWithoutInvitationOrPenalty()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            var worker = context.Agent.GetComponent<NpcRoutineDriver>();
            var results = new List<string>();
            host.SlackTravel += (a,b,s) => results.Add(s);
            ForceMiraTrip(context);
            yield return WaitUntil(() => worker.AwayForChat, 5);
            Assert.That(worker.AwayForChat, Is.True);
            host.ForceActiveConversationForTests(host.Agents[1].NpcId.Value, host.Agents[2].NpcId.Value);
            yield return null;
            yield return null;
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(results, Is.EqualTo(new[] { "Depart", "Unavailable" }));
            Assert.That(host.ConversationDirector.IsInConversation(host.Agents[1].NpcId.Value), Is.True);
            Assert.That(host.Affinity.Audit, Is.Empty);
            Assert.That(worker.Slacking, Is.False);
            Assert.That(worker.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.field_work"));
        }

        [UnityTest]
        public IEnumerator TravelTimeoutUsesNinetySecondsAndNoInvitation()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            var results = new List<string>();
            double start = 0;
            host.SlackTravel += (a,b,s) =>
            {
                results.Add(s);
                if (s == "Depart") start = context.Session.CurrentSnapshot.TotalGameSeconds / 60;
            };
            ForceMiraTrip(context);
            yield return WaitUntil(() => host.JourneyCount > 0, 5);
            Assert.That(host.JourneyDeadlineForTests, Is.EqualTo(start + 90));
            host.CheckJourneyTimeForTests(start + 89.999);
            Assert.That(host.JourneyCount, Is.EqualTo(1));
            host.CheckJourneyTimeForTests(start + 90.001);
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(results, Is.EqualTo(new[] { "Depart", "Timeout" }));
            Assert.That(host.Affinity.Audit, Is.Empty);
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.field_work"));
        }

        [UnityTest]
        public IEnumerator ResidentRequestPreemptsTravelAndUsesItsOwnNavigation()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            GetView(context).Select(0);
            ForceMiraTrip(context);
            var worker = context.Agent.GetComponent<NpcRoutineDriver>();
            yield return WaitUntil(() => worker.AwayForChat, 5);
            Assert.That(worker.AwayForChat, Is.True);
            context.Session.SetPaused(true);
            var panel = GetController(context);
            PlacePlayerWithinTalkDistance(context, context.Agent);
            panel.DialogueInputField.text = "去酒馆等我";
            panel.SendButton.onClick.Invoke();
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(worker.Slacking, Is.False);
            yield return WaitUntil(() => panel.HistoryText.text.Contains("已接受"), 4);
            Assert.That(panel.HistoryText.text, Does.Contain("已接受"));
            context.Session.SetPaused(false);
            var tavern = AnchorId.Create("anchor.tavern.entrance");
            yield return WaitUntil(() => context.Runtime.TargetAnchorId == tavern, 4);
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(tavern));
        }

        [UnityTest]
        public IEnumerator TravelReplacementPreservesExternalRevision()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            ForceMiraTrip(context);
            yield return WaitUntil(() => host.JourneyCount > 0, 5);
            Assert.That(host.JourneyCount, Is.EqualTo(1));
            var other = AnchorId.Create("anchor.farm.stable_entrance");
            Assert.That(context.Runtime.TryMoveTo(other), Is.True);
            var revision = context.Runtime.Revision;
            yield return null;
            yield return null;
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(context.Runtime.Revision, Is.EqualTo(revision));
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(other));
            Assert.That(host.Affinity.Audit, Is.Empty);
        }

        [UnityTest]
        public IEnumerator InvalidLongFrameStopsTravelBeforeMovement()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            ForceMiraTrip(context);
            yield return WaitUntil(() => host.JourneyCount > 0, 5);
            Assert.That(host.JourneyCount, Is.EqualTo(1));
            var position = context.Runtime.CurrentPosition;
            var frame = host.LastConsumedSimulationFrameIndex + 1;
            Assert.That(host.ApplySimulationFrameForTests(frame, 5.01, .501, false), Is.True);
            Assert.That(host.ApplySimulationFrameForTests(frame, 5.01, .501, false), Is.False);
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.SimulationDeltaExceeded));
            Assert.That(context.Runtime.CurrentPosition, Is.EqualTo(position));
        }

        [UnityTest]
        public IEnumerator TravelRebindDropsOldRouteAndReleasesOccupancy()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            ForceMiraTrip(context);
            yield return WaitUntil(() => host.JourneyCount > 0, 5);
            Assert.That(host.JourneyCount, Is.EqualTo(1));
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            driver.ForceRebindForTests();
            Assert.That(host.JourneyCount, Is.Zero);
            Assert.That(driver.Slacking || driver.IsConversationHeld, Is.False);
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.field_work"));
            Assert.That(host.AnchorOccupancy.TryGetOwner(driver.CurrentTarget.Value, out var owner) &&
                owner == context.Agent.NpcId, Is.True);
        }

        [UnityTest]
        public IEnumerator SlackScheduleBoundaryInterruptsActivePairAndReleasesWorkOwner()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            host.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource(),
                new NpcSocialConversationConfig { SocialSeekThreshold = 0 });
            host.SlackSampleForTests = (domain, id, k) => .99;
            var first = host.Agents[0];
            var other = host.Agents[1];
            var worker = first.GetComponent<NpcRoutineDriver>();
            var partner = other.GetComponent<NpcRoutineDriver>();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.TotalGameSeconds >= 1018 * 60, 75);
            var now = context.Session.CurrentSnapshot.TotalGameSeconds / 60;
            Assert.That(now, Is.InRange(1018d, 1019.99d));
            var work = worker.CurrentTarget.Value;
            Assert.That(host.AnchorOccupancy.TryGetOwner(work, out var owner) && owner == first.NpcId, Is.True);
            Assert.That(worker.TryBeginSlack(now), Is.True);
            host.ForceActiveConversationForTests(first.NpcId.Value, other.NpcId.Value);
            Assert.That(worker.IsConversationHeld && partner.IsConversationHeld, Is.True);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 4);
            Assert.That(worker.Slacking || worker.IsConversationHeld || partner.IsConversationHeld, Is.False);
            Assert.That(worker.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(worker.CurrentPhase, Is.EqualTo(NpcActivityPhase.GoTo));
            Assert.That(host.AnchorOccupancy.TryGetOwner(work, out _), Is.False);
            Assert.That(host.Affinity.Audit, Is.Empty);
        }

        [UnityTest]
        public IEnumerator RebindCancelsHoldsAndSlackWithoutReplayingElapsedTime()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            context.Session.SetPaused(true);
            host.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource());
            var first = host.Agents[0];
            var other = host.Agents[1];
            var worker = first.GetComponent<NpcRoutineDriver>();
            var partner = other.GetComponent<NpcRoutineDriver>();
            var now = context.Session.CurrentSnapshot.TotalGameSeconds;
            Assert.That(worker.TryBeginSlack(now / 60), Is.True);
            host.ForceActiveConversationForTests(first.NpcId.Value, other.NpcId.Value);
            Assert.That(worker.IsConversationHeld && partner.IsConversationHeld, Is.True);
            worker.ForceRebindForTests();
            Assert.That(host.ConversationDirector.ConversationCount, Is.Zero);
            Assert.That(worker.IsConversationHeld || partner.IsConversationHeld || worker.Slacking, Is.False);
            Assert.That(worker.StateMachineForTests.CurrentTotalGameSeconds, Is.EqualTo(now));
            Assert.That(worker.AtRoutineTarget, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SlackInterruptionReleasesBothHoldsWithoutOverwritingExternalNavigation()
        {
            var context = InspectVillage();
            var host = context.Coordinator;
            var mira = host.Agents[0];
            var bran = host.Agents[1];
            var a = mira.GetComponent<NpcRoutineDriver>();
            var b = bran.GetComponent<NpcRoutineDriver>();
            host.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource());
            yield return WaitUntil(() => a.AtRoutineTarget && b.AtRoutineTarget, 8);
            Assert.That(a.TryBeginSlack(context.Session.CurrentSnapshot.TotalGameSeconds / 60), Is.True);
            host.ForceActiveConversationForTests(mira.NpcId.Value, bran.NpcId.Value);
            Assert.That(a.IsConversationHeld && b.IsConversationHeld, Is.True);
            var external = AnchorId.Create("anchor.farm.stable_entrance");
            Assert.That(context.Runtime.TryMoveTo(external), Is.True);
            var revision = context.Runtime.Revision;
            yield return null;
            yield return null;
            Assert.That(a.IsConversationHeld || b.IsConversationHeld || a.Slacking, Is.False);
            Assert.That(context.Runtime.Revision, Is.EqualTo(revision));
            Assert.That(context.Runtime.TargetAnchorId, Is.EqualTo(external));
            Assert.That(a.ActivityError, Is.EqualTo(NpcActivityError.ExternalDebugOverride));
            Assert.That(host.Affinity.Audit, Is.Empty);
        }

        [UnityTest]
        public IEnumerator AutonomousConversationMirrorsHistoryAndReleases()
        {
            var context = InspectVillage();
            var coordinator = context.Coordinator;
            coordinator.ReplaceConversationLineSourceForTests(
                new MockNpcConversationLineSource(), new NpcSocialConversationConfig());
            context.Session.SetPaused(true);
            yield return null;

            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            var candidates = new[] { Cand(mira, 0f, 0f, 40f), Cand(bran, 1f, 0f, 40f) };

            coordinator.AdvanceSocialWithCandidatesForTests(0.02d, candidates); // invitation
            coordinator.AdvanceSocialWithCandidatesForTests(0.02d, candidates); // accept -> active
            for (var turn = 0; turn < 5; turn++)
            {
                coordinator.AdvanceSocialWithCandidatesForTests(1.6d, candidates);
            }

            var miraMessages = coordinator.DialogueRuntime.GetConversation(mira).Messages;
            var branMessages = coordinator.DialogueRuntime.GetConversation(bran).Messages;

            Assert.That(miraMessages.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(branMessages.Count, Is.EqualTo(miraMessages.Count), "histories mirror each other");
            Assert.That(miraMessages.All(m => m.SourceKind == DialogueSourceKind.NpcConversation), Is.True);
            Assert.That(miraMessages.Any(m => m.Speaker == DialogueSpeaker.OtherNpc), Is.True);
            Assert.That(miraMessages.Any(m => m.Speaker == DialogueSpeaker.Npc), Is.True);
            Assert.That(coordinator.ConversationDirector.IsInConversation(mira), Is.False, "conversation ends and releases");
        }

        [UnityTest]
        public IEnumerator PlayerSubmissionRejectedWhenTargetInConversation()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1); // 布兰
            yield return null;

            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.ForceActiveConversationForTests(mira, bran);

            controller.DialogueInputField.text = "你好，布兰。";
            controller.SendButton.onClick.Invoke();

            Assert.That(controller.StatusText.text, Does.Contain("正在和"));
            Assert.That(controller.StatusText.text, Does.Contain("交谈"));
            Assert.That(controller.StatusText.text, Does.Contain("稍后再试"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "rejection must not write history");
            Assert.That(controller.DialogueInputField.text, Is.EqualTo("你好，布兰。"), "draft preserved on rejection");
        }

        [UnityTest]
        public IEnumerator ApproachArrivalRejectsWhenTargetBecomesBusy()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1);
            yield return null;

            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.ForceActiveConversationForTests(mira, bran);

            controller.DialogueInputField.text = "草稿文本";
            controller.SimulateApproachArrivedForTests("你好，布兰。", null, DialogueSourceKind.FreeText);

            Assert.That(controller.StatusText.text, Does.Contain("正在和"));
            Assert.That(controller.StatusText.text, Does.Contain("稍后再试"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0), "arrival rejection must not write history");
            Assert.That(controller.DialogueInputField.text, Is.EqualTo("草稿文本"), "draft preserved on arrival rejection");
        }

        [UnityTest]
        public IEnumerator ConversationHoldFreezesNeedsThenCatchesUpOnRelease()
        {
            var context = InspectVillage();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var miraAgent = context.Coordinator.Agents[0];
            var otherDriver = context.Coordinator.Agents[2].GetComponent<NpcRoutineDriver>();
            var driver = miraAgent.GetComponent<NpcRoutineDriver>();

            yield return WaitUntil(() => driver.IsBound && driver.CurrentPhase == NpcActivityPhase.Doing, 90f);
            Assert.That(driver.BeginConversationHold(), Is.True);
            var targetBefore = driver.CurrentTarget;

            var needsHeldStart = driver.CurrentNeeds;
            var deadline = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            var needsHeldEnd = driver.CurrentNeeds;
            Assert.That(needsHeldEnd.Fatigue, Is.EqualTo(needsHeldStart.Fatigue).Within(0.001f),
                "needs must not integrate while held");
            Assert.That(driver.CurrentTarget, Is.EqualTo(targetBefore), "hold must not change the routine target");
            Assert.That(otherDriver == null || !otherDriver.IsConversationHeld, Is.True,
                "hold must not leak to other NPCs");

            driver.EndConversationHold();
            yield return null;
            yield return null;
            var needsAfterRelease = driver.CurrentNeeds;
            Assert.That(needsAfterRelease.Fatigue, Is.GreaterThan(needsHeldEnd.Fatigue),
                "release catch-up integrates needs via existing rules");
        }

        [UnityTest]
        public IEnumerator SceneReloadClearsNpcConversationHistory()
        {
            var context = InspectVillage();
            var coordinator = context.Coordinator;
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("测试台词。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, context.Session.CurrentSnapshot);
            Assert.That(coordinator.DialogueRuntime.GetConversation(mira).Messages.Count, Is.GreaterThan(0));

            yield return ReloadVillageForMeasurement();

            var refreshed = InspectVillage();
            var refreshedMira = refreshed.Coordinator.Agents[0].NpcId.Value;
            Assert.That(refreshed.Coordinator.DialogueRuntime.GetConversation(refreshedMira).Messages.Count,
                Is.EqualTo(0), "reload clears in-memory history");
        }

        [UnityTest]
        public IEnumerator NpcConversationHistoryDisplayIsStable()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            context.Session.SetPaused(true);
            view.Select(0);
            yield return null;

            var coordinator = context.Coordinator;
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("稳定帧台词。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, context.Session.CurrentSnapshot);
            yield return null;
            yield return null;

            var baseline = controller.HistoryFormatCount;
            for (var index = 0; index < 6; index++)
            {
                yield return null;
            }

            Assert.That(controller.HistoryFormatCount, Is.EqualTo(baseline),
                "stable frames must not rebuild history text");
        }
        private static void AssertCandidatePoolReused(
            NpcSimulationCoordinator coordinator,
            IReadOnlyList<NpcSocialCandidate> buffer,
            List<NpcSocialCandidate> references)
        {
            Assert.That(coordinator.CandidateBufferForTests, Is.SameAs(buffer), "candidate buffer instance must be stable");
            Assert.That(buffer.Count, Is.EqualTo(references.Count), "candidate buffer size must stay fixed");
            for (var index = 0; index < references.Count; index++)
            {
                Assert.That(ReferenceEquals(buffer[index], references[index]), Is.True,
                    "BuildCandidates must reuse the pooled candidate instance at index " + index);
            }
        }

        [UnityTest]
        public IEnumerator StableFramesDoNotAllocatePerFrameInSocialPath()
        {
            var context = InspectVillage();
            var coordinator = context.Coordinator;
            if (!coordinator.IsBound)
            {
                yield return WaitUntil(() => coordinator.IsBound, 15f);
            }

            Assert.That(coordinator.IsBound, Is.True,
                "coordinator must be bound so the measurement covers the real per-frame social path");

            // The measured window drives the real per-frame path used by ConsumeSimulationFrame/Update:
            // AdvanceSocialConversations -> BuildCandidates -> DetectArrivals -> director.Advance -> ApplySocialTick.
            // Selection is parked far in the future and the social-seek threshold is 0 so no invitation or
            // conversation object is created inside the measured windows.
            var config = new NpcSocialConversationConfig
            {
                TurnIntervalSeconds = 1000d,
                SelectionIntervalSeconds = 100000d,
                MaxConversationSeconds = 1000000d,
                MaxTurns = 100000,
                CooldownSeconds = 100000d,
                SocialSeekThreshold = 0f
            };
            coordinator.ReplaceConversationLineSourceForTests(new MockNpcConversationLineSource(), config);

            for (var warm = 0; warm < 200; warm++)
            {
                coordinator.AdvanceSocialFrameForTests(0.0001d);
            }

            var buffer = coordinator.CandidateBufferForTests;
            Assert.That(buffer.Count, Is.GreaterThanOrEqualTo(1),
                "the real per-frame path must populate the candidate buffer from npcAgents");
            var references = new List<NpcSocialCandidate>(buffer.Count);
            for (var index = 0; index < buffer.Count; index++)
            {
                references.Add(buffer[index]);
            }

            var w1Start = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 200; i++)
            {
                coordinator.AdvanceSocialFrameForTests(0.0001d);
            }

            var w1End = GC.GetAllocatedBytesForCurrentThread();
            AssertCandidatePoolReused(coordinator, buffer, references);

            var w2Start = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 200; i++)
            {
                coordinator.AdvanceSocialFrameForTests(0.0001d);
            }

            var w2End = GC.GetAllocatedBytesForCurrentThread();
            AssertCandidatePoolReused(coordinator, buffer, references);

            var window1 = w1End - w1Start;
            var window2 = w2End - w2Start;
            Debug.Log("[NpcSocialAlloc] realPath window1=" + window1 + " window2=" + window2 +
                " perFrame1=" + (window1 / 200.0).ToString("F2") + " perFrame2=" + (window2 / 200.0).ToString("F2") +
                " candidates=" + buffer.Count);

            Assert.That(window1, Is.LessThan(8192), "window1 allocation should be a small constant, actual=" + window1);
            Assert.That(window2, Is.LessThan(8192), "window2 allocation should be a small constant, actual=" + window2);
            Assert.That(window2, Is.LessThanOrEqualTo(window1 + 1024), "allocation must not grow per frame");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StatusLineNeverOverlapsHistoryText()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1); // 布兰
            yield return null;

            // Seed one real history line so the history "first line" is an NPC record rather than the placeholder.
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                coordinator.Agents[0].NpcId.Value, "米拉", "npc.blacksmith.bran", "布兰",
                new DialogueResponse("状态行重叠测试历史台词。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, context.Session.CurrentSnapshot);
            yield return null;
            Assert.That(controller.HistoryText.text, Does.Contain("状态行重叠测试历史台词"), "history first line is rendered");

            // "正在和…交谈，稍后再试" through the real busy-reject flow.
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            coordinator.ForceActiveConversationForTests(mira, bran);
            controller.DialogueInputField.text = "你好，布兰。";
            controller.SendButton.onClick.Invoke();
            yield return null;
            Assert.That(controller.StatusText.text, Does.Contain("正在和"), "busy rejection status is visible");
            Assert.That(controller.StatusText.text, Does.Contain("稍后再试"));
            AssertStatusLineClearsHistory(controller, "busy rejection");

            // "正在接近 …" and the longest current status must also stay clear of the history first line.
            var statusText = controller.StatusText;
            var originalStatus = statusText.text;
            try
            {
                statusText.text = "正在接近 米拉…";
                AssertStatusLineClearsHistory(controller, "approach");
                statusText.text = "托马斯正在和欧文交谈，稍后再试";
                AssertStatusLineClearsHistory(controller, "longest status");
            }
            finally
            {
                statusText.text = originalStatus;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StatusLineNeverCoveredByTallHistoryText()
        {
            var context = InspectVillage();
            var view = GetView(context);
            var controller = GetController(context);
            var coordinator = context.Coordinator;
            view.Select(1); // 布兰
            yield return null;

            // Three NPC records, each long enough to wrap to two lines at font 13 / 360px width (~six rendered lines).
            var mira = coordinator.Agents[0].NpcId.Value;
            var bran = coordinator.Agents[1].NpcId.Value;
            var stamp = context.Session.CurrentSnapshot;
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("集市今天很热闹，要不要一起去看看？", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, stamp);
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                bran, "布兰", mira, "米拉",
                new DialogueResponse("好，收工后一起去，正好散散心。", DialogueIntent.Continue),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, stamp);
            coordinator.DialogueRuntime.AppendNpcConversationLine(
                mira, "米拉", bran, "布兰",
                new DialogueResponse("那就这么定了，回头见。", DialogueIntent.Leave),
                "MockNpcConversationLineSource", LLMProviderKind.Mock, stamp);
            yield return null;
            yield return null;
            Assert.That(controller.HistoryText.text, Does.Contain("集市今天很热闹"), "three seeded history records are rendered");

            controller.StatusText.text = "接近失败：被阻挡，无法继续前进。";
            yield return null;
            AssertStatusLineClearsHistory(controller, "blocked approach");

            var historyText = controller.HistoryText;
            var historyRect = historyText.rectTransform;
            var body = historyRect.parent as RectTransform;
            historyText.ForceMeshUpdate();
            Assert.That(historyText.textInfo.lineCount, Is.GreaterThanOrEqualTo(3), "history renders multiple lines");
            Assert.That(historyText.verticalAlignment, Is.EqualTo(VerticalAlignmentOptions.Top),
                "history must be top-aligned so tall content cannot grow upward over the status line");
            var historyCorners = new Vector3[4];
            historyRect.GetWorldCorners(historyCorners);
            var historyRectTop = body.InverseTransformPoint(historyCorners[1]).y;
            var historyRenderedTop = body.InverseTransformPoint(
                historyRect.TransformPoint(new Vector3(0f, historyText.textBounds.max.y, 0f))).y;
            Assert.That(historyRenderedTop, Is.LessThanOrEqualTo(historyRectTop + 0.5f),
                "history rendered content must not grow above its own rect top");
            Assert.That(historyText.overflowMode, Is.Not.EqualTo(TextOverflowModes.Overflow),
                "history overflow must clip or ellipsize instead of spilling out");
            Assert.That(historyText.preferredHeight <= historyRect.rect.height + 0.5f ||
                        historyText.overflowMode != TextOverflowModes.Overflow, Is.True,
                "history content must fit its rect or be clipped by the overflow mode");
            yield return null;
        }
        private static void AssertStatusLineClearsHistory(NpcDialoguePanelController controller, string label)
        {
            var statusText = controller.StatusText;
            var historyText = controller.HistoryText;
            var statusRect = statusText.rectTransform;
            var historyRect = historyText.rectTransform;
            var body = statusRect.parent as RectTransform;
            Assert.That(body, Is.Not.Null, label + ": status has a parent");
            Assert.That(ReferenceEquals(historyRect.parent, body), Is.True, label + ": status and history share a parent");

            var statusCorners = new Vector3[4];
            var historyCorners = new Vector3[4];
            statusRect.GetWorldCorners(statusCorners);
            historyRect.GetWorldCorners(historyCorners);
            var statusRectBottom = body.InverseTransformPoint(statusCorners[0]).y;
            var historyRectTop = body.InverseTransformPoint(historyCorners[1]).y;
            Assert.That(statusRectBottom, Is.GreaterThanOrEqualTo(historyRectTop), label + ": status rect must end at or above history rect (y-up)");
            Assert.That(statusRectBottom - historyRectTop, Is.GreaterThanOrEqualTo(2f), label + ": status/history rect gap must be >= 2px");

            statusText.ForceMeshUpdate();
            historyText.ForceMeshUpdate();

            Assert.That(statusText.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis), label + ": status must ellipsize");
            Assert.That(statusText.textInfo.lineCount, Is.EqualTo(1), label + ": status must stay on a single line");
            Assert.That(statusText.preferredHeight, Is.LessThanOrEqualTo(statusRect.rect.height + 0.5f),
                label + ": rendered status height must fit inside its rect");
            Assert.That(statusText.preferredWidth, Is.LessThanOrEqualTo(statusRect.rect.width + 0.5f),
                label + ": status text fits within its width");
            Assert.That(historyText.preferredHeight, Is.LessThanOrEqualTo(historyRect.rect.height + 0.5f),
                label + ": history text must fit inside its rect");

            var statusTextBottom = body.InverseTransformPoint(
                statusRect.TransformPoint(new Vector3(0f, statusText.textBounds.min.y, 0f))).y;
            var historyTextTop = body.InverseTransformPoint(
                historyRect.TransformPoint(new Vector3(0f, historyText.textBounds.max.y, 0f))).y;
            Assert.That(statusTextBottom, Is.GreaterThan(historyTextTop),
                label + ": rendered status text must not overlap the history first line");
        }
    }
}
