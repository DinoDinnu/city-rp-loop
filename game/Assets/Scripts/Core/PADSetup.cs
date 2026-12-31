using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace MobileRP.Core
{
    /// <summary>
    /// Play Asset Delivery helper. Later districts and event packs live in
    /// on-demand PAD packs; this component queries pack status at runtime via
    /// the AndroidAssetPacks API and logs results so CI can verify the AAB
    /// contains the test pack. Base AAB stays under 200 MB.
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

        private void Start()
        {
            StartCoroutine(LogPackStatusRoutine(TestPackName));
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
                AndroidAssetPacks.GetAssetPackStateAsync(
                    new[] { packName },
                    (totalSizeBytes, states) =>
                    {
                        if (states == null || states.Length == 0)
                        {
                            Debug.LogWarning($"[MobileRP] PAD query returned no state for '{packName}'.");
                            return;
                        }
                        foreach (var state in states)
                        {
                            var result = new PackState
                            {
                                name = state.name,
                                status = state.status.ToString(),
                                error = state.error.ToString(),
                                totalSizeBytes = totalSizeBytes
                            };
                            Debug.Log($"[MobileRP] PAD pack '{result.name}' status={result.status} " +
                                      $"error={result.error} totalSize={result.totalSizeBytes}");
                            onState?.Invoke(result);
                        }
                    });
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
