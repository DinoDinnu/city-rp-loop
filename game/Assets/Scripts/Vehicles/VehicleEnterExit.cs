using UnityEngine;
using MobileRP.Player;

namespace MobileRP.Vehicles
{
    /// <summary>
    /// Enter/exit prompt for the car. When the player is near, shows a prompt;
    /// tapping it (or pressing E in editor) disables the player controller and
    /// hands input to the car. Exiting restores the player at the seat point.
    /// </summary>
    public sealed class VehicleEnterExit : MonoBehaviour
    {
        public CarController car;
        public Transform player;
        public float enterRadius = 3f;
        public float exitOffset = 2f;

        private TouchInput _input;
        private PlayerController _playerCtrl;
        private CameraFollow _cam;
        private bool _inside;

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

            bool wantToggle = Input.GetKeyDown(KeyCode.E);
#if !UNITY_EDITOR
            // Tap on the right half while near the car toggles enter/exit.
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began &&
                Input.GetTouch(0).position.x >= Screen.width * 0.5f)
                wantToggle = true;
#endif
            if (!wantToggle) return;

            if (!_inside)
            {
                if ((player.position - car.transform.position).sqrMagnitude <=
                    enterRadius * enterRadius)
                    Enter();
            }
            else Exit();
        }

        private void Enter()
        {
            _inside = true;
            if (_playerCtrl != null) _playerCtrl.enabled = false;
            car.SetDriven(true, _input);
            if (_cam != null) { _cam.target = car.transform; _cam.SetDistance(7f); }
            Debug.Log("[MobileRP] Entered car.");
        }

        private void Exit()
        {
            _inside = false;
            car.SetDriven(false, null);
            if (_playerCtrl != null) _playerCtrl.enabled = true;
            player.position = car.transform.position -
                              car.transform.right * exitOffset + Vector3.up * 0.5f;
            if (_cam != null) { _cam.target = player; _cam.SetDistance(5f); }
            Debug.Log("[MobileRP] Exited car.");
        }

        private void OnGUI()
        {
            if (car == null || player == null) return;
            if (!_inside && (player.position - car.transform.position).sqrMagnitude <=
                enterRadius * enterRadius)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 80f, Screen.height - 120f, 160f, 30f),
                    "Tap right side / E: enter car");
            }
            else if (_inside)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 80f, Screen.height - 120f, 160f, 30f),
                    "Tap right side / E: exit car");
            }
        }
    }
}
