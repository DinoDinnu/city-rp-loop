using UnityEngine;
using UnityEngine.EventSystems;

namespace MobileRP.Player
{
    /// <summary>
    /// Touch input for movement, look, and vehicle steering.
    /// Exposes Move and LookDelta for other systems.
    /// </summary>
    public sealed class TouchInput : MonoBehaviour
    {
        public enum SteeringStyle { TouchSteering = 0, TiltSteering = 1, VirtualJoystick = 2 }

        [Header("Look")]
        [SerializeField] private float _lookSensitivity = 1f;
        [SerializeField] private bool _invertY = false;
        [SerializeField] private bool _aimAssist = true;

        [Header("Movement")]
        [SerializeField] private bool _autoRun = false;

        [Header("Steering")]
        [SerializeField] private SteeringStyle _steeringStyle = SteeringStyle.TouchSteering;

        // Internal state
        private Vector2 _moveInput;
        private Vector2 _lookInput;
        private bool _isLooking;
        private int _lookFingerId = -1;
        private int _moveFingerId = -1;
        private Vector2 _lookStartPos;
        private Vector2 _moveStartPos;

        // Public read-only accessors
        public Vector2 Move => _moveInput;
        public Vector2 LookDelta => _lookInput;
        public bool IsLooking => _isLooking;
        public SteeringStyle CurrentSteeringStyle => _steeringStyle;
        public bool AutoRun => _autoRun;
        public bool AimAssist => _aimAssist;

        private void Update()
        {
            HandleTouchInput();
            HandleTiltInput();
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount == 0)
            {
                _moveInput = Vector2.zero;
                _lookInput = Vector2.zero;
                _isLooking = false;
                _lookFingerId = -1;
                _moveFingerId = -1;
                return;
            }

            foreach (Touch touch in Input.touches)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    continue;

                // Left half = movement, right half = look
                bool isLeft = touch.position.x < Screen.width * 0.5f;

                if (touch.phase == TouchPhase.Began)
                {
                    if (isLeft && _moveFingerId == -1)
                    {
                        _moveFingerId = touch.fingerId;
                        _moveStartPos = touch.position;
                    }
                    else if (!isLeft && _lookFingerId == -1)
                    {
                        _lookFingerId = touch.fingerId;
                        _lookStartPos = touch.position;
                        _isLooking = true;
                    }
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    if (touch.fingerId == _moveFingerId)
                    {
                        Vector2 delta = touch.position - _moveStartPos;
                        _moveInput = Vector2.ClampMagnitude(delta / (Screen.height * 0.5f), 1f);
                    }
                    else if (touch.fingerId == _lookFingerId)
                    {
                        Vector2 delta = touch.position - _lookStartPos;
                        _lookInput = delta * _lookSensitivity * 0.01f;
                        _lookStartPos = touch.position; // relative drag
                    }
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (touch.fingerId == _moveFingerId)
                    {
                        _moveFingerId = -1;
                        _moveInput = Vector2.zero;
                    }
                    else if (touch.fingerId == _lookFingerId)
                    {
                        _lookFingerId = -1;
                        _lookInput = Vector2.zero;
                        _isLooking = false;
                    }
                }
            }

            // Auto-run: forward input stays at 1
            if (_autoRun && _moveInput.y < 1f)
                _moveInput.y = 1f;
        }

        private void HandleTiltInput()
        {}

        private void LateUpdate()
        {
            ApplyLook();
        }

        private void ApplyLook()
        {
            if (!_isLooking || Camera.main == null) return;

            float yaw = _lookInput.x;
            float pitch = _invertY ? _lookInput.y : -_lookInput.y;

            // Apply to camera local rotation (CameraFollow only handles position)
            Vector3 euler = Camera.main.transform.localEulerAngles;
            euler.x += pitch;
            euler.y += yaw;
            euler.x = ClampAngle(euler.x, -80f, 80f);
            Camera.main.transform.localEulerAngles = euler;

            _lookInput = Vector2.zero; // consume
        }

        private static float ClampAngle(float angle, float min, float max)
        {
            if (angle > 180f) angle -= 360f;
            return Mathf.Clamp(angle, min, max);
        }

        // Settings callbacks
        public void SetLookSensitivity(float sens) => _lookSensitivity = sens;
        public void SetAutoRun(bool on) => _autoRun = on;
        public void SetAimAssist(bool on) => _aimAssist = on;
        public void SetSteeringStyle(SteeringStyle style) => _steeringStyle = style;
    }
}