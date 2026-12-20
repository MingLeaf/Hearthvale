using Hearthvale.Presentation.CameraSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class CameraSystemConfigTests
    {
        private CameraSystemConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CameraSystemConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_config != null)
            {
                Object.DestroyImmediate(_config);
            }
        }

        [Test]
        public void DefaultConfigurationIsValid()
        {
            Assert.That(_config.TryValidate(out var fieldName, out var message), Is.True,
                fieldName + ": " + message);
        }

        [TestCase("residentMinDistance", 20f, "residentMinDistance")]
        [TestCase("farClipPlane", 0.2f, "farClipPlane")]
        [TestCase("observerMinPitch", 80f, "observerMinPitch")]
        [TestCase("observerMinDistance", 500f, "observerMinDistance")]
        [TestCase("observerPivotMinX", 200f, "observerPivotMinX")]
        [TestCase("observerOverviewDistance", 500f, "observerOverviewDistance")]
        [TestCase("blockedHardLimit", 0.1f, "blockedHardLimit")]
        [TestCase("observerZoomSmoothTime", 0f, "observerZoomSmoothTime")]
        public void InvalidRelationalConfigurationNamesTheRejectedField(string propertyName, float value, string expectedField)
        {
            SetFloat(propertyName, value);

            Assert.That(_config.TryValidate(out var fieldName, out var message), Is.False);
            Assert.That(fieldName, Is.EqualTo(expectedField));
            Assert.That(message, Is.Not.Empty);
        }

        [Test]
        public void NonFiniteConfigurationIsRejected()
        {
            SetFloat("residentDistance", float.PositiveInfinity);

            Assert.That(_config.TryValidate(out var fieldName, out var message), Is.False);
            Assert.That(fieldName, Is.EqualTo("residentDistance"));
            Assert.That(message, Does.Contain("finite"));
        }

        [TestCase("observerCollisionLiftMaxHeight", 0f, "observerCollisionLiftMaxHeight")]
        [TestCase("observerCollisionLiftMaxHeight", 60.01f, "observerCollisionLiftMaxHeight")]
        [TestCase("observerCollisionLiftSmoothTime", 0f, "observerCollisionLiftSmoothTime")]
        [TestCase("observerCollisionLiftSmoothTime", -0.1f, "observerCollisionLiftSmoothTime")]
        public void InvalidObserverCollisionLiftConfigurationIsRejected(string propertyName, float value, string expectedField)
        {
            SetFloat(propertyName, value);

            Assert.That(_config.TryValidate(out var fieldName, out var message), Is.False);
            Assert.That(fieldName, Is.EqualTo(expectedField));
            Assert.That(message, Is.Not.Empty);
        }

        [Test]
        public void NonFiniteObserverCollisionLiftConfigurationIsRejected()
        {
            SetFloat("observerCollisionLiftMaxHeight", float.PositiveInfinity);

            Assert.That(_config.TryValidate(out var fieldName, out var message), Is.False);
            Assert.That(fieldName, Is.EqualTo("observerCollisionLiftMaxHeight"));
            Assert.That(message, Is.Not.Empty);
        }

        private void SetFloat(string propertyName, float value)
        {
            var serialized = new SerializedObject(_config);
            serialized.FindProperty(propertyName).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
