using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcAgentsDomainTests
    {
        [Test]
        public void StableIdsValidateCharactersAndCaseSensitivity()
        {
            Assert.That(NpcId.TryCreate("npc.farmer.mira", out var lower, out var lowerError), Is.True, lowerError);
            Assert.That(NpcId.TryCreate("NPC.FARMER.MIRA", out var upper, out var upperError), Is.True, upperError);
            Assert.That(lower, Is.Not.EqualTo(upper));
            Assert.That(NpcId.TryCreate(" ", out _, out _), Is.False);
            Assert.That(NpcId.TryCreate("bad id", out _, out _), Is.False);
            Assert.That(AnchorId.TryCreate("anchor.farm.field_work", out _, out _), Is.True);
            Assert.That(LocationId.TryCreate(".bad", out _, out _), Is.False);
        }

        [Test]
        public void NpcDefinitionSeparatesStaticIdentityFromRuntimeState()
        {
            var definition = new NpcDefinition("npc.farmer.mira", "米拉", NpcOccupation.Farmer, "anchor.farm.field_work");

            Assert.That(definition.Id.Value, Is.EqualTo("npc.farmer.mira"));
            Assert.That(definition.DisplayName, Is.EqualTo("米拉"));
            Assert.That(definition.Occupation, Is.EqualTo(NpcOccupation.Farmer));
            Assert.That(definition.InitialAnchorId.Value, Is.EqualTo("anchor.farm.field_work"));
            var propertyNames = typeof(NpcDefinition).GetProperties().Select(property => property.Name).ToArray();
            Assert.That(propertyNames, Does.Not.Contain("State"));
            Assert.That(propertyNames, Does.Not.Contain("Target"));
            Assert.That(propertyNames, Does.Not.Contain("Position"));
        }

        [Test]
        public void LocationRegistryRequiresAllCategoriesAndUniqueIds()
        {
            var locations = BuildLocations();
            var anchors = BuildAnchors();

            Assert.That(LocationRegistry.TryCreate(locations, anchors, out var registry, out var errors, true), Is.True,
                string.Join(" | ", errors));
            Assert.That(registry.Locations, Has.Count.EqualTo(6));
            Assert.That(registry.Anchors, Has.Count.EqualTo(6));
            Assert.That(registry.TryGetAnchor(AnchorId.Create("anchor.farm.field_work"), out var anchor), Is.True);
            Assert.That(anchor.LocationId.Value, Is.EqualTo("location.farm"));
            Assert.That(anchor.Kind, Is.EqualTo(AnchorKind.WorkPoint));
        }

        [Test]
        public void LocationRegistryRejectsDuplicatesUnknownLocationAndMissingAnchors()
        {
            var duplicateLocations = new List<LocationDeclaration>(BuildLocations())
            {
                new LocationDeclaration("location.farm", LocationCategory.Farm)
            };
            Assert.That(LocationRegistry.TryCreate(duplicateLocations, BuildAnchors(), out _, out var duplicateErrors, false), Is.False);
            Assert.That(string.Join(" | ", duplicateErrors), Does.Contain("Duplicate LocationId 'location.farm'"));

            var duplicateAnchors = new List<AnchorDeclaration>(BuildAnchors())
            {
                BuildAnchors()[0]
            };
            Assert.That(LocationRegistry.TryCreate(BuildLocations(), duplicateAnchors, out _, out var anchorErrors, false), Is.False);
            Assert.That(string.Join(" | ", anchorErrors), Does.Contain("Duplicate AnchorId"));

            var unknownAnchors = new List<AnchorDeclaration>
            {
                new AnchorDeclaration("anchor.unknown", "location.unknown", AnchorKind.Entrance, 0, 0, 0, 0)
            };
            Assert.That(LocationRegistry.TryCreate(BuildLocations(), unknownAnchors, out _, out var unknownErrors, false), Is.False);
            Assert.That(string.Join(" | ", unknownErrors), Does.Contain("missing LocationId"));
        }

        [Test]
        public void NavigationStateMachineHandlesCommandLifecycleAndRevision()
        {
            var machine = new NpcNavigationStateMachine(NpcId.Create("npc.farmer.mira"));
            var farm = LocationId.Create("location.farm");
            Assert.That(machine.TryBeginCommand(AnchorId.Create("anchor.farm.house_entrance"), farm, false), Is.True);
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.PathPending));
            Assert.That(machine.TryBeginMoving(), Is.True);
            var movingRevision = machine.Revision;
            Assert.That(machine.TryBeginCommand(AnchorId.Create("anchor.farm.stable_entrance"), farm, false), Is.True);
            Assert.That(machine.Revision, Is.EqualTo(movingRevision + 1));
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.PathPending));
            Assert.That(machine.TryCancel(), Is.True);
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.Cancelled));
            Assert.That(machine.Revision, Is.EqualTo(movingRevision + 2));
            Assert.That(machine.TryRetry(), Is.True);
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.PathPending));
            Assert.That(machine.TryBeginMoving(), Is.True);
            Assert.That(machine.TryConsumeAutomaticReplan(), Is.True);
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.PathPending));
            Assert.That(machine.AutomaticReplansRemaining, Is.Zero);
            Assert.That(machine.TryConsumeAutomaticReplan(), Is.False);
            Assert.That(machine.TryMarkArrived(), Is.True);
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.Arrived));
        }

        [Test]
        public void NavigationStateMachineBoundsNpcDetoursPerRoutineCommand()
        {
            var machine = new NpcNavigationStateMachine(NpcId.Create("npc.farmer.mira"));
            var farm = LocationId.Create("location.farm");
            Assert.That(machine.TryBeginCommand(
                AnchorId.Create("anchor.farm.house_entrance"), farm, false), Is.True);
            Assert.That(machine.AllowsNpcDetour, Is.False);
            Assert.That(machine.NpcDetoursRemaining, Is.Zero);
            Assert.That(machine.TryConsumeNpcDetour(), Is.False);

            Assert.That(machine.TryBeginCommand(
                AnchorId.Create("anchor.farm.house_entrance"),
                farm,
                false,
                allowsSharedArrival: true,
                allowsNpcDetour: true), Is.True);
            Assert.That(machine.AllowsSharedArrival, Is.True);
            Assert.That(machine.AllowsNpcDetour, Is.True);
            Assert.That(machine.NpcDetoursRemaining, Is.EqualTo(NpcSimulationPolicy.MaxNpcDetoursPerCommand));
            for (var attempt = 0; attempt < NpcSimulationPolicy.MaxNpcDetoursPerCommand; attempt++)
            {
                Assert.That(machine.TryConsumeNpcDetour(), Is.True);
            }

            Assert.That(machine.NpcDetoursRemaining, Is.Zero);
            Assert.That(machine.TryConsumeNpcDetour(), Is.False);
            Assert.That(machine.TryCancel(), Is.True);
            Assert.That(machine.TryRetry(), Is.True);
            Assert.That(machine.NpcDetoursRemaining, Is.EqualTo(NpcSimulationPolicy.MaxNpcDetoursPerCommand));
        }

        [Test]
        public void NavigationStateMachineFailsWithoutInventingSuccess()
        {
            var machine = new NpcNavigationStateMachine(NpcId.Create("npc.farmer.mira"));
            machine.TryBeginCommand(AnchorId.Create("anchor.market.well"), LocationId.Create("location.market"), false);
            machine.TryFail(NpcNavigationFailure.PartialPath);
            Assert.That(machine.State, Is.EqualTo(NpcNavigationState.Failed));
            Assert.That(machine.Failure, Is.EqualTo(NpcNavigationFailure.PartialPath));
            Assert.That(machine.TryBeginMoving(), Is.False);
        }

        [Test]
        public void SimulationPolicyRejectsInvalidAndOversizedDeltas()
        {
            Assert.That(NpcSimulationPolicy.TryValidateSimulationDelta(0d, out var zeroFailure), Is.True);
            Assert.That(zeroFailure, Is.EqualTo(NpcNavigationFailure.None));
            Assert.That(NpcSimulationPolicy.TryValidateSimulationDelta(5d, out _), Is.True);
            Assert.That(NpcSimulationPolicy.TryValidateSimulationDelta(5.0001d, out var oversized), Is.False);
            Assert.That(oversized, Is.EqualTo(NpcNavigationFailure.SimulationDeltaExceeded));
            Assert.That(NpcSimulationPolicy.TryValidateSimulationDelta(-0.01d, out var negative), Is.False);
            Assert.That(negative, Is.EqualTo(NpcNavigationFailure.InvalidSimulationDelta));
            Assert.That(NpcSimulationPolicy.TryValidateSimulationDelta(double.NaN, out var nan), Is.False);
            Assert.That(nan, Is.EqualTo(NpcNavigationFailure.InvalidSimulationDelta));
            Assert.That(NpcSimulationPolicy.TryValidateSimulationDelta(double.PositiveInfinity, out var infinite), Is.False);
            Assert.That(infinite, Is.EqualTo(NpcNavigationFailure.InvalidSimulationDelta));
        }

        [Test]
        public void StuckPolicyUsesWindowProgressRatioNotAbsolutePerFrameMeters()
        {
            // Frame-rate independence: tiny high-fps steps (0.85 mm requested per ~0.4 ms step)
            // still produce a progress ratio of 1.0 and never report stuck.
            Assert.That(NpcSimulationPolicy.IsStuckAccumulation(0.85f, 0.85f), Is.False);
            Assert.That(NpcSimulationPolicy.IsStuckAccumulation(2.1d, 2.1d), Is.False);

            // Ratio threshold: below 0.1 progress over the requested movement is stuck.
            Assert.That(NpcSimulationPolicy.IsStuckAccumulation(2.1d, 0.2099d), Is.True);
            Assert.That(NpcSimulationPolicy.IsStuckAccumulation(2.1d, 0.2101d), Is.False);
            Assert.That(NpcSimulationPolicy.IsStuckAccumulation(2.1d, 0.21d), Is.True,
                "exactly at the threshold compares strictly less than 0.1");

            // Zero requested movement never accumulates a stuck ratio.
            Assert.That(NpcSimulationPolicy.IsStuckAccumulation(0d, 0d), Is.False);

            // Window fills with simulation seconds, not frames.
            var window = new NpcSimulationPolicy.StuckWindow();
            for (var i = 0; i < 500; i++)
            {
                window.Accumulate(0.0004d, 0.00085d, 0.00085d);
                Assert.That(window.IsStuck(), Is.False, "ratio 1.0 must not be stuck");
            }

            Assert.That(window.SimulationSeconds, Is.EqualTo(0.2d).Within(1e-9));
            Assert.That(window.IsFull, Is.False);
            window.Accumulate(0.8d, 1.7d, 1.7d);
            Assert.That(window.SimulationSeconds, Is.EqualTo(1.0d).Within(1e-9));
            Assert.That(window.IsFull, Is.True);
            Assert.That(window.IsStuck(), Is.False);
            Assert.That(window.EffectiveProgress, Is.EqualTo(1.7d + 0.425d).Within(1e-9));
            window.Reset();
            Assert.That(window.SimulationSeconds, Is.Zero);
            Assert.That(window.IsFull, Is.False);
            Assert.That(window.RequestedDistance, Is.Zero);

            // A blocked window (progress ratio 0) is stuck at the boundary.
            var blocked = new NpcSimulationPolicy.StuckWindow();
            blocked.Accumulate(1.0d, 2.1d, 0d);
            Assert.That(blocked.IsFull, Is.True);
            Assert.That(blocked.IsStuck(), Is.True);

            // Reset semantics: the window restarts from zero after Reset(), matching the runtime's
            // reset on new command / bounded replan.
            window.Reset();
            window.Accumulate(0.05d, 0.1d, 0.1d);
            Assert.That(window.SimulationSeconds, Is.EqualTo(0.05d).Within(1e-9));
            Assert.That(window.IsStuck(), Is.False);
        }

        [Test]
        public void StuckWindowExcludesTurningFramesByDesign()
        {
            // Zero-request steps never produce a stuck ratio even when they fill the window with
            // simulation time; MoveAlongPath structurally excludes turning frames before the window
            // is touched, but Accumulate with requested=0 must also stay safe.
            var window = new NpcSimulationPolicy.StuckWindow();
            for (var i = 0; i < 2600; i++)
            {
                window.Accumulate(0.0004d, 0d, 0d);
            }

            Assert.That(window.SimulationSeconds, Is.EqualTo(1.04d).Within(1e-9));
            Assert.That(window.IsFull, Is.True);
            Assert.That(window.IsStuck(), Is.False);
            Assert.That(window.RequestedDistance, Is.Zero);
            Assert.That(window.EffectiveProgress, Is.Zero);
        }

        [Test]
        public void HeadingMathUsesShortestArcAndTolerance()
        {
            Assert.That(NpcHeading.ShortestDeltaDegrees(350f, 10f), Is.EqualTo(20f).Within(0.001f));
            Assert.That(NpcHeading.ShortestDeltaDegrees(10f, 350f), Is.EqualTo(-20f).Within(0.001f));
            Assert.That(NpcHeading.MoveTowardsYaw(350f, 10f, 5f), Is.EqualTo(355f).Within(0.001f));
            Assert.That(NpcHeading.IsWithinTolerance(355f, 359f, 5f), Is.True);
            Assert.That(NpcHeading.IsWithinTolerance(180f, 0f, 8f), Is.False);
        }

        private static LocationDeclaration[] BuildLocations()
        {
            return new[]
            {
                new LocationDeclaration("location.market", LocationCategory.Market),
                new LocationDeclaration("location.farm", LocationCategory.Farm),
                new LocationDeclaration("location.smithy", LocationCategory.Smithy),
                new LocationDeclaration("location.tavern", LocationCategory.Tavern),
                new LocationDeclaration("location.residence.east_a", LocationCategory.Residences),
                new LocationDeclaration("location.woodland", LocationCategory.Woodland)
            };
        }

        private static AnchorDeclaration[] BuildAnchors()
        {
            return new[]
            {
                new AnchorDeclaration("anchor.market.well", "location.market", AnchorKind.InteractionPoint, 14, 0.091f, 10, 216.4f),
                new AnchorDeclaration("anchor.farm.field_work", "location.farm", AnchorKind.WorkPoint, -45, 0, -29, 90),
                new AnchorDeclaration("anchor.smithy.anvil_work", "location.smithy", AnchorKind.WorkPoint, 6.875f, 0.029f, -9.724f, 170.037f),
                new AnchorDeclaration("anchor.tavern.entrance", "location.tavern", AnchorKind.Entrance, 3.352f, 0, 2.133f, 92.641f),
                new AnchorDeclaration("anchor.residence.east_a.entrance", "location.residence.east_a", AnchorKind.Entrance, 36.667f, 0, -76.186f, 28.817f),
                new AnchorDeclaration("anchor.woodland.edge_work", "location.woodland", AnchorKind.WorkPoint, -25, 0, -1, 90)
            };
        }
    }
}

