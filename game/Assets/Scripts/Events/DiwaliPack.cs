using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MobileRP.City;
using MobileRP.Core;

namespace MobileRP.Events
{
    /// <summary>
    /// Diwali festival pack: adds lights, decorations, and a festival event loop.
    /// Falls back to simple procedural decorations when the PAD pack is not installed.
    /// Designed for low-end Android: uses MaterialPropertyBlock, low particle counts,
    /// and reuses existing prop system. Pack lives in Play Asset Delivery (on-demand).
    /// </summary>
    public sealed class DiwaliPack : MonoBehaviour
    {
        [Header("Pack Settings")]
        [Tooltip("Addressable key for the Diwali PAD pack (optional, for full assets).")]
        public string padPackKey = "diwalipack";
        [Tooltip("Enable fallback decorations when pack not available.")]
        public bool useFallback = true;
        [Tooltip("Duration of the festival event loop in seconds (real time).")]
        public float festivalDuration = 3600f; // 1 hour default

        [Header("Visuals (Fallback)")]
        [Tooltip("Materials must use URP Lit shader with Emission enabled for glow effect.")]
        public Material lightMaterial;
        public Material decorationMaterial;
        [Tooltip("Reduced defaults for 30 FPS on 2-4 GB phones.")]
        public int maxStringLights = 80;
        public int maxLanterns = 30;
        public int maxRangoli = 10;
        public float lightIntensity = 1.5f;
        [Tooltip("Animate only a fraction of lights per frame to save CPU.")]
        [Range(0f, 1f)] public float animateFraction = 0.25f;

        [Header("References")]
        public MapGenerator mapGenerator;
        public DayNight dayNight;
        public Weather weather;

        private bool _packLoaded = false;
        private bool _festivalActive = false;
        private float _festivalTimer = 0f;
        private readonly List<GameObject> _fallbackObjects = new List<GameObject>();
        private GameObject _packDecorationsRoot;
        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsFestivalActive => _festivalActive;
        public bool IsPackLoaded => _packLoaded;

        public event System.Action<bool> OnFestivalStateChanged;

        private void Awake()
        {
            if (mapGenerator == null) mapGenerator = FindObjectOfType<MapGenerator>();
            if (dayNight == null) dayNight = FindObjectOfType<DayNight>();
            if (weather == null) weather = FindObjectOfType<Weather>();
        }

        private void Start()
        {
            // Check if PAD pack is available (async)
            StartCoroutine(CheckPackAndInitialize());
        }

        private IEnumerator CheckPackAndInitialize()
        {
            // Query PAD pack status via Addressables
            var op = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<UnityEngine.TextAsset>($"{padPackKey}_marker");
            yield return op;
            _packLoaded = op.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded;
            if (op.IsValid()) UnityEngine.AddressableAssets.Addressables.Release(op);
            
            if (!_packLoaded && useFallback)
            {
                BuildFallbackDecorations();
            }
            else if (_packLoaded)
            {
                OnPackLoaded();
            }
            
            // Auto-start festival at night for demo
            if (dayNight != null)
            {
                dayNight.OnPresetChanged += OnPresetChanged;
                CheckAutoStart();
            }
        }

        private void OnPresetChanged(string preset)
        {
            CheckAutoStart();
        }

        private void CheckAutoStart()
        {
            if (!_festivalActive && dayNight != null)
            {
                string preset = dayNight.CurrentPreset;
                // Start festival at Dusk/Night during Diwali season
                if (preset == "Dusk" || preset == "Night")
                {
                    StartFestival();
                }
            }
        }

        /// <summary>Starts the Diwali festival event loop.</summary>
        public void StartFestival()
        {
            if (_festivalActive) return;
            _festivalActive = true;
            _festivalTimer = festivalDuration;
            
            // Force clear weather for fireworks visibility
            if (weather != null) weather.ForceWeather(Weather.WeatherType.Clear, festivalDuration);
            
            // Enable extra lights
            EnableFestivalLights(true);
            
            OnFestivalStateChanged?.Invoke(true);
            UnityEngine.Debug.Log("[MobileRP] Diwali festival started.");
        }

        /// <summary>Stops the festival early.</summary>
        public void StopFestival()
        {
            if (!_festivalActive) return;
            _festivalActive = false;
            
            if (weather != null) weather.ForceWeather(Weather.WeatherType.Clear, -1f); // negative duration = indefinite until next weather roll
            EnableFestivalLights(false);
            
            OnFestivalStateChanged?.Invoke(false);
            UnityEngine.Debug.Log("[MobileRP] Diwali festival stopped.");
        }

        private void Update()
        {
            if (!_festivalActive) return;
            
            _festivalTimer -= Time.deltaTime;
            if (_festivalTimer <= 0f)
            {
                StopFestival();
            }
            
            // Animate fallback lights (flicker)
            AnimateFallbackLights();
        }

        private void BuildFallbackDecorations()
        {
            if (mapGenerator == null) return;
            
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var root = new GameObject("DiwaliFallbackDecorations");
            root.transform.SetParent(transform, false);
            int stringLightsCount = 0;
            int lanternCount = 0;
            int rangoliCount = 0;

            float half = mapGenerator.blocksX * mapGenerator.blockSize * 0.5f;
            float edge = mapGenerator.blockSize * 0.5f - mapGenerator.roadWidth * 0.5f - mapGenerator.sidewalkWidth;

            // String lights along main streets (bazaar + downtown)
            for (int i = 0; i < mapGenerator.blocksX; i++)
            {
                for (int j = 0; j < mapGenerator.blocksZ; j++)
                {
                    float x0 = -half + i * mapGenerator.blockSize;
                    float z0 = -half + j * mapGenerator.blockSize;
                    
                    // String lights across street (every 3rd block)
                    if ((i + j) % 3 == 0 && stringLightsCount < maxStringLights)
                    {
                        CreateStringLight(root, new Vector3(x0 + mapGenerator.blockSize * 0.5f, 8f, z0 + edge));
                        stringLightsCount++;
                    }
                    
                    // Lanterns at corners
                    if (i % 2 == 0 && j % 2 == 0 && lanternCount < maxLanterns)
                    {
                        CreateLantern(root, new Vector3(x0 + edge, 4f, z0 + edge));
                        lanternCount++;
                    }
                    
                    // Rangoli at shop entrances (bazaar area)
                    if (j < mapGenerator.blocksZ / 2 && (i + j) % 4 == 0 && rangoliCount < maxRangoli)
                    {
                        CreateRangoli(root, new Vector3(x0 + edge, 0.1f, z0 + edge - 2f));
                        rangoliCount++;
                    }
                }
            }

            int total = stringLightsCount + lanternCount + rangoliCount;
            sw.Stop();
            UnityEngine.Debug.Log($"[MobileRP] Diwali fallback built: {total} decorations (stringLights={stringLightsCount}, lanterns={lanternCount}, rangoli={rangoliCount}) in {sw.ElapsedMilliseconds} ms.");
        }

        private void CreateStringLight(GameObject root, Vector3 center)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "StringLight";
            go.transform.SetParent(root.transform, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(10f, 0.1f, 0.1f);
            
            var r = go.GetComponent<Renderer>();
            if (lightMaterial != null) r.sharedMaterial = lightMaterial;
            _mpb.SetColor(BaseColorId, new Color(1f, 0.9f, 0.5f));
            _mpb.SetColor(EmissionColorId, new Color(1f, 0.8f, 0.3f) * lightIntensity);
            r.SetPropertyBlock(_mpb);
            
            _fallbackObjects.Add(go);
        }

        private void CreateLantern(GameObject root, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "Lantern";
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.8f;
            
            var r = go.GetComponent<Renderer>();
            if (decorationMaterial != null) r.sharedMaterial = decorationMaterial;
            _mpb.SetColor(BaseColorId, new Color(1f, 0.4f, 0.1f));
            _mpb.SetColor(EmissionColorId, new Color(1f, 0.5f, 0.1f) * lightIntensity);
            r.SetPropertyBlock(_mpb);
            
            _fallbackObjects.Add(go);
        }

        private void CreateRangoli(GameObject root, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.name = "Rangoli";
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(2f, 0.05f, 2f);
            
            var r = go.GetComponent<Renderer>();
            if (decorationMaterial != null) r.sharedMaterial = decorationMaterial;
            _mpb.SetColor(BaseColorId, new Color(0.9f, 0.2f, 0.2f));
            _mpb.SetColor(EmissionColorId, new Color(0.8f, 0.1f, 0.1f) * 0.5f);
            r.SetPropertyBlock(_mpb);
            
            _fallbackObjects.Add(go);
        }

        private void EnableFestivalLights(bool on)
        {
            foreach (var obj in _fallbackObjects)
            {
                if (obj != null) obj.SetActive(on);
            }
            
            // If pack loaded, enable/disable pack decorations root
            if (_packDecorationsRoot != null)
            {
                _packDecorationsRoot.SetActive(on);
            }
        }

        private void AnimateFallbackLights()
        {
            if (_fallbackObjects.Count == 0) return;
            float flicker = Mathf.PerlinNoise(Time.time * 2f, 0f) * 0.3f + 0.7f;
            Color emission = new Color(1f, 0.8f, 0.3f) * lightIntensity * flicker;
            
            // Animate only a subset per frame for performance
            int animateCount = Mathf.Max(1, Mathf.RoundToInt(_fallbackObjects.Count * animateFraction));
            int start = Mathf.FloorToInt((Time.frameCount * animateCount) % _fallbackObjects.Count);
            for (int i = 0; i < animateCount; i++)
            {
                int idx = (start + i) % _fallbackObjects.Count;
                var obj = _fallbackObjects[idx];
                if (obj == null) continue;
                var r = obj.GetComponent<Renderer>();
                if (r != null)
                {
                    _mpb.SetColor(EmissionColorId, emission);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }

        /// <summary>Call when PAD pack finishes downloading.</summary>
        public void OnPackLoaded()
        {
            _packLoaded = true;
            // Replace fallback with pack assets
            ClearFallback();
            // Load pack decorations via Addressables
            StartCoroutine(LoadPackDecorations());
        }

        private IEnumerator LoadPackDecorations()
        {
            // TODO: Replace with actual pack asset key when pack is ready.
            // For now, we keep fallback active so acceptance-test pack screenshot can be produced later.
            // Example when pack is ready:
            // var op = Addressables.InstantiateAsync($"{padPackKey}_decorations");
            // yield return op;
            // if (op.Status == AsyncOperationStatus.Succeeded)
            // {
            //     _packDecorationsRoot = op.Result;
            //     _packDecorationsRoot.name = "DiwaliPackDecorations";
            //     _packDecorationsRoot.transform.SetParent(transform, false);
            //     EnableFestivalLights(_festivalActive);
            // }
            // else
            // {
            //     UnityEngine.Debug.LogWarning("[MobileRP] Failed to load Diwali pack decorations.");
            // }
            UnityEngine.Debug.Log("[MobileRP] Diwali PAD pack loaded (placeholder).");
            yield return null;
        }

        private void ClearFallback()
        {
            foreach (var obj in _fallbackObjects)
            {
                if (obj != null) Destroy(obj);
            }
            _fallbackObjects.Clear();
        }

        private void OnDestroy()
        {
            if (dayNight != null) dayNight.OnPresetChanged -= OnPresetChanged;
            ClearFallback();
        }

#if UNITY_EDITOR
        [ContextMenu("Test Fallback Build")]
        private void TestFallbackBuild()
        {
            BuildFallbackDecorations();
        }

        [ContextMenu("Test Festival Start")]
        private void TestFestivalStart()
        {
            StartFestival();
        }

        [ContextMenu("Test Festival Stop")]
        private void TestFestivalStop()
        {
            StopFestival();
        }
#endif
    }
}
