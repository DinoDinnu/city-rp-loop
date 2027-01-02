using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Core;

namespace MobileRP.UI
{
    /// <summary>
    /// 'Vote for multiplayer' button with persisted counter.
    /// No networking - only increments a local counter saved to PlayerPrefs.
    /// Shows current vote count. Button in settings or main menu.
    /// </summary>
    public sealed class VoteButton : MonoBehaviour
    {
        private const string VoteCountKey = "MobileRP_MultiplayerVotes";

        [SerializeField] private Button _voteButton;
        [SerializeField] private TMP_Text _voteCountText;
        [SerializeField] private TMP_Text _buttonLabel;

        private int _voteCount;

        private void Awake()
        {
            _voteCount = PlayerPrefs.GetInt(VoteCountKey, 0);
            UpdateUI();

            if (_voteButton != null)
                _voteButton.onClick.AddListener(OnVoteClicked);
        }

        private void OnVoteClicked()
        {
            _voteCount++;
            PlayerPrefs.SetInt(VoteCountKey, _voteCount);
            PlayerPrefs.Save();
            UpdateUI();
            UnityEngine.Debug.Log($"[MobileRP] Multiplayer vote count: {_voteCount}");
        }

        private void UpdateUI()
        {
            if (_voteCountText != null)
                _voteCountText.text = $"Votes: {_voteCount}";
            if (_buttonLabel != null)
                _buttonLabel.text = "Vote for Multiplayer";
        }

        /// <summary>Call from settings menu to refresh after language change.</summary>
        public void Refresh() => UpdateUI();

        /// <summary>Returns current vote count (for debug/display).</summary>
        public int GetVoteCount() => _voteCount;

        /// <summary>Resets vote count (dev only).</summary>
        public void ResetVotes()
        {
            _voteCount = 0;
            PlayerPrefs.SetInt(VoteCountKey, 0);
            PlayerPrefs.Save();
            UpdateUI();
        }
    }
}

