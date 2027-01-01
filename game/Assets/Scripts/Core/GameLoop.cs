using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.City;
using MobileRP.Vehicles;
using MobileRP.Jobs;
using MobileRP.NPC;
using MobileRP.UI;
using MobileRP.Core;
using MobileRP.Audio;

namespace MobileRP.Core
{
    /// <summary>
    /// Vertical slice integration: spawns one district, player, car, 10 NPCs,
    /// taxi job, settings menu, and clip button. All wired for a playable
    /// offline slice on low-end Android.
    /// </summary>
    public sealed class GameLoop : MonoBehaviour
    {
        [Header("Prefabs / Refs")]
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private GameObject carPrefab;
        [SerializeField] private GameObject npcPrefab;
        [SerializeField] private GameObject settingsMenuPrefab;
        [SerializeField] private GameObject audioMixerPrefab;
        [SerializeField] private Canvas uiCanvas;

        [Header("City")]
        [SerializeField] private MapGenerator mapGenerator;
        [SerializeField] private DowntownBuilder downtownBuilder;
        [SerializeField] private ChunkStreamer chunkStreamer;
        [SerializeField] private DayNight dayNight;

        [Header("Job")]
        [SerializeField] private JobManager jobManager;
        [SerializeField] private TaxiJobStub taxiJob;

        [Header("Clip Button (stub)")]
        [SerializeField] private Button clipButton;
        [SerializeField] private TMP_Text clipStatusText;

        private GameObject _player;
        private CarController _playerCar;
        private readonly NPCSpeechStub[] _npcSpeech = new NPCSpeechStub[10];

        private void Awake()
        {
            // Ensure singletons exist
            if (Wallet.Instance == null)
            {
                var go = new GameObject("Wallet");
                go.AddComponent<Wallet>();
                DontDestroyOnLoad(go);
            }
            if (PlayerStats.Instance == null)
            {
                var go = new GameObject("PlayerStats");
                go.AddComponent<PlayerStats>();
                DontDestroyOnLoad(go);
            }
            if (MobileRP.Audio.AudioSettings.Instance == null && audioMixerPrefab != null)
                Instantiate(audioMixerPrefab);
            if (JobManager.Instance == null && jobManager == null)
            {
                var go = new GameObject("JobManager");
                go.AddComponent<JobManager>();
                DontDestroyOnLoad(go);
            }
        }

        private void Start()
        {
            BuildCity();
            SpawnPlayer();
            SpawnCar();
            SpawnNPCs();
            WireJob();
            WireSettings();
            WireClipButton();
            SaveLoad.Initialize();
            Debug.Log("[MobileRP] Vertical slice ready.");
        }

        private void Update()
        {
            SaveLoad.UpdateAutosave();
        }

        private void BuildCity()
        {
            if (mapGenerator == null) mapGenerator = FindObjectOfType<MapGenerator>();
            if (mapGenerator != null) mapGenerator.Generate();

            if (downtownBuilder == null) downtownBuilder = FindObjectOfType<DowntownBuilder>();
            if (downtownBuilder != null) downtownBuilder.Build();

            if (chunkStreamer == null) chunkStreamer = FindObjectOfType<ChunkStreamer>();
            if (dayNight == null) dayNight = FindObjectOfType<DayNight>();
        }

        private void SpawnPlayer()
        {
            Vector3 spawnPos = new Vector3(0f, 1f, -200f); // near downtown edge
            if (playerPrefab != null)
            {
                _player = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                _player = new GameObject("Player");
                _player.transform.position = spawnPos;
                _player.AddComponent<CharacterController>();
                _player.AddComponent<PlayerController>();
                _player.tag = "Player";
            }
            if (FindObjectOfType<TouchInput>() == null)
                _player.AddComponent<TouchInput>();
            if (FindObjectOfType<CameraFollow>() == null)
            {
                var camGo = new GameObject("FollowCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.tag = "MainCamera";
                var follow = camGo.AddComponent<CameraFollow>();
                follow.target = _player.transform;
            }
            var ve = _player.GetComponent<VehicleEnterExit>();
            if (ve == null) ve = _player.AddComponent<VehicleEnterExit>();
        }

        private void SpawnCar()
        {
            Vector3 carPos = new Vector3(5f, 0.5f, -200f);
            GameObject carGo;
            if (carPrefab != null)
                carGo = Instantiate(carPrefab, carPos, Quaternion.identity);
            else
            {
                carGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                carGo.transform.position = carPos;
                carGo.transform.localScale = new Vector3(4f, 1.5f, 2f);
                carGo.name = "TaxiCar";
                var rb = carGo.AddComponent<Rigidbody>();
                rb.mass = 1500f;
                _playerCar = carGo.AddComponent<CarController>();
            }
            _playerCar = carGo.GetComponent<CarController>();
            if (_playerCar == null) _playerCar = carGo.AddComponent<CarController>();
        }

        private void SpawnNPCs()
        {
            if (npcPrefab == null) return;
            Vector3 basePos = new Vector3(-20f, 0f, -180f);
            for (int i = 0; i < 10; i++)
            {
                Vector3 pos = basePos + new Vector3((i % 5) * 4f, 0f, (i / 5) * 4f);
                var npc = Instantiate(npcPrefab, pos, Quaternion.identity);
                npc.name = $"NPC_{i}";
                var speech = npc.GetComponent<NPCSpeechStub>();
                if (speech == null) speech = npc.AddComponent<NPCSpeechStub>();
                _npcSpeech[i] = speech;
                // Random greeting after a few seconds
                float delay = Random.Range(3f, 10f);
                StartCoroutine(GreetAfterDelay(speech, delay));
            }
        }

        private System.Collections.IEnumerator GreetAfterDelay(NPCSpeechStub speech, float delay)
        {
            yield return new WaitForSeconds(delay);
            string[] lines = { "Namaste!", "Chai peelo?", "Kya haal hai?", "Accha din hai.", "Chalo chalo." };
            speech.Say(lines[Random.Range(0, lines.Length)]);
        }

        private void WireJob()
        {
            if (jobManager == null) jobManager = JobManager.Instance;
            if (taxiJob == null) taxiJob = FindObjectOfType<TaxiJobStub>();
            if (taxiJob != null)
            {
                taxiJob.playerTransform = _player?.transform;
                taxiJob.playerCar = _playerCar;
                taxiJob.wallet = Wallet.Instance;
                taxiJob.passengerSpeech = _npcSpeech[0]; // first NPC as passenger
                taxiJob.uiCanvas = uiCanvas;
            }
            // Auto-start taxi job for slice demo
            if (jobManager != null) jobManager.StartTaxiJob();
        }

        private void WireSettings()
        {
            if (settingsMenuPrefab != null && FindObjectOfType<SettingsMenu>() == null)
                Instantiate(settingsMenuPrefab);
        }

        private void WireClipButton()
        {
            if (clipButton != null)
            {
                clipButton.onClick.AddListener(OnClipPressed);
                if (clipStatusText != null) clipStatusText.text = "Clip: Ready";
            }
        }

        private void OnClipPressed()
        {
            // Stub: in real impl, start/stop screen capture via MediaProjection
            Debug.Log("[MobileRP] Clip button pressed (stub).");
            if (clipStatusText != null) clipStatusText.text = "Clip: Saved to gallery (stub)";
            _npcSpeech[0]?.Say("Nice clip!");
        }

        private float _autosaveTimer;

        private void Update()
        {
            _autosaveTimer += Time.unscaledDeltaTime;
            if (_autosaveTimer >= 60f) // autosave every 60 seconds
            {
                SaveLoad.UpdateAutosave();
                _autosaveTimer = 0f;
            }
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) SaveLoad.SaveAll(
                _player?.transform.position ?? Vector3.zero,
                _player?.transform.rotation ?? Quaternion.identity,
                Wallet.Instance?.Money ?? 0,
                PlayerStats.Instance?.Hunger ?? 100f,
                PlayerStats.Instance?.Energy ?? 100f,
                PlayerStats.Instance?.Health ?? 100f);
        }
    }
}