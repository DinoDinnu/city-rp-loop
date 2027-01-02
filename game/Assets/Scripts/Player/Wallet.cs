using UnityEngine;

namespace MobileRP.Player
{
    /// <summary>
    /// Player wallet singleton. Persists balance to PlayerPrefs.
    /// </summary>
    public sealed class Wallet : MonoBehaviour
    {
        private const string PrefsKey = "MobileRP_Wallet";
        private const int StartingBalance = 500;

        private static Wallet _instance;
        public static Wallet Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<Wallet>();
                    if (_instance == null)
                    {
                        var go = new GameObject("Wallet");
                        _instance = go.AddComponent<Wallet>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        private int _money;
        public int Money => _money;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) Save();
        }

        private void OnDestroy()
        {
            Save();
        }

        /// <summary>Add money (can be negative to spend).</summary>
        public void Add(int amount)
        {
            _money = Mathf.Max(0, _money + amount);
        }

        /// <summary>Try to spend money. Returns true if successful.</summary>
        public bool TrySpend(int amount)
        {
            if (_money >= amount)
            {
                _money -= amount;
                return true;
            }
            return false;
        }

        /// <summary>Set money to exact value (clamped to >= 0).</summary>
        public void Set(int value)
        {
            _money = Mathf.Max(0, value);
        }

        /// <summary>Alias for Set.</summary>
        public void SetMoney(int value) => Set(value);

        private void Save()
        {
            PlayerPrefs.SetInt(PrefsKey, _money);
            PlayerPrefs.Save();
        }

        private void Load()
        {
            _money = PlayerPrefs.GetInt(PrefsKey, StartingBalance);
        }
    }
}