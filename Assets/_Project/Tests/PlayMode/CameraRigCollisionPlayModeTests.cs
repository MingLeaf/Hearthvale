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
    // Migrated for phase3-camera-occlusion-pass-through: buildings/trees/props/large obstacles/bridges
    // are pass-through; only Ground/Cliffs/**map bounds** still constrain geometry. Safety assertions
    // (no penetration of retained geometry, hard-limit, saturation fallback, overlap recovery, slide,
    // and ignoring triggers/proxies) are preserved using Cliffs as the retained blocker.
    public sealed class CameraRigCollisionPlayModeTests
    {
        [UnityTest]
        public IEnumerator ResidentCameraStillAvoidsCliffAndSmoothlyRecovers()
        {
            var fixture = ResidentFixture.Create(20f);
            try
            {
                AddBlocker(fixture.Root.transform, "Cliffs", "CliffWall", new Vector3(0f, 1.15f, -7f),
                    new Vector3(4f, 4f, 0.5f));
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(3);
                Assert.That(fixture.Camera.transform.position.z, Is.GreaterThan(-7f));
                Assert.That(fixture.Camera.transform.position.z, Is.LessThan(-5.5f));

                Object.Destroy(fixture.Root.transform.Find("Environment/Collision/Cliffs/CliffWall").gameObject);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(1.5f);
                Assert.That(fixture.Camera.transform.position.z, Is.LessThan(-11f), "camera smoothly recovers beyond the blocked distance");
                Assert.That(fixture.Camera.transform.position.z, Is.GreaterThanOrEqualTo(-20.1f), "camera remains inside the configured follow distance");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ResidentCameraPassesThroughBuildingTreePropsAndBridges()
        {
            var fixture = ResidentFixture.Create(20f);
            try
            {
                AddBlocker(fixture.Root.transform, "Buildings", "BuildingWall", new Vector3(0f, 2f, -7f), new Vector3(6f, 4f, 0.5f));
                AddBlocker(fixture.Root.transform, "Trees", "TreeTrunk", new Vector3(0f, 2f, -9f), new Vector3(1f, 4f, 1f));
                AddBlocker(fixture.Root.transform, "Props", "Barrel", new Vector3(0f, 1f, -11f), new Vector3(1f, 2f, 1f));
                AddBlocker(fixture.Root.transform, "LargeObstacles", "BigRock", new Vector3(0f, 2f, -13f), new Vector3(4f, 4f, 1f));
                AddBlocker(fixture.Root.transform, "Bridges", "BridgeDeck", new Vector3(0f, 1f, -15f), new Vector3(4f, 1f, 3f));
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(4);
                // Full follow distance is retained: buildings/trees/props/large obstacles/bridges never pull in.
                Assert.That(fixture.Camera.transform.position.z, Is.LessThan(-13.5f),
                    "resident spring arm must pass through fadeable occluders at full distance");
            }
            finally
            {
                fixture.Dispose();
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
        public IEnumerator ResidentCameraChoosesNearestCliffRegardlessOfUnsortedHits()
        {
            var fixture = ResidentFixture.Create(20f);
            try
            {
                AddBlocker(fixture.Root.transform, "Cliffs", "NearCliff", new Vector3(0f, 1f, -7f), new Vector3(20f, 5f, 0.5f));
                AddBlocker(fixture.Root.transform, "Cliffs", "MiddleCliff", new Vector3(0f, 1f, -10f), new Vector3(20f, 5f, 0.5f));
                AddBlocker(fixture.Root.transform, "Cliffs", "FarCliff", new Vector3(0f, 1f, -13f), new Vector3(20f, 5f, 0.5f));
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error), Is.True, error);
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
        public IEnumerator SaturatedCliffQueryFallsBackToCurrentSafePosition()
        {
            var fixture = ResidentFixture.Create(20f);
            try
            {
                var cliffs = fixture.Root.transform.Find("Environment/Collision/Cliffs");
                for (var index = 0; index < 70; index++)
                {
                    var obstacle = new GameObject("Saturation" + index);
                    obstacle.transform.SetParent(cliffs, false);
                    obstacle.transform.position = new Vector3(0f, 1f, -10f);
                    obstacle.AddComponent<BoxCollider>().size = new Vector3(3f, 4f, 0.25f);
                }

                fixture.Camera.transform.position = new Vector3(0f, 1f, 0f);
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(2);
                Assert.That(fixture.Camera.transform.position.z, Is.GreaterThanOrEqualTo(-0.01f));
                foreach (var collider in cliffs.GetComponentsInChildren<BoxCollider>(true))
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
        public IEnumerator InitialCliffOverlapRecoversToSafePosition()
        {
            var fixture = ResidentFixture.Create(14f);
            try
            {
                var wall = AddBlocker(fixture.Root.transform, "Cliffs", "InitialOverlapCliff",
                    new Vector3(0f, 1f, -7f), new Vector3(20f, 5f, 0.5f));
                fixture.Camera.transform.position = wall.transform.position;
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error), Is.True, error);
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
        public IEnumerator ObstructedTransitionByCliffTerminatesSafelyWithinHardLimit()
        {
            var fixture = ResidentFixture.Create(20f);
            try
            {
                SetPrivateField(fixture.Config, "transitionDuration", 0.1f);
                SetPrivateField(fixture.Config, "blockedHardLimit", 0.3f);
                SetPrivateField(fixture.Config, "observerOverviewPivot", new Vector3(0f, 40f, -100f));
                SetPrivateField(fixture.Config, "observerOverviewPitch", 70f);
                SetPrivateField(fixture.Config, "observerOverviewDistance", 220f);
                var wall = AddBlocker(fixture.Root.transform, "Cliffs", "TransitionCliff",
                    new Vector3(0f, 50f, -50f), new Vector3(400f, 300f, 1f));

                CameraTransitionResult? result = null;
                fixture.Rig.TransitionFinished += transitionResult => result = transitionResult;
                Assert.That(fixture.Rig.TryInitialize(fixture.Config, fixture.Player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                fixture.Rig.ApplyResidentImmediate();
                yield return WaitFrames(2);
                fixture.Rig.BeginEnteringObserver(fixture.Config.CreateOverviewPose());
                var transitionStarted = Time.realtimeSinceStartup;
                var deadline = transitionStarted + 2f;
                while (!result.HasValue && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Assert.That(result.HasValue, Is.True);
                Assert.That(Time.realtimeSinceStartup - transitionStarted, Is.LessThan(2.3f), "transition terminates within hard limit + margin");
                Assert.That(wall.GetComponent<BoxCollider>().bounds.Contains(fixture.Camera.transform.position), Is.False,
                    "camera must not finish inside a retained cliff");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraPassesThroughBuildingWithoutLifting()
        {
            var fixture = ObserverFixture.Create(new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f),
                "Buildings", new Vector3(0f, 5.5f, -10f), new Vector3(80f, 11f, 1f));
            try
            {
                var camera = fixture.Camera.transform;
                var rig = fixture.Rig;
                var initialPitch = rig.CurrentObserverPose.Pitch;
                var initialDistance = rig.CurrentObserverPose.Distance;
                var building = fixture.Blocker;
                var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
                var passed = false;
                var deadline = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < deadline && !passed)
                {
                    rig.SetObserverInput(input);
                    yield return null;
                    Assert.That(rig.CurrentObserverLift, Is.EqualTo(0f).Within(0.001f), "observer must not lift over a building");
                    Assert.That(rig.CurrentObserverPose.Pitch, Is.EqualTo(initialPitch).Within(0.001f));
                    Assert.That(rig.CurrentObserverPose.Distance, Is.EqualTo(initialDistance).Within(0.001f));
                    passed = camera.position.z > building.bounds.max.z + 1.5f;
                }

                Assert.That(passed, Is.True, $"Observer camera should pass through the building. pos={camera.position:F3}");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraSlidesAlongCliffWithoutEnteringGeometry()
        {
            var fixture = ObserverFixture.Create(new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f),
                "Cliffs", new Vector3(0f, 5.5f, -10f), new Vector3(80f, 11f, 1f));
            try
            {
                var camera = fixture.Camera.transform;
                var input = new ObserverCameraInput(new Vector2(0.8f, 0.8f), false, Vector2.zero, 0f);
                var deadline = Time.realtimeSinceStartup + 4f;
                while (Time.realtimeSinceStartup < deadline && camera.position.z < -11.1f)
                {
                    fixture.Rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Blocker, camera.position, fixture.Config.CameraCollisionRadius);
                }

                Assert.That(camera.position.z, Is.GreaterThan(-11.3f), "Camera did not approach the blocking cliff in time.");
                var wallX = camera.position.x;
                var wallZ = camera.position.z;
                var slideDeadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < slideDeadline && camera.position.x < wallX + 2f)
                {
                    fixture.Rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Blocker, camera.position, fixture.Config.CameraCollisionRadius);
                }

                Assert.That(camera.position.x, Is.GreaterThan(wallX + 1.2f), "Diagonal input must slide along the blocking cliff.");
                Assert.That(camera.position.z, Is.LessThanOrEqualTo(wallZ + 0.45f), "Sliding must not pass through the cliff.");
                Assert.That(fixture.Rig.CurrentObserverLift, Is.LessThan(0.1f), "No auto-lift should occur.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraHoldsSafePoseAgainstCliff()
        {
            var fixture = ObserverFixture.Create(new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f),
                "Cliffs", new Vector3(0f, 5.5f, -10f), new Vector3(80f, 11f, 1f));
            try
            {
                var camera = fixture.Camera.transform;
                var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
                var deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    fixture.Rig.SetObserverInput(input);
                    yield return null;
                    AssertCameraClearOf(fixture.Blocker, camera.position, fixture.Config.CameraCollisionRadius);
                    Assert.That(fixture.Rig.CurrentObserverLift, Is.EqualTo(0f).Within(0.001f));
                }

                Assert.That(camera.position.z, Is.LessThan(-10.5f), "Camera must not pass through a cliff it cannot clear.");
                Assert.That(camera.position.z, Is.GreaterThan(-13f), "Camera should approach the cliff but stop safely before it.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ObserverCameraHoldsSafePoseWhenCliffQueryIsSaturated()
        {
            var pose = new ObserverCameraPose(new Vector3(0f, 1.5f, 0f), 0f, 25f, 20f);
            var fixture = ObserverFixture.Create(pose, "Cliffs", new Vector3(0f, 5.5f, -40f), new Vector3(80f, 11f, 1f));
            try
            {
                var cliffs = fixture.Root.transform.Find("Environment/Collision/Cliffs");
                var saturatedRoot = new GameObject("SaturatedCliffs");
                saturatedRoot.transform.SetParent(cliffs, false);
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
                var input = new ObserverCameraInput(Vector2.up, false, Vector2.zero, 0f);
                var deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    fixture.Rig.SetObserverInput(input);
                    yield return null;
                    for (var index = 0; index < boxes.Length; index++)
                    {
                        Assert.That(boxes[index].bounds.Contains(camera.position), Is.False,
                            $"Saturated query camera must not enter cliff obstacle {index}.");
                    }
                }

                Assert.That(fixture.Rig.CurrentObserverLift, Is.EqualTo(0f),
                    "A saturated query must not invent an auto-lift.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        private sealed class ResidentFixture : IDisposable
        {
            public GameObject Root { get; private set; }
            public GameObject Player { get; private set; }
            public GameObject Camera { get; private set; }
            public CameraRigController Rig { get; private set; }
            public CameraSystemConfig Config { get; private set; }

            public static ResidentFixture Create(float distance)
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
                foreach (var group in new[] { "Cliffs", "Buildings", "Trees", "Props", "LargeObstacles", "Bridges" })
                {
                    new GameObject(group).transform.SetParent(collision.transform, false);
                }

                var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
                SetPrivateField(config, "residentYaw", 0f);
                SetPrivateField(config, "residentPitch", 0f);
                SetPrivateField(config, "residentDistance", distance);
                var rig = camera.AddComponent<CameraRigController>();
                return new ResidentFixture { Root = root, Player = player, Camera = camera, Rig = rig, Config = config };
            }

            public void Dispose()
            {
                Object.Destroy(Root);
                Object.Destroy(Config);
            }
        }

        private sealed class ObserverFixture : IDisposable
        {
            public GameObject Root { get; private set; }
            public GameObject Camera { get; private set; }
            public CameraRigController Rig { get; private set; }
            public CameraSystemConfig Config { get; private set; }
            public BoxCollider Blocker { get; private set; }

            public static ObserverFixture Create(ObserverCameraPose pose, string group, Vector3 center, Vector3 size)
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

                var environment = new GameObject("Environment");
                environment.transform.SetParent(root.transform, false);
                var collision = new GameObject("Collision");
                collision.transform.SetParent(environment.transform, false);
                var groupObject = new GameObject(group);
                groupObject.transform.SetParent(collision.transform, false);
                var blockerObject = new GameObject("TestBlocker");
                blockerObject.transform.SetParent(groupObject.transform, false);
                blockerObject.transform.position = center;
                var blocker = blockerObject.AddComponent<BoxCollider>();
                blocker.size = size;

                var rig = cameraObject.AddComponent<CameraRigController>();
                Assert.That(rig.TryInitialize(config, player.transform, out var error), Is.True, error);
                Physics.SyncTransforms();
                rig.SetStableObserver(pose);
                cameraObject.transform.position = pose.CameraPosition;
                cameraObject.transform.rotation = pose.Rotation;
                Physics.SyncTransforms();

                return new ObserverFixture { Root = root, Camera = cameraObject, Rig = rig, Config = config, Blocker = blocker };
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

        private static GameObject AddBlocker(Transform root, string group, string name, Vector3 position, Vector3 size)
        {
            var parent = root.Find("Environment/Collision/" + group);
            var obstacle = new GameObject(name);
            obstacle.transform.SetParent(parent, false);
            obstacle.transform.position = position;
            obstacle.AddComponent<BoxCollider>().size = size;
            return obstacle;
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