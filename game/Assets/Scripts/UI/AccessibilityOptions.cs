using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Core;

namespace MobileRP.UI
{
    /// <summary>
    /// Accessibility options panel: text size, color-blind modes, haptics toggle.
    /// Saves to SettingsData via SettingsSave.
    /// </summary>
    public sealed class AccessibilityOptions : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Slider textSizeSlider;
        [SerializeField] private TMP_Text textSizeValue;
        [SerializeField] private TMP_Dropdown colorBlindDropdown;
        [SerializeField] private Toggle hapticsToggle;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;

        private SettingsData _data;
        private bool _initialized;

        private void Awake()
        {
            _data = SettingsSave.Load();
            SetupDropdown();
            SetupSliderLimits();
            BindUI();
            LoadValues();
            _initialized = true;
        }

        private void SetupDropdown()
        {
            if (colorBlindDropdown == null) return;
            colorBlindDropdown.ClearOptions();
            colorBlindDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "Off",
                "Protanopia (Red-blind)",
                "Deuteranopia (Green-blind)",
                "Tritanopia (Blue-blind)"
            });
        }

        private void SetupSliderLimits()
        {
            if (textSizeSlider != null)
            {
                textSizeSlider.minValue = 0.75f;
                textSizeSlider.maxValue = 1.5f;
            }
        }

        private void BindUI()
        {
            if (textSizeSlider != null)
                textSizeSlider.onValueChanged.AddListener(OnTextSizeChanged);
            if (colorBlindDropdown != null)
                colorBlindDropdown.onValueChanged.AddListener(OnColorBlindChanged);
            if (hapticsToggle != null)
                hapticsToggle.onValueChanged.AddListener(OnHapticsChanged);
            if (resetButton != null)
                resetButton.onClick.AddListener(OnReset);
            if (closeButton != null)
                closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        private void LoadValues()
        {
            if (textSizeSlider != null)
            {
                textSizeSlider.value = _data.textSizeScale;
                UpdateTextSizeLabel(_data.textSizeScale);
            }
            if (colorBlindDropdown != null)
            {
                int clamped = Mathf.Clamp(_data.colorBlindMode, 0, colorBlindDropdown.options.Count - 1);
                colorBlindDropdown.value = clamped;
                if (clamped != _data.colorBlindMode) _data.colorBlindMode = clamped;
            }
            if (hapticsToggle != null)
                hapticsToggle.isOn = _data.hapticsEnabled;
        }

        private void OnTextSizeChanged(float v)
        {
            if (!_initialized) return;
            _data.textSizeScale = v;
            UpdateTextSizeLabel(v);
            SaveAndApply();
        }

        private void OnColorBlindChanged(int idx)
        {
            if (!_initialized) return;
            _data.colorBlindMode = idx;
            SaveAndApply();
        }

        private void OnHapticsChanged(bool on)
        {
            if (!_initialized) return;
            _data.hapticsEnabled = on;
            SaveAndApply();
        }

        private void OnReset()
        {
            _data.textSizeScale = 1f;
            _data.colorBlindMode = 0;
            _data.hapticsEnabled = true;
            LoadValues();
            SaveAndApply();
        }

        private void UpdateTextSizeLabel(float v)
        {
            if (textSizeValue != null)
                textSizeValue.text = (v * 100f).ToString("F0") + "%";
        }

        private void SaveAndApply()
        {
            SettingsSave.Save(_data);
            ApplyToSystems();
        }

        private void ApplyToSystems()
        {
            // Text size scaling is handled globally via AccessibilitySettings.TextSizeScale.
            // Individual UI components should read that value and apply it to their TMP_Text.fontSize.
            MobileRP.UI.AccessibilitySettings.TextSizeScale = _data.textSizeScale;
            MobileRP.UI.AccessibilitySettings.ColorBlindMode = (MobileRP.UI.AccessibilitySettings.ColorBlindType)_data.colorBlindMode;
            MobileRP.UI.AccessibilitySettings.HapticsEnabled = _data.hapticsEnabled;
        }
    }
}
