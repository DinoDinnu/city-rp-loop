using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

            // Determine chunks to keep
            var keep = new HashSet<Vector2Int>();
            for (int x = -loadRadiusChunks; x <= loadRadiusChunks; x++)
            {
                for (int z = -loadRadiusChunks; z <= loadRadiusChunks; z++)
                {
                    keep.Add(new Vector2Int(playerChunk.x + x, playerChunk.y + z));
                }
            }

            // Load missing
            foreach (var chunk in keep)
            {
                if (!_loadedChunks.Contains(chunk))
                {
                    _addressables.LoadChunk(chunk.x, chunk.y, success =>
                    {
                        if (success) _loadedChunks.Add(chunk);
                    });
                }
            }

            // Unload excess
            var toRemove = new List<Vector2Int>();
            foreach (var chunk in _loadedChunks)
            {
                if (!keep.Contains(chunk))
                {
                    _addressables.UnloadChunk(chunk.x, chunk.y);
                    toRemove.Add(chunk);
                }
            }
            foreach (var chunk in toRemove) _loadedChunks.Remove(chunk);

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