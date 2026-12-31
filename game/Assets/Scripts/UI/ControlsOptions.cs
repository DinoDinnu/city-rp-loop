using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Core;

namespace MobileRP.UI
{
    /// <summary>
    /// Controls options panel: sensitivity, camera distance, tilt/steering style,
    /// auto-run, aim-assist-like helpers. Saves to SettingsData.
    /// </summary>
    public sealed class ControlsOptions : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Slider lookSensitivitySlider;
        [SerializeField] private TMP_Text lookSensitivityValue;
        [SerializeField] private Slider cameraDistanceSlider;
        [SerializeField] private TMP_Text cameraDistanceValue;

        private const float LookSensMin = 0.2f, LookSensMax = 3f;
        private const float CamDistMin = 2f, CamDistMax = 10f;
        [SerializeField] private TMP_Dropdown steeringStyleDropdown;
        [SerializeField] private Toggle autoRunToggle;
        [SerializeField] private Toggle aimAssistToggle;
        [SerializeField] private Toggle driveAssistToggle;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;

        private SettingsData _data;
        private bool _initialized;

        private void Awake()
        {
            _data = SettingsSave.Load();
            SetupDropdown();
            SetupSliderLimits();
            BindUI();
            LoadValues();
            _initialized = true;
        }

        private void SetupSliderLimits()
        {
            if (lookSensitivitySlider != null)
            {
                lookSensitivitySlider.minValue = LookSensMin;
                lookSensitivitySlider.maxValue = LookSensMax;
            }
            if (cameraDistanceSlider != null)
            {
                cameraDistanceSlider.minValue = CamDistMin;
                cameraDistanceSlider.maxValue = CamDistMax;
            }
        }

        private void SetupDropdown()
        {
            if (steeringStyleDropdown == null) return;
            steeringStyleDropdown.ClearOptions();
            steeringStyleDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "Touch Steering",
                "Tilt Steering",
                "Virtual Joystick"
            });
        }

        private void BindUI()
        {
            if (lookSensitivitySlider != null)
                lookSensitivitySlider.onValueChanged.AddListener(OnLookSensitivityChanged);
            if (cameraDistanceSlider != null)
                cameraDistanceSlider.onValueChanged.AddListener(OnCameraDistanceChanged);
            if (steeringStyleDropdown != null)
                steeringStyleDropdown.onValueChanged.AddListener(OnSteeringStyleChanged);
            if (autoRunToggle != null)
                autoRunToggle.onValueChanged.AddListener(OnAutoRunChanged);
            if (aimAssistToggle != null)
                aimAssistToggle.onValueChanged.AddListener(OnAimAssistChanged);
            if (driveAssistToggle != null)
                driveAssistToggle.onValueChanged.AddListener(OnDriveAssistChanged);
            if (resetButton != null)
                resetButton.onClick.AddListener(OnReset);
            if (closeButton != null)
                closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        private void LoadValues()
        {
            if (lookSensitivitySlider != null)
            {
                lookSensitivitySlider.value = _data.lookSensitivity;
                UpdateLookSensitivityLabel(_data.lookSensitivity);
            }
            if (cameraDistanceSlider != null)
            {
                cameraDistanceSlider.value = _data.cameraDistance;
                UpdateCameraDistanceLabel(_data.cameraDistance);
            }
            if (steeringStyleDropdown != null)
            {
                int clamped = Mathf.Clamp(_data.steeringStyle, 0, steeringStyleDropdown.options.Count - 1);
                steeringStyleDropdown.value = clamped;
                if (clamped != _data.steeringStyle) _data.steeringStyle = clamped;
            }
            if (autoRunToggle != null)
                autoRunToggle.isOn = _data.autoRun;
            if (aimAssistToggle != null)
                aimAssistToggle.isOn = _data.aimAssist;
            if (driveAssistToggle != null)
                driveAssistToggle.isOn = _data.driveAssist;
        }

        private void OnLookSensitivityChanged(float v)
        {
            if (!_initialized) return;
            _data.lookSensitivity = v;
            UpdateLookSensitivityLabel(v);
            SaveAndApply();
        }

        private void OnCameraDistanceChanged(float v)
        {
            if (!_initialized) return;
            _data.cameraDistance = v;
            UpdateCameraDistanceLabel(v);
            SaveAndApply();
        }

        private void OnSteeringStyleChanged(int idx)
        {
            if (!_initialized) return;
            _data.steeringStyle = idx;
            SaveAndApply();
        }

        private void OnAutoRunChanged(bool on)
        {
            if (!_initialized) return;
            _data.autoRun = on;
            SaveAndApply();
        }

        private void OnAimAssistChanged(bool on)
        {
            if (!_initialized) return;
            _data.aimAssist = on;
            SaveAndApply();
        }

        private void OnDriveAssistChanged(bool on)
        {
            if (!_initialized) return;
            _data.driveAssist = on;
            SaveAndApply();
        }

        private void OnReset()
        {
            _data.lookSensitivity = 1f;
            _data.cameraDistance = 5f;
            _data.steeringStyle = 0;
            _data.autoRun = false;
            _data.aimAssist = true;
            _data.driveAssist = true;
            LoadValues();
            SaveAndApply();
        }

        private void UpdateLookSensitivityLabel(float v)
        {
            if (lookSensitivityValue != null)
                lookSensitivityValue.text = v.ToString("F1") + "x";
        }

        private void UpdateCameraDistanceLabel(float v)
        {
            if (cameraDistanceValue != null)
                cameraDistanceValue.text = v.ToString("F1") + "m";
        }

        private void SaveAndApply()
        {
            SettingsSave.Save(_data);
            ApplyToSystems();
        }

        private void ApplyToSystems()
        {
            // Apply to TouchInput and CameraFollow if they exist
            var touchInput = FindObjectOfType<MobileRP.Player.TouchInput>();
            if (touchInput != null)
            {
                touchInput.SetLookSensitivity(_data.lookSensitivity);
                touchInput.SetAutoRun(_data.autoRun);
                touchInput.SetAimAssist(_data.aimAssist);
                touchInput.SetSteeringStyle((MobileRP.Player.TouchInput.SteeringStyle)_data.steeringStyle);
            }
            var camFollow = FindObjectOfType<MobileRP.Player.CameraFollow>();
            if (camFollow != null)
            {
                camFollow.SetDistance(_data.cameraDistance);
                camFollow.SetDriveAssist(_data.driveAssist);
            }
        }
    }
}
