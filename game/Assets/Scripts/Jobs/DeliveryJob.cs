using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.Core;
using MobileRP.Vehicles;
using System.Collections.Generic;

namespace MobileRP.Jobs
{
    /// <summary>
    /// Delivery job roleplay loop: pick up packages and deliver to destinations.
    /// </summary>
    public sealed class DeliveryJob : MonoBehaviour
    {
        public enum State { Inactive, WaitingForPickup, Delivering, Completed, PaymentScreen }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public CarController playerCar;
        [SerializeField] public Wallet wallet;

        [Header("Job Settings")]
        [SerializeField] private float pickupRadius = 4f;
        [SerializeField] private float dropoffRadius = 4f;
        [SerializeField] private int baseDeliveryFee = 75;
        [SerializeField] private int distanceBonusPerMeter = 2;
        [SerializeField] private float minPickupDistance = 40f;
        [SerializeField] private float maxPickupDistance = 100f;
        [SerializeField] private float minDropoffDistance = 80f;
        [SerializeField] private float maxDropoffDistance = 150f;

        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject packagePanelPrefab;
        [SerializeField] private GameObject scorePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _pickupPos;
        private Vector3 _dropoffPos;
        private GameObject _pickupMarker;
        private GameObject _dropoffMarker;
        private GameObject _packagePanel;
        private GameObject _scorePanel;
        private TMP_Text _packageText;
        private TMP_Text _scoreText;
        private int _currentFee;
        private int _totalEarnings;
        private int _deliveriesCompleted;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;
        public int TotalEarnings => _totalEarnings;
        public int DeliveriesCompleted => _deliveriesCompleted;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (playerCar == null) playerCar = FindObjectOfType<CarController>();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();
        }

        /// <summary>Start a new delivery job: spawn pickup marker at a random nearby location.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;
            _totalEarnings = 0;
            _deliveriesCompleted = 0;
            StartNewDelivery();
        }

        private void StartNewDelivery()
        {
            if (playerTransform == null) return;

            // Pickup position around player
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(minPickupDistance, maxPickupDistance);
            _pickupPos = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
            _pickupPos.y = 0f;

            SpawnMarker(ref _pickupMarker, _pickupPos, Color.magenta);
            _state = State.WaitingForPickup;
            UnityEngine.Debug.Log($"[MobileRP] DeliveryJob: Delivery {_deliveriesCompleted + 1} - Pickup at {_pickupPos}");
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CancelInvoke(nameof(StartNewDelivery));
            CancelInvoke(nameof(ShowScoreScreen));
            CleanupMarkers();
            CleanupPackageUI();
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] DeliveryJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive || _state == State.PaymentScreen) return;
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
            else if (_state == State.Delivering)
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
            _state = State.Delivering;
            UnityEngine.Debug.Log($"[MobileRP] DeliveryJob: Package picked up. Dropoff at {_dropoffPos}");
        }

        private void OnDropoff()
        {
            CleanupMarkers();

            // Calculate fee: base + distance bonus
            float distance = Vector3.Distance(_pickupPos, _dropoffPos);
            _currentFee = baseDeliveryFee + Mathf.RoundToInt(distance * distanceBonusPerMeter);
            if (wallet != null) wallet.Add(_currentFee);
            _totalEarnings += _currentFee;
            _deliveriesCompleted++;

            ShowPackageUI(_currentFee);

            _state = State.Completed;
            UnityEngine.Debug.Log($"[MobileRP] DeliveryJob: Delivery {_deliveriesCompleted} completed. Fee: {_currentFee}, Total: {_totalEarnings}");

            Invoke(nameof(StartNextDelivery), 3f);
        }

        private void StartNextDelivery()
        {
            CleanupPackageUI();
            if (_deliveriesCompleted >= 5)
            {
                ShowScoreScreen();
            }
            else
            {
                StartNewDelivery();
            }
        }

        private void ShowPackageUI(int fee)
        {
            if (uiCanvas == null) return;

            if (packagePanelPrefab != null)
            {
                _packagePanel = Instantiate(packagePanelPrefab, uiCanvas.transform);
                _packageText = _packagePanel.GetComponentInChildren<TMP_Text>();
            }
            else
            {
                _packagePanel = new GameObject("PackagePanel");
                _packagePanel.transform.SetParent(uiCanvas.transform, false);
                var rt = _packagePanel.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.8f);
                rt.anchorMax = new Vector2(0.5f, 0.8f);
                rt.sizeDelta = new Vector2(300, 100);
                rt.anchoredPosition = Vector2.zero;

                var bg = _packagePanel.AddComponent<Image>();
                bg.color = new Color(0f, 0f, 0f, 0.7f);

                var textGO = new GameObject("PackageText");
                textGO.transform.SetParent(_packagePanel.transform, false);
                _packageText = textGO.AddComponent<TextMeshProUGUI>();
                _packageText.alignment = TextAlignmentOptions.Center;
                _packageText.fontSize = 36;
                _packageText.color = Color.white;
                var textRT = _packageText.rectTransform;
                textRT.anchorMin = Vector2.zero;
                textRT.anchorMax = Vector2.one;
                textRT.offsetMin = textRT.offsetMax = Vector2.zero;
            }

            if (_packageText != null)
                _packageText.text = $"Delivery Fee: ₹{fee}";
        }

        private void ShowScoreScreen()
        {
            _state = State.PaymentScreen;
            CleanupPackageUI();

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
                _scoreText.text = $"Delivery Shift Complete!\nDeliveries: {_deliveriesCompleted}\nTotal Earnings: ₹{_totalEarnings}\n\nTap to continue";
            }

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
            UnityEngine.Debug.Log("[MobileRP] DeliveryJob: Shift ended.");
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
            marker.name = "DeliveryMarker";
        }

        private void CleanupMarkers()
        {
            if (_pickupMarker != null) Destroy(_pickupMarker);
            if (_dropoffMarker != null) Destroy(_dropoffMarker);
            _pickupMarker = _dropoffMarker = null;
        }

        private void CleanupPackageUI()
        {
            if (_packagePanel != null) Destroy(_packagePanel);
            _packagePanel = null;
            _packageText = null;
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
