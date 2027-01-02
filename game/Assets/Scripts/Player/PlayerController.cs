using UnityEngine;

namespace MobileRP.Player
{
    /// <summary>
    /// Simple capsule player moved by TouchInput using CharacterController.
    /// A small sphere-cast keeps the capsule above ground.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 4f;
        public float gravity = -20f;

        private CharacterController _cc;
        private TouchInput _input;
        private float _verticalVel;

        /// <summary>True while the player is moving at near-full stick deflection.</summary>
        public bool IsRunning => _input != null && _input.Move.sqrMagnitude > 0.8f;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _input = FindObjectOfType<TouchInput>();
        }

        private void Update()
        {
            if (_input == null) return;

            Vector2 move = _input.Move;
            Vector3 dir = (transform.right * move.x + transform.forward * move.y);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            if (_cc.isGrounded) _verticalVel = -1f;
            else _verticalVel += gravity * Time.deltaTime;

            _cc.Move((dir * moveSpeed + Vector3.up * _verticalVel) * Time.deltaTime);
        }
    }
}
