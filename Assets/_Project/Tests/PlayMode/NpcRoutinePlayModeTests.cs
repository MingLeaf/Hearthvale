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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcRoutinePlayModeTests
    {
        [UnitySetUp]
        public IEnumerator LoadVillageForRoutine()
        {
            yield return ReloadVillageForMeasurement();
        }

        [UnityTest]
        public IEnumerator FormalVillageRunsRoutineToHouseEntranceAndNextDayWork()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            var routineText = context.Panel.Find("Routine")?.GetComponent<TMP_Text>();
            Assert.That(driver, Is.Not.Null);
            Assert.That(routineText, Is.Not.Null);
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);
            Assert.That(driver.CurrentIntent.HasValue, Is.True);
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.StayAtAnchor));
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived));
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.field_work"));
            Assert.That(routineText.text, Does.Contain("ROUTINE | PERIOD 08:00 | StayAtAnchor"));

            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 70f);
            Assert.That(context.Session.CurrentSnapshot.Hour, Is.EqualTo(17), $"Hour={context.Session.CurrentSnapshot.Hour}");
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.MoveToAnchor));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 20f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.house_entrance"));
            var house = context.Root.Find("Landmarks/Farm/Anchors/FarmHouseEntrance");
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, house.position), Is.LessThan(0.25f));
            Assert.That(context.AnimationDriver.CurrentSpeed, Is.EqualTo(0f));
            Assert.That(routineText.text, Does.Contain("PERIOD 17:00 | MoveToAnchor"));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));

            yield return WaitUntil(() => context.Session.CurrentSnapshot.Day >= 2 && context.Session.CurrentSnapshot.Hour >= 8, 110f);
            Assert.That(context.Session.CurrentSnapshot.Day, Is.EqualTo(2));
            Assert.That(context.Session.CurrentSnapshot.Hour, Is.EqualTo(8));
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 30f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.field_work"));
            var work = context.Root.Find("Landmarks/Farm/Anchors/FarmFieldWork");
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, work.position), Is.LessThan(0.25f));
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.StayAtAnchor));
        }

        [UnityTest]
        public IEnumerator ContextRecoverySubmitsCurrentIntentOnceAndArrives()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver, Is.Not.Null);
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);

            context.Loader.enabled = false;
            driver.HandleHourChangedForTests(new GameHourChanged(WorldTimeSnapshot.FromBoundaryMinute(
                DayMinute(1, 17), false, WorldTimeScale.Ten)));
            Assert.That(driver.RoutineError, Is.Not.Null);
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.MoveToAnchor));

            context.Loader.enabled = true;
            yield return null;
            yield return WaitUntil(() => context.Runtime.State != NpcNavigationState.Idle, 5f);
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.house_entrance"));
            var revision = context.Runtime.Revision;
            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }

            Assert.That(context.Runtime.Revision, Is.EqualTo(revision));
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 20f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
        }

        [UnityTest]
        public IEnumerator RoutineLifecycleRebindsWithoutDuplicateCommand()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);
            var position = context.Runtime.CurrentPosition;
            var revision = context.Runtime.Revision;

            driver.enabled = false;
            yield return null;
            Assert.That(driver.IsBound, Is.False);
            driver.enabled = true;
            yield return WaitUntil(() => driver.IsBound, 5f);
            yield return null;
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.StayAtAnchor));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, position), Is.LessThan(0.001f));
            Assert.That(context.Runtime.Revision, Is.EqualTo(revision + 1));

            yield return UnloadVillageIfLoaded();
            yield return ReloadVillageForMeasurement();
            var reloaded = InspectVillage();
            var reloadedDriver = reloaded.Agent.GetComponent<NpcRoutineDriver>();
            yield return WaitUntil(() => reloadedDriver.IsBound, 5f);
            Assert.That(reloadedDriver.IsBound, Is.True, reloadedDriver.RoutineError);
            Assert.That(reloadedDriver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.StayAtAnchor));
            Assert.That(reloaded.Runtime.State, Is.EqualTo(NpcNavigationState.Arrived));
        }

        [UnityTest]
        public IEnumerator RoutineHourCallbackExceptionIsContained()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);
            driver.ThrowInHourCallbackForTests = true;
            driver.HandleHourChangedForTests(new GameHourChanged(WorldTimeSnapshot.FromBoundaryMinute(
                DayMinute(1, 17), false, WorldTimeScale.Ten)));
            Assert.That(driver.RoutineError, Does.Contain("NPC routine hour callback failed"));
            driver.ThrowInHourCallbackForTests = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseAndScalePreserveRoutineWithoutInstantRetry()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 70f);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            var before = context.Runtime.CurrentPosition;
            context.Session.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(context.Session.IsPaused, Is.True);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Moving));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, before), Is.LessThan(0.001f));
            context.Session.SetPaused(false);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Arrived, 20f);
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.None));
        }

        [UnityTest]
        public IEnumerator SupplementalContextFailureIsConsumedAndDoesNotRepeat()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver.IsBound, Is.True, driver.RoutineError);

            context.Loader.enabled = false;
            driver.HandleHourChangedForTests(new GameHourChanged(WorldTimeSnapshot.FromBoundaryMinute(
                DayMinute(1, 17), false, WorldTimeScale.Ten)));
            yield return null;
            yield return null;
            Assert.That(driver.RoutineError, Does.Contain("unavailable"));
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.MoveToAnchor));
            var revisionAfterSupplementalFailure = context.Runtime.Revision;
            var failureAfterSupplementalFailure = driver.RoutineError;

            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(context.Runtime.Revision, Is.EqualTo(revisionAfterSupplementalFailure),
                "A consumed supplemental context failure must not be submitted again on later frames.");
            Assert.That(driver.RoutineError, Is.EqualTo(failureAfterSupplementalFailure));

            context.Loader.enabled = true;
            driver.ForceNextSubmitContextFailureForTests = true;
            yield return null;
            yield return null;
            yield return null;
            Assert.That(context.Runtime.TargetAnchorId.HasValue, Is.False,
                "Restoring context after a consumed supplemental failure must not submit the home intent again.");
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.MoveToAnchor));
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.MoveToAnchor));
            driver.HandleHourChangedForTests(new GameHourChanged(WorldTimeSnapshot.FromBoundaryMinute(
                DayMinute(2, 8), false, WorldTimeScale.Ten)));
            Assert.That(context.Runtime.Revision, Is.GreaterThan(revisionAfterSupplementalFailure),
                "The next intent boundary must submit the new work intent.");
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.field_work"));
        }

        [UnityTest]
        public IEnumerator LongFrameAtRoutineMovementFailsSafelyAndWaitsForNextIntentBoundary()
        {
            var context = InspectVillage();
            var driver = context.Agent.GetComponent<NpcRoutineDriver>();
            context.Session.SetTimeScale(WorldTimeScale.Ten);
            yield return WaitUntil(() => context.Session.CurrentSnapshot.Hour >= 17, 70f);
            yield return WaitUntil(() => context.Runtime.State == NpcNavigationState.Moving, 10f);
            var positionBeforeLongFrame = context.Runtime.CurrentPosition;
            var revisionBeforeLongFrame = context.Runtime.Revision;

            Assert.That(context.Coordinator.ApplySimulationFrameForTests(
                context.Coordinator.LastConsumedSimulationFrameIndex + 1, 5.01d, 0.5d, false), Is.True);
            Assert.That(context.Runtime.State, Is.EqualTo(NpcNavigationState.Failed));
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.SimulationDeltaExceeded));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, positionBeforeLongFrame), Is.LessThan(0.0001f));
            var revisionAfterLongFrame = context.Runtime.Revision;

            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(context.Runtime.Revision, Is.EqualTo(revisionAfterLongFrame),
                "The routine driver must not instantly retry a SimulationDeltaExceeded failure.");
            Assert.That(context.Runtime.Failure, Is.EqualTo(NpcNavigationFailure.SimulationDeltaExceeded));
            Assert.That(driver.CurrentIntent.Value.Kind, Is.EqualTo(NpcRoutineIntentKind.MoveToAnchor));

            driver.HandleHourChangedForTests(new GameHourChanged(WorldTimeSnapshot.FromBoundaryMinute(
                DayMinute(2, 8), false, WorldTimeScale.Ten)));
            Assert.That(context.Runtime.Revision, Is.GreaterThan(revisionBeforeLongFrame),
                "The next intent boundary must submit the work intent after the long-frame failure.");
            Assert.That(context.Runtime.TargetAnchorId.Value.Value, Is.EqualTo("anchor.farm.field_work"));
        }
        private static long DayMinute(int day, int hour)
        {
            return (day - 1) * 1440L + hour * 60L;
        }
    }
}




