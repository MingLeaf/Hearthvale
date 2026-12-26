using Hearthvale.Presentation.CameraSystem;
using NUnit.Framework;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class CameraSystemCoreTests
    {
        [Test]
        public void StateMachineStartsResidentAndRejectsDuplicateToggle()
        {
            var machine = new CameraModeStateMachine();
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(machine.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(machine.IsTransitioning, Is.False);

            Assert.That(machine.TryBeginToggle(out var source, out var target), Is.True);
            Assert.That(source, Is.EqualTo(CameraMode.Resident));
            Assert.That(target, Is.EqualTo(CameraMode.Observer));
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.EnteringObserver));
            Assert.That(machine.IsTransitioning, Is.True);
            Assert.That(machine.TryBeginToggle(out _, out _), Is.False);
        }

        [Test]
        public void StateMachineCompletesBothDirectionsAndAbortsBackToSource()
        {
            var machine = new CameraModeStateMachine();
            Assert.That(machine.TryBeginToggle(out _, out _), Is.True);
            machine.CompleteTransition();
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));
            Assert.That(machine.CurrentMode, Is.EqualTo(CameraMode.Observer));

            Assert.That(machine.TryBeginToggle(out var source, out var target), Is.True);
            Assert.That(source, Is.EqualTo(CameraMode.Observer));
            Assert.That(target, Is.EqualTo(CameraMode.Resident));
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.ReturningResident));

            machine.AbortTransition();
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));
            Assert.That(machine.CurrentMode, Is.EqualTo(CameraMode.Observer));

            Assert.That(machine.TryBeginToggle(out _, out _), Is.True);
            machine.CompleteTransition();
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(machine.CurrentMode, Is.EqualTo(CameraMode.Resident));
        }

        [Test]
        public void ResetCreatesStableRequestedMode()
        {
            var machine = new CameraModeStateMachine();
            machine.Reset(CameraMode.Observer);
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.StableObserver));
            Assert.That(machine.CurrentMode, Is.EqualTo(CameraMode.Observer));
            machine.Reset();
            Assert.That(machine.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(machine.CurrentMode, Is.EqualTo(CameraMode.Resident));
        }

        [Test]
        public void PlanarDirectionUsesYawOnlyAndClampsInputMagnitude()
        {
            var forward = ObserverCameraMath.ResolvePlanarDirection(Vector2.up, 0f);
            Assert.That(forward.x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(forward.z, Is.EqualTo(1f).Within(0.0001f));

            var right = ObserverCameraMath.ResolvePlanarDirection(Vector2.up, 90f);
            Assert.That(right.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(right.z, Is.EqualTo(0f).Within(0.0001f));

            var diagonal = ObserverCameraMath.ResolvePlanarDirection(new Vector2(50f, 50f), 35f);
            Assert.That(diagonal.y, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(diagonal.magnitude, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void MouseWheelIsNormalizedToOneStepPerDetent()
        {
            Assert.That(ObserverCameraMath.NormalizeZoomDelta(120f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(ObserverCameraMath.NormalizeZoomDelta(-120f), Is.EqualTo(-1f).Within(0.0001f));
            Assert.That(ObserverCameraMath.NormalizeZoomDelta(240f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(ObserverCameraMath.NormalizeZoomDelta(12000f), Is.EqualTo(3f).Within(0.0001f));
            Assert.That(ObserverCameraMath.NormalizeZoomDelta(float.NaN), Is.EqualTo(0f));
        }

        [Test]
        public void InvalidMathInputsFailClosed()
        {
            Assert.That(ObserverCameraMath.ClampInput(new Vector2(float.NaN, 1f)), Is.EqualTo(Vector2.zero));
            Assert.That(ObserverCameraMath.TryCreatePlanarBasis(float.PositiveInfinity, out var forward, out var right), Is.False);
            Assert.That(forward, Is.EqualTo(Vector3.forward));
            Assert.That(right, Is.EqualTo(Vector3.right));
            Assert.That(ObserverCameraMath.WrapYaw(float.NaN), Is.EqualTo(0f));
            Assert.That(ObserverCameraMath.ClampPitch(float.NaN, 25f, 70f), Is.EqualTo(0f));
            Assert.That(ObserverCameraMath.ClampDistance(float.NaN, 8f, 220f), Is.EqualTo(8f));
        }

        [Test]
        public void ObserverPoseClampsYawPitchDistanceAndPivot()
        {
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            try
            {
                var pose = new ObserverCameraPose(new Vector3(200f, -5f, -300f), -10f, 100f, 500f);
                var clamped = ObserverCameraMath.ClampPose(pose, config);

                Assert.That(clamped.Pivot.x, Is.EqualTo(config.ObserverPivotMaxX).Within(0.001f));
                Assert.That(clamped.Pivot.y, Is.EqualTo(config.ObserverMinHeight).Within(0.001f));
                Assert.That(clamped.Pivot.z, Is.EqualTo(config.ObserverPivotMinZ).Within(0.001f));
                Assert.That(clamped.Yaw, Is.EqualTo(350f).Within(0.001f));
                Assert.That(clamped.Pitch, Is.EqualTo(config.ObserverMaxPitch).Within(0.001f));
                Assert.That(clamped.Distance, Is.EqualTo(config.ObserverMaxDistance).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void SlideAlongWallRemovesWallNormalComponent()
        {
            var displacement = new Vector3(3f, 5f, 4f);
            var normal = new Vector3(0f, 0f, -1f);
            var slide = ObserverCameraMath.SlideAlongWall(displacement, normal);

            Assert.That(slide.x, Is.EqualTo(3f).Within(0.0001f));
            Assert.That(slide.y, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(slide.z, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(slide.magnitude, Is.LessThanOrEqualTo(new Vector2(displacement.x, displacement.z).magnitude + 0.0001f));
        }

        [Test]
        public void SlideAlongWallFailsClosedForDegenerateOrNonFiniteInputs()
        {
            Assert.That(ObserverCameraMath.SlideAlongWall(new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, -1f)),
                Is.EqualTo(Vector3.zero));
            Assert.That(ObserverCameraMath.SlideAlongWall(new Vector3(float.NaN, 0f, 1f), Vector3.right),
                Is.EqualTo(Vector3.zero));
            Assert.That(ObserverCameraMath.SlideAlongWall(Vector3.forward, new Vector3(float.PositiveInfinity, 0f, 0f)),
                Is.EqualTo(Vector3.zero));
            Assert.That(ObserverCameraMath.SlideAlongWall(Vector3.right, Vector3.up),
                Is.EqualTo(Vector3.zero), "A ceiling/floor normal has no horizontal wall tangent.");
            Assert.That(ObserverCameraMath.SlideAlongWall(Vector3.forward, Vector3.zero),
                Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void FocusPoseReusesResidentFramingAndTargetHeight()
        {
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            try
            {
                var worldPoint = new Vector3(12.5f, 0f, -7.25f);
                Assert.That(ObserverCameraMath.TryCreateFocusPose(worldPoint, config, out var pose), Is.True);

                Assert.That(pose.Pivot.x, Is.EqualTo(worldPoint.x).Within(0.0001f));
                Assert.That(pose.Pivot.z, Is.EqualTo(worldPoint.z).Within(0.0001f));
                Assert.That(pose.Pivot.y, Is.EqualTo(worldPoint.y + config.ResidentFollowHeight).Within(0.0001f));
                Assert.That(pose.Yaw, Is.EqualTo(config.ResidentYaw).Within(0.0001f));
                Assert.That(pose.Pitch, Is.EqualTo(config.ResidentPitch).Within(0.0001f));
                Assert.That(pose.Distance, Is.EqualTo(config.ResidentDistance).Within(0.0001f));

                // The observer camera offset from the pivot must equal the resident world offset so the
                // framing angle relative to the target matches the resident camera exactly.
                var offset = pose.CameraPosition - pose.Pivot;
                Assert.That(Vector3.Distance(offset, config.ResidentWorldOffset), Is.LessThan(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void FocusPoseClampsPivotToMapBoundsButKeepsTargetHeight()
        {
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            try
            {
                var worldPoint = new Vector3(config.ObserverPivotMaxX + 500f, 1f, config.ObserverPivotMinZ - 500f);
                Assert.That(ObserverCameraMath.TryCreateFocusPose(worldPoint, config, out var pose), Is.True);

                Assert.That(pose.Pivot.x, Is.EqualTo(config.ObserverPivotMaxX).Within(0.001f));
                Assert.That(pose.Pivot.z, Is.EqualTo(config.ObserverPivotMinZ).Within(0.001f));
                Assert.That(pose.Pivot.y, Is.EqualTo(1f + config.ResidentFollowHeight).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void FocusPoseFailsClosedForNullConfigOrNonFinitePoint()
        {
            Assert.That(ObserverCameraMath.TryCreateFocusPose(Vector3.zero, null, out _), Is.False);

            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            try
            {
                Assert.That(ObserverCameraMath.TryCreateFocusPose(new Vector3(float.NaN, 0f, 0f), config, out _), Is.False);
                Assert.That(ObserverCameraMath.TryCreateFocusPose(new Vector3(0f, 0f, float.PositiveInfinity), config, out _), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

    }
}
