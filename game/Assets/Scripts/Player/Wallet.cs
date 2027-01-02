using UnityEngine;
using MobileRP.Core;

namespace MobileRP.Player
{
    /// <summary>
    /// Player money wallet. Persists via SettingsSave (PlayerPrefs).
    /// Jobs and activities call Add/Remove to change balance.
    /// </summary>
    public sealed class Wallet : MonoBehaviour
    {
        public static Wallet Instance { get; private set; }

        private const string WalletKey = "MobileRP_Wallet";
        private int _money;

        public int Money => _money;
        public event System.Action<int> OnMoneyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        private void Load()
        {
            _money = PlayerPrefs.GetInt(WalletKey, 500); // starting money
        }

        private void Save()
        {
            PlayerPrefs.SetInt(WalletKey, _money);
            PlayerPrefs.Save();
        }

        /// <summary>Add money (job reward, selling, etc.).</summary>
        public void Add(int amount)
        {
            if (amount <= 0) return;
            _money += amount;
            OnMoneyChanged?.Invoke(_money);
        }

        /// <summary>Try to spend money. Returns true if successful.</summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0) return true;
            if (_money < amount) return false;
            _money -= amount;
            OnMoneyChanged?.Invoke(_money);
            return true;
        }

        /// <summary>Force set (for cheats/debug).</summary>
        public void Set(int amount)
        {
            _money = Mathf.Max(0, amount);
            OnMoneyChanged?.Invoke(_money);
        }

        /// <summary>Set balance directly (save loading).</summary>
        public void SetMoney(int amount)
        {
            Set(amount);
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) Save();
        }

        private void OnDestroy()
        {
            Save();
        }
    }
}
