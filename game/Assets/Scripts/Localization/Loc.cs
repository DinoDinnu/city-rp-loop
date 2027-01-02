using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.AddressableAssets;

namespace MobileRP.Localization
{
    /// <summary>
    /// Localization manager that loads entries-array JSON format from Addressables.
    /// Format: { "entries": [ { "key": "...", "value": "..." }, ... ] }
    /// Supports English, Hindi, Telugu with runtime language switching.
    /// </summary>
    public sealed class Loc : MonoBehaviour
    {
        public enum Language { English, Hindi, Telugu }

        private static Loc _instance;
        public static Loc Instance => _instance;

        private Language _currentLanguage = Language.English;
        private readonly Dictionary<string, string> _entries = new Dictionary<string, string>();
        private bool _isReady = false;

        public Language CurrentLanguage => _currentLanguage;
        public bool IsReady => _isReady;
        public event System.Action<Language> OnLanguageChanged;
        public event System.Action OnEntriesRefreshed;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            LoadLanguage(Language.English);
        }

        /// <summary>Loads a language by key (en, hi, te).</summary>
        public void LoadLanguage(Language lang)
        {
            string key = lang switch
            {
                Language.English => "Localization/en",
                Language.Hindi => "Localization/hi",
                Language.Telugu => "Localization/te",
                _ => "Localization/en"
            };

            Addressables.LoadAssetAsync<TextAsset>(key).Completed += handle =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
                {
                    ParseEntries(handle.Result.text);
                    _currentLanguage = lang;
                    _isReady = true;
                    OnLanguageChanged?.Invoke(lang);
                    UnityEngine.Debug.Log($"[MobileRP] Loaded localization: {lang} ({_entries.Count} entries)");
                }
                else
                {
                    UnityEngine.Debug.LogError($"[MobileRP] Failed to load localization: {key}");
                    _isReady = true; // allow fallback
                }
                Addressables.Release(handle);
            };
        }

        /// <summary>Parses entries-array JSON: { "entries": [ { "key": "...", "value": "..." }, ... ] }</summary>
        private void ParseEntries(string json)
        {
            _entries.Clear();
            try
            {
                var wrapper = JsonUtility.FromJson<EntriesWrapper>(json);
                if (wrapper?.entries != null)
                {
                    foreach (var e in wrapper.entries)
                    {
                        if (!string.IsNullOrEmpty(e.key))
                            _entries[e.key] = e.value ?? "";
                    }
                }
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogError($"[MobileRP] Loc parse error: {ex.Message}");
            }
        }

        /// <summary>Gets localized string by key. Returns key if not found.</summary>
        public string Get(string key)
        {
            if (_entries.TryGetValue(key, out var value))
                return value;
            return key; // fallback to key
        }

        /// <summary>Gets localized string with formatting args.</summary>
        public string Get(string key, params object[] args)
        {
            string fmt = Get(key);
            try { return string.Format(fmt, args); }
            catch { return fmt; }
        }

        /// <summary>Forces a refresh of all localized UI (called after text-size or language change).</summary>
        public void RefreshAll()
        {
            OnEntriesRefreshed?.Invoke();
        }

        [System.Serializable]
        private class EntriesWrapper
        {
            public Entry[] entries;
        }

        [System.Serializable]
        private class Entry
        {
            public string key;
            public string value;
        }
    }
}

