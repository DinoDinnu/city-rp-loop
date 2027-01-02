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
        [SerializeField] private Button backdropButton;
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

        private static SettingsMenu _instance;
        public static SettingsMenu Instance => _instance;

        private void Awake()
        {
            // Singleton setup with duplicate guard
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            _current = SettingsSave.Load();

            // Null-guard all UI references before use
            if (panelRoot == null)
            {
                UnityEngine.Debug.LogWarning("[SettingsMenu] panelRoot is not assigned in Inspector.");
                return;
            }
            if (graphicsDropdown == null) UnityEngine.Debug.LogWarning("[SettingsMenu] graphicsDropdown is not assigned.");
            if (languageDropdown == null) UnityEngine.Debug.LogWarning("[SettingsMenu] languageDropdown is not assigned.");
            if (contentDropdown == null) UnityEngine.Debug.LogWarning("[SettingsMenu] contentDropdown is not assigned.");
            if (closeButton == null) UnityEngine.Debug.LogWarning("[SettingsMenu] closeButton is not assigned.");
            if (saveButton == null) UnityEngine.Debug.LogWarning("[SettingsMenu] saveButton is not assigned.");
            if (audioButton == null) UnityEngine.Debug.LogWarning("[SettingsMenu] audioButton is not assigned.");

            SetupDropdowns();
            ApplySettings(_current);
            panelRoot.SetActive(false);
            if (audioPanel != null) audioPanel.Close();

            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (backdropButton != null) backdropButton.onClick.AddListener(Close);
            if (saveButton != null) saveButton.onClick.AddListener(SaveAndClose);
            if (graphicsDropdown != null) graphicsDropdown.onValueChanged.AddListener(OnGraphicsChanged);
            if (languageDropdown != null) languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            if (contentDropdown != null) contentDropdown.onValueChanged.AddListener(OnContentChanged);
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
            if (panelRoot == null)
            {
                UnityEngine.Debug.LogWarning("[SettingsMenu] Toggle called but panelRoot is null.");
                return;
            }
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

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}

