using System;
using System.Collections.Generic;
using Hearthvale.Core.WorldTime;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hearthvale.World
{
    public sealed class DayNightCycle : MonoBehaviour
    {
        private const float LocalLightEnableThreshold = 0.001f;
        private const float NightFillIntensity = 0.3f;
        private const string DirectionalLightPath = "Village/Lighting/Directional Light";
        private const string NightFillLightPath = "Village/Lighting/NightFill";
        private const string BonfireLightPath = "Village/Lighting/NightLights/Bonfire Light";
        private const string LanternLightPath = "Village/Lighting/NightLights/Lantern Light";

        [SerializeField] private Light directionalLight;
        [SerializeField] private Light nightFillLight;
        [SerializeField] private Light[] localLights = Array.Empty<Light>();

        private WorldTimeConfig _config;
        private bool _initialized;
        private Quaternion _baselineRotation;
        private Color _baselineSunColor;
        private float _baselineSunIntensity;
        private float _baselineShadowStrength;
        private NightFillBaseline _baselineNightFill;
        private LocalLightBaseline[] _baselineLocalLights;
        private Light _baselineRenderSun;
        private AmbientMode _baselineAmbientMode;
        private Color _baselineAmbientSky;
        private Color _baselineAmbientEquator;
        private Color _baselineAmbientGround;
        private float _baselineReflectionIntensity;
        private bool _baselineFog;
        private FogMode _baselineFogMode;
        private Color _baselineFogColor;
        private float _baselineFogDensity;
        private bool _previewActive;
        private int _previewHour;
        private DayNightVisualSample _currentVisualSample;
        private Color _lastAppliedBackground;

        public Light DirectionalLight => directionalLight;
        public Light NightFillLight => nightFillLight;
        public Light[] LocalLights => localLights == null ? Array.Empty<Light>() : (Light[])localLights.Clone();
        public bool IsInitialized => _initialized;
        public bool IsPreviewActive => _previewActive;
        public int PreviewHour => _previewHour;
        public DayNightVisualSample CurrentVisualSample => _currentVisualSample;
        public Color LastAppliedBackground => _lastAppliedBackground;

        public bool Initialize(WorldTimeConfig config, out string error)
        {
            Shutdown();

            if (config == null)
            {
                error = "WorldTimeConfig reference is missing.";
                return false;
            }

            if (directionalLight == null)
            {
                error = "Directional Light reference is missing.";
                return false;
            }

            if (!directionalLight.enabled || directionalLight.type != LightType.Directional)
            {
                error = "Directional Light must reference the enabled approved directional light.";
                return false;
            }

            var directionalPath = GetPath(directionalLight.transform);
            if (!string.Equals(directionalPath, DirectionalLightPath, StringComparison.Ordinal))
            {
                error = $"Directional Light must be at '{DirectionalLightPath}'; actual='{directionalPath}'.";
                return false;
            }

            if (!TryValidateNightFillLight(out error))
            {
                return false;
            }

            if (!TryValidateLocalLights(out error))
            {
                return false;
            }

            if (!TryValidateSceneLights(out error))
            {
                return false;
            }

            if (!config.TryValidate(out var fieldName, out var configError))
            {
                error = $"WorldTimeConfig field '{fieldName}' is invalid: {configError}";
                return false;
            }

            if (RenderSettings.sun != directionalLight)
            {
                error = "RenderSettings.sun must reference the approved directional light.";
                return false;
            }

            if (directionalLight.shadows != LightShadows.Soft)
            {
                error = "The approved directional light must retain soft shadows.";
                return false;
            }

            _config = config;
            _baselineRotation = directionalLight.transform.localRotation;
            _baselineSunColor = directionalLight.color;
            _baselineSunIntensity = directionalLight.intensity;
            _baselineShadowStrength = directionalLight.shadowStrength;
            _baselineNightFill = NightFillBaseline.Capture(nightFillLight);
            _baselineLocalLights = CaptureLocalLightBaselines(localLights);
            _baselineRenderSun = RenderSettings.sun;
            _baselineAmbientMode = RenderSettings.ambientMode;
            _baselineAmbientSky = RenderSettings.ambientSkyColor;
            _baselineAmbientEquator = RenderSettings.ambientEquatorColor;
            _baselineAmbientGround = RenderSettings.ambientGroundColor;
            _baselineReflectionIntensity = RenderSettings.reflectionIntensity;
            _baselineFog = RenderSettings.fog;
            _baselineFogMode = RenderSettings.fogMode;
            _baselineFogColor = RenderSettings.fogColor;
            _baselineFogDensity = RenderSettings.fogDensity;
            _initialized = true;
            _previewActive = false;
            error = null;
            return true;
        }

        public void ApplyAuthoritative(WorldTimeSnapshot snapshot)
        {
            if (!_initialized || _previewActive)
            {
                return;
            }

            ApplySample(_config.EvaluateVisualSample(snapshot.TotalGameSeconds));
        }

        public void SetPreview(int hour)
        {
            if (!_initialized)
            {
                throw new InvalidOperationException("DayNightCycle is not initialized.");
            }

            if (hour != 0 && hour != 6 && hour != 12 && hour != 18)
            {
                throw new ArgumentOutOfRangeException(nameof(hour), hour,
                    "Preview hour must be 00:00, 06:00, 12:00 or 18:00.");
            }

            _previewActive = true;
            _previewHour = hour;
            ApplySample(_config.EvaluateVisualSample(hour * WorldTimeConstants.SecondsPerHour));
        }

        public void ClearPreview(WorldTimeSnapshot authoritativeSnapshot)
        {
            if (!_initialized)
            {
                throw new InvalidOperationException("DayNightCycle is not initialized.");
            }

            _previewActive = false;
            ApplyAuthoritative(authoritativeSnapshot);
        }

        public void Shutdown()
        {
            if (!_initialized)
            {
                return;
            }

            _previewActive = false;
            _initialized = false;
            _config = null;

            if (directionalLight != null)
            {
                directionalLight.transform.localRotation = _baselineRotation;
                directionalLight.color = _baselineSunColor;
                directionalLight.intensity = _baselineSunIntensity;
                directionalLight.shadowStrength = _baselineShadowStrength;
            }

            _baselineNightFill.Restore(nightFillLight);

            if (localLights != null && _baselineLocalLights != null)
            {
                for (var index = 0; index < localLights.Length && index < _baselineLocalLights.Length; index++)
                {
                    RestoreLocalLight(localLights[index], _baselineLocalLights[index]);
                }
            }

            if (RenderSettings.sun == _baselineRenderSun)
            {
                RenderSettings.sun = _baselineRenderSun;
                RenderSettings.ambientMode = _baselineAmbientMode;
                RenderSettings.ambientSkyColor = _baselineAmbientSky;
                RenderSettings.ambientEquatorColor = _baselineAmbientEquator;
                RenderSettings.ambientGroundColor = _baselineAmbientGround;
                RenderSettings.reflectionIntensity = _baselineReflectionIntensity;
                RenderSettings.fog = _baselineFog;
                RenderSettings.fogMode = _baselineFogMode;
                RenderSettings.fogColor = _baselineFogColor;
                RenderSettings.fogDensity = _baselineFogDensity;

            }
            else if (RenderSettings.sun != null)
            {
                Debug.LogWarning(
                    "DayNightCycle skipped restoring global RenderSettings because another owner replaced RenderSettings.sun.",
                    this);
            }

            _baselineLocalLights = null;
        }

        private bool TryValidateNightFillLight(out string error)
        {
            if (nightFillLight == null)
            {
                error = "NightFill Light reference is missing.";
                return false;
            }

            if (nightFillLight == directionalLight || ContainsReference(localLights, nightFillLight))
            {
                error = "NightFill Light reference must not reuse the primary directional or local light reference.";
                return false;
            }

            if (!nightFillLight.enabled ||
                nightFillLight.type != LightType.Directional ||
                nightFillLight.shadows != LightShadows.None)
            {
                error = "NightFill must reference the enabled approved Directional Light with shadows disabled.";
                return false;
            }

            var actualPath = GetPath(nightFillLight.transform);
            if (!string.Equals(actualPath, NightFillLightPath, StringComparison.Ordinal))
            {
                error = $"NightFill Light must be at '{NightFillLightPath}'; actual='{actualPath}'.";
                return false;
            }

            error = null;
            return true;
        }

        private bool TryValidateLocalLights(out string error)
        {
            if (localLights == null || localLights.Length != 2)
            {
                error = $"Exactly two approved local Point Lights are required; actual={localLights?.Length ?? 0}.";
                return false;
            }

            for (var index = 0; index < localLights.Length; index++)
            {
                var localLight = localLights[index];
                if (localLight == null)
                {
                    error = $"Approved local Point Light at index {index} is missing.";
                    return false;
                }

                if (localLight.type != LightType.Point)
                {
                    error = $"Approved local Light at '{GetPath(localLight.transform)}' must be Point type.";
                    return false;
                }

                var expectedPath = index == 0 ? BonfireLightPath : LanternLightPath;
                var actualPath = GetPath(localLight.transform);
                if (!string.Equals(actualPath, expectedPath, StringComparison.Ordinal))
                {
                    error = $"Approved local Point Light at index {index} must be at '{expectedPath}'; actual='{actualPath}'.";
                    return false;
                }

                for (var prior = 0; prior < index; prior++)
                {
                    if (localLights[prior] == localLight)
                    {
                        error = $"Approved local Point Light reference is duplicated at indices {prior} and {index}.";
                        return false;
                    }
                }
            }

            error = null;
            return true;
        }

        private bool TryValidateSceneLights(out string error)
        {
            var scene = directionalLight.gameObject.scene;
            if (!scene.IsValid())
            {
                error = "The approved directional light must belong to a valid scene.";
                return false;
            }

            for (var index = 0; index < localLights.Length; index++)
            {
                if (localLights[index].gameObject.scene != scene)
                {
                    error = $"Approved local Point Light must belong to the directional light scene: {GetPath(localLights[index].transform)}.";
                    return false;
                }
            }

            if (nightFillLight.gameObject.scene != scene)
            {
                error = "NightFill Light must belong to the directional light scene.";
                return false;
            }

            // Unity invokes scene-object OnEnable before Scene.isLoaded becomes true.
            // Referential validation above is safe in that phase; defer the full scan until loaded.
            if (!scene.isLoaded)
            {
                error = null;
                return true;
            }

            var sceneLights = new List<Light>();
            var roots = scene.GetRootGameObjects();
            for (var rootIndex = 0; rootIndex < roots.Length; rootIndex++)
            {
                sceneLights.AddRange(roots[rootIndex].GetComponentsInChildren<Light>(true));
            }

            var enabledDirectionalCount = 0;
            for (var index = 0; index < sceneLights.Count; index++)
            {
                var candidate = sceneLights[index];
                if (candidate == null)
                {
                    continue;
                }

                if (candidate.type == LightType.Directional && candidate.enabled)
                {
                    enabledDirectionalCount++;
                    if (candidate != directionalLight && candidate != nightFillLight)
                    {
                        error = $"An unapproved enabled directional light is not allowed: {GetPath(candidate.transform)}.";
                        return false;
                    }
                }

                if (candidate != directionalLight &&
                    candidate != nightFillLight &&
                    !ContainsReference(localLights, candidate))
                {
                    error = $"Unapproved scene Light is not allowed: {GetPath(candidate.transform)} ({candidate.type}).";
                    return false;
                }
            }

            if (enabledDirectionalCount != 2)
            {
                error = $"Exactly two approved enabled directional lights are required; actual={enabledDirectionalCount}.";
                return false;
            }

            if (sceneLights.Count != 4)
            {
                error = $"Village lighting must contain exactly four Lights; actual={sceneLights.Count}.";
                return false;
            }

            for (var index = 0; index < localLights.Length; index++)
            {
                if (!ContainsReference(sceneLights, localLights[index]))
                {
                    error = $"Approved local Point Light is not present in the active scene lighting set: {GetPath(localLights[index].transform)}.";
                    return false;
                }
            }

            if (!ContainsReference(sceneLights, nightFillLight))
            {
                error = $"Approved NightFill Light is not present in the active scene lighting set: {GetPath(nightFillLight.transform)}.";
                return false;
            }

            error = null;
            return true;
        }

        private void ApplySample(DayNightVisualSample sample)
        {
            _currentVisualSample = sample;
            _lastAppliedBackground = sample.AmbientSky;
            directionalLight.color = sample.SunColor;
            directionalLight.intensity = sample.SunIntensity;
            nightFillLight.enabled = true;
            nightFillLight.type = LightType.Directional;
            nightFillLight.shadows = LightShadows.None;
            nightFillLight.intensity = NightFillIntensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sample.AmbientSky;
            RenderSettings.ambientEquatorColor = sample.AmbientEquator;
            RenderSettings.ambientGroundColor = sample.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = sample.AmbientSky;
            RenderSettings.fogDensity = 0.001f;
            RenderSettings.sun = directionalLight;

            var localIntensityFactor = Mathf.Clamp01(sample.LocalLightIntensity);
            for (var index = 0; index < localLights.Length; index++)
            {
                var localLight = localLights[index];
                if (localLight == null)
                {
                    continue;
                }

                var baseline = _baselineLocalLights[index];
                if (localIntensityFactor > LocalLightEnableThreshold)
                {
                    localLight.intensity = baseline.Intensity * localIntensityFactor;
                    localLight.enabled = true;
                }
                else
                {
                    localLight.intensity = baseline.Intensity;
                    localLight.enabled = false;
                }
            }
        }

        private static LocalLightBaseline[] CaptureLocalLightBaselines(Light[] lights)
        {
            var baselines = new LocalLightBaseline[lights.Length];
            for (var index = 0; index < lights.Length; index++)
            {
                var light = lights[index];
                baselines[index] = new LocalLightBaseline(
                    light.enabled,
                    light.color,
                    light.intensity,
                    light.range,
                    light.shadows,
                    light.shadowStrength);
            }

            return baselines;
        }

        private readonly struct NightFillBaseline
        {
            private NightFillBaseline(
                bool enabled,
                LightType type,
                Quaternion localRotation,
                Color color,
                float intensity,
                LightShadows shadows,
                float shadowStrength)
            {
                Enabled = enabled;
                Type = type;
                LocalRotation = localRotation;
                Color = color;
                Intensity = intensity;
                Shadows = shadows;
                ShadowStrength = shadowStrength;
            }

            public bool Enabled { get; }
            public LightType Type { get; }
            public Quaternion LocalRotation { get; }
            public Color Color { get; }
            public float Intensity { get; }
            public LightShadows Shadows { get; }
            public float ShadowStrength { get; }

            public static NightFillBaseline Capture(Light light)
            {
                return new NightFillBaseline(
                    light.enabled,
                    light.type,
                    light.transform.localRotation,
                    light.color,
                    light.intensity,
                    light.shadows,
                    light.shadowStrength);
            }

            public void Restore(Light light)
            {
                if (light == null)
                {
                    return;
                }

                light.enabled = Enabled;
                light.type = Type;
                light.transform.localRotation = LocalRotation;
                light.color = Color;
                light.intensity = Intensity;
                light.shadows = Shadows;
                light.shadowStrength = ShadowStrength;
            }
        }

        private static void RestoreLocalLight(Light light, LocalLightBaseline baseline)
        {
            if (light == null)
            {
                return;
            }

            light.enabled = baseline.Enabled;
            light.color = baseline.Color;
            light.intensity = baseline.Intensity;
            light.range = baseline.Range;
            light.shadows = baseline.Shadows;
            light.shadowStrength = baseline.ShadowStrength;
        }

        private static bool ContainsReference(IReadOnlyList<Light> lights, Light candidate)
        {
            if (lights == null || candidate == null)
            {
                return false;
            }

            for (var index = 0; index < lights.Count; index++)
            {
                if (lights[index] == candidate)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        private static string GetPath(Transform transform)
        {
            if (transform == null)
            {
                return "<missing>";
            }

            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }

        private struct LocalLightBaseline
        {
            public LocalLightBaseline(
                bool enabled,
                Color color,
                float intensity,
                float range,
                LightShadows shadows,
                float shadowStrength)
            {
                Enabled = enabled;
                Color = color;
                Intensity = intensity;
                Range = range;
                Shadows = shadows;
                ShadowStrength = shadowStrength;
            }

            public bool Enabled;
            public Color Color;
            public float Intensity;
            public float Range;
            public LightShadows Shadows;
            public float ShadowStrength;
        }
    }
}
