using UnityEngine;

namespace MobileRP.Player
{
    /// <summary>
    /// Persistent player identity: name, appearance, backstory, voice.
    /// Saved via SaveLoad foundation.
    /// </summary>
    [System.Serializable]
    public sealed class PlayerIdentity
    {
        public string playerName = "Player";
        public int bodyTypeIndex = 0;          // 0=average, 1=slender, 2=broad
        public int skinColorIndex = 0;         // index into skin palette
        public int outfitColorIndex = 0;       // index into outfit palette
        public int backstoryIndex = 0;         // index into backstory list
        public float voicePitch = 1f;          // 0.5 - 2.0
        public int voiceTypeIndex = 0;         // 0=neutral, 1=deep, 2=light, 3=fast, 4=slow

        public static PlayerIdentity Default => new PlayerIdentity();

        /// <summary>Backstory options shown in creator.</summary>
        public static readonly string[] Backstories = new[]
        {
            "New in town, looking for work.",
            "Former taxi driver, knows every street.",
            "Ex-mechanic, handy with engines.",
            "Street food vendor, loves chai.",
            "Cricket fan, plays every evening.",
            "Student, delivering packages part-time."
        };

        /// <summary>Skin color palette (original, diverse Indian tones).</summary>
        public static readonly Color[] SkinPalette = new[]
        {
            new Color(0.95f, 0.78f, 0.62f), // light
            new Color(0.85f, 0.65f, 0.48f), // medium-light
            new Color(0.72f, 0.52f, 0.38f), // medium
            new Color(0.58f, 0.40f, 0.30f), // medium-dark
            new Color(0.42f, 0.28f, 0.22f), // dark
            new Color(0.30f, 0.18f, 0.14f)  // deep dark
        };

        /// <summary>Outfit color palette (vibrant, Indian-style).</summary>
        public static readonly Color[] OutfitPalette = new[]
        {
            new Color(0.9f, 0.3f, 0.3f),   // red
            new Color(0.2f, 0.6f, 0.9f),   // blue
            new Color(0.3f, 0.8f, 0.4f),   // green
            new Color(0.95f, 0.75f, 0.2f), // yellow
            new Color(0.8f, 0.4f, 0.9f),   // purple
            new Color(0.9f, 0.5f, 0.2f),   // orange
            new Color(0.6f, 0.6f, 0.6f),   // gray
            new Color(0.2f, 0.2f, 0.2f)    // black
        };

        /// <summary>Apply identity to a player GameObject (renderer colors, name tag).</summary>
        public void ApplyTo(GameObject player)
        {
            if (player == null) return;
            var renderers = player.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                if (r.sharedMaterial == null) continue;
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                // Assume shader has _SkinColor and _OutfitColor properties
                if (r.sharedMaterial.HasProperty("_SkinColor"))
                    mpb.SetColor("_SkinColor", SkinPalette[Mathf.Clamp(skinColorIndex, 0, SkinPalette.Length - 1)]);
                if (r.sharedMaterial.HasProperty("_OutfitColor"))
                    mpb.SetColor("_OutfitColor", OutfitPalette[Mathf.Clamp(outfitColorIndex, 0, OutfitPalette.Length - 1)]);
                r.SetPropertyBlock(mpb);
            }
            // Set name on a NameTag component if present
            var nameTag = player.GetComponentInChildren<NameTag>();
            if (nameTag != null) nameTag.SetName(playerName);
        }
    }

    /// <summary>Simple name tag component for displaying player name above head.</summary>
    public sealed class NameTag : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshPro _text;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 2.5f, 0f);
        private Camera _mainCam;

        private void Awake()
        {
            _mainCam = Camera.main;
            if (_text == null) _text = GetComponentInChildren<TMPro.TextMeshPro>();
        }

        private void LateUpdate()
        {
            if (_mainCam != null) transform.rotation = _mainCam.transform.rotation;
        }

        public void SetName(string name)
        {
            if (_text != null) _text.text = name;
        }
    }

    /// <summary>Singleton holder for current player identity with save/load.</summary>
    public sealed class PlayerIdentityManager : MonoBehaviour
    {
        public static PlayerIdentityManager Instance { get; private set; }
        public PlayerIdentity Identity { get; private set; } = PlayerIdentity.Default;

        private const string IdentityKey = "MobileRP_PlayerIdentity";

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

        /// <summary>Set identity (called by CharacterCreator) and save.</summary>
        public void SetIdentity(PlayerIdentity identity)
        {
            Identity = identity;
            Save();
        }

        /// <summary>Save identity to PlayerPrefs as JSON.</summary>
        public void Save()
        {
            PlayerPrefs.SetString(IdentityKey, JsonUtility.ToJson(Identity));
            PlayerPrefs.Save();
        }

        /// <summary>Load identity from PlayerPrefs.</summary>
        public void Load()
        {
            if (PlayerPrefs.HasKey(IdentityKey))
            {
                try
                {
                    Identity = JsonUtility.FromJson<PlayerIdentity>(PlayerPrefs.GetString(IdentityKey));
                }
                catch
                {
                    Identity = PlayerIdentity.Default;
                }
            }
        }

        /// <summary>Clear identity (new game).</summary>
        public void Clear()
        {
            Identity = PlayerIdentity.Default;
            PlayerPrefs.DeleteKey(IdentityKey);
            PlayerPrefs.Save();
        }
    }
}