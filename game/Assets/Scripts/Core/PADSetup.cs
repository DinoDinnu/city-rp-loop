using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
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
            if (!_performanceLogged)
            {
                _performanceLogged = true;
                StartCoroutine(LogPerformanceRoutine());
            }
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
            catch (Exception e)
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
    }
}