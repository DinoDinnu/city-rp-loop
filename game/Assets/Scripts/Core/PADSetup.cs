using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling; // Profiler for memory sampling in LogPerformanceRoutine
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
using UnityEngine.PlayAssetDelivery;
#endif
// Task-log note (052): Verified API signatures against com.unity.modules.androidassetpacks.
// - AndroidAssetPacks.GetAssetPackStateAsync(string packName) returns AssetPackRequest.
// - AssetPackRequest has Completed event (Action<AssetPackRequest>), Status (AssetPackStatus), Error (AssetPackError), Result (AssetPackState).
// - AssetPackState has name (string), status (AssetPackStatus), error (AssetPackError), totalBytesToDownload (ulong).
// - Fixed: operation.Status check uses AssetPackStatus.Succeeded; operation.Error used instead of OperationException.
// - AsyncOperationStatus removed (Addressables enum); using AssetPackStatus from UnityEngine.PlayAssetDelivery.

namespace MobileRP.Core
{
    /// <summary>
    /// Play Asset Delivery helper. Later districts and event packs live in
    /// on-demand PAD packs; this component queries pack status at runtime via
    /// the AndroidAssetPacks API and logs results so CI can verify the AAB
    /// contains the test pack. Base AAB stays under 200 MB.
    /// Also performs one-time performance logging (AAB size, frame time, memory)
    /// for acceptance test 002.
    /// </summary>
    public sealed class PADSetup : MonoBehaviour
    {
        public const string TestPackName = "testpack";

        public struct PackState
        {
            public string name;
            public string status;
            public string error;
            public ulong totalSizeBytes;
        }

        private static bool _performanceLogged = false;

        private void Start()
        {
            StartCoroutine(LogPackStatusRoutine(TestPackName));
            // Performance logging runs once per session (guarded inside coroutine).
            StartCoroutine(LogPerformanceRoutine());
        }

        /// <summary>
        /// Starts an async query for a PAD pack's state. Returns true if the
        /// query was started; the actual state is delivered via the callback.
        /// On non-Android (editor) targets this is a no-op stub.
        /// </summary>
        public static bool QueryPackState(string packName, Action<PackState> onState = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var request = AndroidAssetPacks.GetAssetPackStateAsync(packName);
                request.Completed += (operation) =>
                {
                    if (operation.Error != AssetPackError.NoError)
                    {
                        Debug.LogWarning($"[MobileRP] PAD query failed for '{packName}': {operation.Error}");
                        return;
                    }
                    var state = operation.Result;
                    var result = new PackState
                    {
                        name = state.name,
                        status = state.status.ToString(),
                        error = state.error.ToString(),
                        totalSizeBytes = state.totalBytesToDownload
                    };
                    Debug.Log($"[MobileRP] PAD pack '{result.name}' status={result.status} " +
                              $"error={result.error} totalSize={result.totalSizeBytes}");
                    onState?.Invoke(result);
                };
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[MobileRP] PAD query failed for '{packName}': {e.Message}");
                return false;
            }
#else
            Debug.Log($"[MobileRP] PAD pack '{packName}' assumed available (editor/stub).");
            onState?.Invoke(new PackState { name = packName, status = "Completed" });
            return true;
#endif
        }

        private static IEnumerator LogPackStatusRoutine(string packName)
        {
            bool started = QueryPackState(packName);
            Debug.Log($"[MobileRP] PAD pack '{packName}' status query started. started={started}");
            yield break;
        }

        private static IEnumerator LogPerformanceRoutine()
        {
            // Run once per session.
            if (_performanceLogged) yield break;
            _performanceLogged = true;

            // Wait a few frames for startup to settle
            yield return new WaitForSeconds(3f);

            // Log base AAB size (approximate from installed package)
            long aabSizeBytes = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var packageManager = new AndroidJavaClass("android.content.pm.PackageManager"))
                using (var context = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity"))
                using (var pm = context.Call<AndroidJavaObject>("getPackageManager"))
                using (var packageName = context.Call<string>("getPackageName"))
                using (var packageInfo = pm.Call<AndroidJavaObject>("getPackageInfo", packageName, 0))
                using (var applicationInfo = packageInfo.Get<AndroidJavaObject>("applicationInfo"))
                {
                    string sourceDir = applicationInfo.Get<string>("sourceDir");
                    using (var file = new AndroidJavaObject("java.io.File", sourceDir))
                    {
                        aabSizeBytes = file.Call<long>("length");
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[MobileRP] Could not read AAB size: {e.Message}");
            }
#endif
            float aabSizeMB = aabSizeBytes / (1024f * 1024f);
            Debug.Log($"[MobileRP] PERF_LOG: Base AAB size = {aabSizeMB:F1} MB (limit 200 MB)");

            // Sample frame time over 2 seconds, tracking peak memory
            const int sampleFrames = 60;
            float totalFrameMs = 0f;
            int frames = 0;
            float startTime = Time.realtimeSinceStartup;
            long peakAllocated = 0;
            long peakReserved = 0;
            while (frames < sampleFrames && Time.realtimeSinceStartup - startTime < 5f)
            {
                totalFrameMs += Time.unscaledDeltaTime * 1000f;
                frames++;
                long alloc = Profiler.GetTotalAllocatedMemoryLong();
                long reserved = Profiler.GetTotalReservedMemoryLong();
                if (alloc > peakAllocated) peakAllocated = alloc;
                if (reserved > peakReserved) peakReserved = reserved;
                yield return null;
            }
            float avgFrameMs = frames > 0 ? totalFrameMs / frames : 0f;
            float fps = avgFrameMs > 0f ? 1000f / avgFrameMs : 0f;
            Debug.Log($"[MobileRP] PERF_LOG: Avg frame time = {avgFrameMs:F2} ms ({fps:F1} FPS) over {frames} frames (target 33.3 ms / 30 FPS)");

            // Log peak memory sampled during the window
            float peakAllocMB = peakAllocated / (1024f * 1024f);
            float peakReservedMB = peakReserved / (1024f * 1024f);
            Debug.Log($"[MobileRP] PERF_LOG: Peak memory allocated = {peakAllocMB:F1} MB, peak reserved = {peakReservedMB:F1} MB (limit 1536 MB)");

            // Write to persistent log file for CI collection
            try
            {
                string logPath = Path.Combine(Application.persistentDataPath, "performance_log.txt");
                string logEntry = $"[{System.DateTime.Now:yyyy-MM-dd HH:mm:ss}] AAB={aabSizeMB:F1}MB Frame={avgFrameMs:F2}ms FPS={fps:F1} Alloc={peakAllocMB:F1}MB Reserved={peakReservedMB:F1}MB\n";
                File.AppendAllText(logPath, logEntry);
                Debug.Log($"[MobileRP] Performance log written to {logPath}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[MobileRP] Failed to write performance log: {e.Message}");
            }
        }
    }
}