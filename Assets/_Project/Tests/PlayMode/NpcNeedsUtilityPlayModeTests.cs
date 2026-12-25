using System;
using System.Collections;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcNeedsUtilityPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator LoadVillageForNeedsUtility()
        {
            yield return ReloadVillageForMeasurement();
        }

        [UnityTest]
        public IEnumerator FormalVillageRunsNeedsUtilityDayLoop()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            var needsText = context.Panel.Find("Needs")?.GetComponent<TMP_Text>();
            var activityText = context.Panel.Find("Activity")?.GetComponent<TMP_Text>();
            Assert.That(driver, Is.Not.Null);
            Assert.That(needsText, Is.Not.Null);
            Assert.That(activityText, Is.Not.Null);
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(driver.CurrentPhase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.field_work"));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived));
            Assert.That(driver.CurrentNeeds.Fatigue, Is.EqualTo(10f).Within(0.1f));
            Assert.That(driver.CurrentNeeds.Social, Is.EqualTo(60f).Within(0.1f));
            Assert.That(needsText.text, Does.Contain("NEEDS | FATIGUE"));
            Assert.That(activityText.text, Does.Contain("CURRENT Work"));

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 70f);
            Assert.That(context.Session.CurrentSnapshot.Hour, Is.EqualTo(17));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial));
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(driver.CurrentApproach.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived &&
                                         context.Runtime.TargetAnchorId.HasValue &&
                                         context.Runtime.TargetAnchorId.Value.Value == "anchor.tavern.seating_01", 60f);
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.tavern.seating_01"));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(driver.CurrentPhase, Is.EqualTo(NpcActivityPhase.Doing));

            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 22, 35f);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.house_entrance"));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 35f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));

            yield return WaitUntil(() => context.Session.CurrentSnapshot.Day >= 2 && context.Session.CurrentSnapshot.Hour >= 8, 110f);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.field_work"));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 35f);
            Assert.That(driver.CurrentPhase, Is.EqualTo(NpcActivityPhase.Doing));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
        }

        [UnityTest]
        public IEnumerator HighFatigueStartingDayReturnsToWorkSameDay()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            var config = UnityEngine.Object.Instantiate(driver.RoutineConfigForTests);
            config.SetInitialFatigueForTests(100f);
            driver.ReplaceConfigForTests(config);
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.LeaveRest));
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.house_entrance"));

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            var leaveStart = context.Session.CurrentSnapshot.TotalGameSeconds;
            yield return WaitUntil(() => driver.CurrentActivity == NpcActivityKind.Work &&
                                         driver.CurrentPhase == NpcActivityPhase.Doing, 70f);
            var elapsedHours = (context.Session.CurrentSnapshot.TotalGameSeconds - leaveStart) / 3600d;
            Assert.That(elapsedHours, Is.LessThanOrEqualTo(4d));
            Assert.That(driver.RoutineError, Is.Null);
        }

        [UnityTest]
        public IEnumerator TavernEntranceApproachCanReachBothSeats()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver, Is.Not.Null);
            driver.enabled = false;

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.entrance")), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 60f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.seating_01")), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 60f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None),
                $"Entrance -> seating_01 failed: {context.Runtime.Failure}.");

            Assert.That(context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.seating_02")), Is.True);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 60f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None),
                $"Entrance -> seating_02 failed: {context.Runtime.Failure}.");

            driver.enabled = true;
        }
        [UnityTest]
        public IEnumerator FullTavernSeatingFallsBackToEntrance()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);
            var occupancy = context.Coordinator.AnchorOccupancy;
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_01"), NpcId.Create("npc.test.left")), Is.True);
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_02"), NpcId.Create("npc.test.right")), Is.True);

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 70f);
            Assert.That(driver.RoutineError, Is.Null, driver.RoutineError);
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.TavernSocial), driver.RoutineError);
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"), driver.RoutineError);
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.PathPending).Or.EqualTo(NpcNavigationState.Moving));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 60f);
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(driver.CurrentPhase, Is.EqualTo(NpcActivityPhase.Doing));
        }

        [UnityTest]
        public IEnumerator PauseFreezesNeedsAndMovementWithoutFailure()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 9, 15f);
            var needsBefore = driver.CurrentNeeds;
            var positionBefore = context.Runtime.CurrentPosition;
            context.Session.SetPaused(true);
            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(driver.CurrentNeeds, Is.EqualTo(needsBefore));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, positionBefore), Is.LessThan(0.0001f));
            context.Session.SetPaused(false);
        }

        [UnityTest]
        public IEnumerator ExternalDebugOverrideIsDetectedAndRecoversAtNextDecisionPoint()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            var revisionBefore = context.Runtime.Revision;
            context.DebugView.SelectAnchor(AnchorId.Create("anchor.tavern.entrance"));
            context.Runtime.TryMoveTo(AnchorId.Create("anchor.tavern.entrance"));
            Assert.That(context.Runtime.Revision, Is.GreaterThan(revisionBefore));
            yield return null;
            yield return null;
            Assert.That(driver.CurrentPhase, Is.EqualTo(NpcActivityPhase.Blocked));
            Assert.That(driver.ActivityError, Is.EqualTo(NpcActivityError.ExternalDebugOverride));

            driver.HandleHourChangedForTests(new GameHourChanged(WorldTimeSnapshot.FromBoundaryMinute(
                DayMinute(1, 9), false, WorldTimeScale.One)));
            Assert.That(driver.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(driver.CurrentTarget.Value.Value, Is.EqualTo("anchor.farm.field_work"));
            Assert.That(driver.CurrentPhase, Is.EqualTo(NpcActivityPhase.GoTo).Or.EqualTo(NpcActivityPhase.Doing));
        }

        [UnityTest]
        public IEnumerator LongFrameAtNeedsUtilityMovementFailsSafely()
        {
            var context = InspectVillage();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 70f);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            var positionBefore = context.Runtime.CurrentPosition;
            Assert.That(context.Coordinator.ApplySimulationFrameForTests(
                context.Coordinator.LastConsumedSimulationFrameIndex + 1, 5.01d, 0.5d, false), Is.True);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Failed));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.SimulationDeltaExceeded));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, positionBefore), Is.LessThan(0.0001f));

            var revisionAfterLongFrame = context.Runtime.Revision;
            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(context.Runtime.Revision, Is.EqualTo(revisionAfterLongFrame));
        }

        private static long DayMinute(int day, int hour)
        {
            return (day - 1) * 1440L + hour * 60L;
        }
    }
}






