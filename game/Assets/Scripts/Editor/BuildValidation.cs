using System.IO;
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

    /// <summary>
    /// Post-build processor to log APK size for CI metrics.
    /// </summary>
    public sealed class BuildSizeLogger : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;

            string outputPath = report.summary.outputPath;
            if (File.Exists(outputPath))
            {
                FileInfo fileInfo = new FileInfo(outputPath);
                double sizeMB = fileInfo.Length / (1024.0 * 1024.0);
                Debug.Log($"[MobileRP] APK size: {sizeMB:F2} MB");
            }
            else
            {
                Debug.LogWarning($"[MobileRP] APK not found at {outputPath}");
            }
        }
    }

    /// <summary>
    /// Static build entry point for CI. Sets explicit Android target and builds.
    /// Call from command line: -executeMethod MobileRP.Editor.BuildValidation.PerformBuild
    /// </summary>
    public static class BuildValidation
    {
        public static void PerformBuild()
        {
            // Explicitly set Android target (avoids relying on m_activeBuildTarget: 12)
            EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android);
            
            string[] scenes = { "Assets/Scenes/Main.unity" };
            string outputPath = "Builds/MobileRP.apk";
            
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            
            BuildReport report = BuildPipeline.BuildPlayer(options);
            
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[MobileRP] Build succeeded for Android target.");
            }
            else
            {
                Debug.LogError($"[MobileRP] Build failed: {report.summary.result}");
                throw new System.Exception("Build failed");
            }
        }
    }
}