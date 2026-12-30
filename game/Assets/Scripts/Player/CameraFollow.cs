using UnityEngine;

namespace MobileRP.Player
{
    /// <summary>
    /// Third-person follow camera with touch look (yaw/pitch) and
    /// sensitivity setting. Cheap: one transform update per frame.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float distance = 5f;
        public float height = 2f;
        public float lookSensitivity = 0.15f;
        public float minPitch = -30f;
        public float maxPitch = 60f;

        private float _yaw;
        private float _pitch = 15f;
        private TouchInput _input;

        private void Start()
        {
            _input = FindObjectOfType<TouchInput>();
            if (target != null) _yaw = target.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (_input != null)
            {
                _yaw += _input.LookDelta.x * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - _input.LookDelta.y * lookSensitivity, minPitch, maxPitch);
            }

            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * height;
            transform.position = pivot - rot * Vector3.forward * distance;
            transform.rotation = rot;
        }
    }
}
