using System;
using System.Collections.Generic;
using Hearthvale.Agents;
using UnityEngine;

namespace Hearthvale.Presentation.Navigation
{
    [DefaultExecutionOrder(105)]
    [DisallowMultipleComponent]
    public sealed class LocationRegistryScene : MonoBehaviour
    {
        [Serializable]
        public sealed class LocationBinding
        {
            public string locationId;
            public LocationCategory category;
        }

        [Serializable]
        public sealed class AnchorBinding
        {
            public string anchorId;
            public string locationId;
            public AnchorKind kind;
            public Transform anchor;
        }

        [SerializeField] private List<LocationBinding> locations = new List<LocationBinding>();
        [SerializeField] private List<AnchorBinding> anchors = new List<AnchorBinding>();

        private LocationRegistry _registry;
        private string _initializationError;

        public bool IsInitialized => _registry != null;
        public LocationRegistry Registry => _registry;
        public string InitializationError => _initializationError;
        public IReadOnlyList<AnchorSnapshot> Anchors => _registry?.Anchors ?? Array.Empty<AnchorSnapshot>();

        private void OnEnable()
        {
            TryRebuild(out _);
        }

        private void OnDisable()
        {
            Clear();
        }

        public bool TryRebuild(out string error)
        {
            var failures = new List<string>();
            var declarations = new LocationDeclaration[locations.Count];
            for (var index = 0; index < locations.Count; index++)
            {
                var binding = locations[index];
                declarations[index] = new LocationDeclaration(binding.locationId, binding.category);
            }

            var anchorDeclarations = new List<AnchorDeclaration>(anchors.Count);
            var seenTransforms = new HashSet<Transform>();
            for (var index = 0; index < anchors.Count; index++)
            {
                var binding = anchors[index];
                if (binding.anchor == null)
                {
                    failures.Add($"Anchor binding [{index}] '{binding.anchorId}' has a missing Transform.");
                    continue;
                }

                if (!seenTransforms.Add(binding.anchor))
                {
                    failures.Add($"Anchor binding [{index}] '{binding.anchorId}' reuses Transform '{GetPath(binding.anchor)}'.");
                    continue;
                }

                var position = binding.anchor.position;
                anchorDeclarations.Add(new AnchorDeclaration(
                    binding.anchorId,
                    binding.locationId,
                    binding.kind,
                    position.x,
                    position.y,
                    position.z,
                    binding.anchor.eulerAngles.y));
            }

            if (!LocationRegistry.TryCreate(declarations, anchorDeclarations, out var registry, out var registryErrors, true))
            {
                failures.AddRange(registryErrors);
            }

            if (failures.Count > 0)
            {
                _registry = null;
                _initializationError = string.Join(" | ", failures);
                error = _initializationError;
                return false;
            }

            _registry = registry;
            _initializationError = null;
            error = null;
            return true;
        }

        public void Clear()
        {
            _registry = null;
            _initializationError = null;
        }

        public bool TryGetAnchor(AnchorId anchorId, out AnchorSnapshot anchor)
        {
            if (_registry == null)
            {
                anchor = null;
                return false;
            }

            return _registry.TryGetAnchor(anchorId, out anchor);
        }

        public bool TryGetLocation(LocationId locationId, out LocationDefinition location)
        {
            if (_registry == null)
            {
                location = null;
                return false;
            }

            return _registry.TryGetLocation(locationId, out location);
        }

        private static string GetPath(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }
    }
}
