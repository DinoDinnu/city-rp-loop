using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using MobileRP.City;
using MobileRP.Core;

namespace MobileRP.Editor
{
    /// <summary>
    /// Editor utility to capture day and night screenshots for visual verification.
    /// Saves to game/Screenshots/day.png and game/Screenshots/night.png
    /// </summary>
    public static class CaptureDayNightScreenshots
    {
        private const string ScreenshotsDir = "Screenshots";
        private const string DayPath = "Screenshots/day.png";
        private const string NightPath = "Screenshots/night.png";

        private enum CaptureState { Idle, OpenScene, WaitScene, CaptureDay, WaitDay, CaptureNight, WaitNight, Done }
        private static CaptureState _state = CaptureState.Idle;
        private static DayNight _dayNight;
        private static int _frameWait = 0;
        private const int FramesToWait = 5;

        [MenuItem("MobileRP/Tools/Capture Day & Night Screenshots")]
        public static void Capture()
        {
            // Ensure Screenshots directory exists
            string fullDir = Path.Combine(Application.dataPath, "..", ScreenshotsDir);
            if (!Directory.Exists(fullDir))
                Directory.CreateDirectory(fullDir);

            // Open the main scene if not already open
            string scenePath = "Assets/Scenes/Main.unity";
            if (SceneManager.GetActiveScene().path != scenePath)
            {
                EditorSceneManager.OpenScene(scenePath);
            }

            // Ensure Game view is focused for screenshot
            var gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            var gameView = EditorWindow.GetWindow(gameViewType);
            if (gameView != null)
                gameView.Focus();

            _state = CaptureState.OpenScene;
            _frameWait = 0;
            EditorApplication.update += UpdateCapture;
        }

        private static void UpdateCapture()
        {
            switch (_state)
            {
                case CaptureState.OpenScene:
                    _state = CaptureState.WaitScene;
                    _frameWait = 0;
                    break;

                case CaptureState.WaitScene:
                    _frameWait++;
                    if (_frameWait >= 2)
                    {
                        // Find DayNight component after scene is fully loaded
                        _dayNight = Object.FindObjectOfType<DayNight>();
                        if (_dayNight == null)
                        {
                            UnityEngine.Debug.LogError("[MobileRP] DayNight component not found in scene.");
                            _state = CaptureState.Done;
                            break;
                        }
                        _state = CaptureState.CaptureDay;
                        _frameWait = 0;
                    }
                    break;

                case CaptureState.CaptureDay:
                    _dayNight.SetHour(12f);
                    _state = CaptureState.WaitDay;
                    _frameWait = 0;
                    break;

                case CaptureState.WaitDay:
                    _frameWait++;
                    if (_frameWait >= FramesToWait)
                    {
                        CaptureScreenshot(DayPath);
                        UnityEngine.Debug.Log("[MobileRP] Captured day screenshot.");
                        _state = CaptureState.CaptureNight;
                        _frameWait = 0;
                    }
                    break;

                case CaptureState.CaptureNight:
                    _dayNight.SetHour(0f);
                    _state = CaptureState.WaitNight;
                    _frameWait = 0;
                    break;

                case CaptureState.WaitNight:
                    _frameWait++;
                    if (_frameWait >= FramesToWait)
                    {
                        CaptureScreenshot(NightPath);
                        UnityEngine.Debug.Log("[MobileRP] Captured night screenshot.");
                        _state = CaptureState.Done;
                    }
                    break;

                case CaptureState.Done:
                    EditorApplication.update -= UpdateCapture;
                    AssetDatabase.Refresh();
                    UnityEngine.Debug.Log("[MobileRP] Day/night screenshots saved to game/Screenshots/");
                    break;
            }
        }

        private static void CaptureScreenshot(string relativePath)
        {
            // ScreenCapture.CaptureScreenshot expects a path relative to the project folder
            ScreenCapture.CaptureScreenshot(relativePath);
        }
    }
}
