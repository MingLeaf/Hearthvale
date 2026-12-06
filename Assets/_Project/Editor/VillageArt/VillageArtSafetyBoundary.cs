using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    public sealed class VillageArtSafetyBoundarySegment
    {
        internal VillageArtSafetyBoundarySegment(string name, Vector3 center, Vector3 size)
        {
            Name = name;
            Center = center;
            Size = size;
        }

        public string Name { get; }
        public string Path => VillageArtSafetyBoundary.RootPath + "/" + Name;
        public Vector3 Center { get; }
        public Vector3 Size { get; }
    }

    public static class VillageArtSafetyBoundary
    {
        public const string RootName = "SafetyBoundary";
        public const string RootPath = "Village/Environment/SafetyBoundary";
        public const float WallThickness = 2f;
        public const float WallHeight = 10f;
        public const float CornerExtension = 2f;
        public const float MeasurementTolerance = 0.01f;

        public static readonly string[] SegmentNames =
        {
            "HV_Boundary_North",
            "HV_Boundary_East",
            "HV_Boundary_South",
            "HV_Boundary_West"
        };

        public static readonly StaticEditorFlags RequiredStaticFlags =
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccludeeStatic |
            StaticEditorFlags.ReflectionProbeStatic;

        public static IReadOnlyList<VillageArtSafetyBoundarySegment> GetSegments(Bounds groundBounds)
        {
            var y = groundBounds.max.y + WallHeight * 0.5f;
            var xLength = groundBounds.size.x + CornerExtension * 2f;
            var zLength = groundBounds.size.z + CornerExtension * 2f;
            return new[]
            {
                new VillageArtSafetyBoundarySegment(
                    SegmentNames[0],
                    new Vector3(groundBounds.center.x, y, groundBounds.max.z + WallThickness * 0.5f),
                    new Vector3(xLength, WallHeight, WallThickness)),
                new VillageArtSafetyBoundarySegment(
                    SegmentNames[1],
                    new Vector3(groundBounds.max.x + WallThickness * 0.5f, y, groundBounds.center.z),
                    new Vector3(WallThickness, WallHeight, zLength)),
                new VillageArtSafetyBoundarySegment(
                    SegmentNames[2],
                    new Vector3(groundBounds.center.x, y, groundBounds.min.z - WallThickness * 0.5f),
                    new Vector3(xLength, WallHeight, WallThickness)),
                new VillageArtSafetyBoundarySegment(
                    SegmentNames[3],
                    new Vector3(groundBounds.min.x - WallThickness * 0.5f, y, groundBounds.center.z),
                    new Vector3(WallThickness, WallHeight, zLength))
            };
        }

        public static string GetSegmentPath(string segmentName)
        {
            return RootPath + "/" + segmentName;
        }

        public static bool TryGetGroundBounds(Transform villageRoot, ICollection<string> errors, out Bounds bounds)
        {
            bounds = default;
            var ground = VillageArtVillageBuilder.FindTransform(villageRoot, "Village/Environment/Ground");
            if (ground == null)
            {
                errors.Add("Safety boundary cannot resolve Village/Environment/Ground.");
                return false;
            }

            var colliders = ground.GetComponents<BoxCollider>()
                .Where(collider => collider.enabled && !collider.isTrigger)
                .ToArray();
            if (colliders.Length != 1)
            {
                errors.Add($"Safety boundary requires exactly one enabled non-trigger Ground BoxCollider; actual={colliders.Length}");
                return false;
            }

            bounds = colliders[0].bounds;
            if (bounds.size.x <= MeasurementTolerance || bounds.size.z <= MeasurementTolerance)
            {
                errors.Add($"Safety boundary Ground BoxCollider has invalid planar size: {bounds.size:F3}");
                return false;
            }

            return true;
        }

        public static bool IsPartOfPrefabInstance(GameObject gameObject)
        {
            return gameObject != null && PrefabUtility.IsPartOfPrefabInstance(gameObject);
        }

        public static bool HasExactStaticFlags(GameObject gameObject)
        {
            return gameObject != null && GameObjectUtility.GetStaticEditorFlags(gameObject) == RequiredStaticFlags;
        }

        public static bool HasOnlyTransform(GameObject gameObject, out string componentSummary)
        {
            componentSummary = DescribeComponents(gameObject);
            var components = gameObject == null ? Array.Empty<Component>() : gameObject.GetComponents<Component>();
            return components.Length == 1 && components[0] is Transform;
        }

        public static bool TryGetOnlyBoxCollider(
            GameObject gameObject,
            bool allowMissingCollider,
            out BoxCollider collider,
            out string error)
        {
            collider = null;
            error = string.Empty;
            var components = gameObject == null ? Array.Empty<Component>() : gameObject.GetComponents<Component>();
            if (allowMissingCollider && components.Length == 1 && components[0] is Transform)
            {
                return true;
            }

            if (components.Length != 2 || !(components[0] is Transform) || !(components[1] is BoxCollider))
            {
                error = $"expected only Transform and BoxCollider; actual={DescribeComponents(gameObject)}";
                return false;
            }

            collider = (BoxCollider)components[1];
            return true;
        }

        public static bool HasLocalIdentity(Transform transform)
        {
            return transform != null &&
                   Approximately(transform.localPosition, Vector3.zero) &&
                   ApproximatelyEuler(transform.localEulerAngles, Vector3.zero) &&
                   Approximately(transform.localScale, Vector3.one);
        }

        public static bool IsInside(Bounds interior, Bounds candidate)
        {
            return candidate.min.x >= interior.min.x - MeasurementTolerance &&
                   candidate.max.x <= interior.max.x + MeasurementTolerance &&
                   candidate.min.z >= interior.min.z - MeasurementTolerance &&
                   candidate.max.z <= interior.max.z + MeasurementTolerance;
        }

        public static bool ContainsPoint(Bounds interior, Vector3 point)
        {
            return point.x >= interior.min.x - MeasurementTolerance &&
                   point.x <= interior.max.x + MeasurementTolerance &&
                   point.z >= interior.min.z - MeasurementTolerance &&
                   point.z <= interior.max.z + MeasurementTolerance;
        }

        public static bool OverlapsAtCorner(Bounds first, Bounds second)
        {
            var overlapX = Mathf.Min(first.max.x, second.max.x) - Mathf.Max(first.min.x, second.min.x);
            var overlapZ = Mathf.Min(first.max.z, second.max.z) - Mathf.Max(first.min.z, second.min.z);
            return overlapX >= MeasurementTolerance && overlapZ >= MeasurementTolerance;
        }

        public static void Validate(Transform villageRoot, ICollection<string> errors, out int colliderCount)
        {
            colliderCount = 0;
            if (!TryGetGroundBounds(villageRoot, errors, out var groundBounds))
            {
                return;
            }

            var environment = VillageArtVillageBuilder.FindTransform(villageRoot, "Village/Environment");
            if (environment == null)
            {
                errors.Add("Safety boundary cannot resolve Village/Environment.");
                return;
            }

            var allNamedRoots = villageRoot.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name == RootName)
                .ToArray();
            if (allNamedRoots.Length != 1)
            {
                errors.Add($"Safety boundary root name must be unique; actual={allNamedRoots.Length}, expected=1.");
            }

            var siblingRoots = environment.Cast<Transform>()
                .Where(transform => transform.name == RootName)
                .ToArray();
            if (siblingRoots.Length != 1)
            {
                errors.Add($"Village/Environment must contain exactly one {RootName}; actual={siblingRoots.Length}.");
            }

            var boundaryRoot = VillageArtVillageBuilder.FindTransform(villageRoot, RootPath);
            if (boundaryRoot == null)
            {
                errors.Add($"Map safety boundary root is missing: {RootPath}");
                return;
            }

            if (IsPartOfPrefabInstance(boundaryRoot.gameObject))
            {
                errors.Add($"Safety boundary root must not be a Prefab instance: {RootPath}");
            }

            if (!HasOnlyTransform(boundaryRoot.gameObject, out var rootComponents))
            {
                errors.Add($"Safety boundary root must contain only Transform; actual={rootComponents}");
            }

            if (!HasLocalIdentity(boundaryRoot))
            {
                errors.Add("Safety boundary root local transform must be identity.");
            }

            if (!HasExactStaticFlags(boundaryRoot.gameObject))
            {
                errors.Add($"Safety boundary root static flags differ from the exact approved set: {GetStaticFlags(boundaryRoot.gameObject)}");
            }

            var expectedNames = new HashSet<string>(SegmentNames, StringComparer.Ordinal);
            foreach (var child in boundaryRoot.Cast<Transform>())
            {
                if (!expectedNames.Contains(child.name))
                {
                    errors.Add($"Safety boundary contains an unknown child: {VillageArtVillageBuilder.GetTransformPath(child)}");
                }
            }

            var segments = GetSegments(groundBounds);
            var segmentBounds = new List<(string Name, Bounds Bounds)>();
            foreach (var definition in segments)
            {
                var matching = boundaryRoot.Cast<Transform>()
                    .Where(child => child.name == definition.Name)
                    .ToArray();
                if (matching.Length != 1)
                {
                    errors.Add($"Safety boundary segment must be unique: {definition.Path}; actual={matching.Length}");
                    continue;
                }

                var segment = matching[0];
                if (IsPartOfPrefabInstance(segment.gameObject))
                {
                    errors.Add($"Safety boundary segment must not be a Prefab instance: {definition.Path}");
                }

                if (!TryGetOnlyBoxCollider(segment.gameObject, false, out var collider, out var colliderError))
                {
                    errors.Add($"Safety boundary segment component contract failed: {definition.Path}; {colliderError}");
                    continue;
                }

                if (!HasExactStaticFlags(segment.gameObject))
                {
                    errors.Add($"Safety boundary segment static flags differ from the exact approved set: {definition.Path}; {GetStaticFlags(segment.gameObject)}");
                }

                var expectedLocalCenter = boundaryRoot.InverseTransformPoint(definition.Center);
                if (!Approximately(segment.localPosition, expectedLocalCenter) ||
                    !ApproximatelyEuler(segment.localEulerAngles, Vector3.zero) ||
                    !Approximately(segment.localScale, Vector3.one))
                {
                    errors.Add($"Safety boundary segment local transform differs from its measured placement: {definition.Path}");
                }

                if (!collider.enabled)
                {
                    errors.Add($"Safety boundary Collider must be enabled: {definition.Path}");
                }
                if (collider.isTrigger)
                {
                    errors.Add($"Safety boundary Collider must not be a Trigger: {definition.Path}");
                }
                if (collider.sharedMaterial != null)
                {
                    errors.Add($"Safety boundary Collider must not reference a PhysicMaterial: {definition.Path}");
                }
                if (!Approximately(collider.center, Vector3.zero))
                {
                    errors.Add($"Safety boundary Collider center must be zero: {definition.Path}; center={collider.center:F3}");
                }
                if (!Approximately(collider.size, definition.Size))
                {
                    errors.Add($"Safety boundary Collider size differs from the measured contract: {definition.Path}; actual={collider.size:F3}, expected={definition.Size:F3}");
                }
                if (collider.bounds.size.y + MeasurementTolerance < WallHeight)
                {
                    errors.Add($"Safety boundary Collider height must be at least 10 m: {definition.Path}; height={collider.bounds.size.y:F3}");
                }
                if (!Approximately(collider.bounds.center, definition.Center) ||
                    !Approximately(collider.bounds.size, definition.Size))
                {
                    errors.Add($"Safety boundary Collider world bounds do not align with the Ground exterior: {definition.Path}; center={collider.bounds.center:F3}, size={collider.bounds.size:F3}");
                }

                segmentBounds.Add((definition.Name, collider.bounds));
                colliderCount += 1;
            }

            if (segmentBounds.Count == 4)
            {
                for (var index = 0; index < segments.Count; index++)
                {
                    var next = (index + 1) % segments.Count;
                    var first = segmentBounds[index].Bounds;
                    var second = segmentBounds[next].Bounds;
                    if (!OverlapsAtCorner(first, second))
                    {
                        errors.Add($"Safety boundary corners are not closed: {segmentBounds[index].Name} <-> {segmentBounds[next].Name}");
                    }
                }
            }

            foreach (var roadPath in VillageArtVillageBuilder.AllRoadPaths)
            {
                var road = VillageArtVillageBuilder.FindTransform(villageRoot, roadPath);
                if (road == null)
                {
                    continue;
                }

                foreach (var collider in road.GetComponentsInChildren<Collider>(true)
                             .Where(collider => collider.enabled && !collider.isTrigger))
                {
                    if (!IsInside(groundBounds, collider.bounds))
                    {
                        errors.Add($"Road Collider crosses the map safety boundary: {roadPath}; bounds={FormatBounds(collider.bounds)}");
                    }
                }
            }

            var spawn = VillageArtVillageBuilder.FindTransform(villageRoot, "Village/Markers/PlayerSpawn");
            if (spawn != null && !ContainsPoint(groundBounds, spawn.position))
            {
                errors.Add($"PlayerSpawn lies outside the map safety boundary: {spawn.position:F3}");
            }

            foreach (var anchor in villageRoot.GetComponentsInChildren<Transform>(true)
                         .Where(transform => transform.parent != null && transform.parent.name == "Anchors"))
            {
                if (!ContainsPoint(groundBounds, anchor.position))
                {
                    errors.Add($"Spatial anchor lies outside the map safety boundary: {VillageArtVillageBuilder.GetTransformPath(anchor)}");
                }
            }
        }

        public static bool IsSafetyBoundaryTransform(Transform transform)
        {
            for (var current = transform; current != null; current = current.parent)
            {
                if (current.name == RootName)
                {
                    return true;
                }
            }

            return false;
        }

        public static string DescribeComponents(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return "<missing>";
            }

            return string.Join(", ", gameObject.GetComponents<Component>()
                .Select(component => component == null ? "<missing>" : component.GetType().Name));
        }

        private static string GetStaticFlags(GameObject gameObject)
        {
            return GameObjectUtility.GetStaticEditorFlags(gameObject).ToString();
        }

        private static string FormatBounds(Bounds bounds)
        {
            return $"center={bounds.center:F3}, size={bounds.size:F3}";
        }

        private static bool Approximately(Vector3 actual, Vector3 expected)
        {
            return Vector3.Distance(actual, expected) <= MeasurementTolerance;
        }

        private static bool ApproximatelyEuler(Vector3 actual, Vector3 expected)
        {
            var delta = actual - expected;
            delta.x = Mathf.DeltaAngle(0f, delta.x);
            delta.y = Mathf.DeltaAngle(0f, delta.y);
            delta.z = Mathf.DeltaAngle(0f, delta.z);
            return delta.sqrMagnitude <= MeasurementTolerance * MeasurementTolerance;
        }
    }
}