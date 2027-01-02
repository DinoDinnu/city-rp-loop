using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;


namespace MobileRP.Recording
{
    /// <summary>
    /// Photo mode: hides HUD, enables free camera orbit/pan/zoom,
    /// applies filter presets, captures screenshot to gallery,
    /// and shares via Android share sheet.
    /// </summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private Canvas _hudCanvas;
        [SerializeField] private Canvas _photoModeCanvas; // separate canvas for photo mode UI
        [SerializeField] private Volume _postProcessVolume;
        [SerializeField] private Button _photoModeButton;
        [SerializeField] private Button _captureButton;
        [SerializeField] private Button _exitButton;
        [SerializeField] private Button _filterPrevButton;
        [SerializeField] private Button _filterNextButton;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _filterLabel;

        [Header("Free Camera Settings")]
        [SerializeField] private float _orbitSpeed = 2f;
        [SerializeField] private float _panSpeed = 10f;
        [SerializeField] private float _zoomSpeed = 5f;
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 50f;
        [SerializeField] private float _minPitch = -80f;
        [SerializeField] private float _maxPitch = 80f;

        [Header("Filter Presets")]
        [SerializeField] private VolumeProfile[] _filterProfiles;
        private int _currentFilterIndex = 0;

        private bool _isActive = false;
        private Vector3 _orbitCenter;
        private float _currentDistance = 10f;
        private float _yaw = 0f;
        private float _pitch = 15f;
        private Vector2 _lastTouchPos;
        private int _touchCount;
        private bool _wasHUDActive;
        private VolumeProfile _originalVolumeProfile;

        private void Awake()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_photoModeButton != null) _photoModeButton.onClick.AddListener(TogglePhotoMode);
            if (_captureButton != null) _captureButton.onClick.AddListener(CaptureScreenshot);
            if (_exitButton != null) _exitButton.onClick.AddListener(ExitPhotoMode);
            if (_filterPrevButton != null) _filterPrevButton.onClick.AddListener(() => CycleFilter(-1));
            if (_filterNextButton != null) _filterNextButton.onClick.AddListener(() => CycleFilter(1));
            SetupCaptureButtonVisibility(false);
        }

        private void Update()
        {
            if (!_isActive) return;
            HandleTouchInput();
            UpdateFreeCamera();
        }

        public void TogglePhotoMode()
        {
            if (_isActive) ExitPhotoMode();
            else EnterPhotoMode();
        }

        private void EnterPhotoMode()
        {
            _isActive = true;
            _wasHUDActive = _hudCanvas != null && _hudCanvas.enabled;

            if (_hudCanvas != null) _hudCanvas.enabled = false;
            if (_photoModeCanvas != null) _photoModeCanvas.enabled = true;

            // Store original post-process profile
            if (_postProcessVolume != null)
            {
                _originalVolumeProfile = _postProcessVolume.profile;
                if (_filterProfiles.Length > 0)
                    _postProcessVolume.profile = _filterProfiles[0];
            }

            // Initialize orbit around current camera position
            _orbitCenter = _mainCamera.transform.position + _mainCamera.transform.forward * _currentDistance;
            var euler = _mainCamera.transform.eulerAngles;
            _yaw = euler.y;
            _pitch = euler.x > 180f ? euler.x - 360f : euler.x;

            SetupCaptureButtonVisibility(true);
            UpdateFilterLabel();
            if (_statusText != null) _statusText.text = "Photo Mode: Drag to orbit, Pinch to zoom, Two-finger pan";
            Time.timeScale = 0f; // Pause game
        }

        private void ExitPhotoMode()
        {
            _isActive = false;
            if (_hudCanvas != null) _hudCanvas.enabled = _wasHUDActive;
            if (_photoModeCanvas != null) _photoModeCanvas.enabled = false;
            if (_postProcessVolume != null && _originalVolumeProfile != null)
                _postProcessVolume.profile = _originalVolumeProfile;

            SetupCaptureButtonVisibility(false);
            if (_statusText != null) _statusText.text = "";
            Time.timeScale = 1f; // Resume game
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount == 0)
            {
                _touchCount = 0;
                return;
            }

            // Ignore touches over UI elements
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId))
            {
                return;
            }

            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    _lastTouchPos = touch.position;
                }
                else if (touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - _lastTouchPos;
                    _yaw += delta.x * _orbitSpeed * 0.01f;
                    _pitch = Mathf.Clamp(_pitch - delta.y * _orbitSpeed * 0.01f, _minPitch, _maxPitch);
                    _lastTouchPos = touch.position;
                }
            }
            else if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                // Ignore if either touch is over UI
                if (UnityEngine.EventSystems.EventSystem.current != null &&
                    (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(t0.fingerId) ||
                     UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(t1.fingerId)))
                {
                    return;
                }

                if (t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
                {
                    _lastTouchPos = (t0.position + t1.position) * 0.5f;
                }
                else if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
                {
                    Vector2 center = (t0.position + t1.position) * 0.5f;
                    Vector2 delta = center - _lastTouchPos;

                    // Pinch zoom
                    float prevDist = Vector2.Distance(t0.position - t0.deltaPosition, t1.position - t1.deltaPosition);
                    float currDist = Vector2.Distance(t0.position, t1.position);
                    float zoomDelta = (currDist - prevDist) * 0.01f;
                    _currentDistance = Mathf.Clamp(_currentDistance - zoomDelta * _zoomSpeed, _minDistance, _maxDistance);

                    // Pan
                    _orbitCenter += _mainCamera.transform.right * -delta.x * _panSpeed * 0.001f;
                    _orbitCenter += _mainCamera.transform.up * -delta.y * _panSpeed * 0.001f;

                    _lastTouchPos = center;
                }
            }
        }

        private void UpdateFreeCamera()
        {
            if (_mainCamera == null) return;
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 direction = rotation * Vector3.forward;
            _mainCamera.transform.position = _orbitCenter - direction * _currentDistance;
            _mainCamera.transform.rotation = rotation;
        }

        public void CycleFilter(int direction)
        {
            if (_filterProfiles.Length == 0) return;
            _currentFilterIndex = (_currentFilterIndex + direction + _filterProfiles.Length) % _filterProfiles.Length;
            if (_postProcessVolume != null)
                _postProcessVolume.profile = _filterProfiles[_currentFilterIndex];
            UpdateFilterLabel();
        }

        private void UpdateFilterLabel()
        {
            if (_filterLabel != null && _filterProfiles.Length > 0)
                _filterLabel.text = $"Filter: {_filterProfiles[_currentFilterIndex].name}";
        }

        private void CaptureScreenshot()
        {
            StartCoroutine(CaptureAndShareRoutine());
        }

        private IEnumerator CaptureAndShareRoutine()
        {
            if (_statusText != null) _statusText.text = "Capturing...";
            yield return new WaitForEndOfFrame();

            int width = Screen.width;
            int height = Screen.height;
            var rt = new RenderTexture(width, height, 24);
            _mainCamera.targetTexture = rt;
            _mainCamera.Render();
            _mainCamera.targetTexture = null;

            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            rt.Release();
            Destroy(rt);

            // Save to gallery via Native Gallery (Android)
            string path = SaveToGallery(tex);
            Destroy(tex);

            if (!string.IsNullOrEmpty(path))
            {
                if (_statusText != null) _statusText.text = "Saved! Sharing...";
                ShareImage(path);
            }
            else
            {
                if (_statusText != null) _statusText.text = "Save failed";
            }
        }

        private string SaveToGallery(Texture2D texture)
        {
            string fileName = $"MobileRP_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
            string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Debug.Log($"[MobileRP] Photo saved to {path}");
            
            // Also copy to public DCIM for sharing on Android 10+
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var contentResolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var mediaStore = new AndroidJavaClass("android.provider.MediaStore"))
                using (var images = mediaStore.GetStatic<AndroidJavaObject>("Images"))
                using (var media = images.GetStatic<AndroidJavaObject>("Media"))
                using (var contentValues = new AndroidJavaObject("android.content.ContentValues"))
                {
                    contentValues.Call<AndroidJavaObject>("put", mediaStore.GetStatic<string>("DISPLAY_NAME"), fileName);
                    contentValues.Call<AndroidJavaObject>("put", mediaStore.GetStatic<string>("MIME_TYPE"), "image/png");
                    contentValues.Call<AndroidJavaObject>("put", mediaStore.GetStatic<string>("RELATIVE_PATH"), "DCIM/MobileRP");
                    
                    var uri = contentResolver.Call<AndroidJavaObject>("insert", media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"), contentValues);
                    if (uri != null)
                    {
                        using (var outputStream = contentResolver.Call<AndroidJavaObject>("openOutputStream", uri))
                        using (var fileInput = new AndroidJavaObject("java.io.FileInputStream", path))
                        {
                            var buffer = new byte[4096];
                            int len;
                            while ((len = fileInput.Call<int>("read", buffer)) > 0)
                            {
                                outputStream.Call("write", buffer, 0, len);
                            }
                            outputStream.Call("close");
                        }
                        // Return content URI path for sharing
                        return uri.Call<string>("toString");
                    }
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning($"[MobileRP] MediaStore insert failed, falling back to file path: {e.Message}");
            }
#endif
            return path;
        }

        private void ShareImage(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = new AndroidJavaObject("android.content.Intent"))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                {
                    intent.Call("setAction", "android.intent.action.SEND");
                    intent.Call("setType", "image/png");
                    // Handle both file:// and content:// URIs
                    AndroidJavaObject uri;
                    if (path.StartsWith("content://"))
                    {
                        uri = uriClass.CallStatic<AndroidJavaObject>("parse", path);
                    }
                    else
                    {
                        var file = new AndroidJavaObject("java.io.File", path);
                        uri = uriClass.CallStatic<AndroidJavaObject>("fromFile", file);
                    }
                    intent.Call("putExtra", "android.intent.extra.STREAM", uri);
                    intent.Call("addFlags", 0x00000001); // FLAG_GRANT_READ_URI_PERMISSION

                    var intentClass = new AndroidJavaClass("android.content.Intent");
                    var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share Photo");
                    activity.Call("startActivity", chooser);
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MobileRP] PhotoMode share failed: {e.Message}");
            }
#endif
        }

        private void SetupCaptureButtonVisibility(bool visible)
        {
            if (_captureButton != null) _captureButton.gameObject.SetActive(visible);
            if (_exitButton != null) _exitButton.gameObject.SetActive(visible);
            if (_filterLabel != null) _filterLabel.gameObject.SetActive(visible);
            if (_filterPrevButton != null) _filterPrevButton.gameObject.SetActive(visible);
            if (_filterNextButton != null) _filterNextButton.gameObject.SetActive(visible);
        }

        private void OnDestroy()
        {
            if (_isActive) ExitPhotoMode();
        }
    }
}
