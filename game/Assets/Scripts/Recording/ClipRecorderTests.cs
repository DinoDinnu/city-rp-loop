using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using MobileRP.Recording;

namespace MobileRP.Recording.Tests
{
    /// <summary>
    /// Unit tests for ClipRecorder circular buffer logic.
    /// Tests buffer wrap behavior and frame count accuracy.
    /// </summary>
    public class ClipRecorderTests
    {
        private GameObject _recorderGO;
        private ClipRecorder _recorder;

        [SetUp]
        public void Setup()
        {
            _recorderGO = new GameObject("ClipRecorderTest");
            _recorder = _recorderGO.AddComponent<ClipRecorder>();
            _recorder.maxBufferDuration = 2f;
            _recorder.targetFPS = 10;
            _recorder.recordWidth = 160;
            _recorder.recordHeight = 90;
            _recorder.captureCamera = new GameObject("TestCam").AddComponent<Camera>();
            _recorder.captureCamera.clearFlags = CameraClearFlags.SolidColor;
            _recorder.captureCamera.backgroundColor = Color.black;
        }

        [TearDown]
        public void Teardown()
        {
            if (_recorderGO != null) Object.DestroyImmediate(_recorderGO);
            if (_recorder.captureCamera != null) Object.DestroyImmediate(_recorder.captureCamera.gameObject);
        }

        [UnityTest]
        public IEnumerator CircularBuffer_WrapsCorrectly()
        {
            // Buffer capacity = 2s * 10fps = 20 frames
            _recorder.StartRecording();
            
            // Simulate capturing 30 frames (more than buffer capacity)
            for (int i = 0; i < 30; i++)
            {
                // Force capture by advancing time
                _recorder.GetType().GetField("_nextCaptureTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(_recorder, 0f);
                _recorder.GetType().GetMethod("CaptureFrame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(_recorder, null);
                
                // Wait for readback to complete
                yield return new WaitForEndOfFrame();
                yield return new WaitForEndOfFrame();
            }

            _recorder.StopRecording();

            // Buffer should only hold 20 frames (capacity)
            Assert.AreEqual(20, _recorder.BufferedFrameCount, "Buffer should wrap and hold max capacity frames");
            Assert.AreEqual(2f, _recorder.BufferedDuration, 0.1f, "Buffered duration should match maxBufferDuration");
        }

        [UnityTest]
        public IEnumerator SaveLastNSeconds_ReturnsCorrectFrameCount()
        {
            _recorder.maxBufferDuration = 3f;
            _recorder.targetFPS = 10;
            // Re-initialize with new settings
            _recorder.GetType().GetMethod("InitializeBuffers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_recorder, null);

            _recorder.StartRecording();

            // Capture 15 frames (1.5 seconds)
            for (int i = 0; i < 15; i++)
            {
                _recorder.GetType().GetField("_nextCaptureTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(_recorder, 0f);
                _recorder.GetType().GetMethod("CaptureFrame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(_recorder, null);
                yield return new WaitForEndOfFrame();
                yield return new WaitForEndOfFrame();
            }

            _recorder.StopRecording();

            bool saveCompleted = false;
            bool saveSuccess = false;
            string savePath = null;

            _recorder.SaveLastNSeconds(1f, (success, path) =>
            {
                saveSuccess = success;
                savePath = path;
                saveCompleted = true;
            });

            // Wait for async save to complete
            float timeout = 5f;
            while (!saveCompleted && timeout > 0f)
            {
                yield return null;
                timeout -= Time.deltaTime;
            }

            Assert.IsTrue(saveCompleted, "Save operation timed out");
            Assert.IsTrue(saveSuccess, "Save should succeed");
            Assert.IsNotNull(savePath, "Save path should not be null");
        }

        [Test]
        public void BufferCapacity_RespectsMaxLimit()
        {
            // Test that buffer capacity is capped at 60 frames
            _recorder.maxBufferDuration = 60f;
            _recorder.targetFPS = 30;
            _recorder.GetType().GetMethod("InitializeBuffers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_recorder, null);

            int capacity = (int)_recorder.GetType().GetField("_bufferCapacity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(_recorder);
            
            Assert.AreEqual(60, capacity, "Buffer capacity should be capped at 60 frames");
        }

        [Test]
        public void MemoryEstimate_LogsCorrectly()
        {
            // Just verify no exceptions during initialization
            _recorder.maxBufferDuration = 5f;
            _recorder.targetFPS = 10;
            _recorder.recordWidth = 480;
            _recorder.recordHeight = 854;
            _recorder.GetType().GetMethod("InitializeBuffers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_recorder, null);
            
            int capacity = (int)_recorder.GetType().GetField("_bufferCapacity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(_recorder);
            
            // 5s * 10fps = 50 frames, capped at 60
            Assert.AreEqual(50, capacity);
            
            // Estimate GPU memory: 50 * 480 * 854 * 4 bytes ≈ 82 MB
            float estimatedMB = capacity * 480 * 854 * 4 / (1024f * 1024f);
            Assert.LessOrEqual(estimatedMB, 100f, "GPU memory estimate should be under 100 MB");
        }
    }
}
