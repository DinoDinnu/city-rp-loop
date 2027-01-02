using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace MobileRP.Editor
{
    /// <summary>
    /// Post-build processor that captures the base APK/AAB size and appends it
    /// to build_metrics.log for the vertical slice acceptance test.
    /// Runs after BuildLogger to ensure size is recorded.
    /// </summary>
    public class PostBuildSizeLogger : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100; // Run after BuildLogger (order 0)

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.result != BuildResult.Succeeded)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] PostBuildSizeLogger: Build failed, skipping size logging.");
                return;
            }

            string outputPath = report.summary.outputPath;
            if (string.IsNullOrEmpty(outputPath) || !File.Exists(outputPath))
            {
                UnityEngine.Debug.LogWarning("[MobileRP] PostBuildSizeLogger: Build output not found at: " + outputPath);
                return;
            }

            FileInfo fileInfo = new FileInfo(outputPath);
            float sizeMB = fileInfo.Length / (1024f * 1024f);

            // Append to build_metrics.log in the build output directory
            string logPath = Path.Combine(Path.GetDirectoryName(outputPath), "build_metrics.log");
            if (File.Exists(logPath))
            {
                string[] lines = File.ReadAllLines(logPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("APK/AAB Size:"))
                    {
                        lines[i] = $"APK/AAB Size: {sizeMB:F2} MB";
                        break;
                    }
                }
                File.WriteAllLines(logPath, lines);
            }
            else
            {
                // Create new log if missing
                using (StreamWriter writer = new StreamWriter(logPath, false))
                {
                    writer.WriteLine("=== MobileRP Build Metrics ===");
                    writer.WriteLine($"Timestamp: {System.DateTime.UtcNow:u}");
                    writer.WriteLine($"Build Target: {report.summary.platform}");
                    writer.WriteLine($"Output Path: {outputPath}");
                    writer.WriteLine($"APK/AAB Size: {sizeMB:F2} MB");
                    writer.WriteLine($"Build Duration: {report.summary.totalTime.TotalSeconds:F1} s");
                    writer.WriteLine("");
                    writer.WriteLine("--- Runtime Metrics (to be filled by test run) ---");
                    writer.WriteLine("Avg Frame Time (ms): PENDING");
                    writer.WriteLine("Peak Memory (MB): PENDING");
                }
            }

            // Also update game/Logs/daynight_perf.log
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string logsDir = Path.Combine(projectRoot, "Logs");
            if (!Directory.Exists(logsDir))
                Directory.CreateDirectory(logsDir);
            string perfLogPath = Path.Combine(logsDir, "daynight_perf.log");
            if (File.Exists(perfLogPath))
            {
                string[] lines = File.ReadAllLines(perfLogPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("APK/AAB Size:"))
                    {
                        lines[i] = $"APK/AAB Size: {sizeMB:F2} MB";
                        break;
                    }
                }
                File.WriteAllLines(perfLogPath, lines);
            }

            UnityEngine.Debug.Log($"[MobileRP] PostBuildSizeLogger: APK/AAB Size recorded: {sizeMB:F2} MB");
        }
    }
}
