using UnityEngine;
using System.Collections.Generic;

namespace MobileRP.Crime
{
    /// <summary>
    /// Tracks player's wanted level (0-5 stars), handles crime reporting,
    /// and manages natural decay over time when not committing crimes.
    /// </summary>
    public sealed class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }

        [Header("Wanted Settings")]
        [SerializeField] private int maxStars = 5;
        [SerializeField] private float decayDelay = 10f; // seconds before decay starts
        [SerializeField] private float decayInterval = 5f; // seconds per star decay
        [SerializeField] private float crimeCooldown = 1f; // prevent spam

        public int CurrentStars { get; private set; } = 0;
        public bool IsWanted => CurrentStars > 0;
        public event System.Action<int> OnStarsChanged;
        public event System.Action OnMaxStarsReached;
        public event System.Action OnWantedCleared;

        /// <summary>Alias used by gameplay systems that refer to wanted stars as "level".</summary>
        public int CurrentLevel => CurrentStars;
        /// <summary>Alias event for systems listening to wanted-level changes.</summary>
        public event System.Action<int> OnWantedLevelChanged
        {
            add => OnStarsChanged += value;
            remove => OnStarsChanged -= value;
        }
        /// <summary>Save/load alias for wanted stars.</summary>
        public int CurrentWantedLevel
        {
            get => CurrentStars;
            set => SetStars(value);
        }
        /// <summary>Save/load alias for the decay cooldown timer.</summary>
        public float WantedCooldownTimer
        {
            get => _decayTimer;
            set => _decayTimer = value;
        }
        /// <summary>Overall public reputation (persisted by SaveLoad).</summary>
        public float Reputation { get; set; }

        private float _lastCrimeTime;
        private float _decayTimer;
        private bool _decaying;
        private readonly Dictionary<string, int> _crimeStarValues = new Dictionary<string, int>
        {
            { "assault", 1 },
            { "vehicle_theft", 2 },
            { "hit_and_run", 2 },
            { "weapon_discharge", 3 },
            { "officer_assault", 3 },
            { "property_damage", 1 },
            { "trespassing", 1 }
        };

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
            HandleDecay();
        }

        /// <summary>Report a crime by key; adds stars based on severity.</summary>
        public void ReportCrime(string crimeKey)
        {
            if (Time.unscaledTime - _lastCrimeTime < crimeCooldown) return;
            if (!_crimeStarValues.TryGetValue(crimeKey, out int stars)) return;

            _lastCrimeTime = Time.unscaledTime;
            _decaying = false;
            _decayTimer = 0f;

            int newStars = Mathf.Min(CurrentStars + stars, maxStars);
            if (newStars != CurrentStars)
            {
                CurrentStars = newStars;
                OnStarsChanged?.Invoke(CurrentStars);
                UnityEngine.Debug.Log($"[MobileRP] Wanted: {CurrentStars} stars (crime: {crimeKey})");

                if (CurrentStars >= maxStars)
                    OnMaxStarsReached?.Invoke();
            }
        }

        /// <summary>Force set stars (e.g., from save load or cheat).</summary>
        public void SetStars(int stars)
        {
            CurrentStars = Mathf.Clamp(stars, 0, maxStars);
            OnStarsChanged?.Invoke(CurrentStars);
            if (CurrentStars == 0)
                OnWantedCleared?.Invoke();
        }

        /// <summary>Clear all wanted level immediately (e.g., after jail/fine paid).</summary>
        public void ClearWanted()
        {
            if (CurrentStars > 0)
            {
                CurrentStars = 0;
                _decaying = false;
                OnStarsChanged?.Invoke(0);
                OnWantedCleared?.Invoke();
                UnityEngine.Debug.Log("[MobileRP] Wanted cleared.");
            }
        }

        private void HandleDecay()
        {
            if (CurrentStars == 0) return;

            if (!_decaying)
            {
                _decayTimer += Time.deltaTime;
                if (_decayTimer >= decayDelay)
                {
                    _decaying = true;
                    _decayTimer = 0f;
                }
            }
            else
            {
                _decayTimer += Time.deltaTime;
                if (_decayTimer >= decayInterval)
                {
                    _decayTimer = 0f;
                    CurrentStars = Mathf.Max(0, CurrentStars - 1);
                    OnStarsChanged?.Invoke(CurrentStars);
                    UnityEngine.Debug.Log($"[MobileRP] Wanted decayed to {CurrentStars} stars");

                    if (CurrentStars == 0)
                        OnWantedCleared?.Invoke();
                }
            }
        }

        /// <summary>Get star value for a crime key (for UI/debug).</summary>
        public int GetCrimeStars(string crimeKey)
        {
            return _crimeStarValues.TryGetValue(crimeKey, out int s) ? s : 0;
        }
    }
}
