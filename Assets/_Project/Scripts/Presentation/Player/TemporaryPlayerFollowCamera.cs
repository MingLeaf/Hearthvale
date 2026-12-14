using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hearthvale.Presentation.Player
{
    // TEMPORARY: owned by phase1-player-controller. The next Camera System Change must replace or remove this component.
    [DisallowMultipleComponent]
    [AddComponentMenu("Hearthvale/Temporary/Temporary Player Follow Camera")]
    public sealed class TemporaryPlayerFollowCamera : MonoBehaviour
    {
        private const string VisualRootPath = "AuthorLayout/Visual/FullScene";
        private const int RaycastHitCapacity = 64;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Transform target;
        [SerializeField] private Vector3 worldOffset;

        [Header("Occlusion Fade")]
        [SerializeField] private bool occlusionFadeEnabled = true;
        [SerializeField, Range(0.05f, 0.95f)] private float occludedAlpha = 0.24f;
        [SerializeField, Min(0.01f)] private float fadeDurationSeconds = 0.18f;
        [SerializeField, Min(0f)] private float releaseDelaySeconds = 0.12f;
        [SerializeField, Min(0.1f)] private float headProbeHeight = 1.62f;
        [SerializeField, Min(0.1f)] private float torsoProbeHeight = 1.02f;
        [SerializeField, Min(1f)] private float maximumRayDistance = 30f;

        private readonly Dictionary<string, List<Renderer>> _renderersByName =
            new Dictionary<string, List<Renderer>>();
        private readonly Dictionary<Renderer, FadeState> _fadeStates =
            new Dictionary<Renderer, FadeState>();
        private readonly HashSet<Renderer> _activeOccluders = new HashSet<Renderer>();
        private readonly List<Renderer> _boundsOcclusionCandidates = new List<Renderer>();
        private readonly RaycastHit[] _raycastHits = new RaycastHit[RaycastHitCapacity];

        private Vector3 _baselinePosition;
        private bool _baselineCaptured;
        private bool _rendererMapBuilt;

        public Transform Target => target;
        public Vector3 WorldOffset => worldOffset;
        public bool IsFollowing => isActiveAndEnabled && target != null;
        public bool OcclusionFadeEnabled => occlusionFadeEnabled;
        public int ActiveOccluderCount => _activeOccluders.Count;
        public IReadOnlyCollection<Renderer> ActiveOccluders => _activeOccluders;

        public void Configure(Transform followTarget, Vector3 fixedWorldOffset)
        {
            target = followTarget;
            worldOffset = fixedWorldOffset;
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

        private void Awake()
        {
            CaptureBaseline();
            BuildRendererMap();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                ReleaseAllOccluders();
                return;
            }

            transform.position = target.position + worldOffset;
            UpdateOcclusionFade(Time.deltaTime);
        }

        private void OnDisable()
        {
            ReleaseAllOccluders();
            if (_baselineCaptured)
            {
                transform.position = _baselinePosition;
            }
        }

        private void OnDestroy()
        {
            ReleaseAllOccluders();
        }

        private void CaptureBaseline()
        {
            if (_baselineCaptured)
            {
                return;
            }

            _baselinePosition = transform.position;
            _baselineCaptured = true;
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
                    renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer ||
                    target != null && renderer.transform.IsChildOf(target))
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

        private void UpdateOcclusionFade(float deltaTime)
        {
            if (!occlusionFadeEnabled)
            {
                ReleaseAllOccluders();
                return;
            }

            BuildRendererMap();
            _activeOccluders.Clear();
            var cameraPosition = transform.position;
            ProbeOccluders(cameraPosition, target.position + Vector3.up * headProbeHeight);
            ProbeOccluders(cameraPosition, target.position + Vector3.up * torsoProbeHeight);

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

            var step = fadeDurationSeconds <= 0.0001f
                ? 1f
                : deltaTime / fadeDurationSeconds;
            foreach (var state in _fadeStates.Values)
            {
                var held = now - state.LastOccludedTime <= releaseDelaySeconds;
                var targetAlpha = _activeOccluders.Contains(state.Renderer) || held
                    ? occludedAlpha
                    : 1f;
                state.Alpha = Mathf.MoveTowards(state.Alpha, targetAlpha, step);
                state.ApplyAlpha();
            }
        }

        private void ProbeOccluders(Vector3 cameraPosition, Vector3 targetPosition)
        {
            var toTarget = targetPosition - cameraPosition;
            var distance = toTarget.magnitude;
            if (distance <= 0.01f || distance > maximumRayDistance)
            {
                return;
            }

            var direction = toTarget / distance;
            var hitCount = Physics.RaycastNonAlloc(
                cameraPosition,
                direction,
                _raycastHits,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
            for (var index = 0; index < hitCount; index++)
            {
                var collider = _raycastHits[index].collider;
                if (collider == null || collider.transform.IsChildOf(target))
                {
                    continue;
                }

                if (!IsFadeableColliderPath(GetPath(collider.transform)))
                {
                    continue;
                }

                if (TryResolveVisual(collider, out var renderer))
                {
                    _activeOccluders.Add(renderer);
                }
            }

            ProbeRendererBounds(cameraPosition, direction, distance);
        }

        private void ProbeRendererBounds(Vector3 cameraPosition, Vector3 direction, float distance)
        {
            var ray = new Ray(cameraPosition, direction);
            for (var index = 0; index < _boundsOcclusionCandidates.Count; index++)
            {
                var renderer = _boundsOcclusionCandidates[index];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                if (renderer.bounds.IntersectRay(ray, out var hitDistance) && hitDistance <= distance)
                {
                    _activeOccluders.Add(renderer);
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
                if (candidate == null)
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

        private void ReleaseAllOccluders()
        {
            foreach (var state in _fadeStates.Values)
            {
                state.Restore();
            }

            _fadeStates.Clear();
            _activeOccluders.Clear();
        }

        private static bool IsFadeableColliderPath(string path)
        {
            if (path.StartsWith("Village/Landmarks/", System.StringComparison.Ordinal) &&
                (path.Contains("/Collision/Buildings/") || path.Contains("/Collision/Props/")))
            {
                return true;
            }

            return path.StartsWith("Village/Environment/Collision/Trees/", System.StringComparison.Ordinal) ||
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
                    name = source.name + " (Player Occlusion Fade)"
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
