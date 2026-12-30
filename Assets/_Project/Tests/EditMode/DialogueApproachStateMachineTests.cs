using System;
using System.Collections.Generic;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Tests.EditMode
{
    public sealed class DialogueApproachStateMachineTests
    {
        private static readonly Vector3 Origin = new Vector3(0f, 0f, 0f);
        private static readonly Vector3 FarNpc = new Vector3(10f, 0f, 0f);
        private static readonly Vector3[] SimpleCorners = { new Vector3(3f, 0f, 0f), new Vector3(8f, 0f, 0f) };

        private static DialogueApproachSettings Settings(float timeout = 30f, int maxReplans = 1)
        {
            return new DialogueApproachSettings
            {
                TargetSpeedMetersPerSecond = PlayerMovementConfig.DefaultSprintSpeed,
                TalkDistanceMeters = 2.5f,
                CornerSwitchToleranceMeters = 0.15f,
                TimeoutSimulationSeconds = timeout,
                StuckWindowSimulationSeconds = 1f,
                StuckProgressRatioThreshold = 0.1f,
                MaxReplans = maxReplans,
                DockingRingRadiusMeters = 1.75f,
                DockingCandidateCount = 8
            };
        }

        [Test]
        public void TargetSpeedMatchesSprintSpeedConfigConstant()
        {
            var config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            try
            {
                Assert.That(config.SprintSpeed, Is.EqualTo(4.8f).Within(0.0001f));
                Assert.That(PlayerMovementConfig.DefaultSprintSpeed, Is.EqualTo(config.SprintSpeed));
                var machine = new DialogueApproachStateMachine(Settings());
                Assert.That(machine.TargetSpeedMetersPerSecond, Is.EqualTo(config.SprintSpeed));
                Assert.That(machine.TargetSpeedMetersPerSecond, Is.EqualTo(4.8f).Within(0.0001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void StartsIdleAndBeginsApproaching()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Idle));
            Assert.That(machine.IsActive, Is.False);
            Assert.That(machine.Begin(SimpleCorners), Is.True);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
            Assert.That(machine.IsActive, Is.True);
            Assert.That(machine.Corners.Count, Is.EqualTo(2));
            Assert.That(machine.CornerIndex, Is.EqualTo(0));
            Assert.That(machine.IsArmed, Is.False);
        }

        [Test]
        public void TickWithinTalkDistanceArrivesImmediately()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            var npc = new Vector3(0f, 0f, 0f);
            var player = new Vector3(2.49f, 0f, 0f);
            var tick = machine.Tick(0.1f, player, npc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Arrived));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Arrived));
            Assert.That(machine.IsTerminal, Is.True);
            Assert.That(tick.DesiredVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void HeightDifferenceIsIgnoredForArrival()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            var npc = new Vector3(0f, 5f, 0f);
            var player = new Vector3(2.0f, -3f, 0f);
            var tick = machine.Tick(0.1f, player, npc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Arrived));
        }

        [Test]
        public void MovesTowardCurrentCornerAtSprintSpeed()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            var tick = machine.Tick(0.1f, Origin, FarNpc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Moving));
            Assert.That(tick.CornerIndex, Is.EqualTo(0));
            Assert.That(tick.DesiredVelocity.magnitude, Is.EqualTo(4.8f).Within(0.0001f));
            Assert.That(tick.DesiredVelocity.normalized, Is.EqualTo(Vector3.right));
        }

        [Test]
        public void PausedDeltaFreezesTimeAndProgress()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            machine.Tick(0.5f, Origin, FarNpc);
            var accumulated = machine.AccumulatedSimulationSeconds;
            var paused = machine.Tick(0f, Origin, FarNpc);
            Assert.That(paused.Kind, Is.EqualTo(DialogueApproachTickKind.Paused));
            Assert.That(paused.DesiredVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(machine.AccumulatedSimulationSeconds, Is.EqualTo(accumulated));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
        }

        [Test]
        public void TimeoutCountsSimulationSecondsAndScalesWithDelta()
        {
            // NPC far away and a single long corner; the player advances 0.6 m per simulated
            // second (> the 0.48 m/s stall threshold) and cannot reach talk distance within 30 s.
            // NPC far away and a single long corner; the player advances 0.6 m per simulated
            // second (> the 0.48 m/s stall threshold) and cannot reach talk distance within 30 s.
            // A very long stuck window keeps the stall detector out of this timeout-only test.
            var timeoutSettings = Settings(timeout: 30f);
            timeoutSettings.StuckWindowSimulationSeconds = 1000f;
            var farNpc = new Vector3(200f, 0f, 0f);
            var oneX = new DialogueApproachStateMachine(timeoutSettings);
            oneX.Begin(new[] { new Vector3(100f, 0f, 0f) });
            for (var i = 0; i < 29; i++)
            {
                var tick = oneX.Tick(1f, new Vector3(0.6f * i, 0f, 0f), farNpc);
                Assert.That(tick.Kind, Is.Not.EqualTo(DialogueApproachTickKind.Failed), "i=" + i);
            }

            var last = oneX.Tick(1f, new Vector3(0.6f * 29, 0f, 0f), farNpc);
            Assert.That(last.Kind, Is.EqualTo(DialogueApproachTickKind.Failed));
            Assert.That(oneX.State, Is.EqualTo(DialogueApproachState.Failed));
            Assert.That(oneX.FailureReason, Is.EqualTo(DialogueApproachFailureReason.Timeout));

            var fourX = new DialogueApproachStateMachine(timeoutSettings);
            fourX.Begin(new[] { new Vector3(100f, 0f, 0f) });
            for (var i = 0; i < 8; i++)
            {
                fourX.Tick(4f, new Vector3(2.4f * i, 0f, 0f), farNpc);
            }

            Assert.That(fourX.State, Is.EqualTo(DialogueApproachState.Failed));
            Assert.That(fourX.AccumulatedSimulationSeconds, Is.GreaterThanOrEqualTo(30f));
        }

        [Test]
        public void StallWindowWithInsufficientProgressFailsBlocked()
        {
            var machine = new DialogueApproachStateMachine(Settings(timeout: 60f));
            machine.Begin(SimpleCorners);
            machine.Tick(0.5f, Origin, FarNpc);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
            var tick = machine.Tick(0.5f, Origin, FarNpc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Failed));
            Assert.That(machine.FailureReason, Is.EqualTo(DialogueApproachFailureReason.Blocked));
        }

        [Test]
        public void SufficientProgressInsideWindowIsNotBlocked()
        {
            var machine = new DialogueApproachStateMachine(Settings(timeout: 60f));
            machine.Begin(SimpleCorners);
            machine.Tick(0.5f, Origin, FarNpc);
            // move 1.2 m closer to the first corner within the window (> 10% of 4.8 * 1s = 0.48m)
            var tick = machine.Tick(0.5f, new Vector3(1.2f, 0f, 0f), FarNpc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Moving));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
        }

        [Test]
        public void CornerAdvancesWhenWithinTolerance()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            var tick = machine.Tick(0.1f, new Vector3(2.9f, 0f, 0f), FarNpc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Moving));
            Assert.That(tick.CornerIndex, Is.EqualTo(1));
        }

        [Test]
        public void ManualInputBeforeArmedDoesNotCancel()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            Assert.That(machine.IsArmed, Is.False);
            Assert.That(machine.ObserveIntent(true, false), Is.False);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
            Assert.That(machine.IsArmed, Is.False);
        }

        [Test]
        public void SuppressedZeroIntentFramesDoNotArm()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            Assert.That(machine.ObserveIntent(false, true), Is.False);
            Assert.That(machine.IsArmed, Is.False, "suppressed zero-intent frame must not arm");
            Assert.That(machine.ObserveIntent(true, true), Is.False);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
            Assert.That(machine.IsArmed, Is.False);
        }

        [Test]
        public void UnsuppressedZeroIntentFrameArmsAndThenManualInputCancels()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            machine.ObserveIntent(false, true);
            machine.ObserveIntent(false, false);
            Assert.That(machine.IsArmed, Is.True);
            Assert.That(machine.ObserveIntent(true, false), Is.True);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Cancelled));
            Assert.That(machine.CancelReason, Is.EqualTo(DialogueApproachCancelReason.ManualInput));
        }

        [Test]
        public void ReachingFinalCornerStillOutOfRangeRequestsSingleReplan()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(new[] { new Vector3(8f, 0f, 0f) });
            // at the single (final) corner; NPC far beyond talk distance -> replan requested
            var tick = machine.Tick(0.1f, new Vector3(8f, 0f, 0f), new Vector3(30f, 0f, 0f));
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.ReplanRequested));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Replanning));
            Assert.That(machine.ReplansUsed, Is.EqualTo(0));

            Assert.That(machine.CompleteReplan(new[] { new Vector3(9f, 0f, 0f) }), Is.True);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Approaching));
            Assert.That(machine.ReplansUsed, Is.EqualTo(1));
            Assert.That(machine.CornerIndex, Is.EqualTo(0));
        }

        [Test]
        public void ReplanSuccessThenArrivalArrives()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(new[] { new Vector3(8f, 0f, 0f) });
            var npc = new Vector3(30f, 0f, 0f);
            var replan = machine.Tick(0.1f, new Vector3(8f, 0f, 0f), npc);
            Assert.That(replan.Kind, Is.EqualTo(DialogueApproachTickKind.ReplanRequested));
            machine.CompleteReplan(new[] { new Vector3(29f, 0f, 0f) });
            var arrival = machine.Tick(0.1f, new Vector3(29f, 0f, 0f), npc);
            Assert.That(arrival.Kind, Is.EqualTo(DialogueApproachTickKind.Arrived));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Arrived));
        }

        [Test]
        public void SecondArrivalStillOutOfRangeFailsTargetMoved()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(SimpleCorners);
            machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(new[] { new Vector3(8f, 0f, 0f) });
            var npc = new Vector3(30f, 0f, 0f);
            machine.Tick(0.1f, new Vector3(8f, 0f, 0f), npc);
            machine.CompleteReplan(new[] { new Vector3(29f, 0f, 0f) });
            // move the NPC further away again so the second arrival is still out of range
            var tick = machine.Tick(0.1f, new Vector3(29f, 0f, 0f), new Vector3(60f, 0f, 0f));
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Failed));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Failed));
            Assert.That(machine.FailureReason, Is.EqualTo(DialogueApproachFailureReason.TargetMoved));
            Assert.That(machine.ReplansUsed, Is.EqualTo(1));
        }

        [Test]
        public void ReplanFailureFailsTerminally()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(new[] { new Vector3(8f, 0f, 0f) });
            machine.Tick(0.1f, new Vector3(8f, 0f, 0f), new Vector3(30f, 0f, 0f));
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Replanning));
            Assert.That(machine.FailReplan(DialogueApproachFailureReason.NoDockingPoint), Is.True);
            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Failed));
            Assert.That(machine.FailureReason, Is.EqualTo(DialogueApproachFailureReason.NoDockingPoint));
        }

        [Test]
        public void TerminalStatesCannotTransitionAgain()
        {
            var cancelled = new DialogueApproachStateMachine(Settings());
            cancelled.Begin(SimpleCorners);
            Assert.That(cancelled.Cancel(DialogueApproachCancelReason.NewRequest), Is.True);
            Assert.That(cancelled.CancelReason, Is.EqualTo(DialogueApproachCancelReason.NewRequest));
            Assert.That(cancelled.Cancel(DialogueApproachCancelReason.ManualInput), Is.False);
            Assert.That(cancelled.Fail(DialogueApproachFailureReason.Timeout), Is.False);
            Assert.That(cancelled.Begin(SimpleCorners), Is.False);
            Assert.That(cancelled.ObserveIntent(true, false), Is.False);
            Assert.That(cancelled.Tick(1f, Origin, FarNpc).Kind, Is.EqualTo(DialogueApproachTickKind.Idle));

            var arrived = new DialogueApproachStateMachine(Settings());
            arrived.Begin(SimpleCorners);
            arrived.Tick(0.1f, Origin, new Vector3(1f, 0f, 0f));
            Assert.That(arrived.State, Is.EqualTo(DialogueApproachState.Arrived));
            Assert.That(arrived.Cancel(DialogueApproachCancelReason.Disposed), Is.False);
            Assert.That(arrived.State, Is.EqualTo(DialogueApproachState.Arrived));
        }

        [Test]
        public void OvershootPastCornerAdvancesWithoutTurningBack()
        {
            var machine = new DialogueApproachStateMachine(Settings());
            machine.Begin(new[] { new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 5f) });
            var npc = new Vector3(5f, 0f, 10f);
            machine.Tick(0.1f, Origin, npc); // establishes start, targets corner 0

            // Player crossed the corner plane along +X (overshoot past the sharp corner).
            var tick = machine.Tick(0.1f, new Vector3(5.3f, 0f, 0.1f), npc);
            Assert.That(tick.Kind, Is.EqualTo(DialogueApproachTickKind.Moving));
            Assert.That(tick.CornerIndex, Is.EqualTo(1), "overshoot advances to the next corner instead of turning back");
            Assert.That(tick.DesiredVelocity.z, Is.GreaterThan(3.0f), "steers forward into the next segment");
            Assert.That(tick.DesiredVelocity.x, Is.LessThan(0.5f), "does not steer back past the corner along +X");
        }

        [Test]
        public void CirclingNearCornerDoesNotAccumulateProgressAndBlocksInWindow()
        {
            // A sharp L; the player circles a fixed radius around the first corner and can never
            // reach the NPC. Net remaining-path progress per window is ~0, so it must fail Blocked
            // well before the long timeout, not spin forever.
            var machine = new DialogueApproachStateMachine(Settings(timeout: 120f));
            machine.Begin(new[] { new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 5f) });
            var npc = new Vector3(5f, 0f, 20f);
            machine.Tick(0.05f, Origin, npc); // establish start

            var radius = 1.6f;
            var step = (2f * Mathf.PI) / 20f; // one full circle per 1.0 simulated second window
            var blocked = false;
            var elapsed = 0f;
            for (var i = 0; i < 400 && !blocked; i++)
            {
                var angle = i * step;
                var position = new Vector3(5f + Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                var tick = machine.Tick(0.05f, position, npc);
                elapsed += 0.05f;
                if (tick.Kind == DialogueApproachTickKind.Failed &&
                    machine.FailureReason == DialogueApproachFailureReason.Blocked)
                {
                    blocked = true;
                }
            }

            Assert.That(blocked, Is.True, "circling must produce a bounded Blocked failure");
            Assert.That(elapsed, Is.LessThan(20f), "Blocked must fire far earlier than the 120s timeout");
        }

        [Test]
        public void SharpPolylineApproachCompletesWithinBoundedSteps()
        {
            // Follow the produced desired velocities along a zig-zag polyline; forward-look steering
            // must round each sharp corner and reach talk distance in a bounded number of steps.
            var machine = new DialogueApproachStateMachine(Settings(timeout: 30f));
            var corners = new[]
            {
                new Vector3(5f, 0f, 0f),
                new Vector3(5f, 0f, 5f),
                new Vector3(10f, 0f, 5f),
                new Vector3(10f, 0f, 10f)
            };
            machine.Begin(corners);
            var npc = new Vector3(10f, 0f, 10f);
            var player = Origin;
            var dt = 0.05f;
            var steps = 0;
            while (!machine.IsTerminal && steps < 4000)
            {
                var tick = machine.Tick(dt, player, npc);
                if (tick.Kind == DialogueApproachTickKind.Moving)
                {
                    player += tick.DesiredVelocity * dt;
                }

                steps++;
            }

            Assert.That(machine.State, Is.EqualTo(DialogueApproachState.Arrived), "sharp polyline should arrive");
            Assert.That(steps * dt, Is.LessThan(30f), "arrival is bounded well inside the timeout");
        }

        [Test]
        public void SettingsValidationRejectsInvalidCombinations()
        {
            Assert.That(DialogueApproachStateMachine.TryValidateSettings(null, out _), Is.False);
            var valid = Settings();
            Assert.That(DialogueApproachStateMachine.TryValidateSettings(valid, out _), Is.True);
            var badRadius = Settings();
            badRadius.DockingRingRadiusMeters = 3f;
            Assert.That(DialogueApproachStateMachine.TryValidateSettings(badRadius, out _), Is.False);
            var badReplans = Settings();
            badReplans.MaxReplans = 2;
            Assert.That(DialogueApproachStateMachine.TryValidateSettings(badReplans, out _), Is.False);
            var badSpeed = Settings();
            badSpeed.TargetSpeedMetersPerSecond = 0f;
            Assert.That(DialogueApproachStateMachine.TryValidateSettings(badSpeed, out _), Is.False);
        }
    }
}
