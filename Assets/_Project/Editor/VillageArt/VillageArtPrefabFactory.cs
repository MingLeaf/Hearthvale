using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtPrefabFactory
    {
        public const string VisualRootName = "Visual";
        public const string CollisionRootName = "Collision";
        public const string AnchorsRootName = "Anchors";
        public const string EntranceAnchorName = "Entrance";
        public const string WorkAnchorName = "Work";
        public const string InteractionAnchorName = "Interaction";

        private const string OwnedMarkerPrefix = "Hearthvale.VillageArt.PrefabFactory.";
        private const string OwnedMarkerVersion = "v2";
        private const string ExcludedModelName = "House_4";
        private const float AnchorHeight = 0.05f;
        private const float AnchorStandOff = 2.25f;

        private static readonly HashSet<string> NoColliderModels = new HashSet<string>(StringComparer.Ordinal)
        {
            "Bag_Open", "Bags", "Bottle_1", "Mug", "Pebble_Round_1", "Fern_1",
            "Flower_3_Group", "Flower_4_Group", "Grass_Common_Tall", "Grass_Wispy_Tall"
        };

        private static readonly HashSet<string> TreeModels = new HashSet<string>(
            VillageArtBuildManifest.TreePrefabNames, StringComparer.Ordinal);

        private static readonly HashSet<string> BuildingModels = new HashSet<string>(
            VillageArtBuildManifest.BuildingPrefabNames, StringComparer.Ordinal);

        private static readonly HashSet<string> WorkAnchoredModels = new HashSet<string>(StringComparer.Ordinal)
        {
            "Anvil", "Workbench"
        };

        private static readonly HashSet<string> InteractionAnchoredModels = new HashSet<string>(StringComparer.Ordinal)
        {
            "MarketStand_1", "MarketStand_2", "Well", "Bonfire_Lit", "Table_Large"
        };

        [MenuItem("Tools/Hearthvale/Build Village Art Prefabs")]
        public static void RebuildAll()
        {
            EnsureAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static string[] EnsureAll()
        {
            var definitions = VillageArtBuildManifest.Models
                .Where(model => !string.Equals(model.PrefabName, ExcludedModelName, StringComparison.Ordinal))
                .ToArray();

            ValidatePrerequisites(definitions);
            EnsureFolder(VillageArtBuildManifest.PrefabRoot);

            var owned = new List<string>();
            foreach (var definition in definitions)
            {
                var result = EnsurePrefab(definition);
                owned.Add(definition.PrefabName + ":" + result);
            }

            AssetDatabase.SaveAssets();
            return owned.ToArray();
        }

        public static bool IsExcludedModel(string prefabName)
        {
            return string.Equals(prefabName, ExcludedModelName, StringComparison.Ordinal);
        }

        private static void ValidatePrerequisites(IEnumerable<VillageArtModelDefinition> definitions)
        {
            var errors = new List<string>();
            foreach (var definition in definitions)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(definition.AssetPath);
                if (model == null)
                {
                    errors.Add($"Approved model is missing or cannot be loaded: {definition.AssetPath}");
                    continue;
                }

                var prefabPath = VillageArtBuildManifest.PrefabAssetPath(definition.PrefabName);
                var importer = AssetImporter.GetAtPath(prefabPath);
                if (importer != null && !importer.userData.StartsWith(OwnedMarkerPrefix, StringComparison.Ordinal))
                {
                    errors.Add($"Existing Prefab is not owned by VillageArtPrefabFactory and will not be overwritten: {prefabPath}");
                }
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(
                VillageArtBuildManifest.MaterialAssetPath("Wood"));
            if (material == null)
            {
                errors.Add($"Required material set is incomplete. Run Configure Village Art Materials first: {VillageArtBuildManifest.MaterialRoot}");
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Village art Prefab preflight failed:\n" + string.Join("\n", errors));
            }
        }

        private static string EnsurePrefab(VillageArtModelDefinition definition)
        {
            var prefabPath = VillageArtBuildManifest.PrefabAssetPath(definition.PrefabName);
            var expectedState = ComputeExpectedState(definition);
            var importer = AssetImporter.GetAtPath(prefabPath);
            if (importer != null)
            {
                var expectedUserData = OwnedMarkerPrefix + expectedState;
                if (string.Equals(importer.userData, expectedUserData, StringComparison.Ordinal))
                {
                    var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (existing != null && ValidatePrefabHierarchy(existing, definition, out _))
                    {
                        return "unchanged";
                    }
                }
            }

            var root = new GameObject(definition.PrefabName);
            GameObject prefabAsset = null;
            try
            {
                var visual = new GameObject(VisualRootName);
                visual.transform.SetParent(root.transform, false);
                var collision = new GameObject(CollisionRootName);
                collision.transform.SetParent(root.transform, false);
                var anchors = new GameObject(AnchorsRootName);
                anchors.transform.SetParent(root.transform, false);

                var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(definition.AssetPath);
                var modelInstance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
                if (modelInstance == null)
                {
                    throw new InvalidOperationException($"Unable to instantiate model for Prefab creation: {definition.AssetPath}");
                }

                modelInstance.name = "Model";
                modelInstance.transform.SetParent(visual.transform, false);
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one * definition.PrefabScale;

                AssignProjectMaterials(modelInstance, definition.AssetPath);
                var bounds = ComputeRendererBounds(root.transform);
                CenterAndGroundVisual(modelInstance, bounds, definition.PrefabScale);
                Physics.SyncTransforms();
                bounds = ComputeRendererBounds(root.transform);

                CreateCollision(definition, collision.transform, bounds);
                CreateAnchors(definition, anchors.transform, bounds);

                prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (prefabAsset == null)
                {
                    throw new InvalidOperationException($"Prefab save failed: {prefabPath}");
                }

                var createdImporter = AssetImporter.GetAtPath(prefabPath);
                if (createdImporter == null)
                {
                    throw new InvalidOperationException($"Prefab importer is unavailable after save: {prefabPath}");
                }

                createdImporter.userData = OwnedMarkerPrefix + expectedState;
                createdImporter.SaveAndReimport();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (prefabAsset != null)
                {
                    UnityEngine.Object.DestroyImmediate(prefabAsset);
                }
            }

            return importer == null ? "created" : "rebuilt";
        }

        private static void AssignProjectMaterials(GameObject modelInstance, string assetPath)
        {
            foreach (var renderer in modelInstance.GetComponentsInChildren<Renderer>(true))
            {
                var sourceMaterials = renderer.sharedMaterials;
                var targetMaterials = new Material[sourceMaterials.Length];
                for (var index = 0; index < sourceMaterials.Length; index++)
                {
                    var source = sourceMaterials[index];
                    if (source == null)
                    {
                        throw new InvalidOperationException($"Model renderer has an empty material slot: {assetPath} / {GetPath(renderer.transform)}");
                    }

                    targetMaterials[index] = VillageArtMaterialFactory.ResolveSourceMaterial(source.name, null);
                }

                renderer.sharedMaterials = targetMaterials;
            }
        }

        private static void CenterAndGroundVisual(GameObject modelInstance, Bounds bounds, float prefabScale)
        {
            var offset = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            modelInstance.transform.localPosition += offset;
            if (prefabScale <= 0f)
            {
                throw new InvalidOperationException($"Invalid Prefab scale for {modelInstance.name}: {prefabScale}");
            }
        }

        private static void CreateCollision(VillageArtModelDefinition definition, Transform collisionRoot, Bounds bounds)
        {
            if (NoColliderModels.Contains(definition.PrefabName))
            {
                return;
            }

            if (TreeModels.Contains(definition.PrefabName))
            {
                var radius = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * 0.065f, 0.22f, 0.38f);
                var height = Mathf.Clamp(bounds.size.y * 0.55f, 3.5f, 5.2f);
                var capsule = collisionRoot.gameObject.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(bounds.center.x, height * 0.5f, bounds.center.z);
                capsule.radius = radius;
                capsule.height = height;
                capsule.direction = 1;
                return;
            }

            var box = collisionRoot.gameObject.AddComponent<BoxCollider>();
            var width = bounds.size.x;
            var depth = bounds.size.z;
            var heightValue = bounds.size.y;
            if (BuildingModels.Contains(definition.PrefabName))
            {
                width *= 0.92f;
                depth *= 0.92f;
            }
            else if (definition.PrefabName == "Fence")
            {
                width = Mathf.Max(width, 0.06f);
                depth = Mathf.Max(depth, 0.06f);
            }
            else if (definition.PrefabName == "Pebble_Round_1")
            {
                return;
            }

            box.center = new Vector3(bounds.center.x, Mathf.Max(heightValue * 0.5f, 0.05f), bounds.center.z);
            box.size = new Vector3(Mathf.Max(width, 0.08f), Mathf.Max(heightValue, 0.08f), Mathf.Max(depth, 0.08f));
        }

        private static void CreateAnchors(VillageArtModelDefinition definition, Transform anchorsRoot, Bounds bounds)
        {
            if (BuildingModels.Contains(definition.PrefabName))
            {
                var entrance = CreateAnchor(anchorsRoot, EntranceAnchorName,
                    new Vector3(bounds.center.x, AnchorHeight, bounds.min.z - AnchorStandOff),
                    Vector3.forward);
                entrance.localRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }

            if (WorkAnchoredModels.Contains(definition.PrefabName))
            {
                CreateFacingAnchor(anchorsRoot, WorkAnchorName, bounds);
            }

            if (InteractionAnchoredModels.Contains(definition.PrefabName))
            {
                CreateFacingAnchor(anchorsRoot, InteractionAnchorName, bounds);
            }
        }

        private static Transform CreateFacingAnchor(Transform anchorsRoot, string name, Bounds bounds)
        {
            var anchor = CreateAnchor(anchorsRoot, name,
                new Vector3(bounds.center.x, AnchorHeight, bounds.min.z - AnchorStandOff),
                Vector3.forward);
            anchor.localRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            return anchor;
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 localPosition, Vector3 forward)
        {
            var anchor = new GameObject(name);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = localPosition;
            anchor.transform.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            anchor.transform.localScale = Vector3.one;
            return anchor.transform;
        }

        public static bool ValidatePrefabHierarchy(GameObject prefab, VillageArtModelDefinition definition, out string error)
        {
            var errors = new List<string>();
            if (!string.Equals(prefab.name, definition.PrefabName, StringComparison.Ordinal))
            {
                errors.Add($"Prefab root name mismatch: expected {definition.PrefabName}, actual {prefab.name}");
            }

            var visual = prefab.transform.Find(VisualRootName);
            var collision = prefab.transform.Find(CollisionRootName);
            var anchors = prefab.transform.Find(AnchorsRootName);
            if (visual == null) errors.Add($"Missing child: {VisualRootName}");
            if (collision == null) errors.Add($"Missing child: {CollisionRootName}");
            if (anchors == null) errors.Add($"Missing child: {AnchorsRootName}");

            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                errors.Add("Visual hierarchy contains no Renderer");
            }

            if (visual != null && renderers.Any(renderer => !renderer.transform.IsChildOf(visual)))
            {
                errors.Add("Renderer exists outside Visual hierarchy");
            }

            if (collision != null)
            {
                if (collision.GetComponentsInChildren<Renderer>(true).Length != 0)
                {
                    errors.Add("Collision hierarchy contains a Renderer");
                }

                var colliders = collision.GetComponents<Collider>();
                var expectedCollider = !NoColliderModels.Contains(definition.PrefabName);
                if (expectedCollider && colliders.Length == 0)
                {
                    errors.Add("Expected a basic Collider on Collision root");
                }

                if (!expectedCollider && colliders.Length != 0)
                {
                    errors.Add("Decorative or small model unexpectedly has a traversal Collider");
                }
            }

            if (anchors != null)
            {
                if (anchors.GetComponentsInChildren<Renderer>(true).Length != 0 ||
                    anchors.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    anchors.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                {
                    errors.Add("Anchors hierarchy must contain only empty Transform objects");
                }

                var expectedAnchorNames = GetExpectedAnchorNames(definition.PrefabName);
                var actualAnchorNames = anchors.Cast<Transform>().Select(child => child.name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
                if (!actualAnchorNames.SequenceEqual(expectedAnchorNames, StringComparer.Ordinal))
                {
                    errors.Add($"Anchor set mismatch: expected [{string.Join(",", expectedAnchorNames)}], actual [{string.Join(",", actualAnchorNames)}]");
                }

                foreach (var anchor in anchors.Cast<Transform>())
                {
                    if (anchor.childCount != 0 || anchor.GetComponents<Component>().Length != 1)
                    {
                        errors.Add($"Anchor must be a transform-only leaf: {GetPath(anchor)}");
                    }

                    if (anchor.localScale != Vector3.one)
                    {
                        errors.Add($"Anchor scale must remain 1: {GetPath(anchor)}");
                    }
                }
            }

            if (prefab.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
            {
                errors.Add("Prefab must not contain MonoBehaviours or future gameplay scripts");
            }

            error = errors.Count == 0 ? string.Empty : string.Join("; ", errors);
            return errors.Count == 0;
        }

        private static string[] GetExpectedAnchorNames(string prefabName)
        {
            var names = new List<string>();
            if (BuildingModels.Contains(prefabName)) names.Add(EntranceAnchorName);
            if (WorkAnchoredModels.Contains(prefabName)) names.Add(WorkAnchorName);
            if (InteractionAnchoredModels.Contains(prefabName)) names.Add(InteractionAnchorName);
            return names.OrderBy(name => name, StringComparer.Ordinal).ToArray();
        }

        private static Bounds ComputeRendererBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException($"No Renderer found while measuring Prefab: {GetPath(root)}");
            }

            var bounds = renderers[0].bounds;
            for (var index = 1; index < renderers.Length; index++)
            {
                bounds.Encapsulate(renderers[index].bounds);
            }

            return bounds;
        }

        public static bool IsOwnedPrefabAsset(GameObject prefab, string prefabName)
        {
            if (prefab == null || string.IsNullOrWhiteSpace(prefabName))
            {
                return false;
            }

            VillageArtModelDefinition definition;
            try
            {
                definition = VillageArtBuildManifest.GetModel(prefabName);
            }
            catch (InvalidOperationException)
            {
                return false;
            }

            var expectedPath = VillageArtBuildManifest.PrefabAssetPath(prefabName);
            if (!string.Equals(AssetDatabase.GetAssetPath(prefab), expectedPath, StringComparison.Ordinal))
            {
                return false;
            }

            var importer = AssetImporter.GetAtPath(expectedPath);
            if (importer == null || !importer.userData.StartsWith(OwnedMarkerPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            return ValidatePrefabHierarchy(prefab, definition, out _);
        }
        private static string ComputeExpectedState(VillageArtModelDefinition definition)
        {
            var sourceGuid = AssetDatabase.AssetPathToGUID(definition.AssetPath);
            var raw = string.Join("|", OwnedMarkerVersion, sourceGuid, definition.PrefabScale.ToString("F4"));
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                return OwnedMarkerVersion + "." + BitConverter.ToString(hash).Replace("-", string.Empty).Substring(0, 16);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = path.Substring(0, path.LastIndexOf('/'));
            var name = path.Substring(path.LastIndexOf('/') + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static string GetPath(Transform transform)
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
    }
}

