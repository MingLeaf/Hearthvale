using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcNeedsUtilityDomainTests
    {
        private const double SecondsPerHour = 3600d;
        private const double SecondsPerMinute = 60d;
        private const double SecondsPerDay = 86400d;
        private const double DayOneEightAm = 8d * SecondsPerHour;

        private readonly List<NpcActivityDecision> _decisions = new List<NpcActivityDecision>();

        [Test]
        public void DefaultActivityRatesChangeNeedsAndFrameDistributionIsInvariant()
        {
            var oneStep = CreateDefaultMachine(out var occupancyOne);
            var manySteps = CreateDefaultMachine(out var occupancyMany);
            Assert.That(oneStep.TryInitialize(DayOneEightAm, _decisions), Is.True);
            ProcessArrivals(oneStep, _decisions);
            manySteps.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(manySteps, _decisions);

            var target = DayOneEightAm + 9d * SecondsPerHour;
            oneStep.TryAdvanceTo(target, _decisions);
            ProcessArrivals(oneStep, _decisions);

            var increments = new[] { 37d, 119d, 733d, 19d, 2579d, 61d, 1237d, 5d, 1009d, 1d };
            var current = DayOneEightAm;
            var index = 0;
            while (current < target)
            {
                var increment = increments[index % increments.Length];
                var next = Math.Min(target, current + increment);
                manySteps.TryAdvanceTo(next, _decisions);
                ProcessArrivals(manySteps, _decisions);
                current = next;
                index++;
            }

            Assert.That(oneStep.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(manySteps.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(oneStep.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(oneStep.Needs.Fatigue, Is.EqualTo(82f).Within(0.0001f));
            Assert.That(oneStep.Needs.Social, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(manySteps.Needs.Fatigue, Is.EqualTo(oneStep.Needs.Fatigue).Within(0.0001f));
            Assert.That(manySteps.Needs.Social, Is.EqualTo(oneStep.Needs.Social).Within(0.0001f));
            Assert.That(occupancyOne.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var ownerOne), Is.True);
            Assert.That(ownerOne.Value, Is.EqualTo("npc.test.mira"));
            Assert.That(occupancyMany.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var ownerMany), Is.True);
            Assert.That(ownerMany.Value, Is.EqualTo("npc.test.mira"));
        }

        [Test]
        public void PausedOrZeroDurationAdvanceFreezesNeedsAndEmitsNoDecision()
        {
            var machine = CreateDefaultMachine(out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);
            machine.TryAdvanceTo(DayOneEightAm + 2.5d * SecondsPerHour, _decisions);
            ProcessArrivals(machine, _decisions);
            var needsBefore = machine.Needs;

            _decisions.Clear();
            Assert.That(machine.TryAdvanceTo(machine.CurrentTotalGameSeconds, _decisions), Is.True);
            Assert.That(_decisions, Is.Empty);
            Assert.That(machine.Needs, Is.EqualTo(needsBefore));
        }

        [Test]
        public void DefaultUtilityChoosesTavernAtSeventeenAndHomeWhenFullySatisfied()
        {
            var machine = CreateDefaultMachine(out _);
            machine.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));

            var satisfied = CreateMachine(CreateDeclaration(0f, 100f), out _);
            satisfied.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(satisfied.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(satisfied.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.house_entrance"));
        }

        [Test]
        public void ExactTieUsesFixedActivityOrder()
        {
            var declaration = CreateDeclaration(
                initialFatigue: 1f,
                initialSocial: 100f,
                leaveEnterFatigueThreshold: 1f,
                leaveReturnFatigueThreshold: 0f,
                workBaseUtility: 50f,
                workFatigueUtilityWeight: 0f,
                workSocialDeficitUtilityWeight: 0f,
                leaveBaseUtility: 50f,
                leaveFatigueUtilityWeight: 0f,
                leaveFatigueRate: -25f);
            var machine = CreateMachine(declaration, out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));

            var eveningDeclaration = CreateDeclaration(
                initialFatigue: 0f,
                initialSocial: 100f,
                tavernBaseUtility: 50f,
                tavernSocialDeficitUtilityWeight: 0f,
                homeBaseUtility: 50f,
                homeFatigueUtilityWeight: 15f);
            var evening = CreateMachine(eveningDeclaration, out _);
            evening.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(evening.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
        }

        private static readonly string[] Roster = { "npc.farmer.mira", "npc.blacksmith.bran",
            "npc.merchant.sela", "npc.tavernkeeper.owen", "npc.woodcutter.tomas" };

        [Test]
        public void StaggeredPeriodsConsumeOnceAndNeverBankMissedBuckets()
        {
            var clocks = NpcSlackSchedule.Bind(Roster, 0);
            Assert.That(clocks.Select(c => c.Period), Is.EqualTo(new[] {120,115,121,116,118}));
            Assert.That(clocks.Select(c => c.Phase), Is.EqualTo(new[] {98,32,76,54,10}));
            foreach (var clock in clocks)
            {
                Assert.That(clock.Consume(clock.Phase - .001, out _), Is.False);
                Assert.That(clock.Consume(clock.Phase, out var k) && k == 0, Is.True);
                Assert.That(clock.Consume(clock.Phase, out _), Is.False);
                Assert.That(clock.Consume(clock.Phase + clock.Period * 4, out k) && k == 4, Is.True);
                var rebound = NpcSlackSchedule.Bind(Roster.Reverse(), clock.Phase + clock.Period * 4)
                    .Single(c => c.Id == clock.Id);
                Assert.That(rebound.Consume(clock.Phase + clock.Period * 4, out _), Is.False);
                Assert.That(rebound.Draw("slack", k), Is.EqualTo(clock.Draw("slack", k)));
                Assert.That(clock.Draw("branch", k), Is.Not.EqualTo(clock.Draw("talk", k)));
            }
            var collisions = NpcSlackSchedule.Bind(Enumerable.Range(0,11).Select(i => "id" + i), 0);
            Assert.That(collisions.Select(x => x.Period), Is.EquivalentTo(Enumerable.Range(115,11)));
            Assert.That(new float[]{10,50,80,100}.Select(NpcSlackSchedule.Probability),
                Is.EqualTo(new[]{.05,.25,.4,.5}));
            Assert.That(NpcSlackSchedule.WantsTalk(.649999), Is.True);
            Assert.That(NpcSlackSchedule.WantsTalk(.65), Is.False);
        }

        [Test]
        public void WeightedTalkUsesStableCumulativeBoundsAndZeroFallback()
        {
            var me = new NpcTalkCandidate("me", 0, 0, 0, true);
            var a = new NpcTalkCandidate("a", 0, 4, 2, true);
            var b = new NpcTalkCandidate("b", 3.999f, 0, 4, true);
            var far = new NpcTalkCandidate("c", 4.001f, 0, 100, true);
            var busy = new NpcTalkCandidate("d", 0, 1, 100, false);
            var row = new[]{ me, b, a, busy, far };
            Assert.That(NpcTalk.Choose("me", row, .999), Is.EqualTo("c"));
            Assert.That(NpcTalk.Choose("me", new[]{me,busy,far}, .9), Is.EqualTo("c"));
            Assert.That(NpcTalk.Choose("me", new[]{me,busy}, .9), Is.Null);
            row[4] = new NpcTalkCandidate("c", 4.001f, 0, 100, false);
            row[1] = new NpcTalkCandidate("b", 410, 0, 4, true);
            Assert.That(NpcTalk.Choose("me", row, .33), Is.EqualTo("a"));
            Assert.That(NpcTalk.Choose("me", row.Reverse().ToArray(), .34), Is.EqualTo("b"));
            Assert.That(NpcTalk.Choose("me", new[]{me,b,a}, .34), Is.EqualTo("b"));
            foreach (int value in new[]{0,1,50})
            {
                row[1] = new NpcTalkCandidate("a",0,0,value,true);
                row[2] = new NpcTalkCandidate("b",0,0,value,true);
                Assert.That(NpcTalk.Choose("me",row,.499), Is.EqualTo("a"));
                Assert.That(NpcTalk.Choose("me",row,.5), Is.EqualTo("b"));
            }
        }

        [Test]
        public void SlackPreservesWorkAcrossHourAndReleasesOnChangeOrOverride()
        {
            var machine = CreateDefaultMachine(out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            Assert.That(machine.TryBeginSlack(480), Is.False);
            ProcessArrivals(machine, _decisions);
            _decisions.Clear();
            machine.TryAdvanceTo(530 * 60, _decisions);
            Assert.That(machine.TryBeginSlack(530), Is.True);
            Assert.That(machine.TryBeginSlack(535), Is.False);
            machine.TryAdvanceTo(559.999 * 60, _decisions);
            Assert.That(machine.Slacking, Is.True);
            machine.TryAdvanceTo(560 * 60, _decisions);
            Assert.That(machine.Slacking, Is.False);
            Assert.That(_decisions, Is.Empty);
            Assert.That(machine.TryBeginSlack(560), Is.True);
            machine.NotifyExternalDebugOverride();
            Assert.That(machine.Slacking, Is.False);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Blocked));
            machine = CreateDefaultMachine(out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);
            machine.TryAdvanceTo(1015 * 60, _decisions);
            Assert.That(machine.TryBeginSlack(1015), Is.True);
            Assert.That(machine.ReachesBoundary(1020 * 60), Is.True);
            machine.TryAdvanceTo(1020 * 60, _decisions);
            Assert.That(machine.Slacking, Is.False);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.GoTo));
        }

        [Test]
        public void SlackTravelSurvivesThirtySecondsAndHourWithoutDuplicatingWork()
        {
            var m = CreateDefaultMachine(out var occupancy);
            m.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(m, _decisions);
            var anchor = m.CurrentTarget.Value;
            _decisions.Clear();
            m.TryAdvanceTo(520 * 60, _decisions);
            Assert.That(m.TryBeginSlack(520) && m.TryBeginSlackChat(true), Is.True);
            Assert.That(m.SlackUntil, Is.Null);
            Assert.That(occupancy.TryGetOwner(anchor, out _), Is.False);
            Assert.That(m.NotifyArrived(anchor), Is.False);
            m.TryAdvanceTo(580 * 60, _decisions);
            var needs = m.Needs;
            m.TryAdvanceTo(580 * 60, _decisions);
            Assert.That(m.Needs.Fatigue, Is.EqualTo(needs.Fatigue));
            Assert.That(m.Needs.Fatigue, Is.EqualTo(10 + 8 * 100d / 60).Within(.001));
            Assert.That(m.Needs.Social, Is.EqualTo(60 - 7 * 100d / 60).Within(.001));
            Assert.That(m.Slacking, Is.True);
            Assert.That(_decisions, Is.Empty);
            m.EndRequestHold(_decisions, true);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(m.Phase, Is.EqualTo(NpcActivityPhase.GoTo));
            Assert.That(m.Slacking, Is.False);
        }

        [Test]
        public void SevenDaySlackMatchesUninterruptedWorkAndLeave()
        {
            var machine = CreateDefaultMachine(out _);
            var reference = CreateDefaultMachine(out _);
            foreach (var m in new[] { machine, reference })
            {
                _decisions.Clear();
                m.TryInitialize(DayOneEightAm, _decisions);
                ProcessArrivals(m, _decisions);
            }
            var clock = NpcSlackSchedule.Bind(Roster, 480).Single(c => c.Id == Roster[0]);
            int leaves = 0;
            for (int day = 0; day < 7; day++)
            {
                var checks = new List<string>();
                for (int t = 481 + day * 1440; t <= 480 + (day+1)*1440; t++)
                {
                    _decisions.Clear();
                    machine.TryAdvanceTo(t * 60, _decisions, true);
                    leaves += _decisions.Count(x => x.Activity == NpcActivityKind.LeaveRest);
                    _decisions.Clear();
                    reference.TryAdvanceTo(t * 60, _decisions, true);
                    Assert.That(machine.Needs.Fatigue, Is.EqualTo(reference.Needs.Fatigue));
                    Assert.That(machine.Needs.Social, Is.EqualTo(reference.Needs.Social));
                    Assert.That(machine.CurrentActivity, Is.EqualTo(reference.CurrentActivity));
                    if (!clock.Consume(t, out var k) || machine.CurrentActivity != NpcActivityKind.Work ||
                        machine.Phase != NpcActivityPhase.Doing || machine.Slacking) continue;
                    bool hit = clock.Draw("slack", k) < NpcSlackSchedule.Probability(machine.Needs.Fatigue);
                    if (hit) Assert.That(machine.TryBeginSlack(t), Is.True);
                    checks.Add(k + (hit ? "*" : ""));
                }
                TestContext.WriteLine("W19 seven day=" + (day+1) + " buckets=" + string.Join(",", checks));
            }
            Assert.That(leaves, Is.EqualTo(3));
        }

        [Test]
        public void DefaultSevenDayLoopNaturallyProducesBoundedLeaveRest()
        {
            var machine = CreateDefaultMachine(out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);

            var leaveDecisions = new List<NpcActivityDecision>();
            var returnDecisions = new List<NpcActivityDecision>();
            for (var day = 1; day <= 7; day++)
            {
                var target = DayOneEightAm + day * SecondsPerDay;
                _decisions.Clear();
                Assert.That(machine.TryAdvanceTo(target, _decisions, assumeImmediateArrival: true), Is.True);
                foreach (var decision in _decisions)
                {
                    if (decision.Activity == NpcActivityKind.LeaveRest)
                    {
                        leaveDecisions.Add(decision);
                    }
                    else if (decision.Activity == NpcActivityKind.Work &&
                             decision.Reason == NpcActivityDecisionReason.Threshold &&
                             leaveDecisions.Count > returnDecisions.Count)
                    {
                        returnDecisions.Add(decision);
                    }
                }

                ProcessArrivals(machine, _decisions);
            }

            Assert.That(leaveDecisions.Select(decision => decision.TotalGameSeconds), Is.EqualTo(new[]
            {
                130050d,
                302625d,
                473625d
            }));
            Assert.That(returnDecisions.Select(decision => decision.TotalGameSeconds), Is.EqualTo(new[]
            {
                137250d,
                309825d,
                480825d
            }));
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            var missedWorkSeconds = leaveDecisions.Count * 2d * SecondsPerHour;
            var workWindowSeconds = 7d * 9d * SecondsPerHour;
            var workingRatio = (workWindowSeconds - missedWorkSeconds) / workWindowSeconds;
            Assert.That(workingRatio, Is.EqualTo(57d / 63d).Within(0.0001f));
        }

        [Test]
        public void DayOneEveningStaysTavernUntilClosing()
        {
            var machine = CreateDefaultMachine(out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);

            for (var hour = 18; hour <= 21; hour++)
            {
                _decisions.Clear();
                machine.TryAdvanceTo(hour * SecondsPerHour, _decisions, assumeImmediateArrival: true);
                Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial), $"Hour {hour}");
                Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Doing), $"Hour {hour} should remain Doing");
            }
        }

        [Test]
        public void SevenDayEveningsHaveAtMostOneTavernToHomeSwitch()
        {
            var machine = CreateDefaultMachine(out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);
            var sawTavern = false;
            var sawHome = false;

            for (var day = 1; day <= 7; day++)
            {
                var evening = new List<NpcActivityKind>();
                var current = machine.CurrentActivity;
                if (current == NpcActivityKind.TavernSocial || current == NpcActivityKind.HomeRest)
                {
                    evening.Add(current.Value);
                }

                _decisions.Clear();
                machine.TryAdvanceTo((8d + day * 24d) * SecondsPerHour, _decisions, assumeImmediateArrival: true);
                foreach (var decision in _decisions)
                {
                    if (decision.Activity != NpcActivityKind.TavernSocial && decision.Activity != NpcActivityKind.HomeRest)
                    {
                        continue;
                    }

                    if (evening.Count == 0 || evening[evening.Count - 1] != decision.Activity)
                    {
                        evening.Add(decision.Activity);
                    }
                }

                for (var index = 0; index < evening.Count; index++)
                {
                    if (evening[index] == NpcActivityKind.TavernSocial)
                    {
                        sawTavern = true;
                    }

                    if (evening[index] == NpcActivityKind.HomeRest)
                    {
                        sawHome = true;
                    }
                }

                var switches = 0;
                for (var index = 1; index < evening.Count; index++)
                {
                    if (evening[index - 1] == NpcActivityKind.TavernSocial && evening[index] == NpcActivityKind.HomeRest)
                    {
                        switches++;
                    }

                    if (index >= 2)
                    {
                        Assert.That(evening[index], Is.Not.EqualTo(evening[index - 2]),
                            $"Evening A->B->A oscillation on Day {day}: {string.Join(" -> ", evening)}");
                    }
                }

                Assert.That(switches, Is.LessThanOrEqualTo(1), $"Day {day}: {string.Join(" -> ", evening)}");
            }

            Assert.That(sawTavern, Is.True);
            Assert.That(sawHome, Is.True);
        }
        [Test]
        public void HighInitialFatigueRecoversInThreeHoursAndReturnsToWork()
        {
            var machine = CreateMachine(CreateDeclaration(100f, 60f), out _);
            machine.TryInitialize(DayOneEightAm, _decisions);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.LeaveRest));
            ProcessArrivals(machine, _decisions);

            _decisions.Clear();
            machine.TryAdvanceTo(DayOneEightAm + 3d * SecondsPerHour, _decisions);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(_decisions[0].Reason, Is.EqualTo(NpcActivityDecisionReason.Threshold));
            Assert.That(machine.Needs.Fatigue, Is.EqualTo(40f).Within(0.0001f));
        }

        [Test]
        public void LeaveRestIsRejectedAfterTheFourHourBudgetCutoff()
        {
            var machine = CreateMachine(CreateDeclaration(80f, 60f), out _);
            var onePastCutoff = DayOneEightAm + 5d * SecondsPerHour + 60d;
            machine.TryInitialize(onePastCutoff, _decisions);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.field_work"));
        }

        [Test]
        public void SimultaneousThresholdAndHourBoundaryProduceOneDecision()
        {
            var oneStep = CreateMachine(CreateDeclaration(100f, 60f), out _);
            oneStep.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(oneStep, _decisions);
            _decisions.Clear();
            oneStep.TryAdvanceTo(11d * SecondsPerHour, _decisions);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].TotalGameSeconds, Is.EqualTo(11d * SecondsPerHour).Within(0.0001d));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.Work));

            var manySteps = CreateMachine(CreateDeclaration(100f, 60f), out _);
            manySteps.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(manySteps, _decisions);
            _decisions.Clear();
            var current = DayOneEightAm;
            while (current < 11d * SecondsPerHour)
            {
                var next = Math.Min(11d * SecondsPerHour, current + 61d);
                manySteps.TryAdvanceTo(next, _decisions);
                ProcessArrivals(manySteps, _decisions);
                current = next;
            }

            Assert.That(manySteps.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(manySteps.Needs.Fatigue, Is.EqualTo(40f).Within(0.0001f));
        }

        [Test]
        public void AnchorOccupancyIsExclusiveAndOnlyOwnerCanRelease()
        {
            var occupancy = new AnchorOccupancy();
            var mira = NpcId.Create("npc.test.mira");
            var other = NpcId.Create("npc.test.other");
            var anchor = AnchorId.Create("anchor.tavern.seating_01");
            Assert.That(occupancy.TryAcquire(anchor, mira), Is.True);
            Assert.That(occupancy.TryAcquire(anchor, mira), Is.True);
            Assert.That(occupancy.TryAcquire(anchor, other), Is.False);
            Assert.That(occupancy.TryRelease(anchor, other), Is.False);
            Assert.That(occupancy.TryGetOwner(anchor, out var owner), Is.True);
            Assert.That(owner, Is.EqualTo(mira));
            Assert.That(occupancy.TryRelease(anchor, mira), Is.True);
            Assert.That(occupancy.Count, Is.Zero);
        }

        [Test]
        public void TavernSeatingUsesOrderAndFallsBackToSharedEntrance()
        {
            var occupancy = new AnchorOccupancy();
            var mira = NpcId.Create("npc.test.mira");
            var other = NpcId.Create("npc.test.other");
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_01"), other), Is.True);
            var firstFree = new NpcActivityStateMachine(
                mira,
                CreateDefinition(CreateDeclaration()),
                occupancy);
            firstFree.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(firstFree.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_02"));
            firstFree.Shutdown();
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_02"), other), Is.True);
            var fallback = new NpcActivityStateMachine(
                mira,
                CreateDefinition(CreateDeclaration()),
                occupancy);
            fallback.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(fallback.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(fallback.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            fallback.NotifyCommandSubmitted();
            Assert.That(fallback.NotifyArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            Assert.That(fallback.Phase, Is.EqualTo(NpcActivityPhase.Doing));

            // tavern.entrance is a shared hall area. Even a synthetic legacy claim on that
            // anchor must not turn it into an exclusive resource or push a guest to HomeRest.
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.entrance"), other), Is.True);
            var secondGuest = new NpcActivityStateMachine(
                NpcId.Create("npc.test.second_guest"),
                CreateDefinition(CreateDeclaration()),
                occupancy);
            secondGuest.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(secondGuest.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(secondGuest.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            secondGuest.NotifyCommandSubmitted();
            Assert.That(secondGuest.NotifyArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            Assert.That(secondGuest.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.entrance"), out var entranceOwner), Is.True);
            Assert.That(entranceOwner, Is.EqualTo(other), "The shared hall path must not overwrite unrelated occupancy state.");
        }

        [Test]
        public void RequestHoldReleasesSeatAndResumesAtRestWithoutSecondNeedsIntegration()
        {
            var machine = CreateMachine(CreateDeclaration(), out var occupancy);
            Assert.That(machine.TryInitialize(21d * SecondsPerHour, _decisions), Is.True);
            ProcessArrivals(machine, _decisions);
            var seat = AnchorId.Create("anchor.tavern.seating_01");
            Assert.That(occupancy.TryGetOwner(seat, out _), Is.True);
            var needs = machine.Needs;

            Assert.That(machine.TryBeginRequestHold(), Is.True);
            Assert.That(occupancy.TryGetOwner(seat, out _), Is.False);
            Assert.That(machine.NotifyArrived(seat), Is.False);
            Assert.That(machine.TryAdvanceTo(22d * SecondsPerHour, _decisions), Is.True);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(machine.RequestHoldEnteredRest, Is.True);
            Assert.That(machine.Needs, Is.EqualTo(needs));
            Assert.That(_decisions, Is.Empty);

            machine.EndRequestHold(_decisions, resumeNavigation: true);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(machine.TryAdvanceTo(22d * SecondsPerHour, _decisions), Is.True);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(machine.Needs, Is.EqualTo(needs));
            Assert.That(occupancy.TryGetOwner(seat, out _), Is.False);
        }

        [Test]
        public void TavernSocialApproachProducesTwoLegDecisionWithoutLockingSeatBeforeArrival()
        {
            _decisions.Clear();
            var machine = CreateMachine(CreateDeclaration(tavernApproachAnchorId: "anchor.tavern.entrance"), out var occupancy);
            Assert.That(machine.TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            var decision = _decisions[0];
            Assert.That(decision.Activity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(decision.TargetAnchorId.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(decision.ApproachAnchorId.HasValue, Is.True);
            Assert.That(decision.ApproachAnchorId.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(decision.AllowsSharedArrival, Is.True);
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out _), Is.False,
                "A seat must not be reserved before the first NPC actually arrives.");
            Assert.That(machine.CurrentApproach.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(machine.CurrentLegTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));

            machine.NotifyCommandSubmitted();
            Assert.That(machine.NotifyApproachArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.GoTo));
            Assert.That(machine.CurrentLegTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(machine.CurrentLegAllowsSharedArrival, Is.False);
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out _), Is.False);

            machine.NotifyCommandSubmitted();
            Assert.That(machine.NotifyArrived(AnchorId.Create("anchor.tavern.seating_01")), Is.True);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var owner), Is.True);
            Assert.That(owner.Value, Is.EqualTo("npc.test.mira"));
            _decisions.Clear();
        }

        [Test]
        public void TavernSocialApproachFullSeatingIsSingleLegToSharedEntrance()
        {
            _decisions.Clear();
            var machine = CreateMachine(CreateDeclaration(tavernApproachAnchorId: "anchor.tavern.entrance"), out var occupancy);
            var other = NpcId.Create("npc.test.other");
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_01"), other), Is.True);
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_02"), other), Is.True);
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.entrance"), other), Is.True);
            Assert.That(machine.TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(_decisions[0].TargetAnchorId.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(_decisions[0].ApproachAnchorId.HasValue, Is.False);
            Assert.That(_decisions[0].AllowsSharedArrival, Is.True);
            machine.NotifyCommandSubmitted();
            Assert.That(machine.NotifyArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.entrance"), out var entranceOwner), Is.True);
            Assert.That(entranceOwner, Is.EqualTo(other), "Shared entrance must not overwrite or require exclusive ownership.");
            _decisions.Clear();
        }

        [Test]
        public void TavernSocialApproachLegFailureBlocksWithoutClaimingSeat()
        {
            _decisions.Clear();
            var machine = CreateMachine(CreateDeclaration(tavernApproachAnchorId: "anchor.tavern.entrance"), out var occupancy);
            Assert.That(machine.TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
            machine.NotifyCommandSubmitted();
            machine.NotifyNavigationFailed();
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Blocked));
            Assert.That(machine.Error, Is.EqualTo(NpcActivityError.NavigationFailure));
            Assert.That(occupancy.Count, Is.Zero);
            _decisions.Clear();
        }

        [Test]
        public void TavernSeatsClaimOnArrivalAndContentionRetargetsImmediately()
        {
            var occupancy = new AnchorOccupancy();
            var clients = new NpcActivityStateMachine[4];
            for (var index = 0; index < clients.Length; index++)
            {
                var declaration = CreateDeclaration(
                    homeAnchorId: "anchor.test.home_" + index,
                    tavernApproachAnchorId: "anchor.tavern.entrance");
                clients[index] = new NpcActivityStateMachine(
                    NpcId.Create("npc.test.client_" + index),
                    CreateDefinition(declaration),
                    occupancy);
                _decisions.Clear();
                Assert.That(clients[index].TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
                Assert.That(clients[index].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
                ReachFinalTavernLeg(clients[index], _decisions);
            }

            Assert.That(occupancy.Count, Is.Zero,
                "All four guests may target seating_01 while en route; no seat is reserved before arrival.");

            _decisions.Clear();
            Assert.That(clients[0].NotifyArrived(AnchorId.Create("anchor.tavern.seating_01"), _decisions), Is.True);
            Assert.That(clients[0].Phase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(_decisions, Is.Empty);

            _decisions.Clear();
            Assert.That(clients[1].TryRefreshDynamicTarget(_decisions), Is.True);
            Assert.That(clients[1].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_02"));
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Reason, Is.EqualTo(NpcActivityDecisionReason.TargetChanged));
            Assert.That(_decisions[0].TargetAnchorId.Value, Is.EqualTo("anchor.tavern.seating_02"));

            Assert.That(clients[2].TryRefreshDynamicTarget(_decisions), Is.True);
            Assert.That(clients[3].TryRefreshDynamicTarget(_decisions), Is.True);
            Assert.That(clients[2].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_02"));
            Assert.That(clients[3].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_02"));

            clients[1].NotifyCommandSubmitted();
            Assert.That(clients[1].NotifyArrived(AnchorId.Create("anchor.tavern.seating_02")), Is.True);
            Assert.That(clients[1].Phase, Is.EqualTo(NpcActivityPhase.Doing));

            _decisions.Clear();
            Assert.That(clients[2].TryRefreshDynamicTarget(_decisions), Is.True);
            Assert.That(clients[3].TryRefreshDynamicTarget(_decisions), Is.True);
            Assert.That(clients[2].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(clients[3].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(_decisions.Any(decision =>
                decision.Reason == NpcActivityDecisionReason.TargetChanged && decision.AllowsSharedArrival), Is.True);

            foreach (var client in new[] { clients[2], clients[3] })
            {
                client.NotifyCommandSubmitted();
                Assert.That(client.NotifyArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
                Assert.That(client.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            }

            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var seatOneOwner), Is.True);
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_02"), out var seatTwoOwner), Is.True);
            Assert.That(seatOneOwner, Is.Not.EqualTo(seatTwoOwner));
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.entrance"), out _), Is.False,
                "Shared entrance guests must not acquire an exclusive owner.");
            Assert.That(clients.All(client => client.CurrentActivity == NpcActivityKind.TavernSocial), Is.True);
            Assert.That(clients.Any(client => client.CurrentActivity == NpcActivityKind.HomeRest), Is.False);
            Assert.That(clients.Where(client => client.CurrentTarget.Value.Value == "anchor.tavern.entrance")
                .All(client => client.Phase == NpcActivityPhase.Doing), Is.True);

            // A released seat is immediately visible to guests waiting in the shared hall.
            clients[0].Shutdown();
            _decisions.Clear();
            Assert.That(clients[2].TryRefreshDynamicTarget(_decisions), Is.True);
            Assert.That(clients[2].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(_decisions.Single().Reason, Is.EqualTo(NpcActivityDecisionReason.TargetChanged));
            clients[2].NotifyCommandSubmitted();
            Assert.That(clients[2].NotifyArrived(AnchorId.Create("anchor.tavern.seating_01")), Is.True);
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var replacement), Is.True);
            Assert.That(replacement.Value, Is.EqualTo("npc.test.client_2"));
        }

        [Test]
        public void StableTavernHourBoundaryDoesNotReissueTheSameTarget()
        {
            var machine = CreateDefaultMachine(out var occupancy);
            Assert.That(machine.TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
            ProcessArrivals(machine, _decisions);
            _decisions.Clear();

            Assert.That(machine.TryAdvanceTo(18d * SecondsPerHour, _decisions), Is.True);
            Assert.That(_decisions, Is.Empty, "18:00 must not restart a stable TavernSocial target.");
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var owner), Is.True);
            Assert.That(owner.Value, Is.EqualTo("npc.test.mira"));
        }

        [Test]
        public void OwenWorksFromSixteenToTwoThirtyAndRestsTheRestOfTheDay()
        {
            var declaration = CreateDeclaration(
                workAnchorId: "anchor.tavern.keeper_post",
                homeAnchorId: "anchor.tavern.keeper_door",
                workStartHour: 16,
                workEndHour: 2,
                workEndMinute: 30,
                homeEndHour: 16,
                homeEndMinute: 0,
                tavernEnabled: false);
            var machine = CreateMachine(declaration, out _);
            var dayOneSixteen = 16d * SecondsPerHour;
            var dayTwoTwoThirty = SecondsPerDay + 2d * SecondsPerHour + 30d * SecondsPerMinute;
            var dayTwoSixteen = SecondsPerDay + 16d * SecondsPerHour;

            Assert.That(machine.TryInitialize(dayOneSixteen, _decisions), Is.True);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.keeper_post"));
            ProcessArrivals(machine, _decisions);

            Assert.That(machine.TryAdvanceTo(dayTwoTwoThirty - SecondsPerMinute, _decisions), Is.True);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(_decisions, Is.Empty);

            Assert.That(machine.TryAdvanceTo(dayTwoTwoThirty, _decisions), Is.True);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.keeper_door"));
            Assert.That(_decisions.Single().Reason, Is.EqualTo(NpcActivityDecisionReason.ActivityEnded));
            Assert.That(_decisions.Single().TotalGameSeconds, Is.EqualTo(dayTwoTwoThirty).Within(0.0001d));
            Assert.That(_decisions.Any(decision => decision.Activity == NpcActivityKind.TavernSocial), Is.False);
            ProcessArrivals(machine, _decisions);

            Assert.That(machine.TryAdvanceTo(dayTwoSixteen, _decisions), Is.True);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.keeper_post"));
            Assert.That(_decisions.Single().TotalGameSeconds, Is.EqualTo(dayTwoSixteen).Within(0.0001d));
        }
        [Test]
        public void BlockedStateRetriesOnceAtTheNextDecisionPoint()
        {
            var machine = CreateDefaultMachine(out var occupancy);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);
            machine.NotifyNavigationFailed();
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Blocked));
            Assert.That(occupancy.Count, Is.Zero);

            _decisions.Clear();
            machine.TryAdvanceTo(9d * SecondsPerHour, _decisions);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(_decisions[0].RequiresNavigation, Is.True);
            machine.NotifyCommandSubmitted();
            machine.NotifyArrived(_decisions[0].TargetAnchorId);

            _decisions.Clear();
            machine.TryAdvanceTo(10d * SecondsPerHour, _decisions);
            Assert.That(_decisions, Is.Empty);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Doing));
        }

        [Test]
        public void ExternalOverrideReleasesOccupancyAndRecoversAtNextDecisionPoint()
        {
            var machine = CreateDefaultMachine(out var occupancy);
            machine.TryInitialize(DayOneEightAm, _decisions);
            ProcessArrivals(machine, _decisions);
            machine.NotifyExternalDebugOverride();
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Blocked));
            Assert.That(machine.Error, Is.EqualTo(NpcActivityError.ExternalDebugOverride));
            Assert.That(occupancy.Count, Is.Zero);

            _decisions.Clear();
            machine.TryAdvanceTo(9d * SecondsPerHour, _decisions);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(_decisions[0].RequiresNavigation, Is.True);
        }

        [Test]
        public void InvalidNeedsUtilityConfigurationsFailWithSpecificErrors()
        {
            AssertInvalid(CreateDeclaration(initialFatigue: 101f), "Initial fatigue");
            AssertInvalid(CreateDeclaration(leaveReturnFatigueThreshold: 80f, leaveEnterFatigueThreshold: 80f), "Leave thresholds");
            AssertInvalid(CreateDeclaration(maxLeaveAbsenceHours: 5f), "Maximum leave absence");
            AssertInvalid(CreateDeclaration(workFatigueRate: -1f), "Work must raise fatigue");
            AssertInvalid(CreateDeclaration(tavernFatigueRate: 1f), "TavernSocial must keep fatigue");
            AssertInvalid(CreateDeclaration(homeFatigueRate: 1f), "HomeRest must lower fatigue");
            AssertInvalid(CreateDeclaration(leaveFatigueRate: -10f), "Worst-case LeaveRest recovery");

            var duplicate = CreateDeclaration(duplicateTavernTargets: true);
            AssertInvalid(duplicate, "duplicate target");

            var missingFallback = CreateDeclaration(tavernFallbackAnchorId: null);
            AssertInvalid(missingFallback, "TavernSocial requires a fallback anchor");

            var approachDuplicatesTarget = CreateDeclaration(tavernApproachAnchorId: "anchor.tavern.seating_01");
            AssertInvalid(approachDuplicatesTarget, "approach must not duplicate a target");
            var approachInvalidAnchor = CreateDeclaration(tavernApproachAnchorId: ".invalid-anchor");
            AssertInvalid(approachInvalidAnchor, "approach:");

            var coverageGap = CreateDeclaration(homeEndHour: 7);
            AssertInvalid(coverageGap, "no base activity candidate");

            var invalidMinute = CreateDeclaration(workStartMinute: 60);
            AssertInvalid(invalidMinute, "invalid window");

            var minuteCoverageGap = CreateDeclaration(
                workStartMinute: 30,
                homeEndMinute: 0);
            AssertInvalid(minuteCoverageGap, "Hour 08 has no base activity candidate");
        }

        private static NpcActivityStateMachine CreateDefaultMachine(out AnchorOccupancy occupancy)
        {
            return CreateMachine(CreateDeclaration(), out occupancy);
        }

        private static NpcActivityStateMachine CreateMachine(
            NpcNeedsUtilityDeclaration declaration,
            out AnchorOccupancy occupancy)
        {
            occupancy = new AnchorOccupancy();
            return new NpcActivityStateMachine(
                NpcId.Create("npc.test.mira"),
                CreateDefinition(declaration),
                occupancy);
        }

        private static NpcNeedsUtilityDefinition CreateDefinition(NpcNeedsUtilityDeclaration declaration)
        {
            Assert.That(NpcNeedsUtilityDefinition.TryCreate(declaration, out var definition, out var errors), Is.True,
                string.Join(" | ", errors));
            return definition;
        }

        private static void ProcessArrivals(
            NpcActivityStateMachine machine,
            List<NpcActivityDecision> decisions)
        {
            foreach (var decision in decisions)
            {
                if (!decision.RequiresNavigation)
                {
                    continue;
                }

                machine.NotifyCommandSubmitted();
                if (decision.ApproachAnchorId.HasValue)
                {
                    machine.NotifyApproachArrived(decision.ApproachAnchorId.Value);
                    machine.NotifyCommandSubmitted();
                }

                machine.NotifyArrived(decision.TargetAnchorId);
            }

            decisions.Clear();
        }

        private static void ReachFinalTavernLeg(
            NpcActivityStateMachine machine,
            List<NpcActivityDecision> decisions)
        {
            machine.NotifyCommandSubmitted();
            if (machine.CurrentApproach.HasValue)
            {
                Assert.That(machine.NotifyApproachArrived(machine.CurrentApproach.Value), Is.True);
                machine.NotifyCommandSubmitted();
            }

            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.GoTo));
            Assert.That(machine.CurrentLegTarget.HasValue, Is.True);
            decisions.Clear();
        }

        private static void AssertInvalid(NpcNeedsUtilityDeclaration declaration, string expected)
        {
            Assert.That(NpcNeedsUtilityDefinition.TryCreate(declaration, out var definition, out var errors), Is.False);
            Assert.That(definition, Is.Null);
            Assert.That(string.Join(" | ", errors), Does.Contain(expected));
        }

        private static NpcNeedsUtilityDeclaration CreateDeclaration(
            float initialFatigue = 10f,
            float initialSocial = 60f,
            float leaveEnterFatigueThreshold = 80f,
            float leaveReturnFatigueThreshold = 40f,
            float maxLeaveAbsenceHours = 4f,
            float workFatigueRate = 8f,
            float tavernFatigueRate = 0f,
            float homeFatigueRate = -3.5f,
            float leaveFatigueRate = -20f,
            float workBaseUtility = 60f,
            float workFatigueUtilityWeight = -20f,
            float workSocialDeficitUtilityWeight = -10f,
            float tavernBaseUtility = 20f,
            float tavernSocialDeficitUtilityWeight = 100f,
            float homeBaseUtility = 25f,
            float homeFatigueUtilityWeight = 15f,
            float leaveBaseUtility = 25f,
            float leaveFatigueUtilityWeight = 100f,
            string tavernFallbackAnchorId = "anchor.tavern.entrance",
            string tavernApproachAnchorId = null,
            int homeEndHour = 8,
            bool duplicateTavernTargets = false,
            bool workEnabled = true,
            bool tavernEnabled = true,
            bool homeEnabled = true,
            bool leaveEnabled = true,
            string workAnchorId = "anchor.farm.field_work",
            string homeAnchorId = "anchor.farm.house_entrance",
            int workStartHour = 8,
            int workEndHour = 17,
            int workStartMinute = 0,
            int workEndMinute = 0,
            int tavernStartHour = 17,
            int tavernEndHour = 22,
            int tavernStartMinute = 0,
            int tavernEndMinute = 0,
            int homeEndMinute = 0)
        {
            var tavernTargets = duplicateTavernTargets
                ? new[] { "anchor.tavern.seating_01", "anchor.tavern.seating_01" }
                : new[] { "anchor.tavern.seating_01", "anchor.tavern.seating_02" };
            return new NpcNeedsUtilityDeclaration(
                initialFatigue,
                initialSocial,
                leaveEnterFatigueThreshold,
                leaveReturnFatigueThreshold,
                maxLeaveAbsenceHours,
                new[]
                {
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.Work,
                        workStartHour,
                        workEndHour,
                        workFatigueRate,
                        -7f,
                        workBaseUtility,
                        workFatigueUtilityWeight,
                        workSocialDeficitUtilityWeight,
                        new[] { workAnchorId },
                        null,
                        null,
                        workEnabled,
                        workStartMinute,
                        workEndMinute),
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.TavernSocial,
                        tavernStartHour,
                        tavernEndHour,
                        tavernFatigueRate,
                        20f,
                        tavernBaseUtility,
                        0f,
                        tavernSocialDeficitUtilityWeight,
                        tavernTargets,
                        tavernFallbackAnchorId,
                        tavernApproachAnchorId,
                        tavernEnabled,
                        tavernStartMinute,
                        tavernEndMinute),
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.HomeRest,
                        workEndHour,
                        homeEndHour,
                        homeFatigueRate,
                        0f,
                        homeBaseUtility,
                        homeFatigueUtilityWeight,
                        0f,
                        new[] { homeAnchorId },
                        null,
                        null,
                        homeEnabled,
                        workEndMinute,
                        homeEndMinute),
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.LeaveRest,
                        workStartHour,
                        workEndHour,
                        leaveFatigueRate,
                        0f,
                        leaveBaseUtility,
                        leaveFatigueUtilityWeight,
                        0f,
                        new[] { homeAnchorId },
                        null,
                        null,
                        leaveEnabled,
                        workStartMinute,
                        workEndMinute)
                });
        }















        [Test]
        public void DisabledActivityIsExcludedFromScoringAndOccupancy()
        {
            var declaration = CreateDeclaration(
                workAnchorId: "anchor.smithy.anvil_work",
                homeAnchorId: "anchor.residence.east_a.entrance",
                workStartHour: 8,
                workEndHour: 17,
                tavernStartHour: 17,
                tavernEndHour: 22,
                tavernEnabled: false);
            var machine = CreateMachine(declaration, out var occupancy);
            Assert.That(machine.TryInitialize(DayOneEightAm, _decisions), Is.True);
            ProcessArrivals(machine, _decisions);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.smithy.anvil_work"));

            Assert.That(machine.TryAdvanceTo(17d * SecondsPerHour, _decisions), Is.True);
            Assert.That(machine.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(machine.CurrentTarget.Value.Value, Is.EqualTo("anchor.residence.east_a.entrance"));
            Assert.That(_decisions.Any(d => d.Activity == NpcActivityKind.TavernSocial), Is.False);
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out _), Is.False);
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.entrance"), out _), Is.False);
        }

        [Test]
        public void DisabledTavernStillSatisfiesTwentyFourHourBaseCoverage()
        {
            var declaration = CreateDeclaration(tavernEnabled: false);
            Assert.That(NpcNeedsUtilityDefinition.TryCreate(declaration, out _, out var errors), Is.True,
                string.Join(" | ", errors));
        }

        [Test]
        public void DisabledWorkWithLeaveRestIsRejected()
        {
            var declaration = CreateDeclaration(workEnabled: false);
            Assert.That(NpcNeedsUtilityDefinition.TryCreate(declaration, out _, out var errors), Is.False);
            Assert.That(errors, Has.Some.Contains("LeaveRest requires its owning Work activity to be enabled."));
        }

        [Test]
        public void DisabledBaseActivityLeavingHourWithoutCandidateIsRejected()
        {
            var declaration = CreateDeclaration(homeEnabled: false, tavernEnabled: false);
            Assert.That(NpcNeedsUtilityDefinition.TryCreate(declaration, out _, out var errors), Is.False);
            Assert.That(errors, Has.Some.Contains("has no base activity candidate"));
        }

        [Test]
        public void FiveNpcTavernContentionProducesStableInvariants()
        {
            var sharedOccupancy = new AnchorOccupancy();
            var owenDeclaration = CreateDeclaration(
                workAnchorId: "anchor.tavern.keeper_post",
                homeAnchorId: "anchor.tavern.keeper_door",
                workStartHour: 16,
                workEndHour: 2,
                workEndMinute: 30,
                homeEndHour: 16,
                tavernEnabled: false);
            var owen = new NpcActivityStateMachine(
                NpcId.Create("npc.test.owen"),
                CreateDefinition(owenDeclaration),
                sharedOccupancy);
            Assert.That(owen.TryInitialize(16d * SecondsPerHour, _decisions), Is.True);
            ProcessArrivals(owen, _decisions);

            const int clientCount = 4;
            var clients = new NpcActivityStateMachine[clientCount];
            for (var index = 0; index < clientCount; index++)
            {
                var declaration = CreateDeclaration(
                    workAnchorId: "anchor.test.work_" + index,
                    homeAnchorId: "anchor.test.home_" + index,
                    tavernApproachAnchorId: "anchor.tavern.entrance");
                clients[index] = new NpcActivityStateMachine(
                    NpcId.Create("npc.test.client_" + index),
                    CreateDefinition(declaration),
                    sharedOccupancy);
                Assert.That(clients[index].TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
                Assert.That(clients[index].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
                ReachFinalTavernLeg(clients[index], _decisions);
            }

            Assert.That(sharedOccupancy.TryGetOwner(AnchorId.Create("anchor.tavern.keeper_post"), out var keeperOwner), Is.True);
            Assert.That(keeperOwner.Value, Is.EqualTo("npc.test.owen"));
            Assert.That(sharedOccupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out _), Is.False);

            clients[0].NotifyArrived(AnchorId.Create("anchor.tavern.seating_01"), _decisions);
            clients[1].TryRefreshDynamicTarget(_decisions);
            clients[2].TryRefreshDynamicTarget(_decisions);
            clients[3].TryRefreshDynamicTarget(_decisions);
            Assert.That(clients[1].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_02"));

            clients[1].NotifyCommandSubmitted();
            clients[1].NotifyArrived(AnchorId.Create("anchor.tavern.seating_02"), _decisions);
            clients[2].TryRefreshDynamicTarget(_decisions);
            clients[3].TryRefreshDynamicTarget(_decisions);
            Assert.That(clients[2].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(clients[3].CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));

            foreach (var client in new[] { clients[2], clients[3] })
            {
                client.NotifyCommandSubmitted();
                Assert.That(client.NotifyArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            }

            Assert.That(clients.All(client => client.CurrentActivity == NpcActivityKind.TavernSocial), Is.True,
                "All four guests remain in the tavern activity; no guest is forced to HomeRest.");
            Assert.That(clients.All(client => client.Phase == NpcActivityPhase.Doing), Is.True);
            Assert.That(sharedOccupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var seatOneOwner), Is.True);
            Assert.That(sharedOccupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_02"), out var seatTwoOwner), Is.True);
            Assert.That(seatOneOwner, Is.Not.EqualTo(seatTwoOwner), "Each seat has a unique owner.");
            Assert.That(sharedOccupancy.TryGetOwner(AnchorId.Create("anchor.tavern.entrance"), out _), Is.False,
                "The shared entrance is not an exclusive occupancy slot.");
            Assert.That(clients.Count(client => client.CurrentTarget.Value.Value == "anchor.tavern.entrance"), Is.EqualTo(2));
            Assert.That(sharedOccupancy.Count, Is.EqualTo(3),
                "Only Owen's work anchor and the two seats are exclusive owners.");
        }

        [Test]
        public void FullSeatingFallsBackAllGuestsToSharedEntranceWithoutQueue()
        {
            const int clientCount = 4;
            var sharedOccupancy = new AnchorOccupancy();
            var syntheticOwner = NpcId.Create("npc.test.external");
            Assert.That(sharedOccupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_01"), syntheticOwner), Is.True);
            Assert.That(sharedOccupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_02"), syntheticOwner), Is.True);

            for (var index = 0; index < clientCount; index++)
            {
                var declaration = CreateDeclaration(
                    homeAnchorId: "anchor.test.home_" + index,
                    tavernApproachAnchorId: "anchor.tavern.entrance");
                var client = new NpcActivityStateMachine(
                    NpcId.Create("npc.test.client_" + index),
                    CreateDefinition(declaration),
                    sharedOccupancy);
                Assert.That(client.TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
                Assert.That(client.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
                Assert.That(client.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
                client.NotifyCommandSubmitted();
                Assert.That(client.NotifyArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
                Assert.That(client.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            }

            Assert.That(sharedOccupancy.Count, Is.EqualTo(2),
                "Shared entrance arrivals do not create extra occupancy owners, queues, or waiting slots.");
        }
    }
}
