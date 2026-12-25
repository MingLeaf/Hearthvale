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
        public void TavernSeatingUsesOrderAndFallsBackToEntrance()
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
            Assert.That(fallback.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            fallback.Shutdown();
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.entrance"), other), Is.True);
            var home = AnchorId.Create("anchor.farm.house_entrance");

            var fallbackToHome = new NpcActivityStateMachine(
                mira,
                CreateDefinition(CreateDeclaration()),
                occupancy);
            fallbackToHome.TryInitialize(17d * SecondsPerHour, _decisions);
            Assert.That(fallbackToHome.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(fallbackToHome.CurrentTarget.Value, Is.EqualTo(home));
            Assert.That(occupancy.IsAvailable(home, mira), Is.True);
            fallbackToHome.Shutdown();
        }

        [Test]
        public void TavernSocialApproachProducesTwoLegDecisionAndLocksSeatBeforeFirstLeg()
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
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.seating_01"), out var owner), Is.True);
            Assert.That(owner.Value, Is.EqualTo("npc.test.mira"));
            Assert.That(machine.CurrentApproach.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(machine.CurrentLegTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));

            machine.NotifyCommandSubmitted();
            Assert.That(machine.NotifyApproachArrived(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.GoTo));
            Assert.That(machine.CurrentLegTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));

            machine.NotifyCommandSubmitted();
            machine.NotifyArrived(AnchorId.Create("anchor.tavern.seating_01"));
            Assert.That(machine.Phase, Is.EqualTo(NpcActivityPhase.Doing));
            _decisions.Clear();
        }

        [Test]
        public void TavernSocialApproachFullSeatingIsSingleLegToEntrance()
        {
            _decisions.Clear();
            var machine = CreateMachine(CreateDeclaration(tavernApproachAnchorId: "anchor.tavern.entrance"), out var occupancy);
            var other = NpcId.Create("npc.test.other");
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_01"), other), Is.True);
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_02"), other), Is.True);
            Assert.That(machine.TryInitialize(17d * SecondsPerHour, _decisions), Is.True);
            Assert.That(_decisions.Count, Is.EqualTo(1));
            Assert.That(_decisions[0].Activity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(_decisions[0].TargetAnchorId.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(_decisions[0].ApproachAnchorId.HasValue, Is.False);
            _decisions.Clear();
        }

        [Test]
        public void TavernSocialApproachLegFailureBlocksAndReleasesSeat()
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
            bool duplicateTavernTargets = false)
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
                        8,
                        17,
                        workFatigueRate,
                        -7f,
                        workBaseUtility,
                        workFatigueUtilityWeight,
                        workSocialDeficitUtilityWeight,
                        new[] { "anchor.farm.field_work" },
                        null),
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.TavernSocial,
                        17,
                        22,
                        tavernFatigueRate,
                        20f,
                        tavernBaseUtility,
                        0f,
                        tavernSocialDeficitUtilityWeight,
                        tavernTargets,
                        tavernFallbackAnchorId,
                        tavernApproachAnchorId),
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.HomeRest,
                        17,
                        homeEndHour,
                        homeFatigueRate,
                        0f,
                        homeBaseUtility,
                        homeFatigueUtilityWeight,
                        0f,
                        new[] { "anchor.farm.house_entrance" },
                        null),
                    new NpcActivityOptionDeclaration(
                        NpcActivityKind.LeaveRest,
                        8,
                        17,
                        leaveFatigueRate,
                        0f,
                        leaveBaseUtility,
                        leaveFatigueUtilityWeight,
                        0f,
                        new[] { "anchor.farm.house_entrance" },
                        null)
                });
        }
    }
}













