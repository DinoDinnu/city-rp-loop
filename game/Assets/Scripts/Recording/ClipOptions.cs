using UnityEngine;
using UnityEngine.Android;
using System.Collections;

namespace MobileRP.Recording
{
    /// <summary>
    /// Clip recording options: quality, duration, mic/game audio, watermark.
    /// Permissions requested only when recording starts.
    /// Logs battery/size/performance cost estimates.
    /// </summary>
    public sealed class ClipOptions : MonoBehaviour
    {
        public enum QualityLevel { Low = 0, Medium = 1, High = 2 }
        public enum DurationOption { Sec15 = 15, Sec30 = 30, Sec60 = 60, Sec120 = 120 }

        [Header("Recording Options")]
        [SerializeField] private QualityLevel _quality = QualityLevel.Medium;
        [SerializeField] private DurationOption _duration = DurationOption.Sec30;
        [SerializeField] private bool _includeMicAudio = true;
        [SerializeField] private bool _includeGameAudio = true;
        [SerializeField] private bool _addWatermark = true;
        [SerializeField] private string _watermarkText = "Mobile RP";

        public QualityLevel Quality => _quality;
        public DurationOption Duration => _duration;
        public bool IncludeMicAudio => _includeMicAudio;
        public bool IncludeGameAudio => _includeGameAudio;
        public bool AddWatermark => _addWatermark;
        public string WatermarkText => _watermarkText;

        private bool _permissionRequested = false;
        private bool _permissionGranted = false;

        /// <summary>Request screen capture permission (Android 10+ MediaProjection) and mic if needed.</summary>
        public IEnumerator RequestPermissionIfNeeded(System.Action<bool> onResult)
        {
            if (_permissionGranted)
            {
                onResult?.Invoke(true);
                yield break;
            }

            bool micGranted = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Request microphone permission if mic audio is enabled
            if (_includeMicAudio && !Permission.HasUserAuthorizedPermission("android.permission.RECORD_AUDIO"))
            {
                Permission.RequestUserPermission("android.permission.RECORD_AUDIO");
                // Wait a frame for the dialog
                yield return null;
                // Poll with timeout (max 300 frames ~5 seconds)
                int timeoutFrames = 300;
                while (!Permission.HasUserAuthorizedPermission("android.permission.RECORD_AUDIO") && timeoutFrames > 0)
                {
                    yield return null;
                    timeoutFrames--;
                }
                micGranted = Permission.HasUserAuthorizedPermission("android.permission.RECORD_AUDIO");
            }
            else if (_includeMicAudio)
            {
                micGranted = true;
            }
            // MediaProjection permission is requested via system dialog when capture actually starts.
#endif
            _permissionRequested = true;
            _permissionGranted = micGranted;
            onResult?.Invoke(micGranted);
        }

        /// <summary>Log estimated battery, size, and performance cost for current settings.</summary>
        public void LogCostEstimate()
        {
            float qualityMultiplier = _quality switch
            {
                QualityLevel.Low => 0.5f,
                QualityLevel.Medium => 1f,
                QualityLevel.High => 2f,
                _ => 1f
            };
            int durationSec = (int)_duration;
            float estimatedMB = durationSec * qualityMultiplier * 0.8f; // rough MB per second
            float batteryImpact = durationSec * qualityMultiplier * 0.02f; // arbitrary units
            float perfImpact = qualityMultiplier * 1.5f; // ms per frame overhead

            UnityEngine.Debug.Log("[MobileRP] ClipOptions cost estimate: quality=" + _quality + ", duration=" + durationSec + "s, " +
                      "mic=" + _includeMicAudio + ", gameAudio=" + _includeGameAudio + ", watermark=" + _addWatermark + "\n" +
                      "  Estimated file size: ~" + estimatedMB.ToString("F1") + " MB\n" +
                      "  Battery impact (relative): " + batteryImpact.ToString("F2") + "\n" +
                      "  Perf overhead (ms/frame): ~" + perfImpact.ToString("F1"));
        }

        public void SetQuality(QualityLevel q) { _quality = q; LogCostEstimate(); }
        public void SetDuration(DurationOption d) { _duration = d; LogCostEstimate(); }
        public void SetMicAudio(bool v) { _includeMicAudio = v; LogCostEstimate(); }
        public void SetGameAudio(bool v) { _includeGameAudio = v; LogCostEstimate(); }
        public void SetWatermark(bool v) { _addWatermark = v; }
        public void SetWatermarkText(string t) { _watermarkText = t; }
    }
}
