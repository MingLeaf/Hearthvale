using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageLayoutTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";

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

        private static readonly string[] BuildingWalls =
        {
            "Village/Landmarks/Farm/FarmShed/Walls",
            "Village/Landmarks/Smithy/SmithyBuilding/Walls",
            "Village/Landmarks/Tavern/TavernBuilding/Walls",
            "Village/Landmarks/Residences/Residence_A/Walls",
            "Village/Landmarks/Residences/Residence_B/Walls",
            "Village/Landmarks/Residences/Residence_C/Walls"
        };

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
        public void RoadsAndGroundUseMeasuredWidths()
        {
            var groundBounds = RendererBounds("Village/Environment/Ground");
            Assert.That(groundBounds.size.x, Is.GreaterThanOrEqualTo(80f));
            Assert.That(groundBounds.size.z, Is.GreaterThanOrEqualTo(80f));

            foreach (var path in MainRoads)
            {
                var bounds = RendererBounds(path);
                var width = IsNorthSouth(path) ? bounds.size.x : bounds.size.z;
                Assert.That(width, Is.GreaterThanOrEqualTo(4f), $"Main road is narrower than 4 m: {path}");
            }

            foreach (var path in SpurRoads)
            {
                var bounds = RendererBounds(path);
                var width = IsNorthSouth(path) ? bounds.size.x : bounds.size.z;
                Assert.That(width, Is.GreaterThanOrEqualTo(3f), $"Spur road is narrower than 3 m: {path}");
            }
        }

        [Test]
        public void SpurRoadsConnectMainRoutesToRequiredAreas()
        {
            var mainRoadBounds = MainRoads.Select(RendererBounds).ToArray();
            var targets = new[]
            {
                "Village/Landmarks/Farm/FarmGround",
                "Village/Landmarks/Smithy/SmithyBuilding/Walls",
                "Village/Landmarks/Tavern/TavernBuilding/Walls",
                "Village/Landmarks/Residences/Residence_A/Walls"
            };

            for (var i = 0; i < SpurRoads.Length; i++)
            {
                var spurBounds = RendererBounds(SpurRoads[i]);
                Assert.That(
                    mainRoadBounds.Any(mainBounds => mainBounds.Intersects(spurBounds)),
                    Is.True,
                    $"{SpurRoads[i]} does not meet a main road.");

                var targetBounds = RendererBounds(targets[i]);
                Assert.That(
                    PlanarClearance(spurBounds, targetBounds),
                    Is.LessThanOrEqualTo(3f),
                    $"{SpurRoads[i]} does not reach its required area.");
            }
        }

        [Test]
        public void BuildingsRemainOutsideRoadCorridorsWithTwoMeterClearance()
        {
            var roadBounds = MainRoads.Concat(SpurRoads).Select(RendererBounds).ToArray();
            var buildingBounds = BuildingWalls.ToDictionary(path => path, RendererBounds);

            foreach (var building in buildingBounds)
            {
                foreach (var road in roadBounds)
                {
                    Assert.That(
                        building.Value.Intersects(road),
                        Is.False,
                        $"{building.Key} intrudes into a road corridor.");
                    Assert.That(
                        PlanarClearance(building.Value, road),
                        Is.GreaterThanOrEqualTo(1.99f),
                        $"{building.Key} has less than 2 m clearance from a road corridor.");
                }
            }
        }

        [Test]
        public void PrincipalBuildingsKeepAtLeastTwoMetersSeparation()
        {
            var buildings = BuildingWalls.Select(path => new { Path = path, Bounds = RendererBounds(path) }).ToArray();
            for (var i = 0; i < buildings.Length; i++)
            {
                for (var j = i + 1; j < buildings.Length; j++)
                {
                    Assert.That(
                        PlanarClearance(buildings[i].Bounds, buildings[j].Bounds),
                        Is.GreaterThanOrEqualTo(1.99f),
                        $"{buildings[i].Path} and {buildings[j].Path} are closer than 2 m.");
                }
            }
        }

        [Test]
        public void WoodlandTrunksStayClearOfRoadsAndBuildings()
        {
            var woodland = FindTransform("Village/Environment/Woodland");
            Assert.That(woodland, Is.Not.Null);
            var trunks = woodland
                .GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.name == "Trunk")
                .ToArray();
            Assert.That(trunks.Length, Is.GreaterThanOrEqualTo(32));

            var roads = MainRoads.Concat(SpurRoads).Select(RendererBounds).ToArray();
            var buildings = BuildingWalls.Select(RendererBounds).ToArray();
            foreach (var trunk in trunks)
            {
                foreach (var road in roads)
                {
                    Assert.That(road.Intersects(trunk.bounds), Is.False, $"{trunk.name} intrudes into a road corridor.");
                }

                foreach (var building in buildings)
                {
                    Assert.That(
                        PlanarClearance(trunk.bounds, building),
                        Is.GreaterThanOrEqualTo(1.99f),
                        $"{trunk.transform.parent.name} is closer than 2 m to a building.");
                }
            }
        }

        [Test]
        public void SpawnLightingAndCameraAreUsable()
        {
            var groundBounds = RendererBounds("Village/Environment/Ground");
            var spawn = FindTransform("Village/Markers/PlayerSpawn");
            Assert.That(spawn, Is.Not.Null);
            Assert.That(spawn.position.y, Is.InRange(0.01f, 0.5f));
            Assert.That(spawn.position.x, Is.InRange(groundBounds.min.x, groundBounds.max.x));
            Assert.That(spawn.position.z, Is.InRange(groundBounds.min.z, groundBounds.max.z));
            foreach (var buildingPath in BuildingWalls)
            {
                var buildingBounds = RendererBounds(buildingPath);
                Assert.That(
                    ContainsPlanarPoint(buildingBounds, spawn.position),
                    Is.False,
                    $"PlayerSpawn overlaps {buildingPath}.");
            }

            var light = FindTransform("Village/Lighting/Directional Light").GetComponent<Light>();
            Assert.That(light, Is.Not.Null);
            Assert.That(light.type, Is.EqualTo(LightType.Directional));
            Assert.That(light.shadows, Is.EqualTo(LightShadows.Soft));

            var camera = FindTransform("Village/Camera/VillageCamera").GetComponent<Camera>();
            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.CompareTag("MainCamera"), Is.True);
            Assert.That(camera.enabled, Is.True);
            Assert.That(camera.fieldOfView, Is.EqualTo(45f).Within(0.01f));
            Assert.That(camera.transform.position.y, Is.GreaterThan(10f));
            Assert.That(camera.transform.eulerAngles.x, Is.InRange(20f, 70f));
        }

        private Transform FindTransform(string path)
        {
            var parts = path.Split('/');
            Transform current = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == parts[0])
                {
                    current = root.transform;
                    break;
                }
            }

            for (var i = 1; current != null && i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
            }

            return current;
        }

        private Bounds RendererBounds(string path)
        {
            var transform = FindTransform(path);
            Assert.That(transform, Is.Not.Null, $"Cannot measure missing object: {path}");
            var renderer = transform.GetComponent<Renderer>();
            Assert.That(renderer, Is.Not.Null, $"Object has no renderer: {path}");
            return renderer.bounds;
        }

        private static bool IsNorthSouth(string path)
        {
            return path.EndsWith("MainRoad_NorthSouth") || path.EndsWith("SpurRoad_ResidenceCross");
        }

        private static float PlanarClearance(Bounds first, Bounds second)
        {
            var x = Mathf.Max(0f, Mathf.Max(first.min.x - second.max.x, second.min.x - first.max.x));
            var z = Mathf.Max(0f, Mathf.Max(first.min.z - second.max.z, second.min.z - first.max.z));
            return Mathf.Sqrt(x * x + z * z);
        }

        private static bool ContainsPlanarPoint(Bounds bounds, Vector3 point)
        {
            return point.x >= bounds.min.x && point.x <= bounds.max.x &&
                   point.z >= bounds.min.z && point.z <= bounds.max.z;
        }
    }
}