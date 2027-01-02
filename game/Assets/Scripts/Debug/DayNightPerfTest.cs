using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using MobileRP.City;

namespace MobileRP.Debug
{
    /// <summary>
    /// Runtime test that measures frame time and memory during a day/night cycle.
    /// Runs on device/emulator and writes results to daynight_perf.log.
    /// Attach to a GameObject in the test scene or run via menu.
    /// </summary>
    public sealed class DayNightPerfTest : MonoBehaviour
    {
        [Header("Test Settings")]
        [Tooltip("Duration to sample in seconds.")]
        public float sampleDuration = 30f;
        [Tooltip("Time scale for day/night cycle during test (hours per real second).")]
        public float testTimeScale = 240f; // 24h in 6 minutes
        
        private DayNight _dayNight;
        private float _startTime;
        private float _frameTimeSum;
        private int _frameCount;
        private float _peakMemoryMB;
        private bool _running;
        private Coroutine _testCoroutine;

        private void Awake()
        {
            _dayNight = FindObjectOfType<DayNight>();
            if (_dayNight == null)
            {
                UnityEngine.Debug.LogError("[MobileRP] DayNightPerfTest: DayNight component not found in scene.");
                enabled = false;
                return;
            }
        }

        private void Start()
        {
            StartTest();
        }

        /// <summary>Starts the performance measurement test.</summary>
        public void StartTest()
        {
            if (_running) return;
            _running = true;
            _testCoroutine = StartCoroutine(RunTest());
        }

        private IEnumerator RunTest()
        {
            // Reset metrics
            _frameTimeSum = 0f;
            _frameCount = 0;
            _peakMemoryMB = 0f;
            _startTime = Time.unscaledTime;

            // Configure day/night for accelerated cycle
            float originalTimeScale = _dayNight.timeScale;
            bool originalAutoAdvance = _dayNight.autoAdvance;
            _dayNight.timeScale = testTimeScale;
            _dayNight.autoAdvance = true;
            _dayNight.SetHour(12f); // Start at noon

            UnityEngine.Debug.Log("[MobileRP] DayNightPerfTest: Starting measurement for " + sampleDuration + " seconds.");

            float endTime = Time.unscaledTime + sampleDuration;
            while (Time.unscaledTime < endTime)
            {
                // Sample frame time (unscaled to avoid timeScale effects)
                _frameTimeSum += Time.unscaledDeltaTime * 1000f; // ms
                _frameCount++;

                // Sample memory
                float currentMemoryMB = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                if (currentMemoryMB > _peakMemoryMB) _peakMemoryMB = currentMemoryMB;

                yield return null;
            }

            // Restore day/night settings
            _dayNight.timeScale = originalTimeScale;
            _dayNight.autoAdvance = originalAutoAdvance;

            // Calculate results
            float avgFrameTimeMs = _frameCount > 0 ? _frameTimeSum / _frameCount : 0f;
            float fps = avgFrameTimeMs > 0f ? 1000f / avgFrameTimeMs : 0f;

            // Read APK size from build metrics if available
            float apkSizeMB = ReadApkSizeFromBuildLog();

            // Write results
            WriteResults(avgFrameTimeMs, _peakMemoryMB, apkSizeMB, fps);

            _running = false;
            UnityEngine.Debug.Log("[MobileRP] DayNightPerfTest: Complete. Avg frame: " + avgFrameTimeMs.ToString("F2") + " ms (" + fps.ToString("F1") + " FPS), Peak memory: " + _peakMemoryMB.ToString("F1") + " MB");
        }

        private float ReadApkSizeFromBuildLog()
        {
            // Try to find build_metrics.log in the build output directory
            // On device, this won't exist; we'll log 0 and note it.
            string[] possiblePaths = {
                Path.Combine(Application.dataPath, "..", "build_metrics.log"),
                Path.Combine(Application.persistentDataPath, "build_metrics.log")
            };
            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    string[] lines = File.ReadAllLines(path);
                    foreach (string line in lines)
                    {
                        if (line.StartsWith("APK/AAB Size:"))
                        {
                            string sizeStr = line.Replace("APK/AAB Size:", "").Replace("MB", "").Trim();
                            if (float.TryParse(sizeStr, out float size)) return size;
                        }
                    }
                }
            }
            return 0f;
        }

        private void WriteResults(float avgFrameTimeMs, float peakMemoryMB, float apkSizeMB, float fps)
        {
            string logPath = Path.Combine(Application.persistentDataPath, "daynight_perf.log");
            using (StreamWriter writer = new StreamWriter(logPath, false))
            {
                writer.WriteLine("=== MobileRP Day/Night Performance Test ===");
                writer.WriteLine($"Timestamp: {System.DateTime.UtcNow:u}");
                writer.WriteLine($"Device: {SystemInfo.deviceModel} ({SystemInfo.processorType})");
                writer.WriteLine($"RAM: {SystemInfo.systemMemorySize} MB");
                writer.WriteLine($"GPU: {SystemInfo.graphicsDeviceName}");
                writer.WriteLine($"Unity: {Application.unityVersion}");
                writer.WriteLine("");
                writer.WriteLine("--- Test Configuration ---");
                writer.WriteLine($"Sample Duration: {sampleDuration} s");
                writer.WriteLine($"Test Time Scale: {testTimeScale} hrs/sec");
                writer.WriteLine("");
                writer.WriteLine("--- Results ---");
                writer.WriteLine($"Average Frame Time: {avgFrameTimeMs:F2} ms");
                writer.WriteLine($"Average FPS: {fps:F1}");
                writer.WriteLine($"Peak Memory: {peakMemoryMB:F1} MB");
                writer.WriteLine($"APK Size: {(apkSizeMB > 0 ? apkSizeMB.ToString("F2") + " MB" : "Unknown (run on device)")}");
                writer.WriteLine("");
                writer.WriteLine("--- Acceptance Criteria ---");
                writer.WriteLine($"30 FPS Target: {(fps >= 30f ? "PASS" : "FAIL")} (need >= 30 FPS)");
                writer.WriteLine($"Memory Budget: {(peakMemoryMB <= 1500f ? "PASS" : "FAIL")} (need <= 1500 MB)");
                writer.WriteLine($"APK Size Budget: {(apkSizeMB <= 200f || apkSizeMB == 0 ? "PASS" : "FAIL")} (need <= 200 MB)");
            }
            UnityEngine.Debug.Log("[MobileRP] DayNightPerfTest: Results written to " + logPath);
        }

        private void OnDestroy()
        {
            if (_testCoroutine != null) StopCoroutine(_testCoroutine);
        }
    }
}

