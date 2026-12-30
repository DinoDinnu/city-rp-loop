using UnityEngine;

namespace MobileRP.Player
{
    /// <summary>
    /// Touch input: left-half virtual joystick for movement,
    /// right-half drag for camera look. Falls back to keyboard
    /// (WASD + mouse) in the editor for testing.
    /// </summary>
    public sealed class TouchInput : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }

        private int _moveFinger = -1;
        private int _lookFinger = -1;
        private Vector2 _moveOrigin;
        private Vector2 _lookLast;
        private const float JoystickRadius = 120f;

        private void Update()
        {
            Move = Vector2.zero;
            LookDelta = Vector2.zero;

#if UNITY_EDITOR
            Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Input.GetMouseButton(0))
            {
                var p = (Vector2)Input.mousePosition;
                if (_lookFinger < 0) { _lookFinger = 0; _lookLast = p; }
                LookDelta = p - _lookLast;
                _lookLast = p;
            }
            else _lookFinger = -1;
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (t.position.x < Screen.width * 0.5f && _moveFinger < 0)
                    {
                        _moveFinger = t.fingerId;
                        _moveOrigin = t.position;
                    }
                    else if (_lookFinger < 0)
                    {
                        _lookFinger = t.fingerId;
                        _lookLast = t.position;
                    }
                }
                else if (t.fingerId == _moveFinger)
                {
                    Vector2 d = t.position - _moveOrigin;
                    Move = Vector2.ClampMagnitude(d / JoystickRadius, 1f);
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) _moveFinger = -1;
                }
                else if (t.fingerId == _lookFinger)
                {
                    LookDelta = t.position - _lookLast;
                    _lookLast = t.position;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) _lookFinger = -1;
                }
            }
#endif
        }
    }
}
