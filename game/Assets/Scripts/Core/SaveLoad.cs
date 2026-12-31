using UnityEngine;

namespace MobileRP.Core
{
    /// <summary>
    /// Lightweight save/load for player state: position, wallet, stats.
    /// Uses PlayerPrefs for minimal overhead (<1 MB). Provides autosave timer.
    /// All methods are standalone - no dependencies on other systems.
    /// </summary>
    public static class SaveLoad
    {
        private const string PositionKey = "MobileRP_PlayerPosition";
        private const string RotationKey = "MobileRP_PlayerRotation";
        private const string LastSaveKey = "MobileRP_LastSaveTime";
        private const string WalletKey = "MobileRP_Wallet";
        private const string HungerKey = "MobileRP_Hunger";
        private const string EnergyKey = "MobileRP_Energy";
        private const string HealthKey = "MobileRP_Health";
        private const float AutosaveIntervalSeconds = 60f; // 1 minute

        private static float _lastAutosaveTime;

        /// <summary>Call on game start to initialize autosave timer.</summary>
        public static void Initialize()
        { _lastAutosaveTime = Time.unscaledTime; }

        /// <summary>Call each frame; autosaves when interval elapses.</summary>
        public static void UpdateAutosave()
        {
            if (Time.unscaledTime - _lastAutosaveTime >= AutosaveIntervalSeconds)
            {
                SaveAll();
                _lastAutosaveTime = Time.unscaledTime;
            }
        }

        /// <summary>Timestamp-only autosave; gameplay systems save their data explicitly.</summary>
        public static void SaveAll()
        {
            PlayerPrefs.SetFloat(LastSaveKey, Time.unscaledTime);
            PlayerPrefs.Save();
            Debug.Log("[MobileRP] SaveLoad: Autosave checkpoint recorded.");
        }

        /// <summary>Saves position, wallet, and stats via explicit parameters.</summary>
        public static void SaveAll(Vector3 position, Quaternion rotation, int wallet, float hunger, float energy, float health)
        {
            SavePosition(position, rotation);
            SaveWallet(wallet);
            SaveStats(hunger, energy, health);
            PlayerPrefs.SetFloat(LastSaveKey, Time.unscaledTime);
            PlayerPrefs.Save();
            Debug.Log("[MobileRP] SaveLoad: Full save completed.");
        }

        /// <summary>Loads position, wallet, and stats via out parameters. Returns true if position data exists.</summary>
        public static bool LoadAll(out Vector3 position, out Quaternion rotation, out int wallet, out float hunger, out float energy, out float health)
        {
            bool hasPos = LoadPosition(out position, out rotation);
            wallet = LoadWallet();
            LoadStats(out hunger, out energy, out health);
            Debug.Log("[MobileRP] SaveLoad: Full load completed.");
            return hasPos;
        }

        /// <summary>Saves player position and rotation.</summary>
        public static void SavePosition(Vector3 position, Quaternion rotation)
        {
            PlayerPrefs.SetFloat(PositionKey + "_x", position.x);
            PlayerPrefs.SetFloat(PositionKey + "_y", position.y);
            PlayerPrefs.SetFloat(PositionKey + "_z", position.z);
            PlayerPrefs.SetFloat(RotationKey + "_x", rotation.x);
            PlayerPrefs.SetFloat(RotationKey + "_y", rotation.y);
            PlayerPrefs.SetFloat(RotationKey + "_z", rotation.z);
            PlayerPrefs.SetFloat(RotationKey + "_w", rotation.w);
        }

        /// <summary>Loads position and rotation. Returns true if data exists.</summary>
        public static bool LoadPosition(out Vector3 position, out Quaternion rotation)
        {
            if (!PlayerPrefs.HasKey(PositionKey + "_x"))
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                return false;
            }
            position = new Vector3(
                PlayerPrefs.GetFloat(PositionKey + "_x"),
                PlayerPrefs.GetFloat(PositionKey + "_y"),
                PlayerPrefs.GetFloat(PositionKey + "_z"));
            rotation = new Quaternion(
                PlayerPrefs.GetFloat(RotationKey + "_x"),
                PlayerPrefs.GetFloat(RotationKey + "_y"),
                PlayerPrefs.GetFloat(RotationKey + "_z"),
                PlayerPrefs.GetFloat(RotationKey + "_w"));
            rotation = Quaternion.Normalize(rotation);
            return true;
        }

        /// <summary>Clears all saved player data (for new game).</summary>
        public static void DeleteAll()
        {
            PlayerPrefs.DeleteKey(PositionKey + "_x");
            PlayerPrefs.DeleteKey(PositionKey + "_y");
            PlayerPrefs.DeleteKey(PositionKey + "_z");
            PlayerPrefs.DeleteKey(RotationKey + "_x");
            PlayerPrefs.DeleteKey(RotationKey + "_y");
            PlayerPrefs.DeleteKey(RotationKey + "_z");
            PlayerPrefs.DeleteKey(RotationKey + "_w");
            PlayerPrefs.DeleteKey(LastSaveKey);
            PlayerPrefs.DeleteKey(WalletKey);
            PlayerPrefs.DeleteKey(HungerKey);
            PlayerPrefs.DeleteKey(EnergyKey);
            PlayerPrefs.DeleteKey(HealthKey);
            PlayerPrefs.Save();
            Debug.Log("[MobileRP] SaveLoad: All player data cleared.");
        }

        /// <summary>Returns true if a save file exists.</summary>
        public static bool HasSave() => PlayerPrefs.HasKey(PositionKey + "_x");

        /// <summary>Saves wallet amount to PlayerPrefs.</summary>
        public static void SaveWallet(int amount)
        {
            PlayerPrefs.SetInt(WalletKey, amount);
        }

        /// <summary>Loads wallet amount from PlayerPrefs.</summary>
        public static int LoadWallet()
        {
            return PlayerPrefs.GetInt(WalletKey, 500);
        }

        /// <summary>Saves stats (hunger, energy, health) to PlayerPrefs.</summary>
        public static void SaveStats(float hunger, float energy, float health)
        {
            PlayerPrefs.SetFloat(HungerKey, hunger);
            PlayerPrefs.SetFloat(EnergyKey, energy);
            PlayerPrefs.SetFloat(HealthKey, health);
        }

        /// <summary>Loads stats from PlayerPrefs.</summary>
        public static void LoadStats(out float hunger, out float energy, out float health)
        {
            hunger = PlayerPrefs.GetFloat(HungerKey, 100f);
            energy = PlayerPrefs.GetFloat(EnergyKey, 100f);
            health = PlayerPrefs.GetFloat(HealthKey, 100f);
        }
    }
}