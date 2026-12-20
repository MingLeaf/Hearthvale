using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Hearthvale.Agents
{
    public readonly struct LocationId : IEquatable<LocationId>
    {
        private LocationId(string value) => Value = value;

        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public static bool TryCreate(string value, out LocationId id, out string error)
        {
            if (!StableId.TryValidate(value, out error))
            {
                id = default;
                return false;
            }

            id = new LocationId(value);
            return true;
        }

        public static LocationId Create(string value)
        {
            if (!TryCreate(value, out var id, out var error))
            {
                throw new ArgumentException(error, nameof(value));
            }

            return id;
        }

        public bool Equals(LocationId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is LocationId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(LocationId left, LocationId right) => left.Equals(right);
        public static bool operator !=(LocationId left, LocationId right) => !left.Equals(right);
    }

    public readonly struct AnchorId : IEquatable<AnchorId>
    {
        private AnchorId(string value) => Value = value;

        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public static bool TryCreate(string value, out AnchorId id, out string error)
        {
            if (!StableId.TryValidate(value, out error))
            {
                id = default;
                return false;
            }

            id = new AnchorId(value);
            return true;
        }

        public static AnchorId Create(string value)
        {
            if (!TryCreate(value, out var id, out var error))
            {
                throw new ArgumentException(error, nameof(value));
            }

            return id;
        }

        public bool Equals(AnchorId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is AnchorId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(AnchorId left, AnchorId right) => left.Equals(right);
        public static bool operator !=(AnchorId left, AnchorId right) => !left.Equals(right);
    }

    public enum LocationCategory
    {
        Market = 0,
        Farm = 1,
        Smithy = 2,
        Tavern = 3,
        Residences = 4,
        Woodland = 5
    }

    public enum AnchorKind
    {
        Entrance = 0,
        WorkPoint = 1,
        InteractionPoint = 2
    }

    public readonly struct LocationDeclaration
    {
        public LocationDeclaration(string locationId, LocationCategory category)
        {
            LocationId = locationId;
            Category = category;
        }

        public string LocationId { get; }
        public LocationCategory Category { get; }
    }

    public readonly struct AnchorDeclaration
    {
        public AnchorDeclaration(string anchorId, string locationId, AnchorKind kind,
            float x, float y, float z, float yawDegrees)
        {
            AnchorId = anchorId;
            LocationId = locationId;
            Kind = kind;
            X = x;
            Y = y;
            Z = z;
            YawDegrees = yawDegrees;
        }

        public string AnchorId { get; }
        public string LocationId { get; }
        public AnchorKind Kind { get; }
        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float YawDegrees { get; }
    }

    public sealed class LocationDefinition
    {
        private readonly ReadOnlyCollection<AnchorId> _anchorIds;

        internal LocationDefinition(LocationId id, LocationCategory category, List<AnchorId> anchorIds)
        {
            Id = id;
            Category = category;
            _anchorIds = new ReadOnlyCollection<AnchorId>(anchorIds);
        }

        public LocationId Id { get; }
        public LocationCategory Category { get; }
        public IReadOnlyList<AnchorId> AnchorIds => _anchorIds;
    }

    public sealed class AnchorSnapshot
    {
        internal AnchorSnapshot(AnchorId id, LocationId locationId, AnchorKind kind,
            float x, float y, float z, float yawDegrees)
        {
            Id = id;
            LocationId = locationId;
            Kind = kind;
            X = x;
            Y = y;
            Z = z;
            YawDegrees = yawDegrees;
        }

        public AnchorId Id { get; }
        public LocationId LocationId { get; }
        public AnchorKind Kind { get; }
        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float YawDegrees { get; }
    }

    public sealed class LocationRegistry
    {
        private readonly Dictionary<LocationId, LocationDefinition> _locations;
        private readonly Dictionary<AnchorId, AnchorSnapshot> _anchors;
        private readonly ReadOnlyCollection<AnchorSnapshot> _orderedAnchors;

        private LocationRegistry(
            Dictionary<LocationId, LocationDefinition> locations,
            Dictionary<AnchorId, AnchorSnapshot> anchors,
            List<AnchorSnapshot> orderedAnchors)
        {
            _locations = locations;
            _anchors = anchors;
            _orderedAnchors = new ReadOnlyCollection<AnchorSnapshot>(orderedAnchors);
            Locations = new ReadOnlyCollection<LocationDefinition>(new List<LocationDefinition>(locations.Values));
        }

        public IReadOnlyList<LocationDefinition> Locations { get; }
        public IReadOnlyList<AnchorSnapshot> Anchors => _orderedAnchors;

        public static bool TryCreate(
            IReadOnlyList<LocationDeclaration> declarations,
            IReadOnlyList<AnchorDeclaration> anchorDeclarations,
            out LocationRegistry registry,
            out IReadOnlyList<string> errors,
            bool requireAllCategories = false)
        {
            var failures = new List<string>();
            var categoriesById = new Dictionary<LocationId, LocationCategory>();
            var orderedLocationIds = new List<LocationId>();
            var anchorsByLocation = new Dictionary<LocationId, List<AnchorId>>();
            var anchors = new Dictionary<AnchorId, AnchorSnapshot>();
            var orderedAnchors = new List<AnchorSnapshot>();

            if (declarations == null || declarations.Count == 0)
            {
                failures.Add("Location registry must declare at least one location.");
                declarations = Array.Empty<LocationDeclaration>();
            }

            if (anchorDeclarations == null || anchorDeclarations.Count == 0)
            {
                failures.Add("Location registry must declare at least one anchor.");
                anchorDeclarations = Array.Empty<AnchorDeclaration>();
            }

            for (var index = 0; index < declarations.Count; index++)
            {
                var declaration = declarations[index];
                if (!LocationId.TryCreate(declaration.LocationId, out var locationId, out var idError))
                {
                    failures.Add($"Location declaration [{index}] '{declaration.LocationId}' is invalid: {idError}");
                    continue;
                }

                if (!Enum.IsDefined(typeof(LocationCategory), declaration.Category))
                {
                    failures.Add($"Location '{locationId}' has invalid category '{declaration.Category}'.");
                    continue;
                }

                if (categoriesById.ContainsKey(locationId))
                {
                    failures.Add($"Duplicate LocationId '{locationId}'.");
                    continue;
                }

                categoriesById.Add(locationId, declaration.Category);
                orderedLocationIds.Add(locationId);
                anchorsByLocation.Add(locationId, new List<AnchorId>());
            }

            for (var index = 0; index < anchorDeclarations.Count; index++)
            {
                var declaration = anchorDeclarations[index];
                if (!AnchorId.TryCreate(declaration.AnchorId, out var anchorId, out var anchorError))
                {
                    failures.Add($"Anchor declaration [{index}] '{declaration.AnchorId}' is invalid: {anchorError}");
                    continue;
                }

                if (!LocationId.TryCreate(declaration.LocationId, out var locationId, out var locationError))
                {
                    failures.Add($"Anchor '{anchorId}' has invalid LocationId '{declaration.LocationId}': {locationError}");
                    continue;
                }

                if (!categoriesById.ContainsKey(locationId))
                {
                    failures.Add($"Anchor '{anchorId}' references missing LocationId '{locationId}'.");
                    continue;
                }

                if (!Enum.IsDefined(typeof(AnchorKind), declaration.Kind))
                {
                    failures.Add($"Anchor '{anchorId}' has invalid kind '{declaration.Kind}'.");
                    continue;
                }

                if (!IsFinite(declaration.X) || !IsFinite(declaration.Y) || !IsFinite(declaration.Z) || !IsFinite(declaration.YawDegrees))
                {
                    failures.Add($"Anchor '{anchorId}' has non-finite world position/yaw.");
                    continue;
                }

                if (anchors.ContainsKey(anchorId))
                {
                    failures.Add($"Duplicate AnchorId '{anchorId}'.");
                    continue;
                }

                var snapshot = new AnchorSnapshot(anchorId, locationId, declaration.Kind,
                    declaration.X, declaration.Y, declaration.Z, NormalizeYaw(declaration.YawDegrees));
                anchors.Add(anchorId, snapshot);
                orderedAnchors.Add(snapshot);
                anchorsByLocation[locationId].Add(anchorId);
            }

            foreach (var locationId in orderedLocationIds)
            {
                if (anchorsByLocation[locationId].Count == 0)
                {
                    failures.Add($"Location '{locationId}' has no anchors.");
                }
            }

            if (requireAllCategories)
            {
                var present = new HashSet<LocationCategory>();
                foreach (var category in categoriesById.Values)
                {
                    present.Add(category);
                }

                foreach (LocationCategory category in Enum.GetValues(typeof(LocationCategory)))
                {
                    if (!present.Contains(category))
                    {
                        failures.Add($"Location registry is missing required category '{category}'.");
                    }
                }
            }

            if (failures.Count > 0)
            {
                registry = null;
                errors = new ReadOnlyCollection<string>(failures);
                return false;
            }

            var definitions = new Dictionary<LocationId, LocationDefinition>();
            foreach (var locationId in orderedLocationIds)
            {
                definitions.Add(locationId, new LocationDefinition(locationId, categoriesById[locationId], anchorsByLocation[locationId]));
            }

            registry = new LocationRegistry(definitions, anchors, orderedAnchors);
            errors = Array.Empty<string>();
            return true;
        }

        public bool TryGetLocation(LocationId locationId, out LocationDefinition location)
        {
            return _locations.TryGetValue(locationId, out location);
        }

        public bool TryGetAnchor(AnchorId anchorId, out AnchorSnapshot anchor)
        {
            return _anchors.TryGetValue(anchorId, out anchor);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static float NormalizeYaw(float yawDegrees)
        {
            var normalized = yawDegrees % 360f;
            return normalized < 0f ? normalized + 360f : normalized;
        }
    }
}
