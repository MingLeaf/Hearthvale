using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtAssetInspector
    {
        private const string ThirdPartyRoot = "Assets/ThirdParty/Quaternius";
        private const string OutputPath = "docs/evidence/phase1-village-art-integration/IMPORTED_MODEL_BOUNDS.tsv";

        [MenuItem("Tools/Hearthvale/Inspect Imported Village Art")]
        public static void DumpModels()
        {
            var paths = AssetDatabase.FindAssets("t:Model", new[] { ThirdPartyRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path)
                .ToArray();
            var builder = new StringBuilder();
            builder.AppendLine("asset\tinstance_scale\tbounds_center\tbounds_size\tmeshes\tvertices\ttriangles\tmaterials\tsubmesh_materials");

            var tempRoot = new GameObject("__VillageArtInspection");
            try
            {
                foreach (var path in paths)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        builder.AppendLine($"{Escape(path)}\tMISSING_GAMEOBJECT\t\t\t\t0\t0\t\t");
                        continue;
                    }

                    var instance = UnityEngine.Object.Instantiate(prefab, tempRoot.transform);
                    instance.name = Path.GetFileNameWithoutExtension(path);
                    var renderers = instance.GetComponentsInChildren<Renderer>(true);
                    var meshes = renderers.SelectMany(r => r.sharedMaterials.Length == 0 ? Array.Empty<Mesh>() : r.sharedMaterials.Select(_ => r.GetComponent<MeshFilter>()?.sharedMesh)).Where(m => m != null).Distinct().ToArray();
                    var bounds = renderers.Length == 0 ? new Bounds() : renderers[0].bounds;
                    for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                    var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct().OrderBy(n => n).ToArray();
                    var submeshMaterials = renderers.SelectMany(r => r.sharedMaterials.Select((m, i) => $"{i}:{(m == null ? "<None>" : m.name)}")).Distinct().OrderBy(n => n).ToArray();
                    builder.Append(Escape(path)).Append('\t')
                        .Append(Format(prefab.transform.localScale)).Append('\t')
                        .Append(Format(bounds.center)).Append('\t')
                        .Append(Format(bounds.size)).Append('\t')
                        .Append(meshes.Length.ToString(CultureInfo.InvariantCulture)).Append('\t')
                        .Append(meshes.Sum(m => m.vertexCount).ToString(CultureInfo.InvariantCulture)).Append('\t')
                        .Append(meshes.Sum(m => m.triangles.Length / 3).ToString(CultureInfo.InvariantCulture)).Append('\t')
                        .Append(Escape(string.Join(",", materials))).Append('\t')
                        .Append(Escape(string.Join("|", submeshMaterials))).AppendLine();
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? ".");
            File.WriteAllText(OutputPath, builder.ToString(), new UTF8Encoding(false));
            Debug.Log($"Imported model inspection written to {OutputPath}");
        }

        private static string Format(Vector3 value) => string.Format(CultureInfo.InvariantCulture, "{0:F3},{1:F3},{2:F3}", value.x, value.y, value.z);
        private static string Escape(string value) => (value ?? string.Empty).Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
    }
}
