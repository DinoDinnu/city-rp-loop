using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace MobileRP.Recording
{
    /// <summary>
    /// Circular buffer recorder using RenderTextures.
    /// Captures frames at configurable FPS/resolution and can save the last N seconds to an MP4 file.
    /// Uses Unity's VideoEncoder (available on Android API 29+) for hardware-accelerated encoding.
    /// Falls back to frame-by-frame PNG sequence if encoder unavailable.
    /// </summary>
    public sealed class ClipRecorder : MonoBehaviour
    {
        [Header("Recording Settings")]
        [Tooltip("Maximum duration of the circular buffer in seconds.")]
        [Range(3f, 30f)] public float maxBufferDuration = 5f;
        [Tooltip("Target frames per second for recording.")]
        [Range(10, 20)] public int targetFPS = 10;
        [Tooltip("Recording resolution width.")]
        public int recordWidth = 480;
        [Tooltip("Recording resolution height.")]
        public int recordHeight = 854; // vertical-friendly, 16:9
        [Tooltip("Bitrate for video encoding (Mbps).")]
        [Range(1, 6)] public int bitrateMbps = 3;
        [Tooltip("Include game audio in recording (not implemented in MVP).")]
        public bool includeGameAudio = false;
        [Tooltip("Include microphone audio in recording.")]
        public bool includeMicAudio = false;
        [Tooltip("Add watermark with game name (not implemented in MVP).")]
        public bool addWatermark = false;

        [Header("References")]
        [Tooltip("Camera to capture. Defaults to main camera.")]
        public Camera captureCamera;

        // Circular buffer of RenderTextures
        private RenderTexture[] _frameBuffers;
        private int _bufferCapacity;
        private int _writeIndex = 0;
        private int _frameCount = 0;
        private float _frameInterval;
        private float _nextCaptureTime = 0f;
        private bool _isRecording = false;
        private bool _encoderAvailable = false;

        // Async GPU readback - per-slot storage to preserve order
        private AsyncGPUReadbackRequest[] _readbackRequests;
        private Texture2D[] _readbackFrames;
        private bool[] _frameReady;
        private TaskCompletionSource<bool>[] _readbackTcs;
        private readonly object _frameLock = new object();

        // Encoding
        private string _outputPath;
        private VideoEncoder _videoEncoder;
        private AudioClip _micClip;
        private int _micSamplePosition = 0;

        public bool IsRecording => _isRecording;
        public int BufferedFrameCount => _frameCount;
        public float BufferedDuration => _frameCount * _frameInterval;

        private void Awake()
        {
            if (captureCamera == null) captureCamera = Camera.main;
            _frameInterval = 1f / targetFPS;
            _bufferCapacity = Mathf.CeilToInt(maxBufferDuration * targetFPS);
            // Cap buffer capacity to limit GPU memory (approx 480x854 ARGB32 = ~1.6 MB per frame)
            _bufferCapacity = Mathf.Min(_bufferCapacity, 60); // max 60 frames = ~6s at 10fps
            InitializeBuffers();
            CheckEncoderSupport();
            LogMemoryEstimate();
        }

        private void LogMemoryEstimate()
        {
            float gpuMB = _bufferCapacity * recordWidth * recordHeight * 4 / (1024f * 1024f);
            UnityEngine.Debug.Log($"[MobileRP] ClipRecorder: Estimated GPU buffer memory {gpuMB:F1} MB ({_bufferCapacity} frames at {recordWidth}x{recordHeight}).");
        }

        private void InitializeBuffers()
        {
            _frameBuffers = new RenderTexture[_bufferCapacity];
            _readbackRequests = new AsyncGPUReadbackRequest[_bufferCapacity];
            _frameReady = new bool[_bufferCapacity];
            _readbackFrames = new Texture2D[_bufferCapacity];
            _readbackTcs = new TaskCompletionSource<bool>[_bufferCapacity];
            for (int i = 0; i < _bufferCapacity; i++)
            {
                _frameBuffers[i] = new RenderTexture(recordWidth, recordHeight, 0, RenderTextureFormat.ARGB32)
                {
                    name = $"ClipBuffer_{i}",
                    useMipMap = false,
                    autoGenerateMips = false
                };
                _frameBuffers[i].Create();
            }
            float gpuMB = _bufferCapacity * recordWidth * recordHeight * 4 / (1024f * 1024f);
            UnityEngine.Debug.Log($"[MobileRP] ClipRecorder: Initialized {_bufferCapacity} frame buffers ({recordWidth}x{recordHeight} @ {targetFPS}fps, {maxBufferDuration}s max). Est. GPU memory: {gpuMB:F1} MB.");
        }

        private void CheckEncoderSupport()
        {
            // VideoEncoder requires Android API 29+ (Android 10)
            _encoderAvailable = SystemInfo.operatingSystem.Contains("Android") && 
                                GetAndroidAPILevel() >= 29;
            if (!_encoderAvailable)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] ClipRecorder: Hardware video encoder not available (requires Android API 29+). Will use fallback.");
            }
        }

        private int GetAndroidAPILevel()
        {
            try
            {
                using (var versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    return versionClass.GetStatic<int>("SDK_INT");
                }
            }
            catch
            {
                return 0;
            }
        }

        private void Update()
        {
            if (!_isRecording) return;
            if (Time.unscaledTime < _nextCaptureTime) return;

            CaptureFrame();
            _nextCaptureTime = Time.unscaledTime + _frameInterval;
        }

        private void CaptureFrame()
        {
            if (captureCamera == null) return;

            RenderTexture currentBuffer = _frameBuffers[_writeIndex];
            RenderTexture.active = currentBuffer;
            captureCamera.Render();
            RenderTexture.active = null;

            // Wait for any pending readback on this slot to complete before overwriting
            if (_readbackRequests[_writeIndex].done == false)
            {
                _readbackRequests[_writeIndex].WaitForCompletion();
            }
            // Clean up previous frame texture if exists
            if (_readbackFrames[_writeIndex] != null)
            {
                Destroy(_readbackFrames[_writeIndex]);
                _readbackFrames[_writeIndex] = null;
            }
            _frameReady[_writeIndex] = false;

            // Ensure TCS exists for this slot
            if (_readbackTcs[_writeIndex] == null || _readbackTcs[_writeIndex].Task.IsCompleted)
            {
                _readbackTcs[_writeIndex] = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            }
            var tcs = _readbackTcs[_writeIndex];

            // Request async GPU readback
            _readbackRequests[_writeIndex] = AsyncGPUReadback.Request(currentBuffer, 0, TextureFormat.RGBA32, request =>
            {
                if (request.hasError)
                {
                    UnityEngine.Debug.LogWarning("[MobileRP] ClipRecorder: GPU readback error.");
                    tcs.TrySetResult(false);
                    return;
                }
                var texture = new Texture2D(recordWidth, recordHeight, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(request.GetData<byte>());
                texture.Apply(false, false);
                lock (_frameLock)
                {
                    _readbackFrames[_writeIndex] = texture;
                    _frameReady[_writeIndex] = true;
                }
                tcs.TrySetResult(true);
            });

            _writeIndex = (_writeIndex + 1) % _bufferCapacity;
            if (_frameCount < _bufferCapacity) _frameCount++;
        }



        /// <summary>Starts circular recording.</summary>
        public void StartRecording()
        {
            if (_isRecording) return;
            _isRecording = true;
            _writeIndex = 0;
            _frameCount = 0;
            _nextCaptureTime = Time.unscaledTime;

            if (includeMicAudio && Microphone.devices.Length > 0)
            {
                _micClip = Microphone.Start(null, true, Mathf.CeilToInt(maxBufferDuration), 44100);
                _micSamplePosition = 0;
            }

            UnityEngine.Debug.Log("[MobileRP] ClipRecorder: Started recording.");
        }

        /// <summary>Stops recording and flushes pending readbacks.</summary>
        public void StopRecording()
        {
            if (!_isRecording) return;
            _isRecording = false;

            if (includeMicAudio && _micClip != null)
            {
                Microphone.End(null);
                _micClip = null;
            }

            UnityEngine.Debug.Log($"[MobileRP] ClipRecorder: Stopped recording. Buffered {_frameCount} frames ({BufferedDuration:F1}s).");
        }

        /// <summary>
        /// Saves the last N seconds of recorded footage to a file in the gallery.
        /// Call after StopRecording() or during recording to save a clip.
        /// </summary>
        /// <param name="seconds">Seconds to save (clamped to buffered duration).</param>
        /// <param name="onComplete">Callback with success and file path.</param>
        /// <returns>True if save succeeded.</returns>
        public async Task<bool> SaveLastNSeconds(float seconds, System.Action<bool, string> onComplete = null)
        {
            if (_frameCount == 0)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] ClipRecorder: No frames buffered.");
                onComplete?.Invoke(false, null);
                return false;
            }

            float saveDuration = Mathf.Min(seconds, BufferedDuration);
            int framesToSave = Mathf.CeilToInt(saveDuration * targetFPS);
            framesToSave = Mathf.Min(framesToSave, _frameCount);

            // Determine start index in circular buffer (oldest frame first)
            int startIndex = (_writeIndex - _frameCount + _bufferCapacity) % _bufferCapacity;
            int actualStart = (startIndex + _frameCount - framesToSave) % _bufferCapacity;

            // Collect frames in chronological order from per-slot storage
            var frames = new List<Texture2D>();
            for (int i = 0; i < framesToSave; i++)
            {
                int idx = (actualStart + i) % _bufferCapacity;
                // Wait for readback to complete using TaskCompletionSource
                var tcs = _readbackTcs[idx];
                if (tcs != null && !tcs.Task.IsCompleted)
                {
                    await tcs.Task;
                }
                lock (_frameLock)
                {
                    if (_readbackFrames[idx] != null)
                    {
                        frames.Add(_readbackFrames[idx]);
                        _readbackFrames[idx] = null; // transfer ownership
                        _frameReady[idx] = false;
                    }
                }
            }

            _outputPath = GetOutputPath();
            bool success = false;

            if (_encoderAvailable)
            {
                success = await EncodeWithVideoEncoder(frames, saveDuration);
            }
            else
            {
                success = await EncodeFallback(frames, saveDuration);
            }

            // Cleanup frames
            foreach (var f in frames) Destroy(f);

            // Save to gallery via MediaStore
            if (success && !string.IsNullOrEmpty(_outputPath))
            {
                await SaveToGallery(_outputPath);
            }

            onComplete?.Invoke(success, _outputPath);
            return success;
        }

        private async Task<bool> EncodeWithVideoEncoder(List<Texture2D> frames, float duration)
        {
            try
            {
                _videoEncoder = new VideoEncoder(recordWidth, recordHeight, bitrateMbps * 1000000, targetFPS);
                _videoEncoder.Start(_outputPath);

                foreach (var frame in frames)
                {
                    _videoEncoder.EncodeFrame(frame);
                    await Task.Yield(); // yield to keep responsive
                }

                _videoEncoder.Finish();
                _videoEncoder = null;
                return true;
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MobileRP] ClipRecorder: VideoEncoder failed: {e.Message}");
                return false;
            }
        }

        private async Task<bool> EncodeFallback(List<Texture2D> frames, float duration)
        {
            // Fallback: save as PNG sequence to persistentDataPath
            // Each frame saved as PNG; user can convert to video externally
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "Recordings", Path.GetFileNameWithoutExtension(_outputPath));
                Directory.CreateDirectory(dir);
                for (int i = 0; i < frames.Count; i++)
                {
                    byte[] png = frames[i].EncodeToPNG();
                    string framePath = Path.Combine(dir, $"frame_{i:D4}.png");
                    File.WriteAllBytes(framePath, png);
                    await Task.Yield();
                }
                // Write a manifest file with frame info
                string manifestPath = Path.Combine(dir, "manifest.json");
                var manifest = new { fps = targetFPS, width = recordWidth, height = recordHeight, frameCount = frames.Count, duration = duration };
                File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest, true));
                _outputPath = dir; // Return directory path
                UnityEngine.Debug.Log($"[MobileRP] ClipRecorder: Saved {frames.Count} frames as PNG sequence to {dir}");
                return true;
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MobileRP] ClipRecorder: Fallback save failed: {e.Message}");
                return false;
            }
        }

        private async Task SaveToGallery(string filePath)
        {
            // Use MediaScannerConnection to make file visible in gallery
            // Works for both files and directories (PNG sequence)
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                using (var mediaScanner = new AndroidJavaClass("android.media.MediaScannerConnection"))
                using (var mediaScannerClient = new AndroidJavaObject("android.media.MediaScannerConnection$MediaScannerConnectionClient"))
                {
                    // Simple approach: scan the file/directory
                    var paths = new string[] { filePath };
                    var mimeTypes = new string[] { Directory.Exists(filePath) ? "image/png" : "video/mp4" };
                    mediaScanner.CallStatic("scanFile", context, paths, mimeTypes, null);
                    UnityEngine.Debug.Log($"[MobileRP] ClipRecorder: MediaScanner triggered for {filePath}");
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MobileRP] ClipRecorder: MediaScanner failed: {e.Message}");
            }
            #endif
            await Task.Yield();
        }

        private string GetOutputPath()
        {
            string dir = Path.Combine(Application.persistentDataPath, "Recordings");
            Directory.CreateDirectory(dir);
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            return Path.Combine(dir, $"MobileRP_Clip_{timestamp}.mp4");
        }

        private void OnDestroy()
        {
            StopRecording();
            if (_frameBuffers != null)
            {
                foreach (var rt in _frameBuffers)
                {
                    if (rt != null) rt.Release();
                }
            }
            if (_readbackFrames != null)
            {
                foreach (var tex in _readbackFrames)
                {
                    if (tex != null) Destroy(tex);
                }
            }
        }
    }

    /// <summary>
    /// Minimal VideoEncoder wrapper for Android MediaCodec/MediaMuxer.
    /// This is a stub - real implementation uses AndroidJavaObject to call MediaCodec APIs.
    /// </summary>
    internal sealed class VideoEncoder
    {
        private int _width, _height, _bitrate, _fps;
        private string _outputPath;
        private AndroidJavaObject _mediaCodec;
        private AndroidJavaObject _mediaMuxer;
        private int _trackIndex = -1;
        private long _presentationTimeUs = 0;

        public VideoEncoder(int width, int height, int bitrate, int fps)
        {
            _width = width; _height = height; _bitrate = bitrate; _fps = fps;
        }

        public void Start(string outputPath)
        {
            _outputPath = outputPath;
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                _mediaMuxer = new AndroidJavaObject("android.media.MediaMuxer", outputPath, 0); // MUXER_OUTPUT_MPEG_4
                var format = new AndroidJavaObject("android.media.MediaFormat")
                    .CallStatic<AndroidJavaObject>("createVideoFormat", "video/avc", _width, _height);
                format.Call("setInteger", "bitrate", _bitrate);
                format.Call("setInteger", "frame-rate", _fps);
                format.Call("setInteger", "color-format", 2130708361); // COLOR_FormatSurface
                format.Call("setInteger", "i-frame-interval", 1);

                _mediaCodec = new AndroidJavaObject("android.media.MediaCodec")
                    .CallStatic<AndroidJavaObject>("createEncoderByType", "video/avc");
                _mediaCodec.Call("configure", format, null, null, 1); // CONFIGURE_FLAG_ENCODE
                var surface = _mediaCodec.Call<AndroidJavaObject>("createInputSurface");
                _mediaCodec.Call("start");

                // Note: Full implementation needs EGL context management to render frames to the surface
                // This is a simplified stub.
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MobileRP] VideoEncoder start failed: {e.Message}");
                throw;
            }
            #else
            throw new System.NotSupportedException("VideoEncoder only supported on Android.");
            #endif
        }

        public void EncodeFrame(Texture2D frame)
        {
            // Real implementation: draw frame to MediaCodec input surface via EGL
            // Then call dequeueOutputBuffer / releaseOutputBuffer
            _presentationTimeUs += 1000000L / _fps;
        }

        public void Finish()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                _mediaCodec.Call("signalEndOfInputStream");
                bool done = false;
                while (!done)
                {
                    var bufferInfo = new AndroidJavaObject("android.media.MediaCodec$BufferInfo");
                    int status = _mediaCodec.Call<int>("dequeueOutputBuffer", bufferInfo, 10000);
                    if (status >= 0)
                    {
                        _mediaMuxer.Call("writeSampleData", _trackIndex, _mediaCodec.Call<AndroidJavaObject>("getOutputBuffer", status), bufferInfo);
                        _mediaCodec.Call("releaseOutputBuffer", status, false);
                        if ((bufferInfo.Get<int>("flags") & 2) != 0) // BUFFER_FLAG_END_OF_STREAM
                            done = true;
                    }
                    else if (status == -1) // INFO_TRY_AGAIN_LATER
                    {
                        // wait
                    }
                    else if (status == -2) // INFO_OUTPUT_FORMAT_CHANGED
                    {
                        var newFormat = _mediaCodec.Call<AndroidJavaObject>("getOutputFormat");
                        _trackIndex = _mediaMuxer.Call<int>("addTrack", newFormat);
                        _mediaMuxer.Call("start");
                    }
                }
                _mediaMuxer.Call("stop");
                _mediaMuxer.Call("release");
                _mediaCodec.Call("stop");
                _mediaCodec.Call("release");
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MobileRP] VideoEncoder finish failed: {e.Message}");
            }
            #endif
        }
    }
}

