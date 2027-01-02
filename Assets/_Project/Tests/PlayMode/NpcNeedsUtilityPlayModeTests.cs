using System;
using System.Linq;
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
            DisableAllRoutineDriversExceptMira();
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
            DisableAllRoutineDriversExceptMira();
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
            DisableAllRoutineDriversExceptMira(); DisableNewAgentCharacterControllers();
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
            DisableAllRoutineDriversExceptMira(); DisableNewAgentCharacterControllers();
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
            DisableAllRoutineDriversExceptMira(); DisableNewAgentCharacterControllers();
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
            DisableAllRoutineDriversExceptMira(); DisableNewAgentCharacterControllers();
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
            DisableAllRoutineDriversExceptMira(); DisableNewAgentCharacterControllers();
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

        [UnityTest]
        public IEnumerator BranCompletesWorkTavernFallbackAndHomeCycle()
        {
            EnableOnlyRoutineDriver("BlacksmithBran");
            DisableAgentCharacterControllersExcept("BlacksmithBran");
            var context = InspectVillage();
            var bran = context.Coordinator.Agents.FirstOrDefault(a => a != null && a.name == "BlacksmithBran");
            Assert.That(bran, Is.Not.Null);
            var branRuntime = bran.NavigationRuntime;
            var branDriver = bran.GetComponent<NpcRoutineDriver>();
            Assert.That(branDriver.IsBound, Is.True, branDriver.RoutineError);
            Assert.That(branDriver.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(branDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.smithy.anvil_work"));

            // Seats are exclusive and claimed on arrival. With both occupied, Bran must still
            // enter the shared tavern hall area rather than being redirected to HomeRest.
            var occupancy = context.Coordinator.AnchorOccupancy;
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_01"), NpcId.Create("npc.test.seat1")), Is.True);
            Assert.That(occupancy.TryAcquire(AnchorId.Create("anchor.tavern.seating_02"), NpcId.Create("npc.test.seat2")), Is.True);

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 90f);
            yield return WaitUntil(() => branDriver.CurrentActivity == NpcActivityKind.TavernSocial &&
                                         branDriver.CurrentPhase == NpcActivityPhase.Doing, 60f);
            Assert.That(branDriver.RoutineError, Is.Null, branDriver.RoutineError);
            Assert.That(branDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(branRuntime.State, Is.EqualTo(NpcNavigationState.Arrived));
            Assert.That(branRuntime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.tavern.entrance"));
            Assert.That(occupancy.TryGetOwner(AnchorId.Create("anchor.tavern.entrance"), out _), Is.False,
                "Shared entrance must not gain an exclusive owner.");

            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 22, 60f);
            yield return WaitUntil(() => branDriver.CurrentActivity == NpcActivityKind.HomeRest &&
                                         branDriver.CurrentPhase == NpcActivityPhase.Doing, 60f);
            Assert.That(branDriver.RoutineError, Is.Null, branDriver.RoutineError);
            Assert.That(branDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.residence.east_a.entrance"));
            Assert.That(branRuntime.State, Is.EqualTo(NpcNavigationState.Arrived));

            yield return WaitUntil(() => context.Session.CurrentSnapshot.Day >= 2 &&
                                         context.Session.CurrentSnapshot.Hour >= 8, 110f);
            yield return WaitUntil(() => branDriver.CurrentActivity == NpcActivityKind.Work &&
                                         branDriver.CurrentPhase == NpcActivityPhase.Doing, 60f);
            Assert.That(branDriver.RoutineError, Is.Null, branDriver.RoutineError);
            Assert.That(branDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.smithy.anvil_work"));
            Assert.That(branRuntime.State, Is.EqualTo(NpcNavigationState.Arrived));
        }

        [UnityTest]
        public IEnumerator OwenWorksSixteenToTwoThirtyAndRestsOtherwise()
        {
            EnableOnlyRoutineDriver("TavernKeeperOwen");
            DisableAgentCharacterControllersExcept("TavernKeeperOwen");
            var context = InspectVillage();
            var owen = context.Coordinator.Agents.FirstOrDefault(a => a != null && a.name == "TavernKeeperOwen");
            Assert.That(owen, Is.Not.Null);
            var opportunities = new System.Collections.Generic.List<string>();
            context.Coordinator.SlackChecked += (id, k, hit, talk) =>
            {
                if (id == owen.NpcId.Value) opportunities.Add(k + (hit ? (talk ? "T" : "R") : ""));
            };
            var owenRuntime = owen.NavigationRuntime;
            var owenDriver = owen.GetComponent<NpcRoutineDriver>();
            Assert.That(owenDriver.IsBound, Is.True, owenDriver.RoutineError);
            Assert.That(owenDriver.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(owenDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.keeper_door"));

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 16, 90f);
            yield return WaitUntil(() => owenDriver.CurrentActivity == NpcActivityKind.Work &&
                                         owenDriver.CurrentPhase == NpcActivityPhase.Doing, 60f);
            Assert.That(owenDriver.RoutineError, Is.Null, owenDriver.RoutineError);
            Assert.That(owenDriver.CurrentActivity, Is.EqualTo(NpcActivityKind.Work));
            Assert.That(owenDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.keeper_post"));
            Assert.That(owenRuntime.State, Is.EqualTo(NpcNavigationState.Arrived));

            yield return WaitUntil(() => context.Session.CurrentSnapshot.Day >= 2 &&
                                         (context.Session.CurrentSnapshot.Hour > 2 ||
                                          (context.Session.CurrentSnapshot.Hour == 2 &&
                                           context.Session.CurrentSnapshot.Minute >= 30)), 140f);
            yield return WaitUntil(() => owenDriver.CurrentActivity == NpcActivityKind.HomeRest &&
                                         owenDriver.CurrentPhase == NpcActivityPhase.Doing, 60f);
            Assert.That(owenDriver.RoutineError, Is.Null, owenDriver.RoutineError);
            Assert.That(owenDriver.CurrentActivity, Is.EqualTo(NpcActivityKind.HomeRest));
            Assert.That(owenDriver.CurrentTarget.Value.Value, Is.EqualTo("anchor.tavern.keeper_door"));
            Assert.That(owenRuntime.State, Is.EqualTo(NpcNavigationState.Arrived));
            Debug.Log("W19 Owen=" + string.Join(",", opportunities));
            Assert.That(opportunities.Count, Is.GreaterThan(0));
            Assert.That(owenDriver.Slacking || owenDriver.IsConversationHeld, Is.False);
        }

        [UnityTest]
        public IEnumerator FiveNpcTavernContentionInvariantsHold()
        {
            var context = InspectVillage();
            // Keep the original work-post departure geometry for the occupied-route detour.
            // DefaultVillageFullDayCountsBothEntrances exercises unrestricted slack journeys.
            context.Coordinator.SlackSampleForTests = (domain, id, k) => .99;
            var occupancy = context.Coordinator.AnchorOccupancy;
            var clients = context.Coordinator.Agents.Where(a => a != null && a.name != "TavernKeeperOwen").ToArray();
            Assert.That(clients.Length, Is.EqualTo(4));
            var clientDrivers = clients.Select(client => client.GetComponent<NpcRoutineDriver>()).ToArray();
            Assert.That(clientDrivers.All(driver => driver != null && driver.IsBound), Is.True);

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour == 16 &&
                                         context.Session.CurrentSnapshot.Minute >= 55, 90f);
            Assert.That(clientDrivers.All(driver => driver.CurrentActivity == NpcActivityKind.Work &&
                                                    driver.AtRoutineTarget && !driver.Slacking), Is.True);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17 &&
                                         clientDrivers.All(driver =>
                                             driver.CurrentActivity == NpcActivityKind.TavernSocial &&
                                             driver.CurrentPhase == NpcActivityPhase.Doing), 150f);

            Assert.That(clientDrivers.All(driver => driver.RoutineError == null), Is.True,
                string.Join(" | ", clientDrivers.Select(driver => driver.RoutineError)));
            Assert.That(clientDrivers.All(driver => driver.CurrentActivity == NpcActivityKind.TavernSocial), Is.True);
            Assert.That(clientDrivers.All(driver => driver.CurrentPhase == NpcActivityPhase.Doing), Is.True,
                string.Join(" | ", clientDrivers.Select(driver =>
                    $"{driver.name}:{driver.CurrentPhase}:{driver.CurrentTarget}:{driver.RoutineError}")));

            var seatOne = AnchorId.Create("anchor.tavern.seating_01");
            var seatTwo = AnchorId.Create("anchor.tavern.seating_02");
            var entrance = AnchorId.Create("anchor.tavern.entrance");
            Assert.That(occupancy.TryGetOwner(seatOne, out var seatOneOwner), Is.True);
            Assert.That(occupancy.TryGetOwner(seatTwo, out var seatTwoOwner), Is.True);
            Assert.That(seatOneOwner, Is.Not.EqualTo(seatTwoOwner), "The two seats require distinct owners.");
            Assert.That(clients.Any(client => client.TryResolveDefinition(out var definition, out _) &&
                                              definition.Id == seatOneOwner), Is.True);
            Assert.That(clients.Any(client => client.TryResolveDefinition(out var definition, out _) &&
                                              definition.Id == seatTwoOwner), Is.True);
            Assert.That(occupancy.TryGetOwner(entrance, out _), Is.False,
                "The tavern entrance/hall is shared and has no exclusive owner.");

            var seatTargets = clientDrivers.Count(driver =>
                driver.CurrentTarget.HasValue && (driver.CurrentTarget.Value == seatOne || driver.CurrentTarget.Value == seatTwo));
            var entranceTargets = clientDrivers.Count(driver =>
                driver.CurrentTarget.HasValue && driver.CurrentTarget.Value == entrance);
            Assert.That(seatTargets, Is.EqualTo(2), "Exactly two guests occupy the two exclusive seats.");
            Assert.That(entranceTargets, Is.EqualTo(2), "The remaining two guests stand in the shared entrance area.");
            Assert.That(clientDrivers.Any(driver => driver.CurrentActivity == NpcActivityKind.HomeRest), Is.False,
                "Contention must not force a fourth guest to HomeRest.");
            Assert.That(clients.Any(client => client.NavigationRuntime.NpcDetoursRemaining <
                                              NpcSimulationPolicy.MaxNpcDetoursPerCommand), Is.True,
                "The real 5-NPC run must exercise bounded NPC detours around the occupied tavern route.");
            Assert.That(clients.All(client => client.NavigationRuntime.NpcDetoursRemaining >= 0), Is.True,
                "NPC detour attempts must never become negative.");

            var submittedRevisions = clientDrivers.Select(driver => driver.SubmittedRevision).ToArray();
            var runtimeRevisions = clients.Select(client => client.NavigationRuntime.Revision).ToArray();
            var stableTargets = clientDrivers.Select(driver => driver.CurrentTarget).ToArray();
            var nextHourBoundary = (Math.Floor(context.Session.CurrentSnapshot.TotalGameSeconds / WorldTimeConstants.SecondsPerHour) + 1d) *
                                   WorldTimeConstants.SecondsPerHour;
            yield return WaitUntil(() => context.Session.CurrentSnapshot.TotalGameSeconds >= nextHourBoundary, 30f);
            yield return null;
            yield return null;
            for (var index = 0; index < clients.Length; index++)
            {
                Assert.That(clientDrivers[index].CurrentTarget, Is.EqualTo(stableTargets[index]),
                    "An unchanged hour boundary must not retarget a settled tavern guest.");
                Assert.That(clientDrivers[index].SubmittedRevision, Is.EqualTo(submittedRevisions[index]),
                    "An unchanged hour boundary must not resubmit navigation for a settled tavern guest.");
                Assert.That(clients[index].NavigationRuntime.Revision, Is.EqualTo(runtimeRevisions[index]),
                    "No extra navigation command may occur at the stable hour boundary.");
            }
        }

    }
}






