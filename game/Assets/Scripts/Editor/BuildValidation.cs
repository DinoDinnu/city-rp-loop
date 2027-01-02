using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace MobileRP.Editor
{
    /// <summary>
    /// Validates that the effective Android texture compression format is ASTC before build.
    /// Fails the build if the format is not ASTC.
    /// </summary>
    public sealed class BuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;

            string format = ResolveEffectiveTextureCompressionFormat();

            if (!string.Equals(format, "ASTC", StringComparison.OrdinalIgnoreCase))
            {
                string msg = $"[MobileRP] Build validation failed: effective Android texture compression format is {format}, but ASTC is required. " +
                    "Set Project Settings > Player > Android > Texture Compression to ASTC (Unity 2022.3 serialized value 3) " +
                    "or set EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC.";
                Debug.LogError(msg);
                throw new BuildFailedException(msg);
            }

            Debug.Log($"[MobileRP] Build validation passed: Android texture compression format = {format}.");
        }

        private static string ResolveEffectiveTextureCompressionFormat()
        {
            // An explicit Build Settings subtarget (non-Generic) overrides Player Settings.
            var subtarget = EditorUserBuildSettings.androidBuildSubtarget;
            if (subtarget != MobileTextureSubtarget.Generic)
                return subtarget.ToString();

            // "Generic" means "don't override": use the Player Settings default format for Android.
            // Unity 2022.3 exposes this internally as PlayerSettings.GetDefaultTextureCompressionFormat.
            try
            {
                var method = typeof(PlayerSettings).GetMethod(
                    "GetDefaultTextureCompressionFormat",
                    BindingFlags.Static | BindingFlags.NonPublic);
                if (method != null)
                {
                    object value = method.Invoke(null, new object[] { BuildTargetGroup.Android });
                    if (value != null) return value.ToString();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MobileRP] Could not query PlayerSettings default texture compression format: {e.Message}");
            }

            // Fallback: read m_BuildTargetDefaultTextureCompressionFormat directly from ProjectSettings.
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    var list = so.FindProperty("m_BuildTargetDefaultTextureCompressionFormat");
                    if (list != null && list.isArray)
                    {
                        for (int i = 0; i < list.arraySize; i++)
                        {
                            var entry = list.GetArrayElementAtIndex(i);
                            var target = entry.FindPropertyRelative("m_BuildTarget");
                            if (target == null || !string.Equals(target.stringValue, "Android", StringComparison.OrdinalIgnoreCase))
                                continue;
                            var fmt = entry.FindPropertyRelative("m_TextureCompressionFormat");
                            if (fmt == null) continue;
                            // Unity 2022.3 TextureCompressionFormat: 1=ETC, 2=ETC2, 3=ASTC, 4=PVRTC, 5=DXTC.
                            switch (fmt.intValue)
                            {
                                case 3: return "ASTC";
                                case 2: return "ETC2";
                                case 1: return "ETC";
                                case 4: return "PVRTC";
                                case 5: return "DXTC";
                                default: return $"Unknown({fmt.intValue})";
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MobileRP] Could not read ProjectSettings texture compression format: {e.Message}");
            }

            return "Unknown";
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
    /// Call from command line: -executeMethod MobileRP.Editor.CiBuildEntry.PerformBuild
    /// </summary>
    public static class CiBuildEntry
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
                throw new Exception("Build failed");
            }
        }
    }
}
