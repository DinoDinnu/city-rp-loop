using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.Core;
using MobileRP.Vehicles;
using MobileRP.Crime;
using System.Collections.Generic;

namespace MobileRP.Jobs
{
    /// <summary>
    /// Police job roleplay loop: patrol, respond to crimes, arrest/fine suspects.
    /// Tied to WantedSystem for crime events.
    /// </summary>
    public sealed class PoliceJob : MonoBehaviour
    {
        public enum State { Inactive, Patrolling, RespondingToCrime, Arresting, PaymentScreen }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public CarController playerCar;
        [SerializeField] public Wallet wallet;

        [Header("Job Settings")]
        [SerializeField] private float interactRadius = 8f;
        [SerializeField] private int basePatrolReward = 50;
        [SerializeField] private int arrestReward = 200;
        [SerializeField] private int fineAmount = 100;
        [SerializeField] private float minCrimeDistance = 40f;
        [SerializeField] private float maxCrimeDistance = 100f;
        [SerializeField] private float patrolPointDistance = 60f;
        [SerializeField] private float patrolWaitTime = 3f;

        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject callPanelPrefab;
        [SerializeField] private GameObject scorePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _targetPos;
        private Vector3 _patrolPoint;
        private GameObject _targetMarker;
        private GameObject _callPanel;
        private GameObject _scorePanel;
        private TMP_Text _callText;
        private TMP_Text _scoreText;
        private int _currentReward;
        private int _totalEarnings;
        private int _arrestsMade;
        private int _finesIssued;
        private float _patrolTimer;
        private bool _waitingAtPatrolPoint;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;
        public int TotalEarnings => _totalEarnings;
        public int ArrestsMade => _arrestsMade;
        public int FinesIssued => _finesIssued;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (playerCar == null) playerCar = FindObjectOfType<CarController>();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();

            // Subscribe to wanted system events
            if (WantedSystem.Instance != null)
            {
                WantedSystem.Instance.OnStarsChanged += OnWantedStarsChanged;
            }
        }

        private void OnDestroy()
        {
            if (WantedSystem.Instance != null)
            {
                WantedSystem.Instance.OnStarsChanged -= OnWantedStarsChanged;
            }
        }

        /// <summary>Start a new police shift: begin patrolling.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;
            _totalEarnings = 0;
            _arrestsMade = 0;
            _finesIssued = 0;
            _state = State.Patrolling;
            SetNewPatrolPoint();
            ShowCallUI("Patrol started. Drive to the marked location.");
            UnityEngine.Debug.Log("[MobileRP] PoliceJob: Shift started.");
        }

        private void SetNewPatrolPoint()
        {
            if (playerTransform == null) return;
            Vector2 offset = Random.insideUnitCircle.normalized * patrolPointDistance;
            _patrolPoint = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
            _patrolPoint.y = 0f;
            _targetPos = _patrolPoint;
            SpawnMarker(ref _targetMarker, _patrolPoint, Color.blue);
            _waitingAtPatrolPoint = false;
            _patrolTimer = 0f;
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CleanupMarkers();
            CleanupCallUI();
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] PoliceJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive || _state == State.PaymentScreen) return;
            if (playerTransform == null) return;

            float distToTarget = Vector3.Distance(playerTransform.position, _targetPos);

            switch (_state)
            {
                case State.Patrolling:
                    HandlePatrolling(distToTarget);
                    break;
                case State.RespondingToCrime:
                    HandleResponding(distToTarget);
                    break;
                case State.Arresting:
                    HandleArresting(distToTarget);
                    break;
            }
        }

        private void HandlePatrolling(float distToTarget)
        {
            if (distToTarget <= interactRadius)
            {
                if (!_waitingAtPatrolPoint)
                {
                    _waitingAtPatrolPoint = true;
                    _patrolTimer = 0f;
                    ShowCallUI("Patrol point reached. Waiting...");
                }
                else
                {
                    _patrolTimer += Time.deltaTime;
                    if (_patrolTimer >= patrolWaitTime)
                    {
                        // Patrol point complete, small reward
                        if (wallet != null) wallet.Add(basePatrolReward);
                        _totalEarnings += basePatrolReward;
                        SetNewPatrolPoint();
                        ShowCallUI("Patrol point complete. Next location marked.");
                    }
                }
            }
            else
            {
                _waitingAtPatrolPoint = false;
            }
        }

        private void HandleResponding(float distToTarget)
        {
            if (distToTarget <= interactRadius)
            {
                CleanupMarkers();
                CleanupCallUI();
                _state = State.Arresting;
                ShowCallUI("Suspect located. Press interact to arrest/fine.");
                UnityEngine.Debug.Log("[MobileRP] PoliceJob: Arrived at crime scene.");
            }
        }

        private void HandleArresting(float distToTarget)
        {
            // In a full implementation, this would check for interact input
            // For now, auto-complete when close and player is stopped
            if (distToTarget <= interactRadius && playerCar != null && !playerCar.IsDriven)
            {
                OnArrestComplete();
            }
        }

        private void OnWantedStarsChanged(int stars)
        {
            if (_state == State.Patrolling && stars > 0)
            {
                // Crime reported! Respond to it
                CleanupMarkers();
                CleanupCallUI();
                
                Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(minCrimeDistance, maxCrimeDistance);
                _targetPos = playerTransform.position + new Vector3(offset.x, 0f, offset.y);
                _targetPos.y = 0f;
                
                SpawnMarker(ref _targetMarker, _targetPos, Color.red);
                _state = State.RespondingToCrime;
                ShowCallUI("Crime reported! Respond to location.");
                UnityEngine.Debug.Log($"[MobileRP] PoliceJob: Crime reported at {_targetPos}, stars={stars}");
            }
        }

        private void OnArrestComplete()
        {
            CleanupMarkers();
            CleanupCallUI();

            // Randomly decide arrest vs fine
            bool isArrest = Random.value > 0.5f;
            if (isArrest)
            {
                _currentReward = arrestReward;
                _arrestsMade++;
            }
            else
            {
                _currentReward = fineAmount;
                _finesIssued++;
            }

            if (wallet != null) wallet.Add(_currentReward);
            _totalEarnings += _currentReward;

            ShowScoreUI(_currentReward, _totalEarnings, _arrestsMade, _finesIssued, isArrest);
            _state = State.PaymentScreen;
            UnityEngine.Debug.Log($"[MobileRP] PoliceJob: {(isArrest ? "Arrest" : "Fine")} complete. Reward: {_currentReward}");
        }

        /// <summary>Call this from UI button to continue patrol.</summary>
        public void ContinuePatrol()
        {
            CleanupScoreUI();
            _state = State.Patrolling;
            SetNewPatrolPoint();
            ShowCallUI("Patrol resumed. Drive to the marked location.");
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
            marker.name = "PoliceMarker_";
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
                _callPanel = CreateSimplePanel("PoliceCall", message);
            }
        }

        private void ShowScoreUI(int reward, int total, int arrests, int fines, bool wasArrest)
        {
            string action = wasArrest ? "Arrest" : "Fine";
            if (scorePanelPrefab != null && uiCanvas != null)
            {
                _scorePanel = Instantiate(scorePanelPrefab, uiCanvas.transform);
                _scoreText = _scorePanel.GetComponentInChildren<TMP_Text>();
                if (_scoreText) _scoreText.text = $"{action} Complete!\nReward: {reward}\nTotal: {total}\nArrests: {arrests}\nFines: {fines}";
                // Wire Continue button on prefab too
                var btn = _scorePanel.GetComponentInChildren<Button>();
                if (btn != null) btn.onClick.AddListener(ContinuePatrol);
            }
            else
            {
                _scorePanel = CreateSimplePanel("PoliceScore", $"{action} Complete!\nReward: {reward}\nTotal: {total}\nArrests: {arrests}\nFines: {fines}", true);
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
                btnImg.color = new Color(0.2f, 0.4f, 0.8f, 1f);
                var btn = btnGo.AddComponent<Button>();
                btn.onClick.AddListener(ContinuePatrol);
                var btnTxt = btnGo.AddComponent<TextMeshProUGUI>();
                btnTxt.text = "Continue Patrol";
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
            if (_targetMarker != null) Destroy(_targetMarker);
            _targetMarker = null;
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
