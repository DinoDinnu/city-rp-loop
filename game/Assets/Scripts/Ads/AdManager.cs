using UnityEngine;
using System;
using GoogleMobileAds.Api;
using MobileRP.Core;

namespace MobileRP.Ads
{
    /// <summary>
    /// Manages image-only AdMob interstitial ads.
    /// - Shows at calm moments only (menu, between jobs, after score screens)
    /// - Max one per session by default
    /// - Pauses game while ad is showing
    /// - Close button timing is controlled by Google; may not appear on first frame.
    /// AdMob app ID is configured in AndroidManifest.xml metadata (com.google.android.gms.ads.APPLICATION_ID).
    /// Interstitial ad unit ID is set via serialized field (configure in Inspector or via ScriptableObject).
    /// </summary>
    public sealed class AdManager : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("Maximum ads per session. 0 = unlimited (not recommended).")]
        public int maxAdsPerSession = 1;
        
        [Tooltip("Minimum seconds between ad attempts.")]
        public float minIntervalSeconds = 120f;

        [Header("Ad Unit IDs")]
        [Tooltip("AdMob interstitial ad unit ID (e.g., ca-app-pub-XXXXXXXXXXXXXXXX/YYYYYYYYYY).")]
        [SerializeField] private string _interstitialAdUnitId = "";

        private int _adsShownThisSession = 0;
        private float _lastAdTime = -999f;
        private bool _isAdShowing = false;
        private Action _onAdClosed;
        private bool _initialized = false;

        private static AdManager _instance;
        public static AdManager Instance => _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Initialize AdMob SDK (app ID read from AndroidManifest.xml)
            MobileAds.Initialize((InitializationStatus initStatus) =>
            {
                _initialized = true;
                Debug.Log("[MobileRP] AdMob initialized.");
            });
        }

        /// <summary>
        /// Attempts to show an ad if conditions are met.
        /// Call at calm moments: main menu, between jobs, after score screen.
        /// </summary>
        /// <param name="onClosed">Callback when ad closes (game resumes).</param>
        /// <returns>True if ad was requested, false if skipped.</returns>
        public bool TryShowAd(Action onClosed = null)
        {
            if (_isAdShowing) return false;
            if (_adsShownThisSession >= maxAdsPerSession) return false;
            if (Time.unscaledTime - _lastAdTime < minIntervalSeconds) return false;

            if (string.IsNullOrEmpty(_interstitialAdUnitId))
            {
                Debug.LogWarning("[MobileRP] Interstitial ad unit ID not set in Inspector.");
                return false;
            }

            _onAdClosed = onClosed;
            _isAdShowing = true;
            Time.timeScale = 0f; // Pause game
            AudioListener.pause = true;

            // Request and show interstitial (image-only)
            var request = new AdRequest.Builder().Build();
            InterstitialAd.Load(_interstitialAdUnitId, request, (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[MobileRP] Ad load failed: {error}");
                    OnAdClosed();
                    return;
                }

                ad.OnAdFullScreenContentClosed += () =>
                {
                    _adsShownThisSession++;
                    _lastAdTime = Time.unscaledTime;
                    OnAdClosed();
                };
                ad.OnAdFullScreenContentFailed += (err) =>
                {
                    Debug.LogWarning($"[MobileRP] Ad show failed: {err}");
                    OnAdClosed();
                };
                ad.Show();
            });

            return true;
        }

        private void OnAdClosed()
        {_isAdShowing = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            _onAdClosed?.Invoke();
            _onAdClosed = null;
        }

        /// <summary>Resets session counter (call on new game session).</summary>
        public void ResetSession()
        {
            _adsShownThisSession = 0;
            _lastAdTime = -999f;
        }

        /// <summary>Returns true if an ad is currently showing.</summary>
        public bool IsAdShowing => _isAdShowing;
    }
}
