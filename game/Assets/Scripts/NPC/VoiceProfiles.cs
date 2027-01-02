using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using MobileRP.Audio;

namespace MobileRP.NPC
{
    /// <summary>
    /// Voice profile defining pitch, speed, tone/style for an NPC or the player.
    /// Used to vary playback of the shared clip bank.
    /// </summary>
    [Serializable]
    public sealed class VoiceProfile
    {
        public string profileId;
        public float pitch = 1f;          // 0.5 - 1.5
        public float speed = 1f;          // 0.8 - 1.2
        public float tone = 0f;           // -1 (deep) to +1 (light)
        public VoiceStyle style = VoiceStyle.Original;
        public bool useClipBank = true;   // false = TTS fallback (accessibility)
        public bool useTTS = false;

        public VoiceProfile() { profileId = Guid.NewGuid().ToString(); }

        public static VoiceProfile Random() => new VoiceProfile
        {
            pitch = UnityEngine.Random.Range(0.85f, 1.15f),
            speed = UnityEngine.Random.Range(0.9f, 1.1f),
            tone = UnityEngine.Random.Range(-0.3f, 0.3f),
            style = (VoiceStyle)UnityEngine.Random.Range(0, Enum.GetValues(typeof(VoiceStyle)).Length)
        };
    }

    public enum VoiceStyle { Original, Deep, Light, Fast, Slow }

    /// <summary>
    /// Context keys for NPC voice lines. Matches clip naming convention.
    /// </summary>
    public static class VoiceContext
    {
        public const string Bumped = "bumped";
        public const string Pushed = "pushed";
        public const string Hit = "hit";
        public const string NearMiss = "near_miss";
        public const string Honk = "honk";
        public const string Steal = "steal";
        public const string Help = "help";
        public const string Greet = "greet";
        public const string Ignore = "ignore";
        public const string Complain = "complain";
        public const string Laugh = "laugh";
        public const string Gossip = "gossip";
    }

    /// <summary>
    /// Handles clip playback for an NPC using a VoiceProfile.
    /// Expects clips in Resources/VoiceClips/{lang}/{context}_{variant}.ogg
    /// or loaded via Addressables key "voice_{lang}_{context}_{variant}".
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VoiceProfilePlayer : MonoBehaviour
    {
        [SerializeField] private VoiceProfile _profile = new VoiceProfile();
        [SerializeField] private string _languageCode = "en"; // en, hi, te
        [SerializeField] private AudioMixerGroup _voiceMixerGroup;

        private AudioSource _source;
        private Dictionary<string, List<AudioClip>> _clipCache = new Dictionary<string, List<AudioClip>>();
        private bool _clipsLoaded;

        public VoiceProfile Profile => _profile;
        public string LanguageCode => _languageCode;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.maxDistance = 15f;
            if (_voiceMixerGroup != null) _source.outputAudioMixerGroup = _voiceMixerGroup;
            else if (MobileRP.Audio.AudioSettings.Instance != null) _source.outputAudioMixerGroup = MobileRP.Audio.AudioSettings.Instance.GetGroup("NPCVoices");
        }

        private void Start() => LoadClipsForLanguage(_languageCode);

        /// <summary>Assign a new profile (e.g., from global style dropdown).</summary>
        public void SetProfile(VoiceProfile profile)
        {
            _profile = profile;
            ApplyProfileToSource();
        }

        /// <summary>Switch language and reload clips.</summary>
        public void SetLanguage(string langCode)
        {
            _languageCode = langCode;
            _clipCache.Clear();
            _clipsLoaded = false;
            LoadClipsForLanguage(langCode);
        }

        /// <summary>Play a random clip for the given context key.</summary>
        public void PlayContext(string contextKey)
        {
            if (!_profile.useClipBank || !_clipsLoaded) return;
            if (!_clipCache.TryGetValue(contextKey, out var clips) || clips.Count == 0) return;
            if (VoiceSettings.Instance != null && !VoiceSettings.Instance.npcSpeechEnabled) return;
            if (MobileRP.Audio.AudioSettings.Instance != null && MobileRP.Audio.AudioSettings.Instance.IsNPCVoicesMuted()) return;

            var clip = clips[UnityEngine.Random.Range(0, clips.Count)];
            ApplyProfileToSource();
            _source.PlayOneShot(clip);
        }

        /// <summary>Player voice: used for player greetings/reactions with player's chosen VoiceProfile.</summary>
        public void PlayPlayerReaction(string contextKey)
        {
            var playerProfile = VoiceSettings.Instance?.playerVoice;
            if (playerProfile == null) return;
            if (!_clipCache.TryGetValue(contextKey, out var clips) || clips.Count == 0) return;
            if (VoiceSettings.Instance != null && !VoiceSettings.Instance.npcSpeechEnabled) return;
            if (MobileRP.Audio.AudioSettings.Instance != null && MobileRP.Audio.AudioSettings.Instance.IsNPCVoicesMuted()) return;

            var clip = clips[UnityEngine.Random.Range(0, clips.Count)];
            float pitch = playerProfile.pitch;
            if (playerProfile.tone < 0f) pitch *= 1f + playerProfile.tone * 0.3f;
            else pitch *= 1f + playerProfile.tone * 0.2f;
            _source.pitch = Mathf.Clamp(pitch * playerProfile.speed, 0.5f, 1.5f);
            _source.PlayOneShot(clip);
        }

        private void ApplyProfileToSource()
        {
            if (_source == null) return;
            float pitch = _profile.pitch;
            if (_profile.tone < 0f) pitch *= 1f + _profile.tone * 0.3f; // deep
            else pitch *= 1f + _profile.tone * 0.2f; // light
            _source.pitch = Mathf.Clamp(pitch * _profile.speed, 0.5f, 1.5f);
        }

        private void LoadClipsForLanguage(string lang)
        {
            // In production: load via Addressables "voice_{lang}_{context}_*"
            // For vertical slice: load from Resources/VoiceClips/{lang}/
            // Naming convention per TTSOrClips.md: npc_{lang}_{context}_{variant:00}
            string[] contexts = { VoiceContext.Bumped, VoiceContext.Pushed, VoiceContext.Hit,
                VoiceContext.NearMiss, VoiceContext.Honk, VoiceContext.Steal,
                VoiceContext.Help, VoiceContext.Greet, VoiceContext.Ignore,
                VoiceContext.Complain, VoiceContext.Laugh, VoiceContext.Gossip };

            foreach (var ctx in contexts)
            {
                var clips = new List<AudioClip>();
                for (int v = 1; v <= 3; v++)
                {
                    string path = $"VoiceClips/{lang}/npc_{lang}_{ctx}_{v:00}";
                    var clip = Resources.Load<AudioClip>(path);
                    if (clip != null) clips.Add(clip);
                }
                if (clips.Count > 0) _clipCache[ctx] = clips;
            }
            _clipsLoaded = true;
            UnityEngine.Debug.Log($"[MobileRP] Voice clips loaded for {lang}: {_clipCache.Count} contexts");
        }
    }

    /// <summary>
    /// Global voice settings applied to all NPCs. Modified by Voice Settings UI.
    /// </summary>
    [Serializable]
    public sealed class VoiceSettings
    {
        private static VoiceSettings _instance;
        public static VoiceSettings Instance
        {
            get
            {
                if (_instance == null) _instance = new VoiceSettings();
                return _instance;
            }
            set => _instance = value;
        }

        public VoiceStyle globalNpcStyle = VoiceStyle.Original;
        public bool npcSpeechEnabled = true;
        public bool subtitlesEnabled = true;
        public float subtitleSize = 1f;
        public VoiceProfile playerVoice = new VoiceProfile();
        public Dictionary<string, VoiceProfile> languageOverrides = new Dictionary<string, VoiceProfile>();

        public static VoiceSettings Default => new VoiceSettings();
    }
}

