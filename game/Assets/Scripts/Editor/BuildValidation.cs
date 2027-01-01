using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace MobileRP.Editor
{
    /// <summary>
    /// Validates that Android texture compression format is set to ASTC before build.
    /// Fails the build if the format is not ASTC.
    /// </summary>
    public sealed class BuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;

            var format = EditorUserBuildSettings.androidTextureCompressionFormat;
            const AndroidTextureCompressionFormat RequiredFormat = AndroidTextureCompressionFormat.ASTC;

            if (format != RequiredFormat)
            {
                string msg = $"[MobileRP] Build validation failed: Android texture compression format is {format}, but ASTC is required. " +
                    $"Set 'EditorUserBuildSettings.androidTextureCompressionFormat = AndroidTextureCompressionFormat.ASTC' " +
                    $"or configure in Project Settings > Player > Android > Texture Compression.";
                Debug.LogError(msg);
                throw new BuildFailedException(msg);
            }

            Debug.Log($"[MobileRP] Build validation passed: Android texture compression format = {format} (ASTC).");
        }
    }
}
