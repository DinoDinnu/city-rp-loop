using UnityEngine;
using TMPro;
using MobileRP.Core;
using MobileRP.Player;
using MobileRP.Vehicles;

namespace MobileRP.NPC
{
    /// <summary>
    /// Simple speech stub: shows a subtitle bubble above an NPC for a few seconds.
    /// Verified for vertical slice compilation (task 083).
    /// No voice audio yet - just text. Uses a world-space canvas that faces the camera.
    /// </summary>
    public sealed class NPCSpeechStub : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject bubblePrefab;
        [SerializeField] private float displayDuration = 3f;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, 0f);

        private GameObject _bubbleInstance;
        private TMP_Text _text;
        private float _hideTime;
        private Camera _mainCam;

        /// <summary>Raised when an NPC says a line; used by highlight detection.</summary>
        public event System.Action<string> OnFunnyReaction;

        private void Awake()
        {
            _mainCam = Camera.main;
            if (bubblePrefab != null)
            {
                _bubbleInstance = Instantiate(bubblePrefab, transform);
                _bubbleInstance.transform.localPosition = offset;
                _text = _bubbleInstance.GetComponentInChildren<TMP_Text>();
                _bubbleInstance.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (_bubbleInstance != null && _bubbleInstance.activeSelf && _mainCam != null)
            {
                // Face camera
                _bubbleInstance.transform.rotation = _mainCam.transform.rotation;
                if (Time.time >= _hideTime)
                    _bubbleInstance.SetActive(false);
            }
        }

        /// <summary>Show a speech line. Called by NPC brain when reacting to player.</summary>
        public void Say(string line)
        {
            if (!string.IsNullOrEmpty(line)) OnFunnyReaction?.Invoke(line);
            if (_bubbleInstance == null || _text == null) return;
            _text.text = line;
            _bubbleInstance.SetActive(true);
            _hideTime = Time.time + displayDuration;
        }

        /// <summary>Show a localized line by key (looks up in current language JSON).</summary>
        public void SayLocalized(string key)
        {
            // TODO: hook up LocalizationManager when available
            Say(key);
        }
    }
}