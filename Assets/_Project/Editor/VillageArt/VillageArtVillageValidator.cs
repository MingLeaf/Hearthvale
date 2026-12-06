using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageArt
{
    public sealed class VillageArtValidationResult
    {
        internal VillageArtValidationResult(string scenePath, string report, string[] errors, SceneMetrics metrics)
        {
            ScenePath = scenePath;
            Report = report;
            Errors = errors ?? Array.Empty<string>();
            Metrics = metrics;
        }

        public string ScenePath { get; }
        public string Report { get; }
        public string[] Errors { get; }
        public SceneMetrics Metrics { get; }
        public bool Passed => Errors.Length == 0;
    }

    public sealed class SceneMetrics
    {
        public int TransformCount { get; internal set; }
        public int RendererCount { get; internal set; }
        public int MaterialCount { get; internal set; }
        public int TextureCount { get; internal set; }
        public int MeshCount { get; internal set; }
        public int TriangleCount { get; internal set; }
        public int DistinctMeshTriangleCount { get; internal set; }
        public int PrefabInstanceCount { get; internal set; }
        public int PrimitiveCount { get; internal set; }
        public int AnchorCount { get; internal set; }
        public int TreeCount { get; internal set; }
        public int ColliderCount { get; internal set; }
        public int SafetyBoundaryColliderCount { get; internal set; }
    }

    public sealed class ValidationCheck
    {
        internal ValidationCheck(string name, string[] errors)
        {
            Name = name;
            Errors = errors ?? Array.Empty<string>();
        }

        public string Name { get; }
        public string[] Errors { get; }
        public bool Passed => Errors.Length == 0;
    }

    public sealed class VisualMeasurement
    {
        public string Kind { get; internal set; }
        public string Path { get; internal set; }
        public bool HasVisualBounds { get; internal set; }
        public Bounds VisualBounds { get; internal set; }
        public bool HasColliderBounds { get; internal set; }
        public Bounds ColliderBounds { get; internal set; }
    }

    public sealed class AnchorMeasurement
    {
        public string Path { get; internal set; }
        public Vector3 Position { get; internal set; }
        public float GroundHeightDelta { get; internal set; }
        public float StandingClearance { get; internal set; }
        public float ObstacleClearance { get; internal set; }
        public string NearestObstaclePath { get; internal set; }
        public float FacingDot { get; internal set; }
    }

    public static class VillageArtVillageValidator
    {
        public const string ValidateMenuPath = "Tools/Hearthvale/Validate Village";
        public const string EvidenceFileName = "VILLAGE_VALIDATION_REPORT.md";
        public const string OwnershipMarkerName = VillageArtVillageBuilder.OwnershipMarkerName;

        private const float MeasurementTolerance = 0.01f;
        private const float AnchorGroundHeight = 0.15f;
        private const float AnchorStandRadius = 1f;
        private const float RequiredObstacleClearance = 2f;
        private const float MainRoadMinimumWidth = 4f;
        private const float SpurRoadMinimumWidth = 3f;
        private const float GroundMinimumSize = 80f;

        private static readonly string[] LargeRockCollisionPaths = Enumerable.Range(1, 6)
            .Select(index => $"Village/Environment/Woodland/Art/HV_Rock_{index:00}/Collision")
            .ToArray();

        private static readonly string[] BuildingCollisionPaths =
        {
            "Village/Landmarks/Farm/Art/HV_Farm_House/Collision",
            "Village/Landmarks/Farm/Art/HV_Farm_Stable/Collision",
            "Village/Landmarks/Smithy/Art/HV_Smithy_Blacksmith/Collision",
            "Village/Landmarks/Tavern/Art/HV_Tavern_Inn/Collision",
            "Village/Landmarks/Residences/Art/HV_Residence_A/Collision",
            "Village/Landmarks/Residences/Art/HV_Residence_B/Collision",
            "Village/Landmarks/Residences/Art/HV_Residence_C/Collision"
        };

        [MenuItem(ValidateMenuPath)]
        public static void ValidateFromMenu()
        {
            var result = ValidateAndRecordEvidence();
            EditorUtility.DisplayDialog("Hearthvale Village Validation",
                $"Village passed static scene validation.\nReport: {EvidencePath()}", "OK");
        }

        public static VillageArtValidationResult ValidateAndRecordEvidence()
        {
            var result = ValidateFormalScene();
            WriteReport(result);
            if (!result.Passed)
            {
                throw new InvalidOperationException(
                    $"Village validation failed with {result.Errors.Length} error(s). See {EvidencePath()}.");
            }
            return result;
        }

        public static VillageArtValidationResult ValidateFormalScene()
        {
            var scene = SceneManager.GetSceneByPath(VillageArtBuildManifest.ScenePath);
            var opened = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(VillageArtBuildManifest.ScenePath, OpenSceneMode.Additive);
                opened = true;
            }
            try { return ValidateScene(scene, VillageArtBuildManifest.ScenePath, false); }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static VillageArtValidationResult ValidateScene(Scene scene, string scenePath, bool requireSavedScene)
        {
            var checks = new List<ValidationCheck>();
            var visualRows = new List<VisualMeasurement>();
            var anchorRows = new List<AnchorMeasurement>();
            var metrics = new SceneMetrics();
            var root = VillageArtVillageBuilder.FindVillageRoot(scene);
            RunCheck(checks, "Scene identity, load state, GUID and Build Settings", errors =>
                ValidateSceneIdentity(scene, scenePath, requireSavedScene, root, errors));
            if (root == null)
            {
                return BuildResult(scenePath, checks, visualRows, anchorRows, metrics);
            }

            RunCheck(checks, "Builder final-state contract", errors =>
            {
                foreach (var error in VillageArtVillageBuilder.ValidateSceneContract(scenePath))
                {
                    errors.Add(error);
                }
            });
            RunCheck(checks, "Zones, owned art roots and ownership markers", errors =>
                ValidateZonesAndArtOwnership(root, errors));
            RunCheck(checks, "Generated Prefabs, primitives and transforms", errors =>
                ValidateGeneratedObjects(root, metrics, errors, visualRows));
            RunCheck(checks, "Missing component, mesh and material references", errors =>
                ValidateMissingReferences(root, errors));
            RunCheck(checks, "Ground and roads measured from Colliders", errors =>
                ValidateGroundAndRoads(root, errors));
            RunCheck(checks, "Invisible map safety boundary", errors =>
            {
                VillageArtSafetyBoundary.Validate(root, errors, out var safetyBoundaryColliderCount);
                metrics.SafetyBoundaryColliderCount = safetyBoundaryColliderCount;
            });
            RunCheck(checks, "Static obstacle clearance measured from Colliders", errors =>
                ValidateObstacleClearances(root, errors));
            RunCheck(checks, "Spatial anchors and standing clearance", errors =>
                ValidateAnchors(root, anchorRows, metrics, errors));
            RunCheck(checks, "URP renderers, materials and textures", errors =>
                ValidateRenderersAndMaterials(root, metrics, errors));
            RunCheck(checks, "PlayerSpawn, lighting and fixed camera", errors =>
                ValidateSpawnLightingAndCamera(root, errors));
            RunCheck(checks, "Deferred runtime gameplay components", errors =>
                ValidateDeferredRuntimeComponents(root, errors));
            CompleteMetrics(root, metrics);
            return BuildResult(scenePath, checks, visualRows, anchorRows, metrics);
        }

        private static void RunCheck(
            ICollection<ValidationCheck> checks,
            string name,
            Action<ICollection<string>> action)
        {
            var errors = new List<string>();
            try
            {
                action(errors);
            }
            catch (Exception exception)
            {
                errors.Add($"{name} threw {exception.GetType().Name}: {exception.Message}");
            }

            checks.Add(new ValidationCheck(name, errors.ToArray()));
        }

        private static string EvidencePath() =>
            Path.Combine(VillageArtBuildManifest.EvidenceRoot, EvidenceFileName);

        private static void WriteReport(VillageArtValidationResult result)
        {
            Directory.CreateDirectory(VillageArtBuildManifest.EvidenceRoot);
            File.WriteAllText(EvidencePath(), result.Report, new UTF8Encoding(false));
        }

        private static void ValidateSceneIdentity(
            Scene scene,
            string scenePath,
            bool requireSavedScene,
            Transform root,
            ICollection<string> errors)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                errors.Add($"Village scene is not loaded: {scenePath}");
                return;
            }

            var villageRoots = scene.GetRootGameObjects().Count(candidate => candidate.name == "Village");
            if (villageRoots != 1 || root == null)
            {
                errors.Add($"Scene must contain exactly one root named 'Village'; actual={villageRoots}: {scenePath}");
            }

            if (requireSavedScene && scene.isDirty)
            {
                errors.Add($"Village scene must be saved and clean before validation: {scenePath}");
            }

            if (!string.Equals(scenePath, VillageArtBuildManifest.ScenePath, StringComparison.Ordinal))
            {
                return;
            }

            var guid = AssetDatabase.AssetPathToGUID(scenePath);
            if (!string.Equals(guid, VillageArtVillageBuilder.ExpectedSceneGuid, StringComparison.Ordinal))
            {
                errors.Add($"Village scene GUID changed: expected {VillageArtVillageBuilder.ExpectedSceneGuid}, actual {guid}");
            }

            var enabledScenes = EditorBuildSettings.scenes.Where(entry => entry.enabled).ToArray();
            if (enabledScenes.Length != 1 ||
                !string.Equals(enabledScenes[0].path, VillageArtBuildManifest.ScenePath, StringComparison.Ordinal))
            {
                errors.Add($"Build Settings must contain exactly the enabled Village scene: {VillageArtBuildManifest.ScenePath}");
            }
        }

        private static void ValidateZonesAndArtOwnership(Transform root, ICollection<string> errors)
        {
            foreach (var path in VillageArtBuildManifest.RequiredZoneRoots)
            {
                if (VillageArtVillageBuilder.FindTransform(root, path) == null)
                {
                    errors.Add($"Required Village object is missing: {path}");
                }
            }

            foreach (var zonePath in VillageArtVillageLayout.ArtZonePaths)
            {
                var zone = VillageArtVillageBuilder.FindTransform(root, zonePath);
                if (zone == null)
                {
                    continue;
                }

                var art = zone.Find(VillageArtVillageLayout.ArtRootName);
                if (art == null)
                {
                    errors.Add($"Generated art root is missing: {zonePath}/{VillageArtVillageLayout.ArtRootName}");
                    continue;
                }

                var markers = art.Cast<Transform>().Where(child => child.name == OwnershipMarkerName).ToArray();
                if (markers.Length != 1)
                {
                    errors.Add($"Art root must contain exactly one ownership marker: {GetPath(art)}; actual={markers.Length}");
                }
                else if (markers[0].childCount != 0 || markers[0].GetComponents<Component>().Length != 1)
                {
                    errors.Add($"Art ownership marker must be a transform-only leaf: {GetPath(markers[0])}");
                }

                var expectedChildren = new HashSet<string>(StringComparer.Ordinal) { OwnershipMarkerName };
                expectedChildren.UnionWith(VillageArtVillageLayout.Placements
                    .Where(item => item.ZonePath == zonePath)
                    .Select(item => item.ObjectName));
                expectedChildren.UnionWith(VillageArtVillageLayout.PrimitiveAdditions
                    .Where(item => item.ZonePath == zonePath)
                    .Select(item => item.ObjectName));

                foreach (Transform child in art)
                {
                    if (!expectedChildren.Contains(child.name))
                    {
                        errors.Add($"Unknown object under owned art root (will not be treated as generated): {GetPath(child)}");
                    }
                }

                foreach (var expected in expectedChildren)
                {
                    if (art.Find(expected) == null)
                    {
                        errors.Add($"Generated object is missing from owned art root: {GetPath(art)}/{expected}");
                    }
                }
            }
        }

        private static void ValidateGeneratedObjects(
            Transform root,
            SceneMetrics metrics,
            ICollection<string> errors,
            ICollection<VisualMeasurement> measurements)
        {
            foreach (var definition in VillageArtVillageLayout.Placements)
            {
                var target = VillageArtVillageBuilder.FindTransform(root, definition.ObjectPath);
                if (target == null)
                {
                    continue;
                }

                metrics.PrefabInstanceCount++;
                var source = PrefabUtility.GetCorrespondingObjectFromSource(target.gameObject);
                var sourcePath = source == null ? string.Empty : AssetDatabase.GetAssetPath(source);
                var expectedPath = VillageArtBuildManifest.PrefabAssetPath(definition.PrefabName);
                if (PrefabUtility.GetPrefabAssetType(target.gameObject) != PrefabAssetType.Regular)
                {
                    errors.Add($"Generated object is not a Prefab instance: {definition.ObjectPath}");
                }

                if (!string.Equals(sourcePath, expectedPath, StringComparison.Ordinal))
                {
                    errors.Add($"Prefab instance source mismatch: {definition.ObjectPath}; expected={expectedPath}, actual={sourcePath}");
                }

                var model = VillageArtBuildManifest.GetModel(definition.PrefabName);
                var hierarchyError = string.Empty;
                if (source == null || !VillageArtPrefabFactory.ValidatePrefabHierarchy(source, model, out hierarchyError))
                {
                    errors.Add($"Prefab contract failed: {definition.ObjectPath}; {hierarchyError}");
                }

                if (!Approximately(target.localPosition, definition.Position) ||
                    !ApproximatelyEuler(target.localEulerAngles, definition.EulerAngles) ||
                    !Approximately(target.localScale, Vector3.one * definition.Scale))
                {
                    errors.Add($"Generated Prefab transform differs from manifest: {definition.ObjectPath}");
                }

                var row = MeasureArtObject(target, "Prefab");
                measurements.Add(row);
                if (!row.HasVisualBounds)
                {
                    errors.Add($"Generated Prefab has no Renderer visual bounds: {definition.ObjectPath}");
                }
                else if (row.VisualBounds.size.y <= 0.01f)
                {
                    errors.Add($"Generated Prefab has zero-height visual bounds: {definition.ObjectPath}");
                }
                else if (row.VisualBounds.min.y > 0.35f && !IsIntentionalWallOrSurfaceProp(definition.ObjectName))
                {
                    errors.Add($"Generated Prefab appears suspended above the ground: {definition.ObjectPath}; minY={row.VisualBounds.min.y:F3}");
                }
            }

            foreach (var definition in VillageArtVillageLayout.PrimitiveAdditions)
            {
                var target = VillageArtVillageBuilder.FindTransform(root, definition.ObjectPath);
                if (target == null)
                {
                    continue;
                }

                metrics.PrimitiveCount++;
                if (PrefabUtility.GetPrefabAssetType(target.gameObject) != PrefabAssetType.NotAPrefab ||
                    target.childCount != 0 || target.GetComponents<Component>().Length != 3)
                {
                    errors.Add($"Generated primitive contract failed: {definition.ObjectPath}");
                }

                if (!Approximately(target.localPosition, definition.Position) ||
                    !Approximately(target.localEulerAngles, Vector3.zero) ||
                    !Approximately(target.localScale, definition.Size))
                {
                    errors.Add($"Generated primitive transform differs from manifest: {definition.ObjectPath}");
                }

                if (target.GetComponent<Collider>() != null)
                {
                    errors.Add($"Generated decorative primitive unexpectedly has a Collider: {definition.ObjectPath}");
                }

                var renderer = target.GetComponent<Renderer>();
                var expectedMaterialPath = VillageArtBuildManifest.MaterialAssetPath(definition.MaterialName);
                var actualMaterialPath = renderer == null || renderer.sharedMaterial == null
                    ? string.Empty
                    : AssetDatabase.GetAssetPath(renderer.sharedMaterial);
                if (!string.Equals(actualMaterialPath, expectedMaterialPath, StringComparison.Ordinal))
                {
                    errors.Add($"Generated primitive material mismatch: {definition.ObjectPath}; expected={expectedMaterialPath}, actual={actualMaterialPath}");
                }

                measurements.Add(MeasureArtObject(target, "Primitive"));
            }

            var treeNames = new HashSet<string>(VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);
            metrics.TreeCount = VillageArtVillageLayout.Placements.Count(item => treeNames.Contains(item.PrefabName));
        }

        private static void ValidateMissingReferences(Transform root, ICollection<string> errors)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (var component in transform.GetComponents<Component>())
                {
                    if (component == null)
                    {
                        errors.Add($"Missing script or component: {GetPath(transform)}");
                    }
                }

                var filter = transform.GetComponent<MeshFilter>();
                if (filter != null && (filter.sharedMesh == null || !AssetDatabase.Contains(filter.sharedMesh)))
                {
                    errors.Add($"Renderer mesh reference is missing or non-persistent: {GetPath(transform)}");
                }

                var renderer = transform.GetComponent<Renderer>();
                if (renderer == null)
                {
                    continue;
                }

                if (renderer.sharedMaterials.Length == 0)
                {
                    errors.Add($"Renderer has no material slot: {GetPath(transform)}");
                }

                for (var index = 0; index < renderer.sharedMaterials.Length; index++)
                {
                    var material = renderer.sharedMaterials[index];
                    if (material == null || !AssetDatabase.Contains(material))
                    {
                        errors.Add($"Renderer material slot is missing or non-persistent: {GetPath(transform)}[{index}]");
                    }
                }
            }
        }

        private static bool IsIntentionalWallOrSurfaceProp(string objectName)
        {
            return objectName.IndexOf("Lantern", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("Banner", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ValidateGroundAndRoads(Transform root, ICollection<string> errors)
        {
            if (!TryGetSingleEnabledBoxCollider(root, "Village/Environment/Ground", errors, out var groundBounds))
            {
                return;
            }

            if (groundBounds.size.x < GroundMinimumSize || groundBounds.size.z < GroundMinimumSize)
            {
                errors.Add($"Ground Collider is smaller than 80 m: size={groundBounds.size.x:F3}x{groundBounds.size.z:F3}");
            }

            var mainRoads = new List<Bounds>();
            foreach (var path in VillageArtVillageBuilder.MainRoadPaths)
            {
                if (!TryGetSingleEnabledBoxCollider(root, path, errors, out var bounds))
                {
                    continue;
                }

                mainRoads.Add(bounds);
                var width = Mathf.Min(bounds.size.x, bounds.size.z);
                if (width + MeasurementTolerance < MainRoadMinimumWidth)
                {
                    errors.Add($"Main road Collider is narrower than 4 m: {path}; width={width:F3}");
                }
            }

            var targets = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Village/Environment/Roads/SpurRoad_Farm", "Village/Landmarks/Farm/Art/HV_Farm_Stable/Collision" },
                { "Village/Environment/Roads/SpurRoad_Smithy", "Village/Landmarks/Smithy/Art/HV_Smithy_Blacksmith/Collision" },
                { "Village/Environment/Roads/SpurRoad_Tavern", "Village/Landmarks/Tavern/Art/HV_Tavern_Inn/Collision" },
                { "Village/Environment/Roads/SpurRoad_Residences", "Village/Landmarks/Residences/Art/HV_Residence_A/Collision" }
            };

            foreach (var path in VillageArtVillageBuilder.SpurRoadPaths)
            {
                if (!TryGetSingleEnabledBoxCollider(root, path, errors, out var bounds))
                {
                    continue;
                }

                var width = Mathf.Min(bounds.size.x, bounds.size.z);
                if (width + MeasurementTolerance < SpurRoadMinimumWidth)
                {
                    errors.Add($"Spur road Collider is narrower than 3 m: {path}; width={width:F3}");
                }

                if (!mainRoads.Any(mainBounds => PlanarIntersects(mainBounds, bounds)))
                {
                    errors.Add($"Spur road Collider does not meet a main road Collider: {path}");
                }

                if (!targets.TryGetValue(path, out var targetPath))
                {
                    errors.Add($"Spur road has no approved destination mapping: {path}");
                    continue;
                }

                var target = VillageArtVillageBuilder.FindTransform(root, targetPath);
                var targetColliders = target == null
                    ? Array.Empty<Collider>()
                    : target.GetComponentsInChildren<Collider>(true).Where(collider => collider.enabled).ToArray();
                if (targetColliders.Length == 0)
                {
                    errors.Add($"Spur road destination Collider is missing: {path} -> {targetPath}");
                    continue;
                }

                var clearance = targetColliders.Min(collider => VillageArtPlanarGeometry.Clearance(bounds, collider));
                if (clearance > 6f + MeasurementTolerance)
                {
                    errors.Add($"Spur road does not reach its required area within 6 m: {path} -> {targetPath}; Collider clearance={clearance:F3}");
                }
            }
        }

        private static void ValidateObstacleClearances(Transform root, ICollection<string> errors)
        {
            var roadColliders = new List<(string Path, Collider Collider)>();
            foreach (var path in VillageArtVillageBuilder.AllRoadPaths)
            {
                foreach (var collider in GetEnabledColliders(root, path))
                {
                    roadColliders.Add((path, collider));
                }
            }

            var buildings = new List<(string Path, Collider Collider)>();
            foreach (var path in BuildingCollisionPaths)
            {
                AddRequiredColliders(root, path, errors, buildings);
            }

            foreach (var building in buildings)
            {
                foreach (var road in roadColliders)
                {
                    ValidateMinimumPlanarClearance(building.Path, building.Collider, road.Path, road.Collider, errors);
                }
            }

            for (var first = 0; first < buildings.Count; first++)
            {
                for (var second = first + 1; second < buildings.Count; second++)
                {
                    if (buildings[first].Path == buildings[second].Path)
                    {
                        continue;
                    }
                    ValidateMinimumPlanarClearance(buildings[first].Path, buildings[first].Collider,
                        buildings[second].Path, buildings[second].Collider, errors);
                }
            }

            var treeNames = new HashSet<string>(VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);
            var trees = new List<(string Path, Collider Collider)>();
            foreach (var placement in VillageArtVillageLayout.Placements.Where(item => treeNames.Contains(item.PrefabName)))
            {
                AddRequiredColliders(root, placement.ObjectPath + "/Collision", errors, trees);
            }

            var rocks = new List<(string Path, Collider Collider)>();
            foreach (var path in LargeRockCollisionPaths)
            {
                AddRequiredColliders(root, path, errors, rocks);
            }

            foreach (var obstacle in trees.Concat(rocks))
            {
                foreach (var road in roadColliders)
                {
                    ValidateMinimumPlanarClearance(obstacle.Path, obstacle.Collider, road.Path, road.Collider, errors);
                }
                foreach (var building in buildings)
                {
                    ValidateMinimumPlanarClearance(obstacle.Path, obstacle.Collider, building.Path, building.Collider, errors);
                }
            }
        }

        private static void ValidateAnchors(
            Transform root,
            ICollection<AnchorMeasurement> measurements,
            SceneMetrics metrics,
            ICollection<string> errors)
        {
            const int expectedAnchorCount = 17;
            TryGetSingleEnabledBoxCollider(root, "Village/Environment/Ground", errors, out var groundBounds);
            var groundTop = groundBounds.max.y;

            var obstacles = root.GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.enabled && !collider.isTrigger && !IsSurfaceCollider(collider.transform))
                .ToArray();
            var anchors = root.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.parent != null && transform.parent.name == "Anchors")
                .OrderBy(GetPath, StringComparer.Ordinal)
                .ToArray();
            metrics.AnchorCount = anchors.Length;

            if (anchors.Length != expectedAnchorCount)
            {
                errors.Add($"Spatial anchor count mismatch: expected={expectedAnchorCount}, actual={anchors.Length}");
            }

            foreach (var anchor in anchors)
            {
                var path = GetPath(anchor);
                if (anchor.childCount != 0 || anchor.GetComponents<Component>().Length != 1)
                {
                    errors.Add($"Spatial anchor must be a transform-only leaf: {path}");
                }

                var position = anchor.position;
                var groundHeightDelta = Mathf.Abs(position.y - groundTop);
                if (groundHeightDelta > AnchorGroundHeight + MeasurementTolerance)
                {
                    errors.Add($"Spatial anchor height does not match the ground: {path}; groundDelta={groundHeightDelta:F3}");
                }

                if (Mathf.Abs(position.y - 0.05f) > MeasurementTolerance)
                {
                    errors.Add($"Spatial anchor expected y=0.05 m: {path}; actualY={position.y:F3}");
                }

                var nearestObstacle = obstacles
                    .Select(collider => new { Collider = collider, Clearance = VillageArtPlanarGeometry.Clearance(position, collider) })
                    .OrderBy(item => item.Clearance)
                    .FirstOrDefault();
                var obstacleClearance = nearestObstacle == null ? float.PositiveInfinity : nearestObstacle.Clearance;
                var nearestObstaclePath = nearestObstacle == null ? "unbounded" : GetPath(nearestObstacle.Collider.transform);
                var standingClearance = obstacleClearance - AnchorStandRadius;
                if (obstacleClearance + MeasurementTolerance < RequiredObstacleClearance)
                {
                    errors.Add($"Spatial anchor lacks 2 m Collider clearance: {path}; nearest={nearestObstaclePath}; clearance={obstacleClearance:F3}");
                }

                var owningCollision = anchor.parent.parent == null ? null : anchor.parent.parent.Find("Collision");
                var owningCollider = owningCollision == null
                    ? null
                    : owningCollision.GetComponentsInChildren<Collider>(true).FirstOrDefault(collider => collider.enabled);
                if (owningCollider == null)
                {
                    errors.Add($"Spatial anchor owning Collision is missing: {path}");
                }

                var facingDot = owningCollider == null ? 0f : FacingDot(anchor, owningCollider);
                if (facingDot < 0.5f - MeasurementTolerance)
                {
                    errors.Add($"Spatial anchor does not face its interaction target: {path}; dot={facingDot:F3}");
                }

                measurements.Add(new AnchorMeasurement
                {
                    Path = path,
                    Position = position,
                    GroundHeightDelta = groundHeightDelta,
                    StandingClearance = standingClearance,
                    ObstacleClearance = obstacleClearance,
                    FacingDot = facingDot
                });
            }
        }

        private static void ValidateRenderersAndMaterials(
            Transform root,
            SceneMetrics metrics,
            ICollection<string> errors)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.enabled)
                .ToArray();
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();

            foreach (var renderer in renderers)
            {
                var path = GetPath(renderer.transform);
                if (renderer.sharedMaterials.Length == 0)
                {
                    errors.Add($"Enabled Renderer has no material slot: {path}");
                    continue;
                }

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !AssetDatabase.Contains(material))
                    {
                        errors.Add($"Enabled Renderer has a missing or non-persistent material: {path}");
                        continue;
                    }

                    materials.Add(material);
                    var materialPath = AssetDatabase.GetAssetPath(material);
                    if (!materialPath.StartsWith(VillageArtBuildManifest.MaterialRoot + "/", StringComparison.Ordinal))
                    {
                        errors.Add($"Renderer uses a material outside the project-owned Village material root: {path}; material={materialPath}");
                    }

                    if (material.shader == null || material.shader.name != "Universal Render Pipeline/Lit")
                    {
                        errors.Add($"Renderer uses an unsupported shader: {path}; material={materialPath}, shader={(material.shader == null ? "<null>" : material.shader.name)}");
                        continue;
                    }

                    if (!material.HasProperty("_BaseColor") || material.GetColor("_BaseColor").a <= 0f)
                    {
                        errors.Add($"Renderer material has an invisible or missing _BaseColor: {path}; material={materialPath}");
                    }

                    ValidateMaterialTextures(material, materialPath, textures, errors);
                    var definition = VillageArtBuildManifest.Materials.FirstOrDefault(item =>
                        string.Equals(item.Name, Path.GetFileNameWithoutExtension(materialPath), StringComparison.Ordinal));
                    if (definition != null && definition.AlphaClip)
                    {
                        ValidateAlphaClipping(material, materialPath, errors);
                    }
                }
            }

            metrics.RendererCount = renderers.Length;
            metrics.MaterialCount = materials.Count;
            metrics.TextureCount = textures.Count;
        }

        private static void ValidateSpawnLightingAndCamera(Transform root, ICollection<string> errors)
        {
            TryGetSingleEnabledBoxCollider(root, "Village/Environment/Ground", errors, out var groundBounds);
            var spawn = VillageArtVillageBuilder.FindTransform(root, "Village/Markers/PlayerSpawn");
            if (spawn == null)
            {
                errors.Add("PlayerSpawn is missing.");
            }
            else
            {
                if (!Approximately(spawn.position, new Vector3(0f, 0.1f, -24f)))
                {
                    errors.Add($"PlayerSpawn position changed: actual={spawn.position:F3}");
                }
                if (spawn.position.y < 0.01f || spawn.position.y > 0.5f)
                {
                    errors.Add($"PlayerSpawn is not at a usable height: y={spawn.position.y:F3}");
                }
                if (!ContainsPlanarPoint(groundBounds, spawn.position))
                {
                    errors.Add($"PlayerSpawn lies outside the Ground Collider: {spawn.position:F3}");
                }

                var obstacles = root.GetComponentsInChildren<Collider>(true)
                    .Where(collider => collider.enabled && !collider.isTrigger && !IsSurfaceCollider(collider.transform))
                    .ToArray();
                var clearance = obstacles.Length == 0
                    ? float.PositiveInfinity
                    : obstacles.Min(collider => VillageArtPlanarGeometry.Clearance(spawn.position, collider));
                if (clearance < 1f - MeasurementTolerance)
                {
                    errors.Add($"PlayerSpawn lacks 1 m Collider clearance: clearance={clearance:F3}");
                }
            }

            var lights = root.GetComponentsInChildren<Light>(true);
            var directionalLights = lights.Where(light => light.type == LightType.Directional).ToArray();
            if (directionalLights.Length != 1)
            {
                errors.Add($"Village must contain exactly one Directional Light; actual={directionalLights.Length}");
            }

            var light = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/Directional Light")?.GetComponent<Light>();
            if (light == null)
            {
                errors.Add("Directional Light component is missing.");
            }
            else
            {
                if (directionalLights.Length == 1 && directionalLights[0] != light)
                {
                    errors.Add("The only Directional Light is not the approved Village/Lighting/Directional Light.");
                }
                if (!ApproximatelyEuler(light.transform.localEulerAngles, new Vector3(50f, 330f, 0f)))
                {
                    errors.Add($"Directional Light rotation changed: actual={light.transform.localEulerAngles:F3}");
                }
                if (!ColorApproximately(light.color, new Color(1f, 0.93f, 0.82f)) ||
                    Mathf.Abs(light.intensity - 1.25f) > MeasurementTolerance ||
                    light.shadows != LightShadows.Soft ||
                    Mathf.Abs(light.shadowStrength - 0.72f) > MeasurementTolerance)
                {
                    errors.Add("Directional Light warm color, intensity, soft shadows or shadow strength differs from the approved baseline.");
                }
            }

            if (RenderSettings.sun != light ||
                RenderSettings.ambientMode != AmbientMode.Trilight ||
                !ColorApproximately(RenderSettings.ambientSkyColor, new Color(0.56f, 0.67f, 0.84f)) ||
                !ColorApproximately(RenderSettings.ambientEquatorColor, new Color(0.72f, 0.68f, 0.58f)) ||
                !ColorApproximately(RenderSettings.ambientGroundColor, new Color(0.34f, 0.31f, 0.24f)) ||
                Mathf.Abs(RenderSettings.reflectionIntensity - 0.65f) > MeasurementTolerance ||
                RenderSettings.fog)
            {
                errors.Add("RenderSettings do not match the approved warm, bright Trilight baseline or fog is enabled.");
            }

            var cameras = root.GetComponentsInChildren<Camera>(true);
            if (cameras.Length != 1)
            {
                errors.Add($"Village must contain exactly one Camera; actual={cameras.Length}");
            }

            var camera = VillageArtVillageBuilder.FindTransform(root, "Village/Camera/VillageCamera")?.GetComponent<Camera>();
            if (camera == null)
            {
                errors.Add("VillageCamera component is missing.");
            }
            else
            {
                if (cameras.Length == 1 && cameras[0] != camera)
                {
                    errors.Add("The only Camera is not Village/Camera/VillageCamera.");
                }
                if (!camera.CompareTag("MainCamera") || !camera.enabled || Mathf.Abs(camera.fieldOfView - 45f) > MeasurementTolerance)
                {
                    errors.Add("VillageCamera must be the enabled MainCamera with FOV 45.");
                }
                if (!Approximately(camera.transform.localPosition, new Vector3(34f, 57f, -42f)) ||
                    !ApproximatelyEuler(camera.transform.localEulerAngles, new Vector3(47f, 320f, 0f)))
                {
                    errors.Add("VillageCamera fixed transform differs from the approved overview framing.");
                }
                if (camera.GetComponents<MonoBehaviour>().Length > 0)
                {
                    errors.Add("VillageCamera contains an unapproved MonoBehaviour.");
                }
            }
        }

        private static void ValidateDeferredRuntimeComponents(Transform root, ICollection<string> errors)
        {
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                errors.Add($"Deferred runtime MonoBehaviour is not allowed: {GetPath(behaviour.transform)} -> {behaviour.GetType().Name}");
            }

            foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
            {
                errors.Add($"Deferred runtime Rigidbody is not allowed: {GetPath(body.transform)}");
            }

            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
            {
                errors.Add($"Deferred runtime Animator is not allowed: {GetPath(animator.transform)}");
            }

            foreach (var collider in root.GetComponentsInChildren<MeshCollider>(true))
            {
                errors.Add($"Complex MeshCollider is not allowed for static village art: {GetPath(collider.transform)}");
            }
        }

        private static void CompleteMetrics(Transform root, SceneMetrics metrics)
        {
            metrics.TransformCount = root.GetComponentsInChildren<Transform>(true).Length;
            metrics.RendererCount = root.GetComponentsInChildren<Renderer>(true).Count(renderer => renderer.enabled);
            metrics.ColliderCount = root.GetComponentsInChildren<Collider>(true).Count(collider => collider.enabled);
            metrics.PrefabInstanceCount = VillageArtVillageLayout.Placements.Count(definition =>
                VillageArtVillageBuilder.FindTransform(root, definition.ObjectPath) != null);
            metrics.PrimitiveCount = VillageArtVillageLayout.PrimitiveAdditions.Count(definition =>
                VillageArtVillageBuilder.FindTransform(root, definition.ObjectPath) != null);
            metrics.AnchorCount = root.GetComponentsInChildren<Transform>(true)
                .Count(transform => transform.parent != null && transform.parent.name == "Anchors");
            var treeNames = new HashSet<string>(VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);
            metrics.TreeCount = VillageArtVillageLayout.Placements.Count(item => treeNames.Contains(item.PrefabName));

            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();
            var meshes = new HashSet<Mesh>();
            var triangles = 0;
            var distinctMeshTriangles = 0;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled))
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
                triangles += meshTriangles;
                if (meshes.Add(filter.sharedMesh))
                {
                    distinctMeshTriangles += meshTriangles;
                }
            }

            metrics.MaterialCount = materials.Count;
            metrics.TextureCount = textures.Count;
            metrics.MeshCount = meshes.Count;
            metrics.TriangleCount = triangles;
            metrics.DistinctMeshTriangleCount = distinctMeshTriangles;
        }

        private static VillageArtValidationResult BuildResult(
            string scenePath,
            IReadOnlyCollection<ValidationCheck> checks,
            IReadOnlyCollection<VisualMeasurement> visualRows,
            IReadOnlyCollection<AnchorMeasurement> anchorRows,
            SceneMetrics metrics)
        {
            var errors = checks.SelectMany(check => check.Errors).ToList();
            var report = new StringBuilder();
            report.AppendLine("# Village Art Static Scene Validation");
            report.AppendLine();
            report.AppendLine($"- Recorded at: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
            report.AppendLine($"- Scene: `{scenePath}`");
            report.AppendLine("- Scope: static visual bounds and physical Collider geometry; this is not a NavMesh or runtime pathfinding validation.");
            report.AppendLine($"- Result: {(errors.Count == 0 ? "PASS" : "FAIL")}");
            report.AppendLine($"- Errors: {errors.Count}");
            report.AppendLine();
            report.AppendLine("## Metrics");
            report.AppendLine();
            report.AppendLine("| Metric | Actual |");
            report.AppendLine("| --- | ---: |");
            report.AppendLine($"| Transforms | {metrics.TransformCount} |");
            report.AppendLine($"| Renderers | {metrics.RendererCount} |");
            report.AppendLine($"| Distinct Materials | {metrics.MaterialCount} |");
            report.AppendLine($"| Distinct Textures | {metrics.TextureCount} |");
            report.AppendLine($"| Distinct Meshes | {metrics.MeshCount} |");
            report.AppendLine($"| Distinct Mesh Triangles | {metrics.DistinctMeshTriangleCount} |");
            report.AppendLine($"| Instanced Scene Triangles | {metrics.TriangleCount} |");
            report.AppendLine($"| Prefab instances | {metrics.PrefabInstanceCount} |");
            report.AppendLine($"| Generated primitives | {metrics.PrimitiveCount} |");
            report.AppendLine($"| Spatial anchors | {metrics.AnchorCount} |");
            report.AppendLine($"| Trees | {metrics.TreeCount} |");
            report.AppendLine($"| Colliders | {metrics.ColliderCount} |");
            report.AppendLine($"| Safety boundary Colliders | {metrics.SafetyBoundaryColliderCount} |");
            report.AppendLine();
            report.AppendLine("## Checks");
            report.AppendLine();
            foreach (var check in checks)
            {
                report.AppendLine($"### {(check.Passed ? "PASS" : "FAIL")} - {check.Name}");
                if (!check.Passed)
                {
                    foreach (var error in check.Errors)
                    {
                        report.AppendLine($"- {error}");
                    }
                }
                report.AppendLine();
            }

            report.AppendLine("## Visual and Collider Measurements");
            report.AppendLine();
            report.AppendLine("| Kind | Path | Visual Bounds | Collider Bounds |");
            report.AppendLine("| --- | --- | --- | --- |");
            foreach (var row in visualRows)
            {
                report.AppendLine($"| {row.Kind} | `{row.Path}` | {FormatBounds(row.HasVisualBounds, row.VisualBounds)} | {FormatBounds(row.HasColliderBounds, row.ColliderBounds)} |");
            }

            report.AppendLine();
            report.AppendLine("## Spatial Anchor Measurements");
            report.AppendLine();
            report.AppendLine("| Path | Position | Ground Delta | Standing Clearance | Obstacle Clearance | Facing Dot |");
            report.AppendLine("| --- | --- | ---: | ---: | ---: | ---: |");
            foreach (var row in anchorRows)
            {
                var obstacle = float.IsPositiveInfinity(row.ObstacleClearance)
                    ? "unbounded"
                    : row.ObstacleClearance.ToString("F3", CultureInfo.InvariantCulture);
                var standing = float.IsPositiveInfinity(row.StandingClearance)
                    ? "unbounded"
                    : row.StandingClearance.ToString("F3", CultureInfo.InvariantCulture);
                report.AppendLine($"| `{row.Path}` | {row.Position.ToString("F3")} | {row.GroundHeightDelta.ToString("F3", CultureInfo.InvariantCulture)} | {standing} | {obstacle} | `{row.NearestObstaclePath}` | {row.FacingDot.ToString("F3", CultureInfo.InvariantCulture)} |");
            }

            return new VillageArtValidationResult(scenePath, report.ToString(), errors.ToArray(), metrics);
        }

        private static VisualMeasurement MeasureArtObject(Transform target, string kind)
        {
            var visual = target.Find("Visual");
            var visualTransform = visual == null ? target : visual;
            var renderers = visualTransform.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled).ToArray();
            var hasVisualBounds = TryEncapsulate(renderers.Select(renderer => renderer.bounds), out var visualBounds);

            var collision = target.Find("Collision");
            var collisionTransform = collision == null ? target : collision;
            var colliders = collisionTransform.GetComponentsInChildren<Collider>(true).Where(collider => collider.enabled).ToArray();
            var hasColliderBounds = TryEncapsulate(colliders.Select(collider => collider.bounds), out var colliderBounds);

            return new VisualMeasurement
            {
                Kind = kind,
                Path = GetPath(target),
                HasVisualBounds = hasVisualBounds,
                VisualBounds = visualBounds,
                HasColliderBounds = hasColliderBounds,
                ColliderBounds = colliderBounds
            };
        }

        private static string FormatBounds(bool measured, Bounds bounds)
        {
            return measured
                ? $"center={bounds.center.ToString("F2")}; size={bounds.size.ToString("F2")}"
                : "not measured";
        }

        private static bool TryGetSingleEnabledBoxCollider(
            Transform root,
            string path,
            ICollection<string> errors,
            out Bounds bounds)
        {
            bounds = default;
            var target = VillageArtVillageBuilder.FindTransform(root, path);
            if (target == null)
            {
                errors.Add($"Required Collider target is missing: {path}");
                return false;
            }

            var boxes = target.GetComponentsInChildren<BoxCollider>(true)
                .Where(collider => collider.enabled)
                .ToArray();
            if (boxes.Length != 1)
            {
                errors.Add($"Expected exactly one enabled BoxCollider: {path}; actual={boxes.Length}");
                return false;
            }

            if (boxes[0].isTrigger)
            {
                errors.Add($"Required surface BoxCollider must not be a trigger: {path}");
                return false;
            }

            var unsupported = target.GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.enabled && !collider.isTrigger && !(collider is BoxCollider))
                .ToArray();
            if (unsupported.Length > 0)
            {
                errors.Add($"Required surface uses an unsupported Collider type: {path}; type={unsupported[0].GetType().Name}");
            }

            bounds = boxes[0].bounds;
            return true;
        }

        private static Collider[] GetEnabledColliders(Transform root, string path)
        {
            var target = VillageArtVillageBuilder.FindTransform(root, path);
            return target == null
                ? Array.Empty<Collider>()
                : target.GetComponentsInChildren<Collider>(true)
                    .Where(collider => collider.enabled && !collider.isTrigger)
                    .ToArray();
        }

        private static void AddRequiredColliders(
            Transform root,
            string path,
            ICollection<string> errors,
            ICollection<(string Path, Collider Collider)> destination)
        {
            var colliders = GetEnabledColliders(root, path);
            if (colliders.Length == 0)
            {
                errors.Add($"Required blocking Collider is missing: {path}");
                return;
            }

            foreach (var collider in colliders)
            {
                destination.Add((path, collider));
            }
        }

        private static void ValidateMinimumPlanarClearance(
            string firstPath,
            Collider first,
            string secondPath,
            Collider second,
            ICollection<string> errors)
        {
            var clearance = VillageArtPlanarGeometry.Clearance(first, second);
            if (clearance + MeasurementTolerance < RequiredObstacleClearance)
            {
                errors.Add($"Static Collider clearance is below 2 m: {firstPath} <-> {secondPath}; clearance={clearance:F3}");
            }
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

        private static bool PlanarIntersects(Bounds first, Bounds second)
        {
            return first.min.x <= second.max.x + MeasurementTolerance &&
                   first.max.x + MeasurementTolerance >= second.min.x &&
                   first.min.z <= second.max.z + MeasurementTolerance &&
                   first.max.z + MeasurementTolerance >= second.min.z;
        }

        private static float PlanarClearance(Bounds first, Bounds second)
        {
            var x = Mathf.Max(0f, Mathf.Max(second.min.x - first.max.x, first.min.x - second.max.x));
            var z = Mathf.Max(0f, Mathf.Max(second.min.z - first.max.z, first.min.z - second.max.z));
            return Mathf.Sqrt(x * x + z * z);
        }

        private static float HorizontalClearance(Vector3 point, Collider collider)
        {
            var bounds = collider.bounds;
            var x = Mathf.Max(0f, Mathf.Max(bounds.min.x - point.x, point.x - bounds.max.x));
            var z = Mathf.Max(0f, Mathf.Max(bounds.min.z - point.z, point.z - bounds.max.z));
            return Mathf.Sqrt(x * x + z * z);
        }

        private static float FacingDot(Transform anchor, Collider owningCollider)
        {
            var direction = VillageArtPlanarGeometry.PlanarCenter(owningCollider) - anchor.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= MeasurementTolerance * MeasurementTolerance)
            {
                return 0f;
            }

            var forward = anchor.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude <= MeasurementTolerance * MeasurementTolerance)
            {
                return 0f;
            }

            return Vector3.Dot(forward.normalized, direction.normalized);
        }

        private static string GetPath(Transform transform)
        {
            if (transform == null)
            {
                return "<null>";
            }

            var segments = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                segments.Push(current.name);
            }

            return string.Join("/", segments.ToArray());
        }

        private static bool TryEncapsulate(IEnumerable<Bounds> source, out Bounds bounds)
        {
            bounds = default;
            var hasBounds = false;
            foreach (var item in source)
            {
                if (!hasBounds)
                {
                    bounds = item;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(item);
                }
            }

            return hasBounds;
        }

        private static void ValidateMaterialTextures(
            Material material,
            string materialPath,
            ISet<Texture> textures,
            ICollection<string> errors)
        {
            foreach (var propertyName in material.GetTexturePropertyNames())
            {
                var texture = material.GetTexture(propertyName);
                if (texture == null)
                {
                    continue;
                }

                var texturePath = AssetDatabase.GetAssetPath(texture);
                if (!AssetDatabase.Contains(texture) || string.IsNullOrWhiteSpace(texturePath))
                {
                    errors.Add($"Material references a missing or non-persistent texture: {materialPath}[{propertyName}]");
                    continue;
                }

                textures.Add(texture);
            }
        }

        private static void ValidateAlphaClipping(Material material, string materialPath, ICollection<string> errors)
        {
            if (!material.HasProperty("_AlphaClip") || Mathf.Abs(material.GetFloat("_AlphaClip") - 1f) > MeasurementTolerance)
            {
                errors.Add($"Alpha-clipped material must enable _AlphaClip: {materialPath}");
            }

            if (!material.HasProperty("_Cutoff") || material.GetFloat("_Cutoff") <= 0f || material.GetFloat("_Cutoff") >= 1f)
            {
                errors.Add($"Alpha-clipped material must use a cutoff strictly between 0 and 1: {materialPath}");
            }

            if (!material.HasProperty("_Cull") || Mathf.Abs(material.GetFloat("_Cull")) > MeasurementTolerance)
            {
                errors.Add($"Alpha-clipped foliage material must render both faces with _Cull=0: {materialPath}");
            }
        }

        private static bool ContainsPlanarPoint(Bounds bounds, Vector3 point)
        {
            return point.x >= bounds.min.x - MeasurementTolerance &&
                   point.x <= bounds.max.x + MeasurementTolerance &&
                   point.z >= bounds.min.z - MeasurementTolerance &&
                   point.z <= bounds.max.z + MeasurementTolerance;
        }

        private static bool Approximately(Vector3 first, Vector3 second)
        {
            return Vector3.Distance(first, second) <= MeasurementTolerance;
        }

        private static bool ApproximatelyEuler(Vector3 first, Vector3 second)
        {
            return Mathf.Abs(Mathf.DeltaAngle(first.x, second.x)) <= MeasurementTolerance &&
                   Mathf.Abs(Mathf.DeltaAngle(first.y, second.y)) <= MeasurementTolerance &&
                   Mathf.Abs(Mathf.DeltaAngle(first.z, second.z)) <= MeasurementTolerance;
        }

        private static bool ColorApproximately(Color first, Color second)
        {
            return Mathf.Abs(first.r - second.r) <= MeasurementTolerance &&
                   Mathf.Abs(first.g - second.g) <= MeasurementTolerance &&
                   Mathf.Abs(first.b - second.b) <= MeasurementTolerance &&
                   Mathf.Abs(first.a - second.a) <= MeasurementTolerance;
        }
    }
}
