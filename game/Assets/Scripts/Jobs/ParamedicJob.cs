using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.Core;
using MobileRP.Vehicles;
using MobileRP.NPC;
using System.Collections.Generic;

namespace MobileRP.Jobs
{
    /// <summary>
    /// Paramedic job roleplay loop: respond to injured NPCs, transport to hospital.
    /// </summary>
    public sealed class ParamedicJob : MonoBehaviour
    {
        public enum State { Inactive, WaitingForCall, TransportingToHospital, PaymentScreen }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public CarController playerCar;
        [SerializeField] public Wallet wallet;

        [Header("Job Settings")]
        [SerializeField] private float interactRadius = 8f;
        [SerializeField] private int baseRescueFee = 120;
        [SerializeField] private int distanceBonusPerMeter = 1;
        [SerializeField] private float minCallDistance = 30f;
        [SerializeField] private float maxCallDistance = 80f;
        [SerializeField] private float hospitalDistance = 50f;
        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject callPanelPrefab;
        [SerializeField] private GameObject scorePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _patientPos;
        private Vector3 _hospitalPos;
        private GameObject _patientMarker;
        private GameObject _hospitalMarker;
        private GameObject _callPanel;
        private GameObject _scorePanel;
        private TMP_Text _callText;
        private TMP_Text _scoreText;
        private int _currentFee;
        private int _totalEarnings;
        private int _rescuesCompleted;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;
        public int TotalEarnings => _totalEarnings;
        public int RescuesCompleted => _rescuesCompleted;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (playerCar == null) playerCar = FindObjectOfType<CarController>();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();
        }

        /// <summary>Start a new paramedic shift: spawn first emergency call.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;
            _totalEarnings = 0;
            _rescuesCompleted = 0;
            StartNewCall();
        }

        private void StartNewCall()
        {
            if (playerTransform == null) return;

            // Patient position around player
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(minCallDistance, maxCallDistance);
            _patientPos = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
            _patientPos.y = 0f;

            // Hospital position further from patient
            Vector2 hospitalOffset = Random.insideUnitCircle.normalized * hospitalDistance;
            _hospitalPos = _patientPos + new Vector3(hospitalOffset.x, 0f, hospitalOffset.y);
            _hospitalPos.y = 0f;

            SpawnMarker(ref _patientMarker, _patientPos, Color.red);
            _state = State.WaitingForCall;
            ShowCallUI("Emergency call: Injured citizen at location.");
            UnityEngine.Debug.Log($"[MobileRP] ParamedicJob: Call {_rescuesCompleted + 1} - Patient at {_patientPos}, Hospital at {_hospitalPos}");
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CleanupMarkers();
            CleanupCallUI();
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] ParamedicJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive || _state == State.PaymentScreen) return;
            if (playerTransform == null) return;

            Vector3 targetPos = _state == State.WaitingForCall ? _patientPos : _hospitalPos;
            float distToPlayer = Vector3.Distance(playerTransform.position, targetPos);

            if (_state == State.WaitingForCall)
            {
                if (distToPlayer <= interactRadius && playerCar != null && playerCar.IsDriven)
                {
                    OnPatientPickup();
                }
            }
            else if (_state == State.TransportingToHospital)
            {
                if (distToPlayer <= interactRadius)
                {
                    OnHospitalArrival();
                }
            }
        }

        private void OnPatientPickup()
        {
            CleanupMarkers();
            CleanupCallUI();

            // Spawn hospital marker
            SpawnMarker(ref _hospitalMarker, _hospitalPos, Color.blue);
            _state = State.TransportingToHospital;
            ShowCallUI("Patient in ambulance. Drive to hospital.");
            UnityEngine.Debug.Log("[MobileRP] ParamedicJob: Patient picked up. En route to hospital.");
        }

        private void OnHospitalArrival()
        {
            CleanupMarkers();
            CleanupCallUI();

            // Calculate fee: base + distance bonus
            float distance = Vector3.Distance(_patientPos, _hospitalPos);
            _currentFee = baseRescueFee + Mathf.RoundToInt(distance * distanceBonusPerMeter);
            if (wallet != null) wallet.Add(_currentFee);
            _totalEarnings += _currentFee;
            _rescuesCompleted++;

            ShowScoreUI(_currentFee, _totalEarnings, _rescuesCompleted);
            _state = State.PaymentScreen;
            UnityEngine.Debug.Log($"[MobileRP] ParamedicJob: Rescue complete. Fee: {_currentFee}, Total: {_totalEarnings}");
        }

        /// <summary>Call this from UI button to continue to next call.</summary>
        public void ContinueToNextCall()
        {
            CleanupScoreUI();
            StartNewCall();
        }

        private void SpawnMarker(ref GameObject marker, Vector3 pos, Color color)
        {
            if (markerPrefab != null)
            {
                marker = Instantiate(markerPrefab, pos, Quaternion.identity);
                var renderer = marker.GetComponentInChildren<Renderer>();
                if (renderer != null) renderer.material.color = color;
            }
            else
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.transform.position = pos;
                marker.transform.localScale = new Vector3(2f, 0.2f, 2f);
                var renderer = marker.GetComponent<Renderer>();
                renderer.material.color = color;
                var col = marker.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            marker.name = "ParamedicMarker_";
        }

        private void ShowCallUI(string message)
        {
            if (callPanelPrefab != null && uiCanvas != null)
            {
                _callPanel = Instantiate(callPanelPrefab, uiCanvas.transform);
                _callText = _callPanel.GetComponentInChildren<TMP_Text>();
                if (_callText) _callText.text = message;
            }
            else
            {
                _callPanel = CreateSimplePanel("ParamedicCall", message);
            }
        }

        private void ShowScoreUI(int fee, int total, int count)
        {
            if (scorePanelPrefab != null && uiCanvas != null)
            {
                _scorePanel = Instantiate(scorePanelPrefab, uiCanvas.transform);
                _scoreText = _scorePanel.GetComponentInChildren<TMP_Text>();
                if (_scoreText) _scoreText.text = $"Rescue Complete!\nFee: {fee}\nTotal: {total}\nRescues: {count}";
                var btn = _scorePanel.GetComponentInChildren<Button>();
                if (btn != null) btn.onClick.AddListener(ContinueToNextCall);
            }
            else
            {
                _scorePanel = CreateSimplePanel("ParamedicScore", $"Rescue Complete!\nFee: {fee}\nTotal: {total}\nRescues: {count}", true);
            }
        }

        private GameObject CreateSimplePanel(string name, string text, bool addContinueButton = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(uiCanvas ? uiCanvas.transform : transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300, addContinueButton ? 200 : 150);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.8f);
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.alignment = TextAlignmentOptions.Center;
            txt.fontSize = 20;
            txt.color = Color.white;

            if (addContinueButton)
            {
                var btnGo = new GameObject("ContinueButton");
                btnGo.transform.SetParent(go.transform, false);
                var btnRt = btnGo.AddComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0f);
                btnRt.anchorMax = new Vector2(0.5f, 0f);
                btnRt.anchoredPosition = new Vector2(0f, 30f);
                btnRt.sizeDelta = new Vector2(200, 50);
                var btnImg = btnGo.AddComponent<Image>();
                btnImg.color = new Color(0.2f, 0.6f, 0.2f, 1f);
                var btn = btnGo.AddComponent<Button>();
                btn.onClick.AddListener(ContinueToNextCall);
                var btnTxt = btnGo.AddComponent<TextMeshProUGUI>();
                btnTxt.text = "Continue";
                btnTxt.alignment = TextAlignmentOptions.Center;
                btnTxt.fontSize = 22;
                btnTxt.color = Color.white;
                var layout = btnGo.AddComponent<LayoutElement>();
                layout.preferredHeight = 50;
            }
            return go;
        }

        private void CleanupMarkers()
        {
            if (_patientMarker != null) Destroy(_patientMarker);
            if (_hospitalMarker != null) Destroy(_hospitalMarker);
            _patientMarker = null;
            _hospitalMarker = null;
        }

        private void CleanupCallUI()
        {
            if (_callPanel != null) Destroy(_callPanel);
            _callPanel = null;
            _callText = null;
        }

        private void CleanupScoreUI()
        {
            if (_scorePanel != null) Destroy(_scorePanel);
            _scorePanel = null;
            _scoreText = null;
        }
    }
}
