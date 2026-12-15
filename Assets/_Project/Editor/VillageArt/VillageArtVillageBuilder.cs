using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Hearthvale.Presentation;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageArt
{
    public sealed class VillageArtBuildResult
    {
        public string ScenePath { get; internal set; }
        public int ObjectsBefore { get; internal set; }
        public int ObjectsAfter { get; internal set; }
        public int PrefabsCreated { get; internal set; }
        public int PrefabsReused { get; internal set; }
        public int PrimitivesCreated { get; internal set; }
        public int PrimitivesReused { get; internal set; }
        public int LegacyObjectsRemoved { get; internal set; }
        public int RoadCollidersAdded { get; internal set; }
        public bool SafetyBoundaryRootCreated { get; internal set; }
        public int SafetyBoundarySegmentsCreated { get; internal set; }
        public int SafetyBoundarySegmentsReused { get; internal set; }
        public int SafetyBoundaryCollidersCreated { get; internal set; }
        public int MaterialsUpdated { get; internal set; }
        public int PrefabTransformsMigrated { get; internal set; }
        public bool LightingAndCameraUpdated { get; internal set; }
        public string SnapshotBefore { get; internal set; }
        public string SnapshotAfter { get; internal set; }
        public string[] ObjectPaths { get; internal set; }

        public bool AlreadyCurrent => PrefabsCreated == 0 && PrimitivesCreated == 0 &&
                                      LegacyObjectsRemoved == 0 && RoadCollidersAdded == 0 &&
                                      !SafetyBoundaryRootCreated && SafetyBoundarySegmentsCreated == 0 &&
                                      SafetyBoundarySegmentsReused == 4 && SafetyBoundaryCollidersCreated == 0 &&
                                      MaterialsUpdated == 0 && PrefabTransformsMigrated == 0 &&
                                      !LightingAndCameraUpdated;
    }

    public sealed class VillageArtSceneSnapshot
    {
        public int SceneObjectCount { get; private set; }
        public string[] ArtObjectPaths { get; private set; }
        public string Signature { get; private set; }

        public static VillageArtSceneSnapshot Capture(Scene scene)
        {
            var root = VillageArtVillageBuilder.FindVillageRoot(scene);
            if (root == null)
            {
                throw new InvalidOperationException("Cannot capture Village art snapshot: Village root is missing.");
            }

            var objectCount = root.GetComponentsInChildren<Transform>(true).Length;
            var paths = VillageArtVillageBuilder.EnumerateArtTransforms(root)
                .Select(transform => VillageArtVillageBuilder.GetTransformPath(transform))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            var builder = new StringBuilder();
            builder.Append("objects=").Append(objectCount).AppendLine();
            foreach (var path in paths)
            {
                var transform = VillageArtVillageBuilder.FindTransform(root, path);
                var prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
                var prefabPath = prefabSource == null ? string.Empty : AssetDatabase.GetAssetPath(prefabSource);
                builder.Append(path)
                    .Append('|').Append(Format(transform.localPosition))
                    .Append('|').Append(Format(transform.localEulerAngles))
                    .Append('|').Append(Format(transform.localScale))
                    .Append('|').Append(prefabPath)
                    .AppendLine();
            }

            foreach (var roadPath in VillageArtVillageBuilder.AllRoadPaths)
            {
                var road = VillageArtVillageBuilder.FindTransform(root, roadPath);
                builder.Append("road|").Append(roadPath);
                foreach (var collider in road == null ? Array.Empty<Collider>() : road.GetComponents<Collider>())
                {
                    if (collider is BoxCollider box)
                    {
                        builder.Append('|').Append(Format(box.center)).Append('|').Append(Format(box.size)).Append('|').Append(box.enabled);
                    }
                }
                builder.AppendLine();
            }

            foreach (var materialPath in VillageArtVillageBuilder.MaterialBindingPaths)
            {
                var renderer = VillageArtVillageBuilder.FindTransform(root, materialPath)?.GetComponent<Renderer>();
                builder.Append("material|").Append(materialPath);
                foreach (var material in renderer == null ? Array.Empty<Material>() : renderer.sharedMaterials)
                {
                    builder.Append('|').Append(material == null ? "<null>" : AssetDatabase.GetAssetPath(material));
                }
                builder.AppendLine();
            }

            AppendSafetyBoundarySnapshot(root, builder);

            var light = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/Directional Light")?.GetComponent<Light>();
            var nightFill = VillageArtVillageBuilder.FindTransform(root, "Village/Lighting/NightFill")?.GetComponent<Light>();
            builder.Append("light-structure|")
                .Append(light == null ? "<missing>" : $"{light.enabled}|{light.type}|{light.shadows}")
                .Append('|')
                .Append(nightFill == null ? "<missing>" : $"{nightFill.enabled}|{nightFill.type}|{nightFill.shadows}")
                .AppendLine();
            var previousActive = SceneManager.GetActiveScene();
            try
            {
                // RenderSettings are scene-specific but only exposed through the active scene.
                EditorSceneManager.SetActiveScene(scene);
                builder.Append("render-structure|").Append(RenderSettings.sun == light)
                    .Append('|').Append(RenderSettings.ambientMode)
                    .Append('|').Append(RenderSettings.fog).AppendLine();
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded && previousActive != scene)
                {
                    EditorSceneManager.SetActiveScene(previousActive);
                }
            }

            var camera = VillageArtVillageBuilder.FindTransform(root, "Village/Camera/VillageCamera")?.GetComponent<Camera>();
            builder.Append("camera|").Append(camera == null ? "<missing>" : Format(camera.transform.localPosition))
                .Append('|').Append(camera == null ? "<missing>" : Format(camera.transform.localEulerAngles))
                .Append('|').Append(camera == null ? "<missing>" : camera.fieldOfView.ToString("F4")).AppendLine();

            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString()));
                return new VillageArtSceneSnapshot
                {
                    SceneObjectCount = objectCount,
                    ArtObjectPaths = paths,
                    Signature = BitConverter.ToString(bytes).Replace("-", string.Empty)
                };
            }
        }

        private static void AppendSafetyBoundarySnapshot(Transform root, StringBuilder builder)
        {
            var paths = new[] { VillageArtSafetyBoundary.RootPath }
                .Concat(VillageArtSafetyBoundary.SegmentNames.Select(VillageArtSafetyBoundary.GetSegmentPath));
            foreach (var path in paths)
            {
                var transform = VillageArtVillageBuilder.FindTransform(root, path);
                builder.Append("safetyBoundary|").Append(path);
                if (transform == null)
                {
                    builder.Append("|<missing>").AppendLine();
                    continue;
                }

                var gameObject = transform.gameObject;
                var prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(gameObject);
                var prefabPath = prefabSource == null ? string.Empty : AssetDatabase.GetAssetPath(prefabSource);
                builder.Append('|').Append(Format(transform.localPosition))
                    .Append('|').Append(Format(transform.localEulerAngles))
                    .Append('|').Append(Format(transform.localScale))
                    .Append('|').Append(GameObjectUtility.GetStaticEditorFlags(gameObject))
                    .Append('|').Append(prefabPath);
                foreach (var component in gameObject.GetComponents<Component>())
                {
                    builder.Append('|').Append(component == null ? "<missing>" : component.GetType().Name);
                    if (component is BoxCollider box)
                    {
                        builder.Append(':').Append(Format(box.center))
                            .Append(':').Append(Format(box.size))
                            .Append(':').Append(box.enabled)
                            .Append(':').Append(box.isTrigger)
                            .Append(':').Append(box.sharedMaterial == null ? "<none>" : AssetDatabase.GetAssetPath(box.sharedMaterial));
                    }
                }
                builder.AppendLine();
            }
        }

        private static string Format(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:F4},{1:F4},{2:F4}", value.x, value.y, value.z);
        }
    }

    internal sealed class VillageArtMaterialBinding
    {
        public Renderer Renderer { get; set; }
        public Material Material { get; set; }
        public string ExpectedOldGuid { get; set; }
    }

    internal sealed class VillageArtLegacyPrefabTransform
    {
        public VillageArtLegacyPrefabTransform(string objectPath, Vector3 position, Vector3 eulerAngles, float scale)
        {
            ObjectPath = objectPath;
            Position = position;
            EulerAngles = eulerAngles;
            Scale = scale;
        }

        public string ObjectPath { get; }
        public Vector3 Position { get; }
        public Vector3 EulerAngles { get; }
        public float Scale { get; }
    }

    internal sealed class VillageArtPrefabTransformMigration
    {
        public VillageArtPlacementDefinition Definition { get; set; }
        public Transform Target { get; set; }
    }

    internal sealed class VillageArtPreflightResult
    {
        public readonly List<string> Errors = new List<string>();
        public readonly List<Transform> LegacyRemovals = new List<Transform>();
        public readonly List<string> ArtRootCreates = new List<string>();
        public readonly List<VillageArtPlacementDefinition> PrefabCreates = new List<VillageArtPlacementDefinition>();
        public readonly List<VillageArtPlacementDefinition> PrefabReuses = new List<VillageArtPlacementDefinition>();
        public readonly List<VillageArtPrimitiveDefinition> PrimitiveCreates = new List<VillageArtPrimitiveDefinition>();
        public readonly List<VillageArtPrimitiveDefinition> PrimitiveReuses = new List<VillageArtPrimitiveDefinition>();
        public readonly List<Transform> RoadColliderCreates = new List<Transform>();
        public bool SafetyBoundaryRootCreate;
        public readonly List<VillageArtSafetyBoundarySegment> SafetyBoundarySegmentCreates = new List<VillageArtSafetyBoundarySegment>();
        public int SafetyBoundarySegmentsReused;
        public readonly List<Transform> SafetyBoundaryColliderCreates = new List<Transform>();
        public int SafetyBoundaryColliderCreateCount => SafetyBoundarySegmentCreates.Count + SafetyBoundaryColliderCreates.Count;
        public readonly List<VillageArtMaterialBinding> MaterialUpdates = new List<VillageArtMaterialBinding>();
        public readonly List<VillageArtPrefabTransformMigration> PrefabTransformMigrations = new List<VillageArtPrefabTransformMigration>();
        public int RemovedTransformCount;
        public int CreatedTransformCount;
        public bool LightingAndCameraChanges;

        public bool HasChanges => LegacyRemovals.Count > 0 || ArtRootCreates.Count > 0 ||
                                  PrefabCreates.Count > 0 || PrimitiveCreates.Count > 0 ||
                                  RoadColliderCreates.Count > 0 || SafetyBoundaryRootCreate ||
                                  SafetyBoundarySegmentCreates.Count > 0 || SafetyBoundaryColliderCreates.Count > 0 ||
                                  MaterialUpdates.Count > 0 || PrefabTransformMigrations.Count > 0 || LightingAndCameraChanges;
    }

    public static class VillageArtVillageBuilder
    {
        public const string BuildMenuPath = "Tools/Hearthvale/Build Art Village";
        public const string ExpectedSceneGuid = "48d50c9e36743b5478872439d8aacf31";
        public const string EvidenceFileName = "BUILD_EVIDENCE.md";
        public const string OwnershipMarkerName = "HV_ArtOwnershipMarker";

        private const float TransformPositionTolerance = 0.002f;
        private const float TransformScaleTolerance = 0.002f;
        private const float TransformRotationTolerance = 0.1f;
        private const string GreyboxGroundGuid = "41d899291aed7e24daef76a9f393e8c5";
        private const string GreyboxRoadGuid = "084d050aca3a551439f876cf7404cf66";
        private const string GreyboxFarmGuid = "d60cda1b42a7ed848ac3c890596b57d5";

        public static readonly string[] MainRoadPaths =
        {
            "Village/Environment/Roads/MainRoad_NorthSouth",
            "Village/Environment/Roads/MainRoad_EastWest"
        };

        public static readonly string[] SpurRoadPaths =
        {
            "Village/Environment/Roads/SpurRoad_Farm",
            "Village/Environment/Roads/SpurRoad_Smithy",
            "Village/Environment/Roads/SpurRoad_Tavern",
            "Village/Environment/Roads/SpurRoad_Residences"
        };

        public static readonly string[] AllRoadPaths = MainRoadPaths.Concat(SpurRoadPaths).ToArray();

        public static readonly string[] MaterialBindingPaths =
        {
            "Village/Environment/Ground",
            "Village/Environment/Roads/MainRoad_NorthSouth",
            "Village/Environment/Roads/MainRoad_EastWest",
            "Village/Environment/Roads/SpurRoad_Farm",
            "Village/Environment/Roads/SpurRoad_Smithy",
            "Village/Environment/Roads/SpurRoad_Tavern",
            "Village/Environment/Roads/SpurRoad_Residences",
            "Village/Landmarks/Farm/FarmGround",
            "Village/Landmarks/Farm/FarmPlot_01",
            "Village/Landmarks/Farm/FarmPlot_02",
            "Village/Landmarks/Farm/FarmPlot_03",
            "Village/Landmarks/Farm/FarmPlot_04"
        };

        private static readonly string[] PreservedFarmPaths =
        {
            "Village/Landmarks/Farm/FarmGround",
            "Village/Landmarks/Farm/FarmPlot_01",
            "Village/Landmarks/Farm/FarmPlot_02",
            "Village/Landmarks/Farm/FarmPlot_03",
            "Village/Landmarks/Farm/FarmPlot_04"
        };

        private static readonly HashSet<string> AllowedPrefabOverridePaths = new HashSet<string>(StringComparer.Ordinal)
        {
            "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
            "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w",
            "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z",
            "m_LocalEulerAnglesHint.x", "m_LocalEulerAnglesHint.y", "m_LocalEulerAnglesHint.z",
            "m_Name"
        };

        // These are the exact placement values written before the approved layout tuning.
        // A target may be moved only when its path, Prefab, and complete old transform match.
        // Any other mismatch remains a hard preflight failure.
        private static readonly VillageArtLegacyPrefabTransform[] RegisteredLegacyPrefabTransforms =
        {
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Market/Art/HV_Market_Well", new Vector3(-8f, 0f, 4f), Vector3.zero, 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Market/Art/HV_Market_Crate_03", new Vector3(3.8f, 0f, 8.4f), new Vector3(0f, 24f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Farm/Art/HV_Farm_Carrot_Crate", new Vector3(-28.8f, 0f, 17.5f), new Vector3(0f, -14f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Smithy/Art/HV_Smithy_Whetstone", new Vector3(19.8f, 0f, 13f), Vector3.zero, 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Smithy/Art/HV_Smithy_Metal_Bucket", new Vector3(18f, 0f, 12.6f), Vector3.zero, 1.4f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Table_02", new Vector3(-18.7f, 0f, -18.2f), new Vector3(0f, 82f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Chair_02", new Vector3(-17f, 0f, -18.7f), new Vector3(0f, 180f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Chair_01", new Vector3(-15.9f, 0f, -16f), Vector3.zero, 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Table_01", new Vector3(-16.4f, 0f, -14.8f), new Vector3(0f, 8f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Chair_02", new Vector3(-14.2f, 0f, -17.6f), new Vector3(0f, 270f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Mug_01", new Vector3(-16.3f, 0f, -15.1f), Vector3.zero, 1.7f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Mug_02", new Vector3(-16.9f, 0f, -14.5f), new Vector3(0f, 35f, 0f), 1.7f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Tavern/Art/HV_Tavern_Bottle", new Vector3(-17.2f, 0f, -15.5f), Vector3.zero, 1.8f),
            new VillageArtLegacyPrefabTransform("Village/Landmarks/Residences/Art/HV_Residence_Bench", new Vector3(19.5f, 0f, -24.8f), new Vector3(0f, 90f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Tree_07", new Vector3(-4f, 0f, 36f), new Vector3(0f, 34f, 0f), 1.18f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Tree_18", new Vector3(35f, 0f, -1f), new Vector3(0f, 68f, 0f), 1.14f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Tree_27", new Vector3(3f, 0f, -37f), new Vector3(0f, 36f, 0f), 0.82f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Tree_36", new Vector3(-31f, 0f, -1f), new Vector3(0f, -58f, 0f), 1.06f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Tree_48", new Vector3(20f, 0f, -29f), new Vector3(0f, 138f, 0f), 1.08f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Rock_01", new Vector3(-23f, 0f, 29f), new Vector3(0f, 18f, 0f), 1f),
            new VillageArtLegacyPrefabTransform("Village/Environment/Woodland/Art/HV_Rock_05", new Vector3(-30.5f, 0f, 19.5f), new Vector3(0f, -14f, 0f), 0.8f)
        };

        [MenuItem(BuildMenuPath)]
        public static void BuildFromMenu()
        {
            var result = Build(VillageArtBuildManifest.ScenePath);
            RecordBuildEvidence(result);
            EditorUtility.DisplayDialog(
                "Hearthvale Village Art",
                result.AlreadyCurrent
                    ? "Village art is already current. No scene objects were changed."
                    : $"Village art build completed. Created {result.PrefabsCreated} Prefabs and {result.PrimitivesCreated} primitives.",
                "OK");
        }

        public static void BuildAndRecordEvidence()
        {
            var result = Build(VillageArtBuildManifest.ScenePath);
            RecordBuildEvidence(result);
            Debug.Log($"Village art build completed. Created={result.PrefabsCreated}, primitives={result.PrimitivesCreated}, migratedPrefabTransforms={result.PrefabTransformsMigrated}, removed={result.LegacyObjectsRemoved}, roadColliders={result.RoadCollidersAdded}, safetyBoundaryRoot={result.SafetyBoundaryRootCreated}, safetyBoundarySegments={result.SafetyBoundarySegmentsCreated}/{result.SafetyBoundarySegmentsReused}, safetyBoundaryColliders={result.SafetyBoundaryCollidersCreated}, materials={result.MaterialsUpdated}, lightingCamera={result.LightingAndCameraUpdated}.");
        }

        public static VillageArtBuildResult Build(string scenePath)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
            {
                throw new ArgumentException("Village scene path is required.", nameof(scenePath));
            }

            var scene = EnsureSceneLoadedForBuild(scenePath);
            if (scene.isDirty)
            {
                throw new InvalidOperationException($"Village build requires a clean scene and will not discard unsaved changes: {scenePath}");
            }

            var root = FindVillageRoot(scene);
            var before = VillageArtSceneSnapshot.Capture(scene);
            var preflight = Preflight(scene, root, scenePath);
            if (preflight.Errors.Count > 0)
            {
                throw new InvalidOperationException("Village art build preflight failed. No scene objects were modified:\n" + string.Join("\n", preflight.Errors));
            }

            if (!preflight.HasChanges)
            {
                return CreateResult(scenePath, before, before, preflight);
            }

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Hearthvale Art Village");
            try
            {
                EditorSceneManager.SetActiveScene(scene);
                ApplyPreflight(root, scene, preflight);

                var finalErrors = ValidateFinalState(root, scenePath, false);
                if (finalErrors.Count > 0)
                {
                    throw new InvalidOperationException("Village art build final contract validation failed. Changes will be rolled back:\n" + string.Join("\n", finalErrors));
                }

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                {
                    throw new InvalidOperationException($"Unity failed to save Village scene: {scenePath}");
                }

                Undo.CollapseUndoOperations(undoGroup);
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                throw;
            }

            var after = VillageArtSceneSnapshot.Capture(scene);
            if (removedAndCreatedMismatch(preflight, before, after))
            {
                throw new InvalidOperationException(
                    $"Village build produced an unexpected object count. Before={before.SceneObjectCount}, after={after.SceneObjectCount}, expected removed={preflight.RemovedTransformCount}, created={preflight.CreatedTransformCount}.");
            }

            return CreateResult(scenePath, before, after, preflight);
        }

        private static VillageArtBuildResult CreateResult(
            string scenePath,
            VillageArtSceneSnapshot before,
            VillageArtSceneSnapshot after,
            VillageArtPreflightResult preflight)
        {
            return new VillageArtBuildResult
            {
                ScenePath = scenePath,
                ObjectsBefore = before.SceneObjectCount,
                ObjectsAfter = after.SceneObjectCount,
                PrefabsCreated = preflight.PrefabCreates.Count,
                PrefabsReused = preflight.PrefabReuses.Count,
                PrimitivesCreated = preflight.PrimitiveCreates.Count,
                PrimitivesReused = preflight.PrimitiveReuses.Count,
                LegacyObjectsRemoved = preflight.LegacyRemovals.Count,
                RoadCollidersAdded = preflight.RoadColliderCreates.Count,
                SafetyBoundaryRootCreated = preflight.SafetyBoundaryRootCreate,
                SafetyBoundarySegmentsCreated = preflight.SafetyBoundarySegmentCreates.Count,
                SafetyBoundarySegmentsReused = preflight.SafetyBoundarySegmentsReused,
                SafetyBoundaryCollidersCreated = preflight.SafetyBoundaryColliderCreateCount,
                MaterialsUpdated = preflight.MaterialUpdates.Count,
                PrefabTransformsMigrated = preflight.PrefabTransformMigrations.Count,
                LightingAndCameraUpdated = preflight.LightingAndCameraChanges,
                SnapshotBefore = before.Signature,
                SnapshotAfter = after.Signature,
                ObjectPaths = after.ArtObjectPaths
            };
        }

        private static bool removedAndCreatedMismatch(
            VillageArtPreflightResult preflight,
            VillageArtSceneSnapshot before,
            VillageArtSceneSnapshot after)
        {
            var expected = before.SceneObjectCount - preflight.RemovedTransformCount + preflight.CreatedTransformCount;
            return after.SceneObjectCount != expected;
        }

        private static VillageArtPreflightResult Preflight(Scene scene, Transform root, string scenePath)
        {
            var result = new VillageArtPreflightResult();
            if (scene == null || !scene.IsValid() || !scene.isLoaded)
            {
                result.Errors.Add($"Village scene is not loaded: {scenePath}");
                return result;
            }

            if (root == null)
            {
                result.Errors.Add("Village root is missing. Expected a single object named 'Village'.");
                return result;
            }

            var replacementScene = VillageArtVillageBuilder.FindTransform(root, "Village/AuthorLayout/Visual/FullScene");
            if (replacementScene != null)
            {
                result.Errors.Add(
                    "Village art builder refused: replacement FullScene is owned by phase1-village-scene-replacement. " +
                    "This legacy builder must not modify or regenerate the formal replacement scene. No scene objects were modified.");
                return result;
            }

            if (string.Equals(scenePath, VillageArtBuildManifest.ScenePath, StringComparison.Ordinal))
            {
                var actualGuid = AssetDatabase.AssetPathToGUID(scenePath);
                if (!string.Equals(actualGuid, ExpectedSceneGuid, StringComparison.Ordinal))
                {
                    result.Errors.Add($"Village scene GUID changed. Expected {ExpectedSceneGuid}, actual {actualGuid}: {scenePath}");
                }
            }

            foreach (var path in VillageArtBuildManifest.RequiredZoneRoots)
            {
                if (FindTransform(root, path) == null)
                {
                    result.Errors.Add($"Required preserved scene object is missing: {path}");
                }
            }

            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (var component in transform.GetComponents<Component>())
                {
                    if (component == null)
                    {
                        result.Errors.Add($"Missing script or component detected: {GetTransformPath(transform)}");
                    }
                }
            }

            PreflightLegacyRemovals(root, result);
            PreflightArtRoots(root, result);
            PreflightPlacements(root, result);
            PreflightPrimitives(root, result);
            PreflightRoadColliders(root, result);
            PreflightSafetyBoundary(root, result);
            PreflightMaterialBindings(root, result);
            PreflightLightingAndCamera(root, result);

            if (!RuntimeScenePolicy.TryValidate(root.gameObject, out var runtimeErrors))
            {
                foreach (var error in runtimeErrors)
                {
                    result.Errors.Add($"Runtime scene allowlist failed: {error}");
                }
            }

            return result;
        }

        private static void PreflightLegacyRemovals(Transform root, VillageArtPreflightResult result)
        {
            var candidates = new List<Transform>();
            foreach (var path in GetKnownLegacyPaths())
            {
                var transform = FindTransform(root, path);
                if (transform == null || PreservedFarmPaths.Contains(path, StringComparer.Ordinal))
                {
                    continue;
                }

                if (PrefabUtility.GetPrefabAssetType(transform.gameObject) != PrefabAssetType.NotAPrefab)
                {
                    result.Errors.Add($"Known legacy path now contains a Prefab instance and will not be deleted: {path}");
                    continue;
                }

                candidates.Add(transform);
            }

            var woodland = FindTransform(root, VillageArtVillageLayout.WoodlandZone);
            if (woodland != null)
            {
                foreach (Transform child in woodland)
                {
                    if (IsRecognizedGreyboxTree(child))
                    {
                        candidates.Add(child);
                    }
                }
            }

            foreach (var transform in candidates.Distinct().OrderBy(GetTransformPath, StringComparer.Ordinal))
            {
                result.LegacyRemovals.Add(transform);
                result.RemovedTransformCount += transform.GetComponentsInChildren<Transform>(true).Length;
            }
        }

        private static IEnumerable<string> GetKnownLegacyPaths()
        {
            foreach (var child in VillageArtBuildManifest.LegacyMarketChildren)
            {
                yield return VillageArtVillageLayout.MarketZone + "/" + child;
            }
            foreach (var child in VillageArtBuildManifest.LegacyFarmChildren)
            {
                yield return VillageArtVillageLayout.FarmZone + "/" + child;
            }
            foreach (var child in VillageArtBuildManifest.LegacySmithyChildren)
            {
                yield return VillageArtVillageLayout.SmithyZone + "/" + child;
            }
            foreach (var child in VillageArtBuildManifest.LegacyTavernChildren)
            {
                yield return VillageArtVillageLayout.TavernZone + "/" + child;
            }
            foreach (var child in VillageArtBuildManifest.LegacyResidenceChildren)
            {
                yield return VillageArtVillageLayout.ResidencesZone + "/" + child;
            }
        }

        private static bool IsRecognizedGreyboxTree(Transform candidate)
        {
            if (candidate == null || !candidate.name.StartsWith("Tree_", StringComparison.Ordinal))
            {
                return false;
            }

            var trunk = candidate.Find("Trunk");
            var canopy = candidate.Find("Canopy");
            if (trunk == null || canopy == null)
            {
                return false;
            }

            var trunkFilter = trunk.GetComponent<MeshFilter>();
            var canopyFilter = canopy.GetComponent<MeshFilter>();
            return trunkFilter != null && trunkFilter.sharedMesh != null && trunkFilter.sharedMesh.name == "Cylinder" &&
                   trunk.GetComponent<CapsuleCollider>() != null &&
                   canopyFilter != null && canopyFilter.sharedMesh != null && canopyFilter.sharedMesh.name == "Sphere";
        }

        private static void PreflightArtRoots(Transform root, VillageArtPreflightResult result)
        {
            foreach (var zonePath in VillageArtVillageLayout.ArtZonePaths)
            {
                var zone = FindTransform(root, zonePath);
                if (zone == null)
                {
                    continue;
                }

                var artPath = zonePath + "/" + VillageArtVillageLayout.ArtRootName;
                var art = zone.Find(VillageArtVillageLayout.ArtRootName);
                if (art == null)
                {
                    result.ArtRootCreates.Add(artPath);
                    result.CreatedTransformCount += 2;
                    continue;
                }

                var markers = art.Cast<Transform>()
                    .Where(child => child.name == OwnershipMarkerName)
                    .ToArray();
                if (markers.Length != 1)
                {
                    result.Errors.Add($"Art root must contain exactly one ownership marker '{OwnershipMarkerName}': {artPath}; actual={markers.Length}");
                }
                else if (markers[0].childCount != 0 || markers[0].GetComponents<Component>().Length != 1)
                {
                    result.Errors.Add($"Art ownership marker must be a transform-only leaf: {artPath}/{OwnershipMarkerName}");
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
                        result.Errors.Add($"Unknown object exists under tool-owned Art root and will not be removed: {GetTransformPath(child)}");
                    }
                }
            }
        }

        private static void PreflightPlacements(Transform root, VillageArtPreflightResult result)
        {
            var prefabCache = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            var baselineCache = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var definition in VillageArtVillageLayout.Placements)
            {
                var target = FindTransform(root, definition.ObjectPath);
                var prefabPath = VillageArtBuildManifest.PrefabAssetPath(definition.PrefabName);
                if (!prefabCache.TryGetValue(prefabPath, out var prefabAsset))
                {
                    prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    prefabCache[prefabPath] = prefabAsset;
                }

                if (prefabAsset == null || !VillageArtPrefabFactory.IsOwnedPrefabAsset(prefabAsset, definition.PrefabName))
                {
                    result.Errors.Add($"Approved tool-owned Prefab is missing or invalid: {prefabPath}");
                }

                if (target == null)
                {
                    result.PrefabCreates.Add(definition);
                    if (prefabAsset != null)
                    {
                        result.CreatedTransformCount += prefabAsset.GetComponentsInChildren<Transform>(true).Length;
                    }
                    continue;
                }

                result.PrefabReuses.Add(definition);
                if (!baselineCache.TryGetValue(prefabPath, out var baseline))
                {
                    baseline = prefabAsset == null
                        ? new HashSet<string>(StringComparer.Ordinal)
                        : CapturePrefabModificationBaseline(prefabAsset);
                    baselineCache[prefabPath] = baseline;
                }
                ValidatePrefabInstance(definition, target, prefabPath, baseline, result.Errors, result.PrefabTransformMigrations);
            }
        }

        private static void ValidatePrefabInstance(
            VillageArtPlacementDefinition definition,
            Transform target,
            string prefabPath,
            ISet<string> prefabModificationBaseline,
            ICollection<string> errors,
            ICollection<VillageArtPrefabTransformMigration> migrations)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(target.gameObject);
            var actualPrefabPath = source == null ? string.Empty : AssetDatabase.GetAssetPath(source);
            if (!string.Equals(actualPrefabPath, prefabPath, StringComparison.Ordinal))
            {
                errors.Add($"Target path is occupied by an object not owned by the approved Prefab: {definition.ObjectPath}; expected={prefabPath}, actual={actualPrefabPath}");
                return;
            }

            if (!Approximately(target.localPosition, definition.Position) ||
                !ApproximatelyEuler(target.localEulerAngles, definition.EulerAngles) ||
                !Approximately(target.localScale, Vector3.one * definition.Scale))
            {
                var legacyTransform = FindRegisteredLegacyPrefabTransform(definition, target);
                if (legacyTransform == null)
                {
                    errors.Add($"Prefab instance has a manual transform override and will not be overwritten: {definition.ObjectPath}");
                }
                else
                {
                    migrations.Add(new VillageArtPrefabTransformMigration
                    {
                        Definition = definition,
                        Target = target
                    });
                }
            }

            var modifications = PrefabUtility.GetPropertyModifications(target.gameObject) ?? Array.Empty<PropertyModification>();
            var currentModificationKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var modification in modifications)
            {
                var targetObject = modification.target as UnityEngine.Object;
                var propertyPath = modification.propertyPath ?? string.Empty;
                var modificationKey = GetPrefabModificationKey(modification, target);
                currentModificationKeys.Add(modificationKey);

                if (prefabModificationBaseline.Contains(modificationKey) ||
                    IsAuthorizedRootPlacementOverride(modification, target))
                {
                    continue;
                }

                var targetDescription = targetObject == null
                    ? "<null>"
                    : $"{targetObject.GetType().Name}:{targetObject.name}";
                errors.Add(
                    $"Prefab instance has an unsupported manual override: {definition.ObjectPath} -> {propertyPath}; " +
                    $"target={targetDescription}, key={modificationKey}");
            }

            foreach (var baselineKey in prefabModificationBaseline.Where(key => !currentModificationKeys.Contains(key)))
            {
                if (IsAuthorizedRootPlacementBaselineKey(baselineKey, target))
                {
                    continue;
                }
                errors.Add($"Prefab instance no longer matches a Prefab-authored modification: {definition.ObjectPath} -> {baselineKey}");
            }

            foreach (var transform in target.GetComponentsInChildren<Transform>(true))
            {
                var addedComponents = PrefabUtility.GetAddedComponents(transform.gameObject);
                if (addedComponents != null && addedComponents.Count > 0)
                {
                    errors.Add($"Prefab instance has an added component and will not be overwritten: {GetTransformPath(transform)}");
                }
            }

            var addedObjects = PrefabUtility.GetAddedGameObjects(target.gameObject);
            if (addedObjects != null && addedObjects.Count > 0)
            {
                errors.Add($"Prefab instance has an added child object and will not be overwritten: {definition.ObjectPath}");
            }
        }

        private static VillageArtLegacyPrefabTransform FindRegisteredLegacyPrefabTransform(
            VillageArtPlacementDefinition definition,
            Transform target)
        {
            return RegisteredLegacyPrefabTransforms.FirstOrDefault(record =>
                string.Equals(record.ObjectPath, definition.ObjectPath, StringComparison.Ordinal) &&
                Approximately(target.localPosition, record.Position) &&
                ApproximatelyEuler(target.localEulerAngles, record.EulerAngles) &&
                Approximately(target.localScale, Vector3.one * record.Scale));
        }

        private static HashSet<string> CapturePrefabModificationBaseline(GameObject prefabAsset)
        {
            if (prefabAsset == null)
            {
                throw new ArgumentNullException(nameof(prefabAsset));
            }

            var activeScene = EditorSceneManager.GetActiveScene();
            var previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var previewInstance = PrefabUtility.InstantiatePrefab(prefabAsset, previewScene) as GameObject;
                if (previewInstance == null)
                {
                    throw new InvalidOperationException($"Unable to instantiate Prefab baseline: {AssetDatabase.GetAssetPath(prefabAsset)}");
                }

                var modifications = PrefabUtility.GetPropertyModifications(previewInstance) ?? Array.Empty<PropertyModification>();
                return new HashSet<string>(
                    modifications.Select(modification => GetPrefabModificationKey(modification, previewInstance.transform)),
                    StringComparer.Ordinal);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
                if (activeScene.IsValid() && activeScene.isLoaded)
                {
                    EditorSceneManager.SetActiveScene(activeScene);
                }
            }
        }

        private static bool IsAuthorizedRootPlacementOverride(PropertyModification modification, Transform target)
        {
            var propertyPath = modification.propertyPath ?? string.Empty;
            if (!AllowedPrefabOverridePaths.Contains(propertyPath))
            {
                return false;
            }

            var targetIdentity = GetStableObjectIdentity(modification.target as UnityEngine.Object, target);
            return IsRootObjectIdentity(targetIdentity, target);
        }

        private static bool IsAuthorizedRootPlacementBaselineKey(string baselineKey, Transform target)
        {
            return GetAllowedRootObjectIdentities(target)
                .Any(rootIdentity => AllowedPrefabOverridePaths.Any(propertyPath =>
                    baselineKey.StartsWith($"{rootIdentity}|{propertyPath}|", StringComparison.Ordinal)));
        }

        private static bool IsRootObjectIdentity(string identity, Transform target)
        {
            return GetAllowedRootObjectIdentities(target).Contains(identity, StringComparer.Ordinal);
        }

        private static IEnumerable<string> GetAllowedRootObjectIdentities(Transform target)
        {
            yield return GetStableObjectIdentity(target.gameObject, target);
            yield return GetStableObjectIdentity(target.transform, target);
        }
        private static string GetPrefabModificationKey(PropertyModification modification, Transform root)
        {
            var targetIdentity = GetStableObjectIdentity(modification.target as UnityEngine.Object, root);
            var propertyPath = modification.propertyPath ?? string.Empty;
            var value = modification.value ?? string.Empty;
            var objectReference = GetStableObjectIdentity(modification.objectReference, root);
            return $"{targetIdentity}|{propertyPath}|{value}|{objectReference}";
        }

        private static string GetStableObjectIdentity(UnityEngine.Object value, Transform root)
        {
            if (value == null)
            {
                return "<null>";
            }

            var source = PrefabUtility.GetCorrespondingObjectFromSource(value);
            if (source == null)
            {
                source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(value);
            }

            var identityObject = source == null ? value : source;
            var assetPath = AssetDatabase.GetAssetPath(identityObject);
            if (!string.IsNullOrEmpty(assetPath))
            {
                return $"source:{assetPath}:{identityObject.GetType().Name}:{GetAssetObjectPath(assetPath, identityObject)}";
            }

            var targetTransform = identityObject as Transform ??
                (identityObject as GameObject)?.transform ??
                (identityObject as Component)?.transform;
            if (targetTransform != null)
            {
                return $"instance:{identityObject.GetType().Name}:{GetRelativeTransformPath(root, targetTransform)}";
            }

            return $"object:{identityObject.GetType().Name}:{identityObject.name}";
        }

        private static string GetAssetObjectPath(string assetPath, UnityEngine.Object value)
        {
            var targetTransform = value as Transform ??
                (value as GameObject)?.transform ??
                (value as Component)?.transform;
            if (targetTransform == null)
            {
                return value.name;
            }

            var assetRoot = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            return assetRoot == null
                ? GetTransformPath(targetTransform)
                : GetRelativeTransformPath(assetRoot.transform, targetTransform);
        }
        private static string GetRelativeTransformPath(Transform root, Transform target)
        {
            if (target == null)
            {
                return "<null>";
            }
            if (target == root)
            {
                return ".";
            }
            if (root == null || !target.IsChildOf(root))
            {
                return "<outside>:" + GetTransformPath(target);
            }

            var parts = new List<string>();
            var current = target;
            while (current != null && current != root)
            {
                parts.Add(current.name);
                current = current.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
        private static void PreflightPrimitives(Transform root, VillageArtPreflightResult result)
        {
            foreach (var definition in VillageArtVillageLayout.PrimitiveAdditions)
            {
                var target = FindTransform(root, definition.ObjectPath);
                if (target == null)
                {
                    result.PrimitiveCreates.Add(definition);
                    result.CreatedTransformCount++;
                    continue;
                }

                result.PrimitiveReuses.Add(definition);
                if (!Approximately(target.localPosition, definition.Position) ||
                    !Approximately(target.localScale, definition.Size))
                {
                    result.Errors.Add($"Primitive has unexpected transform values and will not be overwritten: {definition.ObjectPath}");
                }

                var filter = target.GetComponent<MeshFilter>();
                var renderer = target.GetComponent<Renderer>();
                var material = renderer == null || renderer.sharedMaterials.Length != 1 ? null : renderer.sharedMaterials[0];
                var materialPath = material == null ? string.Empty : AssetDatabase.GetAssetPath(material);
                if (filter == null || filter.sharedMesh == null || filter.sharedMesh.name != "Cube" ||
                    renderer == null || !string.Equals(materialPath, VillageArtBuildManifest.MaterialAssetPath(definition.MaterialName), StringComparison.Ordinal) ||
                    target.GetComponent<Collider>() != null ||
                    target.GetComponents<Component>().Length != 3 ||
                    target.childCount != 0)
                {
                    result.Errors.Add($"Target path is occupied by an object not matching the generated art primitive: {definition.ObjectPath}");
                }
            }
        }

        private static void PreflightRoadColliders(Transform root, VillageArtPreflightResult result)
        {
            foreach (var path in AllRoadPaths)
            {
                var road = FindTransform(root, path);
                if (road == null)
                {
                    continue;
                }

                var colliders = road.GetComponents<Collider>();
                if (colliders.Length == 0)
                {
                    result.RoadColliderCreates.Add(road);
                    continue;
                }

                var box = colliders.Length == 1 ? colliders[0] as BoxCollider : null;
                if (box == null || !box.enabled || !Approximately(box.center, Vector3.zero) || !Approximately(box.size, Vector3.one))
                {
                    result.Errors.Add($"Road has an unexpected collider setup and will not be overwritten: {path}");
                }
            }
        }

        private static void PreflightSafetyBoundary(Transform root, VillageArtPreflightResult result)
        {
            if (!VillageArtSafetyBoundary.TryGetGroundBounds(root, result.Errors, out var groundBounds))
            {
                return;
            }

            var environment = FindTransform(root, "Village/Environment");
            if (environment == null)
            {
                result.Errors.Add("Safety boundary cannot resolve Village/Environment.");
                return;
            }

            var globalRoots = root.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name == VillageArtSafetyBoundary.RootName)
                .ToArray();
            if (globalRoots.Length > 1)
            {
                result.Errors.Add($"Safety boundary root name is duplicated; actual={globalRoots.Length}, expected at most one.");
            }

            var environmentRoots = environment.Cast<Transform>()
                .Where(transform => transform.name == VillageArtSafetyBoundary.RootName)
                .ToArray();
            if (environmentRoots.Length > 1)
            {
                result.Errors.Add($"Village/Environment contains duplicate SafetyBoundary roots; actual={environmentRoots.Length}.");
                return;
            }

            var segments = VillageArtSafetyBoundary.GetSegments(groundBounds);
            if (environmentRoots.Length == 0)
            {
                if (globalRoots.Length > 0)
                {
                    result.Errors.Add("Reserved SafetyBoundary root exists outside the approved Village/Environment hierarchy and will not be moved or overwritten.");
                    return;
                }

                result.SafetyBoundaryRootCreate = true;
                result.SafetyBoundarySegmentCreates.AddRange(segments);
                result.CreatedTransformCount += 1 + segments.Count;
                return;
            }

            var boundaryRoot = environmentRoots[0];
            if (VillageArtSafetyBoundary.IsPartOfPrefabInstance(boundaryRoot.gameObject))
            {
                result.Errors.Add($"Safety boundary root is a Prefab instance and will not be modified: {VillageArtSafetyBoundary.RootPath}");
            }
            if (!VillageArtSafetyBoundary.HasOnlyTransform(boundaryRoot.gameObject, out var rootComponents))
            {
                result.Errors.Add($"Safety boundary root must contain only Transform; actual={rootComponents}");
            }
            if (!VillageArtSafetyBoundary.HasLocalIdentity(boundaryRoot))
            {
                result.Errors.Add("Safety boundary root has a manual transform modification and will not be overwritten.");
            }
            if (!VillageArtSafetyBoundary.HasExactStaticFlags(boundaryRoot.gameObject))
            {
                result.Errors.Add($"Safety boundary root has unexpected static flags and will not be overwritten: {GameObjectUtility.GetStaticEditorFlags(boundaryRoot.gameObject)}");
            }

            var expectedNames = new HashSet<string>(VillageArtSafetyBoundary.SegmentNames, StringComparer.Ordinal);
            foreach (var child in boundaryRoot.Cast<Transform>())
            {
                if (!expectedNames.Contains(child.name))
                {
                    result.Errors.Add($"Safety boundary contains an unknown child and will not remove it: {GetTransformPath(child)}");
                }
            }

            foreach (var definition in segments)
            {
                var matches = boundaryRoot.Cast<Transform>()
                    .Where(child => child.name == definition.Name)
                    .ToArray();
                if (matches.Length == 0)
                {
                    result.SafetyBoundarySegmentCreates.Add(definition);
                    result.CreatedTransformCount += 1;
                    continue;
                }
                if (matches.Length > 1)
                {
                    result.Errors.Add($"Safety boundary segment name is duplicated and will not be modified: {definition.Path}; actual={matches.Length}");
                    continue;
                }

                var segment = matches[0];
                if (VillageArtSafetyBoundary.IsPartOfPrefabInstance(segment.gameObject))
                {
                    result.Errors.Add($"Safety boundary segment is a Prefab instance and will not be modified: {definition.Path}");
                }
                if (!VillageArtSafetyBoundary.TryGetOnlyBoxCollider(segment.gameObject, true, out var collider, out var colliderError))
                {
                    result.Errors.Add($"Safety boundary segment has an unexpected component set and will not be overwritten: {definition.Path}; {colliderError}");
                    continue;
                }
                if (!VillageArtSafetyBoundary.HasExactStaticFlags(segment.gameObject))
                {
                    result.Errors.Add($"Safety boundary segment has unexpected static flags and will not be overwritten: {definition.Path}; {GameObjectUtility.GetStaticEditorFlags(segment.gameObject)}");
                }

                var expectedLocalCenter = boundaryRoot.InverseTransformPoint(definition.Center);
                if (!Approximately(segment.localPosition, expectedLocalCenter) ||
                    !ApproximatelyEuler(segment.localEulerAngles, Vector3.zero) ||
                    !Approximately(segment.localScale, Vector3.one))
                {
                    result.Errors.Add($"Safety boundary segment has a manual transform modification and will not be overwritten: {definition.Path}");
                }

                if (collider == null)
                {
                    result.SafetyBoundaryColliderCreates.Add(segment);
                    result.SafetyBoundarySegmentsReused += 1;
                    continue;
                }

                if (!collider.enabled || collider.isTrigger || collider.sharedMaterial != null ||
                    !Approximately(collider.center, Vector3.zero) ||
                    !Approximately(collider.size, definition.Size) ||
                    collider.bounds.size.y + VillageArtSafetyBoundary.MeasurementTolerance < VillageArtSafetyBoundary.WallHeight ||
                    !Approximately(collider.bounds.center, definition.Center) ||
                    !Approximately(collider.bounds.size, definition.Size))
                {
                    result.Errors.Add($"Safety boundary Collider differs from the approved non-trigger contract and will not be overwritten: {definition.Path}");
                    continue;
                }

                result.SafetyBoundarySegmentsReused += 1;
            }
        }
        private static void PreflightMaterialBindings(Transform root, VillageArtPreflightResult result)
        {
            foreach (var path in MaterialBindingPaths)
            {
                var renderer = FindTransform(root, path)?.GetComponent<Renderer>();
                if (renderer == null)
                {
                    result.Errors.Add($"Material binding target is missing a Renderer: {path}");
                    continue;
                }

                var materialName = path == "Village/Environment/Ground" ? "Ground" :
                    path.StartsWith("Village/Environment/Roads/", StringComparison.Ordinal) ? "Road" : "FarmSoil";
                var materialPath = VillageArtBuildManifest.MaterialAssetPath(materialName);
                var formalMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (formalMaterial == null)
                {
                    result.Errors.Add($"Approved formal material is missing: {materialPath}");
                    continue;
                }

                if (renderer.sharedMaterials.Length != 1)
                {
                    result.Errors.Add($"Material binding target must use exactly one material slot: {path}");
                    continue;
                }

                var current = renderer.sharedMaterials[0];
                var currentPath = current == null ? string.Empty : AssetDatabase.GetAssetPath(current);
                if (string.Equals(currentPath, materialPath, StringComparison.Ordinal))
                {
                    continue;
                }

                var expectedOldGuid = path == "Village/Environment/Ground" ? GreyboxGroundGuid :
                    path.StartsWith("Village/Environment/Roads/", StringComparison.Ordinal) ? GreyboxRoadGuid : GreyboxFarmGuid;
                var actualGuid = current == null ? string.Empty : AssetDatabase.AssetPathToGUID(currentPath);
                if (!string.Equals(actualGuid, expectedOldGuid, StringComparison.OrdinalIgnoreCase))
                {
                    result.Errors.Add($"Material binding target has a manual or unknown material and will not be overwritten: {path}; current={currentPath}, expectedGreyboxGuid={expectedOldGuid}");
                    continue;
                }

                result.MaterialUpdates.Add(new VillageArtMaterialBinding
                {
                    Renderer = renderer,
                    Material = formalMaterial,
                    ExpectedOldGuid = expectedOldGuid
                });
            }
        }

        private static void PreflightLightingAndCamera(Transform root, VillageArtPreflightResult result)
        {
            var light = FindTransform(root, "Village/Lighting/Directional Light")?.GetComponent<Light>();
            var nightFill = FindTransform(root, "Village/Lighting/NightFill")?.GetComponent<Light>();
            var camera = FindTransform(root, "Village/Camera/VillageCamera")?.GetComponent<Camera>();
            var directionalLights = root.GetComponentsInChildren<Light>(true)
                .Where(candidate => candidate != null && candidate.enabled && candidate.type == LightType.Directional)
                .ToArray();
            if (light == null)
            {
                result.Errors.Add("Directional Light component is missing.");
            }
            else
            {
                if (!light.enabled || light.type != LightType.Directional)
                {
                    result.Errors.Add("The approved Directional Light must be the enabled directional source.");
                }
                if (directionalLights.Length != 2 ||
                    !directionalLights.Contains(light) ||
                    nightFill == null ||
                    !directionalLights.Contains(nightFill))
                {
                    result.Errors.Add(
                        $"Exactly two approved enabled Directional Lights are required; actual={directionalLights.Length}; " +
                        $"objects={string.Join(", ", directionalLights.Select(candidate => GetTransformPath(candidate.transform)))}.");
                }
            }

            if (nightFill == null)
            {
                result.Errors.Add("NightFill Light component is missing at Village/Lighting/NightFill.");
            }
            else
            {
                if (!nightFill.enabled || nightFill.type != LightType.Directional)
                {
                    result.Errors.Add("NightFill must be the enabled approved Directional Light.");
                }
                if (nightFill.shadows != LightShadows.None)
                {
                    result.Errors.Add("NightFill must keep shadows disabled.");
                }
            }

            if (camera == null)
            {
                result.Errors.Add("VillageCamera component is missing.");
            }
            else if (camera.GetComponents<MonoBehaviour>().Any(component => component is not CameraRigController && component is not CameraOcclusionFade))
            {
                result.Errors.Add("VillageCamera contains an unapproved MonoBehaviour and will not be overwritten.");
            }

            result.LightingAndCameraChanges = light != null && camera != null && LightingOrCameraNeedsUpdate(light, camera);
        }

        private static void ApplyPreflight(Transform root, Scene scene, VillageArtPreflightResult preflight)
        {
            foreach (var legacy in preflight.LegacyRemovals)
            {
                Undo.DestroyObjectImmediate(legacy.gameObject);
            }

            foreach (var artPath in preflight.ArtRootCreates)
            {
                var zonePath = artPath.Substring(0, artPath.LastIndexOf('/'));
                var zone = FindTransform(root, zonePath);
                var art = new GameObject(VillageArtVillageLayout.ArtRootName);
                Undo.RegisterCreatedObjectUndo(art, "Create Village Art Root");
                art.transform.SetParent(zone, false);
                var marker = new GameObject(OwnershipMarkerName);
                Undo.RegisterCreatedObjectUndo(marker, "Create Village Art Ownership Marker");
                marker.transform.SetParent(art.transform, false);
            }

            foreach (var definition in preflight.PrefabCreates)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VillageArtBuildManifest.PrefabAssetPath(definition.PrefabName));
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(instance, "Create Village Art Prefab");
                SceneManager.MoveGameObjectToScene(instance, scene);
                var art = FindTransform(root, definition.ZonePath + "/" + VillageArtVillageLayout.ArtRootName);
                instance.transform.SetParent(art, false);
                instance.name = definition.ObjectName;
                instance.transform.localPosition = definition.Position;
                instance.transform.localEulerAngles = definition.EulerAngles;
                instance.transform.localScale = Vector3.one * definition.Scale;
            }

            foreach (var migration in preflight.PrefabTransformMigrations)
            {
                var target = migration.Target;
                Undo.RecordObject(target, "Migrate Village Art Prefab Transform");
                target.localPosition = migration.Definition.Position;
                target.localEulerAngles = migration.Definition.EulerAngles;
                target.localScale = Vector3.one * migration.Definition.Scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                EditorUtility.SetDirty(target.gameObject);
            }

            foreach (var definition in preflight.PrimitiveCreates)
            {
                var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Undo.RegisterCreatedObjectUndo(primitive, "Create Village Art Primitive");
                var collider = primitive.GetComponent<Collider>();
                if (collider != null)
                {
                    Undo.DestroyObjectImmediate(collider);
                }
                SceneManager.MoveGameObjectToScene(primitive, scene);
                primitive.name = definition.ObjectName;
                var art = FindTransform(root, definition.ZonePath + "/" + VillageArtVillageLayout.ArtRootName);
                primitive.transform.SetParent(art, false);
                primitive.transform.localPosition = definition.Position;
                primitive.transform.localEulerAngles = Vector3.zero;
                primitive.transform.localScale = definition.Size;
                var material = AssetDatabase.LoadAssetAtPath<Material>(VillageArtBuildManifest.MaterialAssetPath(definition.MaterialName));
                primitive.GetComponent<Renderer>().sharedMaterial = material;
            }

            foreach (var road in preflight.RoadColliderCreates)
            {
                var collider = Undo.AddComponent<BoxCollider>(road.gameObject);
                collider.center = Vector3.zero;
                collider.size = Vector3.one;
            }

            if (!VillageArtSafetyBoundary.TryGetGroundBounds(root, new List<string>(), out var safetyGroundBounds))
            {
                throw new InvalidOperationException("Safety boundary Ground bounds became unavailable during apply.");
            }

            var boundaryRoot = FindTransform(root, VillageArtSafetyBoundary.RootPath);
            if (preflight.SafetyBoundaryRootCreate)
            {
                if (boundaryRoot != null)
                {
                    throw new InvalidOperationException($"Safety boundary root appeared after preflight: {VillageArtSafetyBoundary.RootPath}");
                }

                var environment = FindTransform(root, "Village/Environment");
                if (environment == null)
                {
                    throw new InvalidOperationException("Village/Environment disappeared during safety boundary apply.");
                }

                var boundaryObject = new GameObject(VillageArtSafetyBoundary.RootName);
                Undo.RegisterCreatedObjectUndo(boundaryObject, "Create Village Safety Boundary");
                boundaryObject.transform.SetParent(environment, false);
                boundaryObject.transform.localPosition = Vector3.zero;
                boundaryObject.transform.localEulerAngles = Vector3.zero;
                boundaryObject.transform.localScale = Vector3.one;
                GameObjectUtility.SetStaticEditorFlags(boundaryObject, VillageArtSafetyBoundary.RequiredStaticFlags);
                boundaryRoot = boundaryObject.transform;
            }

            if (boundaryRoot == null)
            {
                throw new InvalidOperationException($"Safety boundary root is missing during apply: {VillageArtSafetyBoundary.RootPath}");
            }

            foreach (var definition in preflight.SafetyBoundarySegmentCreates)
            {
                if (FindTransform(root, definition.Path) != null)
                {
                    throw new InvalidOperationException($"Safety boundary segment appeared after preflight: {definition.Path}");
                }

                var segmentObject = new GameObject(definition.Name);
                Undo.RegisterCreatedObjectUndo(segmentObject, "Create Village Safety Boundary Segment");
                segmentObject.transform.SetParent(boundaryRoot, false);
                segmentObject.transform.localPosition = boundaryRoot.InverseTransformPoint(definition.Center);
                segmentObject.transform.localEulerAngles = Vector3.zero;
                segmentObject.transform.localScale = Vector3.one;
                GameObjectUtility.SetStaticEditorFlags(segmentObject, VillageArtSafetyBoundary.RequiredStaticFlags);
                var collider = Undo.AddComponent<BoxCollider>(segmentObject);
                collider.center = Vector3.zero;
                collider.size = definition.Size;
                collider.enabled = true;
                collider.isTrigger = false;
                collider.sharedMaterial = null;
            }

            var safetySegments = VillageArtSafetyBoundary.GetSegments(safetyGroundBounds)
                .ToDictionary(definition => definition.Path, StringComparer.Ordinal);
            foreach (var segment in preflight.SafetyBoundaryColliderCreates)
            {
                if (segment.GetComponent<BoxCollider>() != null)
                {
                    throw new InvalidOperationException($"Safety boundary Collider appeared after preflight: {GetTransformPath(segment)}");
                }

                if (!safetySegments.TryGetValue(GetTransformPath(segment), out var definition))
                {
                    throw new InvalidOperationException($"Safety boundary segment is not part of the approved contract: {GetTransformPath(segment)}");
                }

                var collider = Undo.AddComponent<BoxCollider>(segment.gameObject);
                collider.center = Vector3.zero;
                collider.size = definition.Size;
                collider.enabled = true;
                collider.isTrigger = false;
                collider.sharedMaterial = null;
            }

            Physics.SyncTransforms();
            foreach (var binding in preflight.MaterialUpdates)
            {
                Undo.RecordObject(binding.Renderer, "Bind Formal Village Material");
                binding.Renderer.sharedMaterials = new[] { binding.Material };
                EditorUtility.SetDirty(binding.Renderer);
            }

            if (preflight.LightingAndCameraChanges)
            {
                ApplyLightingAndCamera(root);
            }

            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void ApplyLightingAndCamera(Transform root)
        {
            var light = FindTransform(root, "Village/Lighting/Directional Light").GetComponent<Light>();
            Undo.RecordObject(light, "Repair Village Lighting Structure");
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = false;

            var camera = FindTransform(root, "Village/Camera/VillageCamera").GetComponent<Camera>();
            Undo.RecordObject(camera, "Repair Village Camera");
            Undo.RecordObject(camera.transform, "Repair Village Camera");
            camera.transform.localPosition = new Vector3(34f, 57f, -42f);
            camera.transform.localEulerAngles = new Vector3(47f, 320f, 0f);
            camera.fieldOfView = 45f;
        }

        private static bool LightingOrCameraNeedsUpdate(Light light, Camera camera)
        {
            return light.shadows != LightShadows.Soft ||
                   RenderSettings.sun != light ||
                   RenderSettings.ambientMode != AmbientMode.Trilight ||
                   RenderSettings.fog ||
                   !Approximately(camera.transform.localPosition, new Vector3(34f, 57f, -42f)) ||
                   !ApproximatelyEuler(camera.transform.localEulerAngles, new Vector3(47f, 320f, 0f)) ||
                   Mathf.Abs(camera.fieldOfView - 45f) > 0.001f;
        }

        private static IReadOnlyList<string> ValidateFinalState(Transform root, string scenePath, bool requireCleanScene)
        {
            var scene = root == null ? default : root.gameObject.scene;
            var errors = new List<string>();
            if (root == null || !scene.IsValid() || !scene.isLoaded)
            {
                errors.Add("Village root or loaded scene is missing.");
                return errors;
            }

            if (requireCleanScene && scene.isDirty)
            {
                errors.Add($"Village scene must be saved and clean before validation: {scenePath}");
            }

            var preflight = Preflight(scene, root, scenePath);
            errors.AddRange(preflight.Errors);
            if (preflight.HasChanges)
            {
                errors.Add(
                    $"Village has pending art build changes. legacy={preflight.LegacyRemovals.Count}, artRoots={preflight.ArtRootCreates.Count}, prefabs={preflight.PrefabCreates.Count}, primitives={preflight.PrimitiveCreates.Count}, prefabTransforms={preflight.PrefabTransformMigrations.Count}, roadColliders={preflight.RoadColliderCreates.Count}, safetyBoundaryRoot={preflight.SafetyBoundaryRootCreate}, safetyBoundarySegments={preflight.SafetyBoundarySegmentCreates.Count}/{preflight.SafetyBoundarySegmentsReused}, safetyBoundaryColliders={preflight.SafetyBoundaryColliderCreateCount}, materials={preflight.MaterialUpdates.Count}, lightingCamera={preflight.LightingAndCameraChanges}.");
            }

            return errors;
        }

        public static string[] ValidateSceneContract(string scenePath)
        {
            var scene = EnsureSceneLoadedForBuild(scenePath);
            var root = FindVillageRoot(scene);
            return ValidateFinalState(root, scenePath, true).ToArray();
        }

        private static Scene EnsureSceneLoadedForBuild(string scenePath)
        {
            var scene = SceneManager.GetSceneByPath(scenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(scene);
                return scene;
            }

            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Unity could not load Village scene: {scenePath}");
            }
            EditorSceneManager.SetActiveScene(scene);
            return scene;
        }

        public static Transform FindVillageRoot(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            var roots = scene.GetRootGameObjects().Where(root => root.name == "Village").ToArray();
            return roots.Length == 1 ? roots[0].transform : null;
        }

        public static Transform FindTransform(Transform root, string path)
        {
            if (root == null || string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            var parts = path.Split('/');
            if (parts[0] != root.name)
            {
                return null;
            }

            var current = root;
            for (var index = 1; current != null && index < parts.Length; index++)
            {
                current = current.Find(parts[index]);
            }
            return current;
        }

        public static string GetTransformPath(Transform transform)
        {
            var parts = new List<string>();
            while (transform != null)
            {
                parts.Add(transform.name);
                transform = transform.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        public static IEnumerable<Transform> EnumerateArtTransforms(Transform root)
        {
            foreach (var zonePath in VillageArtVillageLayout.ArtZonePaths)
            {
                var art = FindTransform(root, zonePath + "/" + VillageArtVillageLayout.ArtRootName);
                if (art == null)
                {
                    continue;
                }

                foreach (var transform in art.GetComponentsInChildren<Transform>(true))
                {
                    yield return transform;
                }
            }
        }

        private static bool Approximately(Vector3 actual, Vector3 expected)
        {
            return (actual - expected).sqrMagnitude <= TransformPositionTolerance * TransformPositionTolerance;
        }

        private static bool Approximately(float actual, float expected)
        {
            return Mathf.Abs(actual - expected) <= TransformScaleTolerance;
        }

        private static bool ApproximatelyEuler(Vector3 actual, Vector3 expected)
        {
            return Mathf.Abs(Mathf.DeltaAngle(actual.x, expected.x)) <= TransformRotationTolerance &&
                   Mathf.Abs(Mathf.DeltaAngle(actual.y, expected.y)) <= TransformRotationTolerance &&
                   Mathf.Abs(Mathf.DeltaAngle(actual.z, expected.z)) <= TransformRotationTolerance;
        }

        private static bool ColorApproximately(Color actual, Color expected)
        {
            return Mathf.Abs(actual.r - expected.r) <= 0.002f &&
                   Mathf.Abs(actual.g - expected.g) <= 0.002f &&
                   Mathf.Abs(actual.b - expected.b) <= 0.002f &&
                   Mathf.Abs(actual.a - expected.a) <= 0.002f;
        }

        public static void RecordBuildEvidence(VillageArtBuildResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            var evidenceDirectory = VillageArtBuildManifest.EvidenceRoot;
            Directory.CreateDirectory(evidenceDirectory);
            var builder = new StringBuilder();
            builder.AppendLine("# Village Art Build Evidence");
            builder.AppendLine();
            builder.AppendLine($"- Recorded at: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
            builder.AppendLine("- Command: `Tools/Hearthvale/Build Art Village` / `VillageArtVillageBuilder.BuildAndRecordEvidence`");
            builder.AppendLine($"- Scene: `{result.ScenePath}`");
            builder.AppendLine($"- Objects before: {result.ObjectsBefore}");
            builder.AppendLine($"- Objects after: {result.ObjectsAfter}");
            builder.AppendLine($"- Prefabs created/reused: {result.PrefabsCreated}/{result.PrefabsReused}");
            builder.AppendLine($"- Primitives created/reused: {result.PrimitivesCreated}/{result.PrimitivesReused}");
            builder.AppendLine($"- Recognized legacy objects removed: {result.LegacyObjectsRemoved}");
            builder.AppendLine($"- Road colliders added: {result.RoadCollidersAdded}");
            builder.AppendLine($"- Safety boundary root created: {result.SafetyBoundaryRootCreated}");
            builder.AppendLine($"- Safety boundary segments created/reused: {result.SafetyBoundarySegmentsCreated}/{result.SafetyBoundarySegmentsReused}");
            builder.AppendLine($"- Safety boundary Colliders created: {result.SafetyBoundaryCollidersCreated}");
            builder.AppendLine($"- Material bindings updated: {result.MaterialsUpdated}");
            builder.AppendLine($"- Prefab transforms migrated: {result.PrefabTransformsMigrated}");
            builder.AppendLine($"- Lighting/camera updated: {result.LightingAndCameraUpdated}");
            builder.AppendLine($"- Snapshot before/after: `{result.SnapshotBefore}` / `{result.SnapshotAfter}`");
            builder.AppendLine($"- Already current: {result.AlreadyCurrent}");
            builder.AppendLine();
            builder.AppendLine("## Generated object paths");
            builder.AppendLine();
            foreach (var path in result.ObjectPaths ?? Array.Empty<string>())
            {
                builder.AppendLine($"- `{path}`");
            }

            File.WriteAllText(Path.Combine(evidenceDirectory, EvidenceFileName), builder.ToString(), new UTF8Encoding(false));
        }
    }
}

