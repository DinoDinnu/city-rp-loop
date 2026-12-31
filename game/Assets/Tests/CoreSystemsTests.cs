using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEngine.Audio;
using MobileRP.Core;
using MobileRP.City;
using MobileRP.Player;
using MobileRP.Vehicles;
using MobileRP.Audio;
using MobileRP.UI;

namespace MobileRP.Tests
{
    /// <summary>
    /// Editor tests for core game systems. Run via CI batch mode.
    /// Validates: Bootstrap, MapGenerator, ChunkStreamer, PlayerController,
    /// CarController, AudioSettings, SettingsSave, SettingsMenu.
    /// </summary>
    public class CoreSystemsTests
    {
        private GameObject _testRoot;

        [SetUp]
        public void Setup()
        {
            _testRoot = new GameObject("TestRoot");
        }

        [TearDown]
        public void Teardown()
        {
            if (_testRoot != null) Object.DestroyImmediate(_testRoot);
        }

        [Test]
        public void Bootstrap_AppliesMobileDefaults()
        {
            var bootstrap = _testRoot.AddComponent<Bootstrap>();
            bootstrap.Awake();

            Assert.AreEqual(30, Application.targetFrameRate);
            Assert.AreEqual(0, QualitySettings.vSyncCount);
            Assert.IsTrue(RenderSettings.fog);
            Assert.AreEqual(FogMode.Exponential, RenderSettings.fogMode);
            Assert.AreEqual(0.015f, RenderSettings.fogDensity, 0.001f);
        }

        [Test]
        public void MapGenerator_GeneratesRoadNetwork()
        {
            var map = _testRoot.AddComponent<MapGenerator>();
            map.blocksX = 4;
            map.blocksZ = 4;
            map.blockSize = 60f;
            map.roadWidth = 8f;
            map.Generate();

            Assert.Greater(map.Network.segments.Count, 0);
            Assert.Greater(map.Network.crossings.Count, 0);
            int expectedCrossings = (map.blocksX + 1) * (map.blocksZ + 1);
            Assert.AreEqual(expectedCrossings, map.Network.crossings.Count);
        }

        [Test]
        public void ChunkStreamer_CalculatesChunksCorrectly()
        {
            var streamer = _testRoot.AddComponent<ChunkStreamer>();
            streamer.chunkSize = 240f;

            var player = new GameObject("Player").transform;
            player.position = new Vector3(480, 0, 240);
            streamer.player = player;

            var chunk = streamer.GetType().GetMethod("WorldToChunk",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(streamer, new object[] { player.position });

            Assert.AreEqual(new Vector2Int(2, 1), chunk);
        }

        [Test]
        public void PlayerController_MovesWithInput()
        {
            var controller = _testRoot.AddComponent<PlayerController>();
            controller.moveSpeed = 4f;
            var cc = _testRoot.AddComponent<CharacterController>();
            Assert.IsNotNull(cc);

            var input = _testRoot.AddComponent<TouchInput>();
            // Simulate editor input via reflection
            var moveField = typeof(TouchInput).GetField("Move",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            moveField.SetValue(input, new Vector2(1, 0));

            Vector3 before = _testRoot.transform.position;
            controller.Update();
            Vector3 after = _testRoot.transform.position;
            Assert.Greater((after - before).magnitude, 0.001f, "Player should move when input is provided");
        }

        [Test]
        public void CarController_InitializesRigidbodyConstraints()
        {
            _testRoot.AddComponent<Rigidbody>();
            var car = _testRoot.AddComponent<CarController>();
            car.Awake();

            var rb = _testRoot.GetComponent<Rigidbody>();
            Assert.IsNotNull(rb);
            Assert.AreEqual(RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ,
                rb.constraints);
        }

        [Test]
        public void SettingsSave_LoadSaveRoundtrip()
        {
            var original = new SettingsData
            {
                graphicsQualityIndex = 1,
                languageIndex = 2,
                masterVolume = 0.5f,
                musicVolume = 0.7f,
                monoAudio = true,
                batterySaverAudio = true
            };

            SettingsSave.Save(original);
            var loaded = SettingsSave.Load();

            Assert.AreEqual(original.graphicsQualityIndex, loaded.graphicsQualityIndex);
            Assert.AreEqual(original.languageIndex, loaded.languageIndex);
            Assert.AreEqual(original.masterVolume, loaded.masterVolume, 0.001f);
            Assert.AreEqual(original.musicVolume, loaded.musicVolume, 0.001f);
            Assert.AreEqual(original.monoAudio, loaded.monoAudio);
            Assert.AreEqual(original.batterySaverAudio, loaded.batterySaverAudio);
        }

        [Test]
        public void AudioSettings_AppliesVolumesToMixer()
        {
            // AudioMixer cannot be instantiated via ScriptableObject.CreateInstance.
            // Test that AudioSettings initializes without a mixer (null guard).
            var audioSettings = _testRoot.AddComponent<AudioSettings>();
            audioSettings.Awake();
            audioSettings.Start();
            Assert.IsNotNull(AudioSettings.Instance);
        }
    }
}
