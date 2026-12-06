using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    /// <summary>
    /// Planar collision geometry used by static village validation. Boxes are measured as
    /// transformed footprints, spheres/capsules by their real centers and radii. AABB values
    /// remain reporting aids only and are not used for clearance decisions.
    /// </summary>
    public static class VillageArtPlanarGeometry
    {
        private const float GeometryTolerance = 0.0001f;

        private enum ShapeKind
        {
            Polygon,
            Circle,
            Capsule
        }

        private sealed class PlanarShape
        {
            public ShapeKind Kind;
            public Vector2[] Polygon;
            public Vector2 Start;
            public Vector2 End;
            public float Radius;
            public Vector2 Center;
        }

        public static float Clearance(Collider first, Collider second)
        {
            if (first == null || second == null)
            {
                return float.PositiveInfinity;
            }

            return ShapeDistance(CreateShape(first), CreateShape(second));
        }

        public static float Clearance(Vector3 point, Collider collider)
        {
            if (collider == null)
            {
                return float.PositiveInfinity;
            }

            var point2D = new Vector2(point.x, point.z);
            var shape = CreateShape(collider);
            switch (shape.Kind)
            {
                case ShapeKind.Polygon:
                    return DistancePointToPolygon(point2D, shape.Polygon);
                case ShapeKind.Circle:
                    return NonNegative(Vector2.Distance(point2D, shape.Center) - shape.Radius);
                case ShapeKind.Capsule:
                    return NonNegative(DistancePointToSegment(point2D, shape.Start, shape.End) - shape.Radius);
                default:
                    throw new InvalidOperationException($"Unsupported planar shape: {shape.Kind}");
            }
        }

        public static float Clearance(Bounds bounds, Collider collider)
        {
            if (collider == null)
            {
                return float.PositiveInfinity;
            }

            return ShapeDistance(CreateBoundsShape(bounds), CreateShape(collider));
        }

        public static Vector3 PlanarCenter(Collider collider)
        {
            if (collider == null)
            {
                return Vector3.zero;
            }

            var center = CreateShape(collider).Center;
            return new Vector3(center.x, collider.bounds.center.y, center.y);
        }

        private static PlanarShape CreateShape(Collider collider)
        {
            if (collider is BoxCollider box)
            {
                return CreateBoxShape(box);
            }

            if (collider is SphereCollider sphere)
            {
                var center = sphere.transform.TransformPoint(sphere.center);
                var scale = MaxAbsScale(sphere.transform);
                return new PlanarShape
                {
                    Kind = ShapeKind.Circle,
                    Center = new Vector2(center.x, center.z),
                    Radius = sphere.radius * scale
                };
            }

            if (collider is CapsuleCollider capsule)
            {
                var axis = GetCapsuleAxis(capsule.direction);
                var halfSegment = Mathf.Max(0f, capsule.height * 0.5f - capsule.radius);
                var start = capsule.transform.TransformPoint(capsule.center - axis * halfSegment);
                var end = capsule.transform.TransformPoint(capsule.center + axis * halfSegment);
                var start2D = new Vector2(start.x, start.z);
                var end2D = new Vector2(end.x, end.z);
                return new PlanarShape
                {
                    Kind = ShapeKind.Capsule,
                    Start = start2D,
                    End = end2D,
                    Radius = capsule.radius * MaxAbsScale(capsule.transform),
                    Center = (start2D + end2D) * 0.5f
                };
            }

            return CreateBoundsShape(collider.bounds);
        }

        private static PlanarShape CreateBoxShape(BoxCollider box)
        {
            var half = box.size * 0.5f;
            var points = new Vector2[8];
            var index = 0;
            for (var x = -1; x <= 1; x += 2)
            {
                for (var y = -1; y <= 1; y += 2)
                {
                    for (var z = -1; z <= 1; z += 2)
                    {
                        var world = box.transform.TransformPoint(
                            box.center + Vector3.Scale(half, new Vector3(x, y, z)));
                        points[index++] = new Vector2(world.x, world.z);
                    }
                }
            }

            return CreatePolygonShape(points);
        }

        private static PlanarShape CreateBoundsShape(Bounds bounds)
        {
            var points = new[]
            {
                new Vector2(bounds.min.x, bounds.min.z),
                new Vector2(bounds.max.x, bounds.min.z),
                new Vector2(bounds.max.x, bounds.max.z),
                new Vector2(bounds.min.x, bounds.max.z)
            };
            return CreatePolygonShape(points);
        }

        private static PlanarShape CreatePolygonShape(IEnumerable<Vector2> points)
        {
            var polygon = ConvexHull(points);
            var center = polygon.Length == 0 ? Vector2.zero : polygon.Aggregate(Vector2.zero, (sum, point) => sum + point) / polygon.Length;
            return new PlanarShape
            {
                Kind = ShapeKind.Polygon,
                Polygon = polygon,
                Center = center
            };
        }

        private static Vector2[] ConvexHull(IEnumerable<Vector2> source)
        {
            var points = source
                .Where(point => IsFinite(point.x) && IsFinite(point.y))
                .OrderBy(point => point.x)
                .ThenBy(point => point.y)
                .Aggregate(new List<Vector2>(), (result, point) =>
                {
                    if (result.Count == 0 || Vector2.Distance(result[result.Count - 1], point) > GeometryTolerance)
                    {
                        result.Add(point);
                    }

                    return result;
                });

            if (points.Count <= 2)
            {
                return points.ToArray();
            }

            var lower = new List<Vector2>();
            foreach (var point in points)
            {
                while (lower.Count >= 2 && Cross(lower[lower.Count - 2], lower[lower.Count - 1], point) <= GeometryTolerance)
                {
                    lower.RemoveAt(lower.Count - 1);
                }

                lower.Add(point);
            }

            var upper = new List<Vector2>();
            for (var index = points.Count - 1; index >= 0; index--)
            {
                var point = points[index];
                while (upper.Count >= 2 && Cross(upper[upper.Count - 2], upper[upper.Count - 1], point) <= GeometryTolerance)
                {
                    upper.RemoveAt(upper.Count - 1);
                }

                upper.Add(point);
            }

            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            return lower.ToArray();
        }

        private static float ShapeDistance(PlanarShape first, PlanarShape second)
        {
            if (first.Kind == ShapeKind.Polygon && second.Kind == ShapeKind.Polygon)
            {
                return DistancePolygonToPolygon(first.Polygon, second.Polygon);
            }

            if (first.Kind == ShapeKind.Circle && second.Kind == ShapeKind.Circle)
            {
                return NonNegative(Vector2.Distance(first.Center, second.Center) - first.Radius - second.Radius);
            }

            if (first.Kind == ShapeKind.Circle && second.Kind == ShapeKind.Capsule)
            {
                return NonNegative(DistancePointToSegment(first.Center, second.Start, second.End) - first.Radius - second.Radius);
            }

            if (first.Kind == ShapeKind.Capsule && second.Kind == ShapeKind.Circle)
            {
                return ShapeDistance(second, first);
            }

            if (first.Kind == ShapeKind.Capsule && second.Kind == ShapeKind.Capsule)
            {
                return NonNegative(DistanceSegmentToSegment(first.Start, first.End, second.Start, second.End) - first.Radius - second.Radius);
            }

            if (first.Kind == ShapeKind.Polygon && second.Kind == ShapeKind.Circle)
            {
                return NonNegative(DistancePointToPolygon(second.Center, first.Polygon) - second.Radius);
            }

            if (first.Kind == ShapeKind.Circle && second.Kind == ShapeKind.Polygon)
            {
                return ShapeDistance(second, first);
            }

            if (first.Kind == ShapeKind.Polygon && second.Kind == ShapeKind.Capsule)
            {
                return NonNegative(DistanceSegmentToPolygon(second.Start, second.End, first.Polygon) - second.Radius);
            }

            if (first.Kind == ShapeKind.Capsule && second.Kind == ShapeKind.Polygon)
            {
                return ShapeDistance(second, first);
            }

            throw new InvalidOperationException($"Unsupported planar shape combination: {first.Kind}/{second.Kind}");
        }

        private static float DistancePolygonToPolygon(Vector2[] first, Vector2[] second)
        {
            if (first.Length == 0 || second.Length == 0)
            {
                return float.PositiveInfinity;
            }

            if (first.Any(point => PointInPolygon(point, second)) || second.Any(point => PointInPolygon(point, first)))
            {
                return 0f;
            }

            var closest = float.PositiveInfinity;
            for (var firstIndex = 0; firstIndex < first.Length; firstIndex++)
            {
                var firstStart = first[firstIndex];
                var firstEnd = first[(firstIndex + 1) % first.Length];
                for (var secondIndex = 0; secondIndex < second.Length; secondIndex++)
                {
                    var secondStart = second[secondIndex];
                    var secondEnd = second[(secondIndex + 1) % second.Length];
                    closest = Mathf.Min(closest, DistanceSegmentToSegment(firstStart, firstEnd, secondStart, secondEnd));
                }
            }

            return NonNegative(closest);
        }

        private static float DistanceSegmentToPolygon(Vector2 start, Vector2 end, Vector2[] polygon)
        {
            if (polygon.Length == 0)
            {
                return float.PositiveInfinity;
            }

            if (PointInPolygon(start, polygon) || PointInPolygon(end, polygon))
            {
                return 0f;
            }

            var closest = float.PositiveInfinity;
            for (var index = 0; index < polygon.Length; index++)
            {
                var edgeStart = polygon[index];
                var edgeEnd = polygon[(index + 1) % polygon.Length];
                closest = Mathf.Min(closest, DistanceSegmentToSegment(start, end, edgeStart, edgeEnd));
            }

            return NonNegative(closest);
        }

        private static float DistancePointToPolygon(Vector2 point, Vector2[] polygon)
        {
            if (polygon.Length == 0)
            {
                return float.PositiveInfinity;
            }

            if (PointInPolygon(point, polygon))
            {
                return 0f;
            }

            var closest = float.PositiveInfinity;
            for (var index = 0; index < polygon.Length; index++)
            {
                closest = Mathf.Min(closest, DistancePointToSegment(point, polygon[index], polygon[(index + 1) % polygon.Length]));
            }

            return NonNegative(closest);
        }

        private static float DistancePointToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            var segment = end - start;
            var lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= GeometryTolerance * GeometryTolerance)
            {
                return Vector2.Distance(point, start);
            }

            var t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
            return Vector2.Distance(point, start + segment * t);
        }

        private static float DistanceSegmentToSegment(Vector2 firstStart, Vector2 firstEnd, Vector2 secondStart, Vector2 secondEnd)
        {
            if (SegmentsIntersect(firstStart, firstEnd, secondStart, secondEnd))
            {
                return 0f;
            }

            return Mathf.Min(
                Mathf.Min(DistancePointToSegment(firstStart, secondStart, secondEnd), DistancePointToSegment(firstEnd, secondStart, secondEnd)),
                Mathf.Min(DistancePointToSegment(secondStart, firstStart, firstEnd), DistancePointToSegment(secondEnd, firstStart, firstEnd)));
        }

        private static bool SegmentsIntersect(Vector2 firstStart, Vector2 firstEnd, Vector2 secondStart, Vector2 secondEnd)
        {
            var firstDirection = firstEnd - firstStart;
            var secondDirection = secondEnd - secondStart;
            var denominator = Cross(firstDirection, secondDirection);
            if (Mathf.Abs(denominator) <= GeometryTolerance)
            {
                return false;
            }

            var difference = secondStart - firstStart;
            var firstT = Cross(difference, secondDirection) / denominator;
            var secondT = Cross(difference, firstDirection) / denominator;
            return firstT >= -GeometryTolerance && firstT <= 1f + GeometryTolerance &&
                   secondT >= -GeometryTolerance && secondT <= 1f + GeometryTolerance;
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] polygon)
        {
            if (polygon.Length < 3)
            {
                return false;
            }

            for (var index = 0; index < polygon.Length; index++)
            {
                var start = polygon[index];
                var end = polygon[(index + 1) % polygon.Length];
                if (Cross(end - start, point - start) < -GeometryTolerance)
                {
                    return false;
                }
            }

            return true;
        }

        private static Vector3 GetCapsuleAxis(int direction)
        {
            switch (direction)
            {
                case 0:
                    return Vector3.right;
                case 2:
                    return Vector3.forward;
                default:
                    return Vector3.up;
            }
        }

        private static float MaxAbsScale(Transform transform)
        {
            var scale = transform.lossyScale;
            return Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        }

        private static float Cross(Vector2 first, Vector2 second)
        {
            return first.x * second.y - first.y * second.x;
        }

        private static float Cross(Vector2 origin, Vector2 first, Vector2 second)
        {
            return Cross(first - origin, second - origin);
        }

        private static float NonNegative(float value)
        {
            return Mathf.Max(0f, value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}