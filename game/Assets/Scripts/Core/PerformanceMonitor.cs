using UnityEngine;
using UnityEngine.Profiling;
using System.Collections;
using System.IO;

namespace MobileRP.Core
{
    /// <summary>
    /// Runtime performance monitor that logs average frame time and peak memory.
    /// Attach to a GameObject in the test scene (e.g., VerticalSlice.unity).
    /// Call StartMonitoring() to begin, StopMonitoring() to end and write log.
    /// </summary>
    public sealed class PerformanceMonitor : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("Duration in seconds to measure performance.")]
        public float measureDuration = 30f;
        
        [Tooltip("Log file name (relative to persistentDataPath).")]
        public string logFileName = "vertical_slice_perf.log";

        private float _startTime;
        private float _frameCount;
        private float _totalFrameTime;
        private float _maxFrameTime;
        private long _peakMemory;
        private bool _isMonitoring;
        private Coroutine _monitorCoroutine;

        /// <summary>Starts monitoring for the configured duration.</summary>
        public void StartMonitoring()
        {
            if (_isMonitoring) return;
            _isMonitoring = true;
            _startTime = Time.unscaledTime;
            _frameCount = 0f;
            _totalFrameTime = 0f;
            _maxFrameTime = 0f;
            _peakMemory = 0L;
            _monitorCoroutine = StartCoroutine(MonitorRoutine());
            UnityEngine.Debug.Log("[MobileRP] Performance monitoring started.");
        }

        /// <summary>Stops monitoring and writes the log file.</summary>
        public void StopMonitoring()
        {
            if (!_isMonitoring) return;
            _isMonitoring = false;
            if (_monitorCoroutine != null) StopCoroutine(_monitorCoroutine);
            WriteLog();
            UnityEngine.Debug.Log("[MobileRP] Performance monitoring stopped. Log written.");
        }

        private IEnumerator MonitorRoutine()
        {
            var wait = new WaitForEndOfFrame();
            while (_isMonitoring && Time.unscaledTime - _startTime < measureDuration)
            {
                yield return wait;
                float frameTime = Time.unscaledDeltaTime * 1000f; // ms
                _totalFrameTime += frameTime;
                _frameCount++;
                if (frameTime > _maxFrameTime) _maxFrameTime = frameTime;
                
                long mem = Profiler.GetTotalAllocatedMemoryLong();
                if (mem > _peakMemory) _peakMemory = mem;
            }
            if (_isMonitoring) StopMonitoring();
        }

        private void WriteLog()
        {
            float avgFrameTime = _frameCount > 0 ? _totalFrameTime / _frameCount : 0f;
            float peakMemoryMB = _peakMemory / (1024f * 1024f);
            
            string logPath = Path.Combine(Application.persistentDataPath, logFileName);
            using (StreamWriter writer = new StreamWriter(logPath, false))
            {
                writer.WriteLine("=== MobileRP Vertical Slice Performance ===");
                writer.WriteLine($"Timestamp: {System.DateTime.UtcNow:u}");
                writer.WriteLine($"Measure Duration: {measureDuration} s");
                writer.WriteLine($"Frames Measured: {_frameCount}");
                writer.WriteLine($"Average Frame Time: {avgFrameTime:F2} ms");
                writer.WriteLine($"Max Frame Time: {_maxFrameTime:F2} ms");
                writer.WriteLine($"Target Frame Time: 33.33 ms (30 FPS)");
                writer.WriteLine($"Frame Time PASS: {(avgFrameTime <= 33.33f ? "YES" : "NO")}");
                writer.WriteLine($"");
                writer.WriteLine($"Peak Memory: {peakMemoryMB:F2} MB");
                writer.WriteLine($"Target Memory: 1536 MB (1.5 GB)");
                writer.WriteLine($"Memory PASS: {(peakMemoryMB <= 1536f ? "YES" : "NO")}");
            }
            
            // Also append to the build_metrics.log if it exists
            string buildLogPath = Path.Combine(Application.persistentDataPath, "build_metrics.log");
            if (File.Exists(buildLogPath))
            {
                string[] lines = File.ReadAllLines(buildLogPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("Avg Frame Time"))
                        lines[i] = $"Avg Frame Time (ms): {avgFrameTime:F2}";
                    else if (lines[i].StartsWith("Peak Memory"))
                        lines[i] = $"Peak Memory (MB): {peakMemoryMB:F2}";
                }
                File.WriteAllLines(buildLogPath, lines);
            }
            
            UnityEngine.Debug.Log($"[MobileRP] Avg Frame Time: {avgFrameTime:F2} ms, Peak Memory: {peakMemoryMB:F2} MB");
        }

        private void OnDestroy()
        {
            if (_isMonitoring) StopMonitoring();
        }
    }
}

