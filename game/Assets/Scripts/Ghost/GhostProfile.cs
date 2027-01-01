using System;
using UnityEngine;

namespace MobileRP.Ghost
{
    /// <summary>
    /// Compact serializable profile for ghost player export/import.
    /// Contains job, home, reputation, outfit, and identity data.
    /// Serialized to JSON string (<10 KB) for sharing via friend codes.
    /// </summary>
    [Serializable]
    public sealed class GhostProfile
    {
        public string version = "1";
        public string playerName;
        public int jobId;                 // Matches JobManager job enum/index
        public int homeDistrict;          // District index where apartment is
        public int reputation;            // -1000 to 1000
        public OutfitData outfit;
        public string exportDate;         // ISO 8601
        public string friendCode;         // Short alphanumeric code for sharing

        /// <summary>Creates a profile from current player state.</summary>
        public static GhostProfile CreateFromPlayer(string name, int job, int home, int rep, OutfitData outfitData)
        {
            var profile = new GhostProfile
            {
                playerName = name,
                jobId = job,
                homeDistrict = home,
                reputation = Mathf.Clamp(rep, -1000, 1000),
                outfit = outfitData,
                exportDate = DateTime.UtcNow.ToString("o"),
                friendCode = GenerateFriendCode()
            };
            return profile;
        }

        /// <summary>Generates a short 8-character friend code.</summary>
        private static string GenerateFriendCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no confusing chars
            var rng = new System.Random();
            char[] code = new char[8];
            for (int i = 0; i < 8; i++) code[i] = chars[rng.Next(chars.Length)];
            return new string(code);
        }

        /// <summary>Serializes to compact JSON.</summary>
        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Deserializes from JSON.</summary>
        public static GhostProfile FromJson(string json) => JsonUtility.FromJson<GhostProfile>(json);
    }

    /// <summary>Outfit data: indices for clothing slots.</summary>
    [Serializable]
    public struct OutfitData
    {
        public int headIndex;
        public int torsoIndex;
        public int legsIndex;
        public int feetIndex;
        public int accessoryIndex;
        public Color32 primaryColor;
        public Color32 secondaryColor;

        public static OutfitData Default => new OutfitData
        {
            headIndex = 0,
            torsoIndex = 0,
            legsIndex = 0,
            feetIndex = 0,
            accessoryIndex = -1,
            primaryColor = Color.white,
            secondaryColor = Color.gray
        };
    }
}
