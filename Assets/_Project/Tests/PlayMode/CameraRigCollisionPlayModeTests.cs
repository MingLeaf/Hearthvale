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

        [UnityTest]
        public IEnumerator ObserverCameraSlidesAlongBuildingWallWithoutEnteringGeometry()
        {
            var fixture = ObserverCollisionFixture.Create(
                new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f),
                new Vector3(0f, 5.5f, -10f),
                new Vector3(80f, 11f, 1f),
                24f);
            try
            {
                var camera = fixture.Camera.transform;
                var input = new ObserverCameraInput(new Vector2(0.8f, 0.8f), false, Vector2.zero, 0f);
                var deadline = Time.realtimeSinceStartup + 4f;
                while (Time.realtimeSinceStartup < deadline && camera.position.z < -11.1f)
                {
                    fixture.Rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Building, camera.position, fixture.Config.CameraCollisionRadius);
                }

                Assert.That(camera.position.z, Is.GreaterThan(-11.3f), "Camera did not approach the blocking wall in time.");
                var wallX = camera.position.x;
                var wallZ = camera.position.z;
                var slideDeadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < slideDeadline && camera.position.x < wallX + 2f)
                {
                    fixture.Rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Building, camera.position, fixture.Config.CameraCollisionRadius);
                }

                Assert.That(camera.position.x, Is.GreaterThan(wallX + 1.2f), "Diagonal input must slide along the blocking wall.");
                Assert.That(camera.position.z, Is.LessThanOrEqualTo(wallZ + 0.45f), "Sliding must not pass through the wall.");
                Assert.That(fixture.Rig.CurrentObserverLift, Is.LessThan(0.1f), "A clear diagonal slide should not require auto-lift.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraLiftsOverBuildingHeadOnAndRecoversRequestedPose()
        {
            var fixture = ObserverCollisionFixture.Create(
                new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f),
                new Vector3(0f, 5.5f, -10f),
                new Vector3(80f, 11f, 1f),
                24f);
            try
            {
                var camera = fixture.Camera.transform;
                var config = fixture.Config;
                var rig = fixture.Rig;
                var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
                var initialPitch = rig.CurrentObserverPose.Pitch;
                var initialDistance = rig.CurrentObserverPose.Distance;
                var startZ = camera.position.z;
                var peakLift = 0f;
                var passedBuilding = false;
                var deadline = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < deadline && !passedBuilding)
                {
                    rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Building, camera.position, config.CameraCollisionRadius);
                    peakLift = Mathf.Max(peakLift, rig.CurrentObserverLift);
                    if (rig.CurrentObserverLift > 0.25f)
                    {
                        Assert.That(rig.CurrentObserverPose.Pitch, Is.EqualTo(initialPitch).Within(0.001f),
                            "Collision lift must not overwrite the requested observer pitch.");
                        Assert.That(rig.CurrentObserverPose.Distance, Is.EqualTo(initialDistance).Within(0.001f),
                            "Collision lift must not overwrite the requested observer distance.");
                    }

                    passedBuilding = camera.position.z > fixture.Building.bounds.max.z + 1.5f;
                }

                Assert.That(passedBuilding, Is.True,
                    $"Camera remained blocked. pos={camera.position:F3}, lift={rig.CurrentObserverLift:F3}.");
                Assert.That(camera.position.z, Is.GreaterThan(startZ + 8f));
                Assert.That(peakLift, Is.GreaterThan(0.5f), "Camera should visibly rise before clearing the roof.");
                Assert.That(peakLift, Is.LessThanOrEqualTo(config.ObserverCollisionLiftMaxHeight + 0.001f));
                Assert.That(rig.CurrentObserverPose.Pitch, Is.EqualTo(initialPitch).Within(0.001f));
                Assert.That(rig.CurrentObserverPose.Distance, Is.EqualTo(initialDistance).Within(0.001f));

                var settleDeadline = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < settleDeadline && rig.CurrentObserverLift > 0.05f)
                {
                    rig.SetObserverInput(default);
                    yield return null;
                    AssertCameraClearOf(fixture.Building, camera.position, config.CameraCollisionRadius);
                }

                Assert.That(rig.CurrentObserverLift, Is.LessThanOrEqualTo(0.05f), "Collision lift should ease back after clearing the building.");

                rig.BeginReturningResident();
                Assert.That(rig.CurrentObserverLift, Is.EqualTo(0f), "Returning to Resident must clear the temporary collision lift.");
                rig.SetStableObserver(rig.CurrentObserverPose);
                Assert.That(rig.CurrentObserverLift, Is.EqualTo(0f), "Re-entering Observer must not inherit an old collision lift.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraHoldsSafePoseWhenBuildingCannotBeClearedWithinLiftLimit()
        {
            var fixture = ObserverCollisionFixture.Create(
                new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f),
                new Vector3(0f, 5.5f, -10f),
                new Vector3(80f, 11f, 1f),
                1f);
            try
            {
                var camera = fixture.Camera.transform;
                var config = fixture.Config;
                var rig = fixture.Rig;
                var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
                var deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Building, camera.position, config.CameraCollisionRadius);
                    Assert.That(rig.CurrentObserverLift, Is.LessThanOrEqualTo(config.ObserverCollisionLiftMaxHeight + 0.001f));
                }

                Assert.That(camera.position.z, Is.LessThan(-10.5f), "Camera must not pass through a building it cannot clear.");
                Assert.That(camera.position.z, Is.GreaterThan(-13f), "Camera should approach the wall but stop safely before it.");
                Assert.That(rig.CurrentObserverLift, Is.LessThanOrEqualTo(1.0001f));
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraHoldsSafePoseWhenCollisionQueryIsSaturated()
        {
            var pose = new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f);
            var fixture = ObserverCollisionFixture.Create(
                pose,
                new Vector3(0f, 5.5f, -10f),
                new Vector3(80f, 11f, 1f),
                24f);
            try
            {
                var buildings = fixture.Root.transform.Find("Environment/Collision/Buildings");
                var saturatedRoot = new GameObject("SaturatedObstacles");
                saturatedRoot.transform.SetParent(buildings, false);
                var forward = pose.Rotation * Vector3.forward;
                forward.y = 0f;
                forward.Normalize();
                var obstacleCenter = pose.CameraPosition + forward * 2f;
                var boxes = new Collider[70];
                for (var index = 0; index < boxes.Length; index++)
                {
                    var obstacle = new GameObject("SaturatedBox" + index);
                    obstacle.transform.SetParent(saturatedRoot.transform, false);
                    obstacle.transform.position = obstacleCenter + new Vector3(index * 0.001f, 0f, 0f);
                    var box = obstacle.AddComponent<BoxCollider>();
                    box.size = new Vector3(0.2f, 0.2f, 0.2f);
                    boxes[index] = box;
                }

                Physics.SyncTransforms();
                var camera = fixture.Camera.transform;
                var config = fixture.Config;
                var rig = fixture.Rig;
                var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
                var deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Building, camera.position, config.CameraCollisionRadius);
                    for (var index = 0; index < boxes.Length; index++)
                    {
                        Assert.That(boxes[index].bounds.Contains(camera.position), Is.False,
                            $"Saturated query camera must not enter obstacle {index}.");
                    }
                }

                Assert.That(camera.position.z, Is.LessThan(obstacleCenter.z - 0.25f),
                    "Camera must stop before saturated obstacles rather than passing through them.");
                Assert.That(rig.CurrentObserverLift, Is.EqualTo(0f),
                    "A saturated query has no reliable normal/top and must not invent an auto-lift.");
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

        private sealed class ObserverCollisionFixture : IDisposable
        {
            public GameObject Root { get; private set; }
            public GameObject Camera { get; private set; }
            public CameraRigController Rig { get; private set; }
            public CameraSystemConfig Config { get; private set; }
            public BoxCollider Building { get; private set; }

            public static ObserverCollisionFixture Create(
                ObserverCameraPose pose,
                Vector3 buildingCenter,
                Vector3 buildingSize,
                float liftMaxHeight)
            {
                var root = new GameObject("Village");
                var player = new GameObject("Player");
                player.transform.SetParent(root.transform, false);
                var cameraRoot = new GameObject("Camera");
                cameraRoot.transform.SetParent(root.transform, false);
                var cameraObject = new GameObject("VillageCamera", typeof(Camera));
                cameraObject.transform.SetParent(cameraRoot.transform, false);

                var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
                SetPrivateField(config, "residentYaw", 0f);
                SetPrivateField(config, "residentPitch", 0f);
                SetPrivateField(config, "residentDistance", 14f);
                SetPrivateField(config, "observerCollisionLiftMaxHeight", liftMaxHeight);
                SetPrivateField(config, "observerCollisionLiftSmoothTime", 0.14f);

                var environment = new GameObject("Environment");
                environment.transform.SetParent(root.transform, false);
                var collision = new GameObject("Collision");
                collision.transform.SetParent(environment.transform, false);
                var buildings = new GameObject("Buildings");
                buildings.transform.SetParent(collision.transform, false);
                var buildingObject = new GameObject("TestBuilding");
                buildingObject.transform.SetParent(buildings.transform, false);
                buildingObject.transform.position = buildingCenter;
                var building = buildingObject.AddComponent<BoxCollider>();
                building.size = buildingSize;

                var rig = cameraObject.AddComponent<CameraRigController>();
                Assert.That(rig.TryInitialize(config, player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                rig.SetStableObserver(pose);
                cameraObject.transform.position = pose.CameraPosition;
                cameraObject.transform.rotation = pose.Rotation;
                Physics.SyncTransforms();

                return new ObserverCollisionFixture
                {
                    Root = root,
                    Camera = cameraObject,
                    Rig = rig,
                    Config = config,
                    Building = building
                };
            }

            public void Dispose()
            {
                Object.Destroy(Root);
                Object.Destroy(Config);
            }
        }

        private static void AssertCameraClearOf(Collider obstacle, Vector3 cameraPosition, float collisionRadius)
        {
            Assert.That(obstacle.bounds.Contains(cameraPosition), Is.False,
                $"Camera entered obstacle bounds at {cameraPosition:F3}.");
            var closest = obstacle.ClosestPoint(cameraPosition);
            Assert.That(Vector3.Distance(closest, cameraPosition), Is.GreaterThan(collisionRadius - 0.02f),
                $"Camera sphere penetrated obstacle at {cameraPosition:F3}; closest={closest:F3}, radius={collisionRadius:F3}.");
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
