using System;
using Hearthvale.Core.WorldTime;
using UnityEngine;

namespace Hearthvale.World
{
    [Serializable]
    public struct DayNightVisualSample
    {
        [SerializeField] private float hour;
        [SerializeField] private Vector3 sunEuler;
        [SerializeField] private Color sunColor;
        [SerializeField, Min(0f)] private float sunIntensity;
        [SerializeField] private Color ambientSky;
        [SerializeField] private Color ambientEquator;
        [SerializeField] private Color ambientGround;
        [SerializeField, Range(0f, 1f)] private float localLightIntensity;

        public DayNightVisualSample(
            float hour,
            Vector3 sunEuler,
            Color sunColor,
            float sunIntensity,
            Color ambientSky,
            Color ambientEquator,
            Color ambientGround,
            float localLightIntensity)
        {
            this.hour = hour;
            this.sunEuler = sunEuler;
            this.sunColor = sunColor;
            this.sunIntensity = sunIntensity;
            this.ambientSky = ambientSky;
            this.ambientEquator = ambientEquator;
            this.ambientGround = ambientGround;
            this.localLightIntensity = localLightIntensity;
        }

        public float Hour => hour;
        public Vector3 SunEuler => sunEuler;
        public Color SunColor => sunColor;
        public float SunIntensity => sunIntensity;
        public Color AmbientSky => ambientSky;
        public Color AmbientEquator => ambientEquator;
        public Color AmbientGround => ambientGround;
        public float LocalLightIntensity => localLightIntensity;
    }

    [CreateAssetMenu(fileName = "WorldTimeConfig", menuName = "Hearthvale/World Time Config")]
    public sealed class WorldTimeConfig : ScriptableObject
    {
        public const int RequiredMaxAdvanceGameDays = 7;

        [Header("Authoritative Time")]
        [SerializeField, Range(WorldTimeConstants.MinDay, WorldTimeConstants.MaxDay)] private int initialDay = WorldTimeConstants.MinDay;
        [SerializeField, Range(0, 23)] private int initialHour = 8;
        [SerializeField, Range(0, 59)] private int initialMinute;
        [SerializeField, Range(0, 59)] private int initialSecond;
        [SerializeField, Min(0.001f)] private double gameSecondsPerRealSecond = 60d;
        [SerializeField] private WorldTimeScale[] allowedTimeScales =
        {
            WorldTimeScale.One,
            WorldTimeScale.Two,
            WorldTimeScale.Four,
            WorldTimeScale.Ten
        };
        [SerializeField] private WorldTimeScale initialTimeScale = WorldTimeScale.One;
        [SerializeField, Range(1, RequiredMaxAdvanceGameDays)] private int maxAdvanceGameDays = RequiredMaxAdvanceGameDays;

        [Header("Day-Night Visual Sampling")]
        [SerializeField] private DayNightVisualSample[] visualSamples = Array.Empty<DayNightVisualSample>();

        public int InitialDay => initialDay;
        public int InitialHour => initialHour;
        public int InitialMinute => initialMinute;
        public int InitialSecond => initialSecond;
        public double GameSecondsPerRealSecond => gameSecondsPerRealSecond;
        public WorldTimeScale InitialTimeScale => initialTimeScale;
        public int MaxAdvanceGameDays => maxAdvanceGameDays;
        public double MaxAdvanceGameSeconds => maxAdvanceGameDays * WorldTimeConstants.SecondsPerDay;
        public WorldTimeScale[] AllowedTimeScales =>
            allowedTimeScales == null ? Array.Empty<WorldTimeScale>() : (WorldTimeScale[])allowedTimeScales.Clone();

        public double InitialTotalGameSeconds =>
            (initialDay - 1) * WorldTimeConstants.SecondsPerDay +
            initialHour * WorldTimeConstants.SecondsPerHour +
            initialMinute * WorldTimeConstants.SecondsPerMinute +
            initialSecond;

        public bool TryValidate(out string fieldName, out string message)
        {
            if (initialDay < WorldTimeConstants.MinDay || initialDay > WorldTimeConstants.MaxDay)
            {
                fieldName = nameof(initialDay);
                message = $"Initial day must be within {WorldTimeConstants.MinDay}..{WorldTimeConstants.MaxDay}.";
                return false;
            }

            if (initialHour < 0 || initialHour > 23 || initialMinute < 0 || initialMinute > 59 ||
                initialSecond < 0 || initialSecond > 59)
            {
                fieldName = nameof(initialHour);
                message = "Initial time must use hour 0..23, minute 0..59 and second 0..59.";
                return false;
            }

            if (double.IsNaN(gameSecondsPerRealSecond) || double.IsInfinity(gameSecondsPerRealSecond) ||
                gameSecondsPerRealSecond <= 0d || gameSecondsPerRealSecond > 1_000_000d)
            {
                fieldName = nameof(gameSecondsPerRealSecond);
                message = "Game seconds per real second must be finite, greater than zero and no more than 1,000,000.";
                return false;
            }

            if (maxAdvanceGameDays < 1 || maxAdvanceGameDays > RequiredMaxAdvanceGameDays)
            {
                fieldName = nameof(maxAdvanceGameDays);
                message = $"Maximum advance must be within 1..{RequiredMaxAdvanceGameDays} game days.";
                return false;
            }

            if (allowedTimeScales == null || allowedTimeScales.Length == 0)
            {
                fieldName = nameof(allowedTimeScales);
                message = "At least one allowed time scale must be configured.";
                return false;
            }

            for (var index = 0; index < allowedTimeScales.Length; index++)
            {
                var scale = allowedTimeScales[index];
                if (scale != WorldTimeScale.One && scale != WorldTimeScale.Two &&
                    scale != WorldTimeScale.Four && scale != WorldTimeScale.Ten)
                {
                    fieldName = nameof(allowedTimeScales);
                    message = $"Allowed time scale at index {index} must be 1x, 2x, 4x or 10x.";
                    return false;
                }

                for (var prior = 0; prior < index; prior++)
                {
                    if (allowedTimeScales[prior] == scale)
                    {
                        fieldName = nameof(allowedTimeScales);
                        message = $"Allowed time scale {scale} is duplicated.";
                        return false;
                    }
                }
            }

            if (!ContainsAllowedScale(initialTimeScale))
            {
                fieldName = nameof(initialTimeScale);
                message = $"Initial time scale {initialTimeScale} is not included in allowed time scales.";
                return false;
            }

            if (visualSamples == null || visualSamples.Length < 2)
            {
                fieldName = nameof(visualSamples);
                message = "At least two ordered day-night visual samples are required.";
                return false;
            }

            var requiredHours = new[] { 0f, 6f, 8f, 12f, 18f };
            var previousHour = -1f;
            for (var index = 0; index < visualSamples.Length; index++)
            {
                var sample = visualSamples[index];
                if (float.IsNaN(sample.Hour) || float.IsInfinity(sample.Hour) ||
                    sample.Hour < 0f || sample.Hour >= 24f)
                {
                    fieldName = nameof(visualSamples);
                    message = $"Visual sample {index} hour must be finite and within [0, 24).";
                    return false;
                }

                if (sample.Hour <= previousHour)
                {
                    fieldName = nameof(visualSamples);
                    message = "Visual samples must be strictly ordered by hour.";
                    return false;
                }

                previousHour = sample.Hour;
                if (!IsValidColor(sample.SunColor) || !IsValidColor(sample.AmbientSky) ||
                    !IsValidColor(sample.AmbientEquator) || !IsValidColor(sample.AmbientGround) ||
                    float.IsNaN(sample.SunIntensity) || float.IsInfinity(sample.SunIntensity) ||
                    sample.SunIntensity < 0f || sample.SunIntensity > 10f ||
                    float.IsNaN(sample.LocalLightIntensity) || float.IsInfinity(sample.LocalLightIntensity) ||
                    sample.LocalLightIntensity < 0f || sample.LocalLightIntensity > 1f)
                {
                    fieldName = nameof(visualSamples);
                    message = $"Visual sample {index} contains an invalid color, sun intensity or local light intensity.";
                    return false;
                }
            }

            for (var requiredIndex = 0; requiredIndex < requiredHours.Length; requiredIndex++)
            {
                if (!ContainsVisualHour(requiredHours[requiredIndex]))
                {
                    fieldName = nameof(visualSamples);
                    message = $"Visual samples must include the required reference hour {requiredHours[requiredIndex]:00}:00.";
                    return false;
                }
            }

            fieldName = null;
            message = null;
            return true;
        }

        public bool IsTimeScaleAllowed(WorldTimeScale scale)
        {
            return ContainsAllowedScale(scale);
        }

        public DayNightVisualSample EvaluateVisualSample(double totalGameSeconds)
        {
            if (double.IsNaN(totalGameSeconds) || double.IsInfinity(totalGameSeconds) || totalGameSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(totalGameSeconds));
            }

            if (visualSamples == null || visualSamples.Length < 2)
            {
                throw new InvalidOperationException("WorldTimeConfig has no valid day-night visual samples.");
            }

            var secondsIntoDay = totalGameSeconds % WorldTimeConstants.SecondsPerDay;
            var hour = (float)(secondsIntoDay / WorldTimeConstants.SecondsPerHour);

            var upperIndex = 0;
            while (upperIndex < visualSamples.Length && visualSamples[upperIndex].Hour <= hour)
            {
                upperIndex++;
            }

            DayNightVisualSample lower;
            DayNightVisualSample upper;
            float lowerHour;
            float upperHour;
            if (upperIndex == 0)
            {
                lower = visualSamples[visualSamples.Length - 1];
                upper = visualSamples[0];
                lowerHour = lower.Hour - 24f;
                upperHour = upper.Hour;
            }
            else if (upperIndex == visualSamples.Length)
            {
                lower = visualSamples[visualSamples.Length - 1];
                upper = visualSamples[0];
                lowerHour = lower.Hour;
                upperHour = upper.Hour + 24f;
            }
            else
            {
                lower = visualSamples[upperIndex - 1];
                upper = visualSamples[upperIndex];
                lowerHour = lower.Hour;
                upperHour = upper.Hour;
            }

            var denominator = upperHour - lowerHour;
            var t = denominator <= 0f ? 0f : Mathf.Clamp01((hour - lowerHour) / denominator);
            var fixedEuler = visualSamples[0].SunEuler;
            for (var index = 1; index < visualSamples.Length; index++)
            {
                if (Quaternion.Angle(Quaternion.Euler(fixedEuler), Quaternion.Euler(visualSamples[index].SunEuler)) > 0.01f)
                {
                    throw new InvalidOperationException(
                        "Day-night visual samples must use one fixed main-light direction.");
                }
            }

            return new DayNightVisualSample(
                hour,
                fixedEuler,
                Color.Lerp(lower.SunColor, upper.SunColor, t),
                Mathf.Lerp(lower.SunIntensity, upper.SunIntensity, t),
                Color.Lerp(lower.AmbientSky, upper.AmbientSky, t),
                Color.Lerp(lower.AmbientEquator, upper.AmbientEquator, t),
                Color.Lerp(lower.AmbientGround, upper.AmbientGround, t),
                Mathf.Lerp(lower.LocalLightIntensity, upper.LocalLightIntensity, t));
        }

        public void ResetToDefaults()
        {
            initialDay = WorldTimeConstants.MinDay;
            initialHour = 8;
            initialMinute = 0;
            initialSecond = 0;
            gameSecondsPerRealSecond = 60d;
            allowedTimeScales = new[]
            {
                WorldTimeScale.One,
                WorldTimeScale.Two,
                WorldTimeScale.Four,
                WorldTimeScale.Ten
            };
            initialTimeScale = WorldTimeScale.One;
            maxAdvanceGameDays = RequiredMaxAdvanceGameDays;
            visualSamples = new[]
            {
                new DayNightVisualSample(
                    0f,
                    new Vector3(50f, 330f, 0f),
                    new Color(0.20f, 0.25f, 0.38f),
                    0.06f,
                    new Color(0.18f, 0.22f, 0.32f),
                    new Color(0.20f, 0.19f, 0.17f),
                    new Color(0.10f, 0.10f, 0.12f),
                    1.00f),
                new DayNightVisualSample(
                    6f,
                    new Vector3(50f, 330f, 0f),
                    new Color(1.00f, 0.62f, 0.40f),
                    0.55f,
                    new Color(0.52f, 0.38f, 0.24f),
                    new Color(0.50f, 0.38f, 0.28f),
                    new Color(0.20f, 0.17f, 0.13f),
                    0.20f),
                new DayNightVisualSample(
                    8f,
                    new Vector3(50f, 330f, 0f),
                    new Color(1.00f, 0.93f, 0.82f),
                    1.25f,
                    new Color(0.78f, 0.62f, 0.42f),
                    new Color(0.72f, 0.68f, 0.58f),
                    new Color(0.34f, 0.31f, 0.24f),
                    0f),
                new DayNightVisualSample(
                    12f,
                    new Vector3(50f, 330f, 0f),
                    new Color(1.00f, 0.98f, 0.92f),
                    1.45f,
                    new Color(0.94f, 0.78f, 0.50f),
                    new Color(0.79f, 0.75f, 0.65f),
                    new Color(0.37f, 0.35f, 0.27f),
                    0f),
                new DayNightVisualSample(
                    18f,
                    new Vector3(50f, 330f, 0f),
                    new Color(1.00f, 0.48f, 0.24f),
                    0.72f,
                    new Color(0.62f, 0.38f, 0.30f),
                    new Color(0.63f, 0.38f, 0.24f),
                    new Color(0.19f, 0.15f, 0.12f),
                    0.35f)
            };
        }

        private bool ContainsAllowedScale(WorldTimeScale scale)
        {
            if (allowedTimeScales == null)
            {
                return false;
            }

            for (var index = 0; index < allowedTimeScales.Length; index++)
            {
                if (allowedTimeScales[index] == scale)
                {
                    return true;
                }
            }

            return false;
        }

        private bool ContainsVisualHour(float hour)
        {
            if (visualSamples == null)
            {
                return false;
            }

            for (var index = 0; index < visualSamples.Length; index++)
            {
                if (Mathf.Abs(visualSamples[index].Hour - hour) <= 0.0001f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidColor(Color color)
        {
            return IsFiniteInUnitRange(color.r) && IsFiniteInUnitRange(color.g) &&
                   IsFiniteInUnitRange(color.b) && IsFiniteInUnitRange(color.a);
        }

        private static bool IsFiniteInUnitRange(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f && value <= 1f;
        }
    }
}


