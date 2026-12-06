using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageArt
{
    public static class VillageArtSceneInspector
    {
        private const string ScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string OutputPath = "docs/evidence/phase1-village-art-integration/FORMAL_SCENE_INSPECTION.tsv";

        [MenuItem("Tools/Hearthvale/Inspect Village Scene")]
        public static void DumpScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().Single();
            var builder = new StringBuilder();
            builder.AppendLine("path\tcomponents\tposition\trotation_euler\tscale\tmesh\tvertices\ttriangles\trenderer_bounds\tcollider_bounds\tmaterials");
            foreach (var transform in root.GetComponentsInChildren<Transform>(true).OrderBy(t => GetPath(t)))
            {
                var components = transform.GetComponents<Component>()
                    .Select(c => c == null ? "<Missing>" : c.GetType().Name)
                    .ToArray();
                var meshFilter = transform.GetComponent<MeshFilter>();
                var mesh = meshFilter == null ? null : meshFilter.sharedMesh;
                var renderer = transform.GetComponent<Renderer>();
                var collider = transform.GetComponent<Collider>();
                var materials = renderer == null
                    ? string.Empty
                    : string.Join(",", renderer.sharedMaterials.Select(m => m == null ? "<None>" : m.name));
                builder.Append(Escape(GetPath(transform))).Append('\t')
                    .Append(Escape(string.Join(",", components))).Append('\t')
                    .Append(Format(transform.position)).Append('\t')
                    .Append(Format(transform.eulerAngles)).Append('\t')
                    .Append(Format(transform.lossyScale)).Append('\t')
                    .Append(Escape(mesh == null ? string.Empty : mesh.name)).Append('\t')
                    .Append(mesh == null ? "0" : mesh.vertexCount.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(mesh == null ? "0" : (mesh.triangles.Length / 3).ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(renderer == null ? string.Empty : Format(renderer.bounds)).Append('\t')
                    .Append(collider == null ? string.Empty : Format(collider.bounds)).Append('\t')
                    .Append(Escape(materials)).AppendLine();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? ".");
            File.WriteAllText(OutputPath, builder.ToString(), new UTF8Encoding(false));
            Debug.Log($"Village scene inspection written to {OutputPath}");
        }

        private static string GetPath(Transform transform)
        {
            var segments = new System.Collections.Generic.List<string>();
            while (transform != null)
            {
                segments.Add(transform.name);
                transform = transform.parent;
            }
            segments.Reverse();
            return string.Join("/", segments);
        }

        private static string Format(Vector3 value)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:F3},{1:F3},{2:F3}", value.x, value.y, value.z);
        }

        private static string Format(Bounds bounds)
        {
            return string.Format(CultureInfo.InvariantCulture, "center({0:F3},{1:F3},{2:F3}) size({3:F3},{4:F3},{5:F3})",
                bounds.center.x, bounds.center.y, bounds.center.z, bounds.size.x, bounds.size.y, bounds.size.z);
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }
    }
}

