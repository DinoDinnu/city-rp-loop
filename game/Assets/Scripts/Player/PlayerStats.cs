using UnityEngine;
using MobileRP.Core;
using MobileRP.City;

namespace MobileRP.Player
{
    /// <summary>
    /// Survival stats: hunger, energy, health. Drains over time;
    /// restored by eat/rest stubs. Values 0-100.
    /// </summary>
    public sealed class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        [Header("Drain rates per in-game hour")]
        public float hungerDrainPerHour = 8f;
        public float energyDrainPerHour = 5f;
        public float healthDrainWhenStarving = 10f;

        [Header("Current values (0-100)")]
        [SerializeField] private float _hunger = 100f;
        [SerializeField] private float _energy = 100f;
        [SerializeField] private float _health = 100f;

        public float Hunger => _hunger;
        public float Energy => _energy;
        public float Health => _health;

        public event System.Action<float> OnHungerChanged;
        public event System.Action<float> OnEnergyChanged;
        public event System.Action<float> OnHealthChanged;

        private float _lastGameHour;
        private float _timeManagerRetryCooldown = 0f;
        private const float RetryInterval = 2f; // seconds
        private bool _timeManagerAvailable = true;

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

        private void Start()
        {
            _lastGameHour = TimeManager.CurrentHour;
            Load();
        }

        private void Update()
        {
            float currentHour;
            if (_timeManagerAvailable)
            {
                try
                {
                    currentHour = TimeManager.CurrentHour;
                }
                catch
                {
                    _timeManagerAvailable = false;
                    _timeManagerRetryCooldown = RetryInterval;
                    return;
                }
            }
            else
            {
                _timeManagerRetryCooldown -= Time.deltaTime;
                if (_timeManagerRetryCooldown <= 0f)
                {
                    _timeManagerAvailable = true;
                    try
                    {
                        currentHour = TimeManager.CurrentHour;
                    }
                    catch
                    {
                        _timeManagerAvailable = false;
                        _timeManagerRetryCooldown = RetryInterval;
                        return;
                    }
                }
                else
                {
                    return; // still cooling down
                }
            }
            float deltaHours = currentHour - _lastGameHour;
            if (deltaHours < 0f) deltaHours += 24f; // handle midnight wrap (forward only)
            if (Mathf.Abs(deltaHours) > 0.001f)
            {
                ApplyDrains(deltaHours);
                _lastGameHour = currentHour;
            }
        }

        private void ApplyDrains(float deltaHours)
        {
            // Hunger drain
            float newHunger = Mathf.Clamp(_hunger - hungerDrainPerHour * deltaHours, 0f, 100f);
            if (Mathf.Abs(newHunger - _hunger) > 0.01f)
            {
                _hunger = newHunger;
                OnHungerChanged?.Invoke(_hunger);
            }

            // Energy drain (faster when hungry)
            float energyMult = _hunger < 20f ? 1.5f : 1f;
            float newEnergy = Mathf.Clamp(_energy - energyDrainPerHour * energyMult * deltaHours, 0f, 100f);
            if (Mathf.Abs(newEnergy - _energy) > 0.01f)
            {
                _energy = newEnergy;
                OnEnergyChanged?.Invoke(_energy);
            }

            // Health drain when starving or exhausted
            if (_hunger <= 0f || _energy <= 0f)
            {
                float newHealth = Mathf.Clamp(_health - healthDrainWhenStarving * deltaHours, 0f, 100f);
                if (Mathf.Abs(newHealth - _health) > 0.01f)
                {
                    _health = newHealth;
                    OnHealthChanged?.Invoke(_health);
                }
            }
            else if (_health < 100f)
            {
                // Slow natural recovery when fed and rested
                float newHealth = Mathf.Clamp(_health + 2f * deltaHours, 0f, 100f);
                if (Mathf.Abs(newHealth - _health) > 0.01f)
                {
                    _health = newHealth;
                    OnHealthChanged?.Invoke(_health);
                }
            }
        }

        /// <summary>Eat food: restores hunger, small energy boost.</summary>
        public void Eat(float hungerRestore, float energyRestore = 5f)
        {
            _hunger = Mathf.Clamp(_hunger + hungerRestore, 0f, 100f);
            _energy = Mathf.Clamp(_energy + energyRestore, 0f, 100f);
            OnHungerChanged?.Invoke(_hunger);
            OnEnergyChanged?.Invoke(_energy);
        }

        /// <summary>Rest/sleep: restores energy, small hunger cost.</summary>
        public void Rest(float energyRestore, float hungerCost = 3f)
        {
            _energy = Mathf.Clamp(_energy + energyRestore, 0f, 100f);
            _hunger = Mathf.Clamp(_hunger - hungerCost, 0f, 100f);
            OnEnergyChanged?.Invoke(_energy);
            OnHungerChanged?.Invoke(_hunger);
        }

        /// <summary>Heal: restores health (medkit, hospital).</summary>
        public void Heal(float amount)
        {
            _health = Mathf.Clamp(_health + amount, 0f, 100f);
            OnHealthChanged?.Invoke(_health);
        }

        /// <summary>Modify energy directly (for sleep/rest interactions).</summary>
        public void ModifyEnergy(float amount)
        {
            _energy = Mathf.Clamp(_energy + amount, 0f, 100f);
            OnEnergyChanged?.Invoke(_energy);
        }

        /// <summary>Modify hunger directly (for eating interactions).</summary>
        public void ModifyHunger(float amount)
        {
            _hunger = Mathf.Clamp(_hunger + amount, 0f, 100f);
            OnHungerChanged?.Invoke(_hunger);
        }

        /// <summary>Take damage.</summary>
        public void TakeDamage(float amount)
        {
            _health = Mathf.Clamp(_health - amount, 0f, 100f);
            OnHealthChanged?.Invoke(_health);
        }

        /// <summary>Set hunger directly (save loading).</summary>
        public void SetHunger(float value)
        {
            _hunger = Mathf.Clamp(value, 0f, 100f);
            OnHungerChanged?.Invoke(_hunger);
        }

        /// <summary>Set energy directly (save loading).</summary>
        public void SetEnergy(float value)
        {
            _energy = Mathf.Clamp(value, 0f, 100f);
            OnEnergyChanged?.Invoke(_energy);
        }

        /// <summary>Set health directly (save loading).</summary>
        public void SetHealth(float value)
        {
            _health = Mathf.Clamp(value, 0f, 100f);
            OnHealthChanged?.Invoke(_health);
        }

        private void Load()
        {
            _hunger = PlayerPrefs.GetFloat("MobileRP_Hunger", 100f);
            _energy = PlayerPrefs.GetFloat("MobileRP_Energy", 100f);
            _health = PlayerPrefs.GetFloat("MobileRP_Health", 100f);
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) Save();
        }

        private void OnDestroy()
        {
            Save();
        }

        private void Save()
        {
            PlayerPrefs.SetFloat("MobileRP_Hunger", _hunger);
            PlayerPrefs.SetFloat("MobileRP_Energy", _energy);
            PlayerPrefs.SetFloat("MobileRP_Health", _health);
            PlayerPrefs.Save();
        }
    }
}
