using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using MobileRP.Core;
using MobileRP.Audio;

namespace MobileRP.UI
{
    /// <summary>
    /// Audio settings panel: sliders, mute toggles, mono/stereo, battery saver.
    /// </summary>
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Toggle masterMute;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Toggle musicMute;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Toggle effectsMute;
        [SerializeField] private Slider npcVoicesSlider;
        [SerializeField] private Toggle npcVoicesMute;
        [SerializeField] private Slider vehicleSlider;
        [SerializeField] private Toggle vehicleMute;
        [SerializeField] private Slider ambientSlider;
        [SerializeField] private Toggle ambientMute;
        [SerializeField] private Slider uiSlider;
        [SerializeField] private Toggle uiMute;
        [SerializeField] private Toggle monoToggle;
        [SerializeField] private Toggle batterySaverToggle;
        [SerializeField] private Button closeButton;

        private MobileRP.Audio.AudioSettings _audio;
        private SettingsData _data;

        private void Awake()
        {
            panelRoot.SetActive(false);
        }

        private void Start()
        {
            _audio = MobileRP.Audio.AudioSettings.Instance;
            _data = SettingsSave.Load();
            if (_audio == null)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] AudioSettings instance not found; audio panel will not function.");
                return;
            }

            SetupSlider(masterSlider, _data.masterVolume, _audio.OnMasterChanged);
            SetupToggle(masterMute, _data.masterMute, _audio.OnMasterMute);
            SetupSlider(musicSlider, _data.musicVolume, _audio.OnMusicChanged);
            SetupToggle(musicMute, _data.musicMute, _audio.OnMusicMute);
            SetupSlider(effectsSlider, _data.effectsVolume, _audio.OnEffectsChanged);
            SetupToggle(effectsMute, _data.effectsMute, _audio.OnEffectsMute);
            SetupSlider(npcVoicesSlider, _data.npcVoicesVolume, _audio.OnNPCVoicesChanged);
            SetupToggle(npcVoicesMute, _data.npcVoicesMute, _audio.OnNPCVoicesMute);
            SetupSlider(vehicleSlider, _data.vehicleVolume, _audio.OnVehicleChanged);
            SetupToggle(vehicleMute, _data.vehicleMute, _audio.OnVehicleMute);
            SetupSlider(ambientSlider, _data.ambientVolume, _audio.OnAmbientChanged);
            SetupToggle(ambientMute, _data.ambientMute, _audio.OnAmbientMute);
            SetupSlider(uiSlider, _data.uiVolume, _audio.OnUIChanged);
            SetupToggle(uiMute, _data.uiMute, _audio.OnUIMute);

            monoToggle.isOn = _data.monoAudio;
            monoToggle.onValueChanged.AddListener(_audio.OnMonoToggle);
            batterySaverToggle.isOn = _data.batterySaverAudio;
            batterySaverToggle.onValueChanged.AddListener(_audio.OnBatterySaverToggle);

            closeButton.onClick.AddListener(Close);
        }

        private void SetupSlider(Slider slider, float value, UnityAction<float> onChange)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(onChange);
        }

        private void SetupToggle(Toggle toggle, bool value, UnityAction<bool> onChange)
        {
            toggle.isOn = value;
            toggle.onValueChanged.AddListener(onChange);
        }

        public void Open() => panelRoot.SetActive(true);
        public void Close() => panelRoot.SetActive(false);
        public bool IsOpen => panelRoot.activeSelf;
    }
}

