using UnityEngine;
using System.Collections;
using MobileRP.City;
using MobileRP.NPC;
using MobileRP.Core;

namespace MobileRP.Events
{
    /// <summary>
    /// Cricket season event pack: street cricket matches, decorations, commentary NPCs.
    /// Delivered as a small PAD pack with offline fallback (procedural decorations).
    /// </summary>
    public sealed class CricketPack : MonoBehaviour
    {
        [Header("Event Settings")]
        [Tooltip("Enable cricket season event.")]
        public bool enableEvent = true;
        [Tooltip("Duration of the cricket season in days (in-game).")]
        public int seasonDays = 30;
        [Tooltip("Chance per day for a street cricket match to spawn near player.")]
        [Range(0f, 1f)] public float matchSpawnChance = 0.3f;

        [Header("Decorations")]
        [Tooltip("Prefab for cricket pitch marker (low-poly).")]
        public GameObject pitchMarkerPrefab;
        [Tooltip("Prefab for boundary rope.")]
        public GameObject boundaryRopePrefab;
        [Tooltip("Prefab for cricket stumps.")]
        public GameObject stumpsPrefab;
        [Tooltip("Prefab for festive bunting/flags.")]
        public GameObject buntingPrefab;
        [Tooltip("Material for cricket-themed colors.")]
        public Material cricketMaterial;

        [Header("Audio")]
        [Tooltip("Crowd cheer audio clip.")]
        public AudioClip cheerClip;
        [Tooltip("Bat hit audio clip.")]
        public AudioClip batHitClip;
        [Tooltip("Commentary lines (casual, family-friendly).")]
        public string[] commentaryLines = new[]
        {
            "Howzat! Out!",
            "Six! What a shot!",
            "Good length, defended.",
            "Catch it! Safe hands.",
            "Appeal turned down.",
            "Boundary! Four runs.",
            "Wicket! Clean bowled.",
            "Nice drive through covers."
        };

        [Header("Offline Fallback")]
        [Tooltip("If PAD pack not downloaded, generate decorations procedurally.")]
        public bool useProceduralFallback = true;

        [Header("NPC Pool")]
        [Tooltip("Prefab for cricket NPCs (uses project NPC pool).")]
        public GameObject npcPrefab;
        [Tooltip("Maximum live NPCs in scene (cap).")]
        public int maxLiveNPCs = 30;

        private EventPackSystem _eventSystem;
        private MapGenerator _mapGen;
        private bool _eventActive = false;
        private readonly System.Collections.Generic.List<GameObject> _spawnedDecor = new System.Collections.Generic.List<GameObject>();
        private readonly System.Collections.Generic.List<GameObject> _activeMatches = new System.Collections.Generic.List<GameObject>();

        private void Awake()
        {
            _eventSystem = EventPackSystem.Instance;
            _mapGen = FindObjectOfType<MapGenerator>();
        }

        private void Start()
        {
            if (_eventSystem != null)
            {
                _eventSystem.RegisterPack("CricketSeason", this);
            }
            if (enableEvent) TryActivateEvent();
        }

        /// <summary>Attempts to activate the cricket season event.</summary>
        public void TryActivateEvent()
        {
            if (_eventActive) return;
            _eventActive = true;

            UnityEngine.Debug.Log("[MobileRP] Cricket season event activated.");
            StartCoroutine(SeasonRoutine());
            DeployDecorations();
        }

        /// <summary>Deactivates the event and cleans up.</summary>
        public void DeactivateEvent()
        {
            if (!_eventActive) return;
            _eventActive = false;
            ClearDecorations();
            ClearMatches();
            UnityEngine.Debug.Log("[MobileRP] Cricket season event deactivated.");
        }

        private IEnumerator SeasonRoutine()
        {
            float seasonEndTime = Time.time + seasonDays * 24f * 60f; // 24 hours * 60 seconds per hour at default timeScale
            while (_eventActive && Time.time < seasonEndTime)
            {
                yield return new WaitForSeconds(60f); // check every in-game hour
                if (Random.value < matchSpawnChance)
                {
                    SpawnStreetMatch();
                }
            }
            DeactivateEvent();
        }

        private void DeployDecorations()
        {
            if (_mapGen == null) return;
            if (useProceduralFallback || pitchMarkerPrefab == null)
            {
                GenerateProceduralDecorations();
            }
            else
            {
                InstantiatePackDecorations();
            }
        }

        private void GenerateProceduralDecorations()
        {
            // Place cricket pitches in open areas (parks, maidans) near residential zones
            float half = _mapGen.blocksX * _mapGen.blockSize * 0.5f;
            int pitchCount = Mathf.Min(5, _mapGen.blocksX * _mapGen.blocksZ / 10);
            for (int i = 0; i < pitchCount; i++)
            {
                float x = Random.Range(-half + 50f, half - 50f);
                float z = Random.Range(-half + 50f, half - 50f);
                Vector3 pos = new Vector3(x, 0.1f, z);
                var pitch = CreateProceduralPitch(pos);
                _spawnedDecor.Add(pitch);
                // Add bunting along nearby roads
                AddBuntingNear(pos);
            }
            UnityEngine.Debug.Log($"[MobileRP] Cricket procedural decorations: {_spawnedDecor.Count} items.");
        }

        private GameObject CreateProceduralPitch(Vector3 center)
        {
            var root = new GameObject("CricketPitch_Proc");
            root.transform.position = center;
            // Pitch rectangle (22 yards = 20.12m, but scaled down for street cricket)
            var pitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pitch.name = "Pitch";
            pitch.transform.SetParent(root.transform, false);
            pitch.transform.localPosition = Vector3.up * 0.05f;
            pitch.transform.localScale = new Vector3(3f, 0.1f, 10f);
            ApplyCricketColor(pitch, new Color(0.9f, 0.85f, 0.6f)); // dry grass
            // Stumps at both ends
            for (int end = -1; end <= 1; end += 2)
            {
                var stumps = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stumps.name = "Stumps";
                stumps.transform.SetParent(root.transform, false);
                stumps.transform.localPosition = new Vector3(0f, 0.35f, end * 5f);
                stumps.transform.localScale = new Vector3(0.1f, 0.7f, 0.05f);
                ApplyCricketColor(stumps, Color.white);
            }
            // Boundary rope (circle)
            var boundary = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            boundary.name = "Boundary";
            boundary.transform.SetParent(root.transform, false);
            boundary.transform.localPosition = Vector3.up * 0.02f;
            boundary.transform.localScale = new Vector3(15f, 0.02f, 15f);
            var col = boundary.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            ApplyCricketColor(boundary, new Color(1f, 0.8f, 0.2f));
            return root;
        }

        private void AddBuntingNear(Vector3 center)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                float r = 20f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * r, 4f, Mathf.Sin(angle) * r);
                var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flag.name = "Bunting";
                flag.transform.position = pos;
                flag.transform.localScale = new Vector3(1.5f, 0.8f, 0.05f);
                flag.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                var col = flag.GetComponent<Collider>();
                if (col != null) col.enabled = false;
                ApplyCricketColor(flag, Random.value > 0.5f ? new Color(1f, 0.3f, 0.3f) : new Color(0.3f, 0.6f, 1f));
                _spawnedDecor.Add(flag);
            }
        }

        private void InstantiatePackDecorations()
        {
            // Instantiate prefabs from PAD pack at procedural locations
            float half = _mapGen.blocksX * _mapGen.blockSize * 0.5f;
            int pitchCount = Mathf.Min(5, _mapGen.blocksX * _mapGen.blocksZ / 10);
            for (int i = 0; i < pitchCount; i++)
            {
                float x = Random.Range(-half + 50f, half - 50f);
                float z = Random.Range(-half + 50f, half - 50f);
                Vector3 pos = new Vector3(x, 0f, z);
                if (pitchMarkerPrefab != null)
                {
                    var go = Instantiate(pitchMarkerPrefab, pos, Quaternion.identity);
                    _spawnedDecor.Add(go);
                }
                if (boundaryRopePrefab != null)
                {
                    var go = Instantiate(boundaryRopePrefab, pos + Vector3.up * 0.02f, Quaternion.identity);
                    go.transform.localScale = new Vector3(15f, 1f, 15f);
                    _spawnedDecor.Add(go);
                }
                if (stumpsPrefab != null)
                {
                    var stumps1 = Instantiate(stumpsPrefab, pos + new Vector3(0f, 0f, -5f), Quaternion.identity);
                    var stumps2 = Instantiate(stumpsPrefab, pos + new Vector3(0f, 0f, 5f), Quaternion.identity);
                    _spawnedDecor.Add(stumps1);
                    _spawnedDecor.Add(stumps2);
                }
                if (buntingPrefab != null)
                {
                    AddBuntingPrefabsNear(pos);
                }
            }
        }

        private void AddBuntingPrefabsNear(Vector3 center)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                float r = 20f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * r, 4f, Mathf.Sin(angle) * r);
                var go = Instantiate(buntingPrefab, pos, Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f));
                _spawnedDecor.Add(go);
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void ApplyCricketColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, c);
            r.SetPropertyBlock(mpb);
        }

        private void SpawnStreetMatch()
        {
            // Find a suitable pitch near player
            Transform player = GameObject.FindWithTag("Player")?.transform;
            if (player == null) return;
            GameObject nearestPitch = null;
            float bestDist = float.MaxValue;
            foreach (var decor in _spawnedDecor)
            {
                if (decor == null) continue;
                float d = Vector3.Distance(player.position, decor.transform.position);
                if (d < bestDist && d < 100f)
                {
                    bestDist = d;
                    nearestPitch = decor;
                }
            }
            if (nearestPitch == null) return;
            // Respect live NPC cap
            int liveNPCs = CountLiveNPCs();
            if (liveNPCs >= maxLiveNPCs) return;
            int playerCount = Mathf.Min(Random.Range(4, 7), maxLiveNPCs - liveNPCs);
            if (playerCount <= 0) return;
            var matchRoot = new GameObject("StreetCricketMatch");
            matchRoot.transform.position = nearestPitch.transform.position;
            for (int i = 0; i < playerCount; i++)
            {
                Vector3 offset = Random.insideUnitSphere * 8f;
                offset.y = 0f;
                var npc = NPCSpawner.SpawnNPCAt(nearestPitch.transform.position + offset, npcPrefab);
                if (npc != null)
                {
                    npc.transform.SetParent(matchRoot.transform, true);
                    var speech = npc.GetComponent<NPCSpeechStub>();
                    if (speech != null && commentaryLines.Length > 0)
                    {
                        speech.Say(commentaryLines[Random.Range(0, commentaryLines.Length)]);
                    }
                }
            }
            _activeMatches.Add(matchRoot);
            // Play cheer sound
            if (cheerClip != null)
            {
                AudioSource.PlayClipAtPoint(cheerClip, nearestPitch.transform.position, 0.5f);
            }
            // Clean up match after a while
            StartCoroutine(CleanupMatchRoutine(matchRoot, 120f));
        }

        private int CountLiveNPCs()
        {
            // Count NPCs with NPCSpeechStub (our marker for live NPCs)
            return FindObjectsOfType<NPCSpeechStub>().Length;
        }

        private IEnumerator CleanupMatchRoutine(GameObject match, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (match != null)
            {
                _activeMatches.Remove(match);
                Destroy(match);
            }
        }

        private void ClearDecorations()
        {
            foreach (var go in _spawnedDecor)
            {
                if (go != null) Destroy(go);
            }
            _spawnedDecor.Clear();
        }

        private void ClearMatches()
        {
            foreach (var go in _activeMatches)
            {
                if (go != null) Destroy(go);
            }
            _activeMatches.Clear();
        }

        private void OnDestroy()
        {
            DeactivateEvent();
            if (_eventSystem != null)
            {
                _eventSystem.UnregisterPack("CricketSeason");
            }
        }
    }

    /// <summary>
    /// Helper to spawn NPCs for cricket matches using the project NPC prefab.
    /// Note: this creates new instances; for pooling, integrate with the project's NPC pool system.
    /// </summary>
    internal static class NPCSpawner
    {
        public static GameObject SpawnNPCAt(Vector3 position, GameObject prefab)
        {
            GameObject npc;
            if (prefab != null)
            {
                npc = UnityEngine.Object.Instantiate(prefab, position + Vector3.up * 1f, Quaternion.identity);
            }
            else
            {
                npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                npc.name = "CricketNPC";
                npc.transform.position = position + Vector3.up * 1f;
                npc.transform.localScale = new Vector3(0.5f, 1f, 0.5f);
            }
            var col = npc.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            var speech = npc.GetComponent<NPCSpeechStub>();
            if (speech == null) speech = npc.AddComponent<NPCSpeechStub>();
            return npc;
        }
    }
}

