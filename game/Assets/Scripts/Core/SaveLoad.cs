using UnityEngine;
using System.Collections.Generic;
using MobileRP.NPC;
using MobileRP.UI;
using MobileRP.Player;
using MobileRP.Jobs;
using MobileRP.Crime;

namespace MobileRP.Core
{
    /// <summary>
    /// Lightweight save/load for player state: position, wallet, stats, relationships,
    /// HUD presets, character identity, job progress, reputation, wanted level, current job, NPC memory.
    /// Uses PlayerPrefs with JSON serialization for minimal overhead (<1 MB). Provides autosave timer.
    /// Depends on Relationships, HUDPresets, PlayerIdentity, JobManager, WantedSystem, NPCMemory singletons.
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
        
        // Extended save keys
        private const string RelationshipsKey = "MobileRP_Relationships";
        private const string HudPresetsKey = "MobileRP_HudPresets";
        private const string ActiveHudPresetKey = "MobileRP_ActiveHudPreset";
        private const string CharacterIdentityKey = "MobileRP_CharacterIdentity";
        private const string JobProgressKey = "MobileRP_JobProgress";
        private const string ReputationKey = "MobileRP_Reputation";
        private const string WantedLevelKey = "MobileRP_WantedLevel";
        private const string CurrentJobKey = "MobileRP_CurrentJob";
        private const string NpcMemoryKey = "MobileRP_NpcMemory";
        
        private const float AutosaveIntervalSeconds = 60f; // 1 minute

        private static float _lastAutosaveTime;

        /// <summary>Call on game start to initialize autosave timer.</summary>
        public static void Initialize()
        { _lastAutosaveTime = Time.unscaledTime; }

        /// <summary>Call each frame; autosaves when interval elapses (prevents per-frame I/O on low-end devices).</summary>
        public static void UpdateAutosave()
        {
            if (Time.unscaledTime - _lastAutosaveTime >= AutosaveIntervalSeconds)
            {
                SaveAll();
                _lastAutosaveTime = Time.unscaledTime;
            }
        }

        /// <summary>Full autosave: writes all extended data from live systems.</summary>
        public static void SaveAll()
        {
            SaveRelationships();
            SaveHudPresets();
            SaveCharacterIdentity();
            SaveJobProgress();
            SaveReputation();
            SaveWantedLevel();
            SaveCurrentJob();
            SaveNpcMemory();
            PlayerPrefs.SetFloat(LastSaveKey, Time.unscaledTime);
            PlayerPrefs.Save();
            UnityEngine.Debug.Log("[MobileRP] SaveLoad: Autosave checkpoint recorded.");
        }

        /// <summary>Saves position, wallet, stats, and all extended data via explicit parameters.</summary>
        public static void SaveAll(Vector3 position, Quaternion rotation, int wallet, float hunger, float energy, float health)
        {
            SavePosition(position, rotation);
            SaveWallet(wallet);
            SaveStats(hunger, energy, health);
            SaveRelationships();
            SaveHudPresets();
            SaveCharacterIdentity();
            SaveJobProgress();
            SaveReputation();
            SaveWantedLevel();
            SaveCurrentJob();
            SaveNpcMemory();
            PlayerPrefs.SetFloat(LastSaveKey, Time.unscaledTime);
            PlayerPrefs.Save();
            UnityEngine.Debug.Log("[MobileRP] SaveLoad: Full save completed.");
        }

        /// <summary>Loads position, wallet, stats, and all extended data via out parameters. Returns true if position data exists.</summary>
        public static bool LoadAll(out Vector3 position, out Quaternion rotation, out int wallet, out float hunger, out float energy, out float health)
        {
            bool hasPos = LoadPosition(out position, out rotation);
            wallet = LoadWallet();
            LoadStats(out hunger, out energy, out health);
            LoadRelationships();
            LoadHudPresets();
            LoadCharacterIdentity();
            LoadJobProgress();
            LoadReputation();
            LoadWantedLevel();
            LoadCurrentJob();
            LoadNpcMemory();
            UnityEngine.Debug.Log("[MobileRP] SaveLoad: Full load completed.");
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
            UnityEngine.Debug.Log("[MobileRP] SaveLoad: All player data cleared.");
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

        /// <summary>Peeks at the current wallet amount without modifying it.</summary>
        public static bool PeekWallet(out int wallet)
        {
            wallet = LoadWallet();
            return true;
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

        // ===== Extended Save/Load Methods =====

        [System.Serializable]
        private class RelationshipsData
        {
            public string[] npcIds;
            public float[] values;
        }

        [System.Serializable]
        private class NpcMemoryList
        {
            public List<MemoryEntry> entries;
        }

        [System.Serializable]
        private class HudPresetsData
        {
            public string[] presetsJson;
            public int activePresetIndex;
        }

        [System.Serializable]
        private class CharacterIdentityData
        {
            public string characterName;
            public string backstory;
            public int voiceIndex;
            public int appearanceIndex;
        }

        [System.Serializable]
        private class JobProgressData
        {
            public string currentJobId;
            public int progress;
            public string[] completedJobIds;
        }

        [System.Serializable]
        private class ReputationData
        {
            public float overallReputation;
            public string[] factionKeys;
            public float[] factionValues;
        }

        [System.Serializable]
        private class WantedLevelData
        {
            public int level;
            public float cooldownTimer;
        }

        [System.Serializable]
        private class CurrentJobData
        {
            public string jobType;
            public string jobDataJson;
        }

        [System.Serializable]
        private class NpcMemoryData
        {
            public string[] npcIds;
            public string[] memoryJsons;
        }

        /// <summary>Saves relationships from Relationships system. Caps at 100 entries to limit save size.</summary>
        public static void SaveRelationships()
        {
            var relationships = Relationships.Instance;
            if (relationships == null) return;
            var data = new RelationshipsData();
            var dict = relationships.GetAllRelationships();
            if (dict == null) return;
            int count = Mathf.Min(dict.Count, 100);
            data.npcIds = new string[count];
            data.values = new float[count];
            int i = 0;
            foreach (var kvp in dict)
            {
                if (i >= count) break;
                data.npcIds[i] = kvp.Key;
                data.values[i] = kvp.Value;
                i++;
            }
            PlayerPrefs.SetString(RelationshipsKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads relationships into Relationships system.</summary>
        public static void LoadRelationships()
        {
            if (!PlayerPrefs.HasKey(RelationshipsKey)) return;
            var json = PlayerPrefs.GetString(RelationshipsKey);
            var data = JsonUtility.FromJson<RelationshipsData>(json);
            var relationships = Relationships.Instance;
            if (relationships == null) return;
            if (data.npcIds == null || data.values == null) return;
            int count = Mathf.Min(data.npcIds.Length, data.values.Length);
            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrEmpty(data.npcIds[i])) continue;
                relationships.Set(data.npcIds[i], data.values[i]);
            }
        }

        /// <summary>Saves HUD presets from HUDPresets system.</summary>
        public static void SaveHudPresets()
        {
            var hudPresets = HUDPresets.Instance;
            if (hudPresets == null) return;
            var data = new HudPresetsData
            {
                presetsJson = hudPresets.GetAllPresetsJson(),
                activePresetIndex = hudPresets.ActivePresetIndex
            };
            PlayerPrefs.SetString(HudPresetsKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads HUD presets into HUDPresets system.</summary>
        public static void LoadHudPresets()
        {
            if (!PlayerPrefs.HasKey(HudPresetsKey)) return;
            var json = PlayerPrefs.GetString(HudPresetsKey);
            var data = JsonUtility.FromJson<HudPresetsData>(json);
            var hudPresets = HUDPresets.Instance;
            if (hudPresets == null) return;
            hudPresets.LoadPresetsFromJson(data.presetsJson);
            hudPresets.SetActivePreset(data.activePresetIndex);
        }

        /// <summary>Saves character identity via PlayerIdentityManager.</summary>
        public static void SaveCharacterIdentity()
        {
            var manager = PlayerIdentityManager.Instance;
            if (manager == null) return;
            manager.Save();
        }

        /// <summary>Loads character identity via PlayerIdentityManager.</summary>
        public static void LoadCharacterIdentity()
        {
            var manager = PlayerIdentityManager.Instance;
            if (manager == null) return;
            manager.Load();
        }

        /// <summary>Saves job progress from JobManager system.</summary>
        public static void SaveJobProgress()
        {
            var jobManager = JobManager.Instance;
            if (jobManager == null) return;
            var data = new JobProgressData
            {
                currentJobId = jobManager.CurrentJobId,
                progress = jobManager.CurrentJobProgress,
                completedJobIds = jobManager.CompletedJobIds
            };
            PlayerPrefs.SetString(JobProgressKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads job progress into JobManager system.</summary>
        public static void LoadJobProgress()
        {
            if (!PlayerPrefs.HasKey(JobProgressKey)) return;
            var json = PlayerPrefs.GetString(JobProgressKey);
            var data = JsonUtility.FromJson<JobProgressData>(json);
            var jobManager = JobManager.Instance;
            if (jobManager == null) return;
            jobManager.CurrentJobId = data.currentJobId;
            jobManager.CurrentJobProgress = data.progress;
            jobManager.CompletedJobIds = data.completedJobIds;
        }

        /// <summary>Saves reputation from reputation system.</summary>
        public static void SaveReputation()
        {
            var wanted = WantedSystem.Instance;
            if (wanted == null) return;
            var data = new ReputationData
            {
                overallReputation = wanted.Reputation,
                factionKeys = new string[0],
                factionValues = new float[0]
            };
            PlayerPrefs.SetString(ReputationKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads reputation into reputation system.</summary>
        public static void LoadReputation()
        {
            if (!PlayerPrefs.HasKey(ReputationKey)) return;
            var json = PlayerPrefs.GetString(ReputationKey);
            var data = JsonUtility.FromJson<ReputationData>(json);
            var wanted = WantedSystem.Instance;
            if (wanted == null) return;
            wanted.Reputation = data.overallReputation;
        }

        /// <summary>Saves wanted level from WantedSystem.</summary>
        public static void SaveWantedLevel()
        {
            var wanted = WantedSystem.Instance;
            if (wanted == null) return;
            var data = new WantedLevelData
            {
                level = wanted.CurrentWantedLevel,
                cooldownTimer = wanted.WantedCooldownTimer
            };
            PlayerPrefs.SetString(WantedLevelKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads wanted level into WantedSystem.</summary>
        public static void LoadWantedLevel()
        {
            if (!PlayerPrefs.HasKey(WantedLevelKey)) return;
            var json = PlayerPrefs.GetString(WantedLevelKey);
            var data = JsonUtility.FromJson<WantedLevelData>(json);
            var wanted = WantedSystem.Instance;
            if (wanted == null) return;
            wanted.CurrentWantedLevel = data.level;
            wanted.WantedCooldownTimer = data.cooldownTimer;
        }

        /// <summary>Saves current job from JobManager.</summary>
        public static void SaveCurrentJob()
        {
            var jobManager = JobManager.Instance;
            if (jobManager == null) return;
            var data = new CurrentJobData
            {
                jobType = jobManager.ActiveJobType,
                jobDataJson = jobManager.GetActiveJobDataJson()
            };
            PlayerPrefs.SetString(CurrentJobKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads current job into JobManager.</summary>
        public static void LoadCurrentJob()
        {
            if (!PlayerPrefs.HasKey(CurrentJobKey)) return;
            var json = PlayerPrefs.GetString(CurrentJobKey);
            var data = JsonUtility.FromJson<CurrentJobData>(json);
            var jobManager = JobManager.Instance;
            if (jobManager == null) return;
            jobManager.SetActiveJob(data.jobType, data.jobDataJson);
        }

        /// <summary>Saves active NPC memories. Caps at 50 NPCs and truncates each memory JSON to 2 KB to limit save size.</summary>
        public static void SaveNpcMemory()
        {
            var activeMemories = UnityEngine.Object.FindObjectsOfType<NPCMemory>();
            if (activeMemories == null || activeMemories.Length == 0) return;
            int count = Mathf.Min(activeMemories.Length, 50);
            var data = new NpcMemoryData
            {
                npcIds = new string[count],
                memoryJsons = new string[count]
            };
            for (int i = 0; i < count; i++)
            {
                var npcMemory = activeMemories[i];
                if (npcMemory == null) continue;
                data.npcIds[i] = npcMemory.NpcId;
                string json = JsonUtility.ToJson(new NpcMemoryList { entries = npcMemory.GetMemoriesSnapshot() });
                if (json.Length > 2048) json = json.Substring(0, 2048);
                data.memoryJsons[i] = json;
            }
            PlayerPrefs.SetString(NpcMemoryKey, JsonUtility.ToJson(data));
        }

        /// <summary>Loads saved memories into matching active NPCMemory components.</summary>
        public static void LoadNpcMemory()
        {
            if (!PlayerPrefs.HasKey(NpcMemoryKey)) return;
            var json = PlayerPrefs.GetString(NpcMemoryKey);
            var data = JsonUtility.FromJson<NpcMemoryData>(json);
            if (data == null || data.npcIds == null || data.memoryJsons == null) return;
            int count = Mathf.Min(data.npcIds.Length, data.memoryJsons.Length);
            var activeMemories = UnityEngine.Object.FindObjectsOfType<NPCMemory>();
            if (activeMemories == null) return;
            foreach (var npcMemory in activeMemories)
            {
                if (npcMemory == null) continue;
                string npcId = npcMemory.NpcId;
                for (int i = 0; i < count; i++)
                {
                    if (data.npcIds[i] != npcId) continue;
                    try
                    {
                        var list = JsonUtility.FromJson<NpcMemoryList>(data.memoryJsons[i]);
                        npcMemory.RestoreMemories(list != null ? list.entries : null);
                    }
                    catch (System.Exception)
                    {
                        // Ignore a malformed/truncated memory blob and keep loading others.
                    }
                    break;
                }
            }
        }
    }
}
