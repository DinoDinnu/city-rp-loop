using UnityEngine;
using UnityEngine.UI;
using MobileRP.Vehicles;

namespace MobileRP.UI
{
    /// <summary>
    /// Dedicated on-screen prompt button for vehicle enter/exit.
    /// Appears near the car when player is in range, hides while driving.
    /// Positioned via HUD anchor system to avoid steering area conflict.
    /// </summary>
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class EnterExitPromptButton : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VehicleEnterExit _vehicleEnterExit;
        [SerializeField] private RectTransform _buttonRect;
        [SerializeField] private Text _buttonText;
        [SerializeField] private Image _buttonIcon;
        
        [Header("Settings")]
        [Tooltip("World offset from vehicle to show button (screen space).")]
        public Vector2 screenOffset = new Vector2(0f, 100f);
        [Tooltip("Fade duration in seconds.")]
        public float fadeDuration = 0.2f;

        private Button _button;
        private CanvasGroup _canvasGroup;
        private Camera _mainCamera;
        private Coroutine _fadeRoutine;
        private bool _isVisible = false;
        private bool _wasInside = false;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _canvasGroup = GetComponent<CanvasGroup>();
            _mainCamera = Camera.main;
            
            if (_buttonRect == null) _buttonRect = transform as RectTransform;
            if (_buttonText == null) _buttonText = GetComponentInChildren<Text>();
            if (_buttonIcon == null) _buttonIcon = GetComponentInChildren<Image>();

            _button.onClick.AddListener(OnButtonClicked);
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        private void Start()
        {
            if (_vehicleEnterExit == null)
                _vehicleEnterExit = FindObjectOfType<VehicleEnterExit>();
        }

        private void LateUpdate()
        {
            if (_vehicleEnterExit == null || _vehicleEnterExit.car == null || _vehicleEnterExit.player == null) return;

            bool inside = _vehicleEnterExit.IsInside;
            bool inRange = !inside && _vehicleEnterExit.IsPlayerInRange;

            // Hide while driving (inside) or out of range
            if (inside || !inRange)
            {
                if (_isVisible) SetVisible(false);
                return;
            }

            // Show and position near vehicle
            if (!_isVisible) SetVisible(true);
            UpdatePosition();
            UpdateLabel(inside);
        }

        private void UpdatePosition()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Vector3 vehicleScreenPos = _mainCamera.WorldToScreenPoint(_vehicleEnterExit.car.transform.position);
            // Only show if vehicle is in front of camera
            if (vehicleScreenPos.z < 0f) { SetVisible(false); return; }

            Vector2 anchoredPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _buttonRect.parent as RectTransform,
                vehicleScreenPos + (Vector3)screenOffset,
                _mainCamera,
                out anchoredPos);
            _buttonRect.anchoredPosition = anchoredPos;
        }

        private void UpdateLabel(bool inside)
        {
            if (_buttonText != null)
                _buttonText.text = inside ? "Exit" : "Enter";
        }

        private void OnButtonClicked()
        {
            if (_vehicleEnterExit != null)
                _vehicleEnterExit.RequestToggle();
        }

        public void SetVisible(bool visible)
        {
            if (_isVisible == visible) return;
            _isVisible = visible;
            gameObject.SetActive(true);
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeRoutine(visible ? 1f : 0f));
        }

        private System.Collections.IEnumerator FadeRoutine(float targetAlpha)
        {
            float startAlpha = _canvasGroup.alpha;
            float t = 0f;
            _canvasGroup.interactable = targetAlpha > 0.5f;
            _canvasGroup.blocksRaycasts = targetAlpha > 0.5f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t / fadeDuration);
                yield return null;
            }
            _canvasGroup.alpha = targetAlpha;
            if (targetAlpha <= 0f) gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnButtonClicked);
        }
    }
}