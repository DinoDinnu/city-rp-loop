#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MobileRP.Editor
{
    /// <summary>
    /// Ensures the project has a valid Addressables settings asset before CI build tooling
    /// (which calls AddressableAssetSettings.CleanPlayerContent/BuildPlayerContent) runs.
    /// Uses reflection so this assembly does not need a compile-time dependency on the
    /// Addressables editor assembly.
    /// </summary>
    [InitializeOnLoad]
    public static class AddressablesBootstrap
    {
        private const string DefaultObjectTypeName =
            "UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject";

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

                Type defaultObjectType = FindDefaultObjectType();
                if (defaultObjectType == null) return;

                var settingsProp = defaultObjectType.GetProperty(
                    "Settings", BindingFlags.Public | BindingFlags.Static);
                object settings = settingsProp != null ? settingsProp.GetValue(null, null) : null;

                if (settings == null)
                {
                    var getSettings = defaultObjectType.GetMethod(
                        "GetSettings", BindingFlags.Public | BindingFlags.Static);
                    if (getSettings != null)
                        settings = getSettings.Invoke(null, new object[] { true });
                }

                if (settings != null)
                {
                    AssetDatabase.SaveAssets();
                    UnityEngine.Debug.Log("[MobileRP] Addressables settings ready.");
                }
                else
                {
                    UnityEngine.Debug.LogWarning("[MobileRP] Failed to create default Addressables settings.");
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] AddressablesBootstrap failed: " + e.Message);
            }
        }

        private static Type FindDefaultObjectType()
        {
            // Fast path: exact assembly-qualified name.
            Type type = Type.GetType(DefaultObjectTypeName + ", Unity.Addressables.Editor", false);
            if (type != null) return type;

            // Scan already-loaded assemblies.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(DefaultObjectTypeName, false);
                if (type != null) return type;
            }

            // Try loading the editor assembly explicitly.
            try
            {
                var assembly = Assembly.Load("Unity.Addressables.Editor");
                if (assembly != null) return assembly.GetType(DefaultObjectTypeName, false);
            }
            catch (Exception)
            {
                // Addressables package not installed; nothing to bootstrap.
            }

            return null;
        }
    }
}
#endif

