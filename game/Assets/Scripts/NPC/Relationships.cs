using System.Collections.Generic;
using UnityEngine;

namespace MobileRP.NPC
{
    /// <summary>
    /// Manages relationship values between the player and NPCs.
    /// Values range from -100 (hostile) to +100 (close friend).
    /// Changes based on player actions and decays slowly over time.
    /// </summary>
    public sealed class Relationships : MonoBehaviour
    {
        public static Relationships Instance { get; private set; }

        [Header("Relationship Settings")]
        [SerializeField] private float decayPerDay = 0.5f; // relationship points lost per in-game day
        [SerializeField] private float maxRelationship = 100f;
        [SerializeField] private float minRelationship = -100f;

        private readonly Dictionary<string, float> _relationships = new Dictionary<string, float>();
        private float _lastDecayHour = -1f;

        public event System.Action<string, float> OnRelationshipChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            // Decay relationships once per in-game day
            float currentHour = MobileRP.City.TimeManager.CurrentHour;
            int currentDay = Mathf.FloorToInt(currentHour / 24f);
            if (currentDay != _lastDecayHour && _lastDecayHour >= 0f)
            {
                DecayAll();
            }
            _lastDecayHour = currentDay;
        }

        /// <summary>Read-only view of all stored relationships for save/load and UI.</summary>
        public IReadOnlyDictionary<string, float> GetAllRelationships() => _relationships;

        /// <summary>Get relationship value for an NPC (by NPC ID). Returns 0 if unknown.</summary>
        public float Get(string npcId)
        {
            return _relationships.TryGetValue(npcId, out float val) ? val : 0f;
        }

        /// <summary>Set relationship value directly (clamped).</summary>
        public void Set(string npcId, float value)
        {
            float clamped = Mathf.Clamp(value, minRelationship, maxRelationship);
            _relationships[npcId] = clamped;
            OnRelationshipChanged?.Invoke(npcId, clamped);
        }

        /// <summary>Modify relationship by delta (positive or negative).</summary>
        public void Modify(string npcId, float delta)
        {
            float current = Get(npcId);
            Set(npcId, current + delta);
        }

        /// <summary>Apply a relationship change from a player action.
        /// actionKey maps to predefined impact values (see ActionImpact).</summary>
        public void ApplyAction(string npcId, string actionKey)
        {
            if (ActionImpact.TryGetValue(actionKey, out float impact))
            {
                Modify(npcId, impact);
                UnityEngine.Debug.Log($"[MobileRP] Relationship {npcId} changed by {impact} ({actionKey}) -> {Get(npcId)}");
            }
        }

        /// <summary>Decay all relationships toward neutral (0) by decayPerDay.</summary>
        private void DecayAll()
        {
            var keys = new List<string>(_relationships.Keys);
            foreach (string key in keys)
            {
                float current = _relationships[key];
                if (Mathf.Abs(current) < 0.01f) continue;
                float decay = Mathf.Sign(current) * -decayPerDay;
                float next = current + decay;
                // Don't cross zero
                if (Mathf.Sign(next) != Mathf.Sign(current)) next = 0f;
                _relationships[key] = next;
                OnRelationshipChanged?.Invoke(key, next);
            }
        }

        /// <summary>Predefined relationship impacts for player actions.</summary>
        private static readonly Dictionary<string, float> ActionImpact = new Dictionary<string, float>
        {
            { "greet", 2f },
            { "help", 5f },
            { "give_money", 3f },
            { "bump", -1f },
            { "push", -3f },
            { "hit", -10f },
            { "vehicle_near_miss", -2f },
            { "vehicle_hit", -15f },
            { "steal_from", -20f },
            { "complete_job_for", 8f },
            { "fail_job_for", -5f },
            { "chat_positive", 1f },
            { "chat_negative", -2f },
            { "save_life", 25f },
            { "call_police_on", -8f }
        };

        /// <summary>Get relationship tier name for UI display.</summary>
        public static string GetTierName(float value)
        {
            if (value >= 80) return "Close Friend";
            if (value >= 50) return "Friend";
            if (value >= 20) return "Acquaintance";
            if (value >= -10) return "Neutral";
            if (value >= -40) return "Dislike";
            if (value >= -70) return "Hostile";
            return "Enemy";
        }

        /// <summary>Get color for relationship tier (for UI).</summary>
        public static Color GetTierColor(float value)
        {
            if (value >= 50) return new Color(0.2f, 0.8f, 0.2f); // green
            if (value >= 20) return new Color(0.4f, 0.9f, 0.4f);
            if (value >= -10) return new Color(0.9f, 0.9f, 0.3f); // yellow
            if (value >= -40) return new Color(1f, 0.5f, 0.2f); // orange
            return new Color(0.9f, 0.2f, 0.2f); // red
        }

        /// <summary>Save all relationships to PlayerPrefs.</summary>
        public void Save()
        {
            foreach (var kvp in _relationships)
            {
                PlayerPrefs.SetFloat("MobileRP_Rel_" + kvp.Key, kvp.Value);
            }
            PlayerPrefs.Save();
        }

        /// <summary>Load all relationships from PlayerPrefs (call on startup).</summary>
        public void Load()
        {
            _relationships.Clear();
            // Note: In a real implementation, you'd iterate known NPC IDs.
            // For now, this is a placeholder - relationships are loaded per-NPC via NPCData.
        }
    }
}

