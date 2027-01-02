using System.Collections.Generic;
using UnityEngine;

namespace MobileRP.NPC
{
    /// <summary>
    /// Short-term memory for a single NPC: recent events involving the player.
    /// Memories fade over time and can be shared via gossip with nearby NPCs.
    /// </summary>
    public sealed class NPCMemory : MonoBehaviour
    {
        [Header("Memory Settings")]
        [SerializeField] private int maxMemories = 10;
        [SerializeField] private float memoryFadeHours = 24f; // hours until memory expires
        [SerializeField] private float gossipRange = 10f; // meters
        [SerializeField] private float gossipChance = 0.3f; // probability to share per update
        [SerializeField] private float gossipInterval = 60f; // seconds between gossip attempts

        private readonly List<MemoryEntry> _memories = new List<MemoryEntry>();
        private float _lastGossipTime;
        private NPCData _npcData;

        public IReadOnlyList<MemoryEntry> Memories => _memories;
        public string NpcId => _npcData != null && !string.IsNullOrEmpty(_npcData.npcId) ? _npcData.npcId : name;

        /// <summary>Returns a copy of stored memories for serialization.</summary>
        public List<MemoryEntry> GetMemoriesSnapshot() => new List<MemoryEntry>(_memories);

        /// <summary>Replaces stored memories from a save snapshot.</summary>
        public void RestoreMemories(List<MemoryEntry> entries)
        {
            _memories.Clear();
            if (entries == null) return;
            _memories.AddRange(entries);
            if (_memories.Count > maxMemories)
                _memories.RemoveRange(maxMemories, _memories.Count - maxMemories);
        }

        private void Awake()
        {
            _npcData = GetComponent<NPCData>();
        }

        private void Update()
        {
            FadeMemories();
            TryGossip();
        }

        /// <summary>Add a new memory entry (e.g., player helped, player hit, etc.).</summary>
        public void AddMemory(string eventType, float impact, Vector3 location, string detail = "")
        {
            var entry = new MemoryEntry
            {
                eventType = eventType,
                impact = impact,
                location = location,
                detail = detail,
                timestampHours = MobileRP.City.TimeManager.CurrentHour,
                sourceNpcId = _npcData != null ? _npcData.npcId : "unknown"
            };

            _memories.Insert(0, entry);
            if (_memories.Count > maxMemories)
                _memories.RemoveAt(_memories.Count - 1);

            UnityEngine.Debug.Log($"[MobileRP] NPC {_npcData?.npcId} remembers: {eventType} (impact {impact})");
        }

        /// <summary>Get the most recent memory of a specific type, or null.</summary>
        public MemoryEntry? GetLatest(string eventType)
        {
            foreach (var m in _memories)
                if (m.eventType == eventType) return m;
            return null;
        }

        /// <summary>Get average impact of recent memories (for mood calculation).</summary>
        public float GetRecentImpact(float hoursBack = 6f)
        {
            float cutoff = MobileRP.City.TimeManager.CurrentHour - hoursBack;
            float sum = 0f;
            int count = 0;
            foreach (var m in _memories)
            {
                if (m.timestampHours >= cutoff)
                {
                    sum += m.impact;
                    count++;
                }
            }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Clear all memories (e.g., on NPC reset).</summary>
        public void Clear()
        {
            _memories.Clear();
        }

        private void FadeMemories()
        {
            float now = MobileRP.City.TimeManager.CurrentHour;
            for (int i = _memories.Count - 1; i >= 0; i--)
            {
                if (now - _memories[i].timestampHours > memoryFadeHours)
                    _memories.RemoveAt(i);
            }
        }

        private void TryGossip()
        {
            if (Time.time - _lastGossipTime < gossipInterval) return;
            _lastGossipTime = Time.time;

            if (Random.value > gossipChance) return;
            if (_memories.Count == 0) return;

            // Find nearby NPCs with NPCMemory component
            var nearby = Physics.OverlapSphere(transform.position, gossipRange);
            foreach (var col in nearby)
            {
                var otherMemory = col.GetComponent<NPCMemory>();
                if (otherMemory != null && otherMemory != this)
                {
                    // Share a random recent memory
                    var memory = _memories[Random.Range(0, _memories.Count)];
                    otherMemory.ReceiveGossip(memory, _npcData?.npcId ?? "unknown");
                    break; // only gossip to one NPC per interval
                }
            }
        }

        /// <summary>Receive a gossiped memory from another NPC (reduced impact).</summary>
        public void ReceiveGossip(MemoryEntry original, string fromNpcId)
        {
            var entry = new MemoryEntry
            {
                eventType = "gossip_" + original.eventType,
                impact = original.impact * 0.5f, // gossip is half strength
                location = original.location,
                detail = $"Heard from {fromNpcId}: {original.detail}",
                timestampHours = MobileRP.City.TimeManager.CurrentHour,
                sourceNpcId = fromNpcId
            };

            _memories.Insert(0, entry);
            if (_memories.Count > maxMemories)
                _memories.RemoveAt(_memories.Count - 1);

            UnityEngine.Debug.Log($"[MobileRP] NPC {_npcData?.npcId} heard gossip: {entry.eventType}");
        }
    }
}

