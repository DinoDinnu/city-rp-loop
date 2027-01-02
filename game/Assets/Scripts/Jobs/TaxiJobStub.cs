using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.Core;
using MobileRP.NPC;
using MobileRP.Vehicles;
// Verified: MobileRP.Player (Wallet) and MobileRP.Vehicles (CarController) usings correct

namespace MobileRP.Jobs
{
    /// <summary>
    /// Simple taxi job stub: pickup -> drive to dropoff -> pay fare -> repeat.
    /// Uses world-space markers and a basic UI for fare display.
    /// Reuses Wallet for money handling.
    /// </summary>
    public sealed class TaxiJobStub : MonoBehaviour
    {
        public enum State { Inactive, WaitingForPickup, DrivingToDropoff, Completed }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public CarController playerCar;
        [SerializeField] public Wallet wallet;
        [SerializeField] public NPCSpeechStub passengerSpeech;

        [Header("Job Settings")]
        [SerializeField] private float pickupRadius = 5f;
        [SerializeField] private float dropoffRadius = 5f;
        [SerializeField] private int baseFare = 50;
        [SerializeField] private int distanceBonusPerMeter = 2;

        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject farePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _pickupPos;
        private Vector3 _dropoffPos;
        private GameObject _pickupMarker;
        private GameObject _dropoffMarker;
        private GameObject _farePanel;
        private TMP_Text _fareText;
        private int _currentFare;
        private float _pickupTime;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (playerCar == null) playerCar = FindObjectOfType<CarController>();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();
        }

        /// <summary>Start a new taxi job: spawn pickup marker at a random nearby location.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;

            // Pick a random offset from player for pickup
            Vector2 offset = Random.insideUnitCircle * 50f + new Vector2(30f, 0f);
            _pickupPos = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
            _pickupPos.y = 0f;

            SpawnMarker(ref _pickupMarker, _pickupPos, Color.yellow);
            _state = State.WaitingForPickup;
            UnityEngine.Debug.Log("[MobileRP] TaxiJob: Waiting for pickup at " + _pickupPos);
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CancelInvoke(nameof(StartNextJob));
            CleanupMarkers();
            CleanupFareUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] TaxiJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive) return;

            float distToPlayer = Vector3.Distance(playerTransform.position, _state == State.WaitingForPickup ? _pickupPos : _dropoffPos);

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

            // Pick dropoff location further away
            Vector2 offset = Random.insideUnitCircle * 80f + new Vector2(60f, 0f);
            _dropoffPos = _pickupPos + new Vector3(offset.x, 0f, offset.y);
            _dropoffPos.y = 0f;

            SpawnMarker(ref _dropoffMarker, _dropoffPos, Color.green);
            _state = State.DrivingToDropoff;
            _pickupTime = Time.time;

            // Passenger says something
            passengerSpeech?.Say("Thanks! Take me to the market area.");

            UnityEngine.Debug.Log("[MobileRP] TaxiJob: Passenger picked up. Dropoff at " + _dropoffPos);
        }

        private void OnDropoff()
        {
            CleanupMarkers();

            // Calculate fare: base + distance bonus
            float distance = Vector3.Distance(_pickupPos, _dropoffPos);
            _currentFare = baseFare + Mathf.RoundToInt(distance * distanceBonusPerMeter);
            wallet.Add(_currentFare);

            ShowFareUI(_currentFare);

            // Passenger reacts
            passengerSpeech?.Say("Here we are! Keep the change.");

            _state = State.Completed;
            UnityEngine.Debug.Log("[MobileRP] TaxiJob: Completed. Fare: " + _currentFare);

            // Auto-start next job after a short delay
            Invoke(nameof(StartNextJob), 3f);
        }

        private void StartNextJob()
        {
            CleanupFareUI();
            StartJob();
        }

        private void SpawnMarker(ref GameObject marker, Vector3 pos, Color color)
        {
            if (markerPrefab == null)
            {
                // Fallback: simple cylinder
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

        private void ShowFareUI(int fare)
        {
            if (uiCanvas == null)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] TaxiJob: uiCanvas is null, cannot show fare UI");
                return;
            }

            if (farePanelPrefab != null)
            {
                _farePanel = Instantiate(farePanelPrefab, uiCanvas.transform);
                _fareText = _farePanel.GetComponentInChildren<TMP_Text>();
            }
            else
            {
                // Fallback: create simple panel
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

        private void CleanupFareUI()
        {
            if (_farePanel != null) Destroy(_farePanel);
            _farePanel = null;
            _fareText = null;
        }

        private void OnDestroy()
        {
            StopJob();
        }
    }
}
