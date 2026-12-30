using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hearthvale.Presentation.CameraSystem
{
    [DisallowMultipleComponent]
    public sealed class CameraOcclusionFade : MonoBehaviour
    {
        private const string VisualRootPath = "AuthorLayout/Visual/FullScene";
        private const int RaycastHitCapacity = 64;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        private readonly Dictionary<string, List<Renderer>> _renderersByName =
            new Dictionary<string, List<Renderer>>();
        private readonly Dictionary<Renderer, FadeState> _fadeStates =
            new Dictionary<Renderer, FadeState>();
        private readonly HashSet<Renderer> _activeOccluders = new HashSet<Renderer>();
        private readonly List<Renderer> _boundsOcclusionCandidates = new List<Renderer>();
        private readonly RaycastHit[] _raycastHits = new RaycastHit[RaycastHitCapacity];

        // Reused target buffers; only rebuilt when the caller changes the target set.
        private readonly List<Transform> _npcTargets = new List<Transform>();

        // Collider -> cached path string. The per-hit GetPath string build is the main steady
        // allocation source; classify once per collider and reuse the string afterwards so stable
        // frames allocate nothing. Cache is per-instance so scene reload starts clean.
        private readonly Dictionary<Collider, string> _pathCache = new Dictionary<Collider, string>();

        private CameraSystemConfig _config;
        private Transform _playerTarget;
        private bool _initialized;
        private bool _rendererMapBuilt;

        public bool IsInitialized => _initialized;
        public int ActiveOccluderCount => _activeOccluders.Count;
        public int TargetCount => (_playerTarget != null ? 1 : 0) + _npcTargets.Count;

        public bool TryInitialize(CameraSystemConfig config, Transform playerTarget, out string error)
        {
            if (config == null)
            {
                error = "CameraSystemConfig reference is missing.";
                return false;
            }

            if (playerTarget == null)
            {
                error = "Camera fade target is missing.";
                return false;
            }

            _config = config;
            _playerTarget = playerTarget;
            // Renderer map is built lazily on first Tick so it captures the renderers present at first use.
            _initialized = true;
            error = null;
            return true;
        }

        /// <summary>
        /// Replaces the additional (NPC) occlusion targets. The player target stays fixed.
        /// Copies references into an internal list so callers may reuse their own buffer.
        /// Invoked only when the roster/binding changes (not per frame).
        /// </summary>
        public void SetAdditionalTargets(IReadOnlyList<Transform> targets)
        {
            _npcTargets.Clear();
            if (targets == null)
            {
                return;
            }

            for (var index = 0; index < targets.Count; index++)
            {
                var target = targets[index];
                if (target != null)
                {
                    _npcTargets.Add(target);
                }
            }
        }

        public bool TryGetFadeAlpha(Renderer renderer, out float alpha)
        {
            if (renderer != null && _fadeStates.TryGetValue(renderer, out var state))
            {
                alpha = state.Alpha;
                return true;
            }

            alpha = 1f;
            return false;
        }

        /// <summary>
        /// Single-frame multi-target occlusion evaluation. Allowed in every camera phase
        /// (StableResident, StableObserver and both transitions). Each visible target (player plus
        /// every NPC) is probed from its head/torso toward the camera, so occlusion is still
        /// detected when the camera sits inside a building collider. Occluders from all targets
        /// are unioned and each renderer is faded at most once.
        /// </summary>
        public void Tick(UnityEngine.Camera camera, float deltaTime)
        {
            if (!_initialized)
            {
                return;
            }

            if (_config == null || !_config.OcclusionFadeEnabled || _playerTarget == null)
            {
                ReleaseAll();
                return;
            }

            BuildRendererMap();
            _activeOccluders.Clear();
            if (camera != null)
            {
                var cameraPosition = camera.transform.position;
                ProbeTarget(camera, cameraPosition, _playerTarget);
                for (var index = 0; index < _npcTargets.Count; index++)
                {
                    ProbeTarget(camera, cameraPosition, _npcTargets[index]);
                }
            }

            var now = Time.unscaledTime;
            foreach (var renderer in _activeOccluders)
            {
                if (!_fadeStates.TryGetValue(renderer, out var state))
                {
                    state = new FadeState(renderer);
                    _fadeStates.Add(renderer, state);
                }

                state.LastOccludedTime = now;
            }

            var step = _config.FadeDurationSeconds <= 0.0001f
                ? 1f
                : Mathf.Max(0f, deltaTime) / _config.FadeDurationSeconds;
            foreach (var state in _fadeStates.Values)
            {
                var held = now - state.LastOccludedTime <= _config.FadeReleaseDelaySeconds;
                var targetAlpha = _activeOccluders.Contains(state.Renderer) || held
                    ? _config.OccludedAlpha
                    : 1f;
                state.Alpha = Mathf.MoveTowards(state.Alpha, targetAlpha, step);
                state.ApplyAlpha();
            }
        }

        public void ReleaseAll()
        {
            foreach (var state in _fadeStates.Values)
            {
                state.Restore();
            }

            _fadeStates.Clear();
            _activeOccluders.Clear();
        }

        private void OnDisable()
        {
            ReleaseAll();
        }

        private void OnDestroy()
        {
            ReleaseAll();
        }

        private void ProbeTarget(UnityEngine.Camera camera, Vector3 cameraPosition, Transform target)
        {
            if (target == null)
            {
                return;
            }

            var headPosition = target.position + Vector3.up * _config.HeadProbeHeight;
            var torsoPosition = target.position + Vector3.up * _config.TorsoProbeHeight;
            if (IsInFrontAndOnScreen(camera, headPosition))
            {
                ProbeOccluders(headPosition, cameraPosition);
            }

            if (IsInFrontAndOnScreen(camera, torsoPosition))
            {
                ProbeOccluders(torsoPosition, cameraPosition);
            }
        }

        private static bool IsInFrontAndOnScreen(UnityEngine.Camera camera, Vector3 worldPosition)
        {
            // Manual frustum test using FOV/aspect/transform only. Deterministic in batch/headless and
            // independent of a projection matrix that may be uninitialized before the camera renders.
            var local = camera.transform.InverseTransformPoint(worldPosition);
            if (local.z <= 0f)
            {
                return false; // behind the camera
            }

            var halfVertical = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var halfHorizontal = halfVertical * camera.aspect;
            return Mathf.Abs(local.x) <= local.z * halfHorizontal &&
                   Mathf.Abs(local.y) <= local.z * halfVertical;
        }

        private void ProbeOccluders(Vector3 probePosition, Vector3 cameraPosition)
        {
            var toCamera = cameraPosition - probePosition;
            var distance = toCamera.magnitude;
            if (distance <= 0.01f || distance > _config.MaximumOcclusionRayDistance)
            {
                return;
            }

            var direction = toCamera / distance;
            var hitCount = Physics.RaycastNonAlloc(
                probePosition,
                direction,
                _raycastHits,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
            for (var index = 0; index < hitCount; index++)
            {
                var collider = _raycastHits[index].collider;
                if (collider == null || IsOwnedByAnyTarget(collider.transform))
                {
                    continue;
                }

                if (!IsFadeableCollider(collider))
                {
                    continue;
                }

                if (TryResolveVisual(collider, out var renderer) && renderer != null &&
                    !IsOwnedByAnyTarget(renderer.transform))
                {
                    _activeOccluders.Add(renderer);
                }
            }

            ProbeRendererBounds(probePosition, direction, distance);
        }

        private void ProbeRendererBounds(Vector3 probePosition, Vector3 direction, float distance)
        {
            var ray = new Ray(probePosition, direction);
            for (var index = 0; index < _boundsOcclusionCandidates.Count; index++)
            {
                var renderer = _boundsOcclusionCandidates[index];
                if (renderer == null || !renderer.enabled || IsOwnedByAnyTarget(renderer.transform))
                {
                    continue;
                }

                if (renderer.bounds.IntersectRay(ray, out var hitDistance) && hitDistance <= distance)
                {
                    _activeOccluders.Add(renderer);
                }
            }
        }

        private bool IsOwnedByAnyTarget(Transform candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            if (_playerTarget != null && candidate.IsChildOf(_playerTarget))
            {
                return true;
            }

            for (var index = 0; index < _npcTargets.Count; index++)
            {
                var target = _npcTargets[index];
                if (target != null && candidate.IsChildOf(target))
                {
                    return true;
                }
            }

            return false;
        }

        private void BuildRendererMap()
        {
            if (_rendererMapBuilt)
            {
                return;
            }

            _rendererMapBuilt = true;
            var visualRoot = transform.root.Find(VisualRootPath);
            if (visualRoot == null)
            {
                return;
            }

            var renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            for (var index = 0; index < renderers.Length; index++)
            {
                var renderer = renderers[index];
                if (renderer == null ||
                    renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                {
                    continue;
                }

                var key = renderer.gameObject.name;
                if (!_renderersByName.TryGetValue(key, out var list))
                {
                    list = new List<Renderer>(1);
                    _renderersByName.Add(key, list);
                }

                list.Add(renderer);
                if (IsBoundsOcclusionCandidate(renderer))
                {
                    _boundsOcclusionCandidates.Add(renderer);
                }
            }
        }

        private static bool IsBoundsOcclusionCandidate(Renderer renderer)
        {
            var objectName = renderer.gameObject.name;
            var isTree = objectName.StartsWith("Tree", System.StringComparison.OrdinalIgnoreCase) ||
                         objectName.IndexOf("Leaf", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         objectName.IndexOf("Canopy", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isTree)
            {
                return false;
            }

            var size = renderer.bounds.size;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z)) >= 0.75f;
        }

        private bool TryResolveVisual(Collider collider, out Renderer renderer)
        {
            renderer = null;
            if (!_renderersByName.TryGetValue(collider.gameObject.name, out var candidates))
            {
                return false;
            }

            var colliderCenter = collider.bounds.center;
            var nearestDistance = float.PositiveInfinity;
            for (var index = 0; index < candidates.Count; index++)
            {
                var candidate = candidates[index];
                if (candidate == null || IsOwnedByAnyTarget(candidate.transform))
                {
                    continue;
                }

                var distance = (candidate.bounds.center - colliderCenter).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    renderer = candidate;
                }
            }

            return renderer != null;
        }

        private bool IsFadeableCollider(Collider collider)
        {
            var path = GetCachedPath(collider);
            return IsFadeableColliderPath(path);
        }

        private string GetCachedPath(Collider collider)
        {
            if (collider == null)
            {
                return string.Empty;
            }

            if (_pathCache.TryGetValue(collider, out var cached))
            {
                return cached;
            }

            var computed = GetPath(collider.transform);
            _pathCache.Add(collider, computed);
            return computed;
        }

        private static bool IsFadeableColliderPath(string path)
        {
            return path.StartsWith("Village/Environment/Collision/Trees/", System.StringComparison.Ordinal) ||
                   path.Contains("/Collision/Buildings/", System.StringComparison.Ordinal) ||
                   path.Contains("/Collision/Props/", System.StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/LargeObstacles/", System.StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/Bridges/", System.StringComparison.Ordinal);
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

        private sealed class FadeState
        {
            public readonly Renderer Renderer;
            public float Alpha = 1f;
            public float LastOccludedTime = float.NegativeInfinity;

            private Material[] _originalMaterials;
            private Material[] _fadeMaterials;
            private ShadowCastingMode _originalShadowCastingMode;
            private bool _transparentApplied;

            public FadeState(Renderer renderer)
            {
                Renderer = renderer;
            }

            public void ApplyAlpha()
            {
                if (Renderer == null)
                {
                    return;
                }

                if (Alpha >= 0.999f)
                {
                    Restore();
                    return;
                }

                EnsureTransparentMaterials();
                for (var index = 0; index < _fadeMaterials.Length; index++)
                {
                    SetMaterialAlpha(_fadeMaterials[index], Alpha);
                }
            }

            public void Restore()
            {
                if (Renderer == null)
                {
                    return;
                }

                if (_transparentApplied)
                {
                    Renderer.sharedMaterials = _originalMaterials;
                    Renderer.shadowCastingMode = _originalShadowCastingMode;
                    _transparentApplied = false;
                }

                if (_fadeMaterials != null)
                {
                    for (var index = 0; index < _fadeMaterials.Length; index++)
                    {
                        if (_fadeMaterials[index] != null)
                        {
                            Destroy(_fadeMaterials[index]);
                        }
                    }
                }

                _fadeMaterials = null;
                _originalMaterials = null;
                Alpha = 1f;
            }

            private void EnsureTransparentMaterials()
            {
                if (_transparentApplied)
                {
                    return;
                }

                _originalMaterials = Renderer.sharedMaterials;
                _fadeMaterials = new Material[_originalMaterials.Length];
                for (var index = 0; index < _originalMaterials.Length; index++)
                {
                    var source = _originalMaterials[index];
                    _fadeMaterials[index] = source == null ? null : CreateFadeMaterial(source, Alpha);
                }

                _originalShadowCastingMode = Renderer.shadowCastingMode;
                Renderer.sharedMaterials = _fadeMaterials;
                Renderer.shadowCastingMode = ShadowCastingMode.Off;
                _transparentApplied = true;
            }

            private static Material CreateFadeMaterial(Material source, float alpha)
            {
                var material = new Material(source)
                {
                    name = source.name + " (Camera Occlusion Fade)"
                };

                if (material.HasProperty("_Surface"))
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)RenderQueue.Transparent;
                }

                SetMaterialAlpha(material, alpha);
                return material;
            }

            private static void SetMaterialAlpha(Material material, float alpha)
            {
                if (material == null)
                {
                    return;
                }

                if (material.HasProperty(BaseColorId))
                {
                    var color = material.GetColor(BaseColorId);
                    color.a = alpha;
                    material.SetColor(BaseColorId, color);
                }

                if (material.HasProperty(LegacyColorId))
                {
                    var color = material.GetColor(LegacyColorId);
                    color.a = alpha;
                    material.SetColor(LegacyColorId, color);
                }
            }
        }
    }
}