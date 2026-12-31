using UnityEngine;

namespace MobileRP.Player
{
    /// <summary>
    /// Follows target position with configurable distance. Does NOT control rotation;
    /// rotation is owned by TouchInput.ApplyLook to avoid fighting.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        public Transform target;

        [Header("Distance")]
        [SerializeField] private float _distance = 5f;
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 10f;
        [SerializeField] private float _zoomSpeed = 5f;

        [Header("Drive Assist")]
        [SerializeField] private bool _driveAssist = true;
        [SerializeField] private float _driveAssistLerp = 5f;

        private Vector3 _offset;
        private float _currentDistance;
        private Quaternion _targetRotation;

        private void Awake()
        {
            _currentDistance = _distance;
            if (target != null)
                _offset = transform.position - target.position;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // Only update position; rotation is controlled by TouchInput
            Vector3 desiredPos = target.position + _offset.normalized * _currentDistance;
            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * _zoomSpeed);

            // Optional: drive assist yaw alignment (only when in vehicle)
            if (_driveAssist && _targetRotation != Quaternion.identity)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, Time.deltaTime * _driveAssistLerp);
            }
        }

        public void SetDistance(float distance)
        {
            _distance = Mathf.Clamp(distance, _minDistance, _maxDistance);
        }

        /// <summary>Current camera distance (read-only for external access).</summary>
        public float distance => _distance;

        public void SetDriveAssist(bool enabled)
        {
            _driveAssist = enabled;
        }

        /// <summary>Call from vehicle controller to align camera yaw with vehicle.</summary>
        public void SetDriveAssistRotation(Quaternion rotation)
        {
            _targetRotation = rotation;
        }

        /// <summary>Reset drive assist rotation target.</summary>
        public void ClearDriveAssistRotation()
        {
            _targetRotation = Quaternion.identity;
        }
    }
}