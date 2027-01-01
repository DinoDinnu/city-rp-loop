using UnityEngine;
using MobileRP.Player;

namespace MobileRP.Vehicles
{
    /// <summary>
    /// Steering input style for the car.
    /// </summary>
    public enum SteeringStyle
    {
        Wheel,  // Touch screen virtual wheel (default)
        Tilt    // Device accelerometer/gyro tilt (stub, inert until calibrated)
    }

    /// <summary>
    /// One low-poly drivable car. Arcade physics (no WheelColliders - cheaper
    /// on low-end): kinematic-style rigidbody with simple ground raycast.
    /// Steering from TouchInput move axis (Wheel) or device tilt (Tilt).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarController : MonoBehaviour
    {
        public float maxSpeed = 14f;
        public float accel = 10f;
        public float brakeDecel = 18f;
        public float steerRate = 90f;
        public Transform seatPoint;

        [Header("Steering")]
        [Tooltip("Select steering input method. Tilt reads device accelerometer but is inert until calibrated.")]
        public SteeringStyle steeringStyle = SteeringStyle.Wheel;

        private Rigidbody _rb;
        private TouchInput _input;
        private float _speed;
        private float _lastLoggedTilt = float.NaN;

        public bool IsDriven { get; private set; }
        public float Speed => _speed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = true;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX |
                              RigidbodyConstraints.FreezeRotationZ;
        }

        public void SetDriven(bool driven, TouchInput input)
        {
            IsDriven = driven;
            _input = input;
            if (!driven) _input = null;
        }

        private void FixedUpdate()
        {
            if (!IsDriven) return;

            float throttle = 0f;
            float steer = 0f;

            if (steeringStyle == SteeringStyle.Wheel)
            {
                if (_input != null)
                {
                    Vector2 move = _input.Move;
                    throttle = move.y;
                    steer = move.x;
                }
            }
            else // Tilt
            {
                // Throttle still from touch input if available
                if (_input != null)
                {
                    throttle = _input.Move.y;
                }
                // Read tilt (accelerometer X axis) - stub, does not steer yet
                float tilt = Input.acceleration.x;
                // Threshold-based logging: only log when tilt changes significantly
                if (float.IsNaN(_lastLoggedTilt) || Mathf.Abs(tilt - _lastLoggedTilt) > 0.01f)
                {
                    Debug.Log($"[MobileRP] Tilt steering stub: acceleration.x = {tilt:F3} (inert until calibrated)");
                    _lastLoggedTilt = tilt;
                }
                // steer remains 0 until calibration is implemented
            }

            // Simple longitudinal model.
            if (Mathf.Abs(throttle) > 0.05f)
                _speed += throttle * accel * Time.fixedDeltaTime;
            else
                _speed = Mathf.MoveTowards(_speed, 0f, brakeDecel * Time.fixedDeltaTime);
            _speed = Mathf.Clamp(_speed, -maxSpeed * 0.4f, maxSpeed);

            // Steering scales down with speed for stability.
            float turn = steer * steerRate * Mathf.Clamp01(Mathf.Abs(_speed) / 4f) *
                         Mathf.Sign(_speed) * Time.fixedDeltaTime;
            transform.Rotate(0f, turn, 0f, Space.World);

#if UNITY_2022_1_OR_NEWER
            _rb.linearVelocity = transform.forward * _speed +
                                 Vector3.up * Mathf.Max(_rb.linearVelocity.y, -20f);
#else
            _rb.velocity = transform.forward * _speed +
                           Vector3.up * Mathf.Max(_rb.velocity.y, -20f);
#endif
        }
    }
}