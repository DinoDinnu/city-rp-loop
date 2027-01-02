using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.Core;
using MobileRP.NPC;
using MobileRP.Vehicles;
using System.Collections.Generic;

namespace MobileRP.Jobs
{
    /// <summary>
    /// Full taxi job roleplay loop: pick up NPC passengers, drive to destinations,
    /// earn money, show fare summary. Integrates with Wallet, NPC speech, and UI.
    /// </summary>
    public sealed class TaxiJob : MonoBehaviour
    {
        public enum State { Inactive, WaitingForPickup, DrivingToDropoff, Completed, FareScreen }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public CarController playerCar;
        [SerializeField] public Wallet wallet;
        [SerializeField] public NPCSpeechStub[] passengerCandidates;

        [Header("Job Settings")]
        [SerializeField] private float pickupRadius = 5f;
        [SerializeField] private float dropoffRadius = 5f;
        [SerializeField] private int baseFare = 50;
        [SerializeField] private int distanceBonusPerMeter = 2;
        [SerializeField] private float minPickupDistance = 30f;
        [SerializeField] private float maxPickupDistance = 80f;
        [SerializeField] private float minDropoffDistance = 60f;
        [SerializeField] private float maxDropoffDistance = 120f;

        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject farePanelPrefab;
        [SerializeField] private GameObject scorePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _pickupPos;
        private Vector3 _dropoffPos;
        private GameObject _pickupMarker;
        private GameObject _dropoffMarker;
        private GameObject _farePanel;
        private GameObject _scorePanel;
        private TMP_Text _fareText;
        private TMP_Text _scoreText;
        private int _currentFare;
        private int _totalEarnings;
        private int _tripsCompleted;
        private NPCSpeechStub _currentPassenger;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;
        public int TotalEarnings => _totalEarnings;
        public int TripsCompleted => _tripsCompleted;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (playerCar == null) playerCar = FindObjectOfType<CarController>();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();
            if (passengerCandidates == null || passengerCandidates.Length == 0)
                passengerCandidates = FindObjectsOfType<NPCSpeechStub>();
        }

        /// <summary>Start a new taxi job: spawn pickup marker at a random nearby location.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;
            _totalEarnings = 0;
            _tripsCompleted = 0;
            StartNewTrip();
        }

        private void StartNewTrip()
        {
            if (playerTransform == null) return;
            _currentPassenger = null;
            // Pick a random passenger from candidates
            if (passengerCandidates != null && passengerCandidates.Length > 0)
            {
                _currentPassenger = passengerCandidates[Random.Range(0, passengerCandidates.Length)];
            }

            // Pickup position around player
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(minPickupDistance, maxPickupDistance);
            _pickupPos = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
            _pickupPos.y = 0f;

            SpawnMarker(ref _pickupMarker, _pickupPos, Color.yellow);
            _state = State.WaitingForPickup;
            UnityEngine.Debug.Log($"[MobileRP] TaxiJob: Trip {_tripsCompleted + 1} - Waiting for pickup at {_pickupPos}");
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CancelInvoke(nameof(StartNewTrip));
            CancelInvoke(nameof(ShowScoreScreen));
            CleanupMarkers();
            CleanupFareUI();
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] TaxiJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive || _state == State.FareScreen) return;
            if (playerTransform == null) return;

            Vector3 targetPos = _state == State.WaitingForPickup ? _pickupPos : _dropoffPos;
            float distToPlayer = Vector3.Distance(playerTransform.position, targetPos);

            if (_state == State.WaitingForPickup)
            {
                if (distToPlayer <= pickupRadius && playerCar != null && playerCar.IsDriven)
                {
                    OnPickup();
                }
            }
            else if (_state == State.DrivingToDropoff)
            {
                if (distToPlayer <= dropoffRadius)
                {
                    OnDropoff();
                }
            }
        }

        private void OnPickup()
        {
            CleanupMarkers();

            // Dropoff further from pickup
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(minDropoffDistance, maxDropoffDistance);
            _dropoffPos = _pickupPos + new Vector3(offset.x, 0f, offset.y);
            _dropoffPos.y = 0f;

            SpawnMarker(ref _dropoffMarker, _dropoffPos, Color.green);
            _state = State.DrivingToDropoff;

            // Passenger reacts
            _currentPassenger?.Say("Thanks! Take me to the market area.");
            UnityEngine.Debug.Log($"[MobileRP] TaxiJob: Passenger picked up. Dropoff at {_dropoffPos}");
        }

        private void OnDropoff()
        {
            CleanupMarkers();

            // Calculate fare: base + distance bonus
            float distance = Vector3.Distance(_pickupPos, _dropoffPos);
            _currentFare = baseFare + Mathf.RoundToInt(distance * distanceBonusPerMeter);
            if (wallet != null) wallet.Add(_currentFare);
            _totalEarnings += _currentFare;
            _tripsCompleted++;

            ShowFareUI(_currentFare);

            // Passenger reacts
            _currentPassenger?.Say("Here we are! Keep the change.");
            _state = State.Completed;
            UnityEngine.Debug.Log($"[MobileRP] TaxiJob: Trip {_tripsCompleted} completed. Fare: {_currentFare}, Total: {_totalEarnings}");

            // Show fare briefly then start next trip
            Invoke(nameof(StartNextTrip), 3f);
        }

        private void StartNextTrip()
        {
            CleanupFareUI();
            if (_tripsCompleted >= 5) // After 5 trips, show score screen
            {
                ShowScoreScreen();
            }
            else
            {
                StartNewTrip();
            }
        }

        private void ShowFareUI(int fare)
        {
            if (uiCanvas == null) return;

            if (farePanelPrefab != null)
            {
                _farePanel = Instantiate(farePanelPrefab, uiCanvas.transform);
                _fareText = _farePanel.GetComponentInChildren<TMP_Text>();
            }
            else
            {
                _farePanel = new GameObject("FarePanel");
                _farePanel.transform.SetParent(uiCanvas.transform, false);
                var rt = _farePanel.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.8f);
                rt.anchorMax = new Vector2(0.5f, 0.8f);
                rt.sizeDelta = new Vector2(300, 100);
                rt.anchoredPosition = Vector2.zero;

                var bg = _farePanel.AddComponent<Image>();
                bg.color = new Color(0f, 0f, 0f, 0.7f);

                var textGO = new GameObject("FareText");
                textGO.transform.SetParent(_farePanel.transform, false);
                _fareText = textGO.AddComponent<TextMeshProUGUI>();
                _fareText.alignment = TextAlignmentOptions.Center;
                _fareText.fontSize = 36;
                _fareText.color = Color.white;
                var textRT = _fareText.rectTransform;
                textRT.anchorMin = Vector2.zero;
                textRT.anchorMax = Vector2.one;
                textRT.offsetMin = textRT.offsetMax = Vector2.zero;
            }

            if (_fareText != null)
                _fareText.text = $"Fare: ₹{fare}";
        }

        private void ShowScoreScreen()
        {
            _state = State.FareScreen;
            CleanupFareUI();

            if (uiCanvas == null) return;

            if (scorePanelPrefab != null)
            {
                _scorePanel = Instantiate(scorePanelPrefab, uiCanvas.transform);
                _scoreText = _scorePanel.GetComponentInChildren<TMP_Text>();
            }
            else
            {
                _scorePanel = new GameObject("ScorePanel");
                _scorePanel.transform.SetParent(uiCanvas.transform, false);
                var rt = _scorePanel.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;

                var bg = _scorePanel.AddComponent<Image>();
                bg.color = new Color(0f, 0f, 0f, 0.85f);

                var textGO = new GameObject("ScoreText");
                textGO.transform.SetParent(_scorePanel.transform, false);
                _scoreText = textGO.AddComponent<TextMeshProUGUI>();
                _scoreText.alignment = TextAlignmentOptions.Center;
                _scoreText.fontSize = 48;
                _scoreText.color = Color.white;
                var textRT = _scoreText.rectTransform;
                textRT.anchorMin = Vector2.zero;
                textRT.anchorMax = Vector2.one;
                textRT.offsetMin = textRT.offsetMax = Vector2.zero;
            }

            if (_scoreText != null)
            {
                _scoreText.text = $"Taxi Shift Complete!\nTrips: {_tripsCompleted}\nTotal Earnings: ₹{_totalEarnings}\n\nTap to continue";
            }

            // Wait for tap to close
            if (_scorePanel != null)
            {
                var btn = _scorePanel.AddComponent<Button>();
                btn.onClick.AddListener(OnScoreScreenClosed);
            }
        }

        private void OnScoreScreenClosed()
        {
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] TaxiJob: Shift ended.");
        }

        private void SpawnMarker(ref GameObject marker, Vector3 pos, Color color)
        {
            if (markerPrefab == null)
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.transform.localScale = new Vector3(3f, 0.2f, 3f);
                var renderer = marker.GetComponent<Renderer>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.color = color;
                renderer.material = mat;
                Destroy(marker.GetComponent<Collider>());
            }
            else
            {
                marker = Instantiate(markerPrefab);
            }
            marker.transform.position = pos + Vector3.up * 0.1f;
            marker.name = "TaxiMarker";
        }

        private void CleanupMarkers()
        {
            if (_pickupMarker != null) Destroy(_pickupMarker);
            if (_dropoffMarker != null) Destroy(_dropoffMarker);
            _pickupMarker = _dropoffMarker = null;
        }

        private void CleanupFareUI()
        {
            if (_farePanel != null) Destroy(_farePanel);
            _farePanel = null;
            _fareText = null;
        }

        private void CleanupScoreUI()
        {
            if (_scorePanel != null) Destroy(_scorePanel);
            _scorePanel = null;
            _scoreText = null;
        }

        private void OnDestroy()
        {
            StopJob();
        }
    }
}
