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

        public static SettingsData Default => new SettingsData();
    }

    /// <summary>
    /// Handles loading and saving settings to PlayerPrefs (lightweight, no JSON file I/O).
    /// </summary>
    public static class SettingsSave
    {
        private const string Key = "MobileRP_Settings";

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
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
