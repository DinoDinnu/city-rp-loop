using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MobileRP.City
{
    /// <summary>
    /// Day/night cycle manager. Drives a directional light (sun), sky exposure,
    /// and fog color based on time of day. Exposes events for NPC schedules.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class DayNight : MonoBehaviour
    {
        [Header("Time")]
        [Tooltip("Current hour 0-24.")]
        [Range(0f, 24f)] public float currentHour = 12f;
        [Tooltip("Game hours per real second. 60 = 1 min/sec, 24h day = 24 min real.")]
        public float timeScale = TimeManager.DefaultTimeScale;
        [Tooltip("If true, time advances automatically.")]
        public bool autoAdvance = true;

        [Header("Lighting Presets")]
        public LightPreset dawn;
        public LightPreset day;
        public LightPreset dusk;
        public LightPreset night;

        [Header("References")]
        public Light sunLight;
        public VolumeProfile volumeProfile;

        private Light _sun;
        private float _lastHour;

        public float CurrentHour => currentHour;
        public string CurrentPreset => TimeManager.PresetForHour(currentHour);

        public event System.Action<float> OnHourChanged;
        public event System.Action<string> OnPresetChanged;

        private void Awake()
        {
            _sun = sunLight != null ? sunLight : GetComponent<Light>();
            _sun.type = LightType.Directional;
            _lastHour = currentHour;
            TimeManager.SetCurrentHour(currentHour);
            ApplyPreset(CurrentPreset);
        }

        private void Update()
        {
            if (!autoAdvance) return;
            currentHour = Mathf.Repeat(currentHour + (timeScale / 3600f) * Time.deltaTime, 24f);
            TimeManager.SetCurrentHour(currentHour);
            if (Mathf.Abs(currentHour - _lastHour) >= 0.01f)
            {
                _lastHour = currentHour;
                OnHourChanged?.Invoke(currentHour);
                string preset = CurrentPreset;
                if (preset != TimeManager.PresetForHour(_lastHour - 0.01f))
                    OnPresetChanged?.Invoke(preset);
                ApplyPreset(preset);
            }
            UpdateSun();
        }

        private void UpdateSun()
        {
            if (_sun == null) return;
            _sun.transform.rotation = Quaternion.LookRotation(TimeManager.SunDirection(currentHour));
            float elev = TimeManager.SunElevation(currentHour);
            float t = Mathf.Clamp01(Mathf.InverseLerp(-10f, 30f, elev));
            _sun.intensity = Mathf.Lerp(night.intensity, day.intensity, t);
            _sun.color = Color.Lerp(night.color, day.color, t);
        }

        private void ApplyPreset(string presetName)
        {
            LightPreset preset = presetName switch
            {
                "Dawn" => dawn,
                "Day" => day,
                "Dusk" => dusk,
                _ => night
            };
            if (preset == null) return;

            RenderSettings.ambientLight = preset.ambient;
            RenderSettings.fogColor = preset.fogColor;
            RenderSettings.fogDensity = preset.fogDensity;

            if (volumeProfile != null)
            {
                // Fog override (URP uses meanFreePath = 1/density for exponential fog)
                if (volumeProfile.TryGet<Fog>(out var fog))
                {
                    fog.active = true;
                    fog.mode.Override(FogMode.Exponential);
                    fog.color.Override(preset.fogColor);
                    fog.meanFreePath.Override(1f / Mathf.Max(0.0001f, preset.fogDensity));
                }

                // Exposure override: map sun intensity (0-5) to EV100 exposure (-2 to 2)
                if (volumeProfile.TryGet<ColorAdjustments>(out var colorAdj))
                {
                    colorAdj.active = true;
                    float exposure = Mathf.Lerp(-2f, 2f, Mathf.InverseLerp(0f, 5f, preset.intensity));
                    colorAdj.postExposure.Override(exposure);
                }

                // Subtle color grading tint from sun color
                if (volumeProfile.TryGet<ColorGrading>(out var colorGrading))
                {
                    colorGrading.active = true;
                    colorGrading.colorFilter.Override(preset.color * 0.5f + Color.white * 0.5f);
                }
            }
        }

        /// <summary>Set time directly (e.g., from save load).</summary>
        public void SetHour(float hour24)
        {
            currentHour = Mathf.Repeat(hour24, 24f);
            _lastHour = currentHour;
            TimeManager.SetCurrentHour(currentHour);
            UpdateSun();
            ApplyPreset(CurrentPreset);
            OnHourChanged?.Invoke(currentHour);
            OnPresetChanged?.Invoke(CurrentPreset);
        }

        [System.Serializable]
        public struct LightPreset
        {
            public Color ambient;
            public Color fogColor;
            public float fogDensity;
            public Color color;
            public float intensity;
        }
    }
}