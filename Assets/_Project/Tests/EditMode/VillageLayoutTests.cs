using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Editor.VillageReplacement;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageLayoutTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string VillageSceneGuid = "48d50c9e36743b5478872439d8aacf31";
        private const string AuthorFbxPath =
            "Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx";
        private const string AuthorDemoScenePath =
            "Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity";

        private static readonly string[] LandmarkAreas =
        {
            "Market",
            "Farm",
            "Smithy",
            "Tavern",
            "Residences"
        };

        private static readonly string[] ApprovedAnchorPaths =
        {
            "Village/Landmarks/Farm/Anchors/FarmHouseEntrance",
            "Village/Landmarks/Farm/Anchors/FarmStableEntrance",
            "Village/Landmarks/Farm/Anchors/FarmFieldWork",
            "Village/Landmarks/Market/Anchors/MarketBonfire",
            "Village/Landmarks/Market/Anchors/MarketStall01",
            "Village/Landmarks/Market/Anchors/MarketStall02",
            "Village/Landmarks/Market/Anchors/MarketStall03",
            "Village/Landmarks/Market/Anchors/MarketStall04",
            "Village/Landmarks/Market/Anchors/MarketWell",
            "Village/Landmarks/Residences/Anchors/ResidenceEntranceA",
            "Village/Landmarks/Residences/Anchors/ResidenceEntranceB",
            "Village/Landmarks/Residences/Anchors/ResidenceEntranceC",
            "Village/Landmarks/Smithy/Anchors/SmithyAnvilWork",
            "Village/Landmarks/Smithy/Anchors/SmithyEntrance",
            "Village/Landmarks/Smithy/Anchors/SmithyWorkbenchWork",
            "Village/Landmarks/Tavern/Anchors/TavernEntrance",
            "Village/Landmarks/Tavern/Anchors/TavernTable01",
            "Village/Landmarks/Tavern/Anchors/TavernTable02",
            "Village/Landmarks/Tavern/Anchors/TavernKeeperPost",
            "Village/Landmarks/Tavern/Anchors/TavernKeeperDoor",
            "Village/Environment/Woodland/Anchors/WoodlandEdgeWork"
        };

        private Scene scene;
        private bool openedByTest;
        private SceneStateSnapshot sceneBaseline;

        [SetUp]
        public void OpenVillageAdditively()
        {
            sceneBaseline = SceneStateSnapshot.Capture();
            sceneBaseline.AssertSafeForAdditiveIsolation(nameof(VillageLayoutTests));

            var existing = SceneManager.GetSceneByPath(VillageScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                scene = existing;
                openedByTest = false;
                return;
            }

            scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
            openedByTest = true;
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
        }

        [TearDown]
        public void CloseVillageIfOpenedByTest()
        {
            try
            {
                if (openedByTest && scene.IsValid() && scene.isLoaded)
                {
                    Assert.That(EditorSceneManager.CloseScene(scene, true), Is.True);
                }
            }
            finally
            {
                sceneBaseline.RestoreActiveScene();
                sceneBaseline.AssertRestored(nameof(VillageLayoutTests));
            }
        }

        [Test]
        public void FormalSceneHasOneApprovedAuthorFullScene()
        {
            var root = GetVillageRoot();
            var fullScene = RequiredTransform(root, VillageReplacementSpatialInstaller.FullScenePath);
            var nearestPrefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(fullScene.gameObject);
            TestContext.WriteLine(
                "LAYOUT_DIAGNOSTIC fullScene=" + DescribeTransform(fullScene, root) +
                "; isPrefabInstance=" + PrefabUtility.IsPartOfPrefabInstance(fullScene.gameObject) +
                "; nearestPrefabPath=" + nearestPrefabPath);
            Assert.That(
                PrefabUtility.IsPartOfPrefabInstance(fullScene.gameObject),
                Is.True,
                "FullScene must be a prefab instance. " + DescribeTransform(fullScene, root));
            Assert.That(
                nearestPrefabPath,
                Is.EqualTo(AuthorFbxPath),
                "FullScene must use the approved author FBX. actual=" + nearestPrefabPath);

            var allFullScenePaths = root.GetComponentsInChildren<Transform>(true)
                .Where(transform => string.Equals(transform.name, "FullScene", StringComparison.Ordinal))
                .Select(transform => GetPath(transform, root))
                .ToArray();
            Assert.That(
                allFullScenePaths,
                Is.EquivalentTo(new[] { VillageReplacementSpatialInstaller.FullScenePath }),
                "Unexpected FullScene instances. actual=[" + string.Join(", ", allFullScenePaths) + "]");
            var actualGuid = AssetDatabase.AssetPathToGUID(VillageScenePath);
            Assert.That(actualGuid, Is.EqualTo(VillageSceneGuid), "Formal scene GUID changed. actual=" + actualGuid);

            var dependencies = AssetDatabase.GetDependencies(VillageScenePath, true);
            var dependencySummary = string.Join(", ", dependencies.Where(path =>
                string.Equals(path, AuthorFbxPath, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(path, AuthorDemoScenePath, StringComparison.OrdinalIgnoreCase)));
            Assert.That(
                dependencies,
                Does.Contain(AuthorFbxPath),
                "Formal scene is missing the author FBX dependency. matchingDependencies=[" + dependencySummary + "]");
            Assert.That(
                dependencies,
                Does.Not.Contain(AuthorDemoScenePath),
                "Formal scene must not depend on the author Demo Scene. matchingDependencies=[" + dependencySummary + "]");
        }

        [Test]
        public void RequiredRegionsWoodlandAndSpawnExist()
        {
            var root = GetVillageRoot();
            var landmarks = RequiredTransform(root, VillageReplacementSpatialInstaller.LandmarksPath);
            AssertOnlyTransform(landmarks.gameObject, VillageReplacementSpatialInstaller.LandmarksPath);
            var landmarkChildren = DirectChildNames(landmarks);
            Assert.That(
                landmarkChildren,
                Is.EquivalentTo(LandmarkAreas),
                "Landmarks children. actual=[" + string.Join(", ", landmarkChildren) + "]");

            foreach (var area in LandmarkAreas)
            {
                var areaPath = VillageReplacementSpatialInstaller.LandmarksPath + "/" + area;
                var areaTransform = RequiredTransform(root, areaPath);
                AssertOnlyTransform(areaTransform.gameObject, areaPath);
                var areaChildren = DirectChildNames(areaTransform);
                var expectedChildren = area == "Market" || area == "Tavern"
                    ? new[] { "Anchors", "Collision", "Art" }
                    : new[] { "Anchors", "Collision" };
                Assert.That(
                    areaChildren,
                    Is.EquivalentTo(expectedChildren),
                    areaPath + " children. actual=[" + string.Join(", ", areaChildren) + "]");
                AssertOnlyTransform(RequiredTransform(root, areaPath + "/Anchors").gameObject, areaPath + "/Anchors");
                AssertOnlyTransform(RequiredTransform(root, areaPath + "/Collision").gameObject, areaPath + "/Collision");
            }

            var woodland = RequiredTransform(root, VillageReplacementSpatialInstaller.WoodlandPath);
            AssertOnlyTransform(woodland.gameObject, VillageReplacementSpatialInstaller.WoodlandPath);
            Assert.That(
                DirectChildNames(woodland),
                Is.EquivalentTo(new[] { "Anchors", "Collision" }),
                woodland.name + " children. actual=[" + string.Join(", ", DirectChildNames(woodland)) + "]");
            var woodlandCollision = RequiredTransform(
                root,
                VillageReplacementSpatialInstaller.WoodlandPath + "/Collision");
            AssertOnlyTransform(woodlandCollision.gameObject, VillageReplacementSpatialInstaller.WoodlandPath + "/Collision");
            Assert.That(
                DirectChildNames(woodlandCollision),
                Is.EquivalentTo(new[] { "Trees", "Cliffs" }),
                VillageReplacementSpatialInstaller.WoodlandPath + "/Collision children.");

            var spawnRoot = RequiredTransform(root, VillageReplacementSpatialInstaller.SpawnPath);
            AssertOnlyTransform(spawnRoot.gameObject, VillageReplacementSpatialInstaller.SpawnPath);
            var spawnChildren = DirectChildNames(spawnRoot);
            Assert.That(
                spawnChildren,
                Is.EquivalentTo(new[] { "PlayerSpawn" }),
                "Spawn children. actual=[" + string.Join(", ", spawnChildren) + "]");
            RequiredTransform(root, VillageReplacementSpatialInstaller.PlayerSpawnPath);
        }

        [Test]
        public void ExactlyTwentyOneApprovedAnchorsUseStablePaths()
        {
            var root = GetVillageRoot();
            var actualPaths = LandmarkAreas
                .Select(area => RequiredTransform(
                    root,
                    VillageReplacementSpatialInstaller.LandmarksPath + "/" + area + "/Anchors"))
                .SelectMany(container => container.Cast<Transform>())
                .Select(anchor => GetPath(anchor, root))
                .Concat(RequiredTransform(root, VillageReplacementSpatialInstaller.WoodlandPath + "/Anchors")
                    .Cast<Transform>()
                    .Select(anchor => GetPath(anchor, root)))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            var expectedPaths = ApprovedAnchorPaths.OrderBy(path => path, StringComparer.Ordinal).ToArray();

            Assert.That(actualPaths.Length, Is.EqualTo(21),
                "Anchor count. actual=[" + string.Join(", ", actualPaths) + "]");
            Assert.That(
                actualPaths,
                Is.EqualTo(expectedPaths),
                "Anchor paths differ. missing=[" +
                string.Join(", ", expectedPaths.Except(actualPaths, StringComparer.Ordinal)) +
                "]; unexpected=[" +
                string.Join(", ", actualPaths.Except(expectedPaths, StringComparer.Ordinal)) + "]");
        }

        [Test]
        public void AnchorsArePlainTransformsInsideTheirApprovedArea()
        {
            var root = GetVillageRoot();
            foreach (var anchorPath in ApprovedAnchorPaths)
            {
                var anchor = RequiredTransform(root, anchorPath);
                AssertOnlyTransform(anchor.gameObject, anchorPath);
                Assert.That(anchor.childCount, Is.Zero, anchorPath);
                Assert.That(anchor.GetComponent<Collider>(), Is.Null, anchorPath);
                Assert.That(anchor.GetComponent<Rigidbody>(), Is.Null, anchorPath);
                Assert.That(anchor.GetComponents<MonoBehaviour>(), Is.Empty, anchorPath);

                var area = anchorPath.Contains("/Woodland/", StringComparison.Ordinal) ? "Woodland" : anchorPath.Split('/')[2];
                var bounds = VillageReplacementSpatialInstaller.GetRegionBounds(area);
                var boundedPosition = new Vector3(anchor.position.x, bounds.center.y, anchor.position.z);
                Assert.That(
                    bounds.Contains(boundedPosition),
                    Is.True,
                    anchorPath + " must remain inside its approved region bounds. worldPosition=" +
                    FormatVector(anchor.position) + "; boundedPosition=" + FormatVector(boundedPosition) +
                    "; boundsCenter=" + FormatVector(bounds.center) + "; boundsSize=" + FormatVector(bounds.size) +
                    "; boundsMin=" + FormatVector(bounds.min) + "; boundsMax=" + FormatVector(bounds.max) +
                    "; details=" + DescribeTransform(anchor, root));
            }
        }

        [Test]
        public void PlayerSpawnIsAPlainTransformBeforePlayerController()
        {
            var root = GetVillageRoot();
            var spawn = RequiredTransform(root, VillageReplacementSpatialInstaller.PlayerSpawnPath);
            AssertOnlyTransform(spawn.gameObject, VillageReplacementSpatialInstaller.PlayerSpawnPath);
            var spawnDetails = DescribeTransform(spawn, root);
            Assert.That(spawn.childCount, Is.Zero, "PlayerSpawn must not have children. " + spawnDetails);
            Assert.That(
                spawn.GetComponent<CharacterController>(),
                Is.Null,
                "PlayerSpawn must not have a CharacterController. " + spawnDetails);
            Assert.That(spawn.GetComponent<Collider>(), Is.Null, "PlayerSpawn must not have a Collider. " + spawnDetails);
            Assert.That(spawn.GetComponent<Rigidbody>(), Is.Null, "PlayerSpawn must not have a Rigidbody. " + spawnDetails);
            Assert.That(
                spawn.GetComponents<MonoBehaviour>(),
                Is.Empty,
                "PlayerSpawn must not have MonoBehaviours. " + spawnDetails);
        }

        [Test]
        public void AuthorCollidersAreDisabledAndProjectCollisionHierarchyIsOwned()
        {
            var root = GetVillageRoot();
            var fullScene = RequiredTransform(root, VillageReplacementSpatialInstaller.FullScenePath);
            var authorColliders = fullScene.GetComponentsInChildren<Collider>(true);
            Assert.That(authorColliders.Length, Is.EqualTo(1173),
                "Approved author FBX Collider inventory changed.");
            Assert.That(authorColliders.Where(collider => collider.enabled), Is.Empty,
                "All author FBX Colliders must be disabled on the formal prefab instance.");

            var environmentCollision = RequiredTransform(root, VillageReplacementSpatialInstaller.EnvironmentCollisionPath);
            AssertOnlyTransform(environmentCollision.gameObject, VillageReplacementSpatialInstaller.EnvironmentCollisionPath);
            Assert.That(
                DirectChildNames(environmentCollision),
                Is.EquivalentTo(new[] { "Ground", "Paths", "Bridges", "Water", "Cliffs", "Trees", "LargeObstacles" }),
                VillageReplacementSpatialInstaller.EnvironmentCollisionPath + " children.");
            var cliffRoot = RequiredTransform(
                root,
                VillageReplacementSpatialInstaller.EnvironmentCollisionPath + "/Cliffs");
            var cliffColliders = cliffRoot.GetComponentsInChildren<Collider>(true);
            Assert.That(cliffColliders.Length, Is.EqualTo(66),
                "Replacement collision hierarchy must contain all 66 authored cliff proxies.");
            Assert.That(cliffColliders, Is.All.TypeOf<MeshCollider>(),
                "Cliffs must use non-convex MeshCollider proxies instead of AABB boxes.");
            Assert.That(cliffColliders.Cast<MeshCollider>().All(collider => !collider.convex),
                "Cliff MeshColliders must remain non-convex static geometry.");
            var largeObstacles = RequiredTransform(
                root,
                VillageReplacementSpatialInstaller.EnvironmentCollisionPath + "/LargeObstacles");
            var rockColliders = largeObstacles.GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.name.StartsWith("rock.", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            Assert.That(rockColliders.Length, Is.GreaterThan(0),
                "Large authored rocks should become gameplay obstacles.");
            Assert.That(rockColliders, Is.All.TypeOf<MeshCollider>(),
                "Medium/large rocks must use exact non-convex MeshCollider proxies.");
            Assert.That(rockColliders.Cast<MeshCollider>().All(collider => !collider.convex),
                "Rock MeshColliders must remain non-convex static geometry.");
            Assert.That(rockColliders.Any(collider => collider.name == "rock.012.321"), Is.False,
                "Small decorative rock.012.321 must not block FarmStableEntrance.");
            var buildingColliders = LandmarkAreas
                .SelectMany(area => RequiredTransform(root, VillageReplacementSpatialInstaller.GetCollisionPath(area) + "/Buildings")
                    .GetComponentsInChildren<Collider>(true))
                .Where(collider => collider.name.StartsWith("Plane.", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            Assert.That(buildingColliders.Length, Is.GreaterThan(0),
                "Authored buildings should have project-owned collision proxies.");
            Assert.That(buildingColliders.All(collider => collider is MeshCollider || collider is BoxCollider),
                "Authored buildings must use non-convex MeshCollider proxies or reviewed manual BoxCollider replacements.");
            Assert.That(buildingColliders.OfType<MeshCollider>().All(collider => !collider.convex && collider.sharedMesh != null),
                "Building MeshColliders must remain non-convex static geometry with a valid mesh.");
            foreach (var group in buildingColliders.GroupBy(collider => collider.transform))
            {
                var enabled = group.Where(collider => collider.enabled).ToArray();
                Assert.That(enabled, Is.Not.Empty,
                    "Every authored building proxy must expose at least one enabled Collider: " + group.Key.name);
                Assert.That(enabled.All(collider => collider is BoxCollider ||
                                                  (collider is MeshCollider mesh && !mesh.convex && mesh.sharedMesh != null)),
                    "Every enabled building proxy Collider must be a non-convex MeshCollider or reviewed BoxCollider: " + group.Key.name);
                foreach (var disabled in group.Where(collider => !collider.enabled))
                {
                    Assert.That(VillageReplacementSpatialInstaller.IsRetiredLegacyMeshProxy(disabled), Is.True,
                        "A disabled building Collider is only allowed as a retired legacy MeshCollider replaced by enabled BoxColliders: " +
                        disabled.GetType().Name + " on " + group.Key.name);
                }
            }

            foreach (var area in LandmarkAreas)
            {
                var collisionPath = VillageReplacementSpatialInstaller.GetCollisionPath(area);
                var collision = RequiredTransform(root, collisionPath);
                AssertOnlyTransform(collision.gameObject, collisionPath);
                Assert.That(
                    DirectChildNames(collision),
                    Is.EquivalentTo(new[] { "Buildings", "Props" }),
                    collisionPath + " children.");
            }

            var boundary = RequiredTransform(root, VillageReplacementSpatialInstaller.SafetyBoundaryPath);
            AssertOnlyTransform(boundary.gameObject, VillageReplacementSpatialInstaller.SafetyBoundaryPath);
            Assert.That(
                DirectChildNames(boundary),
                Is.EquivalentTo(new[] { "North", "South", "East", "West" }),
                VillageReplacementSpatialInstaller.SafetyBoundaryPath + " children.");

            var projectColliders = environmentCollision.GetComponentsInChildren<Collider>(true)
                .Concat(LandmarkAreas.SelectMany(area => RequiredTransform(
                    root,
                    VillageReplacementSpatialInstaller.GetCollisionPath(area)).GetComponentsInChildren<Collider>(true)))
                .Concat(boundary.GetComponentsInChildren<Collider>(true))
                .ToArray();
            Assert.That(projectColliders.Length, Is.GreaterThan(0), "Project collision proxies are missing.");

            foreach (var collider in projectColliders)
            {
                if (VillageReplacementSpatialInstaller.IsRetiredLegacyMeshProxy(collider))
                {
                    continue;
                }

                var path = GetPath(collider.transform, root);
                Assert.That(collider.enabled, Is.True, path + " must be enabled.");
                Assert.That(collider.isTrigger, Is.False, path + " must not be a Trigger.");
                Assert.That(collider.GetComponent<Renderer>(), Is.Null, path + " must not own a Renderer.");
                Assert.That(collider.GetComponent<Rigidbody>(), Is.Null, path + " must not own a Rigidbody.");
                Assert.That(collider.GetComponents<MonoBehaviour>(), Is.Empty, path + " must not own runtime scripts.");

                var components = collider.GetComponents<Component>();
                Assert.That(components.All(component => component != null), Is.True, path + " has a Missing Script.");
                Assert.That(components.All(component =>
                        component is Transform ||
                        component is BoxCollider ||
                        component is CapsuleCollider ||
                        component is MeshFilter ||
                        component is MeshCollider),
                    Is.True,
                    path + " components. actual=[" + string.Join(", ", components.Select(component => component.GetType().Name)) + "]");

                if (collider is MeshCollider meshCollider)
                {
                    Assert.That(meshCollider.convex, Is.False, path + " must remain a static MeshCollider.");
                    Assert.That(meshCollider.sharedMesh, Is.Not.Null, path + " is missing its static mesh.");
                    Assert.That(collider.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null, path + " is missing its MeshFilter mesh.");
                }
            }
        }

        [Test]
        public void SafetyBoundaryMatchesApprovedManualMountainCover()
        {
            var root = GetVillageRoot();
            var north = RequiredTransform(root, "Village/Environment/SafetyBoundary/North");
            var south = RequiredTransform(root, "Village/Environment/SafetyBoundary/South");
            var east = RequiredTransform(root, "Village/Environment/SafetyBoundary/East");
            var west = RequiredTransform(root, "Village/Environment/SafetyBoundary/West");

            AssertBoundaryTransform(north, new Vector3(1.9f, 18f, 58.5f), Vector3.zero,
                new Vector3(229.5010223388672f, 40f, 20f));
            AssertBoundaryTransform(south, new Vector3(-0.28263855f, 18f, -99.64f),
                new Vector3(0f, 349.15f, 0f), new Vector3(229.5010223388672f, 40f, 20f));
            AssertBoundaryTransform(east, new Vector3(93.2f, 18f, -16.1f),
                new Vector3(0f, 3.4900043f, 0f), new Vector3(20f, 40f, 220.94088745117188f));
            AssertBoundaryTransform(west, new Vector3(-68.8f, 18f, -18.1596146f), Vector3.zero,
                new Vector3(5f, 40f, 220f));
        }

        [Test]
        public void StaticCollisionAndSafetyBoundaryValidationPasses()
        {
            var root = GetVillageRoot();
            Assert.That(
                VillageReplacementSpatialInstaller.TryValidateInstalledCollision(root, out var failure),
                Is.True,
                "Static collision validation failed: " + failure);
        }

        [Test]
        public void StaticValidationFailsClosedForSuspendedAnchor()
        {
            var root = GetVillageRoot();
            var anchor = RequiredTransform(
                root,
                "Village/Landmarks/Market/Anchors/MarketStall01");
            Assert.That(
                VillageReplacementSpatialInstaller.TryValidateStandingPoint(
                    anchor.position + Vector3.up * 1.5f,
                    GetPath(anchor, root),
                    true,
                    out var failure),
                Is.False,
                "A suspended anchor must be rejected.");
            Assert.That(failure, Does.Contain("not attached to its support surface"));
        }

        [Test]
        public void StaticValidationFailsClosedForMissingSupportAndBlocking()
        {
            var position = new Vector3(30000f, 0f, 30000f);
            var village = new GameObject("VillageGeometryTest");
            try
            {
                Assert.That(
                    VillageReplacementSpatialInstaller.TryValidateStandingGeometry(
                        position,
                        "Village/TestAnchor",
                        position + Vector3.down * 1.5f,
                        Vector3.up,
                        Array.Empty<Collider>(),
                        Array.Empty<Collider>(),
                        0.15f,
                        out var missingFailure),
                    Is.False,
                    "A suspended point must be rejected.");
                Assert.That(missingFailure, Does.Contain("not attached to its support surface"));

                Assert.That(
                    VillageReplacementSpatialInstaller.TryValidateStandingGeometry(
                        position,
                        "Village/TestAnchor",
                        position,
                        Vector3.up,
                        Array.Empty<Collider>(),
                        Array.Empty<Collider>(),
                        0.15f,
                        out var supportedFailure),
                    Is.True,
                    "Synthetic project-owned support should validate: " + supportedFailure);

                var blocker = CreateChild(village.transform, "TestBlocker");
                blocker.position = position + Vector3.up * 0.8f;
                var blockerCollider = blocker.gameObject.AddComponent<BoxCollider>();
                blockerCollider.size = new Vector3(1.5f, 1.6f, 1.5f);
                Physics.SyncTransforms();

                Assert.That(
                    VillageReplacementSpatialInstaller.TryValidateStandingGeometry(
                        position,
                        "Village/TestAnchor",
                        position,
                        Vector3.up,
                        new[] { blockerCollider },
                        Array.Empty<Collider>(),
                        0.15f,
                        out var blockedFailure),
                    Is.False,
                    "A blocking Collider must be rejected.");
                Assert.That(blockedFailure, Does.Contain("required 1.0 m clearance"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(village, true);
            }
        }

        [Test]
        public void WaterBankClearanceRejectsWallIntrusion()
        {
            var wallObject = new GameObject("bank-east-test");
            try
            {
                wallObject.transform.position = new Vector3(20000f, 2.5f, 20000f);
                var wall = wallObject.AddComponent<BoxCollider>();
                wall.size = new Vector3(0.5f, 5f, 8f);
                Physics.SyncTransforms();
                var point = new Vector3(20000f, 0f, 20000f);
                Assert.That(
                    VillageReplacementSpatialInstaller.TryValidateWaterBankClearance(
                        new[] { wall },
                        new[] { point },
                        out var failure),
                    Is.False,
                    "A river-bank wall through a standing point must be rejected.");
                Assert.That(failure, Does.Contain("lacks 2 m obstacle clearance"));

                wallObject.transform.position += Vector3.right * 2.5f;
                Physics.SyncTransforms();
                Assert.That(
                    VillageReplacementSpatialInstaller.TryValidateWaterBankClearance(
                        new[] { wall },
                        new[] { point },
                        out _),
                    Is.True,
                    "A river-bank wall outside the required 2 m obstacle clearance should pass.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wallObject, true);
            }
        }

        [Test]
        public void StaticValidationFailsClosedForBoundaryGap()
        {
            var center = new Vector3(20000f, 0f, 20000f);
            var groundBounds = new Bounds(center, new Vector3(20f, 1f, 20f));
            var segments = CreateBoundaryGeometry(groundBounds);
            Assert.That(
                VillageReplacementSpatialInstaller.TryValidateSafetyBoundaryGeometry(
                    segments,
                    groundBounds,
                    out _),
                Is.True,
                "Synthetic closed boundary should validate.");

            var north = segments.Single(segment => segment.Name == "North");
            var brokenNorth = new VillageReplacementSpatialInstaller.BoundaryBox(
                north.Name,
                new Bounds(north.Bounds.center, new Vector3(groundBounds.size.x * 0.25f, north.Bounds.size.y, north.Bounds.size.z)));
            var brokenSegments = segments.Select(segment =>
                segment.Name == "North" ? brokenNorth : segment).ToArray();
            Assert.That(
                VillageReplacementSpatialInstaller.TryValidateSafetyBoundaryGeometry(
                    brokenSegments,
                    groundBounds,
                    out var failure),
                Is.False,
                "A safety-boundary gap must be rejected.");
            Assert.That(failure, Does.Contain("overlap at all four corners"));
        }

        [Test]
        public void OldAuthoredGroundRoadsAndUnapprovedLandmarkArtPathsAreAbsent()
        {
            var root = GetVillageRoot();
            var obsoletePaths = new List<string>
            {
                "Village/Environment/Ground",
                "Village/Environment/Roads",
                "Village/Markers/PlayerSpawn"
            };
            obsoletePaths.AddRange(LandmarkAreas
                .Where(area => area != "Market" && area != "Tavern")
                .Select(area => "Village/Landmarks/" + area + "/Art"));

            foreach (var path in obsoletePaths)
            {
                var existing = FindTransform(root, path);
                Assert.That(
                    existing,
                    Is.Null,
                    existing == null
                        ? "Obsolete old-map path check unexpectedly failed: " + path
                        : "Obsolete old-map path still exists: " + path + "; " + DescribeTransform(existing, root));
            }
        }

        private static void AssertBoundaryTransform(
            Transform transform,
            Vector3 expectedPosition,
            Vector3 expectedEuler,
            Vector3 expectedSize)
        {
            Assert.That(transform.position.x, Is.EqualTo(expectedPosition.x).Within(0.001f), transform.name + " X");
            Assert.That(transform.position.y, Is.EqualTo(expectedPosition.y).Within(0.001f), transform.name + " Y");
            Assert.That(transform.position.z, Is.EqualTo(expectedPosition.z).Within(0.001f), transform.name + " Z");
            Assert.That(Mathf.DeltaAngle(transform.eulerAngles.y, expectedEuler.y), Is.EqualTo(0f).Within(0.01f),
                transform.name + " Y rotation");
            var collider = transform.GetComponent<BoxCollider>();
            Assert.That(collider, Is.Not.Null);
            Assert.That(collider.size.x, Is.EqualTo(expectedSize.x).Within(0.001f), transform.name + " Size X");
            Assert.That(collider.size.y, Is.EqualTo(expectedSize.y).Within(0.001f), transform.name + " Size Y");
            Assert.That(collider.size.z, Is.EqualTo(expectedSize.z).Within(0.001f), transform.name + " Size Z");
            Assert.That(collider.enabled, Is.True);
            Assert.That(collider.isTrigger, Is.False);
        }

        private static VillageReplacementSpatialInstaller.BoundaryBox[] CreateBoundaryGeometry(Bounds groundBounds)
        {
            return new[]
            {
                new VillageReplacementSpatialInstaller.BoundaryBox("North",
                    new Bounds(new Vector3(1.9000015f, 18f, 58.5f), new Vector3(229.5010223f, 40f, 20f))),
                new VillageReplacementSpatialInstaller.BoundaryBox("South",
                    new Bounds(new Vector3(-0.28263855f, 18f, -99.64f), new Vector3(229.1631775f, 40f, 62.8434143f))),
                new VillageReplacementSpatialInstaller.BoundaryBox("East",
                    new Bounds(new Vector3(93.19999695f, 18f, -16.0999985f), new Vector3(33.4125671f, 40f, 221.7486877f))),
                new VillageReplacementSpatialInstaller.BoundaryBox("West",
                    new Bounds(new Vector3(-68.8f, 18f, -18.1596107f), new Vector3(5f, 40f, 220f)))
            };
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private Transform GetVillageRoot()
        {
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True,
                "Formal scene is not loaded. path=" + VillageScenePath + "; handle=" + scene.handle);
            var roots = scene.GetRootGameObjects();
            Assert.That(roots.Length, Is.EqualTo(1),
                "Formal scene root count. actual=[" + string.Join(", ", roots.Select(root => root.name)) + "]");
            Assert.That(roots[0].name, Is.EqualTo("Village"), "Formal scene root name. actual=" + roots[0].name);
            return roots[0].transform;
        }

        private static Transform RequiredTransform(Transform root, string path)
        {
            var result = FindTransform(root, path);
            Assert.That(result, Is.Not.Null, "Required transform is missing: " + path);
            return result;
        }

        private static Transform FindTransform(Transform root, string path)
        {
            var relativePath = path.StartsWith("Village/", StringComparison.Ordinal)
                ? path.Substring("Village/".Length)
                : path;
            return root.Find(relativePath);
        }

        private static void AssertOnlyTransform(GameObject gameObject, string path)
        {
            var components = gameObject.GetComponents<Component>();
            var componentNames = components
                .Select(component => component == null ? "<MissingScript>" : component.GetType().Name)
                .ToArray();
            Assert.That(
                components.Length,
                Is.EqualTo(1),
                path + " must contain only a Transform. actual=[" + string.Join(", ", componentNames) + "]");
            Assert.That(
                components[0],
                Is.TypeOf<Transform>(),
                path + " first component. actual=" + componentNames[0]);
        }

        private static string[] DirectChildNames(Transform parent)
        {
            return parent.Cast<Transform>().Select(child => child.name).ToArray();
        }

        private static string DescribeTransform(Transform transform, Transform root)
        {
            if (transform == null)
            {
                return "<null>";
            }

            var componentNames = transform.GetComponents<Component>()
                .Select(component => component == null ? "<MissingScript>" : component.GetType().Name);
            return "path=" + GetPath(transform, root) +
                "; position=" + FormatVector(transform.position) +
                "; euler=" + FormatVector(transform.eulerAngles) +
                "; childCount=" + transform.childCount +
                "; children=[" + string.Join(", ", DirectChildNames(transform)) + "]" +
                "; components=[" + string.Join(", ", componentNames) + "]";
        }

        private static string FormatVector(Vector3 value)
        {
            return "(" + value.x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + "," +
                value.y.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + "," +
                value.z.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ")";
        }

        private static string GetPath(Transform transform, Transform root)
        {
            var parts = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
                if (current == root)
                {
                    break;
                }
            }

            return string.Join("/", parts.ToArray());
        }

        private sealed class SceneStateSnapshot
        {
            private readonly Scene activeScene;
            private readonly SceneRecord[] scenes;

            private SceneStateSnapshot(Scene activeScene, SceneRecord[] scenes)
            {
                this.activeScene = activeScene;
                this.scenes = scenes;
            }

            public static SceneStateSnapshot Capture()
            {
                var snapshotScenes = Enumerable.Range(0, SceneManager.sceneCount)
                    .Select(index => SceneManager.GetSceneAt(index))
                    .Select(scene => new SceneRecord(scene))
                    .OrderBy(scene => scene.Handle)
                    .ToArray();
                return new SceneStateSnapshot(SceneManager.GetActiveScene(), snapshotScenes);
            }

            public void AssertSafeForAdditiveIsolation(string operation)
            {
                var unsafeScenes = scenes
                    .Where(scene => scene.IsLoaded &&
                        (scene.IsDirty || (string.IsNullOrEmpty(scene.Path) && scene.RootCount > 0 &&
                            !scene.IsKnownCleanUntitledDefaultScene())))
                    .ToArray();
                if (unsafeScenes.Length == 0)
                {
                    return;
                }

                throw new InvalidOperationException(
                    $"{operation} scene isolation precondition failed; active={DescribeActive()} count={scenes.Length} " +
                    $"loadedScenes=[{string.Join(", ", scenes.Select(scene => scene.Describe()))}] " +
                    $"unsafeScenes=[{string.Join(", ", unsafeScenes.Select(scene => scene.Describe()))}]");
            }

            public void RestoreActiveScene()
            {
                if (activeScene.IsValid() && activeScene.isLoaded && SceneManager.GetActiveScene().handle != activeScene.handle)
                {
                    EditorSceneManager.SetActiveScene(activeScene);
                }
            }

            public void AssertRestored(string operation)
            {
                var current = Capture();
                Assert.That(current.activeScene.handle, Is.EqualTo(activeScene.handle),
                    $"{operation} did not restore the active scene; before={DescribeActive()} after={current.DescribeActive()}");
                Assert.That(current.scenes.Select(scene => scene.Identity), Is.EqualTo(scenes.Select(scene => scene.Identity)),
                    $"{operation} did not restore the complete scene collection; before={Describe()} after={current.Describe()}");
            }

            private string DescribeActive()
            {
                return scenes.FirstOrDefault(scene => scene.Handle == activeScene.handle)?.Describe() ??
                    $"handle={activeScene.handle} path=<missing> name={activeScene.name}";
            }

            private string Describe()
            {
                return $"active={DescribeActive()} count={scenes.Length} " +
                    $"loadedScenes=[{string.Join(", ", scenes.Select(scene => scene.Describe()))}]";
            }

            private sealed class SceneRecord
            {
                public SceneRecord(Scene scene)
                {
                    Handle = scene.handle;
                    Path = scene.path;
                    Name = scene.name;
                    IsLoaded = scene.isLoaded;
                    IsDirty = scene.isDirty;
                    RootCount = scene.rootCount;
                    RootNames = string.Join("|", scene.GetRootGameObjects().Select(root => root.name));
                }

                public int Handle { get; }
                public string Path { get; }
                public string Name { get; }
                public bool IsLoaded { get; }
                public bool IsDirty { get; }
                public int RootCount { get; }
                public string RootNames { get; }
                public string Identity => $"{Handle}|{Path}|{Name}|{IsLoaded}|{IsDirty}|{RootCount}";

                public bool IsKnownCleanUntitledDefaultScene()
                {
                    if (IsDirty || !string.IsNullOrEmpty(Path) || RootCount <= 0)
                    {
                        return false;
                    }

                    var names = RootNames.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                    return names.Length == RootCount && names.All(name => name == "Main Camera" || name == "Directional Light");
                }

                public string Describe()
                {
                    var path = string.IsNullOrEmpty(Path) ? "<untitled>" : Path;
                    return $"handle={Handle} path={path} name={Name} loaded={IsLoaded} dirty={IsDirty} roots={RootCount} names=[{RootNames}]";
                }
            }
        }
    }
}


