using UnityEngine;
using UnityEngine.Audio;
using MobileRP.Audio;

namespace MobileRP.City
{
    /// <summary>
    /// Cheap weather system: Clear and Rain states with visual/audio effects.
    /// Designed for low-end Android: single particle system, low particle count,
    /// shader-based screen rain as fallback, audio routed through mixer.
    /// </summary>
    public sealed class Weather : MonoBehaviour
    {
        public enum WeatherType { Clear, Rain }

        [Header("Weather Settings")]
        [Tooltip("Current weather type.")]
        public WeatherType currentWeather = WeatherType.Clear;
        [Tooltip("Minimum seconds before weather can change.")]
        public float minWeatherDuration = 120f;
        [Tooltip("Maximum seconds before weather can change.")]
        public float maxWeatherDuration = 300f;
        [Tooltip("Chance of rain when rolling new weather (0-1).")]
        public float rainChance = 0.3f;
        [Tooltip("Auto-cycle weather over time.")]
        public bool autoCycle = true;

        [Header("Rain Visuals")]
        [Tooltip("Particle system for rain (world-space, follows camera).")]
        public ParticleSystem rainParticles;
        [Tooltip("Max particles for rain (lower = cheaper).")]
        public int maxRainParticles = 800;
        [Tooltip("Rain emission rate per second.")]
        public float rainEmissionRate = 400f;
        [Tooltip("Rain particle lifetime (seconds).")]
        public float rainLifetime = 1.5f;
        [Tooltip("Rain particle speed.")]
        public float rainSpeed = 20f;
        [Tooltip("Enable screen-space rain shader fallback (cheaper on very low end).")]
        public bool useScreenRainFallback = false;
        [Tooltip("Material for screen-space rain (optional).")]
        public Material screenRainMaterial;

        [Header("Rain Audio")]
        [Tooltip("Audio clip for rain loop.")]
        public AudioClip rainClip;
        [Tooltip("Mixer group for rain (uses Ambient group).")]
        public AudioMixerGroup rainMixerGroup;
        [Tooltip("Fade in/out duration for rain audio (seconds).")]
        public float audioFadeDuration = 2f;

        [Header("References")]
        [Tooltip("DayNight reference to sync weather with time (e.g., more rain at night).")]
        public DayNight dayNight;

        private WeatherType _targetWeather;
        private float _weatherTimer;
        private float _weatherDuration;
        private AudioSource _rainAudio;
        private float _targetRainVolume;
        private bool _transitioning;
        private Camera _mainCamera;
        private Material _screenRainMatInstance;

        public WeatherType CurrentWeather => currentWeather;
        public event System.Action<WeatherType> OnWeatherChanged;

        private void Awake()
        {
            _mainCamera = Camera.main;
            SetupRainParticles();
            SetupRainAudio();
            SetupScreenRainFallback();
            RollNextWeather();
        }

        private void Start()
        {
            if (dayNight != null)
            {
                dayNight.OnPresetChanged += OnDayNightPresetChanged;
            }
            ApplyWeather(currentWeather, instant: true);
        }

        private void OnDayNightPresetChanged(string preset)
        {
            // Slightly increase rain chance at night/dusk
            if (preset == "Night" || preset == "Dusk")
                rainChance = 0.4f;
            else
                rainChance = 0.25f;
        }

        private void SetupRainParticles()
        {
            if (rainParticles == null)
            {
                var go = new GameObject("RainParticles");
                go.transform.SetParent(transform, false);
                rainParticles = go.AddComponent<ParticleSystem>();
            }
            var main = rainParticles.main;
            main.maxParticles = maxRainParticles;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = rainLifetime;
            main.startSpeed = rainSpeed;
            main.startSize = 0.15f;
            main.startColor = new Color(1f, 1f, 1f, 0.4f);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = rainParticles.emission;
            emission.rateOverTime = 0f;

            var shape = rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 1f, 30f);
            shape.position = new Vector3(0f, 15f, 0f);
            shape.rotation = new Vector3(0f, 0f, 0f);

            var velocity = rainParticles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-rainSpeed);

            rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void SetupRainAudio()
        {
            _rainAudio = gameObject.AddComponent<AudioSource>();
            _rainAudio.clip = rainClip;
            _rainAudio.loop = true;
            _rainAudio.playOnAwake = false;
            _rainAudio.spatialBlend = 0f; // 2D ambient
            if (rainMixerGroup != null) _rainAudio.outputAudioMixerGroup = rainMixerGroup;
            else if (MobileRP.Audio.AudioSettings.Instance != null) _rainAudio.outputAudioMixerGroup = MobileRP.Audio.AudioSettings.Instance.GetGroup("Ambient");
            _rainAudio.volume = 0f;
        }

        private void SetupScreenRainFallback()
        {
            if (useScreenRainFallback && screenRainMaterial != null)
            {
                _screenRainMatInstance = new Material(screenRainMaterial);
            }
        }

        private void Update()
        {
            if (!autoCycle) return;

            _weatherTimer += Time.deltaTime;
            if (_weatherTimer >= _weatherDuration)
            {
                RollNextWeather();
            }

            // Follow camera with rain particles
            if (rainParticles != null && _mainCamera != null)
            {
                var pos = _mainCamera.transform.position;
                pos.y = 15f; // keep above camera
                rainParticles.transform.position = pos;
            }

            // Fade rain audio
            if (_rainAudio != null && Mathf.Abs(_rainAudio.volume - _targetRainVolume) > 0.01f)
            {
                _rainAudio.volume = Mathf.MoveTowards(_rainAudio.volume, _targetRainVolume, Time.deltaTime / audioFadeDuration);
            }
        }

        private void RollNextWeather()
        {
            _weatherTimer = 0f;
            _weatherDuration = Random.Range(minWeatherDuration, maxWeatherDuration);
            _targetWeather = (Random.value < rainChance) ? WeatherType.Rain : WeatherType.Clear;
            TransitionTo(_targetWeather);
        }

        /// <summary>Force a specific weather type (e.g., from event pack).</summary>
        public void ForceWeather(WeatherType type, float durationSeconds = -1f)
        {
            _targetWeather = type;
            if (durationSeconds > 0f)
            {
                _weatherDuration = durationSeconds;
                _weatherTimer = 0f;
            }
            TransitionTo(type);
        }

        private void TransitionTo(WeatherType newWeather)
        {
            if (newWeather == currentWeather && !_transitioning) return;
            _transitioning = true;
            StartCoroutine(TransitionRoutine(newWeather));
        }

        private System.Collections.IEnumerator TransitionRoutine(WeatherType newWeather)
        {
            float t = 0f;
            float dur = 3f;
            WeatherType oldWeather = currentWeather;

            // Fade out old
            if (oldWeather == WeatherType.Rain)
            {
                _targetRainVolume = 0f;
                var emission = rainParticles.emission;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float k = 1f - t / dur;
                    emission.rateOverTime = Mathf.Lerp(0f, rainEmissionRate, k);
                    yield return null;
                }
                rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            currentWeather = newWeather;
            OnWeatherChanged?.Invoke(newWeather);

            // Fade in new
            if (newWeather == WeatherType.Rain)
            {
                rainParticles.Play();
                var emission = rainParticles.emission;
                t = 0f;
                _targetRainVolume = 0.6f; // base volume, scaled by mixer
                if (!_rainAudio.isPlaying) _rainAudio.Play();
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float k = t / dur;
                    emission.rateOverTime = Mathf.Lerp(0f, rainEmissionRate, k);
                    yield return null;
                }
                emission.rateOverTime = rainEmissionRate;
            }

            _transitioning = false;
        }

        private void ApplyWeather(WeatherType type, bool instant)
        {
            if (type == WeatherType.Rain)
            {
                rainParticles.Play();
                var emission = rainParticles.emission;
                emission.rateOverTime = instant ? rainEmissionRate : 0f;
                _targetRainVolume = 0.6f;
                if (!_rainAudio.isPlaying) _rainAudio.Play();
                if (instant) _rainAudio.volume = _targetRainVolume;
            }
            else
            {
                rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _targetRainVolume = 0f;
                if (instant) _rainAudio.volume = 0f;
            }
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (useScreenRainFallback && _screenRainMatInstance != null && currentWeather == WeatherType.Rain)
            {
                Graphics.Blit(src, dest, _screenRainMatInstance);
            }
            else
            {
                Graphics.Blit(src, dest);
            }
        }

        private void OnDestroy()
        {
            if (dayNight != null) dayNight.OnPresetChanged -= OnDayNightPresetChanged;
            if (_screenRainMatInstance != null) Destroy(_screenRainMatInstance);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maxRainParticles = Mathf.Clamp(maxRainParticles, 100, 2000);
            rainEmissionRate = Mathf.Clamp(rainEmissionRate, 50f, 1000f);
            rainChance = Mathf.Clamp01(rainChance);
        }
#endif
    }
}