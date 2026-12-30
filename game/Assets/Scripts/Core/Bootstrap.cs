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

            Debug.Log($"[MobileRP] Bootstrap OK. FPS cap={TargetFrameRate}, qualityLevel={QualitySettings.GetQualityLevel()}");
        }
    }
}
