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
    /// Mechanic job roleplay loop: repair damaged vehicles at garage or roadside.
    /// </summary>
    public sealed class MechanicJob : MonoBehaviour
    {
        public enum State { Inactive, WaitingForVehicle, Repairing, Completed, PaymentScreen }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public CarController playerCar;
        [SerializeField] public Wallet wallet;

        [Header("Job Settings")]
        [SerializeField] private float interactRadius = 3f;
        [SerializeField] private int baseRepairFee = 100;
        [SerializeField] private int distanceBonusPerMeter = 1;
        [SerializeField] private float minRepairDistance = 20f;
        [SerializeField] private float maxRepairDistance = 60f;

        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject repairPanelPrefab;
        [SerializeField] private GameObject scorePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _repairPos;
        private GameObject _repairMarker;
        private GameObject _repairPanel;
        private GameObject _scorePanel;
        private TMP_Text _repairText;
        private TMP_Text _scoreText;
        private int _currentFee;
        private int _totalEarnings;
        private int _vehiclesRepaired;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;
        public int TotalEarnings => _totalEarnings;
        public int VehiclesRepaired => _vehiclesRepaired;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (playerCar == null) playerCar = FindObjectOfType<CarController>();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();
        }

        /// <summary>Start a new mechanic job: spawn repair marker at a random nearby location.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;
            _totalEarnings = 0;
            _vehiclesRepaired = 0;
            StartNewRepair();
        }

        private void StartNewRepair()
        {
            if (playerTransform == null) return;

            // Repair position around player
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(minRepairDistance, maxRepairDistance);
            _repairPos = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
            _repairPos.y = 0f;

            SpawnMarker(ref _repairMarker, _repairPos, Color.cyan);
            _state = State.WaitingForVehicle;
            UnityEngine.Debug.Log($"[MobileRP] MechanicJob: Repair {_vehiclesRepaired + 1} - Waiting at {_repairPos}");
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CancelInvoke(nameof(StartNewRepair));
            CancelInvoke(nameof(ShowScoreScreen));
            CleanupMarkers();
            CleanupRepairUI();
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] MechanicJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive || _state == State.PaymentScreen) return;
            if (playerTransform == null) return;

            float distToPlayer = Vector3.Distance(playerTransform.position, _repairPos);

            if (_state == State.WaitingForVehicle)
            {
                if (distToPlayer <= interactRadius && playerCar != null && playerCar.IsDriven)
                {
                    OnVehicleArrived();
                }
            }
            else if (_state == State.Repairing)
            {
                if (distToPlayer > interactRadius * 2f)
                {
                    UnityEngine.Debug.Log("[MobileRP] MechanicJob: Player left repair area, job cancelled");
                    StopJob();
                }
            }
        }

        private void OnVehicleArrived()
        {
            CleanupMarkers();
            _state = State.Repairing;
            UnityEngine.Debug.Log("[MobileRP] MechanicJob: Vehicle arrived, repairing...");

            // Simulate repair time
            Invoke(nameof(CompleteRepair), 5f);
        }

        private void CompleteRepair()
        {
            // Calculate fee: base + distance bonus
            float distance = Vector3.Distance(playerTransform.position, _repairPos);
            _currentFee = baseRepairFee + Mathf.RoundToInt(distance * distanceBonusPerMeter);
            if (wallet != null) wallet.Add(_currentFee);
            _totalEarnings += _currentFee;
            _vehiclesRepaired++;

            ShowRepairUI(_currentFee);

            _state = State.Completed;
            UnityEngine.Debug.Log($"[MobileRP] MechanicJob: Repair {_vehiclesRepaired} completed. Fee: {_currentFee}, Total: {_totalEarnings}");

            Invoke(nameof(StartNextRepair), 3f);
        }

        private void StartNextRepair()
        {
            CleanupRepairUI();
            if (_vehiclesRepaired >= 5)
            {
                ShowScoreScreen();
            }
            else
            {
                StartNewRepair();
            }
        }

        private void ShowRepairUI(int fee)
        {
            if (uiCanvas == null) return;

            if (repairPanelPrefab != null)
            {
                _repairPanel = Instantiate(repairPanelPrefab, uiCanvas.transform);
                _repairText = _repairPanel.GetComponentInChildren<TMP_Text>();
            }
            else
            {
                _repairPanel = new GameObject("RepairPanel");
                _repairPanel.transform.SetParent(uiCanvas.transform, false);
                var rt = _repairPanel.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.8f);
                rt.anchorMax = new Vector2(0.5f, 0.8f);
                rt.sizeDelta = new Vector2(300, 100);
                rt.anchoredPosition = Vector2.zero;

                var bg = _repairPanel.AddComponent<Image>();
                bg.color = new Color(0f, 0f, 0f, 0.7f);

                var textGO = new GameObject("RepairText");
                textGO.transform.SetParent(_repairPanel.transform, false);
                _repairText = textGO.AddComponent<TextMeshProUGUI>();
                _repairText.alignment = TextAlignmentOptions.Center;
                _repairText.fontSize = 36;
                _repairText.color = Color.white;
                var textRT = _repairText.rectTransform;
                textRT.anchorMin = Vector2.zero;
                textRT.anchorMax = Vector2.one;
                textRT.offsetMin = textRT.offsetMax = Vector2.zero;
            }

            if (_repairText != null)
                _repairText.text = $"Repair Fee: ₹{fee}";
        }

        private void ShowScoreScreen()
        {
            _state = State.PaymentScreen;
            CleanupRepairUI();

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
                _scoreText.text = $"Mechanic Shift Complete!\nVehicles Repaired: {_vehiclesRepaired}\nTotal Earnings: ₹{_totalEarnings}\n\nTap to continue";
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
            UnityEngine.Debug.Log("[MobileRP] MechanicJob: Shift ended.");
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
            marker.name = "MechanicMarker";
        }

        private void CleanupMarkers()
        {
            if (_repairMarker != null) Destroy(_repairMarker);
            _repairMarker = null;
        }

        private void CleanupRepairUI()
        {
            if (_repairPanel != null) Destroy(_repairPanel);
            _repairPanel = null;
            _repairText = null;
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
