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
    /// Shopkeeper job roleplay loop: serve customers at a shop counter.
    /// </summary>
    public sealed class ShopkeeperJob : MonoBehaviour
    {
        public enum State { Inactive, WaitingForCustomer, Serving, Completed, PaymentScreen }

        [Header("References")]
        [SerializeField] public Transform playerTransform;
        [SerializeField] public Wallet wallet;

        [Header("Job Settings")]
        [SerializeField] private float interactRadius = 2f;
        [SerializeField] private int baseSaleAmount = 30;
        [SerializeField] private int customerBonusPerItem = 10;
        [SerializeField] private int minItemsPerCustomer = 1;
        [SerializeField] private int maxItemsPerCustomer = 5;
        [SerializeField] private float serveTimePerItem = 1.5f;

        [Header("UI")]
        [SerializeField] private GameObject markerPrefab;
        [SerializeField] private GameObject salePanelPrefab;
        [SerializeField] private GameObject scorePanelPrefab;
        [SerializeField] public Canvas uiCanvas;

        private State _state = State.Inactive;
        private Vector3 _shopPos;
        private GameObject _shopMarker;
        private GameObject _salePanel;
        private GameObject _scorePanel;
        private TMP_Text _saleText;
        private TMP_Text _scoreText;
        private int _currentSale;
        private int _totalEarnings;
        private int _customersServed;
        private int _currentCustomerItems;

        public State CurrentState => _state;
        public bool IsActive => _state != State.Inactive;
        public int TotalEarnings => _totalEarnings;
        public int CustomersServed => _customersServed;

        private void Awake()
        {
            if (wallet == null) wallet = Wallet.Instance;
            if (playerTransform == null) playerTransform = GameObject.FindWithTag("Player")?.transform;
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();

            // Default shop position near player start
            _shopPos = playerTransform != null ? playerTransform.position + new Vector3(10f, 0f, 0f) : Vector3.zero;
            _shopPos.y = 0f;
        }

        /// <summary>Start a new shopkeeper job: spawn shop marker.</summary>
        public void StartJob()
        {
            if (_state != State.Inactive) return;
            _totalEarnings = 0;
            _customersServed = 0;
            SpawnMarker(ref _shopMarker, _shopPos, Color.blue);
            _state = State.WaitingForCustomer;
            UnityEngine.Debug.Log($"[MobileRP] ShopkeeperJob: Shop opened at {_shopPos}");
        }

        /// <summary>Stop the current job and clean up markers/UI.</summary>
        public void StopJob()
        {
            CancelInvoke(nameof(CompleteSale));
            CancelInvoke(nameof(ShowScoreScreen));
            CleanupMarkers();
            CleanupSaleUI();
            CleanupScoreUI();
            _state = State.Inactive;
            UnityEngine.Debug.Log("[MobileRP] ShopkeeperJob: Stopped");
        }

        private void Update()
        {
            if (_state == State.Inactive || _state == State.PaymentScreen) return;
            if (playerTransform == null) return;

            float distToPlayer = Vector3.Distance(playerTransform.position, _shopPos);

            if (_state == State.WaitingForCustomer)
            {
                if (distToPlayer <= interactRadius)
                {
                    OnCustomerArrived();
                }
            }
            else if (_state == State.Serving)
            {
                if (distToPlayer > interactRadius * 3f)
                {
                    UnityEngine.Debug.Log("[MobileRP] ShopkeeperJob: Player left shop, job cancelled");
                    StopJob();
                }
            }
        }

        private void OnCustomerArrived()
        {
            _currentCustomerItems = Random.Range(minItemsPerCustomer, maxItemsPerCustomer + 1);
            _state = State.Serving;
            UnityEngine.Debug.Log($"[MobileRP] ShopkeeperJob: Customer arrived, buying {_currentCustomerItems} items");

            // Simulate serving time
            Invoke(nameof(CompleteSale), _currentCustomerItems * serveTimePerItem);
        }

        private void CompleteSale()
        {
            // Calculate sale: base + item bonus
            _currentSale = baseSaleAmount + (_currentCustomerItems * customerBonusPerItem);
            if (wallet != null) wallet.Add(_currentSale);
            _totalEarnings += _currentSale;
            _customersServed++;

            ShowSaleUI(_currentSale);

            _state = State.Completed;
            UnityEngine.Debug.Log($"[MobileRP] ShopkeeperJob: Customer {_customersServed} served. Sale: {_currentSale}, Total: {_totalEarnings}");

            Invoke(nameof(StartNextCustomer), 2f);
        }

        private void StartNextCustomer()
        {
            CleanupSaleUI();
            if (_customersServed >= 10)
            {
                ShowScoreScreen();
            }
            else
            {
                _state = State.WaitingForCustomer;
            }
        }

        private void ShowSaleUI(int sale)
        {
            if (uiCanvas == null) return;

            if (salePanelPrefab != null)
            {
                _salePanel = Instantiate(salePanelPrefab, uiCanvas.transform);
                _saleText = _salePanel.GetComponentInChildren<TMP_Text>();
            }
            else
            {
                _salePanel = new GameObject("SalePanel");
                _salePanel.transform.SetParent(uiCanvas.transform, false);
                var rt = _salePanel.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.8f);
                rt.anchorMax = new Vector2(0.5f, 0.8f);
                rt.sizeDelta = new Vector2(300, 100);
                rt.anchoredPosition = Vector2.zero;

                var bg = _salePanel.AddComponent<Image>();
                bg.color = new Color(0f, 0f, 0f, 0.7f);

                var textGO = new GameObject("SaleText");
                textGO.transform.SetParent(_salePanel.transform, false);
                _saleText = textGO.AddComponent<TextMeshProUGUI>();
                _saleText.alignment = TextAlignmentOptions.Center;
                _saleText.fontSize = 36;
                _saleText.color = Color.white;
                var textRT = _saleText.rectTransform;
                textRT.anchorMin = Vector2.zero;
                textRT.anchorMax = Vector2.one;
                textRT.offsetMin = textRT.offsetMax = Vector2.zero;
            }

            if (_saleText != null)
                _saleText.text = $"Sale: ₹{sale}";
        }

        private void ShowScoreScreen()
        {
            _state = State.PaymentScreen;
            CleanupSaleUI();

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
                _scoreText.text = $"Shopkeeper Shift Complete!\nCustomers Served: {_customersServed}\nTotal Earnings: ₹{_totalEarnings}\n\nTap to continue";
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
            UnityEngine.Debug.Log("[MobileRP] ShopkeeperJob: Shift ended.");
        }

        private void SpawnMarker(ref GameObject marker, Vector3 pos, Color color)
        {
            if (markerPrefab == null)
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.transform.localScale = new Vector3(2f, 0.2f, 2f);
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
            marker.name = "ShopMarker";
        }

        private void CleanupMarkers()
        {
            if (_shopMarker != null) Destroy(_shopMarker);
            _shopMarker = null;
        }

        private void CleanupSaleUI()
        {
            if (_salePanel != null) Destroy(_salePanel);
            _salePanel = null;
            _saleText = null;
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
