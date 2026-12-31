using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Core;

namespace MobileRP.UI
{
    /// <summary>
    /// Settings menu shell: graphics presets, language, content setting, audio.
    /// </summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Dropdown graphicsDropdown;
        [SerializeField] private TMP_Dropdown languageDropdown;
        [SerializeField] private TMP_Dropdown contentDropdown;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button audioButton;

        [Header("Sub-panels")]
        [SerializeField] private AudioSettingsPanel audioPanel;

        private SettingsData _current;
        private bool _isOpen;

        private void Awake()
        {
            _current = SettingsSave.Load();
            SetupDropdowns();
            ApplySettings(_current);
            panelRoot.SetActive(false);
            if (audioPanel != null) audioPanel.Close();

            closeButton.onClick.AddListener(Close);
            saveButton.onClick.AddListener(SaveAndClose);
            graphicsDropdown.onValueChanged.AddListener(OnGraphicsChanged);
            languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            contentDropdown.onValueChanged.AddListener(OnContentChanged);
            if (audioButton != null) audioButton.onClick.AddListener(OpenAudio);
        }

        private void SetupDropdowns()
        {
            graphicsDropdown.ClearOptions();
            graphicsDropdown.AddOptions(new System.Collections.Generic.List<string> { "Low", "Medium" });
            graphicsDropdown.value = _current.graphicsQualityIndex;
            graphicsDropdown.RefreshShownValue();

            languageDropdown.ClearOptions();
            languageDropdown.AddOptions(new System.Collections.Generic.List<string> { "English", "Hindi", "Telugu" });
            languageDropdown.value = _current.languageIndex;
            languageDropdown.RefreshShownValue();

            contentDropdown.ClearOptions();
            contentDropdown.AddOptions(new System.Collections.Generic.List<string> { "Casual", "Family-friendly" });
            contentDropdown.value = _current.contentSettingIndex;
            contentDropdown.RefreshShownValue();
        }

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        public void Open()
        {
            panelRoot.SetActive(true);
            _isOpen = true;
            Time.timeScale = 0f; // pause game while menu open
        }

        public void Close()
        {
            panelRoot.SetActive(false);
            _isOpen = false;
            Time.timeScale = 1f;
        }

        private void SaveAndClose()
        {
            SettingsSave.Save(_current);
            ApplySettings(_current);
            Close();
        }

        private void OnGraphicsChanged(int index)
        {
            _current.graphicsQualityIndex = index;
        }

        private void OnLanguageChanged(int index)
        {
            _current.languageIndex = index;
            // TODO: apply language immediately via LocalizationManager
        }

        private void OnContentChanged(int index)
        {
            _current.contentSettingIndex = index;
        }

        private void ApplySettings(SettingsData data)
        {
            QualitySettings.SetQualityLevel(data.graphicsQualityIndex, true);
            // Language and content setting applied by other systems
        }

        private void OpenAudio()
        {
            if (audioPanel != null) audioPanel.Open();
        }
    }
}
