using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Hearthvale.Agents;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Editor.Navigation
{
    public static class VillageNavMeshBaker
    {
        public const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string GeneratedRoot = "Assets/_Project/Navigation/Generated";
        public const string ResourceNavigationRoot = GeneratedRoot + "/Resources/Navigation";
        public const string GeneratedAssetPath = ResourceNavigationRoot + "/VillageNavMesh.asset";
        public const string ManifestPath = GeneratedRoot + "/NavigationBakeManifest.json";
        public const string SurfacePath = "Village/Navigation";

        public const float AgentRadius = 0.40f;
        public const float AgentHeight = 1.80f;
        public const float AgentSlope = 45f;
        public const float AgentClimb = 0.30f;
        public const float VoxelSize = 0.125f;
        public const int TileSize = 128;
        public const float MinRegionArea = 2f;
        public const bool BuildHeightMesh = true;

        private static readonly string[] WalkableRoots =
        {
            "Village/Environment/Collision/Ground",
            "Village/Environment/Collision/Paths",
            "Village/Environment/Collision/Bridges"
        };

        private static readonly string[] BlockerRoots =
        {
            "Village/Environment/Collision/Trees",
            "Village/Environment/Collision/LargeObstacles",
            "Village/Environment/Collision/Cliffs",
            "Village/Environment/Collision/Water",
            "Village/Environment/SafetyBoundary",
            "Village/Landmarks/Market/Collision",
            "Village/Landmarks/Farm/Collision",
            "Village/Landmarks/Smithy/Collision",
            "Village/Landmarks/Tavern/Collision",
            "Village/Landmarks/Residences/Collision"
        };

        [Serializable]
        private sealed class BakeManifest
        {
            public int schemaVersion = 1;
            public int agentTypeId;
            public int walkableAreaMask;
            public float agentRadius;
            public float agentHeight;
            public float agentSlope;
            public float agentClimb;
            public float voxelSize;
            public int tileSize;
            public float minRegionArea;
            public bool buildHeightMesh;
            public string sourceFingerprint;
            public string geometryFingerprint;
            public int sourceCount;
            public int walkableSourceCount;
            public int blockerSourceCount;
            public int modifierSourceCount;
            public int vertexCount;
            public int triangleCount;
        }

        [MenuItem("Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh")]
        public static void BakeFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Bake();
        }

        public static void BakeFromCommandLine()
        {
            Bake();
        }

        public static bool TryValidateLocalForBuild(out string error)
        {
            EnsureVillageSceneLoaded();
            var sceneRoot = FindSceneRoot();
            if (sceneRoot == null)
            {
                error = "Village root is missing while validating local NavMesh.";
                return false;
            }

            var asset = AssetDatabase.LoadAssetAtPath<NavMeshData>(GeneratedAssetPath);
            return TryValidateLocalForBuildData(sceneRoot, asset, ManifestPath, out error);
        }

        public static bool TryValidateLocalForBuildData(Transform sceneRoot, NavMeshData asset,
            string manifestPath, out string error)
        {
            if (sceneRoot == null)
            {
                error = "Village scene root is missing while validating local NavMesh. " + GetRecoveryCommand();
                return false;
            }

            if (asset == null)
            {
                error = $"Local NavMeshData is missing at {GeneratedAssetPath}. {GetRecoveryCommand()}";
                return false;
            }

            if (string.IsNullOrWhiteSpace(manifestPath) || !File.Exists(manifestPath))
            {
                error = $"Local NavMesh manifest is missing at {manifestPath}. {GetRecoveryCommand()}";
                return false;
            }

            BakeManifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<BakeManifest>(File.ReadAllText(manifestPath, Encoding.UTF8));
            }
            catch (Exception exception)
            {
                error = $"Local NavMesh manifest could not be parsed: {exception.Message}. {GetRecoveryCommand()}";
                return false;
            }

            if (manifest == null || manifest.schemaVersion != 1)
            {
                error = $"Local NavMesh manifest field 'schemaVersion' must be 1. {GetRecoveryCommand()}";
                return false;
            }

            if (!SettingsMatch(manifest, out var settingsError))
            {
                error = settingsError + " " + GetRecoveryCommand();
                return false;
            }

            var expectedSourceFingerprint = ComputeSourceFingerprint(sceneRoot);
            if (!string.Equals(manifest.sourceFingerprint, expectedSourceFingerprint, StringComparison.Ordinal))
            {
                error = $"Local NavMeshData is stale; manifest field 'sourceFingerprint' does not match the current scene sources. {GetRecoveryCommand()}";
                return false;
            }

            var actualGeometryFingerprint = CalculateGeometryFingerprint(asset, out var geometryError);
            if (string.IsNullOrEmpty(actualGeometryFingerprint))
            {
                error = $"Local NavMeshData is invalid; field 'geometryFingerprint' cannot be computed: {geometryError}. {GetRecoveryCommand()}";
                return false;
            }

            if (!string.Equals(manifest.geometryFingerprint, actualGeometryFingerprint, StringComparison.Ordinal))
            {
                error = $"Local NavMeshData geometry does not match manifest field 'geometryFingerprint'. {GetRecoveryCommand()}";
                return false;
            }

            error = null;
            return true;
        }

        private static void Bake()
        {
            EnsureVillageSceneLoaded();
            var sceneRoot = FindSceneRoot();
            if (sceneRoot == null)
            {
                throw new InvalidOperationException("Village root is missing.");
            }

            var sources = new List<NavMeshBuildSource>();
            var walkableCount = 0;
            var blockerCount = 0;
            var modifierCount = 0;
            var bounds = new Bounds();
            var hasBounds = false;

            foreach (var path in WalkableRoots)
            {
                var root = FindTransform(sceneRoot, path);
                if (root == null)
                {
                    throw new InvalidOperationException("Required walkable collision root is missing: " + path);
                }

                var collected = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(root, ~0, NavMeshCollectGeometry.PhysicsColliders,
                    NpcSimulationPolicy.WalkableAreaIndex, false, new List<NavMeshBuildMarkup>(), false, collected);
                if (collected.Count == 0)
                {
                    throw new InvalidOperationException("Walkable source root produced no NavMeshBuildSource: " + path);
                }

                foreach (var source in collected)
                {
                    sources.Add(source);
                    walkableCount++;
                    IncludeBounds(source, ref bounds, ref hasBounds);
                }
            }

            foreach (var path in BlockerRoots)
            {
                var root = FindTransform(sceneRoot, path);
                if (root == null)
                {
                    throw new InvalidOperationException("Required blocker collision root is missing: " + path);
                }

                var collected = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(root, ~0, NavMeshCollectGeometry.PhysicsColliders,
                    1, false, new List<NavMeshBuildMarkup>(), false, collected);
                if (collected.Count == 0)
                {
                    throw new InvalidOperationException("Blocker source root produced no NavMeshBuildSource: " + path);
                }

                foreach (var source in collected)
                {
                    sources.Add(source);
                    blockerCount++;
                    IncludeBounds(source, ref bounds, ref hasBounds);
                }
            }

            foreach (var collider in GetBuildingColliders(sceneRoot))
            {
                if (TryCreateModifierBox(collider, out var modifier))
                {
                    sources.Add(modifier);
                    modifierCount++;
                    IncludeBounds(modifier, ref bounds, ref hasBounds);
                }
            }

            foreach (var collider in GetWaterAndBedColliders(sceneRoot))
            {
                if (TryCreateModifierBox(collider, out var modifier))
                {
                    sources.Add(modifier);
                    modifierCount++;
                    IncludeBounds(modifier, ref bounds, ref hasBounds);
                }
            }

            if (!hasBounds || sources.Count == 0)
            {
                throw new InvalidOperationException("No NavMesh build sources were collected.");
            }

            var settings = CreateBuildSettings();
            var sourceFingerprint = ComputeSourceFingerprint(sceneRoot);
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null)
            {
                throw new InvalidOperationException("NavMeshBuilder.BuildNavMeshData returned null.");
            }

            var geometryFingerprint = CalculateGeometryFingerprint(data, out var geometryError, out var vertexCount, out var triangleCount);
            if (string.IsNullOrEmpty(geometryFingerprint))
            {
                UnityEngine.Object.DestroyImmediate(data);
                throw new InvalidOperationException("Built NavMeshData has no usable geometry: " + geometryError);
            }

            EnsureFolder(ResourceNavigationRoot);
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(GeneratedAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(GeneratedAssetPath);
            }

            AssetDatabase.CreateAsset(data, GeneratedAssetPath);
            AssetDatabase.SaveAssets();

            var manifest = new BakeManifest
            {
                schemaVersion = 1,
                agentTypeId = NpcSimulationPolicy.AgentTypeId,
                walkableAreaMask = NpcSimulationPolicy.WalkableAreaMask,
                agentRadius = AgentRadius,
                agentHeight = AgentHeight,
                agentSlope = AgentSlope,
                agentClimb = AgentClimb,
                voxelSize = VoxelSize,
                tileSize = TileSize,
                minRegionArea = MinRegionArea,
                buildHeightMesh = BuildHeightMesh,
                sourceFingerprint = sourceFingerprint,
                geometryFingerprint = geometryFingerprint,
                sourceCount = sources.Count,
                walkableSourceCount = walkableCount,
                blockerSourceCount = blockerCount,
                modifierSourceCount = modifierCount,
                vertexCount = vertexCount,
                triangleCount = triangleCount
            };
            File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true), new UTF8Encoding(false));
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log($"[VillageNavMeshBaker] Baked {GeneratedAssetPath}; sources={sources.Count}, " +
                      $"walkable={walkableCount}, blockers={blockerCount}, modifiers={modifierCount}, " +
                      $"vertices={vertexCount}, triangles={triangleCount}, geometry={geometryFingerprint}.");
        }

        private static NavMeshBuildSettings CreateBuildSettings()
        {
            var settings = NavMesh.GetSettingsByID(NpcSimulationPolicy.AgentTypeId);
            if (settings.agentTypeID < 0)
            {
                settings = NavMesh.CreateSettings();
            }

            settings.agentTypeID = NpcSimulationPolicy.AgentTypeId;
            settings.agentRadius = AgentRadius;
            settings.agentHeight = AgentHeight;
            settings.agentSlope = AgentSlope;
            settings.agentClimb = AgentClimb;
            settings.minRegionArea = MinRegionArea;
            settings.overrideVoxelSize = true;
            settings.voxelSize = VoxelSize;
            settings.overrideTileSize = true;
            settings.tileSize = TileSize;
            settings.buildHeightMesh = BuildHeightMesh;
            settings.ledgeDropHeight = 0;
            settings.maxJumpAcrossDistance = 0;
            settings.preserveTilesOutsideBounds = false;
            return settings;
        }

        private static string ComputeSourceFingerprint(Transform sceneRoot)
        {
            var builder = new StringBuilder();
            var meshFileHashes = new Dictionary<string, string>(StringComparer.Ordinal);
            AppendGroupFingerprint(builder, sceneRoot, WalkableRoots, NpcSimulationPolicy.WalkableAreaIndex, meshFileHashes);
            AppendGroupFingerprint(builder, sceneRoot, BlockerRoots, 1, meshFileHashes);

            foreach (var collider in GetBuildingColliders(sceneRoot).OrderBy(c => GetPath(c.transform), StringComparer.Ordinal))
            {
                if (TryCreateModifierBox(collider, out var modifier))
                {
                    builder.Append("MODIFIER|building|").Append(GetPath(collider.transform)).Append('|')
                        .Append(FormatVector(modifier.size)).Append('|')
                        .Append(FormatMatrix(modifier.transform)).Append('\n');
                }
            }

            foreach (var collider in GetWaterAndBedColliders(sceneRoot).OrderBy(c => GetPath(c.transform), StringComparer.Ordinal))
            {
                if (TryCreateModifierBox(collider, out var modifier))
                {
                    builder.Append("MODIFIER|water|").Append(GetPath(collider.transform)).Append('|')
                        .Append(FormatVector(modifier.size)).Append('|')
                        .Append(FormatMatrix(modifier.transform)).Append('\n');
                }
            }

            return Sha256Hex(builder.ToString());
        }

        private static void AppendGroupFingerprint(StringBuilder builder, Transform sceneRoot, string[] roots, int area, Dictionary<string, string> meshFileHashes)
        {
            foreach (var rootPath in roots)
            {
                var root = FindTransform(sceneRoot, rootPath);
                if (root == null)
                {
                    builder.Append("MISSING|").Append(rootPath).Append('\n');
                    continue;
                }

                builder.Append("ROOT|").Append(rootPath).Append("|area=").Append(area).Append('\n');
                foreach (var collider in root.GetComponentsInChildren<Collider>(true)
                             .Where(IsUsableCollider)
                             .OrderBy(c => GetPath(c.transform), StringComparer.Ordinal))
                {
                    AppendColliderFingerprint(builder, collider, meshFileHashes);
                }
            }
        }

        private static void AppendColliderFingerprint(StringBuilder builder, Collider collider, Dictionary<string, string> meshFileHashes)
        {
            builder.Append("COLLIDER|").Append(GetPath(collider.transform)).Append('|')
                .Append(collider.GetType().Name).Append('|')
                .Append(FormatMatrix(collider.transform.localToWorldMatrix)).Append('|')
                .Append(FormatVector(collider.bounds.size)).Append('|')
                .Append(FormatVector(collider.bounds.center));

            switch (collider)
            {
                case MeshCollider meshCollider when meshCollider.sharedMesh != null:
                    var mesh = meshCollider.sharedMesh;
                    var meshPath = AssetDatabase.GetAssetPath(mesh);
                    var fileHash = string.IsNullOrEmpty(meshPath)
                        ? "embedded"
                        : GetFileFingerprint(meshPath, meshFileHashes);
                    builder.Append("|mesh=").Append(meshPath).Append('|')
                        .Append(fileHash).Append('|')
                        .Append(mesh.vertexCount).Append('|')
                        .Append(FormatVector(mesh.bounds.center)).Append('|')
                        .Append(FormatVector(mesh.bounds.size));
                    break;
                case BoxCollider box:
                    builder.Append("|boxCenter=").Append(FormatVector(box.center))
                        .Append("|boxSize=").Append(FormatVector(box.size));
                    break;
                case CapsuleCollider capsule:
                    builder.Append("|capsule=").Append(capsule.radius.ToString("R", CultureInfo.InvariantCulture))
                        .Append(',').Append(capsule.height.ToString("R", CultureInfo.InvariantCulture))
                        .Append(',').Append(capsule.direction);
                    break;
            }

            builder.Append('\n');
        }

        private static string GetFileFingerprint(string assetPath, Dictionary<string, string> cache)
        {
            if (cache.TryGetValue(assetPath, out var cached))
            {
                return cached;
            }

            var fullPath = Path.GetFullPath(assetPath);
            if (!File.Exists(fullPath))
            {
                cache[assetPath] = "missing";
                return "missing";
            }

            using (var stream = File.OpenRead(fullPath))
            using (var sha = SHA256.Create())
            {
                var hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
                cache[assetPath] = hash;
                return hash;
            }
        }
        private static bool TryCreateModifierBox(Collider collider, out NavMeshBuildSource modifier)
        {
            modifier = default;
            if (collider == null || !collider.enabled || collider.isTrigger || !collider.gameObject.activeInHierarchy)
            {
                return false;
            }

            Vector3 localCenter;
            Vector3 localSize;
            switch (collider)
            {
                case BoxCollider box:
                    localCenter = box.center;
                    localSize = box.size;
                    break;
                case MeshCollider mesh when mesh.sharedMesh != null:
                    localCenter = mesh.sharedMesh.bounds.center;
                    localSize = mesh.sharedMesh.bounds.size;
                    break;
                case CapsuleCollider capsule:
                    localCenter = capsule.center;
                    var diameter = capsule.radius * 2f;
                    localSize = capsule.direction == 1
                        ? new Vector3(diameter, capsule.height, diameter)
                        : capsule.direction == 0
                            ? new Vector3(capsule.height, diameter, diameter)
                            : new Vector3(diameter, diameter, capsule.height);
                    break;
                default:
                    return false;
            }

            var scale = collider.transform.lossyScale;
            modifier = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                area = 1,
                size = new Vector3(
                    Mathf.Abs(localSize.x * scale.x),
                    Mathf.Abs(localSize.y * scale.y),
                    Mathf.Abs(localSize.z * scale.z)),
                transform = Matrix4x4.TRS(
                    collider.transform.TransformPoint(localCenter),
                    collider.transform.rotation,
                    Vector3.one)
            };
            return true;
        }

        private static IEnumerable<Collider> GetBuildingColliders(Transform sceneRoot)
        {
            foreach (var rootPath in BlockerRoots.Where(p => p.StartsWith("Village/Landmarks/", StringComparison.Ordinal)))
            {
                var root = FindTransform(sceneRoot, rootPath + "/Buildings");
                if (root == null)
                {
                    continue;
                }

                foreach (var collider in root.GetComponentsInChildren<Collider>(true).Where(IsUsableCollider))
                {
                    yield return collider;
                }
            }
        }

        private static IEnumerable<Collider> GetWaterAndBedColliders(Transform sceneRoot)
        {
            var water = FindTransform(sceneRoot, "Village/Environment/Collision/Water");
            if (water != null)
            {
                foreach (var collider in water.GetComponentsInChildren<Collider>(true).Where(IsUsableCollider))
                {
                    yield return collider;
                }
            }

            var bed = FindTransform(sceneRoot, "Village/Environment/Collision/LargeObstacles/water-bed");
            if (bed != null)
            {
                foreach (var collider in bed.GetComponentsInChildren<Collider>(true).Where(IsUsableCollider))
                {
                    yield return collider;
                }
            }
        }

        private static bool IsUsableCollider(Collider collider)
        {
            return collider != null && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy;
        }

        private static string CalculateGeometryFingerprint(NavMeshData data, out string error)
        {
            return CalculateGeometryFingerprint(data, out error, out _, out _);
        }

        private static string CalculateGeometryFingerprint(NavMeshData data, out string error, out int vertexCount, out int triangleCount)
        {
            vertexCount = 0;
            triangleCount = 0;
            NavMeshDataInstance instance = default;
            try
            {
                instance = NavMesh.AddNavMeshData(data);
                var triangulation = NavMesh.CalculateTriangulation();
                vertexCount = triangulation.vertices == null ? 0 : triangulation.vertices.Length;
                triangleCount = triangulation.indices == null ? 0 : triangulation.indices.Length / 3;
                if (vertexCount == 0 || triangleCount == 0)
                {
                    error = "no vertices or triangles";
                    return null;
                }

                if (triangulation.indices.Length % 3 != 0)
                {
                    error = "triangle index count is not divisible by three";
                    return null;
                }

                // NavMeshBuilder may return the same polygons in a different vertex/triangle order between runs.
                // Hash a canonical, order-independent representation so the manifest tracks geometry changes,
                // not native serialization or job completion order.
                var uniqueVertices = new SortedDictionary<string, int>(StringComparer.Ordinal);
                var vertexKeys = new string[triangulation.vertices.Length];
                for (var index = 0; index < triangulation.vertices.Length; index++)
                {
                    var key = CanonicalVertexKey(triangulation.vertices[index]);
                    vertexKeys[index] = key;
                    if (!uniqueVertices.ContainsKey(key))
                    {
                        uniqueVertices.Add(key, 0);
                    }
                }

                var orderedVertexKeys = uniqueVertices.Keys.ToArray();
                for (var index = 0; index < orderedVertexKeys.Length; index++)
                {
                    uniqueVertices[orderedVertexKeys[index]] = index;
                }

                var canonicalIndices = new int[triangulation.indices.Length];
                for (var index = 0; index < triangulation.indices.Length; index++)
                {
                    var sourceIndex = triangulation.indices[index];
                    if (sourceIndex < 0 || sourceIndex >= vertexKeys.Length)
                    {
                        error = $"triangle index {index} references missing vertex {sourceIndex}";
                        return null;
                    }

                    canonicalIndices[index] = uniqueVertices[vertexKeys[sourceIndex]];
                }

                var canonicalTriangles = new HashSet<string>(StringComparer.Ordinal);
                for (var index = 0; index < canonicalIndices.Length; index += 3)
                {
                    var a = canonicalIndices[index];
                    var b = canonicalIndices[index + 1];
                    var c = canonicalIndices[index + 2];
                    var candidates = new[]
                    {
                        a + "," + b + "," + c,
                        a + "," + c + "," + b,
                        b + "," + a + "," + c,
                        b + "," + c + "," + a,
                        c + "," + a + "," + b,
                        c + "," + b + "," + a
                    };
                    Array.Sort(candidates, StringComparer.Ordinal);
                    canonicalTriangles.Add(candidates[0]);
                }

                var orderedTriangles = canonicalTriangles.ToArray();
                Array.Sort(orderedTriangles, StringComparer.Ordinal);
                var builder = new StringBuilder(orderedVertexKeys.Length * 24 + orderedTriangles.Length * 12);
                builder.Append("VERTICES;");
                foreach (var key in orderedVertexKeys)
                {
                    builder.Append(key).Append(';');
                }

                builder.Append("TRIANGLES;");
                foreach (var triangle in orderedTriangles)
                {
                    builder.Append(triangle).Append(';');
                }

                error = null;
                return Sha256Hex(builder.ToString());
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return null;
            }
            finally
            {
                if (instance.valid)
                {
                    instance.Remove();
                }
            }
        }

        private static string CanonicalVertexKey(Vector3 vertex)
        {
            return CanonicalCoordinate(vertex.x) + "," + CanonicalCoordinate(vertex.y) + "," + CanonicalCoordinate(vertex.z);
        }

        private static string CanonicalCoordinate(float value)
        {
            var rounded = Math.Round((double)value, 5, MidpointRounding.AwayFromZero);
            var scaled = (long)Math.Round(rounded * 100000d, MidpointRounding.AwayFromZero);
            return scaled.ToString(CultureInfo.InvariantCulture);
        }

        private static bool SettingsMatch(BakeManifest manifest, out string error)
        {
            if (manifest.agentTypeId != NpcSimulationPolicy.AgentTypeId)
            {
                error = $"Local NavMesh manifest field 'agentTypeId' must be {NpcSimulationPolicy.AgentTypeId}, actual={manifest.agentTypeId}.";
                return false;
            }

            if (manifest.walkableAreaMask != NpcSimulationPolicy.WalkableAreaMask)
            {
                error = $"Local NavMesh manifest field 'walkableAreaMask' must be {NpcSimulationPolicy.WalkableAreaMask}, actual={manifest.walkableAreaMask}.";
                return false;
            }

            if (Math.Abs(manifest.agentRadius - AgentRadius) > 0.0001f)
            {
                error = $"Local NavMesh manifest field 'agentRadius' must be {AgentRadius}, actual={manifest.agentRadius}.";
                return false;
            }

            if (Math.Abs(manifest.agentHeight - AgentHeight) > 0.0001f)
            {
                error = $"Local NavMesh manifest field 'agentHeight' must be {AgentHeight}, actual={manifest.agentHeight}.";
                return false;
            }

            if (Math.Abs(manifest.agentSlope - AgentSlope) > 0.0001f)
            {
                error = $"Local NavMesh manifest field 'agentSlope' must be {AgentSlope}, actual={manifest.agentSlope}.";
                return false;
            }

            if (Math.Abs(manifest.agentClimb - AgentClimb) > 0.0001f)
            {
                error = $"Local NavMesh manifest field 'agentClimb' must be {AgentClimb}, actual={manifest.agentClimb}.";
                return false;
            }

            if (Math.Abs(manifest.voxelSize - VoxelSize) > 0.0001f)
            {
                error = $"Local NavMesh manifest field 'voxelSize' must be {VoxelSize}, actual={manifest.voxelSize}.";
                return false;
            }

            if (manifest.tileSize != TileSize)
            {
                error = $"Local NavMesh manifest field 'tileSize' must be {TileSize}, actual={manifest.tileSize}.";
                return false;
            }

            if (Math.Abs(manifest.minRegionArea - MinRegionArea) > 0.0001f)
            {
                error = $"Local NavMesh manifest field 'minRegionArea' must be {MinRegionArea}, actual={manifest.minRegionArea}.";
                return false;
            }

            if (manifest.buildHeightMesh != BuildHeightMesh)
            {
                error = $"Local NavMesh manifest field 'buildHeightMesh' must be {BuildHeightMesh}, actual={manifest.buildHeightMesh}.";
                return false;
            }

            error = null;
            return true;
        }

        private static void IncludeBounds(NavMeshBuildSource source, ref Bounds bounds, ref bool hasBounds)
        {
            if (!TryGetSourceBounds(source, out var sourceBounds))
            {
                return;
            }

            if (!hasBounds)
            {
                bounds = sourceBounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(sourceBounds);
            }
        }

        private static bool TryGetSourceBounds(NavMeshBuildSource source, out Bounds bounds)
        {
            switch (source.shape)
            {
                case NavMeshBuildSourceShape.ModifierBox:
                case NavMeshBuildSourceShape.Box:
                    var box = new Bounds(Vector3.zero, source.size);
                    bounds = TransformBounds(source.transform, box);
                    return true;
                case NavMeshBuildSourceShape.Capsule:
                    bounds = TransformBounds(source.transform, new Bounds(Vector3.zero, source.size));
                    return true;
                case NavMeshBuildSourceShape.Mesh:
                default:
                    if (source.sourceObject is Mesh mesh)
                    {
                        bounds = TransformBounds(source.transform, mesh.bounds);
                        return true;
                    }

                    bounds = default;
                    return false;
            }
        }

        private static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
        {
            var center = matrix.MultiplyPoint3x4(localBounds.center);
            var extents = localBounds.extents;
            var axisX = matrix.MultiplyVector(new Vector3(extents.x, 0, 0));
            var axisY = matrix.MultiplyVector(new Vector3(0, extents.y, 0));
            var axisZ = matrix.MultiplyVector(new Vector3(0, 0, extents.z));
            var worldExtents = new Vector3(
                Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
                Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
                Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z));
            return new Bounds(center, worldExtents * 2f);
        }

        private static void EnsureVillageSceneLoaded()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.IsValid() && string.Equals(active.path, VillageScenePath, StringComparison.Ordinal))
            {
                return;
            }

            EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
        }

        private static Transform FindSceneRoot()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || !string.Equals(roots[0].name, "Village", StringComparison.Ordinal))
            {
                return null;
            }

            return roots[0].transform;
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

        private static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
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

        private static string FormatMatrix(Matrix4x4 matrix)
        {
            var builder = new StringBuilder();
            for (var row = 0; row < 4; row++)
            {
                for (var column = 0; column < 4; column++)
                {
                    if (row != 0 || column != 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append(Round(matrix[row, column]));
                }
            }

            return builder.ToString();
        }

        private static string FormatVector(Vector3 vector)
        {
            return Round(vector.x) + "," + Round(vector.y) + "," + Round(vector.z);
        }

        private static string Round(float value)
        {
            return Math.Round(value, 5).ToString("R", CultureInfo.InvariantCulture);
        }

        private static string Sha256Hex(string text)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var builder = new StringBuilder(bytes.Length * 2);
                foreach (var value in bytes)
                {
                    builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }

        private static string GetRecoveryCommand()
        {
            return "Rebake with Editor menu 'Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh' or command: " +
                   "Unity.exe -batchmode -nographics -quit -projectPath <repo> -executeMethod Hearthvale.Editor.Navigation.VillageNavMeshBaker.BakeFromCommandLine";
        }
    }
}




