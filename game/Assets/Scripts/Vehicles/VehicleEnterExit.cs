using UnityEngine;
using MobileRP.Player;

namespace MobileRP.Vehicles
{
    /// <summary>
    /// Enter/exit prompt for the car. When the player is near, a dedicated UI button appears;
    /// clicking it (or pressing E in editor) disables the player controller and
    /// hands input to the car. Exiting restores the player at the seat point.
    /// </summary>
    public sealed class VehicleEnterExit : MonoBehaviour
    {
        public CarController car;
        public Transform player;

        public Transform Vehicle => car?.transform;
        public Transform Player => player;
        public float enterRadius = 3f;
        public float exitOffset = 2f;

        private TouchInput _input;
        private PlayerController _playerCtrl;
        private CameraFollow _cam;
        private bool _inside;
        private bool _toggleRequested;

        public bool IsInside => _inside;
        public bool IsPlayerInRange => car != null && player != null && 
            (player.position - car.transform.position).sqrMagnitude <= enterRadius * enterRadius;

        private void Start()
        {
            _input = FindObjectOfType<TouchInput>();
            if (player != null)
            {
                _playerCtrl = player.GetComponent<PlayerController>();
            }
            _cam = FindObjectOfType<CameraFollow>();
            if (car == null) car = GetComponent<CarController>();
        }

        private void Update()
        {
            if (car == null || player == null) return;

            bool wantToggle = Input.GetKeyDown(KeyCode.E) || _toggleRequested;
            _toggleRequested = false;

            if (!wantToggle) return;

            if (!_inside)
            {
                if (IsPlayerInRange)
                    Enter();
            }
            else Exit();
        }

        /// <summary>Called by the dedicated EnterExitPromptButton UI.</summary>
        public void RequestToggle()
        {
            _toggleRequested = true;
        }

        private void Enter()
        {
            _inside = true;
            if (_playerCtrl != null) _playerCtrl.enabled = false;
            car.SetDriven(true, _input);
            if (_cam != null) { _cam.target = car.transform; _cam.SetDistance(7f); }
            UnityEngine.Debug.Log("[MobileRP] Entered car.");
        }

        private void Exit()
        {
            _inside = false;
            car.SetDriven(false, null);
            if (_playerCtrl != null) _playerCtrl.enabled = true;
            player.position = car.transform.position -
                              car.transform.right * exitOffset + Vector3.up * 0.5f;
            if (_cam != null) { _cam.target = player; _cam.SetDistance(5f); }
            UnityEngine.Debug.Log("[MobileRP] Exited car.");
        }

        // OnGUI removed - now handled by EnterExitPromptButton UI component
    }
}

