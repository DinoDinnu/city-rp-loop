using UnityEngine;
using UnityEngine.Audio;
using MobileRP.Core;

namespace MobileRP.Audio
{
    /// <summary>
    /// Manages audio mixer groups and applies saved audio settings.
    /// Exposes static helpers for other systems to route audio correctly.
    /// </summary>
    public sealed class AudioSettings : MonoBehaviour
    {
        [Header("Mixer")]
        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private string _masterParam = "MasterVolume";
        [SerializeField] private string _musicParam = "MusicVolume";
        [SerializeField] private string _effectsParam = "EffectsVolume";
        [SerializeField] private string _npcVoicesParam = "NPCVoicesVolume";
        [SerializeField] private string _vehicleParam = "VehicleVolume";
        [SerializeField] private string _ambientParam = "AmbientVolume";
        [SerializeField] private string _uiParam = "UIVolume";

        private static AudioSettings _instance;
        public static AudioSettings Instance => _instance;

        private SettingsData _data;
        private bool _initialized;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            _data = SettingsSave.Load();
            ApplyAll(_data);
            _initialized = true;
        }

        /// <summary>Applies all audio settings from data.</summary>
        public void ApplyAll(SettingsData data)
        {
            if (_mixer == null) return;
            SetMixerParam(_masterParam, data.masterVolume);
            SetMixerParam(_musicParam, data.musicVolume);
            SetMixerParam(_effectsParam, data.effectsVolume);
            SetMixerParam(_npcVoicesParam, data.npcVoicesVolume);
            SetMixerParam(_vehicleParam, data.vehicleVolume);
            SetMixerParam(_ambientParam, data.ambientVolume);
            SetMixerParam(_uiParam, data.uiVolume);

            // Mute toggles
            SetMute(_masterParam, data.masterMute);
            SetMute(_musicParam, data.musicMute);
            SetMute(_effectsParam, data.effectsMute);
            SetMute(_npcVoicesParam, data.npcVoicesMute);
            SetMute(_vehicleParam, data.vehicleMute);
            SetMute(_ambientParam, data.ambientMute);
            SetMute(_uiParam, data.uiMute);

            // Mono/stereo preference is stored in SettingsData; Unity has no
            // runtime AudioListener.forceToMono property to apply it here.
        }

        /// <summary>Applies battery saver voice count setting only.</summary>
        public void ApplyBatterySaver(bool enabled)
        {
            UnityEngine.AudioConfiguration config = UnityEngine.AudioSettings.GetConfiguration();
            config.numRealVoices = enabled ? 16 : 32;
            UnityEngine.AudioSettings.Reset(config);
        }

        private void SetMixerParam(string param, float normalized01)
        {
            // Convert 0-1 to dB: -80dB to 0dB
            float db = normalized01 <= 0.0001f ? -80f : Mathf.Log10(normalized01) * 20f;
            _mixer.SetFloat(param, db);
        }

        private void SetMute(string param, bool mute)
        {
            _mixer.SetFloat(param, mute ? -80f : GetCurrentDb(param));
        }

        private float GetCurrentDb(string param)
        {
            _mixer.GetFloat(param, out float db);
            return db;
        }

        /// <summary>Call when a slider changes.</summary>
        public void OnMasterChanged(float v) { _data.masterVolume = v; SaveAndApply(); }
        public void OnMusicChanged(float v) { _data.musicVolume = v; SaveAndApply(); }
        public void OnEffectsChanged(float v) { _data.effectsVolume = v; SaveAndApply(); }
        public void OnNPCVoicesChanged(float v) { _data.npcVoicesVolume = v; SaveAndApply(); }
        public void OnVehicleChanged(float v) { _data.vehicleVolume = v; SaveAndApply(); }
        public void OnAmbientChanged(float v) { _data.ambientVolume = v; SaveAndApply(); }
        public void OnUIChanged(float v) { _data.uiVolume = v; SaveAndApply(); }

        public void OnMasterMute(bool m) { _data.masterMute = m; SaveAndApply(); }
        public void OnMusicMute(bool m) { _data.musicMute = m; SaveAndApply(); }
        public void OnEffectsMute(bool m) { _data.effectsMute = m; SaveAndApply(); }
        public void OnNPCVoicesMute(bool m) { _data.npcVoicesMute = m; SaveAndApply(); }
        public void OnVehicleMute(bool m) { _data.vehicleMute = m; SaveAndApply(); }
        public void OnAmbientMute(bool m) { _data.ambientMute = m; SaveAndApply(); }
        public void OnUIMute(bool m) { _data.uiMute = m; SaveAndApply(); }

        public void OnMonoToggle(bool mono) { _data.monoAudio = mono; SaveAndApply(); }
        public void OnBatterySaverToggle(bool on) { _data.batterySaverAudio = on; ApplyBatterySaver(on); SaveAndApply(); }

        private void SaveAndApply()
        {
            if (!_initialized) return;
            SettingsSave.Save(_data);
            ApplyAll(_data);
        }

        /// <summary>Helper for other scripts to route audio to correct mixer group.</summary>
        public AudioMixerGroup GetGroup(string exposedName)
        {
            if (_mixer == null) return null;
            var groups = _mixer.FindMatchingGroups(exposedName);
            return groups.Length > 0 ? groups[0] : null;
        }

        /// <summary>Returns true if NPC voices are muted via settings.</summary>
        public bool IsNPCVoicesMuted()
        {
            return _data != null && _data.npcVoicesMute;
        }
    }
}
