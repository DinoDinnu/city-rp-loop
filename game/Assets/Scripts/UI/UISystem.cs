using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Localization;
using MobileRP.Core;

namespace MobileRP.UI
{
    /// <summary>
    /// Applies text-size setting from settings to all localized UI Text and TextMeshPro labels.
    /// Subscribes to Loc events to refresh when language or text size changes.
    /// </summary>
    public sealed class UISystem : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Root canvas to scan for localized text components.")]
        public Canvas rootCanvas;

        private readonly List<Text> _uiTexts = new List<Text>();
        private readonly List<float> _uiTextBaseSizes = new List<float>();
        private readonly List<TextMeshProUGUI> _tmpTexts = new List<TextMeshProUGUI>();
        private readonly List<float> _tmpTextBaseSizes = new List<float>();
        private readonly List<LocalizedText> _localizedTexts = new List<LocalizedText>();
        private float _currentTextSize = 1f;
        private bool _initialized = false;

        private void Awake()
        {
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) rootCanvas = FindObjectOfType<Canvas>();
        }

        private void Start()
        {
            Initialize();
            if (Loc.Instance != null)
            {
                Loc.Instance.OnLanguageChanged += OnLanguageChanged;
                Loc.Instance.OnEntriesRefreshed += OnEntriesRefreshed;
            }
            SettingsSave.OnSettingsChanged += OnSettingsChanged;
        }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            // Find all Text and TextMeshProUGUI components under root canvas
            if (rootCanvas != null)
            {
                _uiTexts.AddRange(rootCanvas.GetComponentsInChildren<Text>(true));
                _tmpTexts.AddRange(rootCanvas.GetComponentsInChildren<TextMeshProUGUI>(true));
            }
            else
            {
                _uiTexts.AddRange(FindObjectsOfType<Text>());
                _tmpTexts.AddRange(FindObjectsOfType<TextMeshProUGUI>());
            }

            // Capture base font sizes for non-localized text to prevent compounding
            _uiTextBaseSizes.Clear();
            _tmpTextBaseSizes.Clear();
            foreach (var t in _uiTexts)
            {
                if (t != null) _uiTextBaseSizes.Add(t.fontSize);
                else _uiTextBaseSizes.Add(0f);
            }
            foreach (var t in _tmpTexts)
            {
                if (t != null) _tmpTextBaseSizes.Add(t.fontSize);
                else _tmpTextBaseSizes.Add(0f);
            }

            // Find all LocalizedText components
            _localizedTexts.AddRange(FindObjectsOfType<LocalizedText>());

            // Load text size from settings (guarded)
            _currentTextSize = 1f;
            try
            {
                var data = SettingsSave.Load();
                if (data != null) _currentTextSize = data.textSizeScale;
            }
            catch (System.Exception)
            {
                // SettingsSave not available or failed; keep default
            }
            ApplyTextSize();
        }

        private void OnLanguageChanged(Loc.Language lang)
        {
            RefreshAllLocalizedText();
        }

        private void OnEntriesRefreshed()
        {
            RefreshAllLocalizedText();
            ApplyTextSize();
        }

        private void OnSettingsChanged(SettingsData data)
        {
            if (data == null) return;
            if (Mathf.Approximately(_currentTextSize, data.textSizeScale)) return;
            _currentTextSize = data.textSizeScale;
            ApplyTextSize();
        }

        private void ApplyTextSize()
        {
            foreach (var t in _uiTexts)
            {
                if (t != null) t.fontSize = Mathf.RoundToInt(t.fontSize * _currentTextSize);
            }
            foreach (var t in _tmpTexts)
            {
                if (t != null) t.fontSize = t.fontSize * _currentTextSize;
            }
            foreach (var lt in _localizedTexts)
            {
                if (lt != null) lt.ApplyTextSize(_currentTextSize);
            }
        }

        private void RefreshAllLocalizedText()
        {
            foreach (var lt in _localizedTexts)
            {
                if (lt != null) lt.Refresh();
            }
        }

        /// <summary>Call to register a dynamically created localized text component.</summary>
        public void RegisterLocalizedText(LocalizedText lt)
        {
            if (!_localizedTexts.Contains(lt))
            {
                _localizedTexts.Add(lt);
                lt.ApplyTextSize(_currentTextSize);
            }
        }

        /// <summary>Call to register a dynamically created Text component.</summary>
        public void RegisterText(Text t)
        {
            if (!_uiTexts.Contains(t))
            {
                _uiTexts.Add(t);
                t.fontSize = Mathf.RoundToInt(t.fontSize * _currentTextSize);
            }
        }

        /// <summary>Call to register a dynamically created TextMeshProUGUI component.</summary>
        public void RegisterTMPText(TextMeshProUGUI t)
        {
            if (!_tmpTexts.Contains(t))
            {
                _tmpTexts.Add(t);
                t.fontSize = t.fontSize * _currentTextSize;
            }
        }

        private void OnDestroy()
        {
            if (Loc.Instance != null)
            {
                Loc.Instance.OnLanguageChanged -= OnLanguageChanged;
                Loc.Instance.OnEntriesRefreshed -= OnEntriesRefreshed;
            }
            SettingsSave.OnSettingsChanged -= OnSettingsChanged;
        }
    }

    /// <summary>
    /// Component that marks a Text or TextMeshProUGUI as localized.
    /// Automatically refreshes when language changes.
    /// </summary>
    public class LocalizedText : MonoBehaviour
    {
        [Tooltip("Localization key (e.g., 'menu.play', 'hud.health').")]
        public string localizationKey;
        [Tooltip("Optional format args for string.Format.")]
        public string[] formatArgs;

        private Text _text;
        private TextMeshProUGUI _tmp;
        private float _baseFontSizeText;
        private float _baseFontSizeTMP;
        private bool _capturedBaseSizes = false;

        private void Awake()
        {
            _text = GetComponent<Text>();
            _tmp = GetComponent<TextMeshProUGUI>();
            CaptureBaseSizes();
        }

        private void Start()
        {
            Refresh();
            // Register with UISystem if present
            var uiSystem = FindObjectOfType<UISystem>();
            uiSystem?.RegisterLocalizedText(this);
        }

        private void CaptureBaseSizes()
        {
            if (!_capturedBaseSizes)
            {
                if (_text != null) _baseFontSizeText = _text.fontSize;
                if (_tmp != null) _baseFontSizeTMP = _tmp.fontSize;
                _capturedBaseSizes = true;
            }
        }

        public void Refresh()
        {
            if (Loc.Instance == null || !Loc.Instance.IsReady) return;
            string localized = Loc.Instance.Get(localizationKey, formatArgs);
            if (_text != null) _text.text = localized;
            if (_tmp != null) _tmp.text = localized;
        }

        public void ApplyTextSize(float scale)
        {
            CaptureBaseSizes();
            if (_text != null) _text.fontSize = Mathf.RoundToInt(_baseFontSizeText * scale);
            if (_tmp != null) _tmp.fontSize = _baseFontSizeTMP * scale;
        }

        public void SetKey(string key, params string[] args)
        {
            localizationKey = key;
            formatArgs = args;
            Refresh();
        }
    }
}
