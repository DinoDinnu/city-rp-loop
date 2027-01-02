using UnityEngine;

namespace MobileRP.Core
{
    /// <summary>
    /// Serializable settings data saved to PlayerPrefs / JSON.
    /// </summary>
    [System.Serializable]
    public sealed class SettingsData
    {
        public int graphicsQualityIndex = 0; // 0 = Low, 1 = Medium
        public int languageIndex = 0;        // 0 = English, 1 = Hindi, 2 = Telugu
        public int contentSettingIndex = 0;  // 0 = Casual, 1 = Family-friendly

        // Audio settings (0-1 normalized)
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float npcVoicesVolume = 0.9f;
        public float vehicleVolume = 0.7f;
        public float ambientVolume = 0.6f;
        public float uiVolume = 1f;

        // Mute toggles
        public bool masterMute = false;
        public bool musicMute = false;
        public bool effectsMute = false;
        public bool npcVoicesMute = false;
        public bool vehicleMute = false;
        public bool ambientMute = false;
        public bool uiMute = false;

        // Mono/Stereo
        public bool monoAudio = false;

        // Battery saver: reduces max real voices
        public bool batterySaverAudio = false;

        // Voice options
        public int globalVoiceStyle = 0;          // 0=Original, 1=Deep, 2=Light, 3=Fast, 4=Slow
        public bool npcSpeechEnabled = true;
        public bool subtitlesEnabled = true;
        public float subtitleSize = 1f;           // 0.5 to 1.5
        public int perLanguageVoiceIndex = 0;     // matches languageIndex options

        // Controls
        public float lookSensitivity = 1f;
        public float cameraDistance = 5f;
        public int steeringStyle = 0;
        public bool autoRun = false;
        public bool aimAssist = true;
        public bool driveAssist = true;

        // Accessibility
        public float textSizeScale = 1f;          // 0.75 to 1.5
        public int colorBlindMode = 0;            // 0=Off, 1=Protanopia, 2=Deuteranopia, 3=Tritanopia
        public bool hapticsEnabled = true;

        public static SettingsData Default => new SettingsData();
    }

    /// <summary>
    /// Handles loading and saving settings to PlayerPrefs (lightweight, no JSON file I/O).
    /// </summary>
    public static class SettingsSave
    {
        private const string Key = "MobileRP_Settings";

        /// <summary>Raised after settings are saved so live UI/systems can refresh.</summary>
        public static event System.Action<SettingsData> OnSettingsChanged;

        public static SettingsData Load()
        {
            if (PlayerPrefs.HasKey(Key))
            {
                try
                {
                    return JsonUtility.FromJson<SettingsData>(PlayerPrefs.GetString(Key));
                }
                catch
                {
                    // fall back to defaults
                }
            }
            return SettingsData.Default;
        }

        public static void Save(SettingsData data)
        {
            if (data == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke(data);
        }
    }
}
