using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

#if UNITY_EDITOR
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
                UnityEngine.Debug.LogError(msg);
                throw new BuildFailedException(msg);
            }

            UnityEngine.Debug.Log($"[MobileRP] Build validation passed: Android texture compression format = {format}.");
        }

        private static string ResolveEffectiveTextureCompressionFormat()
        {
            // An explicit Build Settings subtarget (non-Generic) overrides Player Settings.
            var subtarget = EditorUserBuildSettings.androidBuildSubtarget;
            if (subtarget != MobileTextureSubtarget.Generic)
                return subtarget.ToString();

            // "Generic" means "don't override": use the Player Settings default format for Android.
            // 1) Ask Unity directly (internal API in 2022.3; returns TextureCompressionFormat enum).
            try
            {
                var method = typeof(PlayerSettings).GetMethod(
                    "GetDefaultTextureCompressionFormat",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (method != null)
                {
                    object value = method.Invoke(null, new object[] { BuildTargetGroup.Android });
                    if (value != null)
                    {
                        string name = value.ToString();
                        // The internal API may return enum value 0 ("Unknown") when no default
                        // is set; don't short-circuit on that—fall through to the serialized asset.
                        if (!string.Equals(name, "Unknown", StringComparison.OrdinalIgnoreCase))
                            return name;
                    }
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"[MobileRP] Could not query PlayerSettings default texture compression format: {e.Message}");
            }

            // 2) Read the serialized PlayerSettings asset via AssetDatabase.
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    string resolved = ReadFormatFromSerializedSettings(so);
                    if (!string.IsNullOrEmpty(resolved)) return resolved;
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"[MobileRP] Could not read serialized ProjectSettings: {e.Message}");
            }

            // 3) Read ProjectSettings.asset from disk (Unity 2022.3 serialized enum: 3 = ASTC).
            string diag = "no-path";
            try
            {
                string projectSettingsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset"));
                diag = $"path={projectSettingsPath} exists={File.Exists(projectSettingsPath)}";
                if (File.Exists(projectSettingsPath))
                {
                    string text = File.ReadAllText(projectSettingsPath);
                    var match = Regex.Match(
                        text,
                        @"m_BuildTargetDefaultTextureCompressionFormat:[\s\S]*?m_BuildTarget:\s*Android\s*\r?\n\s*m_TextureCompressionFormat:\s*(\d+)");
                    diag += $" match={match.Success} hasField={text.Contains("m_BuildTargetDefaultTextureCompressionFormat")}";
                    if (match.Success && int.TryParse(match.Groups[1].Value, out int value))
                    {
                        return MapTextureCompressionFormat(value);
                    }
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"[MobileRP] Could not read ProjectSettings texture compression format: {e.Message} ({diag})");
            }

            UnityEngine.Debug.LogWarning($"[MobileRP] Could not resolve Android texture compression format ({diag}).");
            return "Unknown";
        }

        private static string ReadFormatFromSerializedSettings(SerializedObject so)
        {
            var list = so.FindProperty("m_BuildTargetDefaultTextureCompressionFormat");
            if (list == null || !list.isArray) return null;
            for (int i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                var target = entry.FindPropertyRelative("m_BuildTarget");
                if (target == null || !string.Equals(target.stringValue, "Android", StringComparison.OrdinalIgnoreCase))
                    continue;
                var fmt = entry.FindPropertyRelative("m_TextureCompressionFormat");
                if (fmt != null) return MapTextureCompressionFormat(fmt.intValue);
            }
            return null;
        }

        private static string MapTextureCompressionFormat(int value)
        {
            // Unity 2022.3 TextureCompressionFormat enum:
            // 0=Unknown, 1=ETC, 2=ETC2, 3=ASTC, 4=PVRTC, 5=DXTC, 6=BPTC, 7=DXTC_RGTC.
            switch (value)
            {
                case 3: return "ASTC";
                case 2: return "ETC2";
                case 1: return "ETC";
                case 4: return "PVRTC";
                case 5: return "DXTC";
                case 6: return "BPTC";
                case 7: return "DXTC_RGTC";
                default: return $"Unknown({value})";
            }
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
                UnityEngine.Debug.Log($"[MobileRP] APK size: {sizeMB:F2} MB");
            }
            else
            {
                UnityEngine.Debug.LogWarning($"[MobileRP] APK not found at {outputPath}");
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
                UnityEngine.Debug.Log($"[MobileRP] Build succeeded for Android target.");
            }
            else
            {
                UnityEngine.Debug.LogError($"[MobileRP] Build failed: {report.summary.result}");
                throw new Exception("Build failed");
            }
        }
    }
}
#endif

