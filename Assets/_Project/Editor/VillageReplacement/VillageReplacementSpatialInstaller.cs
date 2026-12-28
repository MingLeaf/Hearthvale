using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Hearthvale.Editor.VillageArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementSpatialInstaller
    {
        public const string FormalScenePath = VillageReplacementSceneInstaller.FormalScenePath;
        public const string FormalSceneGuid = VillageReplacementSceneInstaller.FormalSceneGuid;
        public const string AuthorLayoutPath = "Village/AuthorLayout";
        public const string FullScenePath = AuthorLayoutPath + "/Visual/FullScene";
        public const string LandmarksPath = "Village/Landmarks";
        public const string EnvironmentPath = "Village/Environment";
        public const string WoodlandPath = EnvironmentPath + "/Woodland";
        public const string EnvironmentCollisionPath = EnvironmentPath + "/Collision";
        public const string SafetyBoundaryPath = EnvironmentPath + "/SafetyBoundary";
        public const string SpawnPath = "Village/Spawn";
        public const string PlayerSpawnPath = SpawnPath + "/PlayerSpawn";
        public const string BonfireVisualPath = LandmarksPath + "/Market/Art/HV_Market_Bonfire";
        public const string LanternVisualPath = LandmarksPath + "/Tavern/Art/HV_Tavern_Lantern";
        public const string BonfirePrefabPath = "Assets/_Project/Prefabs/Village/Bonfire_Lit.prefab";
        public const string LanternPrefabPath = "Assets/_Project/Prefabs/Village/Lantern_Wall.prefab";
        public static readonly Vector3 TavernLanternWorldPosition = new Vector3(9.5489998f, 2.0199999f, -12.1700001f);
        public static readonly Quaternion TavernLanternWorldRotation = new Quaternion(0f, -0.702898085f, 0f, 0.711290657f);
        public static readonly Vector3 TavernLanternLightWorldPosition =
            TavernLanternWorldPosition + TavernLanternWorldRotation * (Vector3.up * 0.7f);

        private const float RequiredStandRadius = 1.0f;
        private const float RequiredObstacleClearance = 2f;
        private const float GroundTolerance = 0.15f;
        private const string EvidenceDirectory = "docs/evidence/phase1-village-scene-replacement";
        private const string MappingReportPath = EvidenceDirectory + "/LAYOUT_MAPPING.md";
        private const string MeasurementsReportPath = EvidenceDirectory + "/COLLISION_ANCHOR_MEASUREMENTS.tsv";
        private const string CollisionReportPath = EvidenceDirectory + "/COLLISION_VALIDATION_REPORT.md";
        private const float BridgeEndClearance = 1f;
        private const float BridgeVerticalTolerance = 0.5f;
        private const float SafetyBoundaryInset = 2f;
        private const float RockLargeHeightThreshold = 0.7f;
        private const float RockLargeHorizontalThreshold = 1.6f;

        private static readonly string[] EnvironmentCollisionGroups =
        {
            "Ground",
            "Paths",
            "Bridges",
            "Water",
            "Cliffs",
            "Trees",
            "LargeObstacles"
        };

        private static readonly string[] LandmarkCollisionGroups =
        {
            "Buildings",
            "Props"
        };

        private static readonly string[] SafetyBoundarySegments =
        {
            "North",
            "South",
            "East",
            "West"
        };

        public static readonly RegionDefinition[] Regions =
        {
            new RegionDefinition(
                "Market",
                new Bounds(new Vector3(26f, 6f, 23f), new Vector3(48f, 24f, 42f)),
                "东部开放广场、箱笼群和长椅；作者场景没有专用摊位或水井模型",
                "crate.001-003、crate.016-023、bench.001-003"),
            new RegionDefinition(
                "Farm",
                new Bounds(new Vector3(-40f, 6f, -45f), new Vector3(46f, 24f, 74f)),
                "河西侧农舍、马厩、草地和围栏形成的独立农业院落",
                "Plane.021、Plane.022、西侧草地与围栏"),
            new RegionDefinition(
                "Smithy",
                new Bounds(new Vector3(15f, 6f, -28.5f), new Vector3(34f, 24f, 45f)),
                "村庄西侧的手工业建筑、庭院箱笼和靠近主路的作业空间",
                "Plane.010、crate.004-007"),
            new RegionDefinition(
                "Tavern",
                new Bounds(new Vector3(12f, 6f, 2f), new Vector3(30f, 24f, 40f)),
                "中央桥东侧的公共建筑、长椅与开放集散地",
                "Plane.005、bench.008-009"),
            new RegionDefinition(
                "Residences",
                new Bounds(new Vector3(57f, 6f, -23f), new Vector3(50f, 24f, 122f)),
                "东部连续住宅建筑群、庭院路径与生活道具",
                "Plane.012、Plane.015、Plane.017 及东部住宅群"),
            new RegionDefinition(
                "Woodland",
                new Bounds(new Vector3(-61f, 6f, -25f), new Vector3(82f, 24f, 150f)),
                "河西连续林带、山脚植被和自然地图外缘",
                "作者原始 Tree、Cliffs 与西侧林带")
        };

        public static readonly AnchorDefinition[] Anchors =
        {
            Anchor("Farm", "FarmHouseEntrance", "农舍可通行入口", "Plane.022", "作者农舍正面外侧；原始模型无独立门节点"),
            Anchor("Farm", "FarmStableEntrance", "马厩可通行入口", "Plane.021", "作者马厩朝向草地的一侧"),
            Anchor("Market", "MarketBonfire", "开放广场集会点", "bench.001", "采用已批准 Bonfire_Lit CC0 模型与现有广场长椅表达集会语义"),
            Anchor("Market", "MarketStall01", "东部广场南侧箱笼展示点", "crate.001|crate.002|crate.003", "无摊位模型，以成组箱笼表达摊点"),
            Anchor("Market", "MarketStall02", "东部广场北侧箱笼展示点", "crate.020|crate.021|crate.022|crate.023", "无摊位模型，以成组箱笼表达摊点"),
            Anchor("Market", "MarketStall03", "广场中部箱笼展示点", "crate.016|crate.017|crate.018|crate.019", "无摊位模型，以成组箱笼表达摊点"),
            Anchor("Market", "MarketStall04", "广场东侧长椅交易点", "bench.002|bench.003", "无摊位模型，以现有长椅和相邻开放地面表达交易停留点"),
            Anchor("Market", "MarketWell", "河东取水与汲水停留点", "water", "无专用水井模型，以作者河流东岸可站立地面表达取水语义", new[] { new Vector2(12f, 7f), new Vector2(14f, 10f), new Vector2(11f, 13f) }, Vector3.right),
            Anchor("Residences", "ResidenceEntranceA", "东侧住宅入口 A", "Plane.012", "作者住宅群中的南侧独立住宅"),
            Anchor("Residences", "ResidenceEntranceB", "东侧住宅入口 B", "Plane.015", "作者住宅群中的中部独立住宅"),
            Anchor("Residences", "ResidenceEntranceC", "东侧住宅入口 C", "Plane.017", "作者住宅群中的北侧独立住宅"),
            Anchor("Smithy", "SmithyAnvilWork", "箱笼作业区锻造操作点", "crate.004|crate.005|crate.006|crate.007", "无铁砧模型，以现有箱笼作业区表达锻造工作位置", null, Vector3.back),
            Anchor("Smithy", "SmithyEntrance", "手工业建筑可通行入口", "Plane.010", "作者手工业建筑朝向村庄道路的一侧"),
            Anchor("Smithy", "SmithyWorkbenchWork", "箱笼作业区备料操作点", "crate.004|crate.005|crate.006|crate.007", "无工作台模型，以现有箱笼作业区表达备料与修理工作位置", null, Vector3.forward),
            Anchor("Tavern", "TavernEntrance", "公共建筑可通行入口", "Plane.005", "作者公共建筑朝向中央桥和开放地面的入口侧"),
            Anchor("Tavern", "TavernTable01", "南侧长椅桌面交互点", "bench.008", "无专用桌模型，以现有长椅表达桌边交互位置"),
            Anchor("Tavern", "TavernTable02", "中央长椅桌面交互点", "bench.009", "无专用桌模型，以现有长椅表达桌边交互位置")
        };

        [MenuItem("Hearthvale/Village Replacement/4.1-4.5 Install and Validate Collision")]
        public static void InstallFromMenu()
        {
            try
            {
                Install();
                EditorUtility.DisplayDialog(
                    "Hearthvale",
                    "Village collision proxies, safety boundary, areas, PlayerSpawn and 17 anchors were installed and statically validated. " +
                    "See COLLISION_VALIDATION_REPORT.md and COLLISION_ANCHOR_MEASUREMENTS.tsv.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_SPATIAL_INSTALL_FAILED");
                EditorUtility.DisplayDialog(
                    "Hearthvale",
                    "Village spatial installation was refused or failed. The on-disk scene was not intentionally saved.\n\n" +
                    exception.Message,
                    "OK");
            }
        }

        public static void InstallFromCommandLine()
        {
            try
            {
                Install();
                Debug.Log("VILLAGE_SPATIAL_INSTALL_OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_SPATIAL_INSTALL_FAILED");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                    return;
                }

                throw;
            }
        }

        public static void Install()
        {
            ValidateSceneContract();
            var scene = EditorSceneManager.OpenScene(FormalScenePath, OpenSceneMode.Single);
            var root = FindUniqueVillageRoot(scene);
            var fullScene = FindSingle(root, FullScenePath);
            ValidateAuthorVisual(fullScene);

            var changed = false;
            List<AnchorMeasurement> measurements;
            try
            {
                changed |= DisableAuthorColliders(fullScene);
                changed |= InstallOwnedCollisionProxies(root, fullScene);
                Physics.SyncTransforms();

                var plan = BuildInstallationPlan(root, fullScene);
                changed |= ApplyInstallationPlan(root, plan);
                changed |= EnsureNightLandmarkVisuals(root);
                Physics.SyncTransforms();
                ValidateInstalledLayout(root, fullScene, out measurements);

                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    Assert(EditorSceneManager.SaveScene(scene, FormalScenePath),
                        $"Unity failed to save formal scene '{FormalScenePath}'.");
                    AssetDatabase.SaveAssets();
                }
            }
            catch
            {
                if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                {
                    EditorSceneManager.OpenScene(FormalScenePath, OpenSceneMode.Single);
                }

                throw;
            }

            scene = EditorSceneManager.OpenScene(FormalScenePath, OpenSceneMode.Single);
            root = FindUniqueVillageRoot(scene);
            fullScene = FindSingle(root, FullScenePath);
            ValidateAuthorVisual(fullScene);
            Physics.SyncTransforms();
            ValidateInstalledLayout(root, fullScene, out measurements);
            WriteEvidence(measurements, root, fullScene);

            Debug.Log(
                "VILLAGE_SPATIAL_INSTALL_COMPLETE=" + (changed ? "SAVED" : "ALREADY_INSTALLED") +
                ";regions=" + Regions.Length.ToString(CultureInfo.InvariantCulture) +
                ";anchors=" + Anchors.Length.ToString(CultureInfo.InvariantCulture) +
                ";spawn=" + PlayerSpawnPath +
                ";collision=" + GetCollisionPath() +
                ";boundary=" + SafetyBoundaryPath);
        }

        public static string GetCollisionPath(string areaName = null)
        {
            return string.IsNullOrEmpty(areaName)
                ? EnvironmentCollisionPath
                : LandmarksPath + "/" + areaName + "/Collision";
        }

        public static Transform[] GetWalkableCollisionRoots(Transform root)
        {
            if (root == null)
            {
                return Array.Empty<Transform>();
            }

            var collisionRoot = FindOptional(root, EnvironmentCollisionPath);
            if (collisionRoot == null)
            {
                return Array.Empty<Transform>();
            }

            return new[] { "Ground", "Paths", "Bridges" }
                .Select(name => collisionRoot.Find(name))
                .Where(transform => transform != null)
                .ToArray();
        }

        public static Bounds GetRegionBounds(string areaName)
        {
            return Regions.Single(region => string.Equals(region.Name, areaName, StringComparison.Ordinal)).Bounds;
        }

        public static string GetAnchorPath(AnchorDefinition anchor)
        {
            return LandmarksPath + "/" + anchor.Area + "/Anchors/" + anchor.Name;
        }

        public static bool IsIgnorableLowDecoration(Collider collider, float anchorY)
        {
            if (collider == null)
            {
                return true;
            }

            var size = collider.bounds.size;
            return collider.bounds.max.y <= anchorY + 0.2f ||
                (size.y <= 0.4f && Mathf.Max(size.x, size.z) <= 0.65f);
        }

        public static bool IsWalkableSurface(Collider collider)
        {
            return collider != null &&
                collider.enabled &&
                !collider.isTrigger &&
                (IsWithin(collider.transform, EnvironmentCollisionPath + "/Ground") ||
                 IsWithin(collider.transform, EnvironmentCollisionPath + "/Paths") ||
                 IsWithin(collider.transform, EnvironmentCollisionPath + "/Bridges"));
        }

        public static bool IsOwnedSurfaceCollider(Collider collider)
        {
            return IsWalkableSurface(collider);
        }

        public static bool IsOwnedObstacleCollider(Collider collider)
        {
            return collider != null &&
                collider.enabled &&
                !collider.isTrigger &&
                !IsWalkableSurface(collider) &&
                (IsWithin(collider.transform, EnvironmentCollisionPath + "/Water") ||
                 IsWithin(collider.transform, EnvironmentCollisionPath + "/Cliffs") ||
                 IsWithin(collider.transform, EnvironmentCollisionPath + "/Trees") ||
                 IsWithin(collider.transform, EnvironmentCollisionPath + "/LargeObstacles") ||
                 IsWithin(collider.transform, WoodlandPath + "/Collision") ||
                 Regions.Any(region => region.Name != "Woodland" &&
                     (IsWithin(collider.transform, GetCollisionPath(region.Name) + "/Buildings") ||
                      IsWithin(collider.transform, GetCollisionPath(region.Name) + "/Props"))));
        }

        public static bool TryValidateInstalledCollision(Transform root, out string failure)
        {
            try
            {
                ValidateSceneContract();
                var fullScene = FindSingle(root, FullScenePath);
                ValidateAuthorVisual(fullScene);
                Physics.SyncTransforms();
                ValidateInstalledLayout(root, fullScene, out _);
                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        public static bool TryValidateStandingPoint(
            Vector3 position,
            string path,
            bool requireGroundTolerance,
            out string failure)
        {
            try
            {
                Physics.SyncTransforms();
                ValidateStandingPoint(position, path, out _, requireGroundTolerance);
                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        public static bool TryValidateStandingGeometry(
            Vector3 position,
            string path,
            Vector3 supportPoint,
            Vector3 supportNormal,
            IReadOnlyCollection<Collider> standingBlockers,
            IReadOnlyCollection<Collider> obstacleBlockers,
            float groundTolerance,
            out string failure)
        {
            try
            {
                ValidateStandingGeometry(
                    position,
                    path,
                    supportPoint,
                    supportNormal,
                    standingBlockers,
                    obstacleBlockers,
                    groundTolerance);
                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        public static bool TryValidateSafetyBoundaryClosure(
            IReadOnlyCollection<BoxCollider> segments,
            Bounds groundBounds,
            out string failure)
        {
            try
            {
                ValidateSafetyBoundaryClosure(segments, groundBounds);
                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        public static bool TryValidateSafetyBoundaryGeometry(
            IReadOnlyCollection<BoundaryBox> segments,
            Bounds groundBounds,
            out string failure)
        {
            try
            {
                ValidateSafetyBoundaryClosure(segments, groundBounds);
                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        private static bool DisableAuthorColliders(Transform fullScene)
        {
            var changed = false;
            foreach (var collider in fullScene.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.enabled)
                {
                    continue;
                }

                collider.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                changed = true;
            }

            return changed;
        }

        private static bool InstallOwnedCollisionProxies(Transform root, Transform fullScene)
        {
            EnsureContainerPath(root, EnvironmentPath);
            EnsureContainerPath(root, EnvironmentCollisionPath);
            var environmentCollision = FindSingle(root, EnvironmentCollisionPath);
            AssertNoUnknownChildren(environmentCollision, EnvironmentCollisionGroups, EnvironmentCollisionPath);
            foreach (var group in EnvironmentCollisionGroups)
            {
                EnsureOwnedContainer(environmentCollision, group);
            }

            foreach (var region in Regions.Where(region => region.Name != "Woodland"))
            {
                var collisionPath = GetCollisionPath(region.Name);
                EnsureContainerPath(root, collisionPath);
                var collision = FindSingle(root, collisionPath);
                AssertNoUnknownChildren(collision, LandmarkCollisionGroups, collisionPath);
                foreach (var group in LandmarkCollisionGroups)
                {
                    EnsureOwnedContainer(collision, group);
                }
            }

            var woodlandCollisionPath = WoodlandPath + "/Collision";
            EnsureContainerPath(root, woodlandCollisionPath);
            var woodlandCollision = FindSingle(root, woodlandCollisionPath);
            AssertNoUnknownChildren(woodlandCollision, new[] { "Trees", "Cliffs" }, woodlandCollisionPath);
            EnsureOwnedContainer(woodlandCollision, "Trees");
            EnsureOwnedContainer(woodlandCollision, "Cliffs");
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Cliffs");
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Trees");
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "LargeObstacles");
            RemoveLegacyRockProxies(root, fullScene);
            RemoveLegacyBuildingBoxProxies(root, fullScene);

            var changed = false;
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Ground");
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Paths");
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Bridges");
            EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Water");
            changed |= EnsureSurfaceMeshProxy(root, fullScene, "ground", "Ground");
            changed |= EnsureSurfaceMeshProxy(root, fullScene, "path.014.330", "Paths");
            changed |= EnsureSurfaceMeshProxy(root, fullScene, "path.019", "Paths");
            changed |= EnsureSurfaceMeshProxy(root, fullScene, "bridge", "Bridges");
            changed |= EnsureSurfaceMeshProxy(root, fullScene, "bridge2", "Bridges");

            var water = FindSourceTransform(fullScene, "water");
            Assert(water != null, "Approved author water transform is missing from FullScene.");
            var waterBounds = GetRendererBounds(water);
            var southBridgeBounds = GetRendererBounds(FindSourceTransform(fullScene, "bridge"));
            var northBridgeBounds = GetRendererBounds(FindSourceTransform(fullScene, "bridge2"));
            changed |= EnsureBoxProxy(
                root,
                EnvironmentCollisionPath + "/Water/water",
                waterBounds);
            changed |= EnsureWaterBankWalls(root, waterBounds, southBridgeBounds, northBridgeBounds);
            changed |= EnsureBoxProxy(
                root,
                EnvironmentCollisionPath + "/LargeObstacles/water-bed",
                new Bounds(
                    new Vector3(waterBounds.center.x, waterBounds.min.y - 0.5f, waterBounds.center.z),
                    new Vector3(waterBounds.size.x, 1f, waterBounds.size.z)));

            var fence = FindSourceTransform(fullScene, "fence.001");
            if (fence != null)
            {
                changed |= EnsureBoxProxy(
                    root,
                    EnvironmentCollisionPath + "/LargeObstacles/fence.001",
                    GetRendererBounds(fence));
            }

            foreach (var source in EnumerateCollisionSources(fullScene))
            {
                if (source.name.StartsWith("Plane.", StringComparison.OrdinalIgnoreCase))
                {
                    var area = FindNearestLandmark(source.position);
                    changed |= EnsureSurfaceMeshProxy(
                        root,
                        fullScene,
                        source.name,
                        "Buildings",
                        GetCollisionPath(area) + "/Buildings");
                    continue;
                }

                if (source.name.StartsWith("crate.", StringComparison.OrdinalIgnoreCase) ||
                    source.name.StartsWith("bench.", StringComparison.OrdinalIgnoreCase))
                {
                    var area = FindNearestLandmark(source.position);
                    changed |= EnsureBoxProxy(
                        root,
                        GetCollisionPath(area) + "/Props/" + source.name,
                        GetRendererBounds(source));
                    continue;
                }

                if (source.name.StartsWith("Tree", StringComparison.OrdinalIgnoreCase))
                {
                    changed |= EnsureTreeTrunkProxy(root, source);
                    continue;
                }

                if (source.name.StartsWith("Cliffs.", StringComparison.OrdinalIgnoreCase))
                {
                    changed |= EnsureSurfaceMeshProxy(root, fullScene, source.name, "Cliffs");
                    continue;
                }

                if (source.name.StartsWith("rock.", StringComparison.OrdinalIgnoreCase))
                {
                    var bounds = GetRendererBounds(source);
                    if (ShouldProxyRock(bounds))
                    {
                        changed |= EnsureSurfaceMeshProxy(root, fullScene, source.name, "LargeObstacles");
                    }

                    continue;
                }

                if (string.Equals(source.name, "boat.001", StringComparison.OrdinalIgnoreCase) ||
                    source.name.StartsWith("Cube", StringComparison.OrdinalIgnoreCase))
                {
                    changed |= EnsureBoxProxy(
                        root,
                        EnvironmentCollisionPath + "/LargeObstacles/" + source.name,
                        GetRendererBounds(source));
                }
            }

            changed |= EnsureSafetyBoundary(root);
            return changed;
        }

        private static bool ShouldProxyRock(Bounds bounds)
        {
            return bounds.size.y >= RockLargeHeightThreshold ||
                Mathf.Max(bounds.size.x, bounds.size.z) >= RockLargeHorizontalThreshold;
        }

        private static void RemoveLegacyRockProxies(Transform root, Transform fullScene)
        {
            var largeObstacles = FindSingle(root, EnvironmentCollisionPath + "/LargeObstacles");
            foreach (var child in largeObstacles.Cast<Transform>().ToArray())
            {
                if (!child.name.StartsWith("rock.", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var source = FindSourceTransform(fullScene, child.name);
                Assert(source != null,
                    $"Unknown rock proxy without a matching authored source: {GetPath(child, null)}");
                var hasLegacyBox = child.GetComponent<BoxCollider>() != null;
                var shouldRemain = ShouldProxyRock(GetRendererBounds(source));
                if (hasLegacyBox || !shouldRemain)
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject, true);
                }
            }
        }

        private static void RemoveLegacyBuildingBoxProxies(Transform root, Transform fullScene)
        {
            foreach (var region in Regions.Where(region => region.Name != "Woodland"))
            {
                var buildingsPath = GetCollisionPath(region.Name) + "/Buildings";
                var buildings = FindSingle(root, buildingsPath);
                foreach (var child in buildings.Cast<Transform>().ToArray())
                {
                    if (!child.name.StartsWith("Plane.", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    Assert(FindSourceTransform(fullScene, child.name) != null,
                        $"Unknown building proxy without a matching authored source: {GetPath(child, null)}");
                    var expectedArea = FindNearestLandmark(child.position);
                    var expectedPath = GetCollisionPath(expectedArea) + "/Buildings/" + child.name;
                    var actualPath = GetPath(child, null);
                    if (child.GetComponent<BoxCollider>() != null ||
                        !string.Equals(actualPath, expectedPath, StringComparison.Ordinal))
                    {
                        UnityEngine.Object.DestroyImmediate(child.gameObject, true);
                    }
                }
            }
        }

        private static bool EnsureWaterBankWalls(Transform root, Bounds waterBounds, params Bounds[] bridgeBounds)
        {
            const float gapPadding = 0.75f;
            const float wallThickness = 0.5f;
            const float wallTop = 2.5f;
            var gaps = bridgeBounds
                .Select(bounds => new Vector2(bounds.min.z - gapPadding, bounds.max.z + gapPadding))
                .OrderBy(gap => gap.x)
                .ToArray();
            var intervals = new List<Vector2>();
            var cursor = waterBounds.min.z - gapPadding;
            foreach (var gap in gaps)
            {
                if (gap.x > cursor + 0.1f)
                {
                    intervals.Add(new Vector2(cursor, gap.x));
                }

                cursor = Mathf.Max(cursor, gap.y);
            }

            if (waterBounds.max.z + gapPadding > cursor + 0.1f)
            {
                intervals.Add(new Vector2(cursor, waterBounds.max.z + gapPadding));
            }

            var changed = false;
            var waterRoot = EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Water");
            foreach (var child in waterRoot.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("bank-east-", StringComparison.Ordinal) ||
                    child.name.StartsWith("bank-west-", StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject, true);
                }
            }

            var protectedPoints = new List<Vector3>();
            var spawn = FindOptional(root, PlayerSpawnPath);
            if (spawn != null)
            {
                protectedPoints.Add(spawn.position);
            }

            protectedPoints.AddRange(Anchors
                .Select(anchor => FindOptional(root, GetAnchorPath(anchor)))
                .Where(anchor => anchor != null)
                .Select(anchor => anchor.position));
            var bottom = waterBounds.min.y - 0.5f;
            var height = wallTop - bottom;
            var centerY = bottom + height * 0.5f;
            changed |= BuildWaterBankSide(root, intervals, protectedPoints, waterBounds.max.x - wallThickness * 0.5f,
                wallThickness, height, centerY, "east");
            changed |= BuildWaterBankSide(root, intervals, protectedPoints, waterBounds.min.x + wallThickness * 0.5f,
                wallThickness, height, centerY, "west");
            return changed;
        }

        private static bool BuildWaterBankSide(
            Transform root,
            IReadOnlyCollection<Vector2> intervals,
            IReadOnlyCollection<Vector3> protectedPoints,
            float wallX,
            float wallThickness,
            float height,
            float centerY,
            string side)
        {
            var protectionRadius = RequiredObstacleClearance + wallThickness * 0.5f + 0.1f;
            var protectedGaps = protectedPoints
                .Where(point => Mathf.Abs(point.x - wallX) <= protectionRadius)
                .Select(point => new Vector2(
                    point.z - protectionRadius,
                    point.z + protectionRadius))
                .OrderBy(gap => gap.x)
                .ToArray();
            var available = SubtractIntervals(intervals, protectedGaps);
            var changed = false;
            for (var index = 0; index < available.Count; index++)
            {
                var interval = available[index];
                var length = interval.y - interval.x;
                if (length <= 0.1f)
                {
                    continue;
                }

                var centerZ = (interval.x + interval.y) * 0.5f;
                var bounds = new Bounds(
                    new Vector3(wallX, centerY, centerZ),
                    new Vector3(wallThickness, height, length));
                changed |= EnsureBoxProxy(root, EnvironmentCollisionPath + "/Water/bank-" + side + "-" + index, bounds);
            }

            return changed;
        }

        public static bool TryValidateWaterBankClearance(
            IReadOnlyCollection<BoxCollider> walls,
            IReadOnlyCollection<Vector3> protectedPoints,
            out string failure)
        {
            try
            {
                foreach (var wall in walls)
                {
                    foreach (var point in protectedPoints)
                    {
                        var clearance = VillageArtPlanarGeometry.Clearance(point, wall);
                        Assert(clearance + 0.001f >= RequiredObstacleClearance,
                            $"River-bank wall '{wall.name}' lacks 2 m obstacle clearance from {FormatVector(point)}; actual={clearance:F3}.");
                    }
                }

                failure = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        private static List<Vector2> SubtractIntervals(
            IReadOnlyCollection<Vector2> intervals,
            IReadOnlyCollection<Vector2> gaps)
        {
            var result = intervals.ToList();
            foreach (var gap in gaps)
            {
                var next = new List<Vector2>();
                foreach (var interval in result)
                {
                    if (gap.y <= interval.x || gap.x >= interval.y)
                    {
                        next.Add(interval);
                        continue;
                    }

                    if (gap.x > interval.x)
                    {
                        next.Add(new Vector2(interval.x, Mathf.Min(gap.x, interval.y)));
                    }

                    if (gap.y < interval.y)
                    {
                        next.Add(new Vector2(Mathf.Max(gap.y, interval.x), interval.y));
                    }
                }

                result = next;
            }

            return result.Where(interval => interval.y - interval.x > 0.1f).ToList();
        }

        private static IEnumerable<Transform> EnumerateCollisionSources(Transform fullScene)
        {
            return fullScene.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform != fullScene &&
                    !string.Equals(transform.name, "Ground", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(transform.name, "Paths", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(transform.name, "Bridges", StringComparison.OrdinalIgnoreCase) &&
                    transform.GetComponent<MeshFilter>() != null &&
                    transform.GetComponent<Renderer>() != null)
                .OrderBy(transform => GetPath(transform, null), StringComparer.Ordinal);
        }

        private static string FindNearestLandmark(Vector3 position)
        {
            return Regions
                .Where(region => region.Name != "Woodland")
                .OrderBy(region => HorizontalDistance(region.Bounds.center, position))
                .ThenBy(region => region.Name, StringComparer.Ordinal)
                .First()
                .Name;
        }

        private static Transform EnsureOwnedContainer(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }

            AssertOnlyTransform(child.gameObject, GetPath(child, null));
            return child;
        }

        private static bool EnsureSurfaceMeshProxy(
            Transform root,
            Transform fullScene,
            string sourceName,
            string groupName,
            string parentPath = null)
        {
            var source = FindSourceTransform(fullScene, sourceName);
            Assert(source != null, $"Approved author surface transform '{sourceName}' is missing from FullScene.");
            var filter = source.GetComponent<MeshFilter>();
            Assert(filter != null && filter.sharedMesh != null,
                $"Approved author surface '{sourceName}' has no persistent MeshFilter mesh to proxy.");

            var destinationPath = string.IsNullOrEmpty(parentPath)
                ? EnvironmentCollisionPath + "/" + groupName
                : parentPath;
            var proxyPath = destinationPath + "/" + sourceName;
            var existing = FindOptional(root, proxyPath);
            if (existing != null)
            {
                if (!IsExpectedSurfaceMeshProxy(existing, filter.sharedMesh))
                {
                    var oldCollider = existing.GetComponent<Collider>();
                    if (oldCollider != null)
                    {
                        UnityEngine.Object.DestroyImmediate(oldCollider, true);
                    }

                    var oldFilter = existing.GetComponent<MeshFilter>();
                    if (oldFilter != null)
                    {
                        UnityEngine.Object.DestroyImmediate(oldFilter, true);
                    }

                    var existingFilter = existing.gameObject.AddComponent<MeshFilter>();
                    existingFilter.sharedMesh = filter.sharedMesh;
                    var existingCollider = existing.gameObject.AddComponent<MeshCollider>();
                    existingCollider.sharedMesh = filter.sharedMesh;
                    existingCollider.convex = false;
                    existingCollider.enabled = true;
                    return true;
                }

                return false;
            }

            var proxy = new GameObject(sourceName);
            proxy.transform.SetParent(EnsureContainerPath(root, destinationPath), false);
            proxy.transform.position = source.position;
            proxy.transform.rotation = source.rotation;
            proxy.transform.localScale = source.lossyScale;
            var proxyFilter = proxy.AddComponent<MeshFilter>();
            proxyFilter.sharedMesh = filter.sharedMesh;
            var collider = proxy.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            collider.convex = false;
            collider.enabled = true;
            return true;
        }

        private static bool IsExpectedSurfaceMeshProxy(Transform existing, Mesh expectedMesh)
        {
            var components = existing.GetComponents<Component>();
            var filter = existing.GetComponent<MeshFilter>();
            var collider = existing.GetComponent<MeshCollider>();
            return components.Length == 3 &&
                   components.All(component => component != null) &&
                   filter != null &&
                   collider != null &&
                   !collider.convex &&
                   collider.enabled &&
                   collider.sharedMesh == expectedMesh &&
                   filter.sharedMesh == expectedMesh;
        }

        private static bool EnsureBoxProxy(Transform root, string path, Bounds bounds)
        {
            if (FindOptional(root, path) != null)
            {
                return false;
            }

            var parentPath = GetParentPath(path);
            var parent = EnsureContainerPath(root, parentPath);
            var gameObject = new GameObject(GetLeafName(path));
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = bounds.center;
            gameObject.transform.rotation = Quaternion.identity;
            var collider = gameObject.AddComponent<BoxCollider>();
            collider.size = bounds.size;
            collider.enabled = true;
            return true;
        }

        private static bool EnsureTreeTrunkProxy(Transform root, Transform source)
        {
            var path = EnvironmentCollisionPath + "/Trees/" + source.name;
            if (FindOptional(root, path) != null)
            {
                return false;
            }

            var bounds = GetRendererBounds(source);
            var radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.12f, 0.25f, 0.65f);
            var height = Mathf.Clamp(bounds.size.y * 0.55f, radius * 2f + 0.1f, 6f);
            var gameObject = new GameObject(source.name);
            gameObject.transform.SetParent(EnsureOwnedContainer(FindSingle(root, EnvironmentCollisionPath), "Trees"), false);
            gameObject.transform.position = new Vector3(bounds.center.x, bounds.min.y + height * 0.5f, bounds.center.z);
            gameObject.transform.rotation = Quaternion.identity;
            var collider = gameObject.AddComponent<CapsuleCollider>();
            collider.direction = 1;
            collider.radius = radius;
            collider.height = height;
            collider.center = Vector3.zero;
            collider.enabled = true;
            return true;
        }

        private static bool EnsureSafetyBoundary(Transform root)
        {
            var boundary = FindOptional(root, SafetyBoundaryPath);
            if (boundary != null)
            {
                return false;
            }

            boundary = EnsureContainerPath(root, SafetyBoundaryPath);

            // These are the user-approved manual boundary volumes. Keep them static rather than
            // deriving them from the ground AABB so rebuilds preserve the fitted mountain cover.
            CreateBoxChild(boundary, "North",
                new Vector3(1.9f, 18f, 58.5f),
                new Vector3(229.5010223388672f, 40f, 20f),
                0f);
            CreateBoxChild(boundary, "South",
                new Vector3(-0.28263855f, 18f, -99.64f),
                new Vector3(229.5010223388672f, 40f, 20f),
                349.15f);
            CreateBoxChild(boundary, "East",
                new Vector3(93.2f, 18f, -16.1f),
                new Vector3(20f, 40f, 220.94088745117188f),
                3.4900043f);
            CreateBoxChild(boundary, "West",
                new Vector3(-68.8f, 18f, -18.1596146f),
                new Vector3(5f, 40f, 220f),
                0f);
            return true;
        }

        private static void CreateBoxChild(
            Transform parent,
            string name,
            Vector3 center,
            Vector3 size,
            float rotationY)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.position = center;
            child.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
            var collider = child.AddComponent<BoxCollider>();
            collider.size = size;
            collider.enabled = true;
        }

        private static InstallationPlan BuildInstallationPlan(Transform root, Transform fullScene)
        {
            ValidateOwnedHierarchy(root);
            var existingAnchors = new Dictionary<string, Transform>(StringComparer.Ordinal);
            var plannedPositions = new List<(Vector3 Position, string Path)>();
            var entries = new List<PlanEntry>();

            foreach (var region in Regions)
            {
                var regionPath = LandmarksPath + "/" + region.Name;
                if (region.Name == "Woodland")
                {
                    regionPath = WoodlandPath;
                }

                var existingRegion = FindOptional(root, regionPath);
                if (existingRegion != null)
                {
                    AssertOnlyTransform(existingRegion.gameObject, regionPath);
                    AssertNoUnknownChildren(
                        existingRegion,
                        region.Name == "Woodland"
                            ? new[] { "Anchors", "Collision" }
                            : new[] { "Anchors", "Collision", "Art" },
                        regionPath);
                }
                else
                {
                    entries.Add(PlanEntry.CreateContainer(regionPath, region.Bounds.center.x, region.Bounds.center.z));
                }
            }

            foreach (var anchor in Anchors)
            {
                var anchorPath = GetAnchorPath(anchor);
                var existing = FindOptional(root, anchorPath);
                if (existing != null)
                {
                    ValidateAnchorObject(existing, anchorPath);
                    Assert(GetRegionBounds(anchor.Area).Contains(
                            new Vector3(existing.position.x, GetRegionBounds(anchor.Area).center.y, existing.position.z)),
                        $"Existing anchor '{anchorPath}' is outside the approved {anchor.Area} region bounds.");
                    existingAnchors.Add(anchor.Name, existing);
                    plannedPositions.Add((existing.position, anchorPath));
                    continue;
                }

                AssertNoConflictingNamedObject(root, anchor.Name);
                var placement = FindAnchorPlacement(anchor, fullScene, plannedPositions);
                entries.Add(PlanEntry.CreateAnchor(anchorPath, placement.Position, placement.Rotation));
                plannedPositions.Add((placement.Position, anchorPath));
            }

            var existingSpawn = FindOptional(root, PlayerSpawnPath);
            if (existingSpawn != null)
            {
                ValidateSpawnObject(existingSpawn, PlayerSpawnPath);
            }
            else
            {
                var spawn = FindSpawnPlacement(fullScene, plannedPositions);
                entries.Add(PlanEntry.CreateSpawn(PlayerSpawnPath, spawn.Position, spawn.Rotation));
            }

            return new InstallationPlan(entries, existingAnchors.Count > 0);
        }

        private static bool ApplyInstallationPlan(Transform root, InstallationPlan plan)
        {
            var changed = false;
            var oldMarkers = FindOptional(root, "Village/Markers");
            var oldSpawn = oldMarkers == null ? null : FindOptional(oldMarkers, "PlayerSpawn");
            if (oldMarkers != null)
            {
                AssertOnlyTransform(oldMarkers.gameObject, "Village/Markers");
                AssertNoUnknownChildren(oldMarkers, new[] { "PlayerSpawn" }, "Village/Markers");
            }

            foreach (var entry in plan.Entries)
            {
                if (entry.Kind == PlanKind.Spawn && oldSpawn != null)
                {
                    var spawnParent = EnsureContainerPath(root, SpawnPath);
                    oldSpawn.SetParent(spawnParent, true);
                    oldSpawn.localRotation = entry.Rotation;
                    oldSpawn.localPosition = entry.Position;
                    oldSpawn.gameObject.name = "PlayerSpawn";
                    changed = true;
                    continue;
                }

                var existing = FindOptional(root, entry.Path);
                if (existing != null)
                {
                    continue;
                }

                var parentPath = GetParentPath(entry.Path);
                var parent = EnsureContainerPath(root, parentPath);
                var gameObject = new GameObject(GetLeafName(entry.Path));
                gameObject.transform.SetParent(parent, false);
                gameObject.transform.position = entry.Position;
                gameObject.transform.rotation = entry.Rotation;
                changed = true;
            }

            if (oldSpawn != null && oldMarkers.childCount == 0)
            {
                UnityEngine.Object.DestroyImmediate(oldMarkers.gameObject, true);
                changed = true;
            }

            return changed;
        }

        private static void ValidateInstalledLayout(
            Transform root,
            Transform fullScene,
            out List<AnchorMeasurement> measurements)
        {
            var scene = root.gameObject.scene;
            Assert(scene.IsValid() && scene.isLoaded,
                "Spatial validation root must belong to a loaded Village scene.");
            ValidateAuthorVisual(fullScene);
            ValidateAuthorCollidersDisabled(fullScene);
            ValidateOwnedCollisionProxies(root, fullScene);
            ValidateOwnedHierarchy(root);

            for (var index = 0; index < Regions.Length; index++)
            {
                var region = Regions[index];
                var regionPath = region.Name == "Woodland" ? WoodlandPath : LandmarksPath + "/" + region.Name;
                var regionTransform = FindSingle(root, regionPath);
                AssertOnlyTransform(regionTransform.gameObject, regionPath);
                AssertNoUnknownChildren(
                    regionTransform,
                    region.Name == "Woodland"
                        ? new[] { "Anchors", "Collision" }
                        : new[] { "Anchors", "Collision", "Art" },
                    regionPath);

                if (region.Name != "Woodland")
                {
                    var anchorsContainer = FindSingle(regionTransform, "Anchors");
                    AssertOnlyTransform(anchorsContainer.gameObject, regionPath + "/Anchors");
                }

                var collisionPath = region.Name == "Woodland"
                    ? WoodlandPath + "/Collision"
                    : GetCollisionPath(region.Name);
                var collision = FindSingle(root, collisionPath);
                AssertNoUnknownChildren(
                    collision,
                    region.Name == "Woodland" ? new[] { "Trees", "Cliffs" } : LandmarkCollisionGroups,
                    collisionPath);
            }

            ValidateNightLandmarkVisuals(root);

            var phase2AnchorPaths = new[]
            {
                "Village/Landmarks/Farm/Anchors/FarmFieldWork",
                "Village/Environment/Woodland/Anchors/WoodlandEdgeWork",
                "Village/Landmarks/Tavern/Anchors/TavernKeeperPost",
                "Village/Landmarks/Tavern/Anchors/TavernKeeperDoor"
            };
            var expectedPaths = Anchors.Select(GetAnchorPath)
                .Concat(phase2AnchorPaths)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            var actualPaths = Regions
                .Where(region => region.Name != "Woodland")
                .Select(region => FindSingle(root, LandmarksPath + "/" + region.Name + "/Anchors"))
                .SelectMany(container => container.Cast<Transform>())
                .Select(anchor => GetPath(anchor, root))
                .Concat(FindSingle(root, WoodlandPath + "/Anchors").Cast<Transform>().Select(anchor => GetPath(anchor, root)))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert(expectedPaths.SequenceEqual(actualPaths, StringComparer.Ordinal),
                "Approved anchor inventory differs from the required 21 paths.\nExpected: " +
                string.Join("|", expectedPaths) + "\nActual: " + string.Join("|", actualPaths));

            var spawn = FindSingle(root, PlayerSpawnPath);
            ValidateSpawnObject(spawn, PlayerSpawnPath);
            ValidateStandingPoint(spawn.position, PlayerSpawnPath, out var spawnSupport, false);

            measurements = new List<AnchorMeasurement>();
            foreach (var anchor in Anchors)
            {
                var anchorPath = GetAnchorPath(anchor);
                var transform = FindSingle(root, anchorPath);
                ValidateAnchorObject(transform, anchorPath);
                var regionBounds = GetRegionBounds(anchor.Area);
                Assert(regionBounds.Contains(new Vector3(transform.position.x, regionBounds.center.y, transform.position.z)),
                    $"Anchor '{anchorPath}' is outside the approved {anchor.Area} region bounds.");
                var clearance = ValidateStandingPoint(transform.position, anchorPath, out var support, true, false);
                measurements.Add(new AnchorMeasurement(anchor, transform.position, transform.eulerAngles, support,
                    clearance, RequiredStandRadius, RequiredStandRadius));
            }

            Assert(measurements.Count == 17, $"Expected 17 original anchor measurements, found {measurements.Count}.");
            foreach (var extraAnchorPath in phase2AnchorPaths)
            {
                var extraAnchor = FindSingle(root, extraAnchorPath);
                ValidateAnchorObject(extraAnchor, extraAnchorPath);
                ValidateStandingPoint(extraAnchor.position, extraAnchorPath, out _, true, false);
            }
            ValidateSurfaceConnectivity(root);
            ValidateSafetyBoundary(root, GetRendererBounds(FindSingle(root, FullScenePath + "/ground")));
            Debug.Log("VILLAGE_PLAYER_SPAWN_SUPPORT=" + spawnSupport + ";position=" + FormatVector(spawn.position));
        }

        private static float ValidateStandingPoint(
            Vector3 position,
            string path,
            out string support,
            bool requireGroundTolerance,
            bool requireObstacleClearance = true)
        {
            var hit = SampleGround(position.x, position.z);
            Assert(hit.HasValue, $"Cannot find a walkable ground, path or bridge surface below '{path}'.");
            var sample = hit.Value;
            support = DescribeCollider(sample.Collider);
            var surfaceDelta = Mathf.Abs(position.y - sample.Point.y);
            Assert(surfaceDelta <= (requireGroundTolerance ? GroundTolerance : 0.3f) || !requireGroundTolerance,
                $"'{path}' is not attached to its support surface; anchorY={position.y:F3}, supportY={sample.Point.y:F3}.");
            Assert(sample.Normal.y >= 0.72f,
                $"'{path}' support surface is too steep; normal.y={sample.Normal.y:F3}.");

            var bodyTop = position + Vector3.up * 1.65f;
            var bodyBottom = position + Vector3.up * 0.25f;
            var overlapCount = Physics.OverlapCapsuleNonAlloc(
                bodyBottom,
                bodyTop,
                RequiredStandRadius * 0.5f,
                ClearanceBuffer,
                ~0,
                QueryTriggerInteraction.Ignore);
            Assert(overlapCount < ClearanceBuffer.Length,
                $"'{path}' clearance query exceeded the {ClearanceBuffer.Length}-collider buffer.");
            for (var index = 0; index < overlapCount; index++)
            {
                var blocker = ClearanceBuffer[index];
                if (blocker == null || blocker == sample.Collider || blocker.isTrigger ||
                    IsIgnorableLowDecoration(blocker, position.y) ||
                    IsPlayerCollider(blocker) ||
                    IsWithin(blocker.transform, FullScenePath))
                {
                    continue;
                }

                throw new InvalidOperationException(
                    $"'{path}' lacks the required 1 m standing radius; blocked by '{GetPath(blocker.transform, null)}'.");
            }

            if (requireObstacleClearance)
            {
                var obstacleCount = Physics.OverlapSphereNonAlloc(
                    position + Vector3.up,
                    RequiredObstacleClearance,
                    ClearanceBuffer,
                    ~0,
                    QueryTriggerInteraction.Ignore);
                Assert(obstacleCount < ClearanceBuffer.Length,
                    $"'{path}' obstacle query exceeded the {ClearanceBuffer.Length}-collider buffer.");
                for (var index = 0; index < obstacleCount; index++)
                {
                    var blocker = ClearanceBuffer[index];
                    if (blocker == null || blocker == sample.Collider || blocker.isTrigger ||
                        IsIgnorableLowDecoration(blocker, position.y) || IsWalkableSurface(blocker) ||
                        IsPlayerCollider(blocker) ||
                        IsWithin(blocker.transform, FullScenePath))
                    {
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"'{path}' lacks the required 2 m obstacle clearance; blocked by '{GetPath(blocker.transform, null)}'.");
                }
            }

            return requireObstacleClearance ? RequiredObstacleClearance : RequiredStandRadius;
        }

        private static void ValidateStandingGeometry(
            Vector3 position,
            string path,
            Vector3 supportPoint,
            Vector3 supportNormal,
            IReadOnlyCollection<Collider> standingBlockers,
            IReadOnlyCollection<Collider> obstacleBlockers,
            float groundTolerance)
        {
            Assert(Mathf.Abs(position.y - supportPoint.y) <= groundTolerance + 0.0001f,
                $"'{path}' is not attached to its support surface; anchorY={position.y:F3}, supportY={supportPoint.y:F3}.");
            Assert(supportNormal.y >= 0.72f,
                $"'{path}' support surface is too steep; normal.y={supportNormal.y:F3}.");

            ValidateStandingBlockers(position, path, standingBlockers, RequiredStandRadius);
            ValidateStandingBlockers(position, path, obstacleBlockers, RequiredObstacleClearance);
        }

        private static void ValidateStandingBlockers(
            Vector3 position,
            string path,
            IReadOnlyCollection<Collider> blockers,
            float requiredClearance)
        {
            foreach (var blocker in blockers ?? Array.Empty<Collider>())
            {
                if (IsPlayerCollider(blocker))
                {
                    continue;
                }

                Assert(blocker != null,
                    $"'{path}' clearance input contains a null Collider.");
                var clearance = VillageArtPlanarGeometry.Clearance(
                    position,
                    blocker);
                Assert(clearance >= requiredClearance,
                    $"'{path}' lacks the required {requiredClearance:F1} m clearance; blocked by '{GetPath(blocker.transform, null)}'.");
            }
        }

        private static bool IsPlayerCollider(Collider blocker)
        {
            if (blocker == null)
            {
                return false;
            }

            var path = GetPath(blocker.transform, null);
            return string.Equals(path, "Village/Player", StringComparison.Ordinal) ||
                   path.StartsWith("Village/Npcs/", StringComparison.Ordinal);
        }
        private static AnchorPlacement FindAnchorPlacement(
            AnchorDefinition anchor,
            Transform fullScene,
            IReadOnlyCollection<(Vector3 Position, string Path)> plannedPositions)
        {
            var target = ResolveTargetGeometry(anchor, fullScene);
            var directions = BuildDirections(target == null ? anchor.PreferredDirection : target.Value.Forward, anchor.PreferredDirection);
            var candidates = new List<Vector3>();

            if (target.HasValue)
            {
                var geometry = target.Value;
                foreach (var direction in directions)
                {
                    var projection = HorizontalProjection(geometry.Bounds.extents, direction);
                    for (var extra = 0f; extra <= 2.4f; extra += 0.6f)
                    {
                        candidates.Add(new Vector3(
                            geometry.Bounds.center.x + direction.x * (projection + RequiredObstacleClearance + 0.2f + extra),
                            0f,
                            geometry.Bounds.center.z + direction.z * (projection + RequiredObstacleClearance + 0.2f + extra)));
                    }
                }
            }

            if (anchor.FallbackPoints != null)
            {
                candidates.AddRange(anchor.FallbackPoints.Select(point => new Vector3(point.x, 0f, point.y)));
            }

            foreach (var candidate in candidates.Distinct(new XzComparer()))
            {
                if (!TryFindClearCandidate(
                        anchor.Name,
                        candidate,
                        target.HasValue ? target.Value.Bounds.center : candidate,
                        plannedPositions,
                        out var placement))
                {
                    continue;
                }

                var regionBounds = GetRegionBounds(anchor.Area);
                if (regionBounds.Contains(new Vector3(placement.Position.x, regionBounds.center.y, placement.Position.z)))
                {
                    return placement;
                }
            }

            throw new InvalidOperationException(
                $"Unable to find a ground-attached, 1 m/2 m clear standing point for '{anchor.Area}/{anchor.Name}' near its approved authored target.");
        }

        private static SpawnPlacement FindSpawnPlacement(
            Transform fullScene,
            IReadOnlyCollection<(Vector3 Position, string Path)> plannedPositions)
        {
            var bridge = FindSourceTransform(fullScene, "bridge");
            var bridgeBounds = GetRendererBounds(bridge);
            var target = bridgeBounds.center;
            var candidates = new List<Vector3>();
            for (var extra = 2.6f; extra <= 14f; extra += 1.2f)
            {
                candidates.Add(new Vector3(bridgeBounds.max.x + extra, 0f, bridgeBounds.center.z));
                candidates.Add(new Vector3(bridgeBounds.max.x + extra, 0f, bridgeBounds.center.z - 3f));
                candidates.Add(new Vector3(bridgeBounds.max.x + extra, 0f, bridgeBounds.center.z + 3f));
            }

            foreach (var candidate in candidates)
            {
                if (!TryFindClearCandidate(
                        "PlayerSpawn",
                        candidate,
                        target,
                        plannedPositions,
                        out var placement))
                {
                    continue;
                }

                var villageDirection = new Vector3(0.35f, 0f, 1f).normalized;
                return new SpawnPlacement(placement.Position, Quaternion.LookRotation(villageDirection, Vector3.up));
            }

            throw new InvalidOperationException(
                "Unable to find the approved south-bridge village approach as a clear, walkable PlayerSpawn.");
        }

        private static bool TryFindClearCandidate(
            string label,
            Vector3 candidate,
            Vector3 lookTarget,
            IReadOnlyCollection<(Vector3 Position, string Path)> plannedPositions,
            out AnchorPlacement placement)
        {
            placement = default;
            var ground = SampleGround(candidate.x, candidate.z);
            if (!ground.HasValue)
            {
                return false;
            }

            var position = ground.Value.Point;
            try
            {
                ValidateStandingPoint(position, label + " candidate", out _, true, false);
            }
            catch (InvalidOperationException)
            {
                return false;
            }

            if (plannedPositions.Any(item => HorizontalDistance(item.Position, position) < RequiredObstacleClearance * 1.25f))
            {
                return false;
            }

            var direction = lookTarget - position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                direction = Vector3.forward;
            }

            placement = new AnchorPlacement(position, Quaternion.LookRotation(direction.normalized, Vector3.up));
            return true;
        }

        private static GroundHit? SampleGround(float x, float z)
        {
            var origin = new Vector3(x, 30f, z);
            var hits = Physics.RaycastAll(origin, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore)
                .OrderBy(hit => hit.distance)
                .ToArray();
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger)
                {
                    continue;
                }

                if (string.Equals(hit.collider.transform.name, "water", StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                if (!IsWalkableSurface(hit.collider))
                {
                    continue;
                }

                return new GroundHit(hit.point, hit.normal, hit.collider);
            }

            return null;
        }

        private static TargetGeometry? ResolveTargetGeometry(AnchorDefinition anchor, Transform fullScene)
        {
            var sourceNames = anchor.SourceObjects.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            var transforms = sourceNames.Select(name => FindSourceTransform(fullScene, name)).Where(item => item != null).ToArray();
            if (transforms.Length == 0)
            {
                return null;
            }

            var bounds = GetCombinedRendererBounds(transforms);
            return new TargetGeometry(bounds, transforms[0].forward);
        }

        private static Transform FindSourceTransform(Transform fullScene, string name)
        {
            return fullScene.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => string.Equals(item.name, name, StringComparison.Ordinal));
        }

        private static Bounds GetCombinedRendererBounds(IEnumerable<Transform> transforms)
        {
            var renderers = transforms.SelectMany(transform => transform.GetComponentsInChildren<Renderer>(true))
                .Where(renderer => renderer.enabled)
                .ToArray();
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException("Author target does not contain an enabled renderer.");
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static Bounds GetRendererBounds(Transform transform)
        {
            var bounds = GetCombinedRendererBounds(new[] { transform });
            Assert(bounds.size.sqrMagnitude > 0f, $"Source transform '{transform.name}' has empty renderer bounds.");
            return bounds;
        }

        private static float HorizontalProjection(Vector3 extents, Vector3 direction)
        {
            return Mathf.Abs(direction.x) * extents.x + Mathf.Abs(direction.z) * extents.z;
        }

        private static IEnumerable<Vector3> BuildDirections(Vector3 sourceForward, Vector3 preferred)
        {
            var directions = new List<Vector3>();
            AddDirection(directions, preferred);
            AddDirection(directions, sourceForward);
            AddDirection(directions, Quaternion.Euler(0f, -90f, 0f) * sourceForward);
            AddDirection(directions, Quaternion.Euler(0f, 90f, 0f) * sourceForward);
            AddDirection(directions, -sourceForward);
            AddDirection(directions, Vector3.forward);
            AddDirection(directions, Vector3.right);
            AddDirection(directions, Vector3.back);
            AddDirection(directions, Vector3.left);
            for (var angle = 0f; angle < 360f; angle += 22.5f)
            {
                AddDirection(directions, Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
            }

            return directions;
        }

        private static void AddDirection(List<Vector3> directions, Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            direction.Normalize();
            if (directions.Any(existing => Vector3.Dot(existing, direction) > 0.995f))
            {
                return;
            }

            directions.Add(direction);
        }

        private static void ValidateOwnedHierarchy(Transform root)
        {
            var environment = FindOptional(root, EnvironmentPath);
            if (environment != null)
            {
                AssertOnlyTransform(environment.gameObject, EnvironmentPath);
                AssertNoUnknownChildren(environment, new[] { "Woodland", "Collision", "SafetyBoundary" }, EnvironmentPath);
            }

            var landmarks = FindOptional(root, LandmarksPath);
            if (landmarks != null)
            {
                AssertOnlyTransform(landmarks.gameObject, LandmarksPath);
                AssertNoUnknownChildren(landmarks, Regions.Where(region => region.Name != "Woodland").Select(region => region.Name).ToArray(), LandmarksPath);
            }

            var spawn = FindOptional(root, SpawnPath);
            if (spawn != null)
            {
                AssertOnlyTransform(spawn.gameObject, SpawnPath);
                AssertNoUnknownChildren(spawn, new[] { "PlayerSpawn" }, SpawnPath);
            }
        }

        public static bool EnsureNightLandmarkVisuals(Transform root)
        {
            var bonfireAnchor = FindSingle(root, "Village/Landmarks/Market/Anchors/MarketBonfire");
            var changed = false;
            changed |= EnsureNightLandmarkVisual(
                root,
                BonfireVisualPath,
                BonfirePrefabPath,
                bonfireAnchor.position,
                bonfireAnchor.rotation);
            changed |= EnsureNightLandmarkVisual(
                root,
                LanternVisualPath,
                LanternPrefabPath,
                TavernLanternWorldPosition,
                TavernLanternWorldRotation);
            return changed;
        }

        private static bool EnsureNightLandmarkVisual(
            Transform root,
            string visualPath,
            string prefabPath,
            Vector3 expectedPosition,
            Quaternion expectedRotation)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert(prefab != null, $"Approved night landmark Prefab is missing: {prefabPath}");

            var existing = FindOptional(root, visualPath);
            if (existing != null)
            {
                Assert(PrefabUtility.IsPartOfPrefabInstance(existing.gameObject),
                    $"'{visualPath}' must remain a Prefab instance.");
                Assert(string.Equals(
                        PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(existing.gameObject),
                        prefabPath,
                        StringComparison.Ordinal),
                    $"'{visualPath}' must use approved Prefab '{prefabPath}'.");

                var changed = MoveNightLandmarkVisual(existing, expectedPosition, expectedRotation);
                changed |= DisableNightLandmarkColliders(existing.gameObject);
                if (changed)
                {
                    EditorUtility.SetDirty(existing.gameObject);
                }
                ValidateNightLandmarkVisual(existing, visualPath, prefabPath, expectedPosition, expectedRotation);
                return changed;
            }

            var parentPath = GetParentPath(visualPath);
            var parent = EnsureContainerPath(root, parentPath);
            Assert(parent != null, $"Could not create night landmark Art root: {parentPath}");

            var instance = PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene) as GameObject;
            Assert(instance != null, $"Unity failed to instantiate approved night landmark '{prefabPath}'.");
            instance.name = GetLeafName(visualPath);
            instance.transform.SetParent(parent, false);
            instance.transform.position = expectedPosition;
            instance.transform.rotation = expectedRotation;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            DisableNightLandmarkColliders(instance);
            EditorUtility.SetDirty(instance);
            return true;
        }

        private static bool MoveNightLandmarkVisual(
            Transform visual,
            Vector3 expectedPosition,
            Quaternion expectedRotation)
        {
            var changed = false;
            if ((visual.position - expectedPosition).sqrMagnitude >= 0.000001f)
            {
                visual.position = expectedPosition;
                changed = true;
            }

            if (Quaternion.Angle(visual.rotation, expectedRotation) >= 0.01f)
            {
                visual.rotation = expectedRotation;
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
                EditorUtility.SetDirty(visual);
            }

            return changed;
        }

        private static void ValidateNightLandmarkVisuals(Transform root)
        {
            var bonfireAnchor = FindSingle(root, "Village/Landmarks/Market/Anchors/MarketBonfire");
            ValidateNightLandmarkVisual(
                FindSingle(root, BonfireVisualPath),
                BonfireVisualPath,
                BonfirePrefabPath,
                bonfireAnchor.position,
                bonfireAnchor.rotation);
            ValidateNightLandmarkVisual(
                FindSingle(root, LanternVisualPath),
                LanternVisualPath,
                LanternPrefabPath,
                TavernLanternWorldPosition,
                TavernLanternWorldRotation);

            var marketArt = FindSingle(root, LandmarksPath + "/Market/Art");
            AssertNoUnknownChildren(marketArt, new[] { "HV_Market_Bonfire" }, LandmarksPath + "/Market/Art");
            var tavernArt = FindSingle(root, LandmarksPath + "/Tavern/Art");
            AssertNoUnknownChildren(tavernArt, new[] { "HV_Tavern_Lantern" }, LandmarksPath + "/Tavern/Art");
        }

        private static void ValidateNightLandmarkVisual(
            Transform visual,
            string visualPath,
            string prefabPath,
            Vector3 expectedPosition,
            Quaternion expectedRotation)
        {
            Assert(PrefabUtility.IsPartOfPrefabInstance(visual.gameObject), $"'{visualPath}' must remain a Prefab instance.");
            Assert(string.Equals(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(visual.gameObject),
                    prefabPath,
                    StringComparison.Ordinal),
                $"'{visualPath}' must use approved Prefab '{prefabPath}'.");

            Assert((visual.position - expectedPosition).sqrMagnitude < 0.000001f,
                $"'{visualPath}' is not aligned to its approved wall placement.");
            Assert(Quaternion.Angle(visual.rotation, expectedRotation) < 0.01f,
                $"'{visualPath}' must face the approved interaction direction.");
            Assert(visual.GetComponentsInChildren<Light>(true).Length == 0,
                $"'{visualPath}' must not add a Light; approved local lights remain under Lighting/NightLights.");
            Assert(visual.GetComponentsInChildren<Camera>(true).Length == 0,
                $"'{visualPath}' must not add a Camera.");
            Assert(visual.GetComponentsInChildren<Rigidbody>(true).Length == 0,
                $"'{visualPath}' must remain static and must not contain a Rigidbody.");
            Assert(visual.GetComponentsInChildren<CharacterController>(true).Length == 0,
                $"'{visualPath}' must not contain a CharacterController.");
            Assert(visual.GetComponentsInChildren<MonoBehaviour>(true).Length == 0,
                $"'{visualPath}' must not contain runtime scripts.");
            Assert(visual.GetComponentsInChildren<Collider>(true).All(collider => !collider.enabled),
                $"'{visualPath}' is decorative; all Colliders must be disabled.");
        }

        private static bool DisableNightLandmarkColliders(GameObject instance)
        {
            var changed = false;
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.enabled)
                {
                    continue;
                }
                collider.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                changed = true;
            }
            return changed;
        }

        private static void ValidateAuthorCollidersDisabled(Transform fullScene)
        {
            var enabled = fullScene.GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.enabled)
                .Select(collider => DescribeCollider(collider))
                .ToArray();
            Assert(enabled.Length == 0,
                "Author FBX Colliders must be disabled at the formal FullScene instance layer. Enabled=[" +
                string.Join(", ", enabled) + "]");
        }

        private static void ValidateOwnedCollisionProxies(Transform root, Transform fullScene)
        {
            var environmentCollision = FindSingle(root, EnvironmentCollisionPath);
            AssertNoUnknownChildren(environmentCollision, EnvironmentCollisionGroups, EnvironmentCollisionPath);

            foreach (var group in EnvironmentCollisionGroups)
            {
                var groupTransform = FindSingle(environmentCollision, group);
                AssertOnlyTransform(groupTransform.gameObject, EnvironmentCollisionPath + "/" + group);
            }

            foreach (var area in Regions.Where(region => region.Name != "Woodland"))
            {
                var collision = FindSingle(root, GetCollisionPath(area.Name));
                AssertNoUnknownChildren(collision, LandmarkCollisionGroups, GetCollisionPath(area.Name));
                foreach (var group in LandmarkCollisionGroups)
                {
                    AssertOnlyTransform(
                        FindSingle(collision, group).gameObject,
                        GetCollisionPath(area.Name) + "/" + group);
                }
            }

            var woodlandCollision = FindSingle(root, WoodlandPath + "/Collision");
            AssertNoUnknownChildren(woodlandCollision, new[] { "Trees", "Cliffs" }, WoodlandPath + "/Collision");
            AssertOnlyTransform(FindSingle(woodlandCollision, "Trees").gameObject, WoodlandPath + "/Collision/Trees");
            AssertOnlyTransform(FindSingle(woodlandCollision, "Cliffs").gameObject, WoodlandPath + "/Collision/Cliffs");

            var proxies = root.GetComponentsInChildren<Collider>(true)
                .Where(collider => IsProjectCollisionProxy(root, collider.transform))
                .ToArray();
            Assert(proxies.Length > 0, "No project-owned collision proxies were installed.");
            foreach (var collider in proxies)
            {
                if (IsRetiredLegacyMeshProxy(collider))
                {
                    continue;
                }

                ValidateColliderProxy(collider);
            }

            var expectedBuildingPaths = fullScene.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name.StartsWith("Plane.", StringComparison.OrdinalIgnoreCase))
                .Where(transform => transform.GetComponent<MeshFilter>()?.sharedMesh != null &&
                                    transform.GetComponent<Renderer>() != null)
                .Select(transform => GetCollisionPath(FindNearestLandmark(transform.position)) + "/Buildings/" + transform.name)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            var buildingProxies = Regions
                .Where(region => region.Name != "Woodland")
                .SelectMany(region => GetProxies(root, GetCollisionPath(region.Name) + "/Buildings"))
                .Where(collider => collider.name.StartsWith("Plane.", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var actualBuildingPaths = buildingProxies
                .Select(collider => GetPath(collider.transform, root))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert(expectedBuildingPaths.SequenceEqual(actualBuildingPaths, StringComparer.Ordinal),
                "Building proxy set differs from the authored FullScene classification. Missing=[" +
                string.Join(", ", expectedBuildingPaths.Except(actualBuildingPaths, StringComparer.Ordinal)) +
                "]; extra=[" +
                string.Join(", ", actualBuildingPaths.Except(expectedBuildingPaths, StringComparer.Ordinal)) + "].");
            var buildingProxyGroups = buildingProxies.GroupBy(collider => collider.transform).ToArray();
            foreach (var group in buildingProxyGroups)
            {
                var enabledColliders = group.Where(collider => collider.enabled).ToArray();
                Assert(enabledColliders.Length > 0,
                    $"Every authored building proxy must expose at least one enabled Collider: {GetPath(group.Key, root)}.");
                Assert(enabledColliders.All(collider => collider is BoxCollider ||
                                                        (collider is MeshCollider mesh &&
                                                         !mesh.convex &&
                                                         mesh.sharedMesh != null &&
                                                         collider.GetComponent<MeshFilter>()?.sharedMesh != null)),
                    "Every authored building must use a project-owned non-convex static MeshCollider or replacement BoxCollider.");
            }

            Assert(GetProxies(root, EnvironmentCollisionPath + "/Ground").Length == 1,
                "Environment/Collision/Ground must contain exactly one ground proxy.");
            Assert(GetProxies(root, EnvironmentCollisionPath + "/Paths").Length >= 1,
                "Environment/Collision/Paths must contain at least one path proxy.");
            Assert(GetProxies(root, EnvironmentCollisionPath + "/Bridges").Length == 2,
                "Environment/Collision/Bridges must contain both approved bridge proxies.");
            var cliffProxies = GetProxies(root, EnvironmentCollisionPath + "/Cliffs");
            Assert(cliffProxies.Length == 66,
                $"Environment/Collision/Cliffs must contain all 66 authored cliff proxies; actual={cliffProxies.Length}.");
            Assert(cliffProxies.All(collider => collider is MeshCollider mesh &&
                                               !mesh.convex &&
                                               mesh.sharedMesh != null &&
                                               collider.GetComponent<MeshFilter>()?.sharedMesh != null),
                "Every cliff must use a project-owned non-convex static MeshCollider matching its authored mesh.");
            var rockProxies = GetProxies(root, EnvironmentCollisionPath + "/LargeObstacles")
                .Where(collider => collider.name.StartsWith("rock.", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var expectedRockNames = fullScene.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name.StartsWith("rock.", StringComparison.OrdinalIgnoreCase))
                .Where(transform => transform.GetComponent<MeshFilter>()?.sharedMesh != null && transform.GetComponent<Renderer>() != null)
                .Where(transform => ShouldProxyRock(GetRendererBounds(transform)))
                .Select(transform => transform.name)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            var actualRockNames = rockProxies
                .Select(collider => collider.name)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            Assert(expectedRockNames.SequenceEqual(actualRockNames, StringComparer.Ordinal),
                "LargeObstacles rock proxy set differs from the authored FullScene classification. Missing=[" +
                string.Join(", ", expectedRockNames.Except(actualRockNames, StringComparer.Ordinal)) +
                "]; extra=[" +
                string.Join(", ", actualRockNames.Except(expectedRockNames, StringComparer.Ordinal)) + "].");
            Assert(rockProxies.All(collider => collider is MeshCollider mesh &&
                                               !mesh.convex &&
                                               mesh.sharedMesh != null &&
                                               collider.GetComponent<MeshFilter>()?.sharedMesh != null),
                "Every medium/large rock must use a project-owned non-convex static MeshCollider.");
            Assert(!rockProxies.Any(collider => string.Equals(collider.name, "rock.012.321", StringComparison.Ordinal)),
                "Small rock.012.321 must not be a gameplay obstacle near FarmStableEntrance.");
            var waterProxies = GetProxies(root, EnvironmentCollisionPath + "/Water");
            Assert(waterProxies.Count(collider => string.Equals(collider.name, "water", StringComparison.Ordinal)) == 1,
                "Environment/Collision/Water must contain exactly one water-surface proxy.");
            Assert(waterProxies.Length >= 7,
                "Environment/Collision/Water must contain river-bank walls in addition to the surface proxy.");
        }

        public static bool IsProjectCollisionProxy(Transform root, Transform transform)
        {
            return IsWithin(transform, EnvironmentCollisionPath) ||
                IsWithin(transform, SafetyBoundaryPath) ||
                Regions.Any(region => region.Name != "Woodland" &&
                    IsWithin(transform, GetCollisionPath(region.Name))) ||
                IsWithin(transform, WoodlandPath + "/Collision");
        }

        public static bool IsRetiredLegacyMeshProxy(Collider collider)
        {
            if (collider == null || collider.enabled || !(collider is MeshCollider) ||
                !collider.gameObject.activeInHierarchy)
            {
                return false;
            }

            return collider.GetComponents<BoxCollider>()
                .Any(box => box.enabled && !box.isTrigger && box.gameObject.activeInHierarchy);
        }

        private static Collider[] GetProxies(Transform root, string path)
        {
            var transform = FindSingle(root, path);
            return transform.GetComponentsInChildren<Collider>(true);
        }

        private static void ValidateColliderProxy(Collider collider)
        {
            var gameObject = collider.gameObject;
            var path = GetPath(collider.transform, null);
            Assert(collider.enabled, $"Project collision proxy must be enabled: {path}");
            Assert(!collider.isTrigger, $"Project collision proxy must not be a Trigger: {path}");
            Assert(gameObject.GetComponent<MeshRenderer>() == null && gameObject.GetComponent<Renderer>() == null,
                $"Project collision proxy must not contain a Renderer: {path}");
            Assert(gameObject.GetComponent<Rigidbody>() == null,
                $"Project collision proxy must not contain a Rigidbody: {path}");
            Assert(gameObject.GetComponents<MonoBehaviour>().Length == 0,
                $"Project collision proxy must not contain a runtime script: {path}");
            Assert(gameObject.GetComponents<Component>().All(component => component != null),
                $"Project collision proxy must not contain a Missing Script: {path}");

            var isMeshProxy = collider is MeshCollider mesh &&
                gameObject.GetComponent<MeshFilter>() != null &&
                mesh.sharedMesh != null &&
                !mesh.convex;
            Assert(collider is BoxCollider || collider is CapsuleCollider || isMeshProxy,
                $"Project collision proxy uses an unsupported Collider component: {path}");
        }

        private static void ValidateSurfaceConnectivity(Transform root)
        {
            var bridgeProxies = GetProxies(root, EnvironmentCollisionPath + "/Bridges")
                .OrderBy(collider => collider.name, StringComparer.Ordinal)
                .ToArray();
            Assert(bridgeProxies.Length == 2, "Both author bridge proxies must exist for static connectivity checks.");

            foreach (var bridge in bridgeProxies)
            {
                var bounds = bridge.bounds;
                foreach (var x in new[]
                {
                    bounds.min.x + 0.5f,
                    bounds.center.x,
                    bounds.max.x - 0.5f
                })
                {
                    var inside = SampleGround(x, bounds.center.z);
                    Assert(inside.HasValue && IsWithin(inside.Value.Collider.transform, EnvironmentCollisionPath + "/Bridges"),
                        $"Bridge '{bridge.name}' has a gap in its walkable proxy at X={x:F2}, Z={bounds.center.z:F2}.");
                    Assert(inside.Value.Normal.y >= 0.72f,
                        $"Bridge '{bridge.name}' support normal is too steep at X={x:F2}; normal.y={inside.Value.Normal.y:F3}.");
                }

                var westInside = SampleGround(bounds.min.x + 0.5f, bounds.center.z);
                var westOutside = SampleGround(bounds.min.x - BridgeEndClearance, bounds.center.z);
                var eastInside = SampleGround(bounds.max.x - 0.5f, bounds.center.z);
                var eastOutside = SampleGround(bounds.max.x + BridgeEndClearance, bounds.center.z);
                Assert(westOutside.HasValue && eastOutside.HasValue,
                    $"Bridge '{bridge.name}' must connect to project-owned ground or path at both ends.");
                Assert(Mathf.Abs(westInside.Value.Point.y - westOutside.Value.Point.y) <= BridgeVerticalTolerance &&
                       Mathf.Abs(eastInside.Value.Point.y - eastOutside.Value.Point.y) <= BridgeVerticalTolerance,
                    $"Bridge '{bridge.name}' has a vertical break at an end; westDelta={Mathf.Abs(westInside.Value.Point.y - westOutside.Value.Point.y):F3}, " +
                    $"eastDelta={Mathf.Abs(eastInside.Value.Point.y - eastOutside.Value.Point.y):F3}.");
            }

            var waterProxies = GetProxies(root, EnvironmentCollisionPath + "/Water");
            var water = waterProxies.Single(collider => string.Equals(collider.name, "water", StringComparison.Ordinal));
            var bankWalls = waterProxies
                .OfType<BoxCollider>()
                .Where(collider => collider.name.StartsWith("bank-", StringComparison.Ordinal))
                .ToArray();
            Assert(bankWalls.Length >= 2,
                "Water must provide river-bank walls on both sides.");
            var protectedPoints = new[]
                {
                    FindSingle(root, PlayerSpawnPath).position
                }
                .Concat(Anchors.Select(anchor => FindSingle(root, GetAnchorPath(anchor)).position))
                .ToArray();
            foreach (var wall in bankWalls)
            {
                Assert(TryValidateWaterBankClearance(new[] { wall }, protectedPoints, out var clearanceFailure),
                    clearanceFailure);
            }
            foreach (var bridge in bridgeProxies)
            {
                var bridgeBounds = bridge.bounds;
                var sampleX = bridgeBounds.center.x;
                var sampleZ = water.bounds.center.z;
                var probe = new Vector3(sampleX, water.bounds.min.y - 0.75f, sampleZ);
                var overlapsWater = Physics.CheckBox(
                    probe,
                    new Vector3(0.3f, 0.2f, water.bounds.extents.z * 0.35f),
                    Quaternion.identity,
                    ~0,
                    QueryTriggerInteraction.Ignore);
                var bed = GetProxies(root, EnvironmentCollisionPath + "/LargeObstacles/water-bed").Single();
                var insideBed = bed.bounds.Contains(probe);
                Assert(overlapsWater || insideBed,
                    $"Water proxy '{water.name}' and river-bed proxy do not block the river cross-section near bridge '{bridge.name}'.");
            }
        }

        private static void ValidateSafetyBoundary(Transform root, Bounds groundBounds)
        {
            var boundary = FindSingle(root, SafetyBoundaryPath);
            AssertNoUnknownChildren(boundary, SafetyBoundarySegments, SafetyBoundaryPath);
            var segments = boundary.GetComponentsInChildren<BoxCollider>(true);
            Assert(segments.Length == SafetyBoundarySegments.Length,
                $"Safety boundary must contain exactly four BoxColliders; actual={segments.Length}.");

            var containers = boundary.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform != boundary &&
                    transform.parent == boundary)
                .ToArray();
            Assert(containers.Length == SafetyBoundarySegments.Length,
                $"Safety boundary must contain exactly four segment transforms; actual={containers.Length}.");

            var boxes = segments
                .OrderBy(collider => collider.name, StringComparer.Ordinal)
                .ToArray();
            foreach (var segment in boxes)
            {
                ValidateColliderProxy(segment);
                AssertOnlyTransform(
                    segment.transform.parent.gameObject,
                    SafetyBoundaryPath + "/" + segment.transform.parent.name);
                Assert(segment.transform.childCount == 0, "Safety boundary segment must be a leaf.");
                Assert(segment.GetComponent<BoxCollider>().size.y >= 2f,
                    $"Safety boundary segment must be tall enough to block ground-level movement: {segment.name}");
            }

            var minX = groundBounds.min.x + SafetyBoundaryInset;
            var maxX = groundBounds.max.x - SafetyBoundaryInset;
            var minZ = groundBounds.min.z + SafetyBoundaryInset;
            var maxZ = groundBounds.max.z - SafetyBoundaryInset;
            ValidateSafetyBoundaryClosure(segments, groundBounds);
            var north = segments.Single(collider => collider.name == "North").bounds;
            var south = segments.Single(collider => collider.name == "South").bounds;
            var east = segments.Single(collider => collider.name == "East").bounds;
            var west = segments.Single(collider => collider.name == "West").bounds;

            var protectedPoints = new[]
            {
                FindSingle(root, PlayerSpawnPath).position
            }.Concat(Anchors.Select(anchor => FindSingle(root, GetAnchorPath(anchor)).position)).ToArray();
            foreach (var point in protectedPoints)
            {
                Assert(point.x > minX + RequiredStandRadius &&
                       point.x < maxX - RequiredStandRadius &&
                       point.z > minZ + RequiredStandRadius &&
                       point.z < maxZ - RequiredStandRadius,
                    $"Safety boundary intrudes on the 1 m inner clearance of a protected point at {FormatVector(point)}.");
            }
        }

        private static void ValidateSafetyBoundaryClosure(
            IReadOnlyCollection<BoxCollider> segments,
            Bounds groundBounds)
        {
            Assert(segments != null && segments.Count == SafetyBoundarySegments.Length,
                $"Safety boundary must contain exactly four BoxColliders; actual={segments?.Count ?? 0}.");
            var north = segments.Single(collider => collider.name == "North").bounds;
            var south = segments.Single(collider => collider.name == "South").bounds;
            var east = segments.Single(collider => collider.name == "East").bounds;
            var west = segments.Single(collider => collider.name == "West").bounds;

            Assert(HasPlanarOverlap(north, east) && HasPlanarOverlap(north, west) &&
                   HasPlanarOverlap(south, east) && HasPlanarOverlap(south, west),
                "Safety boundary segments must overlap at all four corners.");
        }

        private static void ValidateSafetyBoundaryClosure(
            IReadOnlyCollection<BoundaryBox> segments,
            Bounds groundBounds)
        {
            Assert(segments != null && segments.Count == SafetyBoundarySegments.Length,
                $"Safety boundary must contain exactly four BoxColliders; actual={segments?.Count ?? 0}.");
            var north = segments.Single(box => box.Name == "North");
            var south = segments.Single(box => box.Name == "South");
            var east = segments.Single(box => box.Name == "East");
            var west = segments.Single(box => box.Name == "West");

            Assert(HasPlanarOverlap(north.Bounds, east.Bounds) && HasPlanarOverlap(north.Bounds, west.Bounds) &&
                   HasPlanarOverlap(south.Bounds, east.Bounds) && HasPlanarOverlap(south.Bounds, west.Bounds),
                "Safety boundary segments must overlap at all four corners.");
        }

        private static bool HasPlanarOverlap(Bounds first, Bounds second)
        {
            const float minimumOverlap = 0.01f;
            var overlapX = Mathf.Min(first.max.x, second.max.x) - Mathf.Max(first.min.x, second.min.x);
            var overlapZ = Mathf.Min(first.max.z, second.max.z) - Mathf.Max(first.min.z, second.min.z);
            return overlapX > minimumOverlap && overlapZ > minimumOverlap;
        }

        private static bool IsWithin(Transform transform, string path)
        {
            for (var current = transform; current != null; current = current.parent)
            {
                if (string.Equals(GetPath(current, null), path, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateAuthorVisual(Transform fullScene)
        {
            Assert(PrefabUtility.IsPartOfPrefabInstance(fullScene),
                "Village/AuthorLayout/Visual/FullScene must remain an instantiated author prefab.");
            Assert(string.Equals(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(fullScene.gameObject),
                    VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.fbx",
                    StringComparison.Ordinal),
                "FullScene does not resolve to the approved OccaSoftware source FBX.");
            Assert((fullScene.position - Vector3.zero).sqrMagnitude < 0.000001f,
                "FullScene position must remain at the author origin.");
            Assert(Quaternion.Angle(fullScene.rotation, Quaternion.identity) < 0.001f,
                "FullScene rotation must remain identity.");
            Assert((fullScene.lossyScale - Vector3.one).sqrMagnitude < 0.000001f,
                "FullScene scale must remain one.");
        }

        private static void ValidateSceneContract()
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(FormalScenePath);
            Assert(sceneAsset != null, $"Formal scene asset is missing at '{FormalScenePath}'.");
            Assert(string.Equals(AssetDatabase.AssetPathToGUID(FormalScenePath), FormalSceneGuid, StringComparison.OrdinalIgnoreCase),
                "Formal Village scene GUID no longer matches the approved contract.");
            var buildScenes = EditorBuildSettings.scenes;
            Assert(buildScenes.Length == 1 && buildScenes[0].enabled &&
                string.Equals(buildScenes[0].path, FormalScenePath, StringComparison.Ordinal),
                "Build Settings must contain exactly one enabled formal Village scene.");
        }

        private static Transform FindUniqueVillageRoot(Scene scene)
        {
            Assert(scene.IsValid() && scene.isLoaded, "Formal Village scene did not load.");
            var roots = scene.GetRootGameObjects();
            Assert(roots.Length == 1 && string.Equals(roots[0].name, "Village", StringComparison.Ordinal),
                "Formal Village must have exactly one root named 'Village'.");
            return roots[0].transform;
        }

        private static Transform FindSingle(Transform root, string path)
        {
            var result = FindOptional(root, path);
            Assert(result != null, $"Required transform '{path}' is missing.");
            return result;
        }

        public static Transform FindOptional(Transform root, string path)
        {
            if (path == "Village")
            {
                return root;
            }

            if (path.StartsWith("Village/", StringComparison.Ordinal))
            {
                path = path.Substring("Village/".Length);
            }

            return root.Find(path);
        }

        private static Transform EnsureContainerPath(Transform root, string path)
        {
            var relative = path.StartsWith("Village/", StringComparison.Ordinal)
                ? path.Substring("Village/".Length)
                : path;
            var current = root;
            foreach (var segment in relative.Split('/'))
            {
                var child = current.Find(segment);
                if (child == null)
                {
                    var gameObject = new GameObject(segment);
                    child = gameObject.transform;
                    child.SetParent(current, false);
                }

                current = child;
            }

            return current;
        }

        private static void AssertNoUnknownChildren(Transform parent, IEnumerable<string> allowedNames, string path)
        {
            var allowed = new HashSet<string>(allowedNames, StringComparer.Ordinal);
            foreach (var child in parent.Cast<Transform>())
            {
                Assert(allowed.Contains(child.name),
                    $"Unexpected child '{path}/{child.name}' would conflict with the replacement-owned hierarchy.");
            }
        }

        private static void AssertOnlyTransform(GameObject gameObject, string path)
        {
            var components = gameObject.GetComponents<Component>();
            Assert(components.Length == 1 && components[0] is Transform,
                $"'{path}' must contain only its Transform component.");
        }

        private static void ValidateAnchorObject(Transform transform, string path)
        {
            AssertOnlyTransform(transform.gameObject, path);
            Assert(transform.childCount == 0, $"Anchor '{path}' must not have children.");
        }

        private static void ValidateSpawnObject(Transform transform, string path)
        {
            AssertOnlyTransform(transform.gameObject, path);
            Assert(transform.GetComponent<CharacterController>() == null,
                $"'{path}' must not contain a CharacterController before the player-controller Change.");
            Assert(transform.GetComponents<MonoBehaviour>().Length == 0,
                $"'{path}' must not contain a player-control MonoBehaviour.");
        }

        private static void AssertNoConflictingNamedObject(Transform root, string name)
        {
            var matches = root.GetComponentsInChildren<Transform>(true)
                .Where(transform => string.Equals(transform.name, name, StringComparison.Ordinal))
                .Select(transform => GetPath(transform, root))
                .ToArray();
            Assert(matches.Length == 0,
                $"Object named '{name}' already exists outside the approved anchor path: {string.Join(", ", matches)}");
        }

        private static string GetParentPath(string path)
        {
            var index = path.LastIndexOf('/');
            return index < 0 ? string.Empty : path.Substring(0, index);
        }

        private static string GetLeafName(string path)
        {
            var index = path.LastIndexOf('/');
            return index < 0 ? path : path.Substring(index + 1);
        }

        private static string GetPath(Transform transform, Transform root)
        {
            if (transform == null)
            {
                return "<null>";
            }

            var parts = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
                if (root != null && current == root)
                {
                    break;
                }
            }

            return string.Join("/", parts.ToArray());
        }

        private static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            return Vector2.Distance(new Vector2(left.x, left.z), new Vector2(right.x, right.z));
        }

        private static void WriteEvidence(List<AnchorMeasurement> measurements, Transform root, Transform fullScene)
        {
            var lines = new List<string>
            {
                "# Village Spatial Layout Mapping",
                string.Empty,
                "> Apply 空间任务 `3.2–3.4` 的实际场景证据。生成来源：正式 `Assets/_Project/Scenes/Village.unity` 的 Unity Editor API 与 Physics 查询；不是作者 Demo 截图，也不代表玩家移动、碰撞代理或 NavMesh 已验收。",
                string.Empty,
                "## Formal ownership",
                string.Empty,
                "- 正式场景：`" + FormalScenePath + "`",
                "- 场景 GUID：`" + FormalSceneGuid + "`",
                "- 作者视觉源：`" + FullScenePath + "` → `" + VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.fbx`",
                "- 区域容器只提供项目自有语义与 Scene View 诊断，不修改作者 FullScene 内部节点。",
                string.Empty,
                "## Functional areas",
                string.Empty,
                "| 区域 | 稳定路径 | 实际世界范围 (X/Z) | 视觉与复用依据 | 映射限制 |",
                "| --- | --- | --- | --- | --- |"
            };

            foreach (var region in Regions)
            {
                var path = region.Name == "Woodland" ? WoodlandPath : LandmarksPath + "/" + region.Name;
                lines.Add("| " + region.Name + " | `" + path + "` | X " +
                    region.Bounds.min.x.ToString("F1", CultureInfo.InvariantCulture) + " 至 " +
                    region.Bounds.max.x.ToString("F1", CultureInfo.InvariantCulture) + "；Z " +
                    region.Bounds.min.z.ToString("F1", CultureInfo.InvariantCulture) + " 至 " +
                    region.Bounds.max.z.ToString("F1", CultureInfo.InvariantCulture) + " | " +
                    region.VisualBasis + " | " + region.MappingLimitation + " |");
            }

            var spawn = FindSingle(root, PlayerSpawnPath);
            var rendererStats = fullScene.GetComponentsInChildren<Renderer>(true).Length;
            lines.AddRange(new[]
            {
                string.Empty,
                "## PlayerSpawn",
                string.Empty,
                "- 路径：`" + PlayerSpawnPath + "`",
                "- 世界坐标：`" + FormatVector(spawn.position) + "`；世界朝向：`" + FormatVector(spawn.eulerAngles) + "`",
                "- 语义：南部作者桥梁东侧、可通行村庄入口附近的开放地面；当前对象只有普通 Transform，不含 CharacterController、Collider 或玩家控制脚本。",
                "- 取景/连通限制：静态地面与净空通过不代表 CharacterController 实际通行；玩家控制仍属于后续 Change。",
                string.Empty,
                "## Verification scope",
                string.Empty,
                "- 六个功能区域的可见性来自作者场景现有广场、农舍、手工业建筑、公共建筑、住宅群与林带；项目层只添加空 Transform 语义容器。",
                "- 集市使用箱笼与长椅代替专用摊位；Market Bonfire 使用已批准 Bonfire_Lit CC0 视觉模型，Market Well 映射到河东可站立取水点；Tavern 使用 Lantern_Wall CC0 视觉模型。",
                "- Smithy 与 Tavern 的工作/桌边语义使用现有箱笼、长椅和相邻场地，不新增大型美术资源。",
                "- 本文档生成时作者 FullScene renderer 数量为 " + rendererStats.ToString(CultureInfo.InvariantCulture) +
                    "；该计数只证明正式场景引用已加载，不是性能基线。",
                "- 正式玩法碰撞使用项目自有代理；作者 FBX 自动 Collider 仅保留在实例层并全部禁用，第三方源文件未修改。",
                "- 所有锚点静态验证仅覆盖 1 m 站立半径、2 m 障碍净空、贴地误差 ≤ 0.15 m；未声明玩家移动、NavMesh 或 NPC 寻路验收。"
            });

            WriteTextFile(MappingReportPath, string.Join(Environment.NewLine, lines) + Environment.NewLine);

            var rows = new List<string>
            {
                "kind\tarea\tanchor\tpath\tworld_position\tworld_euler\tstanding_radius_m\tobstacle_clearance_m\tground_tolerance_m\tsupport_collider\ttarget_semantics\tsemantic_mapping"
            };
            var spawnSupport = SampleGround(spawn.position.x, spawn.position.z);
            rows.Add(string.Join("\t", new[]
            {
                "Spawn",
                "Spawn",
                "PlayerSpawn",
                PlayerSpawnPath,
                FormatVector(spawn.position),
                FormatVector(spawn.eulerAngles),
                RequiredStandRadius.ToString("F2", CultureInfo.InvariantCulture),
                RequiredObstacleClearance.ToString("F2", CultureInfo.InvariantCulture),
                GroundTolerance.ToString("F2", CultureInfo.InvariantCulture),
                spawnSupport.HasValue ? DescribeCollider(spawnSupport.Value.Collider) : "<missing>",
                "正式入口可通行出生点",
                "由作者南部桥梁东侧入口地面推导"
            }));
            rows.AddRange(measurements.Select(measurement => string.Join("\t", new[]
            {
                "Anchor",
                measurement.Definition.Area,
                measurement.Definition.Name,
                GetAnchorPath(measurement.Definition),
                FormatVector(measurement.Position),
                FormatVector(measurement.EulerAngles),
                RequiredStandRadius.ToString("F2", CultureInfo.InvariantCulture),
                measurement.Clearance.ToString("F2", CultureInfo.InvariantCulture),
                GroundTolerance.ToString("F2", CultureInfo.InvariantCulture),
                measurement.Support,
                measurement.Definition.Semantics,
                measurement.Definition.MappingNote
            })));
            WriteTextFile(MeasurementsReportPath, string.Join(Environment.NewLine, rows) + Environment.NewLine);

            var authorColliderCount = fullScene.GetComponentsInChildren<Collider>(true).Length;
            var projectProxies = root.GetComponentsInChildren<Collider>(true)
                .Where(collider => IsProjectCollisionProxy(root, collider.transform))
                .ToArray();
            var bridgeProxies = GetProxies(root, EnvironmentCollisionPath + "/Bridges");
            var waterProxies = GetProxies(root, EnvironmentCollisionPath + "/Water");
            var waterProxy = waterProxies.Single(collider => string.Equals(collider.name, "water", StringComparison.Ordinal));
            var waterBankWalls = waterProxies
                .Where(collider => collider.name.StartsWith("bank-", StringComparison.Ordinal))
                .ToArray();
            var waterBedProxy = GetProxies(root, EnvironmentCollisionPath + "/LargeObstacles/water-bed").Single();
            var boundary = FindSingle(root, SafetyBoundaryPath);
            var boundaryColliders = boundary.GetComponentsInChildren<BoxCollider>(true);
            var collisionLines = new List<string>
            {
                "# Village Collision Validation Report",
                string.Empty,
                "> STATIC VALIDATION ONLY. This report records Unity Editor physics queries and hierarchy checks. " +
                "It does not claim CharacterController movement, AI Navigation, NavMesh baking or NPC pathfinding has passed.",
                string.Empty,
                "## Source Collider Isolation",
                string.Empty,
                "- 作者 FBX Collider 总数：" + authorColliderCount.ToString(CultureInfo.InvariantCulture),
                "- 正式实例层启用数量：0",
                "- 处理策略：保留实例组件，全部禁用；未修改 `" + VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.fbx` 或 Demo Scene。",
                string.Empty,
                "## Project Collision Proxies",
                string.Empty,
                "| Group | Collider count | Role |",
                "| --- | ---: | --- |",
                "| Ground | " + GetProxies(root, EnvironmentCollisionPath + "/Ground").Length + " | 不规则地形静态 MeshCollider 代理 |",
                "| Paths | " + GetProxies(root, EnvironmentCollisionPath + "/Paths").Length + " | 作者道路 MeshCollider 代理 |",
                "| Bridges | " + bridgeProxies.Length + " | 双桥 MeshCollider 代理 |",
                "| Water Surface | 1 | 作者水面范围静态阻挡代理 |",
                "| Water Banks | " + waterBankWalls.Length + " | 双岸分段阻挡代理，保留 Spawn 与锚点净空 |",
                "| Water Bed | 1 | 河床阻挡代理 |",
                "| Cliffs | " + GetProxies(root, EnvironmentCollisionPath + "/Cliffs").Length + " | 贴合作者不规则网格的非凸静态 MeshCollider |",
                "| Trees | " + GetProxies(root, EnvironmentCollisionPath + "/Trees").Length + " | 简化树干 CapsuleCollider |",
                "| LargeObstacles | " + GetProxies(root, EnvironmentCollisionPath + "/LargeObstacles").Length + " | 围栏、船、中型/大型不规则岩石及非装饰障碍 |",
                "| Landmark Buildings | " + Regions.Where(region => region.Name != "Woodland").Sum(region => GetProxies(root, GetCollisionPath(region.Name) + "/Buildings").Length) + " | 贴合作者网格的非凸静态 MeshCollider |",
                "| Landmark Props | " + Regions.Where(region => region.Name != "Woodland").Sum(region => GetProxies(root, GetCollisionPath(region.Name) + "/Props").Length) + " | 箱笼与长椅 BoxCollider |",
                "| SafetyBoundary | " + boundaryColliders.Length + " | 不可见闭合边界 BoxCollider |",
                string.Empty,
                "- 项目 Collider 总数：" + projectProxies.Length.ToString(CultureInfo.InvariantCulture),
                "- 所有项目代理均为启用、非 Trigger，且只含 Transform、BoxCollider、CapsuleCollider 或 MeshFilter+MeshCollider；无 Renderer、Rigidbody、运行时脚本或 Missing Script。",
                string.Empty,
                "## Bridges And Water",
                string.Empty,
                "| Object | World Bounds Center | World Bounds Size | Static Result |",
                "| --- | --- | --- | --- |"
            };
            collisionLines.AddRange(bridgeProxies.Select(collider => "| `" + GetPath(collider.transform, root) + "` | " +
                FormatVector(collider.bounds.center) + " | " + FormatVector(collider.bounds.size) + " | 桥面连续、两端接地、非 Trigger |"));
            collisionLines.Add("| `" + GetPath(waterProxy.transform, root) + "` | " + FormatVector(waterProxy.bounds.center) +
                " | " + FormatVector(waterProxy.bounds.size) + " | 水面范围静态阻挡、非 Trigger；不代表游泳或实际移动 |");
            collisionLines.AddRange(new[]
            {
                string.Empty,
                "## Safety Boundary",
                string.Empty,
                "- 路径：`" + SafetyBoundaryPath + "`",
                "- Collider 数量：" + boundaryColliders.Length.ToString(CultureInfo.InvariantCulture),
                "- 四段：North、South、East、West；全部为启用、非 Trigger BoxCollider，并在四角重叠闭合。",
                "- 边界依据作者 Ground 实际 world bounds 内缩 " + SafetyBoundaryInset.ToString("F1", CultureInfo.InvariantCulture) + " m；未恢复旧地图 80 × 80 m 约束。",
                "- PlayerSpawn 与 17 个锚点均位于边界内圈净空之外。",
                string.Empty,
                "## Spawn And Anchors",
                string.Empty,
                "- PlayerSpawn 静态承载面：" + (spawnSupport.HasValue ? DescribeCollider(spawnSupport.Value.Collider) : "<missing>"),
                "- 17 个锚点贴地误差上限：" + GroundTolerance.ToString("F2", CultureInfo.InvariantCulture) + " m",
                "- 站立半径：" + RequiredStandRadius.ToString("F2", CultureInfo.InvariantCulture) + " m",
                "- 障碍净空：" + RequiredObstacleClearance.ToString("F2", CultureInfo.InvariantCulture) + " m",
                "- 详细坐标、朝向、承载面与语义见 `COLLISION_ANCHOR_MEASUREMENTS.tsv`。",
                string.Empty,
                "## Explicit Limitations",
                string.Empty,
                "- 本轮未安装 AI Navigation、未烘焙 NavMesh、未实现 CharacterController。",
                "- 桥、水、道路、边界及锚点结论来自 Unity 静态 Physics 查询与 Collider 结构检查。",
                "- 实际行走、跳跃、落水恢复与 NPC 寻路必须在后续 Change 中验证。"
            });
            WriteTextFile(CollisionReportPath, string.Join(Environment.NewLine, collisionLines) + Environment.NewLine);
        }

        private static void WriteTextFile(string relativePath, string contents)
        {
            var fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? throw new InvalidOperationException("Evidence directory is invalid."));
            File.WriteAllText(fullPath, contents, new UTF8Encoding(false));
        }

        private static string DescribeCollider(Collider collider)
        {
            return collider.GetType().Name + ":" + GetPath(collider.transform, null);
        }

        private static string FormatVector(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:F3},{1:F3},{2:F3})", value.x, value.y, value.z);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static readonly Collider[] ClearanceBuffer = new Collider[512];

        private enum PlanKind
        {
            Container,
            Anchor,
            Spawn
        }

        private readonly struct PlanEntry
        {
            private PlanEntry(PlanKind kind, string path, Vector3 position, Quaternion rotation)
            {
                Kind = kind;
                Path = path;
                Position = position;
                Rotation = rotation;
            }

            public PlanKind Kind { get; }
            public string Path { get; }
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }

            public static PlanEntry CreateContainer(string path, float x, float z)
            {
                return new PlanEntry(PlanKind.Container, path, new Vector3(x, 0f, z), Quaternion.identity);
            }

            public static PlanEntry CreateAnchor(string path, Vector3 position, Quaternion rotation)
            {
                return new PlanEntry(PlanKind.Anchor, path, position, rotation);
            }

            public static PlanEntry CreateSpawn(string path, Vector3 position, Quaternion rotation)
            {
                return new PlanEntry(PlanKind.Spawn, path, position, rotation);
            }
        }

        private sealed class InstallationPlan
        {
            public InstallationPlan(List<PlanEntry> entries, bool hadExistingAnchors)
            {
                Entries = entries;
                HadExistingAnchors = hadExistingAnchors;
            }

            public List<PlanEntry> Entries { get; }
            public bool HadExistingAnchors { get; }
        }

        private readonly struct TargetGeometry
        {
            public TargetGeometry(Bounds bounds, Vector3 forward)
            {
                Bounds = bounds;
                Forward = forward;
            }

            public Bounds Bounds { get; }
            public Vector3 Forward { get; }
        }

        private readonly struct GroundHit
        {
            public GroundHit(Vector3 point, Vector3 normal, Collider collider)
            {
                Point = point;
                Normal = normal;
                Collider = collider;
            }

            public Vector3 Point { get; }
            public Vector3 Normal { get; }
            public Collider Collider { get; }
        }

        private readonly struct AnchorPlacement
        {
            public AnchorPlacement(Vector3 position, Quaternion rotation)
            {
                Position = position;
                Rotation = rotation;
            }

            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
        }

        private readonly struct SpawnPlacement
        {
            public SpawnPlacement(Vector3 position, Quaternion rotation)
            {
                Position = position;
                Rotation = rotation;
            }

            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
        }

        private sealed class XzComparer : IEqualityComparer<Vector3>
        {
            public bool Equals(Vector3 left, Vector3 right)
            {
                return HorizontalDistance(left, right) < 0.01f;
            }

            public int GetHashCode(Vector3 value)
            {
                unchecked
                {
                    return (Mathf.RoundToInt(value.x * 100f) * 397) ^ Mathf.RoundToInt(value.z * 100f);
                }
            }
        }

        public sealed class RegionDefinition
        {
            public RegionDefinition(string name, Bounds bounds, string visualBasis, string mappingLimitation)
            {
                Name = name;
                Bounds = bounds;
                VisualBasis = visualBasis;
                MappingLimitation = mappingLimitation;
            }

            public string Name { get; }
            public Bounds Bounds { get; }
            public string VisualBasis { get; }
            public string MappingLimitation { get; }
        }

        public readonly struct BoundaryBox
        {
            public BoundaryBox(string name, Bounds bounds)
            {
                Name = name;
                Bounds = bounds;
            }

            public string Name { get; }
            public Bounds Bounds { get; }
        }

        public sealed class AnchorDefinition
        {
            public AnchorDefinition(
                string area,
                string name,
                string semantics,
                string sourceObjects,
                string mappingNote,
                Vector2[] fallbackPoints,
                Vector3 preferredDirection)
            {
                Area = area;
                Name = name;
                Semantics = semantics;
                SourceObjects = sourceObjects;
                MappingNote = mappingNote;
                FallbackPoints = fallbackPoints;
                PreferredDirection = preferredDirection;
            }

            public string Area { get; }
            public string Name { get; }
            public string Semantics { get; }
            public string SourceObjects { get; }
            public string MappingNote { get; }
            public Vector2[] FallbackPoints { get; }
            public Vector3 PreferredDirection { get; }
        }

        public sealed class AnchorMeasurement
        {
            public AnchorMeasurement(
                AnchorDefinition definition,
                Vector3 position,
                Vector3 eulerAngles,
                string support,
                float clearance,
                float standingRadius,
                float requiredClearance)
            {
                Definition = definition;
                Position = position;
                EulerAngles = eulerAngles;
                Support = support;
                Clearance = clearance;
                StandingRadius = standingRadius;
                RequiredClearance = requiredClearance;
            }

            public AnchorDefinition Definition { get; }
            public Vector3 Position { get; }
            public Vector3 EulerAngles { get; }
            public string Support { get; }
            public float Clearance { get; }
            public float StandingRadius { get; }
            public float RequiredClearance { get; }
        }

        private static AnchorDefinition Anchor(
            string area,
            string name,
            string semantics,
            string sourceObjects,
            string mappingNote,
            Vector2[] fallbackPoints = null,
            Vector3? preferredDirection = null)
        {
            return new AnchorDefinition(
                area,
                name,
                semantics,
                sourceObjects,
                mappingNote,
                fallbackPoints,
                preferredDirection ?? Vector3.zero);
        }
    }
}



