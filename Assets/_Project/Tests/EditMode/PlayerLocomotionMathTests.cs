using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class PlayerLocomotionMathTests
    {
        private PlayerMovementConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void DiagonalInputIsClampedToUnitMagnitude()
        {
            var input = PlayerLocomotionMath.ClampInput(new Vector2(1f, 1f));

            Assert.That(input.magnitude, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void CameraBasisProjectsHorizontalAxesAndRemainsOrthonormal()
        {
            var cameraForward = new Vector3(0f, -0.7f, 1f);
            var cameraRight = new Vector3(1f, 0f, 0f);

            Assert.That(PlayerLocomotionMath.TryCreateCameraPlanarBasis(cameraForward, cameraRight, out var basis), Is.True);
            Assert.That(Vector3.Dot(basis.Forward, Vector3.up), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(Vector3.Dot(basis.Right, Vector3.up), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(Vector3.Dot(basis.Forward, basis.Right), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(Vector3.Cross(Vector3.up, basis.Forward), Is.EqualTo(basis.Right).Within(0.0001f));
        }

        [Test]
        public void SameInputRotatesWithCameraYaw()
        {
            Assert.That(PlayerLocomotionMath.TryCreateCameraPlanarBasis(Vector3.forward, Vector3.right, out var northBasis), Is.True);
            Assert.That(PlayerLocomotionMath.TryCreateCameraPlanarBasis(Vector3.right, Vector3.back, out var eastBasis), Is.True);

            var north = PlayerLocomotionMath.ResolveWorldDirection(new Vector2(1f, 1f), northBasis);
            var east = PlayerLocomotionMath.ResolveWorldDirection(new Vector2(1f, 1f), eastBasis);

            Assert.That(north.magnitude, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(east.magnitude, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(Vector3.Angle(north, east), Is.EqualTo(90f).Within(0.001f));
        }

        [Test]
        public void DegenerateVerticalCameraBasisFailsSafely()
        {
            Assert.That(PlayerLocomotionMath.TryCreateCameraPlanarBasis(Vector3.up, Vector3.right, out _), Is.False);
        }

        [Test]
        public void SteppedVelocityDoesNotDependOnWallClock()
        {
            var current = Vector3.zero;
            for (var index = 0; index < 20; index++)
            {
                current = PlayerLocomotionMath.StepHorizontalVelocity(
                    current, Vector3.forward, _config.WalkSpeed, 0.05f, _config);
            }

            Assert.That(current.magnitude, Is.EqualTo(_config.WalkSpeed).Within(0.0001f));
        }
        [Test]
        public void WalkAndSprintTargetSpeedsAreDistinct()
        {
            var walk = PlayerLocomotionMath.ResolveTargetSpeed(Vector2.up, false, _config);
            var sprint = PlayerLocomotionMath.ResolveTargetSpeed(Vector2.up, true, _config);

            Assert.That(walk, Is.EqualTo(_config.WalkSpeed).Within(0.0001f));
            Assert.That(sprint, Is.EqualTo(_config.SprintSpeed).Within(0.0001f));
            Assert.That(sprint, Is.GreaterThan(walk));
        }

        [Test]
        public void AccelerationAndDecelerationAreBoundedAndDoNotOvershoot()
        {
            var accelerated = PlayerLocomotionMath.StepHorizontalVelocity(
                Vector3.zero, Vector3.forward, _config.WalkSpeed, 10f, _config);
            var decelerated = PlayerLocomotionMath.StepHorizontalVelocity(
                Vector3.forward * _config.WalkSpeed, Vector3.zero, 0f, 10f, _config);

            Assert.That(accelerated.magnitude, Is.EqualTo(_config.WalkSpeed).Within(0.0001f));
            Assert.That(decelerated, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void RotationIsLimitedByTurnRate()
        {
            var desired = Vector3.right;
            var result = PlayerLocomotionMath.RotateTowardsDirection(Quaternion.identity, desired, 180f, 0.25f);

            Assert.That(Quaternion.Angle(Quaternion.identity, result), Is.EqualTo(45f).Within(0.1f));
        }

        [Test]
        public void NonFiniteInputFailsToStationaryValues()
        {
            Assert.That(
                PlayerLocomotionMath.StepHorizontalVelocity(
                    new Vector3(float.NaN, 0f, 0f), Vector3.forward, 1f, 1f, _config),
                Is.EqualTo(Vector3.zero));
            Assert.That(PlayerLocomotionMath.ClampInput(new Vector2(float.PositiveInfinity, 0f)), Is.EqualTo(Vector2.zero));
        }
    }
}