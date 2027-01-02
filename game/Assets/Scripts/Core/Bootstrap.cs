using UnityEngine;

namespace MobileRP.Core
{
    /// <summary>
    /// Scene bootstrap: applies mobile performance defaults on startup.
    /// Attached to a Bootstrap GameObject in the main scene.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private const int TargetFrameRate = 30;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            QualitySettings.vSyncCount = 0;

            // Low is the default preset; Medium available in settings later.
            QualitySettings.SetQualityLevel(0, true);

            // Fog hides chunk pop-in on low-end devices.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.015f;

            UnityEngine.Debug.Log($"[MobileRP] Bootstrap OK. FPS cap={TargetFrameRate}, qualityLevel={QualitySettings.GetQualityLevel()}");

#if UNITY_ANDROID && !UNITY_EDITOR
            // Log resolved Android texture compression format at runtime for verification.
            // Note: This reflects the format used during build; runtime query is not directly available.
            // The build validation in BuildValidation.cs ensures it is ASTC.
            UnityEngine.Debug.Log("[MobileRP] Android texture compression format enforced: ASTC (validated at build time).");
#endif
        }
    }
}

