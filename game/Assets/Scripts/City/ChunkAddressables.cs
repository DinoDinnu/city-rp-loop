using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace MobileRP.City
{
    /// <summary>
    /// Handles Addressables loading/unloading of chunk scenes with object pooling.
    /// Each chunk is an additive scene addressed by a key like "Chunk_x_z".
    /// Pooled chunks are deactivated (not unloaded) for fast reuse.
    /// </summary>
    public sealed class ChunkAddressables : MonoBehaviour
    {
        [Tooltip("Prefix for chunk addressable keys. Full key = prefix + '_' + x + '_' + z.")]
        public string chunkKeyPrefix = "Chunk";
        
        [Tooltip("Addressable key for the far low-detail skyline prefab.")]
        public string skylineKey = "Skyline";

        private readonly Dictionary<string, AsyncOperationHandle<SceneInstance>> _loadedChunks
            = new Dictionary<string, AsyncOperationHandle<SceneInstance>>();
        private readonly Dictionary<string, AsyncOperationHandle<SceneInstance>> _pooledChunks
            = new Dictionary<string, AsyncOperationHandle<SceneInstance>>();
        private readonly Queue<string> _poolOrder = new Queue<string>();
        [Tooltip("Maximum number of chunks to keep in the pool. Older chunks are released when exceeded.")]
        public int maxPooledChunks = 12;
        private AsyncOperationHandle<GameObject> _skylineHandle;
        private bool _skylineLoaded = false;

        /// <summary>
        /// Returns true if the far skyline has been loaded.
        /// </summary>
        public bool IsSkylineLoaded => _skylineLoaded;

        /// <summary>
        /// Loads a chunk additively by its grid coordinates.
        /// Reuses pooled chunk if available, otherwise loads from Addressables.
        /// </summary>
        public void LoadChunk(int chunkX, int chunkZ, Action<bool> onComplete = null)
        {
            string key = $"{chunkKeyPrefix}_{chunkX}_{chunkZ}";
            if (_loadedChunks.ContainsKey(key))
            {
                onComplete?.Invoke(true);
                return;
            }

            // Try to get from pool first
            if (_pooledChunks.TryGetValue(key, out var pooledHandle))
            {
                _pooledChunks.Remove(key);
                _loadedChunks[key] = pooledHandle;
                ActivateChunkRoots(pooledHandle.Result, true);
                UnityEngine.Debug.Log($"[MobileRP] Reused pooled chunk {key}");
                onComplete?.Invoke(true);
                return;
            }

            Addressables.LoadSceneAsync(key, LoadSceneMode.Additive)
                .Completed += handle =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded)
                    {
                        _loadedChunks[key] = handle;
                        UnityEngine.Debug.Log($"[MobileRP] Loaded chunk {key}");
                        onComplete?.Invoke(true);
                    }
                    else
                    {
                        UnityEngine.Debug.LogWarning($"[MobileRP] Failed to load chunk {key}: {handle.OperationException}");
                        onComplete?.Invoke(false);
                    }
                };
        }

        /// <summary>
        /// Activates or deactivates all root GameObjects in a SceneInstance.
        /// </summary>
        private void ActivateChunkRoots(SceneInstance sceneInstance, bool activate)
        {
            if (!sceneInstance.Scene.isLoaded) return;
            var roots = sceneInstance.Scene.GetRootGameObjects();
            foreach (var go in roots)
            {
                go.SetActive(activate);
            }
        }

        /// <summary>
        /// Unloads a chunk by its grid coordinates.
        /// Moves to pool (deactivates roots) instead of destroying for reuse.
        /// Evicts oldest pooled chunk if pool exceeds maxPooledChunks.
        /// </summary>
        public void UnloadChunk(int chunkX, int chunkZ)
        {
            string key = $"{chunkKeyPrefix}_{chunkX}_{chunkZ}";
            if (_loadedChunks.TryGetValue(key, out var handle))
            {
                _loadedChunks.Remove(key);
                ActivateChunkRoots(handle.Result, false);
                _pooledChunks[key] = handle;
                _poolOrder.Enqueue(key);
                UnityEngine.Debug.Log($"[MobileRP] Pooled chunk {key} (pool size: {_pooledChunks.Count})");

                // Evict oldest if pool exceeds limit
                while (_pooledChunks.Count > maxPooledChunks && _poolOrder.Count > 0)
                {
                    string oldestKey = _poolOrder.Dequeue();
                    if (_pooledChunks.TryGetValue(oldestKey, out var oldestHandle))
                    {
                        _pooledChunks.Remove(oldestKey);
                        StartCoroutine(UnloadAndReleaseHandle(oldestHandle, oldestKey));
                    }
                }
            }
        }

        private IEnumerator UnloadAndReleaseHandle(AsyncOperationHandle<SceneInstance> handle, string key)
        {
            var unloadOp = Addressables.UnloadSceneAsync(handle);
            yield return unloadOp;
            Addressables.Release(unloadOp);
            Addressables.Release(handle);
            UnityEngine.Debug.Log($"[MobileRP] Evicted and released pooled chunk {key}");
        }

        /// <summary>
        /// Fully releases a pooled chunk from memory (for memory pressure cleanup).
        /// </summary>
        public void ReleasePooledChunk(int chunkX, int chunkZ)
        {
            string key = $"{chunkKeyPrefix}_{chunkX}_{chunkZ}";
            if (_pooledChunks.TryGetValue(key, out var handle))
            {
                _pooledChunks.Remove(key);
                Addressables.UnloadSceneAsync(handle);
                UnityEngine.Debug.Log($"[MobileRP] Released pooled chunk {key}");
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
                    UnityEngine.Debug.Log($"[MobileRP] Skyline loaded");
                    onComplete?.Invoke(handle.Result);
                }
                else
                {
                    UnityEngine.Debug.LogWarning($"[MobileRP] Failed to load skyline: {handle.OperationException}");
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
                UnityEngine.Debug.Log($"[MobileRP] Skyline unloaded");
            }
        }

        /// <summary>
        /// Unloads all chunks and skyline, including pooled chunks.
        /// </summary>
        public void UnloadAll()
        {
            foreach (var kvp in _loadedChunks)
            {
                Addressables.UnloadSceneAsync(kvp.Value);
            }
            _loadedChunks.Clear();
            foreach (var kvp in _pooledChunks)
            {
                Addressables.UnloadSceneAsync(kvp.Value);
            }
            _pooledChunks.Clear();
            UnloadSkyline();
        }

        private void OnDestroy()
        {
            UnloadAll();
        }
    }
}
