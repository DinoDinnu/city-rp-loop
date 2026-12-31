using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Core;

namespace MobileRP.UI
{
    /// <summary>
    /// Voice options screen: global style, NPC speech on/off, subtitles on/off,
    /// subtitle size, per-language voice. Reads/writes SettingsData.
    /// </summary>
    public sealed class VoiceOptionsPanel : MonoBehaviour
    {
        [Header("UI Refs")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Dropdown voiceStyleDropdown;
        [SerializeField] private Toggle npcSpeechToggle;
        [SerializeField] private Toggle subtitlesToggle;
        [SerializeField] private Slider subtitleSizeSlider;
        [SerializeField] private TMP_Text subtitleSizeLabel;
        [SerializeField] private TMP_Dropdown languageVoiceDropdown;
        [SerializeField] private Button closeButton;

        private SettingsData _data;
        private bool _initialized;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            SetupDropdowns();
            WireEvents();
            if (subtitleSizeSlider != null)
            {
                subtitleSizeSlider.minValue = 0.5f;
                subtitleSizeSlider.maxValue = 1.5f;
            }
        }

        private void SetupDropdowns()
        {
            // Voice styles: Original, Deep, Light, Fast, Slow
            if (voiceStyleDropdown != null)
            {
                voiceStyleDropdown.ClearOptions();
                voiceStyleDropdown.AddOptions(new System.Collections.Generic.List<string>
                { "Original", "Deep", "Light", "Fast", "Slow" });
            }
            // Languages: English, Hindi, Telugu (matches SettingsData.languageIndex)
            if (languageVoiceDropdown != null)
            {
                languageVoiceDropdown.ClearOptions();
                languageVoiceDropdown.AddOptions(new System.Collections.Generic.List<string>
                { "English", "Hindi", "Telugu" });
            }
        }

        private void WireEvents()
        {
            voiceStyleDropdown?.onValueChanged.AddListener(OnVoiceStyleChanged);
            npcSpeechToggle?.onValueChanged.AddListener(OnNPCSpeechChanged);
            subtitlesToggle?.onValueChanged.AddListener(OnSubtitlesChanged);
            subtitleSizeSlider?.onValueChanged.AddListener(OnSubtitleSizeChanged);
            languageVoiceDropdown?.onValueChanged.AddListener(OnLanguageVoiceChanged);
            closeButton?.onClick.AddListener(Hide);
        }

        /// <summary>Show the panel and load current settings.</summary>
        public void Show()
        {
            _data = SettingsSave.Load();
            ApplyToUI();
            if (panelRoot != null) panelRoot.SetActive(true);
        }

        /// <summary>Hide the panel.</summary>
        public void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void ApplyToUI()
        {
            if (voiceStyleDropdown != null) voiceStyleDropdown.SetValueWithoutNotify(_data.globalVoiceStyle);
            if (npcSpeechToggle != null) npcSpeechToggle.SetIsOnWithoutNotify(_data.npcSpeechEnabled);
            if (subtitlesToggle != null) subtitlesToggle.SetIsOnWithoutNotify(_data.subtitlesEnabled);
            if (subtitleSizeSlider != null) subtitleSizeSlider.SetValueWithoutNotify(_data.subtitleSize);
            UpdateSubtitleSizeLabel(_data.subtitleSize);
            if (languageVoiceDropdown != null) languageVoiceDropdown.SetValueWithoutNotify(_data.perLanguageVoiceIndex);
        }

        private void OnVoiceStyleChanged(int index)
        {
            _data.globalVoiceStyle = index;
            Save();
        }

        private void OnNPCSpeechChanged(bool on)
        {
            _data.npcSpeechEnabled = on;
            Save();
        }

        private void OnSubtitlesChanged(bool on)
        {
            _data.subtitlesEnabled = on;
            Save();
        }

        private void OnSubtitleSizeChanged(float value)
        {
            _data.subtitleSize = Mathf.Clamp(value, 0.5f, 1.5f);
            UpdateSubtitleSizeLabel(_data.subtitleSize);
            Save();
        }

        private void OnLanguageVoiceChanged(int index)
        {
            _data.perLanguageVoiceIndex = index;
            Save();
        }

        private void UpdateSubtitleSizeLabel(float size)
        {
            if (subtitleSizeLabel != null)
                subtitleSizeLabel.text = $"Subtitle Size: {size:0.0}x";
        }

        private void Save()
        {
            SettingsSave.Save(_data);
        }
    }
}