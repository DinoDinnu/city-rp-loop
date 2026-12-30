using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.AndroidAssetPacks;
#endif

namespace MobileRP.Core
{
    /// <summary>
    /// Play Asset Delivery helper. Later districts and event packs live in
    /// on-demand PAD packs; this component queries pack status at runtime via
    /// the AndroidAssetPacks module API and logs results so CI can verify the
    /// AAB contains the test pack. Base AAB stays under 200 MB.
    /// </summary>
    public sealed class PADSetup : MonoBehaviour
    {
        public const string TestPackName = "testpack";

        private void Start()
        {
            StartCoroutine(LogPackStatusRoutine(TestPackName));
        }

        /// <summary>
        /// Starts an async query for a PAD pack's state. Returns true if the
        /// query was started; the actual state is delivered via the callback.
        /// On non-Android (editor) targets this is a no-op stub.
        /// </summary>
        public static bool QueryPackState(string packName, Action<AssetPackState> onState = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var request = AndroidAssetPacks.GetAssetPackStateAsync(packName);
                if (request == null)
                {
                    Debug.LogWarning($"[MobileRP] PAD query returned null for '{packName}'.");
                    return false;
                }
                request.Completed += operation =>
                {
                    var states = operation.GetAssetPackStates();
                    foreach (var state in states)
                    {
                        Debug.Log($"[MobileRP] PAD pack '{state.name}' status={state.status} size={state.sizeBytes}");
                        onState?.Invoke(state);
                    }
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
            onState?.Invoke(default);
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
