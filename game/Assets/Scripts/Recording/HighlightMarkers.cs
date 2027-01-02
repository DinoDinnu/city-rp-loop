using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.NPC;
using MobileRP.Vehicles;
using MobileRP.Core;
using MobileRP.Player;
using MobileRP.Crime;
using MobileRP.Jobs;

namespace MobileRP.Recording
{
    /// <summary>
    /// Detects highlight-worthy events (chases, crashes, funny NPC reactions)
    /// and offers "Save clip?" prompt at calm moments only, never mid-action.
    /// </summary>
    public sealed class HighlightMarkers : MonoBehaviour
    {
        [Header("Detection Settings")]
        [Tooltip("Minimum speed (m/s) for a chase detection.")]
        public float chaseSpeedThreshold = 15f;
        [Tooltip("Impact force threshold for crash detection.")]
        public float crashImpactThreshold = 5000f;
        [Tooltip("Time after event before prompt can appear (seconds).")]
        public float calmDelaySeconds = 5f;
        [Tooltip("Minimum time between prompts (seconds).")]
        public float promptCooldownSeconds = 60f;

        [Header("References")]
        [SerializeField] private GameLoop _gameLoop;
        [SerializeField] private ShareSheet _shareSheet;
        [SerializeField] private Canvas _uiCanvas;
        [SerializeField] private GameObject _promptPanelPrefab;

        private readonly List<HighlightEvent> _recentEvents = new List<HighlightEvent>();
        private float _lastPromptTime = -999f;
        private bool _promptShowing = false;
        private string _lastClipPath;
        private Coroutine _calmCheckCoroutine;
        private GameObject _promptPanelInstance;
        private Button _yesButton;
        private Button _noButton;
        private TMP_Text _promptText;
        private HighlightEvent _pendingEvent;

        // Cached references for performance
        private CarController _playerCar;
        private WantedSystem _wantedSystem;
        private PlayerController _playerController;
        private JobManager _jobManager;

        private void Awake()
        {
            if (_gameLoop == null) _gameLoop = FindObjectOfType<GameLoop>();
            if (_shareSheet == null) _shareSheet = FindObjectOfType<ShareSheet>();
            if (_uiCanvas == null) _uiCanvas = FindObjectOfType<Canvas>();
            CacheReferences();
        }

        private void CacheReferences()
        {
            _playerCar = FindObjectOfType<CarController>();
            _wantedSystem = FindObjectOfType<WantedSystem>();
            _playerController = FindObjectOfType<PlayerController>();
            _jobManager = JobManager.Instance;
        }

        private void Start()
        {
            // Subscribe to event sources
            SubscribeToEvents();
            _calmCheckCoroutine = StartCoroutine(CalmMomentCheckRoutine());
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (_calmCheckCoroutine != null) StopCoroutine(_calmCheckCoroutine);
        }

        private void SubscribeToEvents()
        {
            // Vehicle crash detection via CarController
            var cars = FindObjectsOfType<CarController>();
            foreach (var car in cars)
            {
                car.OnCollisionImpact += OnVehicleImpact;
            }

            // NPC funny reaction detection
            var speeches = FindObjectsOfType<NPCSpeechStub>();
            foreach (var speech in speeches)
            {
                speech.OnFunnyReaction += OnNPCFunnyReaction;
            }

            // Chase detection: player in vehicle, wanted level > 0, high speed
            var wanted = FindObjectOfType<MobileRP.Crime.WantedSystem>();
            if (wanted != null)
            {
                wanted.OnWantedLevelChanged += OnWantedLevelChanged;
            }
        }

        private void UnsubscribeFromEvents()
        {
            var cars = FindObjectsOfType<CarController>();
            foreach (var car in cars)
            {
                car.OnCollisionImpact -= OnVehicleImpact;
            }

            var speeches = FindObjectsOfType<NPCSpeechStub>();
            foreach (var speech in speeches)
            {
                speech.OnFunnyReaction -= OnNPCFunnyReaction;
            }

            var wanted = FindObjectOfType<MobileRP.Crime.WantedSystem>();
            if (wanted != null)
            {
                wanted.OnWantedLevelChanged -= OnWantedLevelChanged;
            }
        }

        private void OnVehicleImpact(float impactForce)
        {
            if (impactForce >= crashImpactThreshold)
            {
                AddEvent(HighlightType.Crash, "Big crash detected!");
            }
        }

        private void OnNPCFunnyReaction(string line)
        {
            AddEvent(HighlightType.FunnyNPC, $"NPC: {line}");
        }

        private void OnWantedLevelChanged(int newLevel)
        {
            if (newLevel > 0)
            {
                // Chase detection will be checked in CalmMomentCheckRoutine
                AddEvent(HighlightType.Chase, "Police chase started!");
            }
        }

        private void AddEvent(HighlightType type, string description)
        {
            var evt = new HighlightEvent
            {
                type = type,
                description = description,
                timestamp = Time.unscaledTime,
                clipPath = _lastClipPath // set by recording system when clip is saved
            };
            _recentEvents.Add(evt);

            // Keep only last 20 events
            if (_recentEvents.Count > 20) _recentEvents.RemoveAt(0);

            UnityEngine.Debug.Log($"[MobileRP] Highlight event: {type} - {description}");
        }

        /// <summary>
        /// Called by recording system when a clip is saved, so we know the path.
        /// </summary>
        public void SetLastClipPath(string path)
        {
            _lastClipPath = path;
            // Update the most recent event with the clip path
            if (_recentEvents.Count > 0)
            {
                var evt = _recentEvents[_recentEvents.Count - 1];
                evt.clipPath = path;
                _recentEvents[_recentEvents.Count - 1] = evt;
            }
        }

        private IEnumerator CalmMomentCheckRoutine()
        {
            var wait = new WaitForSeconds(1f);
            while (true)
            {
                yield return wait;

                if (_promptShowing) continue;
                if (Time.unscaledTime - _lastPromptTime < promptCooldownSeconds) continue;
                if (_recentEvents.Count == 0) continue;

                // Check if we're in a calm moment
                if (IsCalmMoment())
                {
                    // Find the most recent event that has a clip path and is old enough
                    for (int i = _recentEvents.Count - 1; i >= 0; i--)
                    {
                        var evt = _recentEvents[i];
                        if (!string.IsNullOrEmpty(evt.clipPath) &&
                            Time.unscaledTime - evt.timestamp >= calmDelaySeconds)
                        {
                            ShowSavePrompt(evt);
                            break;
                        }
                    }
                }
            }
        }

        private bool IsCalmMoment()
        {
            // Not in a vehicle at high speed
            if (_playerCar != null && _playerCar.CurrentSpeed > 5f) return false;

            // Not in combat / wanted level active
            if (_wantedSystem != null && _wantedSystem.CurrentLevel > 0) return false;

            // Player not running
            if (_playerController != null && _playerController.IsRunning) return false;

            // No active job
            if (_jobManager != null && _jobManager.HasActiveJob) return false;

            return true;
        }

        private void ShowSavePrompt(HighlightEvent evt)
        {
            _promptShowing = true;
            _lastPromptTime = Time.unscaledTime;
            _pendingEvent = evt;

            if (_promptPanelPrefab != null && _uiCanvas != null)
            {
                _promptPanelInstance = Instantiate(_promptPanelPrefab, _uiCanvas.transform);
                _promptPanelInstance.SetActive(true);

                _yesButton = _promptPanelInstance.transform.Find("YesButton")?.GetComponent<Button>();
                _noButton = _promptPanelInstance.transform.Find("NoButton")?.GetComponent<Button>();
                _promptText = _promptPanelInstance.transform.Find("PromptText")?.GetComponent<TMP_Text>();

                if (_promptText != null)
                {
                    _promptText.text = $"{evt.description}\nSave clip?";
                }

                bool hasButtons = _yesButton != null && _noButton != null;
                if (hasButtons)
                {
                    _yesButton.onClick.AddListener(OnPromptYes);
                    _noButton.onClick.AddListener(OnPromptNo);
                }
                else
                {
                    // Fallback: missing buttons, auto-dismiss after delay
                    UnityEngine.Debug.LogWarning("[MobileRP] Highlight prompt missing Yes/No buttons, auto-dismissing.");
                    StartCoroutine(AutoDismissPrompt(2f));
                }
            }
            else
            {
                // Fallback: auto-share if no UI panel configured
                UnityEngine.Debug.Log($"[MobileRP] Highlight prompt (no UI panel): {evt.description} - Save clip?");
                if (!string.IsNullOrEmpty(evt.clipPath))
                {
                    _shareSheet?.ShareVideo(
                        evt.clipPath,
                        "MobileRP Clip",
                        $"{evt.description} #MobileRP",
                        success =>
                        {
                            _promptShowing = false;
                            if (success)
                            {
                                UnityEngine.Debug.Log("[MobileRP] Clip shared successfully.");
                            }
                        });
                }
                else
                {
                    _promptShowing = false;
                }
            }
        }

        private void OnPromptYes()
        {
            CleanupPromptPanel();
            if (!string.IsNullOrEmpty(_pendingEvent.clipPath))
            {
                _shareSheet?.ShareVideo(
                    _pendingEvent.clipPath,
                    "MobileRP Clip",
                    $"{_pendingEvent.description} #MobileRP",
                    success =>
                    {
                        _promptShowing = false;
                        if (success)
                        {
                            UnityEngine.Debug.Log("[MobileRP] Clip shared successfully.");
                        }
                    });
            }
            else
            {
                _promptShowing = false;
            }
        }

        private void OnPromptNo()
        {
            CleanupPromptPanel();
            _promptShowing = false;
        }

        private void CleanupPromptPanel()
        {
            if (_promptPanelInstance != null)
            {
                if (_yesButton != null) _yesButton.onClick.RemoveListener(OnPromptYes);
                if (_noButton != null) _noButton.onClick.RemoveListener(OnPromptNo);
                Destroy(_promptPanelInstance);
                _promptPanelInstance = null;
                _yesButton = null;
                _noButton = null;
                _promptText = null;
            }
            _promptShowing = false;
        }

        private IEnumerator AutoDismissPrompt(float delay)
        {
            yield return new WaitForSeconds(delay);
            CleanupPromptPanel();
        }

        private enum HighlightType
        {
            Chase,
            Crash,
            FunnyNPC
        }

        private struct HighlightEvent
        {
            public HighlightType type;
            public string description;
            public float timestamp;
            public string clipPath;
        }
    }
}

