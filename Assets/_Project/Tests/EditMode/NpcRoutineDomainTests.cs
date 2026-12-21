using System;
using System.Collections.Generic;
using Hearthvale.Agents;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcRoutineDomainTests
    {
        [Test]
        public void MiraRoutineEvaluatesWorkHomeAndNextDay()
        {
            Assert.That(NpcRoutineSchedule.TryCreateMiraRoutine(out var routine, out var errors), Is.True,
                string.Join(" | ", errors));
            AssertIntent(routine.Evaluate(7), NpcRoutineIntentKind.MoveToAnchor, "anchor.farm.house_entrance");
            AssertIntent(routine.Evaluate(8), NpcRoutineIntentKind.StayAtAnchor, "anchor.farm.field_work");
            AssertIntent(routine.Evaluate(12), NpcRoutineIntentKind.StayAtAnchor, "anchor.farm.field_work");
            AssertIntent(routine.Evaluate(16), NpcRoutineIntentKind.StayAtAnchor, "anchor.farm.field_work");
            AssertIntent(routine.Evaluate(17), NpcRoutineIntentKind.MoveToAnchor, "anchor.farm.house_entrance");
            AssertIntent(routine.Evaluate(23), NpcRoutineIntentKind.MoveToAnchor, "anchor.farm.house_entrance");
            AssertIntent(routine.Evaluate(0), NpcRoutineIntentKind.MoveToAnchor, "anchor.farm.house_entrance");
            AssertIntent(routine.Evaluate(7), NpcRoutineIntentKind.MoveToAnchor, "anchor.farm.house_entrance");
            AssertIntent(routine.Evaluate(8), NpcRoutineIntentKind.StayAtAnchor, "anchor.farm.field_work");
        }

        [Test]
        public void RoutineScheduleIsEngineIndependentAndUsesDeclaredPeriods()
        {
            var assembly = typeof(NpcRoutineSchedule).Assembly;
            Assert.That(assembly.FullName, Does.StartWith("Hearthvale.Agents"));
            Assert.That(assembly.GetType("UnityEngine.Object", false), Is.Null);
            Assert.That(NpcRoutineSchedule.TryCreateMiraRoutine(out var routine, out _), Is.True);
            Assert.That(routine.Periods.Count, Is.EqualTo(2));
            Assert.That(routine.Periods[0].StartHour, Is.EqualTo(8));
            Assert.That(routine.Periods[1].StartHour, Is.EqualTo(17));
        }

        [Test]
        public void StayInPlaceIntentHasNoTarget()
        {
            var declarations = new[]
            {
                new NpcRoutinePeriodDeclaration(0, NpcRoutineIntentKind.StayInPlace, null)
            };

            Assert.That(NpcRoutineSchedule.TryCreate(declarations, out var routine, out var errors), Is.True,
                string.Join(" | ", errors));
            var intent = routine.Evaluate(12);
            Assert.That(intent.Kind, Is.EqualTo(NpcRoutineIntentKind.StayInPlace));
            Assert.That(intent.TargetAnchorId.HasValue, Is.False);
        }

        [Test]
        public void InvalidRoutineConfigurationsFailWithSpecificErrors()
        {
            AssertInvalid(Array.Empty<NpcRoutinePeriodDeclaration>(), "at least one period");


            AssertInvalid(new[]
                {
                    new NpcRoutinePeriodDeclaration(0, NpcRoutineIntentKind.StayInPlace, null),
                    new NpcRoutinePeriodDeclaration(0, NpcRoutineIntentKind.StayInPlace, null)
                },
                "not after 0");

            AssertInvalid(new[] { new NpcRoutinePeriodDeclaration(24, NpcRoutineIntentKind.StayInPlace, null) },
                "invalid start hour 24");

            AssertInvalid(new[] { new NpcRoutinePeriodDeclaration(0, NpcRoutineIntentKind.StayAtAnchor, null) },
                "requires a target anchor");

            AssertInvalid(new[] { new NpcRoutinePeriodDeclaration(0, NpcRoutineIntentKind.StayAtAnchor, "bad anchor") },
                "target anchor is invalid");

            AssertInvalid(new[] { new NpcRoutinePeriodDeclaration(0, NpcRoutineIntentKind.StayInPlace, "anchor.farm.field_work") },
                "must not define a target anchor");

            AssertInvalid(new[] { new NpcRoutinePeriodDeclaration(0, (NpcRoutineIntentKind)99, null) },
                "invalid intent kind");
        }

        [Test]
        public void EvaluateRejectsInvalidHour()
        {
            Assert.That(NpcRoutineSchedule.TryCreateMiraRoutine(out var routine, out _), Is.True);
            Assert.That(() => routine.Evaluate(-1), Throws.TypeOf<System.ArgumentOutOfRangeException>());
            Assert.That(() => routine.Evaluate(24), Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        private static void AssertIntent(NpcRoutineIntent intent, NpcRoutineIntentKind kind, string target)
        {
            Assert.That(intent.Kind, Is.EqualTo(kind));
            Assert.That(intent.TargetAnchorId.HasValue, Is.True);
            Assert.That(intent.TargetAnchorId.Value.Value, Is.EqualTo(target));
        }

        private static void AssertInvalid(IReadOnlyList<NpcRoutinePeriodDeclaration> declarations, string expected)
        {
            Assert.That(NpcRoutineSchedule.TryCreate(declarations, out _, out var errors), Is.False);
            Assert.That(string.Join(" | ", errors), Does.Contain(expected));
        }
    }
}

