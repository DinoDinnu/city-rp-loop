using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace MobileRP.Diagnostics
{
    /// <summary>
    /// Runtime component to measure average frame time and peak memory over a short test.
    /// Add to a test scene and enable 'Run On Start' to auto-collect metrics.
    /// Results are written to Application.persistentDataPath/build_metrics.log on device.
    /// CI should pull this file via adb and merge with the build-time log.
    /// </summary>
    public class BuildMetricsCollector : MonoBehaviour
    {
        [Header("Test Settings")]
        [Tooltip("Duration of the measurement window in seconds.")]
        public float testDuration = 10f;
        [Tooltip("Automatically start measurement on scene load.")]
        public bool runOnStart = true;
        [Tooltip("Log results to Unity console.")]
        public bool logResults = true;

        private float _timer;
        private float _frameTimeSum;
        private int _frameCount;
        private long _peakMemoryBytes;
        private bool _running;

        private void Start()
        {
            if (runOnStart) BeginTest();
        }

        public void BeginTest()
        {
            _timer = 0f;
            _frameTimeSum = 0f;
            _frameCount = 0;
            _peakMemoryBytes = 0;
            _running = true;
            UnityEngine.Debug.Log("[MobileRP] BuildMetricsCollector: Test started.");
        }

        private void Update()
        {
            if (!_running) return;

            _timer += Time.unscaledDeltaTime;
            _frameTimeSum += Time.unscaledDeltaTime * 1000f; // ms
            _frameCount++;

            // Use GC memory only for broader compatibility; Profiler.GetTotalAllocatedMemoryLong
            // requires Development Build and may not be available in release.
            long currentMem = System.GC.GetTotalMemory(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            currentMem += Profiler.GetTotalAllocatedMemoryLong();
#endif
            if (currentMem > _peakMemoryBytes) _peakMemoryBytes = currentMem;

            if (_timer >= testDuration)
            {
                _running = false;
                FinishTest();
            }
        }

        private void FinishTest()
        {
            float avgFrameMs = _frameCount > 0 ? _frameTimeSum / _frameCount : 0f;
            float peakMemoryMB = _peakMemoryBytes / (1024f * 1024f);

            string logPath = Path.Combine(Application.persistentDataPath, "build_metrics.log");
            string[] lines = File.Exists(logPath) ? File.ReadAllLines(logPath) : new string[0];
            using (StreamWriter writer = new StreamWriter(logPath, false))
            {
                foreach (string line in lines)
                {
                    if (line.StartsWith("Avg Frame Time"))
                        writer.WriteLine($"Avg Frame Time (ms): {avgFrameMs:F2}");
                    else if (line.StartsWith("Peak Memory"))
                        writer.WriteLine($"Peak Memory (MB): {peakMemoryMB:F2}");
                    else
                        writer.WriteLine(line);
                }
            }

            if (logResults)
            {
                UnityEngine.Debug.Log($"[MobileRP] Build Metrics: Avg Frame Time = {avgFrameMs:F2} ms, Peak Memory = {peakMemoryMB:F2} MB");
                UnityEngine.Debug.Log($"[MobileRP] Metrics written to: {logPath}");
            }
        }
    }
}

