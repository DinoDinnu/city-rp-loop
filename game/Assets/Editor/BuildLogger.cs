using System.IO;
using System.Diagnostics;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace MobileRP.Editor
{
    /// <summary>
    /// Post-build processor that logs APK/AAB size, and provides hooks for
    /// runtime frame time and memory measurement.
    /// </summary>
    public class BuildLogger : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.result != BuildResult.Succeeded)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] Build failed, skipping metrics logging.");
                return;
            }

            string outputPath = report.summary.outputPath;
            if (string.IsNullOrEmpty(outputPath) || !File.Exists(outputPath))
            {
                UnityEngine.Debug.LogWarning("[MobileRP] Build output not found at: " + outputPath);
                return;
            }

            FileInfo fileInfo = new FileInfo(outputPath);
            float sizeMB = fileInfo.Length / (1024f * 1024f);

            string logPath = Path.Combine(Path.GetDirectoryName(outputPath), "build_metrics.log");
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
                writer.WriteLine("");
                writer.WriteLine("Note: Run BuildMetricsCollector test scene on device to populate runtime metrics.");
            }

            // Also write to game/Logs/daynight_perf.log for acceptance test
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string logsDir = Path.Combine(projectRoot, "Logs");
            if (!Directory.Exists(logsDir))
                Directory.CreateDirectory(logsDir);
            string perfLogPath = Path.Combine(logsDir, "daynight_perf.log");
            using (StreamWriter writer = new StreamWriter(perfLogPath, false))
            {
                writer.WriteLine("=== MobileRP Day/Night Performance Log ===");
                writer.WriteLine($"Timestamp: {System.DateTime.UtcNow:u}");
                writer.WriteLine($"Build Target: {report.summary.platform}");
                writer.WriteLine($"APK/AAB Size: {sizeMB:F2} MB");
                writer.WriteLine("Avg Frame Time (ms): PENDING");
                writer.WriteLine("Peak Memory (MB): PENDING");
                writer.WriteLine("");
                writer.WriteLine("Note: Run DayNightPerfTest on device to populate runtime metrics.");
            }

            UnityEngine.Debug.Log($"[MobileRP] Build metrics logged to: {logPath}");
            UnityEngine.Debug.Log($"[MobileRP] Performance log written to: {perfLogPath}");
            UnityEngine.Debug.Log($"[MobileRP] APK/AAB Size: {sizeMB:F2} MB");
        }
    }

}

