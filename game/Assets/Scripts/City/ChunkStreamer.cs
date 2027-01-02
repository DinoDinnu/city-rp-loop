using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MobileRP.Native;

namespace MobileRP.City
{
    /// <summary>
    /// Streams chunk scenes based on player position.
    /// Loads chunks within a configurable radius, unloads those outside.
    /// Uses ChunkAddressables for async loading.
    /// </summary>
    public sealed class ChunkStreamer : MonoBehaviour
    {
        [Header("Streaming Settings")]
        [Tooltip("Player transform to center streaming around.")]
        public Transform player;
        [Tooltip("Size of one chunk in world units (should match chunk scene size).")]
        public float chunkSize = 240f; // 4 blocks of 60m
        [Tooltip("Radius in chunks to keep loaded.")]
        public int loadRadiusChunks = 1;
        [Tooltip("How often to update streaming (seconds).")]
        public float updateInterval = 2f;

        private ChunkAddressables _addressables;
        private Vector2Int _lastPlayerChunk = new Vector2Int(int.MaxValue, int.MaxValue);
        private readonly HashSet<Vector2Int> _loadedChunks = new HashSet<Vector2Int>();
        private Coroutine _streamCoroutine;

        private void Awake()
        {
            _addressables = GetComponent<ChunkAddressables>();
            if (_addressables == null)
            {
                _addressables = gameObject.AddComponent<ChunkAddressables>();
            }
        }

        private void Start()
        {
            if (player == null) player = GameObject.FindWithTag("Player")?.transform;
            _streamCoroutine = StartCoroutine(StreamRoutine());
        }

        private IEnumerator StreamRoutine()
        {
            var wait = new WaitForSeconds(updateInterval);
            while (true)
            {
                UpdateStreaming();
                yield return wait;
            }
        }

        private void UpdateStreaming()
        {
            if (player == null) return;

            Vector2Int playerChunk = WorldToChunk(player.position);
            if (playerChunk == _lastPlayerChunk) return;
            _lastPlayerChunk = playerChunk;

            // Plan load/unload lists through NativeBridge (Rust when present, identical C# fallback).
            int radius = Mathf.Clamp(loadRadiusChunks, 0, 64);
            int capacity = (2 * radius + 1) * (2 * radius + 1);
            int loadedCount = _loadedChunks.Count;
            int[] loadedXY = new int[loadedCount * 2];
            int write = 0;
            foreach (var chunk in _loadedChunks)
            {
                loadedXY[write++] = chunk.x;
                loadedXY[write++] = chunk.y;
            }
            int[] loadXY = new int[capacity * 2];
            int[] unloadXY = new int[Mathf.Max(1, loadedCount) * 2];
            int code = NativeBridge.PlanChunks(
                playerChunk.x, playerChunk.y, radius,
                loadedXY, loadedCount,
                loadXY, capacity,
                unloadXY, loadedCount,
                out int loadCount, out int unloadCount);
            if (code != 0)
            {
                loadCount = 0;
                unloadCount = 0;
                UnityEngine.Debug.LogWarning("[MobileRP] Chunk plan failed with code " + code);
            }

            for (int i = 0; i < loadCount; i++)
            {
                int cx = loadXY[i * 2];
                int cz = loadXY[i * 2 + 1];
                _addressables.LoadChunk(cx, cz, success =>
                {
                    if (success) _loadedChunks.Add(new Vector2Int(cx, cz));
                });
            }

            for (int i = 0; i < unloadCount; i++)
            {
                var chunk = new Vector2Int(unloadXY[i * 2], unloadXY[i * 2 + 1]);
                _addressables.UnloadChunk(chunk.x, chunk.y);
                _loadedChunks.Remove(chunk);
            }

            // Load skyline for far chunks (outside loadRadiusChunks + 1)
            // For simplicity, we just load one skyline prefab at far distance.
            // In a full implementation, you'd have multiple skyline pieces.
            if (!_addressables.IsSkylineLoaded)
            {
                _addressables.LoadSkyline();
            }
        }

        private Vector2Int WorldToChunk(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / chunkSize);
            int z = Mathf.FloorToInt(worldPos.z / chunkSize);
            return new Vector2Int(x, z);
        }

        private void OnDestroy()
        {
            if (_streamCoroutine != null) StopCoroutine(_streamCoroutine);
            _addressables.UnloadAll();
        }
    }
}
