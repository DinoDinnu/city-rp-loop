#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MobileRP.Core
{
    /// <summary>
    /// Editor-only screenshot harness: captures the current (blank) scene view
    /// to game/Screenshots so CI can verify rendering works.
    /// Usage: run the 'MobileRP/Capture Screenshot' menu item in batch mode.
    /// </summary>
    public static class ScreenshotHarness
    {
        private static string OutputDir =>
            Path.Combine(Application.dataPath, "..", "Screenshots");

        [MenuItem("MobileRP/Capture Screenshot")]
        public static void Capture()
        {
            Directory.CreateDirectory(OutputDir);
            string path = Path.Combine(OutputDir, "harness.png");

            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("HarnessCamera");
                cam = go.AddComponent<Camera>();
                Object.DontDestroyOnLoad(go);
            }

            int w = 640, h = 360;
            var rt = new RenderTexture(w, h, 16);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(tex);

            Debug.Log($"[MobileRP] Screenshot saved: {path}");
        }
    }
}
#endif
