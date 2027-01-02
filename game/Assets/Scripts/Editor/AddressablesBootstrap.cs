using System;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace MobileRP.Editor
{
    /// <summary>
    /// Ensures the project has a valid Addressables settings asset before CI build tooling
    /// (which calls AddressableAssetSettings.CleanPlayerContent/BuildPlayerContent) runs.
    /// </summary>
    [InitializeOnLoad]
    public static class AddressablesBootstrap
    {
        static AddressablesBootstrap()
        {
            EnsureSettings();
        }

        [InitializeOnLoadMethod]
        private static void ScheduleEnsure()
        {
            // Also run on the next editor tick in case asset database was still importing
            // during the static constructor.
            EditorApplication.delayCall += EnsureSettings;
        }

        private static void EnsureSettings()
        {
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AddressableAssetSettingsDefaultObject.Settings != null) return;

                var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
                if (settings != null)
                {
                    AssetDatabase.SaveAssets();
                    Debug.Log("[MobileRP] Created default Addressables settings at " +
                              AddressableAssetSettingsDefaultObject.DefaultAssetPath);
                }
                else
                {
                    Debug.LogWarning("[MobileRP] Failed to create default Addressables settings.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MobileRP] AddressablesBootstrap failed: " + e.Message);
            }
        }
    }
}
