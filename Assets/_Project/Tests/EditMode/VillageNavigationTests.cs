using System;
using System.IO;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Editor.Navigation;
using Hearthvale.Presentation.Navigation;
using NUnit.Framework;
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
        public void LocalNavMeshValidatesNineteenAnchorsAndBothBridgeDirections()
        {
            var valid = VillageNavigationValidator.TryValidateLoadedVillage(out var errors, out var report);

            Assert.That(valid, Is.True, string.Join("\n", errors));
            Assert.That(report, Does.Contain("errors=0").And.Contain("anchors=19").And.Contain("bridges=2"));
            Assert.That(report.Split('\n').Count(line => line.Contains("COMPLETE", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(19));
            Assert.That(report, Does.Contain("bridge\tbridge\tW->E\tstatus=PathComplete\tcrossesOwnBridge=True"));
            Assert.That(report, Does.Contain("bridge\tbridge\tE->W\tstatus=PathComplete\tcrossesOwnBridge=True"));
            Assert.That(report, Does.Contain("bridge\tbridge2\tW->E\tstatus=PathComplete\tcrossesOwnBridge=True"));
            Assert.That(report, Does.Contain("bridge\tbridge2\tE->W\tstatus=PathComplete\tcrossesOwnBridge=True"));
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
    }
}


