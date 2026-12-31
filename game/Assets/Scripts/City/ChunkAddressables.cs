using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace MobileRP.City
{
    /// <summary>
    /// Handles Addressables loading/unloading of chunk scenes.
    /// Each chunk is an additive scene addressed by a key like "Chunk_x_z".
    /// </summary>
    public sealed class ChunkAddressables : MonoBehaviour
    {
        [Tooltip("Prefix for chunk addressable keys. Full key = prefix + '_' + x + '_' + z.")]
        public string chunkKeyPrefix = "Chunk";
        
        [Tooltip("Addressable key for the far low-detail skyline prefab.")]
        public string skylineKey = "Skyline";

        private readonly Dictionary<string, AsyncOperationHandle<SceneInstance>> _loadedChunks
            = new Dictionary<string, AsyncOperationHandle<SceneInstance>>();
        private AsyncOperationHandle<GameObject> _skylineHandle;
        private bool _skylineLoaded = false;

        /// <summary>
        /// Returns true if the far skyline has been loaded.
        /// </summary>
        public bool IsSkylineLoaded => _skylineLoaded;

        /// <summary>
        /// Loads a chunk additively by its grid coordinates.
        /// </summary>
        public void LoadChunk(int chunkX, int chunkZ, Action<bool> onComplete = null)
        {
            string key = $"{chunkKeyPrefix}_{chunkX}_{chunkZ}";
            if (_loadedChunks.ContainsKey(key))
            {
                onComplete?.Invoke(true);
                return;
            }

            Addressables.LoadSceneAsync(key, UnityEngine.SceneManagement.LoadSceneMode.Additive)
                .Completed += handle =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded)
                    {
                        _loadedChunks[key] = handle;
                        Debug.Log($"[MobileRP] Loaded chunk {key}");
                        onComplete?.Invoke(true);
                    }
                    else
                    {
                        Debug.LogWarning($"[MobileRP] Failed to load chunk {key}: {handle.OperationException}");
                        onComplete?.Invoke(false);
                    }
                };
        }

        /// <summary>
        /// Unloads a chunk by its grid coordinates.
        /// </summary>
        public void UnloadChunk(int chunkX, int chunkZ)
        {
            string key = $"{chunkKeyPrefix}_{chunkX}_{chunkZ}";
            if (_loadedChunks.TryGetValue(key, out var handle))
            {
                Addressables.UnloadSceneAsync(handle).Completed += _ =>
                {
                    _loadedChunks.Remove(key);
                    Debug.Log($"[MobileRP] Unloaded chunk {key}");
                };
            }
        }

        /// <summary>
        /// Loads the far skyline (low-detail) once.
        /// </summary>
        public void LoadSkyline(Action<GameObject> onComplete = null)
        {
            if (_skylineLoaded)
            {
                onComplete?.Invoke(null);
                return;
            }
            Addressables.InstantiateAsync(skylineKey).Completed += handle =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    _skylineHandle = handle;
                    _skylineLoaded = true;
                    Debug.Log($"[MobileRP] Skyline loaded");
                    onComplete?.Invoke(handle.Result);
                }
                else
                {
                    Debug.LogWarning($"[MobileRP] Failed to load skyline: {handle.OperationException}");
                    onComplete?.Invoke(null);
                }
            };
        }

        /// <summary>
        /// Unloads the skyline.
        /// </summary>
        public void UnloadSkyline()
        {
            if (_skylineLoaded)
            {
                Addressables.ReleaseInstance(_skylineHandle);
                _skylineLoaded = false;
                Debug.Log($"[MobileRP] Skyline unloaded");
            }
        }

        /// <summary>
        /// Unloads all chunks and skyline.
        /// </summary>
        public void UnloadAll()
        {
            foreach (var kvp in _loadedChunks)
            {
                Addressables.UnloadSceneAsync(kvp.Value);
            }
            _loadedChunks.Clear();
            UnloadSkyline();
        }

        private void OnDestroy()
        {
            UnloadAll();
        }
    }
}