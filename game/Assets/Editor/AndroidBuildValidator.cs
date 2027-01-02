using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace MobileRP.Editor
{
    /// <summary>
    /// Validates Android build configuration for MobileRP.
    /// Run via Menu: MobileRP/Build/Validate Android Config
    /// </summary>
    public static class AndroidBuildValidator
    {
        [MenuItem("MobileRP/Build/Validate Android Config")]
        public static void Validate()
        {
            bool allOk = true;
            
            // 1. Build target
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogError("[MobileRP] Build target is not Android. Switch to Android in Build Settings.");
                allOk = false;
            }
            else
            {
                Debug.Log("[MobileRP] ✓ Build target: Android");
            }

            // 2. Scripting backend
            var backend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
            if (backend != ScriptingImplementation.IL2CPP)
            {
                Debug.LogWarning("[MobileRP] Scripting backend is not IL2CPP. IL2CPP recommended for performance.");
            }
            else
            {
                Debug.Log("[MobileRP] ✓ Scripting backend: IL2CPP");
            }

            // 3. Architecture
            var arch = PlayerSettings.Android.targetArchitectures;
            if ((arch & AndroidArchitecture.ARM64) == 0)
            {
                Debug.LogError("[MobileRP] ARM64 architecture not enabled. Required for 64-bit devices.");
                allOk = false;
            }
            else
            {
                Debug.Log("[MobileRP] ✓ Architecture includes ARM64");
            }

            // 4. Minimum API level
            int minApi = (int)PlayerSettings.Android.minSdkVersion;
            if (minApi < 24)
            {
                Debug.LogWarning("[MobileRP] Min API level < 24 (Android 7.0). Consider API 24+ for better compatibility.");
            }
            else
            {
                Debug.Log($"[MobileRP] ✓ Min API level: {minApi}");
            }

            // 5. Target API level
            int targetApi = (int)PlayerSettings.Android.targetSdkVersion;
            if (targetApi < 33)
            {
                Debug.LogWarning("[MobileRP] Target API level < 33. Google Play requires API 33+ for new apps.");
            }
            else
            {
                Debug.Log($"[MobileRP] ✓ Target API level: {targetApi}");
            }

            // 6. URP Asset assigned
            var urpAsset = GraphicsSettings.currentRenderPipeline;
            if (urpAsset == null)
            {
                Debug.LogError("[MobileRP] No URP Asset assigned in Graphics Settings.");
                allOk = false;
            }
            else
            {
                Debug.Log($"[MobileRP] ✓ URP Asset: {urpAsset.name}");
            }

            // 7. Color space
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                Debug.LogWarning("[MobileRP] Color space is not Linear. Linear recommended for URP.");
            }
            else
            {
                Debug.Log("[MobileRP] ✓ Color space: Linear");
            }

            // 8. Stripping level
            var stripping = PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android);
            if (stripping != ManagedStrippingLevel.High)
            {
                Debug.LogWarning("[MobileRP] Managed stripping level is not High. High recommended for size.");
            }
            else
            {
                Debug.Log("[MobileRP] ✓ Managed stripping: High");
            }

            // 9. Bundle version code
            int versionCode = PlayerSettings.Android.bundleVersionCode;
            if (versionCode <= 0)
            {
                Debug.LogWarning("[MobileRP] Bundle version code not set.");
            }
            else
            {
                Debug.Log($"[MobileRP] ✓ Bundle version code: {versionCode}");
            }

            // 10. Internet permission (needed for AdMob, but we're offline-first)
            // Check if INTERNET permission is in manifest
            Debug.Log("[MobileRP] Note: Ensure AndroidManifest.xml has INTERNET permission if using AdMob.");

            if (allOk)
            {
                Debug.Log("[MobileRP] Android build validation PASSED.");
            }
            else
            {
                Debug.LogError("[MobileRP] Android build validation FAILED. Fix errors above before building.");
            }
        }

        /// <summary>
        /// Auto-run validation before build.
        /// </summary>
        public class PreBuildValidator : IPreprocessBuildWithReport
        {
            public int callbackOrder => 0;
            public void OnPreprocessBuild(BuildReport report)
            {
                if (report.summary.platform == BuildTarget.Android)
                {
                    Validate();
                }
            }
        }
    }
}