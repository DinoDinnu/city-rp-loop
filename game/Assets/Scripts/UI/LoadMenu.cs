using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Core;
using MobileRP.Player;

namespace MobileRP.UI
{
    /// <summary>
    /// Minimal load menu: lists save slots and allows loading.
    /// Used for acceptance-test screenshot.
    /// </summary>
    public sealed class LoadMenu : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Transform _slotContainer;
        [SerializeField] private GameObject _slotPrefab;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _newGameButton;

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Hide);
            if (_newGameButton != null) _newGameButton.onClick.AddListener(OnNewGame);
            Hide();
        }

        public void Show()
        {
            if (_panel != null) _panel.SetActive(true);
            RefreshSlots();
        }

        public void Hide()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        private void RefreshSlots()
        {
            if (_slotContainer == null || _slotPrefab == null) return;
            foreach (Transform child in _slotContainer) Destroy(child.gameObject);

            // Slot 0: autosave - show wallet if save exists
            bool hasAutosave = SaveLoad.HasSave();
            string autosaveLabel = "Autosave";
            if (hasAutosave && SaveLoad.PeekWallet(out int wallet))
            {
                autosaveLabel = $"Autosave: ₹{wallet}";
            }
            CreateSlot(0, autosaveLabel, hasAutosave);
            // Slots 1-3: manual saves (not implemented yet, show empty)
            for (int i = 1; i <= 3; i++)
            {
                CreateSlot(i, $"Slot {i}", false);
            }
        }

        private void CreateSlot(int index, string label, bool hasData)
        {
            var go = Instantiate(_slotPrefab, _slotContainer);
            var text = go.GetComponentInChildren<TMP_Text>();
            if (text != null) text.text = $"{label}: {(hasData ? "Saved" : "Empty")}";
            var btn = go.GetComponentInChildren<Button>();
            if (btn != null)
            {
                int idx = index;
                btn.onClick.AddListener(() => OnLoadSlot(idx));
                btn.interactable = hasData;
            }
        }

        private void OnLoadSlot(int slotIndex)
        {
            if (slotIndex == 0)
            {
                // Load autosave
                if (SaveLoad.LoadAll(out Vector3 pos, out Quaternion rot, out int wallet, out float hunger, out float energy, out float health))
                {
                    // Apply to player
                    var player = GameObject.FindWithTag("Player");
                    if (player != null)
                    {
                        player.transform.SetPositionAndRotation(pos, rot);
                    }
                    Wallet.Instance?.SetMoney(wallet);
                    var stats = PlayerStats.Instance;
                    if (stats != null)
                    {
                        stats.SetHunger(hunger);
                        stats.SetEnergy(energy);
                        stats.SetHealth(health);
                    }
                    UnityEngine.Debug.Log("[MobileRP] LoadMenu: Autosave loaded.");
                }
            }
            Hide();
        }

        private void OnNewGame()
        {
            SaveLoad.DeleteAll();
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
}

