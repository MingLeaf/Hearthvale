using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementLayoutDiagnostics
    {
        private const string DemoScenePath =
            VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.unity";
        private const string DemoFbxPath =
            VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.fbx";
        private const string OutputPath =
            "docs/evidence/phase1-village-scene-replacement/REPLACEMENT_SOURCE_LAYOUT.tsv";

        private static readonly string[] SemanticTokens =
        {
            "market", "farm", "smith", "forge", "tavern", "inn", "house", "home", "stable",
            "barn", "well", "stall", "shop", "table", "bench", "chair", "crate", "barrel",
            "bridge", "river", "water", "pond", "lake", "fire", "torch", "lantern", "fence",
            "wall", "rock", "tree", "wood", "saw", "anvil", "work", "mill", "dock", "boat"
        };

        public static void InspectFromCommandLine()
        {
            try
            {
                Inspect();
                Debug.Log("OCCA_REPLACEMENT_LAYOUT_DIAGNOSTICS_OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("OCCA_REPLACEMENT_LAYOUT_DIAGNOSTICS_FAILED");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                throw;
            }
        }

        public static void Inspect()
        {
            var scene = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Could not open author Demo Scene '{DemoScenePath}'.");
            }

            var fullScene = scene.GetRootGameObjects()
                .SingleOrDefault(root => root.name == "Full scene");
            if (fullScene == null)
            {
                throw new InvalidOperationException("Author Demo Scene must contain exactly one 'Full scene' root.");
            }

            var output = new List<string>
            {
                "row_kind\tdepth\tpath\tlocal_position\tlocal_euler\tworld_position\tnative_size\tbounds_center\tbounds_size\tactive_self\tcomponents"
            };
            var transforms = fullScene.GetComponentsInChildren<Transform>(true)
                .OrderBy(transform => GetPath(transform, fullScene.transform), StringComparer.Ordinal)
                .ToArray();

            foreach (var transform in transforms)
            {
                var renderer = transform.GetComponent<Renderer>();
                var colliders = transform.GetComponents<Collider>();
                var bounds = renderer == null ? default : renderer.bounds;
                output.Add(string.Join("\t", new[]
                {
                    "node",
                    GetDepth(transform, fullScene.transform).ToString(CultureInfo.InvariantCulture),
                    GetPath(transform, fullScene.transform),
                    FormatVector(transform.localPosition),
                    FormatVector(transform.localEulerAngles),
                    FormatVector(transform.position),
                    renderer == null ? string.Empty : FormatVector(renderer.localBounds.size),
                    renderer == null ? string.Empty : FormatVector(bounds.center),
                    renderer == null ? string.Empty : FormatVector(bounds.size),
                    transform.gameObject.activeSelf.ToString(),
                    string.Join("|", transform.GetComponents<Component>()
                        .Where(component => component != null)
                        .Select(component => component.GetType().Name))
                    +
                    (colliders.Length == 0
                        ? string.Empty
                        : "|COLLIDERS=" + string.Join("|", colliders.Select(DescribeCollider)))
                }));
            }

            var renderers = fullScene.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.enabled)
                .ToArray();
            var rendererBounds = Encapsulate(renderers.Select(renderer => renderer.bounds));
            var colliderBounds = Encapsulate(fullScene.GetComponentsInChildren<Collider>(true)
                .Select(collider => collider.bounds));
            var semantics = transforms
                .Where(transform => SemanticTokens.Any(token =>
                    transform.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0))
                .Select(transform => transform.name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            output.Add(Summary("fbx_guid", AssetDatabase.AssetPathToGUID(DemoFbxPath)));
            output.Add(Summary("scene_guid", AssetDatabase.AssetPathToGUID(DemoScenePath)));
            output.Add(Summary("transform_count", transforms.Length.ToString(CultureInfo.InvariantCulture)));
            output.Add(Summary("renderer_count", renderers.Length.ToString(CultureInfo.InvariantCulture)));
            output.Add(Summary("mesh_renderer_count", renderers.Count(renderer => renderer is MeshRenderer).ToString(CultureInfo.InvariantCulture)));
            output.Add(Summary("skinned_mesh_renderer_count", renderers.Count(renderer => renderer is SkinnedMeshRenderer).ToString(CultureInfo.InvariantCulture)));
            output.Add(Summary("collider_count", fullScene.GetComponentsInChildren<Collider>(true).Length.ToString(CultureInfo.InvariantCulture)));
            output.Add(Summary("mesh_collider_count", fullScene.GetComponentsInChildren<MeshCollider>(true).Length.ToString(CultureInfo.InvariantCulture)));
            output.Add(Summary("renderer_bounds_center", FormatVector(rendererBounds.center)));
            output.Add(Summary("renderer_bounds_size", FormatVector(rendererBounds.size)));
            output.Add(Summary("collider_bounds_center", FormatVector(colliderBounds.center)));
            output.Add(Summary("collider_bounds_size", FormatVector(colliderBounds.size)));
            output.Add(Summary("semantic_names", string.Join("|", semantics)));

            var fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? throw new InvalidOperationException("Output directory is invalid."));
            File.WriteAllLines(fullPath, output, new UTF8Encoding(false));
            Debug.Log(
                $"OCCA_REPLACEMENT_LAYOUT_DIAGNOSTICS_REPORT={fullPath}; " +
                $"transforms={transforms.Length}, renderers={renderers.Length}, colliders={fullScene.GetComponentsInChildren<Collider>(true).Length}, " +
                $"bounds={FormatVector(rendererBounds.size)}");
        }

        private static string Summary(string key, string value)
        {
            return $"summary\t\t{key}\t\t\t\t\t\t\t\t{value}";
        }

        private static string DescribeCollider(Collider collider)
        {
            return $"{collider.GetType().Name}(enabled={collider.enabled},trigger={collider.isTrigger},bounds={FormatVector(collider.bounds.size)})";
        }

        private static Bounds Encapsulate(IEnumerable<Bounds> bounds)
        {
            using var enumerator = bounds.GetEnumerator();
            if (!enumerator.MoveNext())
            {
                return default;
            }

            var result = enumerator.Current;
            while (enumerator.MoveNext())
            {
                result.Encapsulate(enumerator.Current);
            }

            return result;
        }

        private static int GetDepth(Transform transform, Transform root)
        {
            var depth = 0;
            for (var current = transform; current != null && current != root; current = current.parent)
            {
                depth++;
            }

            return depth;
        }

        private static string GetPath(Transform transform, Transform root)
        {
            var parts = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
                if (current == root)
                {
                    break;
                }
            }

            return string.Join("/", parts.ToArray());
        }

        private static string FormatVector(Vector3 value)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "({0:F4},{1:F4},{2:F4})",
                value.x,
                value.y,
                value.z);
        }
    }
}
