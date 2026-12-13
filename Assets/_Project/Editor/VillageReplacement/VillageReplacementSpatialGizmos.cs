using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    [InitializeOnLoad]
    public static class VillageReplacementSpatialGizmos
    {
        private const string PreferenceKey = "Hearthvale.VillageReplacement.SpatialGizmos";
        private const string MinimalPreferenceKey = "Hearthvale.VillageReplacement.MinimalEvidenceGizmos";
        private const string MenuPath = "Hearthvale/Village Replacement/Scene View/Layout Gizmos";
        private const string FocusMenuPath = "Hearthvale/Village Replacement/Scene View/Focus Acceptance Bounds";
        private const string MinimalEvidenceMenuPath = "Hearthvale/Village Replacement/Scene View/Minimal Evidence Gizmos";
        private const string FocusCollisionMenuPath = "Hearthvale/Village Replacement/Scene View/Focus Collision Bounds Top Down";
        private const float GroundPlaneHeight = 0.25f;
        private const float AnchorDiscRadius = 0.35f;
        private const float RequiredStandRadius = 1f;
        private const float FacingArrowLength = 1.35f;

        private static readonly Dictionary<string, Color> RegionColors = new Dictionary<string, Color>
        {
            { "Market", new Color(1f, 0.72f, 0.2f, 0.9f) },
            { "Farm", new Color(0.35f, 0.9f, 0.35f, 0.9f) },
            { "Smithy", new Color(1f, 0.45f, 0.2f, 0.9f) },
            { "Tavern", new Color(0.25f, 0.8f, 1f, 0.9f) },
            { "Residences", new Color(0.85f, 0.45f, 1f, 0.9f) },
            { "Woodland", new Color(0.15f, 0.65f, 0.3f, 0.9f) }
        };

        private static GUIStyle labelStyle;

        static VillageReplacementSpatialGizmos()
        {
            SceneView.duringSceneGui -= Draw;
            SceneView.duringSceneGui += Draw;
        }

        [MenuItem(MenuPath, false, 30)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(PreferenceKey, !EditorPrefs.GetBool(PreferenceKey, true));
            SceneView.RepaintAll();
        }

        [MenuItem(FocusMenuPath, false, 31)]
        private static void FocusAcceptanceBounds()
        {
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                sceneView = EditorWindow.GetWindow<SceneView>();
            }

            var focus = new Vector3(14f, 0f, -18f);
            sceneView.LookAt(focus, Quaternion.Euler(50f, 0f, 0f), 115f);
            sceneView.orthographic = false;
            sceneView.Repaint();
        }

        [MenuItem(MinimalEvidenceMenuPath, false, 32)]
        private static void UseMinimalEvidenceGizmos()
        {
            EditorPrefs.SetBool(PreferenceKey, true);
            EditorPrefs.SetBool(MinimalPreferenceKey, true);
            GizmoUtility.SetGizmoEnabled(typeof(Collider), false);
            GizmoUtility.SetGizmoEnabled(typeof(BoxCollider), false);
            GizmoUtility.SetGizmoEnabled(typeof(CapsuleCollider), false);
            GizmoUtility.SetGizmoEnabled(typeof(MeshCollider), false);
            GizmoUtility.SetGizmoEnabled(typeof(Camera), false);
            GizmoUtility.SetGizmoEnabled(typeof(Canvas), false);
            SceneView.RepaintAll();
        }

        [MenuItem(FocusCollisionMenuPath, false, 33)]
        private static void FocusCollisionBoundsTopDown()
        {
            UseMinimalEvidenceGizmos();
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                sceneView = EditorWindow.GetWindow<SceneView>();
            }

            sceneView.LookAt(new Vector3(14f, 0f, -18f), Quaternion.Euler(90f, 0f, 0f), 118f);
            sceneView.orthographic = true;
            sceneView.Repaint();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PreferenceKey, true));
            return true;
        }

        private static void Draw(SceneView sceneView)
        {
            if (!EditorPrefs.GetBool(PreferenceKey, true) || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var formalScene = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .FirstOrDefault(scene => scene.isLoaded &&
                    string.Equals(scene.path, VillageReplacementSpatialInstaller.FormalScenePath, System.StringComparison.Ordinal));
            if (!formalScene.IsValid())
            {
                return;
            }

            var villageRoot = formalScene.GetRootGameObjects()
                .FirstOrDefault(root => string.Equals(root.name, "Village", System.StringComparison.Ordinal));
            if (villageRoot == null)
            {
                return;
            }

            var root = villageRoot.transform;
            DrawRegions(root);
            DrawCollisionProxies(root);
            DrawSafetyBoundary(root);
            DrawPlayerSpawn(root);
            DrawAnchors(root);
        }

        private static void DrawRegions(Transform root)
        {
            foreach (var region in VillageReplacementSpatialInstaller.Regions)
            {
                var path = region.Name == "Woodland"
                    ? VillageReplacementSpatialInstaller.WoodlandPath
                    : VillageReplacementSpatialInstaller.LandmarksPath + "/" + region.Name;
                if (VillageReplacementSpatialInstaller.FindOptional(root, path) == null)
                {
                    continue;
                }

                var color = GetRegionColor(region.Name);
                var bounds = region.Bounds;
                var footprintY = GroundPlaneHeight;
                var footprint = new[]
                {
                    new Vector3(bounds.min.x, footprintY, bounds.min.z),
                    new Vector3(bounds.max.x, footprintY, bounds.min.z),
                    new Vector3(bounds.max.x, footprintY, bounds.max.z),
                    new Vector3(bounds.min.x, footprintY, bounds.max.z),
                    new Vector3(bounds.min.x, footprintY, bounds.min.z)
                };

                Handles.color = color;
                Handles.DrawWireCube(bounds.center, bounds.size);
                Handles.DrawAAPolyLine(3f, footprint);
                DrawLabel(
                    new Vector3(bounds.center.x, footprintY + 1.4f, bounds.center.z),
                    region.Name + "  X[" + bounds.min.x.ToString("F1") + "," + bounds.max.x.ToString("F1") + "] " +
                    "Z[" + bounds.min.z.ToString("F1") + "," + bounds.max.z.ToString("F1") + "]",
                    color);
            }
        }

        private static void DrawPlayerSpawn(Transform root)
        {
            var spawn = VillageReplacementSpatialInstaller.FindOptional(root, VillageReplacementSpatialInstaller.PlayerSpawnPath);
            if (spawn == null)
            {
                return;
            }

            var color = new Color(1f, 0.92f, 0.25f, 1f);
            Handles.color = color;
            Handles.DrawSolidDisc(spawn.position + Vector3.up * 0.06f, Vector3.up, 0.5f);
            Handles.DrawWireDisc(spawn.position + Vector3.up * 0.06f, Vector3.up, RequiredStandRadius);
            DrawArrow(spawn.position, spawn.forward, color, 1.8f);
            DrawLabel(spawn.position + Vector3.up * 1.5f, "PLAYER SPAWN", color);
        }

        private static void DrawCollisionProxies(Transform root)
        {
            var environmentPath = VillageReplacementSpatialInstaller.EnvironmentCollisionPath;
            var environment = VillageReplacementSpatialInstaller.FindOptional(root, environmentPath);
            if (environment != null)
            {
                foreach (var collider in environment.GetComponentsInChildren<Collider>(true))
                {
                    var path = GetPath(collider.transform, root);
                    var color = GetCollisionColor(path);
                    DrawCollider(collider, color, 0.25f);
                    var showLabel = !EditorPrefs.GetBool(MinimalPreferenceKey, false);
                    var label = collider.GetType().Name + " " + collider.name;
                    if (showLabel && (collider.transform.parent == null ||
                        !string.Equals(collider.transform.parent.name, "Ground", System.StringComparison.Ordinal)))
                    {
                        DrawLabel(collider.bounds.center + Vector3.up * (collider.bounds.extents.y + 0.35f), label, color);
                    }
                }
            }

            foreach (var area in VillageReplacementSpatialInstaller.Regions)
            {
                if (area.Name == "Woodland")
                {
                    continue;
                }

                var collision = VillageReplacementSpatialInstaller.FindOptional(
                    root,
                    VillageReplacementSpatialInstaller.GetCollisionPath(area.Name));
                if (collision == null)
                {
                    continue;
                }

                foreach (var collider in collision.GetComponentsInChildren<Collider>(true))
                {
                    DrawCollider(collider, GetCollisionColor(GetPath(collider.transform, root)), 0.25f);
                }
            }

            var woodland = VillageReplacementSpatialInstaller.FindOptional(root, VillageReplacementSpatialInstaller.WoodlandPath);
            var woodlandCollision = woodland == null ? null : woodland.Find("Collision");
            if (woodlandCollision != null)
            {
                foreach (var collider in woodlandCollision.GetComponentsInChildren<Collider>(true))
                {
                    DrawCollider(collider, GetCollisionColor(GetPath(collider.transform, root)), 0.25f);
                }
            }

            var author = VillageReplacementSpatialInstaller.FindOptional(root, VillageReplacementSpatialInstaller.FullScenePath);
            if (author != null)
            {
                var authorColliders = author.GetComponentsInChildren<Collider>(true);
                foreach (var collider in authorColliders)
                {
                    if (collider.enabled)
                    {
                        DrawCollider(collider, new Color(1f, 0.1f, 0.1f, 0.6f), 0f);
                    }
                }

                DrawLabel(
                    author.position + Vector3.up * 2f,
                    "AUTHOR COLLIDERS: " + authorColliders.Length + " (disabled unless red)",
                    new Color(0.55f, 0.55f, 0.55f, 0.9f));
            }
        }

        private static void DrawSafetyBoundary(Transform root)
        {
            var boundary = VillageReplacementSpatialInstaller.FindOptional(root, VillageReplacementSpatialInstaller.SafetyBoundaryPath);
            if (boundary == null)
            {
                return;
            }

            foreach (var collider in boundary.GetComponentsInChildren<BoxCollider>(true))
            {
                DrawCollider(collider, new Color(1f, 0.2f, 0.18f, 1f), 0.12f);
                DrawLabel(
                    collider.bounds.center + Vector3.up * (collider.bounds.extents.y + 0.35f),
                    "SAFETY " + collider.name,
                    new Color(1f, 0.2f, 0.18f, 1f));
            }
        }

        private static void DrawCollider(Collider collider, Color color, float expansion)
        {
            Handles.color = color;
            if (collider is BoxCollider box)
            {
                var center = box.transform.TransformPoint(box.center);
                var half = box.size * 0.5f;
                var corners = new[]
                {
                    center + box.transform.TransformVector(new Vector3(-half.x, -half.y, -half.z)),
                    center + box.transform.TransformVector(new Vector3(-half.x, -half.y, half.z)),
                    center + box.transform.TransformVector(new Vector3(half.x, -half.y, half.z)),
                    center + box.transform.TransformVector(new Vector3(half.x, -half.y, -half.z)),
                    center + box.transform.TransformVector(new Vector3(-half.x, half.y, -half.z)),
                    center + box.transform.TransformVector(new Vector3(-half.x, half.y, half.z)),
                    center + box.transform.TransformVector(new Vector3(half.x, half.y, half.z)),
                    center + box.transform.TransformVector(new Vector3(half.x, half.y, -half.z))
                };
                Handles.DrawAAPolyLine(2.5f, corners[0], corners[1], corners[2], corners[3], corners[0]);
                Handles.DrawAAPolyLine(2.5f, corners[4], corners[5], corners[6], corners[7], corners[4]);
                Handles.DrawAAPolyLine(2.5f, corners[0], corners[4], corners[3], corners[7], corners[2], corners[6], corners[5], corners[1]);
                return;
            }

            if (collider is CapsuleCollider capsule)
            {
                var axis = capsule.direction == 0 ? Vector3.right :
                    capsule.direction == 2 ? Vector3.forward : Vector3.up;
                var center = capsule.transform.TransformPoint(capsule.center);
                var start = center - capsule.transform.TransformVector(axis * (capsule.height * 0.5f - capsule.radius));
                var end = center + capsule.transform.TransformVector(axis * (capsule.height * 0.5f - capsule.radius));
                Handles.DrawWireDisc(start, axis, capsule.radius);
                Handles.DrawWireDisc(end, axis, capsule.radius);
                Handles.DrawAAPolyLine(2.5f, start, end);
                return;
            }

            var bounds = collider.bounds;
            bounds.Expand(expansion * 2f);
            Handles.DrawWireCube(bounds.center, bounds.size);
        }

        private static Color GetCollisionColor(string path)
        {
            if (path.Contains("/Ground", System.StringComparison.Ordinal) ||
                path.Contains("/Paths", System.StringComparison.Ordinal) ||
                path.Contains("/Bridges", System.StringComparison.Ordinal))
            {
                return new Color(0.2f, 0.95f, 0.35f, 0.95f);
            }

            if (path.Contains("/Water", System.StringComparison.Ordinal))
            {
                return new Color(0.2f, 0.55f, 1f, 0.95f);
            }

            return new Color(1f, 0.55f, 0.15f, 0.95f);
        }

        private static string GetPath(Transform transform, Transform root)
        {
            var parts = new List<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                parts.Add(current.name);
                if (current == root)
                {
                    break;
                }
            }

            parts.Reverse();
            return string.Join("/", parts);
        }

        private static void DrawAnchors(Transform root)
        {
            foreach (var anchor in VillageReplacementSpatialInstaller.Anchors)
            {
                var transform = VillageReplacementSpatialInstaller.FindOptional(
                    root,
                    VillageReplacementSpatialInstaller.GetAnchorPath(anchor));
                if (transform == null)
                {
                    continue;
                }

                var color = GetRegionColor(anchor.Area);
                Handles.color = color;
                Handles.DrawSolidDisc(transform.position + Vector3.up * 0.05f, Vector3.up, AnchorDiscRadius);
                Handles.DrawWireDisc(transform.position + Vector3.up * 0.05f, Vector3.up, RequiredStandRadius);
                DrawArrow(transform.position, transform.forward, color, FacingArrowLength);
                DrawLabel(transform.position + Vector3.up * 1.05f, anchor.Name, color);
            }
        }

        private static void DrawArrow(Vector3 origin, Vector3 forward, Color color, float length)
        {
            var direction = forward;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector3.forward;
            }

            direction.Normalize();
            var start = origin + Vector3.up * 0.12f;
            var tip = start + direction * length;
            var left = Quaternion.Euler(0f, 25f, 0f) * -direction * 0.3f + tip;
            var right = Quaternion.Euler(0f, -25f, 0f) * -direction * 0.3f + tip;

            Handles.color = color;
            Handles.DrawAAPolyLine(5f, start, tip);
            Handles.DrawAAPolyLine(4f, tip, left);
            Handles.DrawAAPolyLine(4f, tip, right);
        }

        private static void DrawLabel(Vector3 position, string text, Color color)
        {
            labelStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(4, 4, 2, 2)
            };
            labelStyle.normal.textColor = color;
            Handles.Label(position, text, labelStyle);
        }

        private static Color GetRegionColor(string area)
        {
            return RegionColors.TryGetValue(area, out var color) ? color : Color.white;
        }
    }
}
