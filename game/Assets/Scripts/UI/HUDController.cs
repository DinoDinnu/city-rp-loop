using UnityEngine;
using UnityEngine.UI;
using MobileRP.UI;

namespace MobileRP.UI
{
    /// <summary>
    /// Main HUD controller: hooks up the settings button to open SettingsMenu.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button settingsButton;

        private void Awake()
        {
            // Fallback: find button by name/tag if not assigned
            if (settingsButton == null)
            {
                var btn = GameObject.Find("SettingsButton")?.GetComponent<Button>();
                if (btn == null) btn = GameObject.FindWithTag("SettingsButton")?.GetComponent<Button>();
                settingsButton = btn;
            }

            if (settingsButton == null)
            {
                UnityEngine.Debug.LogWarning("[HUDController] settingsButton not assigned in Inspector and not found by name/tag.");
                return;
            }

            // Ensure SettingsMenu exists
            if (SettingsMenu.Instance == null)
            {
                UnityEngine.Debug.LogWarning("[HUDController] SettingsMenu.Instance not found in scene.");
                return;
            }

            settingsButton.onClick.AddListener(() => SettingsMenu.Instance.Toggle());
        }

        private void OnDestroy()
        {
            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
            }
        }
    }
}
