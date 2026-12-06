using System;
using System.Linq;
using Hearthvale.Editor.VillageArt;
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
        private const float ClearanceTolerance = 0.01f;

        private static readonly string[] MainRoads =
        {
            "Village/Environment/Roads/MainRoad_NorthSouth",
            "Village/Environment/Roads/MainRoad_EastWest"
        };

        private static readonly string[] SpurRoads =
        {
            "Village/Environment/Roads/SpurRoad_Farm",
            "Village/Environment/Roads/SpurRoad_Smithy",
            "Village/Environment/Roads/SpurRoad_Tavern",
            "Village/Environment/Roads/SpurRoad_Residences"
        };

        private static readonly string[] BuildingCollisions =
        {
            "Village/Landmarks/Farm/Art/HV_Farm_House/Collision",
            "Village/Landmarks/Farm/Art/HV_Farm_Stable/Collision",
            "Village/Landmarks/Smithy/Art/HV_Smithy_Blacksmith/Collision",
            "Village/Landmarks/Tavern/Art/HV_Tavern_Inn/Collision",
            "Village/Landmarks/Residences/Art/HV_Residence_A/Collision",
            "Village/Landmarks/Residences/Art/HV_Residence_B/Collision",
            "Village/Landmarks/Residences/Art/HV_Residence_C/Collision"
        };

        private static readonly (string Road, string Target)[] SpurTargets =
        {
            ("Village/Environment/Roads/SpurRoad_Farm", "Village/Landmarks/Farm/Art/HV_Farm_Stable/Collision"),
            ("Village/Environment/Roads/SpurRoad_Smithy", "Village/Landmarks/Smithy/Art/HV_Smithy_Blacksmith/Collision"),
            ("Village/Environment/Roads/SpurRoad_Tavern", "Village/Landmarks/Tavern/Art/HV_Tavern_Inn/Collision"),
            ("Village/Environment/Roads/SpurRoad_Residences", "Village/Landmarks/Residences/Art/HV_Residence_A/Collision")
        };

        private static readonly string[] LargeRockCollisions = Enumerable.Range(1, 6)
            .Select(index => $"Village/Environment/Woodland/Art/HV_Rock_{index:00}/Collision")
            .ToArray();

        private Scene scene;
        private bool openedByTest;

        [SetUp]
        public void OpenVillageAdditively()
        {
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
            if (openedByTest && scene.IsValid() && scene.isLoaded)
            {
                Assert.That(EditorSceneManager.CloseScene(scene, true), Is.True);
            }
        }

        [Test]
        public void RequiredZonesAndNamedRootsExist()
        {
            var requiredPaths = new[]
            {
                "Village/Environment/Ground",
                "Village/Environment/Roads",
                "Village/Environment/Woodland",
                "Village/Environment/SafetyBoundary",
                "Village/Landmarks/Market",
                "Village/Landmarks/Farm",
                "Village/Landmarks/Smithy",
                "Village/Landmarks/Tavern",
                "Village/Landmarks/Residences",
                "Village/Markers/PlayerSpawn",
                "Village/Lighting/Directional Light",
                "Village/Camera/VillageCamera"
            };

            foreach (var path in requiredPaths)
            {
                Assert.That(FindTransform(path), Is.Not.Null, $"Required Village object is missing: {path}");
            }
        }

        [Test]
        public void SafetyBoundaryIsInvisibleClosedAndAlignedToGround()
        {
            var groundBounds = RequiredBoxCollider("Village/Environment/Ground").bounds;
            var boundaryRoot = FindTransform(VillageArtSafetyBoundary.RootPath);
            Assert.That(boundaryRoot, Is.Not.Null, "Village safety boundary root is missing.");
            Assert.That(boundaryRoot.parent.name, Is.EqualTo("Environment"));
            Assert.That(PrefabUtility.IsPartOfPrefabInstance(boundaryRoot.gameObject), Is.False,
                "Safety boundary must be a scene-owned hierarchy, not a Prefab instance.");
            Assert.That(boundaryRoot.GetComponentsInChildren<Transform>(true)
                    .Count(transform => transform.name == VillageArtSafetyBoundary.RootName),
                Is.EqualTo(1),
                "Safety boundary root name must be unique.");
            Assert.That(boundaryRoot.GetComponents<Component>().Select(component => component.GetType()), Is.EqualTo(new[] { typeof(Transform) }),
                "Safety boundary root must contain only Transform.");
            Assert.That(boundaryRoot.GetComponent<Renderer>(), Is.Null);
            Assert.That(boundaryRoot.GetComponent<Rigidbody>(), Is.Null);
            Assert.That(boundaryRoot.GetComponents<MonoBehaviour>(), Is.Empty);
            AssertExactStaticFlags(boundaryRoot.gameObject, "Safety boundary root");

            var children = boundaryRoot.Cast<Transform>().ToArray();
            Assert.That(children.Select(child => child.name), Is.EquivalentTo(VillageArtSafetyBoundary.SegmentNames),
                "Safety boundary must contain exactly the four approved segments.");
            var definitions = VillageArtSafetyBoundary.GetSegments(groundBounds);
            var segmentBounds = new Bounds[definitions.Count];
            for (var index = 0; index < definitions.Count; index++)
            {
                var definition = definitions[index];
                var matching = children.Where(child => child.name == definition.Name).ToArray();
                Assert.That(matching, Has.Length.EqualTo(1), $"Safety boundary segment must be unique: {definition.Path}");

                var segment = matching[0];
                Assert.That(segment.GetComponents<Component>().Select(component => component.GetType()),
                    Is.EqualTo(new[] { typeof(Transform), typeof(BoxCollider) }),
                    $"Safety boundary segment must contain only Transform and BoxCollider: {definition.Path}");
                Assert.That(segment.GetComponent<Renderer>(), Is.Null, $"Safety boundary segment must be invisible: {definition.Path}");
                Assert.That(segment.GetComponent<Rigidbody>(), Is.Null, $"Safety boundary segment must be static: {definition.Path}");
                Assert.That(segment.GetComponents<MonoBehaviour>(), Is.Empty, $"Safety boundary segment must not contain scripts: {definition.Path}");
                AssertExactStaticFlags(segment.gameObject, definition.Path);

                var collider = segment.GetComponent<BoxCollider>();
                Assert.That(collider, Is.Not.Null);
                Assert.That(collider.enabled, Is.True);
                Assert.That(collider.isTrigger, Is.False);
                Assert.That(collider.sharedMaterial, Is.Null);
                Assert.That(Vector3.Distance(collider.center, Vector3.zero), Is.LessThanOrEqualTo(ClearanceTolerance));
                Assert.That(Vector3.Distance(segment.localPosition, boundaryRoot.InverseTransformPoint(definition.Center)),
                    Is.LessThanOrEqualTo(ClearanceTolerance));
                Assert.That(Vector3.Distance(segment.localScale, Vector3.one), Is.LessThanOrEqualTo(ClearanceTolerance));
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(segment.localEulerAngles.x, 0f)), Is.LessThanOrEqualTo(ClearanceTolerance));
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(segment.localEulerAngles.y, 0f)), Is.LessThanOrEqualTo(ClearanceTolerance));
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(segment.localEulerAngles.z, 0f)), Is.LessThanOrEqualTo(ClearanceTolerance));
                Assert.That(Vector3.Distance(collider.size, definition.Size), Is.LessThanOrEqualTo(ClearanceTolerance),
                    $"Safety boundary Collider size differs from the measured contract: {definition.Path}");
                Assert.That(collider.bounds.size.y, Is.GreaterThanOrEqualTo(VillageArtSafetyBoundary.WallHeight - ClearanceTolerance));
                Assert.That(Vector3.Distance(collider.bounds.center, definition.Center), Is.LessThanOrEqualTo(ClearanceTolerance),
                    $"Safety boundary Collider center differs from Ground alignment: {definition.Path}");
                segmentBounds[index] = collider.bounds;
            }

            Assert.That(segmentBounds[0].min.z, Is.EqualTo(groundBounds.max.z).Within(ClearanceTolerance));
            Assert.That(segmentBounds[1].min.x, Is.EqualTo(groundBounds.max.x).Within(ClearanceTolerance));
            Assert.That(segmentBounds[2].max.z, Is.EqualTo(groundBounds.min.z).Within(ClearanceTolerance));
            Assert.That(segmentBounds[3].max.x, Is.EqualTo(groundBounds.min.x).Within(ClearanceTolerance));

            for (var index = 0; index < segmentBounds.Length; index++)
            {
                Assert.That(VillageArtSafetyBoundary.OverlapsAtCorner(segmentBounds[index], segmentBounds[(index + 1) % segmentBounds.Length]),
                    Is.True,
                    $"Safety boundary corners are not closed at segment index {index}.");
            }

            foreach (var roadPath in MainRoads.Concat(SpurRoads))
            {
                foreach (var collider in RequiredBoxCollider(roadPath).GetComponents<Collider>())
                {
                    AssertInsideGround(groundBounds, collider.bounds, roadPath);
                }
            }

            var spawn = FindTransform("Village/Markers/PlayerSpawn");
            Assert.That(spawn, Is.Not.Null);
            Assert.That(VillageArtSafetyBoundary.ContainsPoint(groundBounds, spawn.position), Is.True,
                "PlayerSpawn must remain inside the safety boundary.");

            var anchors = FindVillageRoot().GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.parent != null && transform.parent.name == "Anchors")
                .ToArray();
            Assert.That(anchors, Is.Not.Empty);
            foreach (var anchor in anchors)
            {
                Assert.That(VillageArtSafetyBoundary.ContainsPoint(groundBounds, anchor.position), Is.True,
                    $"Spatial anchor lies outside the map safety boundary: {anchor.name}");
            }
        }

        private static void AssertExactStaticFlags(GameObject gameObject, string path)
        {
            var flags = GameObjectUtility.GetStaticEditorFlags(gameObject);
            Assert.That(flags, Is.EqualTo(VillageArtSafetyBoundary.RequiredStaticFlags),
                $"Safety boundary static flags differ from the approved exact set: {path}");
            Assert.That((flags & StaticEditorFlags.NavigationStatic), Is.EqualTo((StaticEditorFlags)0),
                $"Safety boundary must not be NavigationStatic: {path}");
        }

        private static void AssertInsideGround(Bounds ground, Bounds candidate, string path)
        {
            Assert.That(VillageArtSafetyBoundary.IsInside(ground, candidate), Is.True,
                $"Collider crosses the map safety boundary: {path}");
        }
        [Test]
        public void RoadsAndGroundUseMeasuredWidths()
        {
            var groundBounds = RequiredBoxCollider("Village/Environment/Ground").bounds;
            Assert.That(groundBounds.size.x + ClearanceTolerance, Is.GreaterThanOrEqualTo(80f));
            Assert.That(groundBounds.size.z + ClearanceTolerance, Is.GreaterThanOrEqualTo(80f));

            foreach (var path in MainRoads)
            {
                var bounds = RequiredBoxCollider(path).bounds;
                var width = IsNorthSouth(path) ? bounds.size.x : bounds.size.z;
                Assert.That(width + ClearanceTolerance, Is.GreaterThanOrEqualTo(4f),
                    $"Main road Collider is narrower than 4 m: {path}; width={width:F3}");
            }

            foreach (var path in SpurRoads)
            {
                var bounds = RequiredBoxCollider(path).bounds;
                var width = IsNorthSouth(path) ? bounds.size.x : bounds.size.z;
                Assert.That(width + ClearanceTolerance, Is.GreaterThanOrEqualTo(3f),
                    $"Spur road Collider is narrower than 3 m: {path}; width={width:F3}");
            }
        }

        [Test]
        public void SpurRoadsConnectMainRoutesToRequiredAreas()
        {
            var mainRoadColliders = MainRoads.Select(RequiredBoxCollider).ToArray();
            foreach (var (roadPath, targetPath) in SpurTargets)
            {
                var spur = RequiredBoxCollider(roadPath);
                Assert.That(
                    mainRoadColliders.Any(main => VillageArtPlanarGeometry.Clearance(spur, main) <= ClearanceTolerance),
                    Is.True,
                    $"{roadPath} Collider does not meet a main road Collider.");

                var target = RequiredCollider(targetPath);
                var clearance = VillageArtPlanarGeometry.Clearance(spur, target);
                Assert.That(
                    clearance,
                    Is.LessThanOrEqualTo(6f + ClearanceTolerance),
                    $"{roadPath} does not reach its required area; target={targetPath}, Collider clearance={clearance:F3}");
            }
        }

        [Test]
        public void BuildingsRemainOutsideRoadCorridorsWithTwoMeterClearance()
        {
            var roadColliders = MainRoads.Concat(SpurRoads)
                .Select(path => (Path: path, Collider: RequiredCollider(path)))
                .ToArray();

            foreach (var buildingPath in BuildingCollisions)
            {
                var building = RequiredCollider(buildingPath);
                foreach (var road in roadColliders)
                {
                    var clearance = VillageArtPlanarGeometry.Clearance(building, road.Collider);
                    Assert.That(
                        clearance + ClearanceTolerance,
                        Is.GreaterThanOrEqualTo(2f),
                        $"{buildingPath} has less than 2 m Collider clearance from {road.Path}; clearance={clearance:F3}");
                }
            }
        }

        [Test]
        public void PrincipalBuildingsKeepAtLeastTwoMetersSeparation()
        {
            var buildings = BuildingCollisions
                .Select(path =>
                {
                    var visualPath = path.Substring(0, path.Length - "/Collision".Length) + "/Visual";
                    return new
                    {
                        Path = path,
                        VisualBounds = AggregateRendererBounds(visualPath),
                        Collider = RequiredCollider(path)
                    };
                })
                .ToArray();

            foreach (var building in buildings)
            {
                Assert.That(building.VisualBounds.size.x, Is.GreaterThan(0f), $"{building.Path} has no measurable Visual Bounds.");
                Assert.That(building.VisualBounds.size.z, Is.GreaterThan(0f), $"{building.Path} has no measurable Visual Bounds.");
            }

            for (var first = 0; first < buildings.Length; first++)
            {
                for (var second = first + 1; second < buildings.Length; second++)
                {
                    var clearance = VillageArtPlanarGeometry.Clearance(buildings[first].Collider, buildings[second].Collider);
                    Assert.That(
                        clearance + ClearanceTolerance,
                        Is.GreaterThanOrEqualTo(2f),
                        $"{buildings[first].Path} and {buildings[second].Path} have less than 2 m Collider separation; clearance={clearance:F3}");
                }
            }
        }

        [Test]
        public void WoodlandTrunksStayClearOfRoadsAndBuildings()
        {
            var treeNames = new System.Collections.Generic.HashSet<string>(VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);
            var trees = VillageArtVillageLayout.Placements
                .Where(placement => treeNames.Contains(placement.PrefabName))
                .ToArray();
            Assert.That(trees.Length, Is.GreaterThanOrEqualTo(32), "Village must contain at least 32 tree instances.");
            Assert.That(trees.Select(tree => tree.PrefabName).Distinct().Count(), Is.GreaterThanOrEqualTo(2),
                "Woodland must use more than one tree species.");
            Assert.That(trees.All(tree => tree.Scale >= 0.8f && tree.Scale <= 1.25f), Is.True,
                "Tree scales must remain within the approved 0.8-1.25 range.");

            var roadColliders = MainRoads.Concat(SpurRoads).Select(RequiredCollider).ToArray();
            var buildingColliders = BuildingCollisions.Select(RequiredCollider).ToArray();
            var spawn = FindTransform("Village/Markers/PlayerSpawn");
            Assert.That(spawn, Is.Not.Null);

            foreach (var tree in trees)
            {
                var collisionPath = tree.ObjectPath + "/Collision";
                var collision = FindTransform(collisionPath);
                Assert.That(collision, Is.Not.Null, $"Tree Collision root is missing: {collisionPath}");
                var capsules = collision.GetComponents<CapsuleCollider>().Where(collider => collider.enabled && !collider.isTrigger).ToArray();
                Assert.That(capsules, Is.Not.Empty, $"Tree trunk Collision must use an enabled CapsuleCollider: {collisionPath}");
                Assert.That(collision.GetComponents<MeshCollider>().Where(collider => collider.enabled).ToArray(), Is.Empty,
                    $"Tree trunk Collision must not use MeshCollider: {collisionPath}");
                Assert.That(AggregateRendererBounds(tree.ObjectPath + "/Visual").size.y, Is.GreaterThan(0f),
                    $"Tree Visual Bounds are missing: {tree.ObjectPath}");

                foreach (var capsule in capsules)
                {
                    foreach (var road in roadColliders)
                    {
                        var clearance = VillageArtPlanarGeometry.Clearance(capsule, road);
                        Assert.That(clearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(2f),
                            $"{collisionPath} is closer than 2 m to a road Collider; clearance={clearance:F3}");
                    }

                    foreach (var building in buildingColliders)
                    {
                        var clearance = VillageArtPlanarGeometry.Clearance(capsule, building);
                        Assert.That(clearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(2f),
                            $"{collisionPath} is closer than 2 m to a building Collider; clearance={clearance:F3}");
                    }

                    var spawnClearance = VillageArtPlanarGeometry.Clearance(spawn.position, capsule);
                    Assert.That(spawnClearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(1f),
                        $"{collisionPath} is closer than 1 m to PlayerSpawn; clearance={spawnClearance:F3}");
                }
            }

            foreach (var rockPath in LargeRockCollisions)
            {
                var rock = RequiredCollider(rockPath);
                foreach (var road in roadColliders)
                {
                    var clearance = VillageArtPlanarGeometry.Clearance(rock, road);
                    Assert.That(clearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(2f),
                        $"{rockPath} is closer than 2 m to a road Collider; clearance={clearance:F3}");
                }

                foreach (var building in buildingColliders)
                {
                    var clearance = VillageArtPlanarGeometry.Clearance(rock, building);
                    Assert.That(clearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(2f),
                        $"{rockPath} is closer than 2 m to a building Collider; clearance={clearance:F3}");
                }

                var spawnClearance = VillageArtPlanarGeometry.Clearance(spawn.position, rock);
                Assert.That(spawnClearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(1f),
                    $"{rockPath} is closer than 1 m to PlayerSpawn; clearance={spawnClearance:F3}");
            }
        }

        [Test]
        public void PerimeterForestFormsNaturalBoundaryInsideGround()
        {
            var treeNames = new System.Collections.Generic.HashSet<string>(VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);
            var trees = VillageArtVillageLayout.Placements
                .Where(placement => treeNames.Contains(placement.PrefabName))
                .ToArray();
            var boundaryTrees = trees
                .Where(tree => tree.Position.z >= 35.5f || tree.Position.z <= -35.5f ||
                               tree.Position.x >= 35.5f || tree.Position.x <= -35.5f)
                .ToArray();

            Assert.That(boundaryTrees.Length, Is.GreaterThanOrEqualTo(40),
                "The four-sided forest buffer must contain a substantial number of trees.");

            var sides = new (string Name, VillageArtPlacementDefinition[] Trees)[]
            {
                ("north", trees.Where(tree => tree.Position.z >= 35.5f).ToArray()),
                ("south", trees.Where(tree => tree.Position.z <= -35.5f).ToArray()),
                ("east", trees.Where(tree => tree.Position.x >= 35.5f).ToArray()),
                ("west", trees.Where(tree => tree.Position.x <= -35.5f).ToArray())
            };

            foreach (var side in sides)
            {
                Assert.That(side.Trees.Length, Is.GreaterThanOrEqualTo(10),
                    $"Boundary forest side '{side.Name}' has fewer than 10 trees.");
            }

            Assert.That(boundaryTrees.Select(tree => tree.PrefabName).Distinct().Count(), Is.GreaterThanOrEqualTo(4),
                "Boundary forest must use at least four approved tree species.");
            Assert.That(boundaryTrees.All(tree => treeNames.Contains(tree.PrefabName)), Is.True,
                "Boundary forest contains a tree prefab outside the approved manifest.");

            var groundBounds = RequiredBoxCollider("Village/Environment/Ground").bounds;
            foreach (var tree in boundaryTrees)
            {
                var collision = FindTransform(tree.ObjectPath + "/Collision");
                Assert.That(collision, Is.Not.Null, $"Boundary tree Collision root is missing: {tree.ObjectPath}");
                var capsules = collision.GetComponents<CapsuleCollider>()
                    .Where(collider => collider.enabled && !collider.isTrigger)
                    .ToArray();
                Assert.That(capsules, Is.Not.Empty,
                    $"Boundary tree must use an enabled trunk CapsuleCollider: {tree.ObjectPath}");

                foreach (var capsule in capsules)
                {
                    var bounds = capsule.bounds;
                    Assert.That(bounds.min.x + ClearanceTolerance, Is.GreaterThanOrEqualTo(groundBounds.min.x),
                        $"Boundary tree trunk extends outside the ground on the west: {tree.ObjectPath}");
                    Assert.That(bounds.max.x - ClearanceTolerance, Is.LessThanOrEqualTo(groundBounds.max.x),
                        $"Boundary tree trunk extends outside the ground on the east: {tree.ObjectPath}");
                    Assert.That(bounds.min.z + ClearanceTolerance, Is.GreaterThanOrEqualTo(groundBounds.min.z),
                        $"Boundary tree trunk extends outside the ground on the south: {tree.ObjectPath}");
                    Assert.That(bounds.max.z - ClearanceTolerance, Is.LessThanOrEqualTo(groundBounds.max.z),
                        $"Boundary tree trunk extends outside the ground on the north: {tree.ObjectPath}");
                }
            }
        }

        [Test]
        public void SpawnLightingAndCameraAreUsable()
        {
            var groundBounds = RequiredBoxCollider("Village/Environment/Ground").bounds;
            var spawn = FindTransform("Village/Markers/PlayerSpawn");
            Assert.That(spawn, Is.Not.Null);
            Assert.That(spawn.position.y, Is.InRange(0.01f, 0.5f));
            Assert.That(spawn.position.x, Is.InRange(groundBounds.min.x, groundBounds.max.x));
            Assert.That(spawn.position.z, Is.InRange(groundBounds.min.z, groundBounds.max.z));

            var obstacles = FindVillageRoot().GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.enabled && !collider.isTrigger && !IsSurfaceCollider(collider.transform))
                .ToArray();
            if (obstacles.Length > 0)
            {
                var clearance = obstacles.Min(collider => VillageArtPlanarGeometry.Clearance(spawn.position, collider));
                Assert.That(clearance + ClearanceTolerance, Is.GreaterThanOrEqualTo(1f),
                    $"PlayerSpawn lacks 1 m Collider clearance; clearance={clearance:F3}");
            }

            var directionalLights = FindVillageRoot().GetComponentsInChildren<Light>(true)
                .Where(light => light.type == LightType.Directional)
                .ToArray();
            Assert.That(directionalLights, Has.Length.EqualTo(1));
            Assert.That(directionalLights[0].shadows, Is.EqualTo(LightShadows.Soft));
            Assert.That(RenderSettings.sun, Is.SameAs(directionalLights[0]));

            var cameras = FindVillageRoot().GetComponentsInChildren<Camera>(true);
            Assert.That(cameras, Has.Length.EqualTo(1));
            var camera = FindTransform("Village/Camera/VillageCamera").GetComponent<Camera>();
            Assert.That(camera, Is.Not.Null);
            Assert.That(cameras[0], Is.SameAs(camera));
            Assert.That(camera.CompareTag("MainCamera"), Is.True);
            Assert.That(camera.enabled, Is.True);
            Assert.That(camera.fieldOfView, Is.EqualTo(45f).Within(ClearanceTolerance));
            Assert.That(camera.transform.position.y, Is.GreaterThan(10f));
            Assert.That(camera.transform.eulerAngles.x, Is.InRange(20f, 70f));
            Assert.That(camera.GetComponents<MonoBehaviour>(), Is.Empty,
                "VillageCamera must remain fixed and must not contain a controller script.");
        }

        private Transform FindVillageRoot()
        {
            var root = scene.GetRootGameObjects().SingleOrDefault(gameObject => gameObject.name == "Village");
            Assert.That(root, Is.Not.Null, "Village scene must contain exactly one Village root.");
            return root.transform;
        }

        private Transform FindTransform(string path)
        {
            return VillageArtVillageBuilder.FindTransform(FindVillageRoot(), path);
        }

        private BoxCollider RequiredBoxCollider(string path)
        {
            var colliders = GetEnabledColliders(path).OfType<BoxCollider>().ToArray();
            Assert.That(colliders, Has.Length.EqualTo(1), $"Expected exactly one enabled BoxCollider: {path}");
            return colliders[0];
        }

        private Collider RequiredCollider(string path)
        {
            var colliders = GetEnabledColliders(path);
            Assert.That(colliders, Has.Length.EqualTo(1), $"Expected exactly one enabled non-trigger Collider: {path}");
            return colliders[0];
        }

        private Collider[] GetEnabledColliders(string path)
        {
            var transform = FindTransform(path);
            Assert.That(transform, Is.Not.Null, $"Cannot inspect missing Collider root: {path}");
            var colliders = transform.GetComponents<Collider>()
                .Where(collider => collider.enabled && !collider.isTrigger)
                .ToArray();
            Assert.That(colliders, Is.Not.Empty, $"Object has no enabled non-trigger Collider: {path}");
            return colliders;
        }

        private Bounds AggregateRendererBounds(string path)
        {
            var transform = FindTransform(path);
            Assert.That(transform, Is.Not.Null, $"Cannot measure missing Visual root: {path}");
            var renderers = transform.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.enabled)
                .ToArray();
            Assert.That(renderers, Is.Not.Empty, $"Visual root has no enabled Renderer: {path}");

            var bounds = renderers[0].bounds;
            for (var index = 1; index < renderers.Length; index++)
            {
                bounds.Encapsulate(renderers[index].bounds);
            }

            return bounds;
        }

        private static bool IsSurfaceCollider(Transform transform)
        {
            if (VillageArtSafetyBoundary.IsSafetyBoundaryTransform(transform))
        {
            return true;
        }

        for (var current = transform; current != null; current = current.parent)
            {
                if (current.name == "Ground" || current.name == "Roads")
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNorthSouth(string path)
        {
            return path.EndsWith("MainRoad_NorthSouth", StringComparison.Ordinal);
        }
    }
}
