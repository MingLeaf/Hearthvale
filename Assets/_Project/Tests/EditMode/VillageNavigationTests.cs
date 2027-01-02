using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Hearthvale.Agents;
using Hearthvale.Editor.Navigation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageNavigationTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";

        [SetUp]
        public void OpenFormalVillage()
        {
            EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
        }

        [TearDown]
        public void CloseFormalVillage()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void LocalNavMeshValidatesTwentyOneAnchorsAndBothBridgeDirections()
        {
            var valid = VillageNavigationValidator.TryValidateLoadedVillage(out var errors, out var report);

            Assert.That(valid, Is.True, string.Join("\n", errors));
            Assert.That(report, Does.Contain("errors=0").And.Contain("anchors=21").And.Contain("bridges=2"));
            Assert.That(report.Split('\n').Count(line => line.Contains("COMPLETE", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(21));
            Assert.That(report, Does.Contain("bridge\tbridge\tW->E\tstatus=PathComplete\tcrossesOwnBridge=True"));
            Assert.That(report, Does.Contain("bridge\tbridge\tE->W\tstatus=PathComplete\tcrossesOwnBridge=True"));
            Assert.That(report, Does.Contain("bridge\tbridge2\tW->E\tstatus=PathComplete\tcrossesOwnBridge=True"));
            Assert.That(report, Does.Contain("bridge\tbridge2\tE->W\tstatus=PathComplete\tcrossesOwnBridge=True"));
        }

        [Test]
        public void PublicRequestKeysResolveOnlyToApprovedVillageAnchors()
        {
            var scene = UnityEngine.Object.FindObjectOfType<LocationRegistryScene>();
            Assert.That(scene.TryRebuild(out var error), Is.True, error);
            var expected = new Dictionary<string, string>
            {
                ["tavern"] = "anchor.tavern.entrance",
                ["market_well"] = "anchor.market.well",
                ["market_bonfire"] = "anchor.market.bonfire",
                ["smithy"] = "anchor.smithy.entrance",
                ["farm_stable"] = "anchor.farm.stable_entrance"
            };
            Assert.That(NpcPublicPlaces.Labels.Keys, Is.EquivalentTo(expected.Keys));
            foreach (var pair in expected)
            {
                Assert.That(NpcPublicPlaces.TryResolve(pair.Key, scene.Registry, out var target), Is.True, pair.Key);
                Assert.That(target.Value, Is.EqualTo(pair.Value));
            }

            Assert.That(NpcPublicPlaces.TryResolve("anchor.farm.house_entrance", scene.Registry, out _), Is.False);
            Assert.That(NpcPublicPlaces.TryResolve("anchor.tavern.keeper_door", scene.Registry, out _), Is.False);
        }

        [Test]
        public void LocalNavMeshBuildPrecheckPassesAndGeneratedDataIsIgnored()
        {
            Assert.That(VillageNavMeshBaker.TryValidateLocalForBuild(out var error), Is.True, error);
            var manifest = File.ReadAllText(VillageNavMeshBaker.ManifestPath);
            Assert.That(manifest, Does.Contain("\"agentTypeId\": 0"));
            Assert.That(manifest, Does.Contain("\"walkableAreaMask\": 1"));
            Assert.That(manifest, Does.Contain("\"sourceFingerprint\""));
            Assert.That(manifest, Does.Contain("\"geometryFingerprint\""));
            Assert.That(manifest, Does.Contain("\"buildHeightMesh\": true"), "Precise height data must be part of the approved bake recipe.");

            var gitignore = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".gitignore")));
            Assert.That(gitignore, Does.Contain("/Assets/_Project/Navigation/"));
            Assert.That(AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath), Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath)),
                Is.EqualTo(VillageNavMeshBaker.GeneratedAssetPath));
        }

        [Test]
        public void LocalNavMeshBuildPrecheckRejectsMissingAndEmptyDataWithRecoveryCommand()
        {
            var sceneRoot = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            Assert.That(data, Is.Not.Null);

            Assert.That(VillageNavMeshBaker.TryValidateLocalForBuildData(
                sceneRoot, null, VillageNavMeshBaker.ManifestPath, out var missingError), Is.False);
            Assert.That(missingError, Does.Contain("Local NavMeshData is missing")
                .And.Contain("Rebake Local Village NavMesh")
                .And.Contain("BakeFromCommandLine"));

            var empty = new NavMeshData();
            try
            {
                Assert.That(VillageNavMeshBaker.TryValidateLocalForBuildData(
                    sceneRoot, empty, VillageNavMeshBaker.ManifestPath, out var emptyError), Is.False);
                Assert.That(emptyError, Does.Contain("geometryFingerprint")
                    .And.Contain("no vertices or triangles")
                    .And.Contain("Rebake Local Village NavMesh")
                    .And.Contain("BakeFromCommandLine"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(empty);
            }

            var missingManifest = Path.Combine(Path.GetTempPath(), "hearthvale-missing-" + Guid.NewGuid().ToString("N") + ".json");
            Assert.That(VillageNavMeshBaker.TryValidateLocalForBuildData(
                sceneRoot, data, missingManifest, out var manifestError), Is.False);
            Assert.That(manifestError, Does.Contain("Local NavMesh manifest is missing")
                .And.Contain("Rebake Local Village NavMesh")
                .And.Contain("BakeFromCommandLine"));
        }

        [Test]
        public void LocalNavMeshBuildPrecheckRejectsEachStaleManifestFieldWithFieldName()
        {
            var sceneRoot = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            var manifest = File.ReadAllText(VillageNavMeshBaker.ManifestPath);
            Assert.That(data, Is.Not.Null);
            var sourceToken = System.Text.RegularExpressions.Regex.Match(manifest, "\"sourceFingerprint\": \"[^\"]+\"").Value;
            var geometryToken = System.Text.RegularExpressions.Regex.Match(manifest, "\"geometryFingerprint\": \"[^\"]+\"").Value;
            Assert.That(sourceToken, Is.Not.Empty);
            Assert.That(geometryToken, Is.Not.Empty);
            var mutations = new[]
            {
                (From: "\"agentTypeId\": 0", To: "\"agentTypeId\": 1", Field: "agentTypeId"),
                (From: "\"walkableAreaMask\": 1", To: "\"walkableAreaMask\": 3", Field: "walkableAreaMask"),
                (From: "\"agentRadius\": 0.4000000059604645", To: "\"agentRadius\": 0.5", Field: "agentRadius"),
                (From: "\"agentHeight\": 1.7999999523162842", To: "\"agentHeight\": 2.0", Field: "agentHeight"),
                (From: "\"agentSlope\": 45.0", To: "\"agentSlope\": 30.0", Field: "agentSlope"),
                (From: "\"agentClimb\": 0.30000001192092898", To: "\"agentClimb\": 0.2", Field: "agentClimb"),
                (From: "\"voxelSize\": 0.125", To: "\"voxelSize\": 0.25", Field: "voxelSize"),
                (From: "\"tileSize\": 128", To: "\"tileSize\": 64", Field: "tileSize"),
                (From: "\"minRegionArea\": 2.0", To: "\"minRegionArea\": 3.0", Field: "minRegionArea"),
                (From: "\"buildHeightMesh\": true", To: "\"buildHeightMesh\": false", Field: "buildHeightMesh"),
                (From: sourceToken,
                    To: "\"sourceFingerprint\": \"" + new string('0', 64) + "\"", Field: "sourceFingerprint"),
                (From: geometryToken,
                    To: "\"geometryFingerprint\": \"" + new string('0', 64) + "\"", Field: "geometryFingerprint")
            };

            foreach (var mutation in mutations)
            {
                Assert.That(manifest, Does.Contain(mutation.From), "Manifest fixture mismatch for " + mutation.Field);
                var tempPath = WriteTemporaryManifest(manifest.Replace(mutation.From, mutation.To));
                try
                {
                    Assert.That(VillageNavMeshBaker.TryValidateLocalForBuildData(sceneRoot, data, tempPath, out var error), Is.False,
                        "Precheck accepted stale field " + mutation.Field);
                    Assert.That(error, Does.Contain("'" + mutation.Field + "'")
                        .And.Contain("Rebake Local Village NavMesh")
                        .And.Contain("BakeFromCommandLine"), mutation.Field + ": " + error);
                }
                finally
                {
                    File.Delete(tempPath);
                }
            }
        }

        [Test]
        public void ExcludedRuntimeColliderDoesNotChangeNavMeshBuildSourceFingerprint()
        {
            var sceneRoot = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            Assert.That(data, Is.Not.Null);

            var excluded = new GameObject("IllegalRuntimeBakeSource");
            excluded.transform.SetParent(sceneRoot.Find("Npcs"), false);
            excluded.AddComponent<BoxCollider>().size = Vector3.one;
            Physics.SyncTransforms();
            try
            {
                Assert.That(VillageNavMeshBaker.TryValidateLocalForBuildData(
                    sceneRoot, data, VillageNavMeshBaker.ManifestPath, out var after), Is.True,
                    "Runtime/third-party-style sources outside approved collision roots must stay excluded: " + after);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(excluded);
            }
        }

        [Test]
        public void NavigationValidatorRejectsWrongAgentIdAndDuplicateRuntimeComponents()
        {
            var root = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var navigation = root.Find("Navigation");
            var surface = navigation.GetComponent<NavMeshSurface>();
            Assert.That(surface, Is.Not.Null);
            surface.agentTypeID = 1;

            Assert.That(VillageNavigationValidator.TryValidateLoadedVillage(out var agentErrors, out _), Is.False);
            Assert.That(string.Join("\n", agentErrors), Does.Contain("NavMeshSurface agentTypeID").And.Contain("actual=1"));

            surface.agentTypeID = NpcSimulationPolicy.AgentTypeId;
            var duplicateNavigation = new GameObject("DuplicateNavigation");
            duplicateNavigation.transform.SetParent(root, false);
            duplicateNavigation.AddComponent<LocationRegistryScene>();
            duplicateNavigation.AddComponent<VillageNavMeshLoader>();
            duplicateNavigation.AddComponent<NavMeshSurface>();
            var duplicateCoordinator = new GameObject("DuplicateCoordinator");
            duplicateCoordinator.transform.SetParent(root, false);
            duplicateCoordinator.AddComponent<NpcSimulationCoordinator>();
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VillageNpcInstaller.NpcPrefabPath);
            Assert.That(npcPrefab, Is.Not.Null);
            var duplicateNpc = UnityEngine.Object.Instantiate(npcPrefab, root);
            duplicateNpc.name = "DuplicateFarmerMira";

            Assert.That(VillageNavigationValidator.TryValidateLoadedVillage(out var duplicateErrors, out _), Is.False);
            var message = string.Join("\n", duplicateErrors);
            Assert.That(message, Does.Contain("exactly one NavMeshSurface; actual=2"));
            Assert.That(message, Does.Contain("exactly one VillageNavMeshLoader; actual=2"));
            Assert.That(message, Does.Contain("exactly one LocationRegistryScene; actual=2"));
            Assert.That(message, Does.Contain("exactly one NpcSimulationCoordinator; actual=2"));
            Assert.That(message, Does.Contain("exactly five NpcRuntimeAgent; actual=6"));
        }

        [Test]
        public void NavigationValidatorRejectsMissingApprovedAnchorWithPath()
        {
            var root = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            const string missingPath = "Village/Landmarks/Market/Anchors/MarketBonfire";
            var missing = Find(root, missingPath);
            Assert.That(missing, Is.Not.Null);
            UnityEngine.Object.DestroyImmediate(missing.gameObject);

            Assert.That(VillageNavigationValidator.TryValidateLoadedVillage(out var errors, out _), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain("Missing approved anchor: " + missingPath));
        }

        [Test]
        public void ForbiddenAreaValidationNamesBuildingRoofWaterBedAndBoundaryViolations()
        {
            var root = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            Assert.That(data, Is.Not.Null);
            var instance = NavMesh.AddNavMeshData(data);
            Vector3[] vertices;
            try
            {
                var triangulation = NavMesh.CalculateTriangulation();
                Assert.That(triangulation.vertices, Is.Not.Null.And.Length.GreaterThan(0));
                vertices = triangulation.vertices.ToArray();
            }
            finally
            {
                if (instance.valid)
                {
                    instance.Remove();
                }
            }

            var injected = new List<Vector3>(vertices);
            const string buildingPath = "Village/Landmarks/Farm/Collision/Buildings/Plane.021";
            var building = Find(root, buildingPath)?.GetComponent<Collider>();
            Assert.That(building, Is.Not.Null);
            injected.Add(new Vector3(building.bounds.center.x, building.bounds.min.y + 0.5f, building.bounds.center.z));
            injected.Add(new Vector3(building.bounds.center.x, building.bounds.max.y - 0.25f, building.bounds.center.z));
            var water = Find(root, "Village/Environment/Collision/Water/water")?.GetComponent<Collider>();
            var bed = Find(root, "Village/Environment/Collision/LargeObstacles/water-bed")?.GetComponent<Collider>();
            Assert.That(water, Is.Not.Null);
            Assert.That(bed, Is.Not.Null);
            injected.Add(water.bounds.center);
            injected.Add(bed.bounds.center);
            var boundary = Find(root, "Village/Environment/SafetyBoundary");
            Assert.That(boundary, Is.Not.Null);
            var boundaryColliders = boundary.GetComponentsInChildren<Collider>(true);
            Assert.That(boundaryColliders, Has.Length.EqualTo(4));
            var union = boundaryColliders[0].bounds;
            foreach (var boundaryCollider in boundaryColliders)
            {
                union.Encapsulate(boundaryCollider.bounds);
            }

            injected.Add(new Vector3(union.min.x - 1f, union.min.y, union.center.z));
            Assert.That(VillageNavigationValidator.TryValidateForbiddenNavMeshAreas(
                root, injected.ToArray(), out var errors), Is.False);
            var message = string.Join("\n", errors);
            Assert.That(message, Does.Contain("building/roof bounds").And.Contain(buildingPath));
            Assert.That(message, Does.Contain("water/bed bounds").And.Contain("Village/Environment/Collision/Water/water"));
            Assert.That(message, Does.Contain("Village/Environment/Collision/LargeObstacles/water-bed"));
            Assert.That(message, Does.Contain("outside the SafetyBoundary union"));
        }

        [Test]
        public void BridgeRouteValidationFailsClosedWhenNoBridgeDeckConnectivityExists()
        {
            var root = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(VillageNpcInstaller.NavigationConfigPath);
            Assert.That(config, Is.Not.Null);
            NavMesh.RemoveAllNavMeshData();

            Assert.That(VillageNavigationValidator.TryValidateBridgeRoutes(root, config, out var errors), Is.False);
            var message = string.Join("\n", errors);
            Assert.That(message, Does.Contain("Bridge 'bridge'").And.Contain("Bridge 'bridge2'"));
            Assert.That(message, Does.Contain("valid west/east adjacent outdoor endpoints"));
        }

        [Test]
        public void LoaderReportsMissingSurfaceWrongAgentMissingDataAndEmptyData()
        {
            var withoutSurface = new GameObject("LoaderWithoutSurface");
            try
            {
                var loader = withoutSurface.AddComponent<VillageNavMeshLoader>();
                Assert.That(loader.TryLoad(out var surfaceError), Is.False);
                Assert.That(surfaceError, Does.Contain("requires a NavMeshSurface"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(withoutSurface);
            }

            var wrongAgent = new GameObject("LoaderWrongAgent");
            try
            {
                var surface = wrongAgent.AddComponent<NavMeshSurface>();
                surface.agentTypeID = 1;
                var loader = wrongAgent.AddComponent<VillageNavMeshLoader>();
                Assert.That(loader.TryLoad(out var agentError), Is.False);
                Assert.That(agentError, Does.Contain("NavMeshSurface agentTypeID").And.Contain("actual=1"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wrongAgent);
            }

            var dataHost = new GameObject("LoaderDataValidation");
            NavMeshData empty = null;
            try
            {
                var surface = dataHost.AddComponent<NavMeshSurface>();
                surface.agentTypeID = NpcSimulationPolicy.AgentTypeId;
                var loader = dataHost.AddComponent<VillageNavMeshLoader>();
                Assert.That(loader.TryLoadData(null, out var missingError), Is.False);
                Assert.That(missingError, Does.Contain("Local NavMeshData is missing")
                    .And.Contain("Resources path 'Navigation/VillageNavMesh'")
                    .And.Contain("Rebake Local Village NavMesh")
                    .And.Contain("BakeFromCommandLine"));
                Assert.That(loader.IsLoaded, Is.False);
                Assert.That(surface.navMeshData, Is.Null);

                empty = new NavMeshData();
                Assert.That(loader.TryLoadData(empty, out var emptyError), Is.False);
                Assert.That(emptyError, Does.Contain("no navigation polygons"));
                Assert.That(loader.IsLoaded, Is.False);
                Assert.That(loader.LoadedData, Is.Null);
                Assert.That(surface.navMeshData, Is.Null);
            }
            finally
            {
                if (empty != null)
                {
                    UnityEngine.Object.DestroyImmediate(empty);
                }

                UnityEngine.Object.DestroyImmediate(dataHost);
            }
        }

        [Test]
        public void StandingValidationRejectsBuildingsWaterAndBridgeEdges()
        {
            var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(VillageNpcInstaller.NavigationConfigPath);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(data, Is.Not.Null);
            var root = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var validator = new NpcNavigationSpaceValidator();
            var instance = NavMesh.AddNavMeshData(data);
            try
            {
                var safe = Find(root, VillageNpcInstaller.FarmFieldWorkPath);
                Assert.That(validator.TryEvaluateStanding(safe.position, config, out _), Is.True);

                var building = Find(root, "Village/Landmarks/Farm/Collision/Buildings/Plane.021")?.GetComponent<Collider>();
                Assert.That(building, Is.Not.Null);
                var insideBuilding = new Vector3(building.bounds.center.x, building.bounds.min.y + 0.5f, building.bounds.center.z);
                Assert.That(validator.TryEvaluateStanding(insideBuilding, config, out var buildingResult), Is.False);
                Assert.That(buildingResult.Failure, Is.Not.EqualTo(StandingValidationFailure.None));

                var water = Find(root, "Village/Environment/Collision/Water/water")?.GetComponent<Collider>();
                Assert.That(water, Is.Not.Null);
                var waterPoint = new Vector3(water.bounds.center.x, water.bounds.max.y + 1f, water.bounds.center.z);
                Assert.That(validator.TryEvaluateStanding(waterPoint, config, out _), Is.False);

                var bridge = Find(root, "Village/Environment/Collision/Bridges/bridge")?.GetComponent<Collider>();
                Assert.That(bridge, Is.Not.Null);
                var edgePoint = new Vector3(bridge.bounds.center.x, bridge.bounds.center.y + 0.4f, bridge.bounds.min.z - 1f);
                Assert.That(validator.TryEvaluateStanding(edgePoint, config, out _), Is.False);
            }
            finally
            {
                if (instance.valid)
                {
                    instance.Remove();
                }
            }
        }

        [Test]
        public void PreciseHeightMeshKeepsBridge2EastLandingStandable()
        {
            var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(VillageNpcInstaller.NavigationConfigPath);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(data, Is.Not.Null);

            var validator = new NpcNavigationSpaceValidator();
            var instance = NavMesh.AddNavMeshData(data);
            try
            {
                var landing = new Vector3(-2.401f, 0.058f, 0.081f);
                Assert.That(validator.TryEvaluateStanding(landing, config, out var result), Is.True,
                    $"Bridge2 east landing must be standable: failure={result.Failure}, nav={result.NavMeshPosition}, support={result.SupportPosition}.");
                Assert.That(Mathf.Abs(result.NavMeshPosition.y - result.SupportPosition.y),
                    Is.LessThanOrEqualTo(config.SupportHeightTolerance));
            }
            finally
            {
                if (instance.valid)
                {
                    instance.Remove();
                }
            }
        }

        [Test]
        public void NavigationSpaceValidatorRejectsSegmentBlockedByBuilding()
        {
            var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(VillageNpcInstaller.NavigationConfigPath);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
            var root = SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
            var validator = new NpcNavigationSpaceValidator();
            var instance = NavMesh.AddNavMeshData(data);
            try
            {
                var building = Find(root, "Village/Landmarks/Farm/Collision/Buildings/Plane.021")?.GetComponent<Collider>();
                Assert.That(building, Is.Not.Null);
                var from = new Vector3(building.bounds.min.x - 1f, building.bounds.center.y, building.bounds.center.z);
                var to = new Vector3(building.bounds.max.x + 1f, building.bounds.center.y, building.bounds.center.z);
                var fromValid = NavMesh.SamplePosition(from, out var fromHit, 4f, NpcSimulationPolicy.WalkableAreaMask);
                var toValid = NavMesh.SamplePosition(to, out var toHit, 4f, NpcSimulationPolicy.WalkableAreaMask);
                if (!fromValid || !toValid)
                {
                    Assert.Pass("No navigable sample exists across the building AABB; negative sampling already proves exclusion.");
                }

                Assert.That(validator.TryCheckSegment(fromHit.position, toHit.position, out _), Is.False,
                    "A segment through the building volume must not be accepted as a clear NavMesh segment.");
            }
            finally
            {
                if (instance.valid)
                {
                    instance.Remove();
                }
            }
        }

        private static Transform Find(Transform root, string path)
        {
            var parts = path.Split('/');
            if (!string.Equals(parts[0], root.name, StringComparison.Ordinal))
            {
                return null;
            }

            var current = root;
            for (var index = 1; index < parts.Length && current != null; index++)
            {
                current = current.Find(parts[index]);
            }

            return current;
        }

        private static string WriteTemporaryManifest(string content)
        {
            var path = Path.Combine(Path.GetTempPath(), "hearthvale-nav-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return path;
        }
    }
}


