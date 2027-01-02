using System;
using System.Collections;
using UnityEngine;

namespace MobileRP.Recording
{
    /// <summary>
    /// Shares recorded video clips via Android share sheet to Instagram,
    /// YouTube Shorts, WhatsApp, etc. Uses MediaStore + Intent.ACTION_SEND.
    /// Only requests permissions when the user taps Share.
    /// </summary>
    public sealed class ShareSheet : MonoBehaviour
    {
        private const string AuthoritySuffix = ".fileprovider";
        private static ShareSheet _instance;
        public static ShareSheet Instance => _instance;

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

        /// <summary>
        /// Shares a video file at the given path via Android share sheet.
        /// </summary>
        /// <param name="videoPath">Absolute path to the video file (e.g., /storage/emulated/0/DCIM/MobileRP/clip.mp4)</param>
        /// <param name="subject">Subject line for the share intent.</param>
        /// <param name="text">Body text for the share intent.</param>
        /// <param name="onComplete">Callback with success status.</param>
        public void ShareVideo(string videoPath, string subject, string text, Action<bool> onComplete = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(ShareVideoRoutine(videoPath, subject, text, onComplete));
#else
            UnityEngine.Debug.Log($"[MobileRP] ShareVideo stub: {videoPath}");
            onComplete?.Invoke(true);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private IEnumerator ShareVideoRoutine(string videoPath, string subject, string text, Action<bool> onComplete)
        {
            // Ensure we have a valid file
            if (!System.IO.File.Exists(videoPath))
            {
                UnityEngine.Debug.LogError($"[MobileRP] ShareVideo: file not found at {videoPath}");
                onComplete?.Invoke(false);
                yield break;
            }

            // Get UnityPlayer current activity
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
            using (var fileProviderAuthority = new AndroidJavaObject("java.lang.String", context.Call<string>("getPackageName") + AuthoritySuffix))
            using (var file = new AndroidJavaObject("java.io.File", videoPath))
            using (var fileProviderClass = new AndroidJavaClass("androidx.core.content.FileProvider"))
            using (var uri = fileProviderClass.CallStatic<AndroidJavaObject>("getUriForFile", context, fileProviderAuthority, file))
            using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
            {
                intent.Call<AndroidJavaObject>("setType", "video/mp4");
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.SUBJECT", subject);
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                intent.Call<AndroidJavaObject>("addFlags", 0x00000001); // FLAG_GRANT_READ_URI_PERMISSION

                // Create chooser
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share clip via"))
                {
                    try
                    {
                        activity.Call("startActivity", chooser);
                    }
                    catch (System.Exception ex)
                    {
                        UnityEngine.Debug.LogError("[MobileRP] ShareVideo: failed to start share activity: " + ex.Message);
                        onComplete?.Invoke(false);
                        yield break;
                    }
                }
            }

            // Give the OS a moment to launch the chooser
            yield return new WaitForSeconds(0.5f);
            onComplete?.Invoke(true);
        }
#endif
    }
}

