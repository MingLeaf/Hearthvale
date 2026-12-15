using System;
using System.Collections;
using System.Reflection;
using Hearthvale.Presentation.CameraSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class CameraRigCollisionPlayModeTests
    {
        [UnityTest]
        public IEnumerator ResidentCameraAvoidsApprovedObstaclesAndSmoothlyRecovers()
        {
            var root = new GameObject("Village");
            var player = new GameObject("Player");
            player.transform.SetParent(root.transform, false);
            var cameraRoot = new GameObject("Camera");
            cameraRoot.transform.SetParent(root.transform, false);
            var cameraObject = new GameObject("VillageCamera", typeof(Camera));
            cameraObject.transform.SetParent(cameraRoot.transform, false);
            var rig = cameraObject.AddComponent<CameraRigController>();
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            SetPrivateField(config, "residentYaw", 0f);
            SetPrivateField(config, "residentPitch", 0f);
            SetPrivateField(config, "residentDistance", 14f);

            var collisionRoot = new GameObject("Environment");
            collisionRoot.transform.SetParent(root.transform, false);
            var collision = new GameObject("Collision");
            collision.transform.SetParent(collisionRoot.transform, false);
            var largeObstacles = new GameObject("LargeObstacles");
            largeObstacles.transform.SetParent(collision.transform, false);
            var wall = new GameObject("TestWall");
            wall.transform.SetParent(largeObstacles.transform, false);
            wall.transform.position = new Vector3(0f, 1.15f, -7f);
            var wallCollider = wall.AddComponent<BoxCollider>();
            wallCollider.size = new Vector3(4f, 4f, 0.5f);

            try
            {
                Assert.That(rig.TryInitialize(config, player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                rig.ApplyResidentImmediate();
                yield return WaitFrames(3);
                Assert.That(cameraObject.transform.position.z, Is.GreaterThan(-7f));
                Assert.That(cameraObject.transform.position.z, Is.LessThan(-5.5f));

                wall.SetActive(false);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(1.5f);
                Assert.That(cameraObject.transform.position.z, Is.LessThan(-11f), "camera smoothly recovers beyond the blocked distance");
                Assert.That(cameraObject.transform.position.z, Is.GreaterThanOrEqualTo(-14.1f), "camera remains inside the configured follow distance");
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(config);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator CameraIgnoresTriggersPlayerCollidersAndUnapprovedProxyPaths()
        {
            var root = new GameObject("Village");
            var player = new GameObject("Player");
            player.transform.SetParent(root.transform, false);
            player.AddComponent<BoxCollider>().isTrigger = true;
            var cameraRoot = new GameObject("Camera");
            cameraRoot.transform.SetParent(root.transform, false);
            var cameraObject = new GameObject("VillageCamera", typeof(Camera));
            cameraObject.transform.SetParent(cameraRoot.transform, false);
            var rig = cameraObject.AddComponent<CameraRigController>();
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            SetPrivateField(config, "residentYaw", 0f);
            SetPrivateField(config, "residentPitch", 0f);
            SetPrivateField(config, "residentDistance", 14f);

            var environment = new GameObject("Environment");
            environment.transform.SetParent(root.transform, false);
            var decor = new GameObject("Decor");
            decor.transform.SetParent(environment.transform, false);
            var unrelated = new GameObject("UnrelatedProxy");
            unrelated.transform.SetParent(decor.transform, false);
            unrelated.transform.position = new Vector3(0f, 1.15f, -7f);
            unrelated.AddComponent<BoxCollider>().size = new Vector3(4f, 4f, 0.5f);

            var collision = new GameObject("Collision");
            collision.transform.SetParent(environment.transform, false);
            var triggers = new GameObject("Trigger");
            triggers.transform.SetParent(collision.transform, false);
            var trigger = new GameObject("TestTrigger");
            trigger.transform.SetParent(triggers.transform, false);
            trigger.transform.position = new Vector3(0f, 1.15f, -7f);
            var triggerCollider = trigger.AddComponent<BoxCollider>();
            triggerCollider.size = new Vector3(4f, 4f, 0.5f);
            triggerCollider.isTrigger = true;

            try
            {
                Assert.That(rig.TryInitialize(config, player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                rig.ApplyResidentImmediate();
                yield return WaitFrames(3);
                Assert.That(cameraObject.transform.position.z, Is.LessThan(-13.5f));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(config);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObstructedTransitionTerminatesSafelyWithinHardLimit()
        {
            var root = new GameObject("Village");
            var player = new GameObject("Player");
            player.transform.SetParent(root.transform, false);
            var cameraRoot = new GameObject("Camera");
            cameraRoot.transform.SetParent(root.transform, false);
            var cameraObject = new GameObject("VillageCamera", typeof(Camera));
            cameraObject.transform.SetParent(cameraRoot.transform, false);
            var rig = cameraObject.AddComponent<CameraRigController>();
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            SetPrivateField(config, "residentYaw", 0f);
            SetPrivateField(config, "residentPitch", 0f);
            SetPrivateField(config, "residentDistance", 14f);
            SetPrivateField(config, "transitionDuration", 0.1f);
            SetPrivateField(config, "blockedHardLimit", 0.3f);
            SetPrivateField(config, "observerOverviewPivot", new Vector3(0f, 40f, -100f));
            SetPrivateField(config, "observerOverviewPitch", 70f);
            SetPrivateField(config, "observerOverviewDistance", 220f);

            var collisionRoot = new GameObject("Environment");
            collisionRoot.transform.SetParent(root.transform, false);
            var collision = new GameObject("Collision");
            collision.transform.SetParent(collisionRoot.transform, false);
            var largeObstacles = new GameObject("LargeObstacles");
            largeObstacles.transform.SetParent(collision.transform, false);
            var wall = new GameObject("TransitionWall");
            wall.transform.SetParent(largeObstacles.transform, false);
            wall.transform.position = new Vector3(0f, 12f, 20f);
            var wallCollider = wall.AddComponent<BoxCollider>();
            wallCollider.size = new Vector3(400f, 300f, 0.5f);

            CameraTransitionResult? result = null;
            rig.TransitionFinished += transitionResult => result = transitionResult;
            try
            {
                Assert.That(rig.TryInitialize(config, player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                rig.ApplyResidentImmediate();
                yield return WaitFrames(2);
                rig.BeginEnteringObserver(config.CreateOverviewPose());
                var transitionStarted = Time.realtimeSinceStartup;
                var deadline = transitionStarted + config.BlockedHardLimit + 1f;
                while (!result.HasValue && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }
                Assert.That(result.HasValue, Is.True);
                Assert.That(Time.realtimeSinceStartup - transitionStarted, Is.LessThan(config.BlockedHardLimit + 0.35f), "transition hard limit");
                Assert.That(wallCollider.bounds.Contains(cameraObject.transform.position), Is.False, "camera must not finish inside the obstacle");
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(config);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ResidentCameraChoosesNearestObstacleRegardlessOfUnsortedHits()
        {
            var fixture = CreateCollisionFixture(20f);
            try
            {
                AddObstacle(fixture.Root.transform, "NearWall", -7f, new Vector3(20f, 5f, 0.5f));
                AddObstacle(fixture.Root.transform, "MiddleWall", -10f, new Vector3(20f, 5f, 0.5f));
                AddObstacle(fixture.Root.transform, "FarWall", -13f, new Vector3(20f, 5f, 0.5f));
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error),
                    Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(3);
                Assert.That(fixture.Camera.transform.position.z, Is.GreaterThan(-7f));
                Assert.That(fixture.Camera.transform.position.z, Is.LessThan(-5.5f));
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator SaturatedSphereCastFallsBackToCurrentSafePosition()
        {
            var fixture = CreateCollisionFixture(20f);
            try
            {
                var obstacles = new GameObject("Saturation");
                obstacles.transform.SetParent(fixture.CollisionRoot.transform, false);
                for (var index = 0; index < 70; index++)
                {
                    var obstacle = new GameObject("Saturation" + index);
                    obstacle.transform.SetParent(obstacles.transform, false);
                    obstacle.transform.position = new Vector3(0f, 1f, -10f);
                    obstacle.AddComponent<BoxCollider>().size = new Vector3(3f, 4f, 0.25f);
                }

                fixture.Camera.transform.position = new Vector3(0f, 1f, 0f);
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error),
                    Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(2);
                Assert.That(fixture.Camera.transform.position.z, Is.GreaterThanOrEqualTo(-0.01f));
                foreach (var collider in obstacles.GetComponentsInChildren<BoxCollider>(true))
                {
                    Assert.That(collider.bounds.Contains(fixture.Camera.transform.position), Is.False);
                }
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator InitialCameraOverlapRecoversToSafePosition()
        {
            var fixture = CreateCollisionFixture(14f);
            try
            {
                var wall = AddObstacle(fixture.Root.transform, "InitialOverlapWall", -7f,
                    new Vector3(20f, 5f, 0.5f));
                fixture.Camera.transform.position = wall.transform.position;
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error),
                    Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(2);
                Assert.That(wall.GetComponent<BoxCollider>().bounds.Contains(fixture.Camera.transform.position), Is.False);
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        private sealed class CollisionFixture : IDisposable
        {
            public GameObject Root { get; private set; }
            public GameObject Player { get; private set; }
            public GameObject Camera { get; private set; }
            public GameObject CollisionRoot { get; private set; }
            public CameraRigController Rig { get; private set; }
            public CameraSystemConfig Config { get; private set; }

            public static CollisionFixture Create(float distance)
            {
                var root = new GameObject("Village");
                var player = new GameObject("Player");
                player.transform.SetParent(root.transform, false);
                var cameraRoot = new GameObject("Camera");
                cameraRoot.transform.SetParent(root.transform, false);
                var camera = new GameObject("VillageCamera", typeof(Camera));
                camera.transform.SetParent(cameraRoot.transform, false);
                var environment = new GameObject("Environment");
                environment.transform.SetParent(root.transform, false);
                var collision = new GameObject("Collision");
                collision.transform.SetParent(environment.transform, false);
                var largeObstacles = new GameObject("LargeObstacles");
                largeObstacles.transform.SetParent(collision.transform, false);
                var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
                SetPrivateField(config, "residentYaw", 0f);
                SetPrivateField(config, "residentPitch", 0f);
                SetPrivateField(config, "residentDistance", distance);
                var rig = camera.AddComponent<CameraRigController>();
                return new CollisionFixture
                {
                    Root = root,
                    Player = player,
                    Camera = camera,
                    CollisionRoot = largeObstacles,
                    Rig = rig,
                    Config = config
                };
            }

            public void Dispose()
            {
                Object.Destroy(Root);
                Object.Destroy(Config);
            }
        }

        private static GameObject AddObstacle(Transform root, string name, float z, Vector3 size)
        {
            var largeObstacles = root.Find("Environment/Collision/LargeObstacles");
            var obstacle = new GameObject(name);
            obstacle.transform.SetParent(largeObstacles, false);
            obstacle.transform.position = new Vector3(0f, 1f, z);
            obstacle.AddComponent<BoxCollider>().size = size;
            return obstacle;
        }

        private static CollisionFixture CreateCollisionFixture(float distance)
        {
            return CollisionFixture.Create(distance);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing private field " + fieldName + " on " + target.GetType().Name);
            field.SetValue(target, value);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                yield return null;
            }
        }
    }
}
