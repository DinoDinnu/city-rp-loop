using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using MobileRP.Core;
using MobileRP.City;
using MobileRP.NPC;

namespace MobileRP.Events
{
    /// <summary>
    /// Manages seasonal event packs delivered via Play Asset Delivery.
    /// Packs contain lightweight content: decorations, NPC lines, weather overrides,
    /// job variants, and UI themes. Base game includes an offline fallback for each event.
    /// </summary>
    public sealed class EventPackSystem : MonoBehaviour
    {
        public static EventPackSystem Instance { get; private set; }

        [Header("Event Pack Definitions")]
        [SerializeField] private EventPackDef[] _eventPacks;

        [Header("References")]
        [SerializeField] private Weather _weather;
        [SerializeField] private DayNight _dayNight;

        private readonly Dictionary<string, EventPackRuntime> _loadedPacks = new Dictionary<string, EventPackRuntime>();
        private readonly Dictionary<string, object> _registeredPacks = new Dictionary<string, object>();
        private readonly HashSet<string> _activeEvents = new HashSet<string>();
        private Coroutine _checkRoutine;

        /// <summary>Registers an event pack component (e.g., CricketPack) with the manager.</summary>
        public void RegisterPack(string packId, object pack)
        {
            if (string.IsNullOrEmpty(packId)) return;
            _registeredPacks[packId] = pack;
        }

        /// <summary>Unregisters an event pack component.</summary>
        public void UnregisterPack(string packId)
        {
            if (!string.IsNullOrEmpty(packId)) _registeredPacks.Remove(packId);
        }

        public IReadOnlyCollection<string> ActiveEvents => _activeEvents;
        public event Action<string, bool> OnEventToggled; // eventId, enabled

        private void Awake()
        {
            // Ensure singleton-like behavior
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // Auto-enable events whose season matches current real-world date
            foreach (var def in _eventPacks)
            {
                if (def.autoEnableByDate && IsDateInRange(def.startMonth, def.startDay, def.endMonth, def.endDay))
                {
                    EnableEvent(def.eventId);
                }
                // Inactive events: do nothing. Offline fallback applies only when an active event's PAD pack fails.
            }
            _checkRoutine = StartCoroutine(PeriodicDateCheck());
        }

        private IEnumerator PeriodicDateCheck()
        {
            var wait = new WaitForSeconds(3600f); // check hourly
            while (true)
            {
                yield return wait;
                foreach (var def in _eventPacks)
                {
                    bool inSeason = IsDateInRange(def.startMonth, def.startDay, def.endMonth, def.endDay);
                    bool isActive = _activeEvents.Contains(def.eventId);
                    if (inSeason && !isActive) EnableEvent(def.eventId);
                    else if (!inSeason && isActive) DisableEvent(def.eventId);
                }
            }
        }

        /// <summary>Enables an event by ID. Downloads PAD pack if needed, otherwise uses offline fallback.</summary>
        public void EnableEvent(string eventId)
        {
            var def = Array.Find(_eventPacks, p => p.eventId == eventId);
            if (def == null) { UnityEngine.Debug.LogWarning($"[EventPackSystem] Unknown event: {eventId}"); return; }
            if (_activeEvents.Contains(eventId)) return;

            if (!string.IsNullOrEmpty(def.padPackName))
            {
                StartCoroutine(EnableEventWithPadRoutine(def));
            }
            else
            {
                _activeEvents.Add(eventId);
                OnEventToggled?.Invoke(eventId, true);
                ApplyOfflineFallback(def);
                UnityEngine.Debug.Log($"[EventPackSystem] Event enabled (offline): {eventId}");
            }
        }

        private IEnumerator EnableEventWithPadRoutine(EventPackDef def)
        {
            yield return StartCoroutine(LoadPadPackRoutine(def));
            
            // Check if pack was loaded successfully
            if (_loadedPacks.ContainsKey(def.eventId))
            {
                _activeEvents.Add(def.eventId);
                OnEventToggled?.Invoke(def.eventId, true);
                UnityEngine.Debug.Log($"[EventPackSystem] Event enabled (PAD): {def.eventId}");
            }
            else
            {
                // PAD pack failed to load; enable event with offline fallback
                _activeEvents.Add(def.eventId);
                OnEventToggled?.Invoke(def.eventId, true);
                ApplyOfflineFallback(def);
                UnityEngine.Debug.Log($"[EventPackSystem] Event enabled (offline fallback): {def.eventId}");
            }
        }

        /// <summary>Disables an event and unloads its pack.</summary>
        public void DisableEvent(string eventId)
        {
            if (!_activeEvents.Contains(eventId)) return;
            _activeEvents.Remove(eventId);
            OnEventToggled?.Invoke(eventId, false);

            if (_loadedPacks.TryGetValue(eventId, out var runtime))
            {
                UnloadPack(runtime);
                _loadedPacks.Remove(eventId);
            }
            else
            {
                RevertOfflineFallback(eventId);
            }
            UnityEngine.Debug.Log($"[EventPackSystem] Event disabled: {eventId}");
        }

        private IEnumerator LoadPadPackRoutine(EventPackDef def)
        {
            string contentKey = $"EventContent_{def.eventId}";
            // Check download size first
            var sizeHandle = Addressables.GetDownloadSizeAsync(contentKey);
            yield return sizeHandle;
            
            if (sizeHandle.Status != AsyncOperationStatus.Succeeded)
            {
                UnityEngine.Debug.LogWarning($"[EventPackSystem] Failed to get download size for {contentKey}: {sizeHandle.OperationException}");
                Addressables.Release(sizeHandle);
                yield break;
            }
            
            long downloadSize = sizeHandle.Result;
            Addressables.Release(sizeHandle);
            
            if (downloadSize > 0)
            {
                // Need to download
                var downloadHandle = Addressables.DownloadDependenciesAsync(contentKey);
                yield return downloadHandle;
                
                if (downloadHandle.Status != AsyncOperationStatus.Succeeded)
                {
                    UnityEngine.Debug.LogWarning($"[EventPackSystem] Failed to download {contentKey}: {downloadHandle.OperationException}");
                    Addressables.Release(downloadHandle);
                    yield break;
                }
                Addressables.Release(downloadHandle);
            }
            
            // Download complete or not needed, load assets
            yield return StartCoroutine(LoadPackAssets(def));
        }

        private IEnumerator LoadPackAssets(EventPackDef def)
        {
            // Load the event content addressable (prefab containing decorations, audio, etc.)
            string contentKey = $"EventContent_{def.eventId}";
            var handle = Addressables.InstantiateAsync(contentKey);
            yield return handle;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                var runtime = new EventPackRuntime
                {
                    def = def,
                    rootObject = handle.Result,
                    addressableHandle = handle
                };
                _loadedPacks[def.eventId] = runtime;
                ApplyPackContent(runtime);
                UnityEngine.Debug.Log($"[EventPackSystem] Loaded PAD pack content for {def.eventId}");
            }
            else
            {
                UnityEngine.Debug.LogWarning($"[EventPackSystem] Failed to load event content {contentKey}: {handle.OperationException}");
                Addressables.Release(handle);
                // Do not apply fallback here; caller will handle it
            }
        }

        private void ApplyPackContent(EventPackRuntime runtime)
        {
            var def = runtime.def;
            // Apply weather override
            if (def.forceWeather != Weather.WeatherType.Clear && _weather != null)
            {
                _weather.ForceWeather(def.forceWeather, def.weatherDuration);
            }
            // Apply time-of-day theme (fog, ambient)
            if (def.overrideFogDensity > 0f && _dayNight != null)
            {
                // Could extend DayNight to accept temporary overrides
            }
            // Spawn decorations from the loaded prefab
            // The prefab should contain a component EventDecorations with positions
            var decorations = runtime.rootObject.GetComponent<EventDecorations>();
            if (decorations != null) decorations.Deploy();
            // Apply NPC line overrides
            ApplyNpcLineOverrides(def);
        }

        private void ApplyNpcLineOverrides(EventPackDef def)
        {
            // In a full implementation, this would swap NPCSpeechStub line tables.
            // For the infrastructure, we just log the intent.
            if (def.npcLineOverrideKey != null && def.npcLineOverrideKey.Length > 0)
            {
                UnityEngine.Debug.Log($"[EventPackSystem] NPC line override for {def.eventId}: {def.npcLineOverrideKey.Length} lines");
            }
        }

        private void ApplyOfflineFallback(EventPackDef def)
        {
            // Base game includes minimal offline content for each event:
            // - Simple particle effect (e.g., diyas for Diwali)
            // - A few NPC bark lines in Resources/Events/{eventId}_fallback.json
            // - Weather hint (e.g., higher rain chance during monsoon)
            UnityEngine.Debug.Log($"[EventPackSystem] Applying offline fallback for {def.eventId}");
            if (def.forceWeather != Weather.WeatherType.Clear && _weather != null)
            {
                _weather.ForceWeather(def.forceWeather, def.weatherDuration);
            }
            // Load fallback lines from Resources
            var fallbackAsset = Resources.Load<TextAsset>($"Events/{def.eventId}_fallback");
            if (fallbackAsset != null)
            {
                UnityEngine.Debug.Log($"[EventPackSystem] Loaded offline fallback lines for {def.eventId}");
                // Parse and apply to NPCSpeechStub pool
            }
        }

        private void RevertOfflineFallback(string eventId)
        {
            UnityEngine.Debug.Log($"[EventPackSystem] Reverting offline fallback for {eventId}");
            if (_weather != null && !AnyActiveEventForcesWeather())
            {
                _weather.ForceWeather(Weather.WeatherType.Clear);
            }
        }

        private void UnloadPack(EventPackRuntime runtime)
        {
            if (runtime.rootObject != null) Destroy(runtime.rootObject);
            if (runtime.addressableHandle.IsValid()) Addressables.Release(runtime.addressableHandle);
            // Revert weather only if no other active event forces a weather override.
            if (_weather != null && !AnyActiveEventForcesWeather())
            {
                _weather.ForceWeather(Weather.WeatherType.Clear);
            }
        }

        private bool AnyActiveEventForcesWeather()
        {
            foreach (var activeId in _activeEvents)
            {
                if (_loadedPacks.TryGetValue(activeId, out var runtime))
                {
                    if (runtime.def.forceWeather != Weather.WeatherType.Clear)
                        return true;
                }
                else
                {
                    // Check offline fallback events
                    var def = Array.Find(_eventPacks, p => p.eventId == activeId);
                    if (def != null && def.forceWeather != Weather.WeatherType.Clear)
                        return true;
                }
            }
            return false;
        }

        private static bool IsDateInRange(int startMonth, int startDay, int endMonth, int endDay)
        {
            var now = DateTime.Now;
            int currentMonth = now.Month;
            int currentDay = now.Day;
            int start = startMonth * 100 + startDay;
            int end = endMonth * 100 + endDay;
            int current = currentMonth * 100 + currentDay;
            if (start <= end) return current >= start && current <= end;
            // Wraps year end (e.g., Dec 20 - Jan 10)
            return current >= start || current <= end;
        }

        private void OnDestroy()
        {
            if (_checkRoutine != null) StopCoroutine(_checkRoutine);
            foreach (var kvp in _loadedPacks) UnloadPack(kvp.Value);
            _loadedPacks.Clear();
            _registeredPacks.Clear();
            if (Instance == this) Instance = null;
        }

        [Serializable]
        public class EventPackDef
        {
            public string eventId;           // e.g., "diwali", "cricket_season"
            public string displayName;       // localized key
            public string padPackName;       // PAD pack name (empty = offline only)
            public bool autoEnableByDate = true;
            public int startMonth = 1, startDay = 1;
            public int endMonth = 12, endDay = 31;
            public Weather.WeatherType forceWeather = Weather.WeatherType.Clear;
            public float weatherDuration = 3600f;
            public float overrideFogDensity = 0f;
            public string[] npcLineOverrideKey; // addressable keys for line tables
        }

        private class EventPackRuntime
        {
            public EventPackDef def;
            public GameObject rootObject;
            public AsyncOperationHandle<GameObject> addressableHandle;
        }
    }

    /// <summary>
    /// Component attached to event decoration prefabs. Deploys/cleans up decorations.
    /// </summary>
    public class EventDecorations : MonoBehaviour
    {
        public void Deploy() { gameObject.SetActive(true); }
        public void Retract() { gameObject.SetActive(false); }
    }
}

