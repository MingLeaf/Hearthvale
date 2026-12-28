using System;
using System.Collections.Generic;
using System.Text;
using Hearthvale.Agents;
using Hearthvale.Presentation.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Editor.Navigation
{
    /// <summary>
    /// Editor-only Scene view overlay for anchor placement visualization.
    /// Shows baked NavMesh triangles (translucent blue), 21 anchor labels with
    /// standing-check pass/fail colour, and enabled manual BoxCollider outlines.
    /// Does not modify the scene, runtime code, or any asset.
    /// </summary>
    public static class AnchorPlacementOverlay
    {
        private static bool _enabled;
        private static bool _showBuildingColliders = true;
        private static NavMeshData _navMeshData;
        private static NavMeshDataInstance _navMeshInstance;
        private static Mesh _navMeshPreview;
        private static readonly Dictionary<string, bool> AnchorResults = new();
        private static readonly List<(Vector3 pos, bool pass, string id)> AnchorInfo = new();
        private static NpcNavigationSpaceValidator _spaceValidator;
        private static NpcNavigationConfig _config;

        private static readonly (string Path, string Id)[] AnchorPaths =
        {
            ("Village/Landmarks/Farm/Anchors/FarmHouseEntrance", "house_entrance"),
            ("Village/Landmarks/Farm/Anchors/FarmStableEntrance", "stable_entrance"),
            ("Village/Landmarks/Farm/Anchors/FarmFieldWork", "field_work"),
            ("Village/Landmarks/Market/Anchors/MarketBonfire", "bonfire"),
            ("Village/Landmarks/Market/Anchors/MarketStall01", "stall_01"),
            ("Village/Landmarks/Market/Anchors/MarketStall02", "stall_02"),
            ("Village/Landmarks/Market/Anchors/MarketStall03", "stall_03"),
            ("Village/Landmarks/Market/Anchors/MarketStall04", "stall_04"),
            ("Village/Landmarks/Market/Anchors/MarketWell", "well"),
            ("Village/Landmarks/Residences/Anchors/ResidenceEntranceA", "east_a"),
            ("Village/Landmarks/Residences/Anchors/ResidenceEntranceB", "east_b"),
            ("Village/Landmarks/Residences/Anchors/ResidenceEntranceC", "east_c"),
            ("Village/Landmarks/Smithy/Anchors/SmithyAnvilWork", "anvil_work"),
            ("Village/Landmarks/Smithy/Anchors/SmithyEntrance", "smithy_ent"),
            ("Village/Landmarks/Smithy/Anchors/SmithyWorkbenchWork", "workbench"),
            ("Village/Landmarks/Tavern/Anchors/TavernEntrance", "tavern_ent"),
            ("Village/Landmarks/Tavern/Anchors/TavernTable01", "seating_01"),
            ("Village/Landmarks/Tavern/Anchors/TavernTable02", "seating_02"),
            ("Village/Environment/Woodland/Anchors/WoodlandEdgeWork", "edge_work"),
            ("Village/Landmarks/Tavern/Anchors/TavernKeeperPost", "keeper_post"),
            ("Village/Landmarks/Tavern/Anchors/TavernKeeperDoor", "keeper_door"),
        };

        private const string NavMeshAssetPath = "Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset";

        [MenuItem("Hearthvale/Debug/Show Anchor Placement Overlay", priority = 9000)]
        private static void Toggle()
        {
            _enabled = !_enabled;
            if (_enabled)
            {
                Refresh();
                SceneView.duringSceneGui -= OnSceneGUI;
                SceneView.duringSceneGui += OnSceneGUI;
            }
            else
            {
                SceneView.duringSceneGui -= OnSceneGUI;
                ReleasePreview();
            }

            SceneView.RepaintAll();
            Debug.Log("[AnchorPlacementOverlay] " + (_enabled ? "ENABLED" : "DISABLED"));
        }

        [MenuItem("Hearthvale/Debug/Show Anchor Placement Overlay", true, 9000)]
        private static bool ToggleValidate()
        {
            return true;
        }

        private static void Refresh()
        {
            ReleasePreview();
            _navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath);
            if (_navMeshData == null)
            {
                Debug.LogWarning("[AnchorPlacementOverlay] NavMeshData not found at " + NavMeshAssetPath);
                return;
            }

            // Add to runtime for Scene view visibility (editor only, removed on disable)
            _navMeshInstance = NavMesh.AddNavMeshData(_navMeshData);

            BuildNavMeshPreviewMesh();
            EvaluateAnchors();
        }

        private static void ReleasePreview()
        {
            if (_navMeshInstance.valid)
            {
                _navMeshInstance.Remove();
                _navMeshInstance = default;
            }

            if (_navMeshPreview != null)
            {
                UnityEngine.Object.DestroyImmediate(_navMeshPreview);
                _navMeshPreview = null;
            }

            AnchorInfo.Clear();
            AnchorResults.Clear();
            _navMeshData = null;
        }

        private static void BuildNavMeshPreviewMesh()
        {
            var triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.indices.Length == 0)
            {
                Debug.LogWarning("[AnchorPlacementOverlay] NavMesh triangulation is empty.");
                return;
            }

            var vertices = new Vector3[triangulation.vertices.Length];
            Array.Copy(triangulation.vertices, vertices, triangulation.vertices.Length);
            var triangles = new int[triangulation.indices.Length];
            Array.Copy(triangulation.indices, triangles, triangulation.indices.Length);

            if (_navMeshPreview != null)
            {
                UnityEngine.Object.DestroyImmediate(_navMeshPreview);
            }

            _navMeshPreview = new Mesh { vertices = vertices, triangles = triangles };
            _navMeshPreview.RecalculateNormals();
        }

        private static void EvaluateAnchors()
        {
            AnchorInfo.Clear();
            AnchorResults.Clear();

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().Length > 0 ? scene.GetRootGameObjects()[0].transform : null;
            if (root == null || !string.Equals(root.name, "Village", StringComparison.Ordinal))
            {
                return;
            }

            if (_config == null)
            {
                _config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(
                    "Assets/_Project/Configs/NpcNavigationConfig.asset");
            }

            if (_spaceValidator == null)
            {
                _spaceValidator = new NpcNavigationSpaceValidator();
            }

            foreach (var (path, id) in AnchorPaths)
            {
                var t = FindRecursive(root, path);
                if (t == null)
                {
                    AnchorInfo.Add((Vector3.zero, false, id + " [NOT FOUND]"));
                    AnchorResults[id] = false;
                    continue;
                }

                var pos = t.position;
                var pass = _config != null && _spaceValidator.TryEvaluateStanding(pos, _config, out var standing);
                AnchorInfo.Add((pos, pass, id));
                AnchorResults[id] = pass;
            }
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            if (!_enabled) return;
            if (_navMeshPreview == null) return;

            // Draw NavMesh triangles (translucent blue)
            var prevColor = Handles.color;
            Handles.color = new Color(0.2f, 0.4f, 1.0f, 0.15f);
            var meshFilter = _navMeshPreview;
            if (meshFilter != null)
            {
                var tris = meshFilter.triangles;
                var verts = meshFilter.vertices;
                for (var i = 0; i + 2 < tris.Length; i += 3)
                {
                    var a = verts[tris[i]];
                    var b = verts[tris[i + 1]];
                    var c = verts[tris[i + 2]];
                    Handles.DrawAAConvexPolygon(a, b, c);
                }
            }

            // Draw building collider outlines (optional)
            if (_showBuildingColliders)
            {
                Handles.color = new Color(0.2f, 1f, 0.4f, 0.7f);
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                var root = scene.GetRootGameObjects().Length > 0 ? scene.GetRootGameObjects()[0].transform : null;
                if (root != null)
                {
                    var collisionRoot = root.Find("Landmarks");
                    if (collisionRoot != null)
                    {
                        foreach (var box in collisionRoot.GetComponentsInChildren<BoxCollider>(true))
                        {
                            if (!box.enabled || box.isTrigger) continue;
                            var half = box.size * 0.5f;
                            var points = new Vector3[8];
                            for (var i = 0; i < 8; i++)
                            {
                                var local = box.center + new Vector3(
                                    (i & 1) == 0 ? -half.x : half.x,
                                    (i & 2) == 0 ? -half.y : half.y,
                                    (i & 4) == 0 ? -half.z : half.z);
                                points[i] = box.transform.TransformPoint(local);
                            }

                            var edges = new[] { 0, 1, 0, 2, 0, 4, 1, 3, 1, 5, 2, 3, 2, 6, 3, 7, 4, 5, 4, 6, 5, 7, 6, 7 };
                            var segments = new Vector3[edges.Length];
                            for (var i = 0; i < edges.Length; i++)
                            {
                                segments[i] = points[edges[i]];
                            }

                            Handles.DrawLines(segments);
                        }
                    }
                }
            }

            // Draw anchor labels
            foreach (var (pos, pass, id) in AnchorInfo)
            {
                var color = pass ? Color.green : Color.red;
                Handles.color = color;
                var size = pass ? 0.3f : 0.5f;
                Handles.DrawWireDisc(pos + Vector3.up * 0.1f, Vector3.up, size);
                Handles.DrawWireDisc(pos + Vector3.up * 0.3f, Vector3.up, size * 0.7f);

                var label = id + "\n" + (pass ? "PASS" : "FAIL") + "\n(" +
                    pos.x.ToString("F1") + ", " + pos.y.ToString("F2") + ", " + pos.z.ToString("F1") + ")";
                var labelStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    normal = { textColor = color },
                    fontSize = 11
                };
                Handles.Label(pos + Vector3.up * 0.6f, label, labelStyle);
            }

            Handles.color = prevColor;
        }

        private static Transform FindRecursive(Transform root, string path)
        {
            var parts = path.Split('/');
            if (!string.Equals(root.name, parts[0], StringComparison.Ordinal)) return null;
            var current = root;
            for (var i = 1; i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
                if (current == null) return null;
            }
            return current;
        }
    }
}
