using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Core.Events;
using Hearthvale.Core.WorldTime;
using Hearthvale.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class WorldTimeRuntimeTests
    {
        private const double DefaultMorningSeconds = 8d * 3600d;

        [Test]
        public void DefaultSnapshotDerivesDayTimeScaleAndPauseState()
        {
            var clock = new WorldClock(DefaultMorningSeconds, 60d);
            var snapshot = clock.CurrentSnapshot;

            Assert.That(snapshot.Day, Is.EqualTo(1));
            Assert.That(snapshot.Hour, Is.EqualTo(8));
            Assert.That(snapshot.Minute, Is.Zero);
            Assert.That(snapshot.Second, Is.Zero);
            Assert.That(snapshot.FractionalSecond, Is.Zero.Within(1e-9));
            Assert.That(snapshot.TotalGameSeconds, Is.EqualTo(28800d));
            Assert.That(snapshot.IsPaused, Is.False);
            Assert.That(snapshot.TimeScale, Is.EqualTo(WorldTimeScale.One));
            Assert.That(snapshot.ScaleMultiplier, Is.EqualTo(1));
        }

        [Test]
        public void DefaultVisualSamplesDefineNightLocalLightingAndInterpolation()
        {
            var config = ScriptableObject.CreateInstance<WorldTimeConfig>();
            try
            {
                config.ResetToDefaults();
                var ambientSky = new[] { 0d, 6d, 8d, 12d, 18d }
                    .Select(hour => config.EvaluateVisualSample(hour * 3600d).AmbientSky)
                    .ToArray();
                Assert.That(ambientSky.Select(color => color.r).Max() - ambientSky.Select(color => color.r).Min(),
                    Is.GreaterThan(0.2f), "The configured background must change materially across the day.");
                Assert.That(ambientSky[0].b, Is.GreaterThan(ambientSky[0].r + 0.08f),
                    "Midnight must retain a deep-blue background.");
                Assert.That(ambientSky[3].r, Is.GreaterThan(ambientSky[3].b),
                    "The configured daylight background must be warm.");

                Assert.That(config.EvaluateVisualSample(0d).LocalLightIntensity, Is.EqualTo(1f).Within(0.0001f));
                Assert.That(config.EvaluateVisualSample(6d * 3600d).LocalLightIntensity, Is.EqualTo(0.2f).Within(0.0001f));
                Assert.That(config.EvaluateVisualSample(8d * 3600d).LocalLightIntensity, Is.Zero.Within(0.0001f));
                Assert.That(config.EvaluateVisualSample(12d * 3600d).LocalLightIntensity, Is.Zero.Within(0.0001f));
                Assert.That(config.EvaluateVisualSample(18d * 3600d).LocalLightIntensity, Is.EqualTo(0.35f).Within(0.0001f));
                Assert.That(config.EvaluateVisualSample(21d * 3600d).LocalLightIntensity,
                    Is.EqualTo(0.675f).Within(0.0001f));

                var midnight = config.EvaluateVisualSample(0d);
                Assert.That(midnight.AmbientSky.maxColorComponent, Is.GreaterThanOrEqualTo(0.18f));
                Assert.That(midnight.AmbientEquator.maxColorComponent, Is.GreaterThanOrEqualTo(0.17f));
                var fixedDirection = config.EvaluateVisualSample(0d).SunEuler;
                foreach (var hour in new[] { 6d, 8d, 12d, 18d })
                {
                    Assert.That(
                        Quaternion.Angle(Quaternion.Euler(fixedDirection),
                            Quaternion.Euler(config.EvaluateVisualSample(hour * 3600d).SunEuler)),
                        Is.LessThan(0.01f),
                        "All configured visual samples must share one fixed main-light direction.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [TestCase(-0.01f)]
        [TestCase(1.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidLocalLightIntensityIsRejected(float invalidValue)
        {
            var config = ScriptableObject.CreateInstance<WorldTimeConfig>();
            try
            {
                config.ResetToDefaults();
                var serializedConfig = new SerializedObject(config);
                var samples = serializedConfig.FindProperty("visualSamples");
                Assert.That(samples, Is.Not.Null);
                var localLightIntensity = samples.GetArrayElementAtIndex(0)
                    .FindPropertyRelative("localLightIntensity");
                Assert.That(localLightIntensity, Is.Not.Null);
                localLightIntensity.floatValue = invalidValue;
                serializedConfig.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(config.TryValidate(out var fieldName, out var message), Is.False);
                Assert.That(fieldName, Is.EqualTo("visualSamples"));
                Assert.That(message, Does.Contain("local light intensity"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ExactMinuteBoundaryAndIncrementsBeforeAndAfterAreDeterministic()
        {
            var clock = new WorldClock(59d, 1d);
            Assert.That(clock.Advance(0.999d).Boundaries, Is.Empty, "Boundary published before accumulated time reached it.");
            Assert.That(clock.CurrentSnapshot.TotalWholeMinutes, Is.Zero);

            var exact = clock.Advance(0.001d);
            Assert.That(exact.Boundaries.Count, Is.EqualTo(1));
            Assert.That(exact.Boundaries[0].Kind, Is.EqualTo(TimeBoundaryKind.Minute));
            Assert.That(exact.Boundaries[0].Snapshot.TotalGameSeconds, Is.EqualTo(60d).Within(1e-9));

            var justBefore = new WorldClock(119.999998d, 1d);
            Assert.That(justBefore.Advance(0.000001d).Boundaries, Is.Empty,
                "A boundary was published before total time reached it.");
            Assert.That(justBefore.Advance(0.000001d).Boundaries.Select(item => item.Kind),
                Is.EqualTo(new[] { TimeBoundaryKind.Minute }),
                "A crossed minute boundary was published more than once.");
            Assert.That(justBefore.Advance(0.000001d).Boundaries, Is.Empty,
                "A boundary was published twice.");
        }

        [Test]
        public void MidnightAdvancePublishesFourMinutesOneHourAndOneDayInOrder()
        {
            var clock = new WorldClock(23d * 3600d + 58d * 60d, 1d);
            var result = clock.Advance(4d * 60d);

            Assert.That(result.Boundaries.Count(item => item.Kind == TimeBoundaryKind.Minute), Is.EqualTo(4));
            Assert.That(result.Boundaries.Count(item => item.Kind == TimeBoundaryKind.Hour), Is.EqualTo(1));
            Assert.That(result.Boundaries.Count(item => item.Kind == TimeBoundaryKind.Day), Is.EqualTo(1));
            Assert.That(result.Boundaries.Select(item => item.Kind), Is.EqualTo(new[]
            {
                TimeBoundaryKind.Minute,
                TimeBoundaryKind.Minute,
                TimeBoundaryKind.Hour,
                TimeBoundaryKind.Day,
                TimeBoundaryKind.Minute,
                TimeBoundaryKind.Minute
            }));

            var sharedMidnight = result.Boundaries
                .Where(item => item.Snapshot.Day == 2 && item.Snapshot.Hour == 0 && item.Snapshot.Minute == 0)
                .ToArray();
            Assert.That(sharedMidnight, Has.Length.EqualTo(3));
            Assert.That(sharedMidnight.Select(item => item.Kind), Is.EqualTo(new[]
            {
                TimeBoundaryKind.Minute,
                TimeBoundaryKind.Hour,
                TimeBoundaryKind.Day
            }));
            Assert.That(sharedMidnight.All(item => item.Snapshot.TotalGameSeconds == 1d * 86400d), Is.True);

            Assert.That(result.Boundaries[0].Snapshot.Hour, Is.EqualTo(23));
            Assert.That(result.Boundaries[0].Snapshot.Minute, Is.EqualTo(59));
            Assert.That(result.Boundaries[^1].Snapshot.Day, Is.EqualTo(2));
            Assert.That(result.Boundaries[^1].Snapshot.Minute, Is.EqualTo(2));
        }

        [Test]
        public void DifferentFrameDistributionPreservesFinalTimeAndBoundaryOrder()
        {
            var single = new WorldClock(0d, 1d);
            var singleResult = single.Advance(240d);

            var framed = new WorldClock(0d, 1d);
            var boundaries = new List<TimeBoundary>();
            for (var index = 0; index < 240; index++)
            {
                boundaries.AddRange(framed.Advance(1d).Boundaries);
            }

            Assert.That(framed.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(single.CurrentSnapshot.TotalGameSeconds).Within(1e-9));
            Assert.That(Describe(boundaries), Is.EqualTo(Describe(singleResult.Boundaries)));
        }

        [Test]
        public void ConsecutiveMultipleDaysPublishEveryBoundary()
        {
            var clock = new WorldClock(0d, 1d);
            var result = clock.Advance(3d * 86400d);

            Assert.That(result.Boundaries.Count(item => item.Kind == TimeBoundaryKind.Minute), Is.EqualTo(4320));
            Assert.That(result.Boundaries.Count(item => item.Kind == TimeBoundaryKind.Hour), Is.EqualTo(72));
            Assert.That(result.Boundaries.Count(item => item.Kind == TimeBoundaryKind.Day), Is.EqualTo(3));
            Assert.That(result.FinalSnapshot.Day, Is.EqualTo(4));
        }

        [TestCase(-1d)]
        public void NegativeAdvanceIsRejectedBeforeMutation(double delta)
        {
            AssertInvalidAdvance(delta);
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void NonFiniteAdvanceIsRejectedBeforeMutation(double delta)
        {
            AssertInvalidAdvance(delta);
        }

        [Test]
        public void OversizedAndUnrepresentableAdvanceIsRejectedBeforeMutationAndPublication()
        {
            var bus = new TypedEventBus();
            var clock = new WorldClock(0d, 1d);
            var controller = new WorldTimeController(clock, bus);
            var minuteCount = 0;
            using var subscription = controller.Subscribe<GameMinuteChanged>(_ => minuteCount++);

            Assert.Throws<ArgumentOutOfRangeException>(() => controller.Advance(WorldTimeConstants.MaxAdvanceGameSeconds + 1d));
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.Zero);
            Assert.That(minuteCount, Is.Zero);

            var nearLimit = new WorldTimeController(
                new WorldClock(WorldTimeConstants.MaxExclusiveTotalGameSeconds - 1d, 1d),
                new TypedEventBus());
            Assert.Throws<ArgumentOutOfRangeException>(() => nearLimit.Advance(2d));
            Assert.That(nearLimit.CurrentSnapshot.TotalGameSeconds,
                Is.EqualTo(WorldTimeConstants.MaxExclusiveTotalGameSeconds - 1d));
        }

        [Test]
        public void PauseConsumesNoRealDeltaAndScalePreservesCurrentTime()
        {
            var bus = new TypedEventBus();
            var controller = new WorldTimeController(new WorldClock(0d, 60d), bus);
            Assert.That(controller.SetPaused(true), Is.True);
            controller.Advance(120d);
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.Zero);

            Assert.That(controller.SetTimeScale(WorldTimeScale.Four), Is.True);
            Assert.That(controller.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.Four));
            Assert.That(controller.SetPaused(false), Is.True);
            controller.Advance(1d);
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(240d).Within(1e-9));
        }

        [Test]
        public void ControlEventsOnlyPublishForActualStateChanges()
        {
            var reporter = new RecordingReporter();
            var bus = new TypedEventBus(reporter);
            var controller = new WorldTimeController(new WorldClock(0d, 60d), bus);
            var controlEvents = new List<WorldTimeControlChanged>();
            using var subscription = controller.Subscribe<WorldTimeControlChanged>(controlEvents.Add);

            Assert.That(controller.SetTimeScale(WorldTimeScale.Two), Is.True);
            Assert.That(controller.SetTimeScale(WorldTimeScale.Two), Is.False);
            Assert.That(controller.SetPaused(true), Is.True);
            Assert.That(controller.SetPaused(true), Is.False);

            Assert.That(controlEvents.Count, Is.EqualTo(2));
            Assert.That(controlEvents[0].Snapshot.TimeScale, Is.EqualTo(WorldTimeScale.Two));
            Assert.That(controlEvents[1].Snapshot.IsPaused, Is.True);
            Assert.That(reporter.Failures, Is.Empty);
        }

        [Test]
        public void CallbackReadsFinalCommittedSnapshotWhileBoundaryPayloadKeepsExactBoundaryTime()
        {
            var controller = new WorldTimeController(new WorldClock(0d, 60d), new TypedEventBus());
            var observedCurrent = new List<double>();
            var observedPayload = new List<double>();
            using var subscription = controller.Subscribe<GameMinuteChanged>(change =>
            {
                observedCurrent.Add(controller.CurrentSnapshot.TotalGameSeconds);
                observedPayload.Add(change.Snapshot.TotalGameSeconds);
            });

            controller.Advance(3d);

            Assert.That(observedCurrent, Is.EqualTo(new[] { 180d, 180d, 180d }));
            Assert.That(observedPayload, Is.EqualTo(new[] { 60d, 120d, 180d }));
        }

        [Test]
        public void ReentrantAdvanceAndControlChangesAreRejectedWithoutMutatingState()
        {
            var reporter = new RecordingReporter();
            var controller = new WorldTimeController(new WorldClock(0d, 60d), new TypedEventBus(reporter));
            var attempts = 0;
            using var subscription = controller.Subscribe<GameMinuteChanged>(_ =>
            {
                attempts++;
                Assert.Throws<InvalidOperationException>(() => controller.Advance(1d));
                Assert.Throws<InvalidOperationException>(() => controller.SetPaused(true));
                Assert.Throws<InvalidOperationException>(() => controller.SetTimeScale(WorldTimeScale.Two));
            });

            Assert.DoesNotThrow(() => controller.Advance(1d));
            Assert.That(attempts, Is.EqualTo(1));
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(60d));
            Assert.That(controller.CurrentSnapshot.IsPaused, Is.False);
            Assert.That(controller.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.One));
            Assert.That(reporter.Failures, Is.Empty);
        }

        [Test]
        public void PublicationFailureContinuesLaterBoundariesAndNeverReplays()
        {
            var reporter = new RecordingReporter();
            var controller = new WorldTimeController(new WorldClock(0d, 60d), new TypedEventBus(reporter));
            var minuteAttempts = 0;
            var laterAttempts = 0;
            using var failing = controller.Subscribe<GameMinuteChanged>(change =>
            {
                minuteAttempts++;
                if (change.Snapshot.TotalGameSeconds == 60d)
                {
                    throw new InvalidOperationException("intentional listener failure");
                }
            });
            using var later = controller.Subscribe<GameMinuteChanged>(_ => laterAttempts++);

            var exception = Assert.Throws<TimePublicationException>(() => controller.Advance(2d));
            Assert.That(exception.InnerExceptions, Is.Not.Empty);
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(120d));
            Assert.That(minuteAttempts, Is.EqualTo(2), "Failed boundaries were replayed or a later boundary was skipped.");
            Assert.That(laterAttempts, Is.EqualTo(2), "Later listeners were not attempted after a failure.");
            Assert.That(reporter.Failures, Has.Count.EqualTo(1));

            controller.Advance(1d);
            Assert.That(minuteAttempts, Is.EqualTo(3));
        }

        [Test]
        public void UnsupportedScaleIsRejectedWithoutMutation()
        {
            var controller = new WorldTimeController(new WorldClock(0d, 1d), new TypedEventBus());
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                controller.SetTimeScale((WorldTimeScale)3));
            Assert.That(controller.CurrentSnapshot.TimeScale, Is.EqualTo(WorldTimeScale.One));
        }

        [Test]
        public void TenTimesScaleAdvancesByTenAndPreservesCurrentTimeOnSelection()
        {
            var controller = new WorldTimeController(new WorldClock(0d, 60d), new TypedEventBus());
            var before = controller.CurrentSnapshot.TotalGameSeconds;
            Assert.That(controller.SetTimeScale(WorldTimeScale.Ten), Is.True);
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(before));
            Assert.That(controller.CurrentSnapshot.ScaleMultiplier, Is.EqualTo(10));

            controller.Advance(1d);
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(600d).Within(1e-9));
        }

        private static void AssertInvalidAdvance(double delta)
        {
            var bus = new TypedEventBus();
            var controller = new WorldTimeController(new WorldClock(120d, 1d), bus);
            var published = 0;
            using var subscription = controller.Subscribe<GameMinuteChanged>(_ => published++);
            Assert.Throws<ArgumentOutOfRangeException>(() => controller.Advance(delta));
            Assert.That(controller.CurrentSnapshot.TotalGameSeconds, Is.EqualTo(120d));
            Assert.That(published, Is.Zero);
        }

        private static string Describe(IReadOnlyList<TimeBoundary> boundaries)
        {
            return string.Join(",", boundaries.Select(item =>
                $"{item.Kind}:{item.Snapshot.Day}:{item.Snapshot.Hour}:{item.Snapshot.Minute}"));
        }

        private sealed class RecordingReporter : IEventErrorReporter
        {
            public List<Exception> Failures { get; } = new List<Exception>();
            public void Report(Type eventType, Exception exception) => Failures.Add(exception);
        }
    }

}

