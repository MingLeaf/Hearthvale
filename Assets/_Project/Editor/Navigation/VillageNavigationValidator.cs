using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Hearthvale.Agents;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Editor.Navigation
{
    public static class VillageNavigationValidator
    {
        private const int QueryBufferSize = 96;

        [MenuItem("Tools/Hearthvale/Phase 2/Validate Local NavMesh and 19 Anchors")]
        public static void ValidateFromCommandLine()
        {
            if (!TryValidate(out var errors, out var summary))
            {
                foreach (var error in errors)
                {
                    Debug.LogError("[VillageNavigationValidator] " + error);
                }

                throw new InvalidOperationException(summary);
            }

            Debug.Log("[VillageNavigationValidator] " + summary);
        }

        public static bool TryValidate(out IReadOnlyList<string> errors, out string summary)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (!active.IsValid() || !string.Equals(active.path, VillageNavMeshBaker.VillageScenePath, StringComparison.Ordinal))
            {
                EditorSceneManager.OpenScene(VillageNavMeshBaker.VillageScenePath, OpenSceneMode.Single);
            }

            return TryValidateLoadedVillage(out errors, out summary);
        }

        public static bool TryValidateLoadedVillage(out IReadOnlyList<string> errors, out string summary)
        {
            var failures = new List<string>();
            var report = new StringBuilder();
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            if (!scene.IsValid() || roots.Length != 1 || !string.Equals(roots[0].name, "Village", StringComparison.Ordinal))
            {
                failures.Add("Active scene must be the single formal Village scene with one Village root.");
                errors = failures;
                summary = "NavMesh validation failed before scene queries.";
                return false;
            }

            var root = roots[0].transform;
            try
            {
                ValidateSceneStructure(root, failures);
                ValidateProjectAgentSettings(failures);
                var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(VillageNpcInstaller.NavigationConfigPath);
                if (config == null)
                {
                    failures.Add("NpcNavigationConfig is missing.");
                }
                else if (!config.TryValidate(out var configError))
                {
                    failures.Add("NpcNavigationConfig is invalid: " + configError);
                    config = null;
                }

                var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(VillageNavMeshBaker.GeneratedAssetPath);
                if (data == null)
                {
                    failures.Add("Local NavMeshData is missing: " + VillageNavMeshBaker.GeneratedAssetPath);
                    errors = failures;
                    summary = "NavMesh validation failed because local data is missing.";
                    return false;
                }

                var instance = NavMesh.AddNavMeshData(data);
                try
                {
                    var triangulation = NavMesh.CalculateTriangulation();
                    if (triangulation.vertices == null || triangulation.vertices.Length == 0 ||
                        triangulation.indices == null || triangulation.indices.Length == 0)
                    {
                        failures.Add("Loaded local NavMeshData contains no vertices or triangles.");
                    }
                    else
                    {

                        ValidateAnchorsAndReachability(root, config, triangulation, failures, report);
                        ValidateBridges(root, config, failures, report);
                        ValidateForbiddenAreas(root, triangulation.vertices, failures);
                        ValidateAuthorCollidersStayDisabled(root, failures);
                    }
                }
                finally
                {
                    if (instance.valid)
                    {
                        instance.Remove();
                    }
                }
            }
            finally
            {
                report.Insert(0, $"Village Navigation Validator: errors={failures.Count}; anchors={VillageNpcInstaller.AnchorSpecs.Length}; bridges=2{Environment.NewLine}");
                summary = report.ToString();
            }

            errors = failures;
            return failures.Count == 0;
        }

        public static bool TryValidateForbiddenNavMeshAreas(Transform root, Vector3[] navVertices,
            out IReadOnlyList<string> errors)
        {
            var failures = new List<string>();
            if (root == null)
            {
                failures.Add("Village root is missing while validating forbidden NavMesh areas.");
            }
            else if (navVertices == null)
            {
                failures.Add("NavMesh vertex field is missing while validating forbidden areas.");
            }
            else
            {
                ValidateForbiddenAreas(root, navVertices, failures);
            }

            errors = failures;
            return failures.Count == 0;
        }

        public static bool TryValidateBridgeRoutes(Transform root, NpcNavigationConfig config,
            out IReadOnlyList<string> errors)
        {
            var failures = new List<string>();
            var report = new StringBuilder();
            if (root == null)
            {
                failures.Add("Village root is missing while validating bridge routes.");
            }
            else if (config == null)
            {
                failures.Add("NpcNavigationConfig is missing while validating bridge routes.");
            }
            else
            {
                ValidateBridges(root, config, failures, report);
            }

            errors = failures;
            return failures.Count == 0;
        }

        private static void ValidateSceneStructure(Transform root, List<string> failures)
        {
            var navigation = FindTransform(root, VillageNpcInstaller.NavigationRootPath);
            var surface = navigation?.GetComponent<NavMeshSurface>();
            var loader = navigation?.GetComponent<VillageNavMeshLoader>();
            var registry = navigation?.GetComponent<LocationRegistryScene>();
            if (surface == null || loader == null || registry == null)
            {
                failures.Add("Village/Navigation must contain NavMeshSurface, VillageNavMeshLoader, and LocationRegistryScene.");
            }

            if (surface != null)
            {
                if (surface.agentTypeID != NpcSimulationPolicy.AgentTypeId)
                {
                    failures.Add($"NavMeshSurface agentTypeID must be {NpcSimulationPolicy.AgentTypeId}, actual={surface.agentTypeID}.");
                }

                if (surface.navMeshData != null)
                {
                    failures.Add("Formal Village scene must keep NavMeshSurface.navMeshData null; local ignored data must be loaded at runtime.");
                }

                if (surface.useGeometry != NavMeshCollectGeometry.PhysicsColliders)
                {
                    failures.Add("NavMeshSurface must use PhysicsColliders geometry.");
                }
            }

            if (FindTransforms<NavMeshSurface>(root).Length != 1)
            {
                failures.Add($"Village must contain exactly one NavMeshSurface; actual={FindTransforms<NavMeshSurface>(root).Length}.");
            }

            if (FindTransforms<VillageNavMeshLoader>(root).Length != 1)
            {
                failures.Add($"Village must contain exactly one VillageNavMeshLoader; actual={FindTransforms<VillageNavMeshLoader>(root).Length}.");
            }

            if (FindTransforms<LocationRegistryScene>(root).Length != 1)
            {
                failures.Add($"Village must contain exactly one LocationRegistryScene; actual={FindTransforms<LocationRegistryScene>(root).Length}.");
            }

            if (FindTransforms<NpcSimulationCoordinator>(root).Length != 1)
            {
                failures.Add($"Village must contain exactly one NpcSimulationCoordinator; actual={FindTransforms<NpcSimulationCoordinator>(root).Length}.");
            }

            if (FindTransforms<NpcRuntimeAgent>(root).Length != 1)
            {
                failures.Add($"Formal Village must contain exactly one NpcRuntimeAgent; actual={FindTransforms<NpcRuntimeAgent>(root).Length}.");
            }

            if (FindTransforms<NavMeshLink>(root).Length != 0 || FindTransforms<NavMeshModifier>(root).Length != 0 ||
                FindTransforms<NavMeshModifierVolume>(root).Length != 0)
            {
                failures.Add("Formal Village must not contain NavMeshLink, NavMeshModifier, or NavMeshModifierVolume runtime components.");
            }

            if (registry != null)
            {
                ValidateSerializedRegistry(registry, root, failures);
            }
        }

        private static void ValidateSerializedRegistry(LocationRegistryScene registry, Transform root, List<string> failures)
        {
            var serialized = new SerializedObject(registry);
            var locations = serialized.FindProperty("locations");
            var anchors = serialized.FindProperty("anchors");
            if (locations == null || anchors == null || anchors.arraySize != VillageNpcInstaller.AnchorSpecs.Length ||
                locations.arraySize != VillageNpcInstaller.LocationSpecs.Length)
            {
                failures.Add("LocationRegistryScene must serialize the approved location/anchor inventory.");
                return;
            }

            for (var index = 0; index < VillageNpcInstaller.AnchorSpecs.Length; index++)
            {
                var expected = VillageNpcInstaller.AnchorSpecs[index];
                var actual = anchors.GetArrayElementAtIndex(index);
                var id = actual.FindPropertyRelative("anchorId").stringValue;
                var locationId = actual.FindPropertyRelative("locationId").stringValue;
                var kind = (AnchorKind)actual.FindPropertyRelative("kind").enumValueIndex;
                var transform = actual.FindPropertyRelative("anchor").objectReferenceValue as Transform;
                var expectedTransform = FindTransform(root, expected.Path);
                if (!string.Equals(id, expected.Id, StringComparison.Ordinal) ||
                    !string.Equals(locationId, expected.LocationId, StringComparison.Ordinal) ||
                    kind != expected.Kind || transform == null || transform != expectedTransform)
                {
                    failures.Add($"Registry anchor[{index}] mismatch: expected {expected.Path} -> {expected.Id}/{expected.LocationId}/{expected.Kind}.");
                }
            }
        }

        private static void ValidateProjectAgentSettings(List<string> failures)
        {
            var settings = NavMesh.GetSettingsByID(NpcSimulationPolicy.AgentTypeId);
            if (settings.agentTypeID != NpcSimulationPolicy.AgentTypeId ||
                Math.Abs(settings.agentRadius - VillageNavMeshBaker.AgentRadius) > 0.0001f ||
                Math.Abs(settings.agentHeight - VillageNavMeshBaker.AgentHeight) > 0.0001f ||
                Math.Abs(settings.agentSlope - VillageNavMeshBaker.AgentSlope) > 0.0001f ||
                Math.Abs(settings.agentClimb - VillageNavMeshBaker.AgentClimb) > 0.0001f ||
                Math.Abs(settings.minRegionArea - VillageNavMeshBaker.MinRegionArea) > 0.0001f ||
                !settings.overrideVoxelSize ||
                Math.Abs(settings.voxelSize - VillageNavMeshBaker.VoxelSize) > 0.0001f ||
                !settings.overrideTileSize ||
                settings.tileSize != VillageNavMeshBaker.TileSize)
            {
                failures.Add("Project Agent 0 settings do not match approved recipe: " +
                            $"agentRadius={settings.agentRadius}, agentHeight={settings.agentHeight}, " +
                            $"agentSlope={settings.agentSlope}, agentClimb={settings.agentClimb}, " +
                            $"minRegionArea={settings.minRegionArea}, overrideVoxelSize={settings.overrideVoxelSize}, " +
                            $"voxelSize={settings.voxelSize}, overrideTileSize={settings.overrideTileSize}, tileSize={settings.tileSize}.");
            }
        }

        private static void ValidateAnchorsAndReachability(Transform root, NpcNavigationConfig config,
            NavMeshTriangulation triangulation, List<string> failures, StringBuilder report)
        {
            if (config == null)
            {
                return;
            }

            var spaceValidator = new NpcNavigationSpaceValidator();
            var originTransform = FindTransform(root, VillageNpcInstaller.FarmFieldWorkPath);
            if (originTransform == null || !spaceValidator.TryEvaluateStanding(originTransform.position, config, out var originCheck))
            {
                failures.Add("Initial anchor FarmFieldWork cannot yield a valid NavMesh-facing origin.");
                return;
            }

            report.AppendLine("anchor_id\tlocation_id\tkind\tposition\tyaw\tnav_horizontal_delta\tnav_vertical_delta\tsupport_height\tpath_status");
            var path = new NavMeshPath();
            foreach (var spec in VillageNpcInstaller.AnchorSpecs)
            {
                var anchor = FindTransform(root, spec.Path);
                if (anchor == null)
                {
                    failures.Add("Missing approved anchor: " + spec.Path);
                    continue;
                }

                var components = anchor.GetComponents<Component>();
                if (components.Length != 1 || components[0] is not Transform)
                {
                    failures.Add($"Anchor must contain only Transform: {spec.Path}");
                }

                var anchorPosition = anchor.position;
                if (!spaceValidator.TryEvaluateStanding(anchorPosition, config, out var standing))
                {
                    failures.Add($"Anchor {spec.Id} failed local standing check: {standing.Failure}.");
                    report.AppendLine(FormatAnchorRow(spec, anchor, standing, "INVALID:" + standing.Failure));
                    continue;
                }

                ValidateStaticClearance(anchorPosition, standing, spec.Path, failures);
                var complete = NavMesh.CalculatePath(originCheck.NavMeshPosition, standing.NavMeshPosition,
                    NpcSimulationPolicy.WalkableAreaMask, path) && path.status == NavMeshPathStatus.PathComplete;
                if (!complete)
                {
                    failures.Add($"Anchor {spec.Id} has no Complete path from initial FarmFieldWork anchor (status={path.status}).");
                }

                report.AppendLine(FormatAnchorRow(spec, anchor, standing, complete ? "COMPLETE" : "FAILED:" + path.status));
            }
        }

        private static string FormatAnchorRow(VillageNpcInstaller.AnchorSpec spec, Transform anchor,
            StandingCheckResult standing, string pathStatus)
        {
            var position = anchor.position;
            return $"{spec.Id}\t{spec.LocationId}\t{spec.Kind}\t" +
                   $"({position.x:F3},{position.y:F3},{position.z:F3})\t{anchor.eulerAngles.y:F3}\t" +
                   $"{standing.HorizontalDeviation:F3}\t{standing.VerticalDeviation:F3}\t" +
                   $"{standing.SupportPosition.y:F3}\t{pathStatus}";
        }

        private static void ValidateStaticClearance(Vector3 position, StandingCheckResult standing,
            string path, List<string> failures)
        {
            var capsuleBuffer = new Collider[QueryBufferSize];
            var sphereBuffer = new Collider[QueryBufferSize];
            var standingCount = Physics.OverlapCapsuleNonAlloc(position + Vector3.up * 0.25f,
                position + Vector3.up * 1.65f, 0.5f, capsuleBuffer, ~0, QueryTriggerInteraction.Ignore);
            if (standingCount >= capsuleBuffer.Length)
            {
                failures.Add($"Standing clearance query saturated for {path}.");
            }
            else
            {
                for (var index = 0; index < standingCount; index++)
                {
                    var collider = capsuleBuffer[index];
                    if (!IsObstacleBlocker(collider, standing))
                    {
                        continue;
                    }

                    failures.Add($"Anchor {path} lacks 1 m standing clearance; blocked by {NpcNavigationSpaceValidator.GetPath(collider.transform)}.");
                    break;
                }
            }

            var obstacleCount = Physics.OverlapSphereNonAlloc(position + Vector3.up, 2f,
                sphereBuffer, ~0, QueryTriggerInteraction.Ignore);
            if (obstacleCount >= sphereBuffer.Length)
            {
                failures.Add($"Obstacle clearance query saturated for {path}.");
                return;
            }

            for (var index = 0; index < obstacleCount; index++)
            {
                var collider = sphereBuffer[index];
                if (!IsObstacleBlocker(collider, standing))
                {
                    continue;
                }

                failures.Add($"Anchor {path} lacks 2 m obstacle clearance; blocked by {NpcNavigationSpaceValidator.GetPath(collider.transform)}.");
                break;
            }
        }

        private static bool IsObstacleBlocker(Collider collider, StandingCheckResult standing)
        {
            if (collider == null || collider.isTrigger || NpcNavigationSpaceValidator.IsAllowedSupportCollider(collider))
            {
                return false;
            }

            var path = GetPath(collider.transform);
            return !path.StartsWith("Village/AuthorLayout/", StringComparison.Ordinal) &&
                   !(path == "Village/Player" || path.StartsWith("Village/Player/", StringComparison.Ordinal)) &&
                   !(path == "Village/Npcs" || path.StartsWith("Village/Npcs/", StringComparison.Ordinal));
        }

        private static void ValidateBridges(Transform root, NpcNavigationConfig config,
            List<string> failures, StringBuilder report)
        {
            var bridgeRoot = FindTransform(root, "Village/Environment/Collision/Bridges");
            if (bridgeRoot == null)
            {
                failures.Add("Bridges collision root is missing.");
                return;
            }

            foreach (var bridgeName in new[] { "bridge", "bridge2" })
            {
                var bridgeCollider = bridgeRoot.Find(bridgeName)?.GetComponent<Collider>();
                if (bridgeCollider == null || !bridgeCollider.enabled || bridgeCollider.isTrigger)
                {
                    failures.Add($"Bridge collider '{bridgeName}' is missing or not an enabled non-trigger collider.");
                    continue;
                }

                var spaceValidator = new NpcNavigationSpaceValidator();
                if (!TryFindBridgeEndpoints(bridgeCollider.bounds, config, spaceValidator, out var west, out var east))
                {
                    failures.Add($"Bridge '{bridgeName}' could not produce valid west/east adjacent outdoor endpoints.");
                    continue;
                }

                var path = new NavMeshPath();
                var westToEastComplete = NavMesh.CalculatePath(west, east, NpcSimulationPolicy.WalkableAreaMask, path) &&
                                         path.status == NavMeshPathStatus.PathComplete;
                var westToEastCrosses = westToEastComplete && PathCrossesBounds(path, bridgeCollider.bounds);
                report.AppendLine($"bridge\t{bridgeName}\tW->E\tstatus={path.status}\tcrossesOwnBridge={westToEastCrosses}\tendpoints={FormatVector(west)}->{FormatVector(east)}");

                var reversePath = new NavMeshPath();
                var eastToWestComplete = NavMesh.CalculatePath(east, west, NpcSimulationPolicy.WalkableAreaMask, reversePath) &&
                                         reversePath.status == NavMeshPathStatus.PathComplete;
                var eastToWestCrosses = eastToWestComplete && PathCrossesBounds(reversePath, bridgeCollider.bounds);
                report.AppendLine($"bridge\t{bridgeName}\tE->W\tstatus={reversePath.status}\tcrossesOwnBridge={eastToWestCrosses}\tendpoints={FormatVector(east)}->{FormatVector(west)}");

                if (!westToEastComplete || !westToEastCrosses)
                {
                    failures.Add($"Bridge '{bridgeName}' west->east must be Complete and cross its own bridge corridor.");
                }

                if (!eastToWestComplete || !eastToWestCrosses)
                {
                    failures.Add($"Bridge '{bridgeName}' east->west must be Complete and cross its own bridge corridor.");
                }
            }
        }

        private static bool TryFindBridgeEndpoints(Bounds bridgeBounds, NpcNavigationConfig config,
            NpcNavigationSpaceValidator validator, out Vector3 west, out Vector3 east)
        {
            west = default;
            east = default;
            foreach (var xOffset in new[] { 2f, 3f, 4f })
            {
                foreach (var zOffset in new[] { 0f, -1f, 1f, -2f, 2f })
                {
                    var westProbe = new Vector3(bridgeBounds.min.x - xOffset, bridgeBounds.center.y,
                        bridgeBounds.center.z + zOffset);
                    var eastProbe = new Vector3(bridgeBounds.max.x + xOffset, bridgeBounds.center.y,
                        bridgeBounds.center.z + zOffset);
                    if (TrySampleBridgeSide(westProbe, bridgeBounds, true, config, validator, out west) &&
                        TrySampleBridgeSide(eastProbe, bridgeBounds, false, config, validator, out east))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TrySampleBridgeSide(Vector3 probe, Bounds bridgeBounds, bool westSide,
            NpcNavigationConfig config, NpcNavigationSpaceValidator validator, out Vector3 navPoint)
        {
            navPoint = default;
            if (!NavMesh.SamplePosition(probe, out var hit, 4f, NpcSimulationPolicy.WalkableAreaMask))
            {
                return false;
            }

            if (westSide ? hit.position.x > bridgeBounds.min.x - 0.25f : hit.position.x < bridgeBounds.max.x + 0.25f)
            {
                return false;
            }

            if (!validator.TryEvaluateStanding(hit.position, config, out var standing))
            {
                return false;
            }

            navPoint = standing.NavMeshPosition;
            return true;
        }

        private static bool PathCrossesBounds(NavMeshPath path, Bounds bridgeBounds)
        {
            var corners = path.corners;
            if (corners == null || corners.Length < 2)
            {
                return false;
            }

            for (var index = 1; index < corners.Length; index++)
            {
                var from = corners[index - 1];
                var to = corners[index];
                var horizontal = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));
                var samples = Mathf.Max(2, Mathf.CeilToInt(horizontal / 0.25f));
                for (var sample = 0; sample <= samples; sample++)
                {
                    var point = Vector3.Lerp(from, to, sample / (float)samples);
                    if (point.x >= bridgeBounds.min.x - 0.1f && point.x <= bridgeBounds.max.x + 0.1f &&
                        point.z >= bridgeBounds.min.z - 0.1f && point.z <= bridgeBounds.max.z + 0.1f &&
                        point.y >= bridgeBounds.min.y - 2f && point.y <= bridgeBounds.max.y + 2f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void ValidateForbiddenAreas(Transform root, Vector3[] navVertices,
            List<string> failures)
        {
            foreach (var collider in GetBuildingColliders(root))
            {
                if (!TryGetLocalBounds(collider, out var localBounds))
                {
                    continue;
                }

                var count = CountNavVerticesInLocalBounds(collider.transform, navVertices, localBounds, 0.02f);
                if (count > 0)
                {
                    failures.Add($"NavMesh field contains {count} vertex/vertices inside forbidden building/roof bounds of {NpcNavigationSpaceValidator.GetPath(collider.transform)}.");
                }
            }

            foreach (var path in new[]
                     {
                         "Village/Environment/Collision/Water/water",
                         "Village/Environment/Collision/LargeObstacles/water-bed"
                     })
            {
                var collider = FindTransform(root, path)?.GetComponent<Collider>();
                if (collider == null)
                {
                    failures.Add("Water/blocker collider is missing: " + path);
                    continue;
                }

                var count = CountNavVerticesInBounds(navVertices, collider.bounds, 0f, 0.3f);
                if (count > 0)
                {
                    failures.Add($"NavMesh field contains {count} vertex/vertices inside forbidden water/bed bounds: {path}.");
                }
            }

            var boundaryRoot = FindTransform(root, "Village/Environment/SafetyBoundary");
            if (boundaryRoot == null)
            {
                failures.Add("SafetyBoundary root is missing.");
            }
            else
            {
                var colliders = boundaryRoot.GetComponentsInChildren<Collider>(true);
                if (colliders.Length != 4)
                {
                    failures.Add($"SafetyBoundary must contain four colliders; actual={colliders.Length}.");
                }
                else
                {
                    var union = colliders[0].bounds;
                    foreach (var collider in colliders)
                    {
                        union.Encapsulate(collider.bounds);
                    }

                    var outside = navVertices.Count(vertex =>
                        vertex.x < union.min.x - 0.1f || vertex.x > union.max.x + 0.1f ||
                        vertex.z < union.min.z - 0.1f || vertex.z > union.max.z + 0.1f);
                    if (outside > 0)
                    {
                        failures.Add($"NavMesh field contains {outside} vertex/vertices outside the SafetyBoundary union.");
                    }
                }
            }
        }

        private static bool TryGetLocalBounds(Collider collider, out Bounds localBounds)
        {
            switch (collider)
            {
                case MeshCollider mesh when mesh.sharedMesh != null:
                    localBounds = mesh.sharedMesh.bounds;
                    return true;
                case BoxCollider box:
                    localBounds = new Bounds(box.center, box.size);
                    return true;
                default:
                    localBounds = default;
                    return false;
            }
        }

        private static int CountNavVerticesInLocalBounds(Transform colliderTransform, Vector3[] vertices,
            Bounds localBounds, float margin)
        {
            var count = 0;
            foreach (var vertex in vertices)
            {
                var local = colliderTransform.InverseTransformPoint(vertex);
                if (local.x >= localBounds.min.x + margin && local.x <= localBounds.max.x - margin &&
                    local.y >= localBounds.min.y + margin && local.y <= localBounds.max.y - margin &&
                    local.z >= localBounds.min.z + margin && local.z <= localBounds.max.z - margin)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountNavVerticesInBounds(Vector3[] vertices, Bounds bounds, float margin, float verticalPadding)
        {
            var count = 0;
            foreach (var vertex in vertices)
            {
                if (vertex.x >= bounds.min.x + margin && vertex.x <= bounds.max.x - margin &&
                    vertex.z >= bounds.min.z + margin && vertex.z <= bounds.max.z - margin &&
                    vertex.y >= bounds.min.y - verticalPadding && vertex.y <= bounds.max.y + verticalPadding)
                {
                    count++;
                }
            }

            return count;
        }

        private static IEnumerable<Collider> GetBuildingColliders(Transform root)
        {
            foreach (var area in new[] { "Market", "Farm", "Smithy", "Tavern", "Residences" })
            {
                var buildings = FindTransform(root, $"Village/Landmarks/{area}/Collision/Buildings");
                if (buildings == null)
                {
                    continue;
                }

                foreach (var collider in buildings.GetComponentsInChildren<Collider>(true)
                             .Where(c => c != null && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy))
                {
                    yield return collider;
                }
            }
        }

        private static void ValidateAuthorCollidersStayDisabled(Transform root, List<string> failures)
        {
            var authorVisual = FindTransform(root, "Village/AuthorLayout/Visual/FullScene");
            if (authorVisual == null)
            {
                failures.Add("AuthorLayout/Visual/FullScene is missing.");
                return;
            }

            var colliders = authorVisual.GetComponentsInChildren<Collider>(true);
            if (colliders.Length != 1173)
            {
                failures.Add($"Author FullScene Collider count must remain 1173; actual={colliders.Length}.");
            }

            foreach (var collider in colliders)
            {
                if (collider.enabled)
                {
                    failures.Add($"Author collider '{NpcNavigationSpaceValidator.GetPath(collider.transform)}' must remain disabled.");
                    break;
                }
            }
        }

        private static T[] FindTransforms<T>(Transform root) where T : Component
        {
            return root.GetComponentsInChildren<T>(true);
        }

        private static Transform FindTransform(Transform root, string path)
        {
            if (root == null)
            {
                return null;
            }

            var parts = path.Split('/');
            if (parts.Length == 0 || !string.Equals(root.name, parts[0], StringComparison.Ordinal))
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

        private static string GetPath(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }

        private static string FormatVector(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:F3},{1:F3},{2:F3})", value.x, value.y, value.z);
        }
    }
}


