using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Hearthvale.Agents;
using Hearthvale.Editor.Navigation;
using Hearthvale.Editor.VillageArt;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageArtToolingTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string UnknownObjectName = "Unowned Tooling Test Object";

        private SceneStateSnapshot sceneBaseline;

        [SetUp]
        public void CaptureSceneBaseline()
        {
            sceneBaseline = SceneStateSnapshot.Capture();
            sceneBaseline.AssertSafeForAdditiveIsolation(nameof(VillageArtToolingTests));
        }

        [TearDown]
        public void AssertSceneBaselineRestored()
        {
            sceneBaseline.RestoreActiveScene();
            sceneBaseline.AssertRestored(nameof(VillageArtToolingTests));
        }


        [Test]
        public void LegacyBuilderRefusesReplacementSceneWithoutChangingIt()
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = OpenSceneIfNeeded(VillageScenePath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                Assert.That(root, Is.Not.Null, "Formal Village root is missing before idempotency build.");
                var before = VillageArtSceneSnapshot.Capture(scene);
                var scenePath = VillageScenePath;
                var diskHashBefore = ComputeFileHash(scenePath);
                var runtimeBefore = RuntimeSceneSnapshot.Capture(root);
                var nightFillBefore = VillageArtVillageBuilder
                    .FindTransform(root, "Village/Lighting/NightFill")?
                    .GetComponent<Light>();
                var bonfireBefore = VillageArtVillageBuilder
                    .FindTransform(root, "Village/Lighting/NightLights/Bonfire Light")?
                    .GetComponent<Light>();
                var lanternBefore = VillageArtVillageBuilder
                    .FindTransform(root, "Village/Lighting/NightLights/Lantern Light")?
                    .GetComponent<Light>();
                Assert.That(nightFillBefore, Is.Not.Null);
                Assert.That(bonfireBefore, Is.Not.Null);
                Assert.That(lanternBefore, Is.Not.Null);
                var nightFillId = nightFillBefore.GetInstanceID();
                var bonfireId = bonfireBefore.GetInstanceID();
                var lanternId = lanternBefore.GetInstanceID();
                var bonfireRange = bonfireBefore.range;
                var lanternRange = lanternBefore.range;
                var bonfireColor = bonfireBefore.color;
                var lanternColor = lanternBefore.color;

                var exception = Assert.Throws<InvalidOperationException>(() =>
                    VillageArtVillageBuilder.Build(VillageScenePath));
                Assert.That(exception, Is.Not.Null);
                Assert.That(exception.Message, Does.Contain("replacement FullScene"));
                Assert.That(exception.Message, Does.Contain("No scene objects were modified"));
                Assert.That(VillageArtSceneSnapshot.Capture(scene).Signature, Is.EqualTo(before.Signature),
                    "The refused legacy build changed the formal scene.");
                Assert.That(ComputeFileHash(scenePath), Is.EqualTo(diskHashBefore),
                    "The refused legacy build changed the formal scene file on disk.");
                var runtimeAfter = RuntimeSceneSnapshot.Capture(root);
                Assert.That(runtimeAfter.TransformCount, Is.EqualTo(runtimeBefore.TransformCount),
                    "Build changed the WorldRuntime transform count.");
                Assert.That(runtimeAfter.ComponentCount, Is.EqualTo(runtimeBefore.ComponentCount),
                    "Build changed the WorldRuntime component count.");
                Assert.That(runtimeAfter.Signature, Is.EqualTo(runtimeBefore.Signature),
                    "Build changed WorldRuntime object identity, component identity or serialized references.");
                var nightFillAfter = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightFill");
                var bonfireAfter = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightLights/Bonfire Light");
                var lanternAfter = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightLights/Lantern Light");
                Assert.That(nightFillAfter.GetComponent<Light>().GetInstanceID(), Is.EqualTo(nightFillId),
                    "Build replaced the approved NightFill Light.");
                Assert.That(bonfireAfter.GetComponent<Light>().GetInstanceID(), Is.EqualTo(bonfireId),
                    "Build replaced the approved Bonfire Light.");
                Assert.That(lanternAfter.GetComponent<Light>().GetInstanceID(), Is.EqualTo(lanternId),
                    "Build replaced the approved Lantern Light.");
                Assert.That(bonfireAfter.GetComponent<Light>().range, Is.EqualTo(bonfireRange));
                Assert.That(lanternAfter.GetComponent<Light>().range, Is.EqualTo(lanternRange));
                Assert.That(bonfireAfter.GetComponent<Light>().color, Is.EqualTo(bonfireColor));
                Assert.That(lanternAfter.GetComponent<Light>().color, Is.EqualTo(lanternColor));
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
        [Ignore("Legacy preflight applies only to archived old-map fixtures; replacement scenes are refused by the fail-closed guard.")]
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

        [Test]
        [Ignore("Legacy preflight applies only to archived old-map fixtures; replacement scenes are refused by the fail-closed guard.")]
        public void ThirdEnabledDirectionalLightAbortsPreflightWithoutPartialMutation()
        {
            var previousActive = SceneManager.GetActiveScene();
            var tempPath = CreateTemporarySceneCopy();
            var scene = OpenSceneIfNeeded(tempPath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                var lightingRoot = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting");
                Assert.That(lightingRoot, Is.Not.Null);
                var thirdDirectional = new GameObject("Unapproved Third Directional Light");
                thirdDirectional.transform.SetParent(lightingRoot, false);
                var thirdLight = thirdDirectional.AddComponent<Light>();
                thirdLight.type = LightType.Directional;
                thirdLight.enabled = true;
                Assert.That(EditorSceneManager.SaveScene(scene, tempPath), Is.True);
                var before = VillageArtSceneSnapshot.Capture(scene);

                var exception = Assert.Throws<InvalidOperationException>(() => VillageArtVillageBuilder.Build(tempPath));

                Assert.That(exception.Message, Does.Contain("preflight failed"));
                Assert.That(exception.Message, Does.Contain("actual=3"));
                Assert.That(exception.Message, Does.Contain(
                    "Village/Lighting/Unapproved Third Directional Light"));
                Assert.That(VillageArtSceneSnapshot.Capture(scene).Signature, Is.EqualTo(before.Signature),
                    "Third directional light conflict caused a partial scene mutation.");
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
        [Ignore("Legacy safety-boundary preflight applies only to archived old-map fixtures; replacement safety is validated by the collision branch.")]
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
        public void ReplacementSceneSkipsLegacyRoadContractAndReportsConcreteCollisionErrors()
        {
            var previousActive = SceneManager.GetActiveScene();
            var tempPath = CreateTemporarySceneCopy();
            var scene = OpenSceneIfNeeded(tempPath, out var openedByTest);
            const string collisionPath = "Village/Environment/Collision/Bridges/bridge";
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                var bridge = VillageArtVillageBuilder.FindTransform(root, collisionPath);
                Assert.That(bridge, Is.Not.Null, "Replacement bridge proxy is missing from the temporary Village copy.");
                var collider = bridge.GetComponent<Collider>();
                Assert.That(collider, Is.Not.Null, "Replacement bridge proxy has no Collider to intentionally disable.");
                collider.enabled = false;
                Assert.That(EditorSceneManager.SaveScene(scene, tempPath), Is.True,
                    "Could not save the intentionally invalid scene.");

                var result = VillageArtVillageValidator.ValidateScene(scene, tempPath, true);

                Assert.That(result.Passed, Is.False, "Validator accepted a disabled replacement bridge Collider.");
                Assert.That(result.Errors.Any(error =>
                        error.Contains(collisionPath, StringComparison.Ordinal) &&
                        error.Contains("must be enabled", StringComparison.Ordinal)),
                    Is.True,
                    "Validation failure did not identify the disabled replacement Collider path.\n" +
                    string.Join("\n", result.Errors));
                Assert.That(result.Report, Does.Contain(collisionPath));
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
                DeleteTemporaryScene(tempPath);
            }
        }

        [Test]
        public void ReplacementValidationReportContainsMeasuredMetrics()
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = OpenSceneIfNeeded(VillageScenePath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                Assert.That(root, Is.Not.Null);
                if (SceneManager.GetActiveScene().handle != scene.handle)
                {
                    EditorSceneManager.SetActiveScene(scene);
                }

                var result = VillageArtVillageValidator.ValidateScene(scene, VillageScenePath, true);

                Assert.That(result.Passed, Is.True,
                    "Replacement Village validation failed during the metrics contract test.\n" +
                    string.Join("\n", result.Errors));
                Assert.That(result.Metrics.TransformCount, Is.GreaterThan(0), "TransformCount");
                Assert.That(result.Metrics.RendererCount, Is.GreaterThan(0), "RendererCount");
                Assert.That(result.Metrics.MaterialCount, Is.GreaterThan(0), "MaterialCount");
                Assert.That(result.Metrics.ColliderCount, Is.GreaterThan(0), "ColliderCount");
                Assert.That(result.Metrics.AnchorCount, Is.EqualTo(21), "AnchorCount");
                Assert.That(result.Metrics.SafetyBoundaryColliderCount, Is.EqualTo(4),
                    "Replacement safety boundary Collider count.");

                foreach (var metric in new[]
                         {
                             ("Transforms", result.Metrics.TransformCount),
                             ("Renderers", result.Metrics.RendererCount),
                             ("Distinct Materials", result.Metrics.MaterialCount),
                             ("Spatial anchors", result.Metrics.AnchorCount),
                             ("Colliders", result.Metrics.ColliderCount)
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

        [Test]
        public void ReplacementValidatorRejectsDuplicateNpcCoordinatorRegistrySurfaceAndLoader()
        {
            AssertReplacementMutationRejected((root, _) =>
            {
                var duplicateNavigation = new GameObject("DuplicateNavigation");
                duplicateNavigation.transform.SetParent(root, false);
                duplicateNavigation.AddComponent<LocationRegistryScene>();
                duplicateNavigation.AddComponent<VillageNavMeshLoader>();
                duplicateNavigation.AddComponent<NavMeshSurface>();

                var duplicateCoordinator = new GameObject("DuplicateCoordinator");
                duplicateCoordinator.transform.SetParent(VillageArtVillageBuilder.FindTransform(root, "Village/Npcs"), false);
                duplicateCoordinator.AddComponent<NpcSimulationCoordinator>();

                var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab");
                Assert.That(npcPrefab, Is.Not.Null);
                var duplicateNpc = UnityEngine.Object.Instantiate(npcPrefab, root);
                duplicateNpc.name = "DuplicateFarmerMira";
            },
                "NpcSimulationCoordinator must be unique",
                "Village/Npcs must contain exactly five NpcRuntimeAgent",
                "LocationRegistryScene must be unique",
                "NavMeshSurface must be unique",
                "VillageNavMeshLoader must be unique");
        }

        [Test]
        public void ReplacementValidatorRejectsNpcRuntimeAtWrongPath()
        {
            AssertReplacementMutationRejected((root, _) =>
            {
                var npcs = VillageArtVillageBuilder.FindTransform(root, "Village/Npcs");
                Assert.That(npcs, Is.Not.Null);
                npcs.name = "NpcsRenamed";
            },
                "NpcSimulationCoordinator is at 'Village/NpcsRenamed' but must be at 'Village/Npcs'.",
                "NpcRuntimeAgent is at 'Village/NpcsRenamed/FarmerMira' but must be at one of");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReplacementValidatorRejectsDisabledOrDeletedBuildingCollider(bool deleteCollider)
        {
            var colliderPath = string.Empty;
            AssertReplacementMutationRejected((root, _) =>
            {
                var buildings = VillageArtVillageBuilder.FindTransform(root, "Village/Landmarks/Farm/Collision/Buildings");
                Assert.That(buildings, Is.Not.Null);
                var collider = buildings.GetComponentsInChildren<Collider>(true).FirstOrDefault();
                Assert.That(collider, Is.Not.Null);
                colliderPath = VillageArtVillageBuilder.GetTransformPath(collider.transform);
                if (deleteCollider)
                {
                    UnityEngine.Object.DestroyImmediate(collider);
                }
                else
                {
                    collider.enabled = false;
                }
            },
                deleteCollider ? "Building proxy set differs" : "Building Collider must stay enabled");
            Assert.That(colliderPath, Is.Not.Empty);
        }

        [Test]
        public void ReplacementValidatorRejectsExtraNavMeshLink()
        {
            AssertReplacementMutationRejected((root, _) =>
            {
                var navigation = VillageArtVillageBuilder.FindTransform(root, "Village/Navigation");
                Assert.That(navigation, Is.Not.Null);
                navigation.gameObject.AddComponent<NavMeshLink>();
            },
                "NavMeshLink is not allowed",
                "Village/Navigation");
        }

        [TestCase("Village/Landmarks/Farm/Anchors/FarmHouseEntrance")]
        [TestCase("Village/Landmarks/Farm/Anchors/FarmFieldWork")]
        public void ReplacementValidatorRejectsMissingApprovedAnchor(string anchorPath)
        {
            AssertReplacementMutationRejected((root, _) =>
            {
                var anchor = VillageArtVillageBuilder.FindTransform(root, anchorPath);
                Assert.That(anchor, Is.Not.Null);
                UnityEngine.Object.DestroyImmediate(anchor.gameObject);
            },
                "Approved spatial anchor is missing: " + anchorPath,
                "Spatial anchor inventory must contain 21 anchors");
        }

        [Test]
        public void ReplacementValidatorRejectsSerializedLocalNavMeshDataReference()
        {
            AssertReplacementMutationRejected((root, _) =>
            {
                var surface = VillageArtVillageBuilder.FindTransform(root, "Village/Navigation")?.GetComponent<NavMeshSurface>();
                Assert.That(surface, Is.Not.Null);
                surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
                Assert.That(surface.navMeshData, Is.Not.Null);
            },
                "NavMeshSurface.navMeshData at Village/Navigation must stay null",
                VillageNavMeshBaker.GeneratedAssetPath);
        }

        [Test]
        public void ReplacementValidatorRejectsBrokenDebugPanelReference()
        {
            AssertReplacementMutationRejected((root, _) =>
            {
                var view = VillageArtVillageBuilder.FindTransform(root, "Village/DebugCanvas/NpcNavigationPanel")?
                    .GetComponent<NpcNavigationDebugView>();
                Assert.That(view, Is.Not.Null);
                var serialized = new SerializedObject(view);
                var status = serialized.FindProperty("statusText");
                Assert.That(status, Is.Not.Null);
                status.objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            },
                "NpcNavigationPanel.statusText reference is missing at Village/DebugCanvas/NpcNavigationPanel");
        }

        [Test]
        public void SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene()
        {
            var activeBefore = SceneManager.GetActiveScene();
            var activeHandle = activeBefore.handle;
            var sceneCountBefore = SceneManager.sceneCount;
            var snapshot = SceneStateSnapshot.CreateForDiagnosticTest(
                activeBefore,
                activeHandle,
                true,
                1,
                "Ambient Probe");

            var exception = Assert.Throws<InvalidOperationException>(() =>
                snapshot.AssertSafeForAdditiveIsolation(nameof(VillageArtToolingTests)));

            Assert.That(exception, Is.Not.Null);
            Assert.That(exception.Message, Does.Contain("active="),
                "Isolation diagnostic must identify the active scene.\n" + exception.Message);
            Assert.That(exception.Message, Does.Contain("count=1"),
                "Isolation diagnostic must report the scene count.\n" + exception.Message);
            Assert.That(exception.Message, Does.Contain("<untitled>"),
                "Isolation diagnostic must identify the unsaved scene.\n" + exception.Message);
            Assert.That(exception.Message, Does.Contain("dirty=True"),
                "Isolation diagnostic must report dirty state.\n" + exception.Message);
            Assert.That(exception.Message, Does.Contain("names=[Ambient Probe]"),
                "Isolation diagnostic must identify scene roots.\n" + exception.Message);

            Assert.That(SceneManager.GetActiveScene().handle, Is.EqualTo(activeHandle),
                "Isolation validation changed the active scene while reporting a precondition failure.");
            Assert.That(SceneManager.sceneCount, Is.EqualTo(sceneCountBefore),
                "Isolation validation changed the scene collection while reporting a precondition failure.");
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

        private static void AssertReplacementMutationRejected(Action<Transform, Scene> mutate,
            params string[] expectedFragments)
        {
            var previousActive = SceneManager.GetActiveScene();
            var tempPath = CreateTemporarySceneCopy();
            var scene = OpenSceneIfNeeded(tempPath, out var openedByTest);
            try
            {
                var root = VillageArtVillageBuilder.FindVillageRoot(scene);
                Assert.That(root, Is.Not.Null);
                mutate(root, scene);
                Assert.That(EditorSceneManager.SaveScene(scene, tempPath), Is.True);

                var result = VillageArtVillageValidator.ValidateScene(scene, tempPath, true);
                var errors = string.Join("\n", result.Errors);
                Assert.That(result.Passed, Is.False, "Validator accepted a deliberately invalid replacement scene.");
                foreach (var expected in expectedFragments)
                {
                    Assert.That(errors, Does.Contain(expected), "Missing diagnostic fragment: " + expected + "\n" + errors);
                }
            }
            finally
            {
                CloseSceneIfOpenedByTest(scene, openedByTest, previousActive);
                DeleteTemporaryScene(tempPath);
            }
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

        private static string ComputeFileHash(string assetPath)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(assetPath)))
                .Replace("-", string.Empty);
        }

        private sealed class RuntimeSceneSnapshot
        {
            private RuntimeSceneSnapshot(int transformCount, int componentCount, string signature)
            {
                TransformCount = transformCount;
                ComponentCount = componentCount;
                Signature = signature;
            }

            public int TransformCount { get; }
            public int ComponentCount { get; }
            public string Signature { get; }

            public static RuntimeSceneSnapshot Capture(Transform villageRoot)
            {
                var runtimePaths = new[]
                {
                    "Village/WorldRuntime",
                    "Village/DebugCanvas",
                    "Village/EventSystem"
                };
                var runtimeRoots = new Transform[runtimePaths.Length];
                for (var index = 0; index < runtimePaths.Length; index++)
                {
                    runtimeRoots[index] = VillageArtVillageBuilder.FindTransform(villageRoot, runtimePaths[index]);
                    Assert.That(runtimeRoots[index], Is.Not.Null,
                        $"{runtimePaths[index]} is missing from the formal scene.");
                }

                var records = new List<string>();
                var transformCount = 0;
                var componentCount = 0;
                foreach (var runtimeRoot in runtimeRoots)
                {
                    var transforms = runtimeRoot.GetComponentsInChildren<Transform>(true);
                    transformCount += transforms.Length;
                    foreach (var transform in transforms)
                    {
                        var path = VillageArtVillageBuilder.GetTransformPath(transform);
                        records.Add($"transform|{path}|{transform.GetInstanceID()}");
                        foreach (var component in transform.GetComponents<Component>())
                        {
                            componentCount++;
                            records.Add(component == null
                                ? $"missing-component|{path}"
                                : $"component|{path}|{component.GetType().FullName}|{component.GetInstanceID()}");
                        }
                    }
                }

                var serializableTypes = new[]
                {
                    typeof(WorldBootstrap),
                    typeof(DayNightCycle),
                    typeof(RuntimeDebugUI)
                };
                var behaviours = runtimeRoots
                    .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                    .ToArray();
                foreach (var behaviour in behaviours)
                {
                    if (behaviour == null || !serializableTypes.Contains(behaviour.GetType()))
                    {
                        continue;
                    }

                    AppendObjectReferences(records, behaviour);
                }

                records.Sort(StringComparer.Ordinal);
                return new RuntimeSceneSnapshot(
                    transformCount,
                    componentCount,
                    string.Join("\n", records));
            }

            private static void AppendObjectReferences(ICollection<string> records, UnityEngine.Object target)
            {
                using (var serializedObject = new SerializedObject(target))
                {
                    var property = serializedObject.GetIterator();
                    var enterChildren = true;
                    while (property.NextVisible(enterChildren))
                    {
                        enterChildren = false;
                        if (property.propertyType != SerializedPropertyType.ObjectReference ||
                            property.name.StartsWith("m_", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        records.Add(
                            $"reference|{target.GetType().FullName}|{property.propertyPath}|{DescribeReference(property.objectReferenceValue)}");
                    }
                }
            }

            private static string DescribeReference(UnityEngine.Object value)
            {
                if (value == null)
                {
                    return "<null>";
                }

                if (AssetDatabase.Contains(value))
                {
                    return $"asset:{AssetDatabase.GetAssetPath(value)}";
                }

                if (value is Component component)
                {
                    return $"scene:{VillageArtVillageBuilder.GetTransformPath(component.transform)}:{value.GetInstanceID()}";
                }

                if (value is GameObject gameObject)
                {
                    return $"scene:{VillageArtVillageBuilder.GetTransformPath(gameObject.transform)}:{value.GetInstanceID()}";
                }

                return $"object:{value.GetInstanceID()}";
            }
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

            public static SceneStateSnapshot CreateForDiagnosticTest(
                Scene activeScene,
                int activeHandle,
                bool dirty,
                int rootCount,
                string rootNames)
            {
                var syntheticScene = new SceneRecord(
                    activeHandle,
                    string.Empty,
                    activeScene.name,
                    true,
                    dirty,
                    rootCount,
                    rootNames);
                return new SceneStateSnapshot(activeScene, new[] { syntheticScene });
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
                    : this(
                        scene.handle,
                        scene.path,
                        scene.name,
                        scene.isLoaded,
                        scene.isDirty,
                        scene.rootCount,
                        string.Join("|", scene.GetRootGameObjects().Select(root => root.name)))
                {
                }

                public SceneRecord(
                    int handle,
                    string path,
                    string name,
                    bool isLoaded,
                    bool isDirty,
                    int rootCount,
                    string rootNames)
                {
                    Handle = handle;
                    Path = path;
                    Name = name;
                    IsLoaded = isLoaded;
                    IsDirty = isDirty;
                    RootCount = rootCount;
                    RootNames = rootNames ?? string.Empty;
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

