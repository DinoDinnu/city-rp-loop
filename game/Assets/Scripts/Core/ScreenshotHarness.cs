#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using System.Collections;
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

namespace MobileRP.Core
{
    /// <summary>
    /// Editor-only screenshot harness: captures the current (blank) scene view
    /// to game/Screenshots so CI can verify rendering works.
    /// Usage: run the 'MobileRP/Capture Screenshot' menu item in batch mode.
    /// </summary>
    public static class ScreenshotHarness
    {
        private static string OutputDir =>
            Path.Combine(Application.dataPath, "..", "Screenshots");

        [MenuItem("MobileRP/Capture Screenshot")]
        public static void Capture()
        {
            Directory.CreateDirectory(OutputDir);
            string path = Path.Combine(OutputDir, "harness.png");

            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("HarnessCamera");
                cam = go.AddComponent<Camera>();
                Object.DontDestroyOnLoad(go);
            }

            int w = 640, h = 360;
            var rt = new RenderTexture(w, h, 16);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(tex);

            UnityEngine.Debug.Log($"[MobileRP] Screenshot saved: {path}");
        }

        /// <summary>
        /// Editor performance test: runs a short play session and logs average frame time and peak memory.
        /// Call from CI: -executeMethod MobileRP.Core.ScreenshotHarness.RunPerformanceTest
        /// </summary>
        [MenuItem("MobileRP/Run Performance Test")]
        public static void RunPerformanceTest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.isPlaying = true;
        }

        private static bool _testRunning = false;
        private static List<float> _frameTimes = new List<float>();
        private static long _peakMemory = 0;
        private static Stopwatch _sw = new Stopwatch();
        private const float TestDurationSeconds = 5f;

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _testRunning = true;
                _frameTimes.Clear();
                _peakMemory = 0;
                _sw.Restart();
                EditorApplication.update += OnEditorUpdate;
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                if (_testRunning)
                {
                    EditorApplication.update -= OnEditorUpdate;
                    LogResults();
                    _testRunning = false;
                }
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            }
        }

        private static void OnEditorUpdate()
        {
            if (!_testRunning) return;

            float frameTime = Time.unscaledDeltaTime * 1000f; // ms
            _frameTimes.Add(frameTime);

            long mem = GC.GetTotalMemory(false);
            if (mem > _peakMemory) _peakMemory = mem;

            if (_sw.Elapsed.TotalSeconds >= TestDurationSeconds)
            {
                EditorApplication.isPlaying = false;
            }
        }

        private static void LogResults()
        {
            if (_frameTimes.Count == 0) return;

            float sum = 0f;
            foreach (float t in _frameTimes) sum += t;
            float avgFrameTime = sum / _frameTimes.Count;
            float peakMemoryMB = _peakMemory / (1024f * 1024f);

            UnityEngine.Debug.Log($"[MobileRP] Performance Test Results:");
            UnityEngine.Debug.Log($"  Average Frame Time: {avgFrameTime:F2} ms ({(1000f/avgFrameTime):F1} FPS)");
            UnityEngine.Debug.Log($"  Peak Memory: {peakMemoryMB:F2} MB");
            UnityEngine.Debug.Log($"  Frames Sampled: {_frameTimes.Count} over {TestDurationSeconds}s");
        }
    }
}
#endif
