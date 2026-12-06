using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hearthvale.Editor.VillageArt;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageArtToolingTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string UnknownObjectName = "Unowned Tooling Test Object";

        [Test]
        public void SecondBuildIsIdempotentAndDoesNotChangeTheFormalScene()
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = OpenSceneIfNeeded(VillageScenePath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                Assert.That(root, Is.Not.Null, "Formal Village root is missing before idempotency build.");
                var before = VillageArtSceneSnapshot.Capture(scene);

                var result = VillageArtVillageBuilder.Build(VillageScenePath);

                Assert.That(result.AlreadyCurrent, Is.True,
                    $"Second build was not idempotent: prefabs={result.PrefabsCreated}, primitives={result.PrimitivesCreated}, legacy={result.LegacyObjectsRemoved}, roadColliders={result.RoadCollidersAdded}, materials={result.MaterialsUpdated}, transforms={result.PrefabTransformsMigrated}, lightingCamera={result.LightingAndCameraUpdated}");
                Assert.That(result.ObjectsBefore, Is.EqualTo(before.SceneObjectCount));
                Assert.That(result.ObjectsAfter, Is.EqualTo(before.SceneObjectCount));
                Assert.That(result.SnapshotBefore, Is.EqualTo(before.Signature));
                Assert.That(result.SnapshotAfter, Is.EqualTo(before.Signature));
                Assert.That(result.PrefabsReused, Is.GreaterThan(0), "Idempotent build did not resolve the existing generated Prefabs.");
                Assert.That(result.SafetyBoundaryRootCreated, Is.False,
                    "Idempotent build reported creating the safety boundary root.");
                Assert.That(result.SafetyBoundarySegmentsCreated, Is.EqualTo(0),
                    "Idempotent build reported creating safety boundary segments.");
                Assert.That(result.SafetyBoundarySegmentsReused, Is.EqualTo(4),
                    "Idempotent build did not reuse all four safety boundary segments.");
                Assert.That(result.SafetyBoundaryCollidersCreated, Is.EqualTo(0),
                    "Idempotent build reported creating safety boundary Colliders.");
                Assert.That(VillageArtSceneSnapshot.Capture(scene).Signature, Is.EqualTo(before.Signature),
                    "Build changed the formal scene while reporting an already-current state.");
                Assert.That(root.GetComponentsInChildren<Transform>(true)
                    .Select(transform => transform.name)
                    .Count(name => name == "Village"), Is.EqualTo(1));
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
            }
        }

        [Test]
        public void UnknownObjectInsideOwnedArtRootAbortsPreflightWithoutPartialMutation()
        {
            var previousActive = SceneManager.GetActiveScene();
            var tempPath = CreateTemporarySceneCopy();
            var scene = OpenSceneIfNeeded(tempPath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                var artRoot = VillageArtVillageBuilder.FindTransform(root, "Village/Landmarks/Market/Art");
                Assert.That(artRoot, Is.Not.Null, "Market art root is missing from the temporary Village copy.");

                var unknown = new GameObject(UnknownObjectName);
                unknown.transform.SetParent(artRoot, false);
                Assert.That(EditorSceneManager.SaveScene(scene, tempPath), Is.True,
                    "Could not save the intentional ownership-conflict scene.");
                var before = VillageArtSceneSnapshot.Capture(scene);

                var exception = Assert.Throws<InvalidOperationException>(() => VillageArtVillageBuilder.Build(tempPath));
                Assert.That(exception.Message, Does.Contain("preflight failed"));
                Assert.That(exception.Message, Does.Contain("No scene objects were modified"));
                Assert.That(exception.Message, Does.Contain("Village/Landmarks/Market/Art/" + UnknownObjectName));

                var after = VillageArtSceneSnapshot.Capture(scene);
                Assert.That(after.Signature, Is.EqualTo(before.Signature),
                    "Ownership conflict caused a partial scene mutation.");
                Assert.That(after.SceneObjectCount, Is.EqualTo(before.SceneObjectCount));
                Assert.That(
                    VillageArtVillageBuilder.FindTransform(root, "Village/Landmarks/Market/Art/" + UnknownObjectName),
                    Is.Not.Null,
                    "Preflight conflict handling removed the unknown object.");
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
                DeleteTemporaryScene(tempPath);
            }
        }

        public enum SafetyBoundaryConflict
        {
            Trigger,
            WrongSize,
            ExtraComponent,
            UnknownChild,
            DuplicateSegment
        }

        [TestCase(SafetyBoundaryConflict.Trigger)]
        [TestCase(SafetyBoundaryConflict.WrongSize)]
        [TestCase(SafetyBoundaryConflict.ExtraComponent)]
        [TestCase(SafetyBoundaryConflict.UnknownChild)]
        [TestCase(SafetyBoundaryConflict.DuplicateSegment)]
        public void SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation(SafetyBoundaryConflict conflict)
        {
            var previousActive = SceneManager.GetActiveScene();
            var tempPath = CreateTemporarySceneCopy();
            var scene = OpenSceneIfNeeded(tempPath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                Assert.That(root, Is.Not.Null, "Village root is missing from the temporary scene copy.");
                var boundaryRoot = VillageArtVillageBuilder.FindTransform(root, VillageArtSafetyBoundary.RootPath);
                Assert.That(boundaryRoot, Is.Not.Null, "Safety boundary root is missing from the temporary scene copy.");

                const string segmentName = "HV_Boundary_North";
                const string segmentPath = VillageArtSafetyBoundary.RootPath + "/" + segmentName;
                var segment = VillageArtVillageBuilder.FindTransform(root, segmentPath);
                Assert.That(segment, Is.Not.Null, "Safety boundary north segment is missing.");
                var collider = segment.GetComponent<BoxCollider>();
                Assert.That(collider, Is.Not.Null, "Safety boundary north segment has no BoxCollider.");
                GameObject conflictObject;

                switch (conflict)
                {
                    case SafetyBoundaryConflict.Trigger:
                        collider.isTrigger = true;
                        conflictObject = segment.gameObject;
                        break;
                    case SafetyBoundaryConflict.WrongSize:
                        collider.size += new Vector3(1f, 0f, 0f);
                        conflictObject = segment.gameObject;
                        break;
                    case SafetyBoundaryConflict.ExtraComponent:
                        segment.gameObject.AddComponent<Rigidbody>();
                        conflictObject = segment.gameObject;
                        break;
                    case SafetyBoundaryConflict.UnknownChild:
                        conflictObject = new GameObject(UnknownObjectName);
                        conflictObject.transform.SetParent(boundaryRoot, false);
                        break;
                    case SafetyBoundaryConflict.DuplicateSegment:
                        conflictObject = UnityEngine.Object.Instantiate(segment.gameObject, boundaryRoot);
                        conflictObject.name = segment.name;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(conflict), conflict, null);
                }

                Assert.That(EditorSceneManager.SaveScene(scene, tempPath), Is.True,
                    "Could not save the intentional safety boundary conflict scene.");
                var before = VillageArtSceneSnapshot.Capture(scene);
                var beforeColliderCount = CountColliders(root);
                var beforeConflictInstanceId = conflictObject.GetInstanceID();

                var exception = Assert.Throws<InvalidOperationException>(() => VillageArtVillageBuilder.Build(tempPath));
                Assert.That(exception.Message, Does.Contain("preflight failed"));
                Assert.That(exception.Message, Does.Contain("No scene objects were modified"));
                Assert.That(exception.Message, Does.Contain("Safety boundary"), "Preflight did not identify the safety boundary conflict.");

                var after = VillageArtSceneSnapshot.Capture(scene);
                Assert.That(after.Signature, Is.EqualTo(before.Signature),
                    "Safety boundary conflict caused a partial scene mutation.");
                Assert.That(after.SceneObjectCount, Is.EqualTo(before.SceneObjectCount),
                    "Safety boundary conflict changed the scene object count.");
                Assert.That(CountColliders(root), Is.EqualTo(beforeColliderCount),
                    "Safety boundary conflict changed the Collider count.");
                Assert.That(conflictObject == null, Is.False, "Preflight conflict handling removed the conflicting object.");
                Assert.That(conflictObject.GetInstanceID(), Is.EqualTo(beforeConflictInstanceId),
                    "Preflight conflict handling replaced the conflicting object.");
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
                DeleteTemporaryScene(tempPath);
            }
        }

        [Test]
        public void ValidationFailsWithConcreteRoadPathWhenRequiredColliderIsDisabled()
        {
            var previousActive = SceneManager.GetActiveScene();
            var tempPath = CreateTemporarySceneCopy();
            var scene = OpenSceneIfNeeded(tempPath, out var openedByTest);
            const string roadPath = "Village/Environment/Roads/SpurRoad_Farm";
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                var road = VillageArtVillageBuilder.FindTransform(root, roadPath);
                Assert.That(road, Is.Not.Null, "Farm spur road is missing from the temporary Village copy.");
                var collider = road.GetComponent<BoxCollider>();
                Assert.That(collider, Is.Not.Null, "Farm spur road has no BoxCollider to intentionally disable.");
                collider.enabled = false;
                Assert.That(EditorSceneManager.SaveScene(scene, tempPath), Is.True,
                    "Could not save the intentionally invalid scene.");

                var result = VillageArtVillageValidator.ValidateScene(scene, tempPath, true);

                Assert.That(result.Passed, Is.False, "Validator accepted a disabled required road Collider.");
                Assert.That(result.Errors.Any(error =>
                        error.Contains(roadPath, StringComparison.Ordinal) &&
                        error.Contains("Expected exactly one enabled BoxCollider", StringComparison.Ordinal)),
                    Is.True,
                    "Validation failure did not identify the disabled road Collider path.\n" +
                    string.Join("\n", result.Errors));
                Assert.That(result.Report, Does.Contain(roadPath));
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
                DeleteTemporaryScene(tempPath);
            }
        }

        [Test]
        public void SuccessfulValidationReportContainsMetricsMeasuredFromTheScene()
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = OpenSceneIfNeeded(VillageScenePath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                Assert.That(root, Is.Not.Null);
                var expected = MeasureScene(root);

                var result = VillageArtVillageValidator.ValidateScene(scene, VillageScenePath, true);

                Assert.That(result.Passed, Is.True,
                    "Formal Village validation failed during the metrics contract test.\n" +
                    string.Join("\n", result.Errors));
                AssertMetric(result.Metrics.TransformCount, expected.TransformCount, "TransformCount");
                AssertMetric(result.Metrics.RendererCount, expected.RendererCount, "RendererCount");
                AssertMetric(result.Metrics.MaterialCount, expected.MaterialCount, "MaterialCount");
                AssertMetric(result.Metrics.TextureCount, expected.TextureCount, "TextureCount");
                AssertMetric(result.Metrics.MeshCount, expected.MeshCount, "MeshCount");
                AssertMetric(result.Metrics.TriangleCount, expected.TriangleCount, "TriangleCount");
                AssertMetric(result.Metrics.DistinctMeshTriangleCount, expected.DistinctMeshTriangleCount, "DistinctMeshTriangleCount");
                AssertMetric(result.Metrics.PrefabInstanceCount, expected.PrefabInstanceCount, "PrefabInstanceCount");
                AssertMetric(result.Metrics.PrimitiveCount, expected.PrimitiveCount, "PrimitiveCount");
                AssertMetric(result.Metrics.AnchorCount, expected.AnchorCount, "AnchorCount");
                AssertMetric(result.Metrics.TreeCount, expected.TreeCount, "TreeCount");
                AssertMetric(result.Metrics.ColliderCount, expected.ColliderCount, "ColliderCount");
                AssertMetric(result.Metrics.SafetyBoundaryColliderCount, expected.SafetyBoundaryColliderCount, "SafetyBoundaryColliderCount");

                foreach (var metric in new[]
                         {
                             ("Transforms", expected.TransformCount),
                             ("Renderers", expected.RendererCount),
                             ("Distinct Materials", expected.MaterialCount),
                             ("Distinct Textures", expected.TextureCount),
                             ("Distinct Meshes", expected.MeshCount),
                             ("Distinct Mesh Triangles", expected.DistinctMeshTriangleCount),
                             ("Instanced Scene Triangles", expected.TriangleCount),
                             ("Spatial anchors", expected.AnchorCount),
                             ("Trees", expected.TreeCount),
                             ("Colliders", expected.ColliderCount),
                             ("Safety boundary Colliders", expected.SafetyBoundaryColliderCount)
                         })
                {
                    Assert.That(result.Report, Does.Contain($"| {metric.Item1} | {metric.Item2} |"),
                        $"Validation report does not contain measured metric: {metric.Item1}={metric.Item2}");
                }
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
            }
        }

        private static SceneMetricsSnapshot MeasureScene(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled).ToArray();
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();
            var meshes = new HashSet<Mesh>();
            var triangleCount = 0;
            var distinctMeshTriangleCount = 0;

            foreach (var renderer in renderers)
            {
                foreach (var material in renderer.sharedMaterials.Where(material => material != null))
                {
                    materials.Add(material);
                    foreach (var propertyName in material.GetTexturePropertyNames())
                    {
                        var texture = material.GetTexture(propertyName);
                        if (texture != null)
                        {
                            textures.Add(texture);
                        }
                    }
                }

                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                var meshTriangles = filter.sharedMesh.triangles.Length / 3;
                triangleCount += meshTriangles;
                if (meshes.Add(filter.sharedMesh))
                {
                    distinctMeshTriangleCount += meshTriangles;
                }
            }

            var treeNames = new HashSet<string>(VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);
            return new SceneMetricsSnapshot
            {
                TransformCount = root.GetComponentsInChildren<Transform>(true).Length,
                RendererCount = renderers.Length,
                MaterialCount = materials.Count,
                TextureCount = textures.Count,
                MeshCount = meshes.Count,
                TriangleCount = triangleCount,
                DistinctMeshTriangleCount = distinctMeshTriangleCount,
                PrefabInstanceCount = VillageArtVillageLayout.Placements.Count(definition =>
                    VillageArtVillageBuilder.FindTransform(root, definition.ObjectPath) != null),
                PrimitiveCount = VillageArtVillageLayout.PrimitiveAdditions.Count(definition =>
                    VillageArtVillageBuilder.FindTransform(root, definition.ObjectPath) != null),
                AnchorCount = root.GetComponentsInChildren<Transform>(true)
                    .Count(transform => transform.parent != null && transform.parent.name == "Anchors"),
                TreeCount = VillageArtVillageLayout.Placements.Count(item => treeNames.Contains(item.PrefabName)),
                ColliderCount = root.GetComponentsInChildren<Collider>(true).Count(collider => collider.enabled),
                SafetyBoundaryColliderCount = root.GetComponentsInChildren<Collider>(true)
                    .Count(collider => VillageArtSafetyBoundary.IsSafetyBoundaryTransform(collider.transform))
            };
        }

        private static int CountColliders(Transform root)
        {
            return root.GetComponentsInChildren<Collider>(true).Length;
        }

        private static void AssertMetric(int actual, int expected, string name)
        {
            Assert.That(actual, Is.EqualTo(expected), $"Validation metric {name} does not match the actual scene measurement.");
        }

        private static Scene OpenSceneIfNeeded(string scenePath, out bool openedByTest)
        {
            var existing = SceneManager.GetSceneByPath(scenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                openedByTest = false;
                return existing;
            }

            openedByTest = true;
            return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        }

        private static void CloseSceneIfOpenedByTest(Scene scene, bool openedByTest, Scene previousActive)
        {
            if (openedByTest && scene.IsValid() && scene.isLoaded)
            {
                if (previousActive.IsValid() && previousActive.isLoaded)
                {
                    EditorSceneManager.SetActiveScene(previousActive);
                }

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static string CreateTemporarySceneCopy()
        {
            var directory = Path.GetDirectoryName(VillageScenePath)?.Replace('\\', '/');
            Assert.That(directory, Is.Not.Null.And.Not.Empty);
            var tempPath = $"{directory}/__VillageArtTooling_{Guid.NewGuid():N}.unity";
            Assert.That(AssetDatabase.CopyAsset(VillageScenePath, tempPath), Is.True,
                $"Could not create temporary Village scene copy: {tempPath}");
            return tempPath;
        }

        private static void DeleteTemporaryScene(string tempPath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(tempPath) != null)
            {
                AssetDatabase.DeleteAsset(tempPath);
            }
        }

        private sealed class SceneMetricsSnapshot
        {
            public int TransformCount { get; set; }
            public int RendererCount { get; set; }
            public int MaterialCount { get; set; }
            public int TextureCount { get; set; }
            public int MeshCount { get; set; }
            public int TriangleCount { get; set; }
            public int DistinctMeshTriangleCount { get; set; }
            public int PrefabInstanceCount { get; set; }
            public int PrimitiveCount { get; set; }
            public int AnchorCount { get; set; }
            public int TreeCount { get; set; }
            public int ColliderCount { get; set; }
            public int SafetyBoundaryColliderCount { get; set; }
        }
    }
}