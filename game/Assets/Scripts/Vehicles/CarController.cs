using UnityEngine;
using MobileRP.Player;

namespace MobileRP.Vehicles
{
    /// <summary>
    /// One low-poly drivable car. Arcade physics (no WheelColliders - cheaper
    /// on low-end): kinematic-style rigidbody with simple ground raycast.
    /// Steering from TouchInput move axis; throttle from move.y.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarController : MonoBehaviour
    {
        public float maxSpeed = 14f;
        public float accel = 10f;
        public float brakeDecel = 18f;
        public float steerRate = 90f;
        public Transform seatPoint;

        private Rigidbody _rb;
        private TouchInput _input;
        private float _speed;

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
            if (!IsDriven || _input == null) return;

            Vector2 move = _input.Move;
            float throttle = move.y;
            float steer = move.x;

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

            _rb.linearVelocity = transform.forward * _speed +
                                 Vector3.up * Mathf.Max(_rb.linearVelocity.y, -20f);
        }
    }
}
